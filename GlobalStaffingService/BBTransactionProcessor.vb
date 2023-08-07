Imports System.Configuration
Imports System.Data.SqlClient
Imports System.ServiceModel.Configuration
Imports System.Web.UI.WebControls
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.extListOfCryptoCoin
Imports Zammad.Client.Resources.Internal

Public Class BBTransactionProcessor
    'Protected CustomerID As Integer
    Protected CN As SqlConnection
    Protected T As Transaction
    Public rtList As List(Of ReserveTransaction)
    Public RT As ReserveTransaction
    Protected bbCoin As CryptoCoin
    Protected bbCoinTo As CryptoCoin
    Public rCoin As CryptoCoin
    Protected fromAmountOrig As Decimal
    Protected amount As Decimal
    Protected amountBB As Decimal
    Protected reserveID As Integer
    Protected toAddress As String
    Protected FiatCode As String
    Public SendReserves As Boolean
    Protected themeURL As String
    Protected gasSpeed As String
    Protected fromCoin As CryptoCoin

    Public Sub New(ThemeURL As String, T As Transaction, reserveID As Integer, toAddress As String, FiatCode As String, Optional amount As Decimal = 0, Optional finalDestination As Boolean = True)
        Me.themeURL = ThemeURL
        'CustomerID = T.CustomerID
        CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Me.T = T
        fromAmountOrig = T.fromAmount
        If T.fromAmount < 0 Then
            amountBB = amount
        Else
            amountBB = T.fromAmount
        End If
        If finalDestination Then
            If amount > 0 Then
                Me.amount = amount
            Else
                Me.amount = T.toAmount
            End If
        Else
            Me.amount = amountBB
        End If
        Me.toAddress = toAddress
        Me.reserveID = reserveID
        Me.FiatCode = FiatCode
        Me.bbCoinTo = Nothing
        SendReserves = True

        Select Case T.transactionSpeed
            Case eTransferSpeed.Safe
                gasSpeed = "safeLow"
            Case eTransferSpeed.Normal
                gasSpeed = "average"
            Case eTransferSpeed.Fast
                gasSpeed = "fast"
            Case eTransferSpeed.Urgent
                gasSpeed = "fastest"
            Case Else
                gasSpeed = Nothing
        End Select


        Task.Run(Async Function()
                     Dim coinList = Await CommonHandlerBase.GetCoinList().ConfigureAwait(False)

                     Dim drows = GlobalStaffing.SessionBasket.Apps(T.CustomerID).Select("bankID='" & T.fromAddress & "' and network <> ''")
                     fromCoin = coinList.FindCoin(T.fromCoinCode, T.fromNetwork)
                     Dim tmpCoin = coinList.FindCoin(T.fromCoinCode, drows(0)("network").ToString)
                     If tmpCoin Is Nothing Then tmpCoin = fromCoin
                     bbCoin = coinList.FindCoin(tmpCoin.bbCoinCode, "BB")

                     If bbCoin Is Nothing OrElse Not bbCoin.isbbEthBlockchain Then Throw New ArgumentException("BB coin not found. tID:" & T.id.ToString, "T.fromCoinCode")

                     If finalDestination Then
                         drows = GlobalStaffing.SessionBasket.Apps(T.CustomerID).Select("bankID='" & T.toAddress & "' and network <> ''")
                         Dim toNetwork = If(drows.Length > 0, drows(0)("network").ToString(), T.Network)
                         rCoin = coinList.FindCoin(T.toCoinCode, toNetwork)

                         If Not String.IsNullOrEmpty(T.toWalletBB) Then
                             Dim ignoreToWallBb = False
                             Dim toWallBb = Await WalletPoolMgr.bbWallet(T.toAddress, T.toCoinCode).ConfigureAwait(False)
                             If toWallBb IsNot Nothing Then
                                 Dim customerService = Biz.Services.ServiceFactory.GetCustomerService()
                                 Dim fromCust = Await customerService.GetById(T.CustomerID).ConfigureAwait(False)
                                 Dim toCust = Await customerService.GetById(toWallBb.CustomerID).ConfigureAwait(False)
                                 ignoreToWallBb = ReservePoolMgr.IsWyrePool(fromCust.ReserveID) OrElse ReservePoolMgr.IsWyreReserveNeeded(toCust)
                             End If

                             If Not ignoreToWallBb Then
                                 bbCoinTo = coinList.FindCoin(T.toCoinCode, T.Network)
                                 If bbCoinTo IsNot Nothing AndAlso Not String.IsNullOrEmpty(bbCoinTo.bbCoinCode) Then
                                     bbCoinTo = coinList.FindCoin(bbCoinTo.bbCoinCode, "BB")
                                     toAddress = T.toWalletBB
                                 End If
                             End If
                         End If
                     Else
                         rCoin = tmpCoin
                     End If
                     If rCoin Is Nothing Then Throw New ArgumentException("Coin not found or need exchange service. tID:" & T.id.ToString, "T.toCoinCode")


                     Dim list = Await ReservePoolMgr.GetReserveTransactions(T.id).ConfigureAwait(False)
                     rtList = list.Where(Function(x) x.confirmStatus <> eTransactionStatus.Cancelled AndAlso x.confirmStatus <> eTransactionStatus.Complete).ToList
                     If rtList.Count > 0 Then
                         RT = rtList.First
                     ElseIf list.Count > 0 AndAlso list.Last.confirmStatus = eTransactionStatus.Complete Then
                         rtList.Add(list.Last)
                         RT = list.Last
                     End If
                     If RT IsNot Nothing Then
                         If String.IsNullOrEmpty(toAddress) Then
                             Me.toAddress = RT.toWallet
                         End If
                         If amount = 0 Then
                             Me.amount = RT.amount
                         End If
                     End If

                     'we may use Wyre for reserve transactions
                     'so save rCoin as targetCoin (it will keep real network, e.g. ETH)
                     'and clone it to rCoin, but update Network (it will be WYRE)
                     'we need it in GetOrCreateRT to build proper address prefix (e.g. "ethereum:", "bitcoin:")
                     'targetCoin = rCoin
                     'rCoin = targetCoin.Clone()
                     'rCoin.Network = ReservePoolMgr.GetReserveProviderNetwork(rCoin, Customer)

                 End Function).ConfigureAwait(False).GetAwaiter().GetResult()
    End Sub

    Protected Function CoinNeedsGas(coin As CryptoCoin) As Boolean
        Return coin.isEthBlockchain() OrElse coin.isbbEthBlockchain() OrElse coin.isTronBlockchain()
    End Function

    Private Function GetRequestID(t As Transaction) As String
        Return "BB" & t.id.ToString
    End Function

    Public Async Function Process() As Task(Of eTransactionStatus)

        Dim pList As New List(Of SqlParameter)

        If rtList.Count = 0 AndAlso bbCoinTo Is Nothing Then
            ' Start sequence here (1,2)
            Dim notEnough = False
            Try
                Dim rtr = Await GetOrCreateRT(True).ConfigureAwait(False)
                If rtr IsNot Nothing Then
                    RT = rtr
                End If
            Catch ex As ReserveNotReadyException
                notEnough = True
            End Try
            If notEnough Then
                pList.Clear()
                pList.Add(New SqlParameter("@id", T.id))
                pList.Add(New SqlParameter("@customerID", T.CustomerID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@lastError", "Processing may take up to 1 hour. Preparing " & rCoin.CoinCode & " reserve."))
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                Return eTransactionStatus.Pending
            End If

            Await RT.SaveAsync(CN).ConfigureAwait(False)
            rtList.Add(RT)

            pList.Clear()
            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", T.CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@exchangeState", ExchangeTaskState.PrepareReserve))
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)

            'Return eTransactionStatus.Pending
        End If
        If (rtList.Count = 1 OrElse bbCoinTo IsNot Nothing) AndAlso String.IsNullOrEmpty(T.txIDBB) Then
            ' send BB sequеnce step (3)
            Dim wList = SessionBasket.Apps(T.CustomerID).Select("bankID='" & T.fromAddress & "' and bankName='" & T.fromCoinCode & "' and network = '" & T.fromNetwork & "'").Select(Function(x) New CustomerApp(x, "")).ToList
            If wList.Count = 1 Then
                If bbCoinTo IsNot Nothing AndAlso T.toAmountFixed Then
                    Dim fee = Await SettleReservePoolUsageFee().ConfigureAwait(False)
                    Dim feeCoinAmount As Decimal = Await CoinRates.ConvertAmountAsync(FiatCode, T.fromCoinCode, fee.FeeAmountFiat).ConfigureAwait(False)
                    amountBB += feeCoinAmount
                    Await PendingTransactionHandler.InsertTransactionFeeDetailsAsync(0, T, 0, {New ExchangeService.Fee() With {
                                    .AmountCoin = feeCoinAmount,
                                    .AmountUSD = fee.FeeAmountFiat,
                                    .Coin = T.fromCoinCode,
                                    .ExchangeAccountId = 0,
                                    .FeeType = ExchangeService.FeeType.Conversion}}).ConfigureAwait(False)
                End If

                Dim app = wList(0)
                Dim bal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(app.bbWallet, bbCoin, 0, CryptoExtDataHelper.CreateExtData(T)).ConfigureAwait(False)) / CDec(Math.Pow(10, bbCoin.Decimals))
                If amountBB > bal Then
                    Throw New Exception("Not enough available funds in the source wallet")
                End If

                If PendingTransactionHandler.IsEthReplenishmentAvailable(themeURL, bbCoin) Then
                    Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(themeURL, T, 0, 0, 0, PendingTransactionHandler.EthReplenishment, app.bbWallet, FiatCode, 0, bbCoin, T.toAddress).ConfigureAwait(False)
                End If

                Dim te = Await PendingTransactionHandler.SendAsync(CN, T, 0, 0, 0, app.bbWallet, app.bbSecretKey, Nothing, app.bbSecretKeyID, Nothing, HandlerBase.bbWalletAddress, bbCoin, amountBB * CDec(Math.Pow(10, bbCoin.Decimals)), "fastest", Nothing, False).ConfigureAwait(False)
                If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                    Return eTransactionStatus.Cancelled
                End If
                Await AccountingTakeBB().ConfigureAwait(False)
                T.txIDBB = te.TxID
                T.confirmStatusBB = eTransactionStatus.Processing
                If T.toAmountFixed OrElse T.type > eTransactionType.ExchangeFee Then
                    If te.Amount > 0 Then
                        T.fromAmount = te.Amount / CDec(Math.Pow(10, bbCoin.Decimals))
                    Else
                        T.fromAmount = amountBB
                    End If
                End If
                'If Not T.toAmountFixed Then
                '    T.toAmount = T.fromAmount
                'End If
                If fromAmountOrig <> T.fromAmount Then
                    T.fromAmountFiat = Await GlobalStaffing.CoinRates.ConvertAmountAsync(T.fromCoinCode, FiatCode, T.fromAmount).ConfigureAwait(False)
                End If
                T.toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(rCoin.CoinCode, FiatCode, T.toAmount).ConfigureAwait(False)
                pList.Clear()
                pList.Add(New SqlParameter("@sendTxDate", Now))
                pList.Add(New SqlParameter("@id", T.id))
                pList.Add(New SqlParameter("@customerID", T.CustomerID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@exchangeState", ExchangeTaskState.TransferingBB))
                pList.Add(New SqlParameter("@txIDBB", T.txIDBB))
                pList.Add(New SqlParameter("@confirmStatusBB", T.confirmStatusBB))
                pList.Add(New SqlParameter("@fromAmount", T.fromAmount))

                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                Return eTransactionStatus.Processing
            Else
                Throw New Exception("Source wallet not found tID: " & T.id)
            End If
        ElseIf rtList.Count = 1 OrElse bbCoinTo IsNot Nothing Then
            ' wait BB sequеnce step (4)
            Dim bbdetails = T.Details.LastOrDefault(Function(x) x.txID = T.txIDBB)
            Dim Status As eTransactionStatus = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(New TransferEvent(bbCoin, T.txIDBB), Nothing, bbCoin, 0, CryptoExtDataHelper.CreateExtData(T)).ConfigureAwait(False)
            If Status = eTransactionStatus.Complete Then
                If T.confirmStatusBB <> eTransactionStatus.Complete AndAlso bbdetails IsNot Nothing Then
                    Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, Status, bbdetails).ConfigureAwait(False)
                    pList.Clear()
                    pList.Add(New SqlParameter("@id", T.id))
                    pList.Add(New SqlParameter("@customerID", T.CustomerID))
                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                    pList.Add(New SqlParameter("@confirmStatusBB", eTransactionStatus.Complete))
                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                End If

                If bbdetails IsNot Nothing Then bbdetails.Status = True
                If SendReserves Then
                    If bbCoinTo IsNot Nothing Then
                        Dim pL As New List(Of SqlParameter)
                        pL.Add(New SqlParameter("@customerID", T.CustomerID))
                        pL.Add(New SqlParameter("@parentTransactionID", T.id))
                        pL.Add(New SqlParameter("@txID", T.txIDBB))
                        Dim dtBook = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetBBCoinBook", pL.ToArray).ConfigureAwait(False)
                        Dim rows = dtBook.Select("opCode=1")
                        Dim mintDone As Boolean = False, burnDone As Boolean = False
                        If rows.Length = 0 Then
                            If Not T.toAmountFixed Then
                                Dim fee = Await SettleReservePoolUsageFee().ConfigureAwait(False)
                                Dim feeCoinAmount As Decimal = Await CoinRates.ConvertAmountAsync(FiatCode, T.toCoinCode, fee.FeeAmountFiat).ConfigureAwait(False)
                                T.toAmount -= feeCoinAmount
                                Await PendingTransactionHandler.InsertTransactionFeeDetailsAsync(0, T, 0, {New ExchangeService.Fee() With {
                                    .AmountCoin = feeCoinAmount,
                                    .AmountUSD = fee.FeeAmountFiat,
                                    .Coin = T.toCoinCode,
                                    .ExchangeAccountId = 0,
                                    .FeeType = ExchangeService.FeeType.Conversion}}).ConfigureAwait(False)
                            End If
                            ' Mint coins
                            'Dim taskID = Await GlobalStaffingCrypto.Crypto.MintCoin(bbCoinTo, T.toWalletBB, T.toAmount, "BB" & T.id.ToString()).ConfigureAwait(False)
                            'pList.Clear()
                            'pList.Add(New SqlParameter("@requestID", "BB" & T.id.ToString))
                            'pList.Add(New SqlParameter("@id", -1L))
                            'pList.Add(New SqlParameter("@customerID", T.CustomerID))
                            'pList.Add(New SqlParameter("@opCode", eBBOpCode.Mint))
                            'pList.Add(New SqlParameter("@coinCode", bbCoinTo.CoinCode))
                            'pList.Add(New SqlParameter("@address", T.toWalletBB))
                            'pList.Add(New SqlParameter("@amount", T.toAmount))
                            ''pList.Add(New SqlParameter("@taskID", taskID))
                            'pList.Add(New SqlParameter("@txID", T.txIDBB))
                            ''pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                            'pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                            'pList.Add(New SqlParameter("@parentTransactionID", T.id))

                            Await BBCoinProcessor.RequestMintCoin(GetRequestID(T), T.CustomerID, bbCoinTo.CoinCode, T.toWalletBB, T.toAmount, T.txIDBB, T.id)
                            'Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
                            Dim amountFiat = Await CoinRates.ConvertAmountAsync(T.toCoinCode, FiatCode, T.toAmount).ConfigureAwait(False)
                            pList.Clear()
                            pList.Add(New SqlParameter("@id", T.id))
                            pList.Add(New SqlParameter("@customerID", T.CustomerID))
                            pList.Add(New SqlParameter("@createBy", DBNull.Value))
                            pList.Add(New SqlParameter("@toAmount", T.toAmount))
                            pList.Add(New SqlParameter("@toAmountFiat", amountFiat))
                            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)

                        Else
                            'Dim task = CInt(rows(0)("taskID"))
                            'Dim result = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResult(task).ConfigureAwait(False)
                            'If result.IsFinished AndAlso result.IsSuccessful Then
                            '    pList.Clear()
                            '    pList.Add(New SqlParameter("@id", rows(0)("id")))
                            '    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                            '    pList.Add(New SqlParameter("@opTxId", result.TxId))
                            '    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
                            'ElseIf result.IsFinished AndAlso Not result.IsSuccessful Then
                            '    pList.Clear()
                            '    pList.Add(New SqlParameter("@id", rows(0)("id")))
                            '    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Cancelled))
                            '    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
                            'End If
                            'mintDone = Result.IsFinished
                            mintDone = BBCoinProcessor.IsFinished(rows(0))
                        End If
                        rows = dtBook.Select("opCode=2")
                        If rows.Length = 0 Then
                            ' Burn coins
                            'Dim taskID = Await GlobalStaffingCrypto.Crypto.BurnCoin(bbCoin, HandlerBase.bbWalletAddress, amountBB, "BB" & T.id.ToString()).ConfigureAwait(False)
                            'pList.Clear()
                            'pList.Add(New SqlParameter("@id", -1L))
                            'pList.Add(New SqlParameter("@customerID", T.CustomerID))
                            'pList.Add(New SqlParameter("@opCode", eBBOpCode.Burn))
                            'pList.Add(New SqlParameter("@coinCode", bbCoin.CoinCode))
                            'pList.Add(New SqlParameter("@address", HandlerBase.bbWalletAddress))
                            'pList.Add(New SqlParameter("@amount", amountBB))
                            'pList.Add(New SqlParameter("@taskID", taskID))
                            'pList.Add(New SqlParameter("@txID", T.txIDBB))
                            'pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                            'pList.Add(New SqlParameter("@parentTransactionID", T.id))

                            'Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
                            Await BBCoinProcessor.RequestBurnCoin(GetRequestID(T), T.CustomerID, bbCoinTo.CoinCode, HandlerBase.bbWalletAddress, amountBB, T.txIDBB, T.id)
                        Else
                            'Dim task = CInt(rows(0)("taskID"))
                            'Dim result = Await GlobalStaffingCrypto.Crypto.GetBurnTokensTaskResult(task).ConfigureAwait(False)
                            'If result.IsFinished AndAlso result.IsSuccessful Then
                            '    pList.Clear()
                            '    pList.Add(New SqlParameter("@id", rows(0)("id")))
                            '    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                            '    pList.Add(New SqlParameter("@opTxId", result.TxId))
                            '    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
                            'ElseIf result.IsFinished AndAlso Not result.IsSuccessful Then
                            '    pList.Clear()
                            '    pList.Add(New SqlParameter("@id", rows(0)("id")))
                            '    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Cancelled))
                            '    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
                            'End If
                            'burnDone = result.IsFinished
                            burnDone = BBCoinProcessor.IsFinished(rows(0))
                        End If
                        If mintDone AndAlso burnDone Then

                            If T.toAmountFixed Then
                                Dim amountBBFiat = Await CoinRates.ConvertAmountAsync(T.fromCoinCode, FiatCode, amountBB).ConfigureAwait(False)
                                pList.Clear()
                                pList.Add(New SqlParameter("@id", T.id))
                                pList.Add(New SqlParameter("@customerID", T.CustomerID))
                                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                pList.Add(New SqlParameter("@fromAmount", amountBB))
                                pList.Add(New SqlParameter("@fromAmountFiat", amountBBFiat))
                                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                            End If

                            Return eTransactionStatus.Complete
                        End If
                    ElseIf RT?.confirmStatus = eTransactionStatus.Pending Then

                        pList.Clear()
                        pList.Add(New SqlParameter("@id", T.id))
                        pList.Add(New SqlParameter("@customerID", T.CustomerID))
                        pList.Add(New SqlParameter("@createBy", DBNull.Value))
                        pList.Add(New SqlParameter("@exchangeState", ExchangeTaskState.TransferingReserve))
                        pList.Add(New SqlParameter("@confirmStatusBB", eTransactionStatus.Complete))
                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)

                        ' send reserve sequence step(5)
                        If RT.reserveWalletID = 0 Then
                            Dim wList = SessionBasket.Apps(T.CustomerID).Select("bankID='" & T.fromAddress & "' and bankname='" & rCoin.CoinCode & "' and network='" & rCoin.Network & "'").Select(Function(x) New CustomerApp(x, "")).ToList
                            If wList.Count = 1 Then
                                Dim app = wList(0)

                                'Replenish source wallet with eth for gas if needed before sending coins
                                If PendingTransactionHandler.IsEthReplenishmentAvailable(themeURL, rCoin) Then
                                    Dim ethamount As Decimal = If(rCoin.IsNative, amount, 0)
                                    Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(themeURL, T, 0, 0, 0, PendingTransactionHandler.EthReplenishment, app.bankID, FiatCode, New Numerics.BigInteger(ethamount * CDec(Math.Pow(10, rCoin.Decimals))), rCoin, T.toAddress).ConfigureAwait(False)
                                    If Not rCoin.IsNative AndAlso String.IsNullOrEmpty(id) Then
                                        Return eTransactionStatus.Pending
                                    End If
                                End If

                                Dim te = Await PendingTransactionHandler.SendAsync(CN, T, 0, RT.id, 0, app.bankID, app.SecretKey, app.SignerKey, app.secretKeyID, app.signerKeyID, RT.toWallet, rCoin, RT.amount * CDec(Math.Pow(10, rCoin.Decimals)), gasSpeed, Nothing, False).ConfigureAwait(False)
                                If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                                    Await PendingTransactionHandler.RefundBB(themeURL, T, amountBB, bbCoin, FiatCode).ConfigureAwait(False)
                                    If te?.LastError IsNot Nothing Then
                                        pList.Clear()
                                        pList.Add(New SqlParameter("@id", T.id))
                                        pList.Add(New SqlParameter("@customerID", T.CustomerID))
                                        pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                        pList.Add(New SqlParameter("@lastError", te.LastError.ToString()))
                                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                                    End If
                                    Return eTransactionStatus.Cancelled
                                End If
                                Await AccountingTakeReserve().ConfigureAwait(False)
                                If te.Amount > 0 Then
                                    RT.amount = te.Amount / CDec(Math.Pow(10, rCoin.Decimals)) ' just in case...
                                End If
                                RT.txID = te.TxID
                                RT.confirmStatus = eTransactionStatus.Processing
                                RT.confirmDate = Now
                                Await RT.SaveAsync(CN).ConfigureAwait(False)

                                T.txID = te.TxID
                                pList.Clear()
                                pList.Add(New SqlParameter("@id", T.id))
                                pList.Add(New SqlParameter("@customerID", T.CustomerID))
                                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                pList.Add(New SqlParameter("@txID", te.TxID))
                                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)

                                Return eTransactionStatus.Processing
                            Else
                                Throw New Exception("Source wallet not found tID: " & T.id)
                            End If
                        Else
                            Dim rw = Await ReservePoolMgr.GetReserveWalletAsync(RT.reserveWalletID)
                            'Dim pool = Await ReservePoolMgr.ReservePoolAsync(reserveID, rCoin.CoinCode, rCoin.Network).ConfigureAwait(False)
                            'If pool IsNot Nothing Then
                            'Dim rw = pool.Wallets.FirstOrDefault(Function(x) x.address.ToLower = RT.fromWallet.ToLower)
                            If rw IsNot Nothing Then
                                'Replenish source wallet with eth for gas if needed before sending coins
                                If PendingTransactionHandler.IsEthReplenishmentAvailable(themeURL, rCoin) Then
                                    Dim ethamount As Decimal = If(rCoin.IsNative, amount, 0)
                                    Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(themeURL, T, 0, 0, 0, PendingTransactionHandler.EthReplenishment, rw.address, FiatCode, New Numerics.BigInteger(ethamount * CDec(Math.Pow(10, rCoin.Decimals))), rCoin, T.toAddress).ConfigureAwait(False)
                                    If Not rCoin.IsNative AndAlso String.IsNullOrEmpty(id) Then
                                        Return eTransactionStatus.Pending
                                    End If
                                End If

                                Dim te = Await PendingTransactionHandler.SendAsync(CN, T, 0, RT.id, 0, rw.address, rw.PrivateKey, rw.SignerKey, rw.privateKeyID, rw.signerKeyID, RT.toWallet, rCoin, amount * CDec(Math.Pow(10, rCoin.Decimals)), gasSpeed, Nothing, False, False, "reserveWithdrawal" & T.id.ToString).ConfigureAwait(False)
                                If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                                    Await PendingTransactionHandler.RefundBB(themeURL, T, amountBB, bbCoin, FiatCode).ConfigureAwait(False)
                                    If te?.LastError IsNot Nothing Then
                                        pList.Clear()
                                        pList.Add(New SqlParameter("@id", T.id))
                                        pList.Add(New SqlParameter("@customerID", T.CustomerID))
                                        pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                        pList.Add(New SqlParameter("@lastError", te.LastError.Message))
                                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                                    End If
                                    Return eTransactionStatus.Cancelled
                                End If
                                Await AccountingTakeReserve().ConfigureAwait(False)
                                If te.Amount > 0 Then
                                    RT.amount = te.Amount / CDec(Math.Pow(10, rCoin.Decimals)) ' just in case...
                                End If
                                RT.txID = te.TxID
                                RT.confirmStatus = eTransactionStatus.Processing
                                RT.confirmDate = Now
                                Await RT.SaveAsync(CN).ConfigureAwait(False)

                                T.txID = te.TxID
                                pList.Clear()
                                pList.Add(New SqlParameter("@id", T.id))
                                pList.Add(New SqlParameter("@customerID", T.CustomerID))
                                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                pList.Add(New SqlParameter("@txID", te.TxID))
                                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)

                                Return eTransactionStatus.Processing
                            End If
                            'End If
                            Throw New Exception("Cannot find reserve wallet tID:" & T.id)
                        End If
                    ElseIf RT?.confirmStatus = eTransactionStatus.Processing OrElse RT?.confirmStatus = eTransactionStatus.Complete Then
                        Dim details As TransactionDetail = Nothing
                        Dim TE As TransferEvent = Nothing
                        If T.toCoinCode.ToLower <> "xrp" Then

                            rCoin = rCoin.Clone()
                            If ReservePoolMgr.IsWyrePool(reserveID) Then
                                rCoin.Network = GlobalStaffingCrypto.CryptoCoin.NetworkWyre
                            End If
                            details = T.Details.LastOrDefault(Function(x) x.txID.ToLower = RT.txID.ToLower OrElse (x.fromAmount = RT.amount * CDec(Math.Pow(10, rCoin.Decimals)) AndAlso x.fromCoinCode.ToLower = RT.coinCode.ToLower))
                            TE = New TransferEvent(rCoin, If(details IsNot Nothing, details.txID, RT.txID)) With {.RawTx = details?.rawTx}
                            Dim pk As String = Nothing
                            If Not String.IsNullOrEmpty(details?.privateKeyID) Then
                                pk = Await GlobalStaffing.Common.GetVaultStringAsync(details.privateKeyID).ConfigureAwait(False)
                            End If
                            ' wait reserve sequеnce step (6)
                            Status = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(TE, pk, rCoin, 7, CryptoExtDataHelper.CreateExtData(T)).ConfigureAwait(False)
                            If Status = eTransactionStatus.Unknown OrElse Status = eTransactionStatus.Cancelled Then
                                Dim adjuster = New AdjustTransactionHandler
                                adjuster.CoinList = Await CommonHandlerBase.GetCoinList.ConfigureAwait(False)
                                details = Await adjuster.FindExecutedTransaction(details, T.Details).ConfigureAwait(False)
                                If details IsNot Nothing Then
                                    RT.txID = details.txID
                                    Await RT.SaveAsync(CN).ConfigureAwait(False)
                                    TE.TxID = details.txID
                                    Status = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(TE, pk, rCoin, 7, CryptoExtDataHelper.CreateExtData(T)).ConfigureAwait(False)
                                End If
                            End If
                        ElseIf RT.confirmStatus = eTransactionStatus.Processing AndAlso String.IsNullOrEmpty(RT.txID) = False Then
                            TE = New TransferEvent()
                            TE.TxID = RT.txID
                            Status = eTransactionStatus.Complete
                        End If
                        If Status = eTransactionStatus.Complete Then
                            If details IsNot Nothing Then
                                details.Status = True
                                Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, Status, details).ConfigureAwait(False)
                            End If
                            If RT.burnTaskID = 0 Then

                                Await AccountingTransferComplete().ConfigureAwait(False)

                                ' burn BB sequence step(7)

                                Dim existingBBCoinBook = Await BBCoinProcessor.GetBBCoinBookByRequestID(eBBOpCode.Burn, GetRequestID(T))
                                If existingBBCoinBook Is Nothing Then
                                    Await BBCoinProcessor.RequestBurnCoin(GetRequestID(T), T.CustomerID, bbCoin.CoinCode, HandlerBase.bbWalletAddress, amountBB, If(TE Is Nothing, RT.txID, TE.TxID), T.id)
                                    Return eTransactionStatus.Processing
                                End If
                                If Not existingBBCoinBook.TaskID.HasValue OrElse existingBBCoinBook.TaskID = 0 Then
                                    Return eTransactionStatus.Processing
                                End If
                                'Dim taskID = Await GlobalStaffingCrypto.Crypto.BurnCoin(bbCoin, HandlerBase.bbWalletAddress, amountBB, "BB" & T.id.ToString()).ConfigureAwait(False)
                                'If taskID > 0 Then
                                '    pList.Clear()
                                '    pList.Add(New SqlParameter("@id", -1L))
                                '    pList.Add(New SqlParameter("@customerID", T.CustomerID))
                                '    pList.Add(New SqlParameter("@opCode", eBBOpCode.Burn))
                                '    pList.Add(New SqlParameter("@coinCode", bbCoin.CoinCode))
                                '    pList.Add(New SqlParameter("@address", HandlerBase.bbWalletAddress))
                                '    pList.Add(New SqlParameter("@amount", amountBB))
                                '    pList.Add(New SqlParameter("@taskID", taskID))
                                '    pList.Add(New SqlParameter("@txID", If(TE Is Nothing, RT.txID, TE.TxID)))
                                '    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                                '    pList.Add(New SqlParameter("@parentTransactionID", T.id))

                                '    Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
                                Await AccountingBurnCoin(existingBBCoinBook.Id).ConfigureAwait(False)

                                pList.Clear()
                                pList.Add(New SqlParameter("@id", T.id))
                                pList.Add(New SqlParameter("@customerID", T.CustomerID))
                                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                pList.Add(New SqlParameter("@exchangeState", ExchangeTaskState.BurnBB))
                                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                                'Else
                                '    Throw New Exception("Burn coins task not started tID: " & T.id)
                                'End If
                                RT.burnTaskID = existingBBCoinBook.TaskID
                                RT.confirmDate = Now
                                Await RT.SaveAsync(CN).ConfigureAwait(False)
                                Return eTransactionStatus.Processing
                            Else
                                ' wait burn BB sequence step(8)
                                Dim existingBBCoinBook = Await BBCoinProcessor.GetBBCoinBookByRequestID(eBBOpCode.Burn, GetRequestID(T))
                                'Dim result = Await GlobalStaffingCrypto.Crypto.GetBurnTokensTaskResult(RT.burnTaskID).ConfigureAwait(False)
                                If BBCoinProcessor.IsFinished(existingBBCoinBook) AndAlso Not BBCoinProcessor.IsSuccessful(existingBBCoinBook) Then
                                    'If result.IsFinished AndAlso Not result.IsSuccessful Then
                                    'pList.Clear()
                                    'pList.Add(New SqlParameter("@parentTransactionID", T.id))
                                    'pList.Add(New SqlParameter("@txID", If(TE Is Nothing, RT.txID, TE.TxID)))
                                    'pList.Add(New SqlParameter("@opCode", eBBOpCode.Burn))
                                    'Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetBBCoinBook", pList.ToArray).ConfigureAwait(False)
                                    'If DT.Rows.Count = 1 Then
                                    '    pList.Clear()
                                    '    pList.Add(New SqlParameter("@id", DT.Rows(0)("id")))
                                    '    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Cancelled))
                                    '    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
                                    'End If
                                    pList.Clear()
                                    pList.Add(New SqlParameter("@lastError", "Burn bb coin failed"))
                                    pList.Add(New SqlParameter("@id", T.id))
                                    pList.Add(New SqlParameter("@customerID", T.CustomerID))
                                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                                End If
                                If BBCoinProcessor.IsFinished(existingBBCoinBook) Then
                                    RT.confirmStatus = eTransactionStatus.Complete
                                    RT.confirmDate = Now
                                    Await RT.SaveAsync(CN).ConfigureAwait(False)

                                    'pList.Clear()
                                    'pList.Add(New SqlParameter("@id", T.id))
                                    'pList.Add(New SqlParameter("@customerID", T.CustomerID))
                                    'pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                    'pList.Add(New SqlParameter("@exchangeState", ExchangeTaskState.Complete))
                                    'Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                                    'pList.Clear()
                                    'pList.Add(New SqlParameter("@parentTransactionID", T.id))
                                    'pList.Add(New SqlParameter("@txID", If(TE Is Nothing, RT.txID, TE.TxID)))
                                    'pList.Add(New SqlParameter("@opCode", eBBOpCode.Burn))
                                    'Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetBBCoinBook", pList.ToArray).ConfigureAwait(False)
                                    'If DT.Rows.Count = 1 Then
                                    '    pList.Clear()
                                    '    pList.Add(New SqlParameter("@id", DT.Rows(0)("id")))
                                    '    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                                    '    pList.Add(New SqlParameter("@opTxId", result.TxId))
                                    '    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
                                    'End If

                                    Return eTransactionStatus.Complete
                                End If
                                Return eTransactionStatus.Processing
                            End If
                        ElseIf Status = eTransactionStatus.Cancelled Then
                            Dim lastErr = "Reserve transaction was failed"
                            Try
                                Await PendingTransactionHandler.RefundBB(themeURL, T, amountBB, bbCoin, FiatCode).ConfigureAwait(False)
                            Catch ex As Exception
                                If ex.ToString.IndexOf("Transaction stuck id") < 0 Then
                                    lastErr += ": " & ex.Message
                                End If
                            End Try
                            pList.Clear()
                            pList.Add(New SqlParameter("@lastError", lastErr))
                            pList.Add(New SqlParameter("@id", T.id))
                            pList.Add(New SqlParameter("@customerID", T.CustomerID))
                            pList.Add(New SqlParameter("@createBy", DBNull.Value))
                            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                            Return eTransactionStatus.Cancelled
                        End If
                    End If
                Else 'SendReserves=False
                    'return complete
                    Return eTransactionStatus.Complete
                End If
            ElseIf Status = eTransactionStatus.Cancelled Then
                pList.Clear()
                pList.Add(New SqlParameter("@id", T.id))
                pList.Add(New SqlParameter("@customerID", T.CustomerID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@confirmStatusBB", eTransactionStatus.Cancelled))
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                Await PendingTransactionHandler.FakeRefund(T).ConfigureAwait(False)
                Return eTransactionStatus.Cancelled
            End If
        End If
        Return eTransactionStatus.Processing
    End Function

    Private Async Function SettleReservePoolUsageFee() As Task(Of ReservePoolUsageFee)
        'Dim pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(reserveID).ConfigureAwait(False)
        ''search preffered for the coin
        'Dim preffered = pool.Wallets.FirstOrDefault(Function(x) x.Preferred AndAlso x.coinCode.ToLower = If(T.toAmountFixed, T.fromCoinCode, T.toCoinCode).ToLower AndAlso x.network.ToLower = If(T.toAmountFixed, T.fromNetwork, T.Network).ToLower)
        'If preffered Is Nothing Then
        '    ' preffered not found. then get any wallet for the coin with greatest balance
        '    preffered = pool.Wallets.Where(Function(x) x.coinCode.ToLower = If(T.toAmountFixed, T.fromCoinCode, T.toCoinCode).ToLower AndAlso x.network.ToLower = If(T.toAmountFixed, T.fromNetwork, T.Network).ToLower).OrderByDescending(Function(x) x.Balance).FirstOrDefault()
        '    If preffered Is Nothing Then Throw New Exception("No reserves for target coin")
        'End If
        Dim fee = Await ReservePoolMgr.SettleReservePoolUsageFeeForTransaction(reserveID, T.id, fromCoin, rCoin, T.fromAmount, T.toAmount).ConfigureAwait(False)
        Return fee
    End Function

    Public Async Function CancelRefund() As Task
        If RT IsNot Nothing Then
            If Not String.IsNullOrEmpty(RT.txID) OrElse RT.confirmStatus = eTransactionStatus.Processing OrElse RT.confirmStatus = eTransactionStatus.Complete Then
                'TODO check what to do with completed/incompleted/pending reserve transaction
            Else
                RT.confirmStatus = 3
            End If
            Await RT.SaveAsync(CN).ConfigureAwait(False)
        End If
        If Not String.IsNullOrEmpty(T.txIDBB) Then
            Dim Status As eTransactionStatus = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(New TransferEvent(bbCoin, T.txIDBB), Nothing, bbCoin, 0, CryptoExtDataHelper.CreateExtData(T)).ConfigureAwait(False)
            If Status = eTransactionStatus.Complete Then
                Await PendingTransactionHandler.RefundBB(themeURL, T, amountBB, bbCoin, FiatCode).ConfigureAwait(False)
            ElseIf Status = eTransactionStatus.Processing Then
                'TODO wait completion and then refund
            Else
                T.confirmStatusBB = eTransactionStatus.Cancelled
                Await PendingTransactionHandler.FakeRefund(T.id).ConfigureAwait(False)
            End If
        Else
            Await PendingTransactionHandler.FakeRefund(T.id).ConfigureAwait(False)
        End If
    End Function

    Public Async Function SetReserveTransactionHash(txID As String) As Task(Of Boolean)
        RT.txID = txID
        RT.confirmStatus = eTransactionStatus.Processing
        RT.confirmDate = Now
        Return Await RT.SaveAsync(CN).ConfigureAwait(False)
    End Function

    Private _ReserveWallet As ReserveWallet
    Public ReadOnly Property ReserveWallet As ReserveWallet
        Get
            If _ReserveWallet Is Nothing Then
                If RT.reserveWalletID = 0 Then
                    Dim wList = SessionBasket.Apps(T.CustomerID).Select("bankID='" & T.fromAddress & "'").Select(Function(x) New CustomerApp(x, "")).ToList
                    If wList.Count = 1 Then
                        Dim app = wList(0)
                        _ReserveWallet = New ReserveWallet() With {
                            .address = app.bankID,
                            .coinCode = rCoin.CoinCode,
                            .ID = 0,
                            .network = rCoin.Network,
                            .PendingBalance = RT.amount,
                            .privateKeyID = app.secretKeyID,
                            .ReplenishCustomerID = 0,
                            .ReplenishProfileID = 0,
                            .reserveID = reserveID,
                            .signerKeyID = app.signerKeyID,
                            .WalletBalance = RT.amount
                            }
                    End If
                Else
                    Dim pool = ReservePoolMgr.ReservePoolAsync(reserveID, rCoin.CoinCode, rCoin.Network).GetAwaiter().GetResult
                    If pool IsNot Nothing Then
                        _ReserveWallet = pool.Wallets.FirstOrDefault(Function(x) x.address.ToLower = RT.fromWallet.ToLower)
                    End If
                End If
            End If
            Return _ReserveWallet
        End Get
    End Property

    Public ReadOnly Property ReservePrivateKeyID As String
        Get
            Return ReserveWallet.privateKeyID
        End Get
    End Property

    Public ReadOnly Property ReserveSignerKeyID As String
        Get
            Return ReserveWallet.signerKeyID
        End Get
    End Property

    Protected Async Function AccountingTakeBB() As Task
        Try
            Await AccountingTakeBBImp()
        Catch ex As Exception
            HandlerBase.Logger.Info("Accounting tx: " & T.id.ToString, ex.ToString())
        End Try
    End Function

    Protected Async Function AccountingTakeBBImp() As Task
        Dim ars = ServiceFactory.GetAccountingRegisterService()
        Dim cs = ServiceFactory.GetCoinService()
        Dim aps = ServiceFactory.GetAccountingPlanService()

        Dim wList = SessionBasket.Apps(T.CustomerID).Select("bankID='" & T.fromAddress & "' and network <> ''").Select(Function(x) New CustomerApp(x, "")).ToList

        Dim docMovements = New List(Of AccountingRegisterItem)

        Dim ar = New AccountingRegisterItem With
        {
            .RecorderType = eDocumentType.Transaction,
            .RecorderId = T.id,
            .AccountIdDt = aps.GetByCode("2.2").Id,
            .AccountIdCt = aps.GetByCode("5").Id,
            .CustomerIdDt = Nothing,
            .CustomerIdCt = T.CustomerID,
            .AmountFiat = T.fromAmountFiat,
            .CoinIdDt = (Await cs.GetByCodeAsync(bbCoin.CoinCode)).Id,
            .CoinIdCt = (Await cs.GetByCodeAsync(bbCoin.CoinCode)).Id,
            .AmountCoinDt = amountBB,
            .AmountCoinCt = amountBB,
            .WalletTypeDt = Nothing,
            .WalletIdDt = Nothing,
            .WalletAddressDt = HandlerBase.bbWalletAddress,
            .WalletTypeCt = eWalletType.Application,
            .WalletIdCt = wList(0).ID,
            .WalletAddressCt = T.fromWalletBB,
            .TransferReason = eTransferReason.ClientTransaction,
            .Comment = "AccountingTakeBBImp"
        }

        'Throw New ApplicationException("FIXME")
        ' FIXME! if this is bb->bb transaction, and we used reserve pool, use ReservePoolMgr.GetConsolidationnem.RuCustomerId() for .CustomerIdDt
        ' because we are not sending anything out of the system for customer
        docMovements.Add(ar)

        Dim ar2 = New AccountingRegisterItem With
        {
            .RecorderType = eDocumentType.Transaction,
            .RecorderId = T.id,
            .AccountIdDt = aps.GetByCode("4").Id,
            .AccountIdCt = aps.GetByCode("6").Id,
            .CustomerIdDt = T.CustomerID,
            .CustomerIdCt = T.CustomerID,
            .AmountFiat = T.fromAmountFiat,
            .CoinIdDt = (Await cs.GetByCodeAsync(rCoin.CoinCode)).Id,
            .CoinIdCt = (Await cs.GetByCodeAsync(bbCoin.CoinCode)).Id,
            .AmountCoinDt = T.toAmount, 'we get 0 here. so we will fix this later
            .AmountCoinCt = amountBB,
            .WalletTypeDt = Nothing,
            .WalletIdDt = Nothing,
            .WalletAddressDt = Nothing,
            .WalletTypeCt = eWalletType.Application,
            .WalletIdCt = wList(0).ID,
            .WalletAddressCt = T.fromWalletBB,
            .TransferReason = eTransferReason.ClientTransaction,
            .Comment = "AccountingTakeBBImp"
        }

        docMovements.Add(ar2)
        'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(ar2).ConfigureAwait(False)
        Await ServiceFactory.GetAccountingRegisterService().AddMovementsAsync(docMovements).ConfigureAwait(False)

    End Function

    Protected Async Function AccountingTakeReserve() As Task
        Try
            Await AccountingTakeReserveImp()
        Catch ex As Exception
            HandlerBase.Logger.Info("Accounting tx: " & T.id.ToString, ex.ToString())
        End Try
    End Function

    Protected Async Function AccountingTakeReserveImp() As Task
        Dim consolidationCustomerId = ReservePoolMgr.GetConsolidationCustomerId()

        Dim ars = ServiceFactory.GetAccountingRegisterService()
        Dim cs = ServiceFactory.GetCoinService()
        Dim aps = ServiceFactory.GetAccountingPlanService()

        Dim wList = SessionBasket.Apps(T.CustomerID).Select("bankID='" & T.fromAddress & "' and network <> ''").Select(Function(x) New CustomerApp(x, "")).ToList

        Dim ar = New AccountingRegisterItem With
        {
            .RecorderType = eDocumentType.ReserveTransaction,
            .RecorderId = RT.id,
            .AccountIdDt = aps.GetByCode("3").Id,
            .AccountIdCt = aps.GetByCode("1").Id,
            .CustomerIdDt = T.CustomerID,
            .CustomerIdCt = consolidationCustomerId,
            .AmountFiat = T.fromAmountFiat,
            .CoinIdDt = (Await cs.GetByCodeAsync(rCoin.CoinCode)).Id,
            .CoinIdCt = (Await cs.GetByCodeAsync(rCoin.CoinCode)).Id,
            .AmountCoinDt = RT.amount,
            .AmountCoinCt = RT.amount,
            .WalletTypeDt = Nothing,
            .WalletIdDt = Nothing,
            .WalletAddressDt = RT.toWallet,
            .WalletTypeCt = eWalletType.ReserveWallet,
            .WalletIdCt = RT.reserveWalletID,
            .WalletAddressCt = RT.fromWallet,
            .TransferReason = eTransferReason.ClientTransaction,
            .Comment = "AccountingTakeReserveImp"
        }

        Await ServiceFactory.GetAccountingRegisterService().AddMovementsAsync(ar).ConfigureAwait(False)

    End Function

    Protected Async Function AccountingTransferComplete_Storno4_6(T As Transaction) As Task(Of AccountingRegisterItem)
        ' actual ToAmount may have changed
        Dim ars = ServiceFactory.GetAccountingRegisterService()
        Dim aps = ServiceFactory.GetAccountingPlanService()

        Dim arMoves = Await ars.GetAccountingRegisterMovements(eDocumentType.Transaction, T.id)
        Dim ar46 = arMoves.Where(Function(x) x.AccountIdDt = aps.GetByCode("4").Id AndAlso x.AccountIdCt = aps.GetByCode("6").Id).FirstOrDefault()
        If ar46 Is Nothing Then Return Nothing

        Dim stornoAmount = ar46.AmountCoinDt - T.toAmount
        If stornoAmount = 0 Then Return Nothing

        Dim storno = New AccountingRegisterItem With
        {
            .RecorderType = ar46.RecorderType,
            .RecorderId = ar46.RecorderId,
            .AccountIdDt = ar46.AccountIdDt,
            .AccountIdCt = ar46.AccountIdCt,
            .CustomerIdDt = ar46.CustomerIdDt,
            .CustomerIdCt = ar46.CustomerIdCt,
            .AmountFiat = 0,
            .CoinIdDt = ar46.CoinIdDt,
            .CoinIdCt = ar46.CoinIdCt,
            .AmountCoinDt = -stornoAmount,
            .AmountCoinCt = 0,
            .WalletTypeDt = ar46.WalletTypeDt,
            .WalletIdDt = ar46.WalletIdDt,
            .WalletAddressDt = ar46.WalletAddressDt,
            .WalletTypeCt = ar46.WalletTypeCt,
            .WalletIdCt = ar46.WalletIdCt,
            .WalletAddressCt = ar46.WalletAddressCt,
            .TransferReason = ar46.TransferReason,
            .Comment = "AccountingTransferComplete_Storno4_6"
        }
        Return storno
        'Await ServiceFactory.GetAccountingRegisterService().AddMovementsAsync(storno).ConfigureAwait(False)
    End Function

    Protected Async Function AccountingTransferComplete() As Task
        Try
            Await AccountingTransferCompleteImp()
        Catch ex As Exception
            HandlerBase.Logger.Info("Accounting tx: " & T.id.ToString, ex.ToString())
        End Try
    End Function

    Private Async Function GetFeeDetails(id As Integer) As Task(Of List(Of ExchangeFeeAmount))
        Dim pl = ParametersList.Create("@transactionID", id)
        Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetTransactionFeeDetails", pl.ToArray())
        Return ds.Tables(1).Select().Select(Function(x) New ExchangeFeeAmount(x)).ToList()
    End Function

    Protected Async Function AccountingTransferCompleteImp() As Task
        Dim ars = ServiceFactory.GetAccountingRegisterService()
        Dim cs = ServiceFactory.GetCoinService()
        Dim aps = ServiceFactory.GetAccountingPlanService()

        Dim wList = SessionBasket.Apps(T.CustomerID).Select("bankID='" & T.fromAddress & "' and network <> ''").Select(Function(x) New CustomerApp(x, "")).ToList

        Dim docMovements = New List(Of AccountingRegisterItem)()

        'if we already were here, exit
        Dim arMovesByTx = Await ars.GetAccountingRegisterMovements(eDocumentType.Transaction, T.id)
        If arMovesByTx.Any(Function(x) x.AccountIdDt = aps.GetByCode("9").Id) Then Return

        Dim storno46 = Await AccountingTransferComplete_Storno4_6(T)
        If storno46 IsNot Nothing Then docMovements.Add(storno46)


        Dim arMoves = Await ars.GetAccountingRegisterMovements(eDocumentType.ReserveTransaction, RT.id)
        Dim arm = arMoves.LastOrDefault(Function(x) x.AccountIdDt = aps.GetByCode("3").Id AndAlso x.AccountIdCt = aps.GetByCode("1").Id)
        Dim td = T.Details.FirstOrDefault(Function(x) x.Status.HasValue AndAlso x.Status = True AndAlso x.isGas = False AndAlso x.reserveID = RT.id)
        Dim change = 0D
        If arm IsNot Nothing Then
            change = arm.AmountCoinCt - td.fromAmount / CDec(Math.Pow(10, rCoin.Decimals))
            If change <> 0 Then
                Dim changeFiat = arm.AmountFiat / arm.AmountCoinCt * change
                Dim storno = New AccountingRegisterItem With
                {
                    .RecorderType = arm.RecorderType,
                    .RecorderId = arm.RecorderId,
                    .AccountIdDt = arm.AccountIdDt,
                    .AccountIdCt = arm.AccountIdCt,
                    .CustomerIdDt = arm.CustomerIdDt,
                    .CustomerIdCt = arm.CustomerIdCt,
                    .AmountFiat = -changeFiat,
                    .CoinIdDt = arm.CoinIdDt,
                    .CoinIdCt = arm.CoinIdCt,
                    .AmountCoinDt = -change,
                    .AmountCoinCt = -change,
                    .WalletTypeDt = arm.WalletTypeDt,
                    .WalletIdDt = arm.WalletIdDt,
                    .WalletAddressDt = arm.WalletAddressDt,
                    .WalletTypeCt = arm.WalletTypeCt,
                    .WalletIdCt = arm.WalletIdCt,
                    .WalletAddressCt = arm.WalletAddressCt,
                    .TransferReason = arm.TransferReason,
                    .Comment = "AccountingTransferCompleteImp"
                }
                'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(storno)
                docMovements.Add(storno)
            End If
        End If

        Dim ar = New AccountingRegisterItem With
        {
            .RecorderType = eDocumentType.ReserveTransaction,
            .RecorderId = RT.id,
            .AccountIdDt = aps.GetByCode("6").Id,
            .AccountIdCt = aps.GetByCode("3").Id,
            .CustomerIdDt = T.CustomerID,
            .CustomerIdCt = T.CustomerID,
            .AmountFiat = T.fromAmountFiat,
            .CoinIdDt = (Await cs.GetByCodeAsync(bbCoin.CoinCode)).Id,
            .CoinIdCt = (Await cs.GetByCodeAsync(rCoin.CoinCode)).Id,
            .AmountCoinDt = amountBB,
            .AmountCoinCt = RT.amount,
            .WalletTypeDt = eWalletType.Application,
            .WalletIdDt = wList(0).ID,
            .WalletAddressDt = T.fromWalletBB,
            .WalletTypeCt = If(RT.reserveWalletID > 0, eWalletType.ReserveWallet, eWalletType.Application),
            .WalletIdCt = If(RT.reserveWalletID > 0, RT.reserveWalletID, wList(0).ID),
            .WalletAddressCt = T.toAddress,
            .TransferReason = eTransferReason.ClientTransaction,
            .Comment = "AccountingTransferCompleteImp"
        }
        'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(ar).ConfigureAwait(False)
        docMovements.Add(ar)

        'why arm may be nothing here? we didn't take real money?
        ' TODO: for 3->7 we should use correct address for WalletAddressCt
        If arm IsNot Nothing Then
            Dim ar2 = New AccountingRegisterItem With
            {
                .RecorderType = eDocumentType.ReserveTransaction,
                .RecorderId = RT.id,
                .AccountIdDt = aps.GetByCode("7").Id,
                .AccountIdCt = If(rCoin.IsNative, aps.GetByCode("3").Id, aps.GetByCode("1").Id),
                .CustomerIdDt = arm.CustomerIdDt,
                .CustomerIdCt = arm.CustomerIdCt,
                .AmountFiat = td.GasFiat,
                .CoinIdDt = Nothing,
                .CoinIdCt = (Await cs.GetByCodeAsync(rCoin.NativeCoinCode)).Id,
                .AmountCoinDt = 0,
                .AmountCoinCt = td.GasUsed,
                .WalletTypeDt = If(RT.reserveWalletID > 0, eWalletType.ReserveWallet, eWalletType.Application),
                .WalletIdDt = If(RT.reserveWalletID > 0, RT.reserveWalletID, wList(0).ID),
                .WalletAddressDt = RT.fromWallet,
                .WalletTypeCt = arm.WalletTypeCt,
                .WalletIdCt = arm.WalletIdCt,
                .WalletAddressCt = arm.WalletAddressCt,
                .TransferReason = eTransferReason.Gas,
                .Comment = "AccountingTransferCompleteImp"
            }
            'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(ar2).ConfigureAwait(False)
            docMovements.Add(ar2)
        End If


        Dim aF = (Await ReservePoolMgr.SettleReservePoolUsageFeeForTransaction(reserveID, T.id, fromCoin, rCoin, T.fromAmount, RT.amount).ConfigureAwait(False)).FeeAmountFiat
        If aF > 0 Then
            Dim ar3 = New AccountingRegisterItem With
            {
                .RecorderType = eDocumentType.Transaction,
                .RecorderId = T.id,
                .AccountIdDt = aps.GetByCode("8").Id,
                .AccountIdCt = aps.GetByCode("7").Id,
                .CustomerIdDt = T.CustomerID,
                .CustomerIdCt = Nothing,
                .AmountFiat = aF,
                .CoinIdDt = Nothing,
                .CoinIdCt = Nothing,
                .AmountCoinDt = 0,
                .AmountCoinCt = 0,
                .WalletTypeDt = Nothing,
                .WalletIdDt = Nothing,
                .WalletAddressDt = Nothing,
                .WalletTypeCt = Nothing,
                .WalletIdCt = Nothing,
                .WalletAddressCt = Nothing,
                .TransferReason = eTransferReason.ReservePoolUsageFee,
                .Comment = "AccountingTransferCompleteImp"
            }
            'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(ar3).ConfigureAwait(False)
            docMovements.Add(ar3)

            If aF <> 0 Then
                Await PendingTransactionHandler.InsertTransactionFeeAsync(T.CustomerID, T.id, 0, -aF, aF * -1, eTransactrionFeeType.Transaction, T.txID, 0, 0).ConfigureAwait(False)
            End If
        End If

        Dim gasFeeFiat As Decimal = 0
        If T.toAddress.ToLower().Contains("card:") Then
            Dim feeDetails = Await GetFeeDetails(T.id)
            Dim gasFee = feeDetails.FirstOrDefault(Function(x) x.TypeId = eExchangeFeeType.Network)
            If gasFee IsNot Nothing Then
                Dim ar6 = New AccountingRegisterItem With
                {
                    .RecorderType = eDocumentType.Transaction,
                    .RecorderId = T.id,
                    .AccountIdDt = aps.GetByCode("8").Id,
                    .AccountIdCt = aps.GetByCode("7").Id,
                    .CustomerIdDt = T.CustomerID,
                    .CustomerIdCt = Nothing,
                    .AmountFiat = gasFee.Amount,
                    .CoinIdDt = Nothing,
                    .CoinIdCt = Nothing,
                    .AmountCoinDt = 0,
                    .AmountCoinCt = 0,
                    .WalletTypeDt = Nothing,
                    .WalletIdDt = Nothing,
                    .WalletAddressDt = Nothing,
                    .WalletTypeCt = Nothing,
                    .WalletIdCt = Nothing,
                    .WalletAddressCt = Nothing,
                    .TransferReason = eTransferReason.Gas,
                    .Comment = "AccountingTransferCompleteImp"
                }
                docMovements.Add(ar6)
                gasFeeFiat = gasFee.Amount
            End If
        End If

        If td IsNot Nothing AndAlso td.GasFiat > 0 AndAlso gasFeeFiat = 0 Then
            Dim ar4 = New AccountingRegisterItem With
            {
                .RecorderType = eDocumentType.Transaction,
                .RecorderId = T.id,
                .AccountIdDt = aps.GetByCode("8").Id,
                .AccountIdCt = aps.GetByCode("7").Id,
                .CustomerIdDt = T.CustomerID,
                .CustomerIdCt = Nothing,
                .AmountFiat = td.GasFiat,
                .CoinIdDt = Nothing,
                .CoinIdCt = Nothing,
                .AmountCoinDt = 0,
                .AmountCoinCt = 0,
                .WalletTypeDt = Nothing,
                .WalletIdDt = Nothing,
                .WalletAddressDt = Nothing,
                .WalletTypeCt = Nothing,
                .WalletIdCt = Nothing,
                .WalletAddressCt = Nothing,
                .TransferReason = eTransferReason.Gas,
                .Comment = "AccountingTransferCompleteImp"
            }
            docMovements.Add(ar4)
            gasFeeFiat = td.GasFiat
        End If

        ' TODO: filedFee should be here
        Dim ar5 = New AccountingRegisterItem With
        {
            .RecorderType = eDocumentType.Transaction,
            .RecorderId = T.id,
            .AccountIdDt = aps.GetByCode("9").Id,
            .AccountIdCt = aps.GetByCode("8").Id,
            .CustomerIdDt = T.CustomerID,
            .CustomerIdCt = T.CustomerID,
            .AmountFiat = aF + gasFeeFiat,
            .CoinIdDt = Nothing,
            .CoinIdCt = Nothing,
            .AmountCoinDt = 0,
            .AmountCoinCt = 0,
            .WalletTypeDt = Nothing,
            .WalletIdDt = Nothing,
            .WalletAddressDt = Nothing,
            .WalletTypeCt = Nothing,
            .WalletIdCt = Nothing,
            .WalletAddressCt = Nothing,
            .TransferReason = eTransferReason.CustomerFee,
            .Comment = "AccountingTransferCompleteImp"
        }
        'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(ar5).ConfigureAwait(False)
        docMovements.Add(ar5)

        Await ServiceFactory.GetAccountingRegisterService().AddMovementsAsync(docMovements).ConfigureAwait(False)
    End Function

    Public Async Function GetOrCreateRT(Optional lockAmount As Boolean = False) As Task(Of ReserveTransaction)
        Dim ret As ReserveTransaction = RT
        If RT IsNot Nothing Then Return RT
        Dim toCoinBalance As Decimal = 0
        Dim drows = GlobalStaffing.SessionBasket.Apps(T.CustomerID).Select("bankID='" & T.fromAddress & "' and network <> ''")
        If drows.Any() Then

            Dim R = drows.FirstOrDefault(Function(x) rCoin.CoinCode.ToLower() = x("bankName").ToString().ToLower() AndAlso rCoin.Network.ToLower() = x("network").ToString().ToLower())
            If R IsNot Nothing Then
                toCoinBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(T.fromAddress, rCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, rCoin.Decimals))
            End If
        End If

        Dim useWyreReserve = ReservePoolMgr.IsWyrePool(reserveID)

        If amount > toCoinBalance AndAlso Not useWyreReserve Then
            Dim notEnough = False
            Dim forceConsolidation = T.transactionSpeed = eTransferSpeed.Immediate OrElse (Now - T.createDate).TotalMinutes >= 60
            Dim list = Await ReservePoolMgr.GetReserveV2(T.CustomerID, reserveID, rCoin.CoinCode, rCoin.Network, amount, amount, lockAmount, T.id, T.profileID, forceConsolidation).ConfigureAwait(False)
            If list Is Nothing OrElse list.Count <> 1 Then
                If list IsNot Nothing AndAlso lockAmount Then
                    For Each R In list
                        R.Transaction.confirmStatus = eTransactionStatus.Cancelled
                        R.Transaction.confirmDate = Now
                        Await R.Transaction.SaveAsync(CN).ConfigureAwait(False)
                    Next
                End If
                Throw New Exception("Not enough reserve to execute reserve transaction tID: " & T.id)
            Else
                If lockAmount Then
                    list(0).Transaction.toWallet = toAddress
                    list(0).Transaction.confirmStatus = eTransactionStatus.Pending
                    ret = list(0).Transaction
                Else
                    ret = New ReserveTransaction With {
                                        .amount = amount,
                                        .coinCode = rCoin.CoinCode,
                                        .confirmDate = Now,
                                        .confirmStatus = eTransactionStatus.Pending,
                                        .customerID = T.CustomerID,
                                        .fromWallet = list(0).Wallet.address,
                                        .id = -1,
                                        .parentTransactionID = T.id,
                                        .reserveWalletID = list(0).Wallet.ID,
                                        .toWallet = toAddress
                                        }
                End If
            End If
        Else
            Dim wList = SessionBasket.Apps(T.CustomerID).Select("bankID='" & T.fromAddress & "' and bankname='" & rCoin.CoinCode & "' and network = '" & rCoin.Network & "'").Select(Function(x) New CustomerApp(x, "")).ToList
            If useWyreReserve OrElse wList.Count = 1 Then
                ret = New ReserveTransaction With {
                                        .amount = amount,
                                        .coinCode = rCoin.CoinCode,
                                        .confirmDate = Now,
                                        .confirmStatus = eTransactionStatus.Pending,
                                        .customerID = T.CustomerID,
                                        .fromWallet = T.fromAddress,
                                        .id = -1,
                                        .parentTransactionID = T.id,
                                        .reserveWalletID = 0,
                                        .toWallet = toAddress
                                        }
            Else ' wList.Count<>1
                Throw New Exception("Source wallet not found")
            End If
        End If
        Return ret
    End Function

    Protected Async Function AccountingBurnCoin(bbRow As Integer) As Task
        Try
            Await AccountingBurnCoinImp(bbRow)
        Catch ex As Exception
            HandlerBase.Logger.Info("Accounting tx: " & T.id.ToString, ex.ToString())
        End Try
    End Function

    Protected Async Function AccountingBurnCoinImp(bbRow As Integer) As Task
        Dim ars = ServiceFactory.GetAccountingRegisterService()
        Dim cs = ServiceFactory.GetCoinService()
        Dim aps = ServiceFactory.GetAccountingPlanService()


        Dim ar = New AccountingRegisterItem With
        {
            .RecorderType = eDocumentType.BBCoinBook,
            .RecorderId = bbRow,
            .AccountIdDt = aps.GetByCode("2").Id,
            .AccountIdCt = aps.GetByCode("2.2").Id,
            .CustomerIdDt = Nothing,
            .CustomerIdCt = Nothing,
            .AmountFiat = T.fromAmountFiat,
            .CoinIdDt = (Await cs.GetByCodeAsync(bbCoin.CoinCode)).Id,
            .CoinIdCt = (Await cs.GetByCodeAsync(bbCoin.CoinCode)).Id,
            .AmountCoinDt = amountBB,
            .AmountCoinCt = amountBB,
            .WalletTypeDt = Nothing,
            .WalletIdDt = Nothing,
            .WalletAddressDt = Nothing,
            .WalletTypeCt = Nothing,
            .WalletIdCt = Nothing,
            .WalletAddressCt = HandlerBase.bbWalletAddress,
            .TransferReason = eTransferReason.SystemTransaction,
            .Comment = "AccountingBurnCoinImp"
        }

        Await ServiceFactory.GetAccountingRegisterService().AddMovementsAsync(ar).ConfigureAwait(False)
    End Function

    Private Function FindWallet(address As String, coinCode As String, network As String) As CustomerApp
        Dim w = SessionBasket.Apps(T.CustomerID).Select("bankID='" & T.fromAddress & "' and bankName='" & T.fromCoinCode & "' and network = '" & T.fromNetwork & "'") _
            .Select(Function(x) New CustomerApp(x, "")) _
            .FirstOrDefault()
        Return w
    End Function
End Class
