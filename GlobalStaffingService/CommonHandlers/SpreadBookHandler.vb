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

    Protected Overrides Async Function RunAsync() As Task
        If DateTime.Now < nextRunDate Then Return

        Dim ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetSpreadBook", Nothing)

        Dim newIncomes = ds.Tables(0).Select.Select(Function(x)
                                                        Return New income With {.coinAmount = CDec(x("coinAmount")),
                                                                                .coinCode = x("coinCode").ToString,
                                                                                .exchangeAccountID = CInt(x("exchangeAccountID")),
                                                                                .themeID = CInt(x("themeID"))}
                                                    End Function).ToList

        Dim incomes = ds.Tables(1).Select.Select(Function(x) New income(x)).ToList()

        For Each i In newIncomes
            i.usdAmount = Await GlobalStaffing.CoinRates.ConvertAmountAsync(i.coinCode, "USD", i.coinAmount)
            If i.usdAmount > 500 Then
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

        'if we didn't have any incomes, do not run handler for next 12 hrs
        'handler will work every 12 hrs
        If Not incomes.Any() Then
            nextRunDate = DateTime.Now.AddHours(12)
        End If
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
        'i.mintTaskId = Await GlobalStaffingCrypto.Crypto.MintCoin(bbCoin, receivingBBwallet, coinAmount, "SpreadMint-" & i.id)
        'I.exchangeTaskID = I.mintTaskId

        'Dim pl = ParametersList.Create("@id", -1L) _
        '    .Add("@customerID", receivingCustomerId) _
        '    .Add("@opCode", 1) _ 'eBBOpCode.Mint
        '    .Add("@coinCode", bbCoin.CoinCode) _
        '    .Add("@address", receivingBBwallet) _
        '    .Add("@amount", coinAmount) _
        '    .Add("@taskID", i.mintTaskId) _
        '    .Add("@txID", "SpreadMint-" & i.id) _
        '    .Add("@confirmStatus", eTransactionStatus.Processing)
        'Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pl)
        'i.bbBookID = CInt(DT.Rows(0)("id"))
        i.bbBookID = existingBBCoinBook.Id

        Dim pl = ParametersList.Create("@id", i.id) _
            .Add("@currentStatus", eTransactionStatus.Processing) _
            .Add("@bbBookID", i.bbBookID)
        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveSpreadBook", pl)

        Return True
    End Function

    Private Async Function ProcessStep4(I As income) As Task(Of Boolean)
        'Dim resp = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResult(I.mintTaskId)

        'If Not resp.IsFinished Then
        '    Return False
        'End If

        Dim existingBBCoinBook = Await BBCoinProcessor.GetBBCoinBookByID(I.bbBookID)
        If Not BBCoinProcessor.IsFinished(existingBBCoinBook) Then
            Return False
        End If

        Dim isSuccessful = BBCoinProcessor.IsSuccessful(existingBBCoinBook)

        'Dim pList As New List(Of SqlParameter)
        'pList.Add(New SqlParameter("@id", I.bbBookID))
        'pList.Add(New SqlParameter("@confirmStatus", If(resp.IsSuccessful, eTransactionStatus.Complete, eTransactionStatus.Cancelled)))
        'pList.Add(New SqlParameter("@opTxId", resp.TxId))
        'Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray)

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
            id = CInt(r("id"))
            exchangeTaskID = GlobalStaffing.Common.ConvertInteger(r("exchangeTaskID"))
            bbBookID = GlobalStaffing.Common.ConvertInteger(r("bbBookID"))
            withdrawTaskId = GlobalStaffing.Common.ConvertInteger(r("withdrawTaskId"))
            mintTaskId = GlobalStaffing.Common.ConvertInteger(r("mintTaskId"))
            currentStatus = DirectCast(GlobalStaffing.Common.ConvertInteger(r("currentStatus")), eTransactionStatus)
        End Sub

        Public Property exchangeAccountID As Integer
        Public Property themeID As Integer
        Public Property coinAmount As Decimal
        Public Property coinCode As String
        Public Property usdAmount As Decimal
        Public Property id As Integer
        Public Property exchangeTaskID As Integer
        Public Property bbBookID As Integer
        Public Property withdrawTaskId As Integer
        Public Property mintTaskId As Integer
        Public Property currentStatus As eTransactionStatus
    End Class
End Class

