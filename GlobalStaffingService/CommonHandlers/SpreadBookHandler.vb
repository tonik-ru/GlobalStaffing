Option Strict On
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto

<WorkingPeriod(60)>
Public Class SpreadBookHandler
    Inherits CommonHandlerBase

    Private receivingCustomerId As Integer = 151
    Private receivingBBwallet As String = "0x79f17E9A35c5e8F981aAd7639c2840CaAb550FA0"
    Private pool As ReservePool
    Private Shared nextRunDate As DateTime = DateTime.MinValue
    Private Shared nextRunDateDeFi As DateTime = DateTime.MinValue

    Protected Overrides Async Function RunAsync() As Task
        If DateTime.Now < nextRunDateDeFi Then Return
        Await CheckDefiWallets().ConfigureAwait(False)
        If DateTime.Now < nextRunDate Then Return

        Dim ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetSpreadBook", Nothing)

        Dim newIncomes = ds.Tables(0).Select.Select(Function(x)
                                                        Return New income With {.coinAmount = CDec(x("coinAmount")),
                                                                                .coinCode = x("coinCode").ToString,
                                                                                .exchangeAccountID = CInt(x("exchangeAccountID")),
                                                                                .themeID = CInt(x("themeID")),
                                                                                .reserveID = CInt(x("reserveID"))}
                                                    End Function).ToList

        Dim incomes = ds.Tables(1).Select.Select(Function(x) New income(x)).ToList()

        For Each i In newIncomes
            i.usdAmount = Await GlobalStaffing.CoinRates.ConvertAmountAsync(i.coinCode, "USD", i.coinAmount)
            Dim threshold = Await Biz.Services.ServiceFactory.GetConfigService().GetSpreadCollectAmount(i.coinCode).ConfigureAwait(False)
            If i.usdAmount > threshold Then
                Await ProcessStep1(i)
                incomes.Add(i)
            End If
        Next


        For Each i In incomes
            Try
                If Not Await ProcessStep2(i) Then Continue For

                If Not Await ProcessStep3(i) Then Continue For

                Await ProcessStep4(i)
            Catch ex As Exception
                Logger.Log($"SpreadBookHandler.RunAsync - SpreadBookId: {i.id}", ex)
            End Try
        Next

        'if we didn't have any incomes, do not run handler for next 8 hrs
        'handler will work every 8 hrs
        If Not incomes.Any() Then
            nextRunDate = DateTime.Now.AddHours(8)
        End If
    End Function

    Private Async Function CheckDefiWallets() As Task
        Dim config = Biz.Services.ServiceFactory.GetConfigService()
        Dim PreferredWallets As New List(Of ReserveWallet)
        Dim pool As ReservePool
        For Each poolID As Integer In {1, 6}
            pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(poolID).ConfigureAwait(False)
            If pool Is Nothing Then Continue For
            PreferredWallets.AddRange(pool.Wallets.Where(Function(x) x.Preferred > 0))
            For Each W In pool.Wallets.Where(Function(x) x.DeFi)
                Dim coin = CoinList.FindCoin(W.coinCode, W.network)
                If coin Is Nothing Then Continue For
                If coin.IsNative Then Continue For
                If Await Biz.Services.ServiceFactory.GetTransactionsService.isIntermediateWalletBusy(W.address).ConfigureAwait(False) Then Continue For
                Dim bal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(W.address, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                Dim fiat = Await CoinRates.ConvertAmountAsync(coin.CoinCode, "USD", bal).ConfigureAwait(False)
                Dim collectLevel = Await config.GetSpreadCollectAmount(coin.CoinCode).ConfigureAwait(False)
                If collectLevel = 0 Then Continue For
                If fiat < collectLevel Then Continue For
                Await TransferToReserve(W, bal, W.coinCode, poolID, PreferredWallets).ConfigureAwait(False)
            Next
        Next

        Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetSpreads", {New SqlParameter("@entryType", -1S)}).ConfigureAwait(False)
        If ds.Tables(0).Rows.Count = 0 Then Return
        ds.Relations.Add("it", ds.Tables(0).Columns("transactionID"), ds.Tables(1).Columns("parentTransactionID"))
        pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(ReservePoolMgr.GetDeFiPoolId()).ConfigureAwait(False)
        Dim grp = ds.Tables(0).Select().GroupBy(Function(x)
                                                    Dim it = x.GetChildRows("it").FirstOrDefault()
                                                    Dim addr = it?("intermediateWallet").ToString
                                                    Dim rw = pool.Wallets.FirstOrDefault(Function(y) y.address.ToLower = addr.ToLower AndAlso y.coinCode.ToLower = x("coinCode").ToString.ToLower)
                                                    Return String.Join(",", rw?.ID.ToString, rw.network.ToLower, x("coinCode").ToString.ToLower, x("reserveID").ToString)
                                                End Function)
        For Each G In grp
            Dim parts = G.Key.Split(","c)
            Dim coinCode = parts(2)
            Dim sum = G.Sum(Function(x) CDec(x("coinAmount")))
            Dim fiatAmount = Await CoinRates.ConvertAmountAsync(coinCode, "USD", sum).ConfigureAwait(False)
            Dim collectLevel = Await config.GetSpreadCollectAmount(coinCode).ConfigureAwait(False)
            If fiatAmount >= collectLevel Then
                Dim poolID = CInt(parts(3))
                Dim network = parts(1).ToLower
                Dim rwID = CInt(parts(0))
                Dim rw = pool.Wallets.FirstOrDefault(Function(x) x.ID = rwID)
                If rw Is Nothing Then Continue For
                Dim coin = CoinList.FindCoin(coinCode, network)
                If coin Is Nothing OrElse coin.IsNative Then Continue For
                If Await TransferToReserve(rw, sum, coinCode, poolID, PreferredWallets) Then
                    For Each R In G
                        Dim pList = ParametersList.Create("@id", R("id")) _
                            .Add("@entryType", 1)
                        Await DB.ExecuteDTAsyncV2(CN, "spSaveSpreadBook", pList).ConfigureAwait(False)
                    Next
                End If
            End If
        Next
        nextRunDateDeFi = Now.AddMinutes(10)
    End Function

    Private Async Function TransferToReserve(W As ReserveWallet, amount As Decimal, coinCode As String, poolID As Integer, destWallets As IEnumerable(Of ReserveWallet)) As Task(Of Boolean)
        Dim wDest = destWallets.FirstOrDefault(Function(x) x.reserveID = poolID AndAlso x.coinCode.ToLower = coinCode.ToLower AndAlso x.network.ToLower = W.network.ToLower AndAlso x.Preferred > 0 AndAlso Not x.DeFi)
        If wDest Is Nothing Then Return False
        Dim txs = Await Biz.Services.ServiceFactory.GetConsolidationTransactionService().GetPendingConsolidationTransactions().ConfigureAwait(False)
        If txs.FirstOrDefault(Function(x) x.FromWallet.ToLower = W.address.ToLower) IsNot Nothing Then Return False

        Dim customerId = ReservePoolMgr.GetConsolidationCustomerId(poolID)
        Dim dstProfileId = ReservePoolMgr.GetConsolidationDestinationProfileID(poolID)
        Dim amountFiat = Await CoinRates.GetAmountFromCoinAsync(W.coinCode, "USD", amount).ConfigureAwait(False)


        Dim pl1 = ParametersList.Create("id", 0) _
                .Add("customerID", customerId) _
                .Add("type", eTransactionType.Consolidation) _
                .Add("destinationProfileID", dstProfileId) _
                .Add("fromWallet", W.address) _
                .Add("toWallet", wDest.address) _
                .Add("fromCoinCode", W.coinCode) _
                .Add("toCoinCode", W.coinCode) _
                .Add("fromNetwork", W.network) _
                .Add("network", W.network) _
                .Add("transactionSpeeed", eTransferSpeed.Fast) _
                .Add("fromAmount", amount) _
                .Add("fromAmountFixed", True) _ 'now we always use fromAmountFixed=true, even for -100
                .Add("createBy", DBNull.Value) _
                .Add("confirmStatus", eTransactionStatus.Pending) _
                .Add("notes", $"defi wallet consolidation for Pool {poolID}")

        Dim dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pl1.ToArray).ConfigureAwait(False)
        Dim txId = dt.Rows(0).Field(Of Integer)("id")

        Dim pl2 = ParametersList.Create("transactionId", txId) _
                .Add("FromCoinCode", W.coinCode) _
                .Add("fromWalletId", W.ID) _
                .Add("FromWallet", W.address) _
                .Add("ToCoinCode", W.coinCode) _
                .Add("ToWallet", wDest.address) _
                .Add("ToWalletId", wDest.ID) _
                .Add("Network", W.network) _
                .Add("Amount", amount) _
                .Add("ReserveId", poolID) _
                .Add("CustomerId", customerId) _
                .Add("CustomerReserveRuleId", 0) _
                .Add("TransferReason", eTransferReason.ReserveConsolidation) _
                .Add("ConfirmStatus", eTransactionStatus.Pending) _
                .Add("toAmountCoin", amount) _
                .Add("destinationProfileId", dstProfileId)

        dt = Await DB.ExecuteDTAsyncV2(CN, "spSaveConsolidationTransaction", pl2.ToArray()).ConfigureAwait(False)
        Return True
    End Function

    Private Async Function ProcessStep1(I As income) As Task(Of Boolean)
        Dim coin = CoinList.FindCoin(I.coinCode)
        I.coinAmount = Biz.Services.MathUtils.TruncateAmount(I.coinAmount, coin.Decimals)

        Dim pList = ParametersList.Create("@entryType", 2) _
            .Add("@transactionID", DBNull.Value) _
            .Add("@coinCode", I.coinCode) _
            .Add("@coinAmount", I.coinAmount * -1) _
            .Add("@fiatAmount", I.usdAmount) _
            .Add("@exchangeAccountID", I.exchangeAccountID) _
            .Add("@exchangeTaskID", DBNull.Value) _
            .Add("@themeID", I.themeID) _
            .Add("@reserveID", I.reserveID) _
            .Add("@currentStatus", eTransactionStatus.Unknown)
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveSpreadBook", pList)

        I.id = CInt(DT.Rows(0).Item("id"))

        Return True
    End Function

    Private Async Function ProcessStep3(i As income) As Task(Of Boolean)
        Dim coinAmount = i.coinAmount
        Dim coinCode = i.coinCode
        If i.exchangeAccountID > 0 Then
            Dim status = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(i.withdrawTaskId, False)
            If status.Status = ExchangeTaskStatus.StatusCancelled Then
                Logger.Log("SpreadBookHandler.IsWithdrawalFinished", $"Spread Withdrawal failed. taskID: {i.withdrawTaskId} / spreadID: {i.id}")
                Return False
            ElseIf status.Status <> ExchangeTaskStatus.StatusCompleted Then
                Return False
            End If
            coinAmount = status.SentAmount
            coinCode = status.WithdrawCurrency
        End If

        If i.bbBookID > 0 Then
            Return True
        End If

        Dim coin = CoinList.FindCoin(coinCode)
        Dim bbCoin = CoinList.FindCoin(coin.bbCoinCode, "BB")
        Dim requestID = "SpreadMint-" & i.id
        Dim existingBBCoinBook = Await BBCoinProcessor.GetBBCoinBookByRequestID(eBBOpCode.Mint, requestID)
        If existingBBCoinBook Is Nothing Then
            Await BBCoinProcessor.RequestMintCoin(requestID, receivingCustomerId, bbCoin.CoinCode, receivingBBwallet, coinAmount, "SpreadMint-" & i.id)
            Return False
        End If
        If Not existingBBCoinBook.TaskID.HasValue OrElse existingBBCoinBook.TaskID = 0 Then
            Return False
        End If
        i.mintTaskId = existingBBCoinBook.TaskID.Value
        i.bbBookID = existingBBCoinBook.Id

        Dim pl = ParametersList.Create("@id", i.id) _
            .Add("@currentStatus", eTransactionStatus.Processing) _
            .Add("@bbBookID", i.bbBookID)
        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveSpreadBook", pl)

        Return True
    End Function

    Private Async Function ProcessStep4(I As income) As Task(Of Boolean)

        Dim existingBBCoinBook = Await BBCoinProcessor.GetBBCoinBookByID(I.bbBookID)
        If Not BBCoinProcessor.IsFinished(existingBBCoinBook) Then
            Return False
        End If

        Dim isSuccessful = BBCoinProcessor.IsSuccessful(existingBBCoinBook)

        Dim pl = ParametersList.Create("@id", I.id) _
                .Add("@currentStatus", If(isSuccessful, eTransactionStatus.Complete, eTransactionStatus.Cancelled))
        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveSpreadBook", pl)

        If Not isSuccessful Then
            Logger.Log("SpreadBookHandler.ProcessStep4", $"Spread Mint failed. taskID: {I.exchangeTaskID } / spreadID: {I.id} / bbBooID: {I.bbBookID}")
        End If
        Return True
    End Function

    'create withdrawal tasks on exchange if needed
    Private Async Function ProcessStep2(i As income) As Task(Of Boolean)
        'if we do not need to withdraw or already done, return
        If i.exchangeAccountID = 0 OrElse i.withdrawTaskId > 0 Then
            Return True
        End If

        If pool Is Nothing Then
            Dim custService = Biz.Services.ServiceFactory.GetCustomerService()
            Dim dstCustomer = Await custService.GetById(receivingCustomerId)
            pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(dstCustomer.ReserveID)
        End If

        Dim coin = CoinList.FindCoin(i.coinCode)
        Dim defaultWallet = ReservePoolMgr.GetPoolConsolidationWallet(pool, i.coinCode, coin.Network)
        Dim wtId = Await GlobalStaffingCrypto.Crypto.WithdrawFundsV2(i.exchangeAccountID, $"SpreadWithdrawal-{i.id}", defaultWallet.address, i.coinAmount, receivingCustomerId, coin, coin, coin)

        i.withdrawTaskId = wtId
        Dim pl = ParametersList.Create("@id", i.id) _
            .Add("@withdrawTaskId", wtId) _
            .Add("@currentStatus", eTransactionStatus.Pending)
        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveSpreadBook", pl)

        'we return false because we do not want to process next step right now (it will not be ready yet, so its useless)
        'so on next run we return true
        Return False
    End Function

    Private Async Function IsWithdrawalFinished(i As income) As Task(Of Boolean)
        Dim status = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(i.withdrawTaskId, False)
        If status.Status = ExchangeTaskStatus.StatusCompleted Then
            Return True
        Else
            If status.Status = ExchangeTaskStatus.StatusCancelled Then
                Logger.Log("SpreadBookHandler.IsWithdrawalFinished", $"Spread Withdrawal failed. taskID: {i.withdrawTaskId} / spreadID: {i.id}")
            End If
            Return False
        End If
    End Function

    Private Class income
        Public Sub New()

        End Sub

        Public Sub New(r As DataRow)
            coinAmount = CDec(r("coinAmount")) * -1
            coinCode = r("coinCode").ToString
            exchangeAccountID = CInt(r("exchangeAccountID"))
            themeID = CInt(r("themeID"))
            reserveID = CInt(r("reserveID"))
            id = CInt(r("id"))
            exchangeTaskID = GlobalStaffing.Common.ConvertInteger(r("exchangeTaskID"))
            bbBookID = GlobalStaffing.Common.ConvertInteger(r("bbBookID"))
            withdrawTaskId = GlobalStaffing.Common.ConvertInteger(r("withdrawTaskId"))
            mintTaskId = GlobalStaffing.Common.ConvertInteger(r("mintTaskId"))
            currentStatus = DirectCast(GlobalStaffing.Common.ConvertInteger(r("currentStatus")), eTransactionStatus)
        End Sub

        Public Property exchangeAccountID As Integer
        Public Property themeID As Integer
        Public Property reserveID As Integer
        Public Property coinAmount As Decimal
        Public Property coinCode As String
        Public Property usdAmount As Decimal
        Public Property id As Integer
        Public Property exchangeTaskID As Integer
        Public Property bbBookID As Integer
        Public Property withdrawTaskId As Integer
        Public Property mintTaskId As Integer
        Public Property currentStatus As eTransactionStatus

        'Public ReadOnly Property Threshold As Integer
        '    Get
        '        Select Case coinCode.ToUpper
        '            Case "USDC"
        '                Return 100
        '            Case "USDT"
        '                Return 500
        '            Case "DOGE"
        '                Return 800
        '            Case "LTC", "ETH", "BTC"
        '                Return 300
        '            Case "ETC", "ZIL"
        '                Return 100
        '            Case Else
        '                Return 500
        '        End Select
        '    End Get
        'End Property
    End Class
End Class

