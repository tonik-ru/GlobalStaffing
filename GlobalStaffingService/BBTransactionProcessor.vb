Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.extListOfCryptoCoin

Public Class BBTransactionProcessor
    'Protected CustomerID As Integer
    Protected CN As SqlConnection
    Protected T As Transaction
    Public rtList As List(Of ReserveTransaction)
    Public RT As ReserveTransaction
    Protected bbCoin As CryptoCoin
    Public rCoin As CryptoCoin
    Protected amount As Decimal
    Protected reserveID As Integer
    Protected toAddress As String
    Protected FiatCode As String
    Public SendReserves As Boolean

    Public Sub New(T As Transaction, reserveID As Integer, toAddress As String, FiatCode As String, Optional amount As Decimal = 0)
        'CustomerID = T.CustomerID
        CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Me.T = T
        If amount > 0 Then
            Me.amount = amount
        Else
            Me.amount = T.toAmount
        End If
        Me.toAddress = toAddress
        Me.reserveID = reserveID
        Me.FiatCode = FiatCode
        SendReserves = True

        Task.Run(Async Function()
                     Dim coinList = Await CommonHandlerBase.GetCoinList().ConfigureAwait(False)
                     Dim drows = GlobalStaffing.SessionBasket.Apps(T.CustomerID).Select("bankID=""" & T.fromAddress & """")
                     If drows.Length > 0 Then
                         rCoin = coinList.FindCoin(T.fromCoinCode, drows(0)("network").ToString)
                     Else
                         rCoin = coinList.FindCoin(T.fromCoinCode, T.Network)
                     End If
                     If rCoin Is Nothing Then Throw New ArgumentException("Coin not found or need exchange service. tID:" & T.id.ToString, "T.fromCoinCode")

                     bbCoin = coinList.FindCoin(rCoin.bbCoinCode, "BB")
                     If bbCoin Is Nothing OrElse Not bbCoin.isbbEthBlockchain Then Throw New ArgumentException("BB coin not found. tID:" & T.id.ToString, "T.fromCoinCode")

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
                 End Function).ConfigureAwait(False).GetAwaiter().GetResult()
    End Sub

    Public Async Function Process() As Task(Of eTransactionStatus)

        Dim pList As New List(Of SqlParameter)

        If rtList.Count = 0 Then
            ' Start sequence here (1,2)
            Dim toCoinBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(T.fromAddress, rCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, rCoin.Decimals))
            If amount > toCoinBalance Then
                Dim list = Await ReservePoolMgr.GetReserve(T.CustomerID, reserveID, rCoin.CoinCode, rCoin.Network, amount, amount, True, T.id).ConfigureAwait(False)
                If list Is Nothing OrElse list.Count <> 1 Then
                    If list IsNot Nothing Then
                        For Each R In list
                            R.Transaction.confirmStatus = eTransactionStatus.Cancelled
                            R.Transaction.confirmDate = Now
                            Await R.Transaction.SaveAsync(CN).ConfigureAwait(False)
                        Next
                    End If
                    Throw New Exception("Not enough reserve to execute reserve transaction tID: " & T.id)
                Else
                    list(0).Transaction.toWallet = toAddress
                    list(0).Transaction.confirmStatus = eTransactionStatus.Pending
                    RT = list(0).Transaction
                End If
            Else
                Dim wList = SessionBasket.Apps(T.CustomerID).Select("bankID='" & T.fromAddress & "'").Select(Function(x) New CustomerApp(x, "")).ToList
                If wList.Count = 1 Then
                    RT = New ReserveTransaction With {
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
        If rtList.Count = 1 AndAlso String.IsNullOrEmpty(T.txIDBB) Then
            ' send BB sequеnce step (3)
            Dim wList = SessionBasket.Apps(T.CustomerID).Select("bankID='" & T.fromAddress & "'").Select(Function(x) New CustomerApp(x, "")).ToList
            If wList.Count = 1 Then
                Dim app = wList(0)
                Dim bal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(app.bbWallet, bbCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, bbCoin.Decimals))
                If amount > bal Then
                    Throw New Exception("Not enough available balance on source wallet")
                End If

                If PendingTransactionHandler.isEthReplenishmentAvailable Then
                    Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(T, 0, 0, 0, PendingTransactionHandler.EthReplenishment, app.bbWallet, FiatCode, 0, bbCoin, T.toAddress).ConfigureAwait(False)
                End If

                Dim te = Await PendingTransactionHandler.SendAsync(CN, T, 0, 0, 0, app.bbWallet, app.bbSecretKey, Nothing, app.bbSecretKeyID, Nothing, HandlerBase.bbWalletAddress, bbCoin, amount * CDec(Math.Pow(10, bbCoin.Decimals)), "fastest", Nothing, False).ConfigureAwait(False)
                If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                    Return eTransactionStatus.Cancelled
                End If
                T.txIDBB = te.TxID
                T.confirmStatusBB = eTransactionStatus.Processing
                If T.toAmountFixed OrElse T.type > eTransactionType.ExchangeFee Then
                    T.fromAmount = amount / CDec(Math.Pow(10, bbCoin.Decimals))
                End If
                If Not T.toAmountFixed Then
                    T.toAmount = T.fromAmount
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

                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                Return eTransactionStatus.Processing
            Else
                Throw New Exception("Source wallet not found tID: " & T.id)
            End If
        ElseIf rtList.Count = 1 Then
            ' wait BB sequеnce step (4)
            Dim Status As eTransactionStatus = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(New TransferEvent(bbCoin, T.txIDBB), Nothing, bbCoin, 0).ConfigureAwait(False)
            If Status = eTransactionStatus.Complete Then
                If SendReserves Then

                    If RT.confirmStatus = eTransactionStatus.Pending Then

                        pList.Clear()
                        pList.Add(New SqlParameter("@id", T.id))
                        pList.Add(New SqlParameter("@customerID", T.CustomerID))
                        pList.Add(New SqlParameter("@createBy", DBNull.Value))
                        pList.Add(New SqlParameter("@exchangeState", ExchangeTaskState.TransferingReserve))
                        pList.Add(New SqlParameter("@confirmStatusBB", eTransactionStatus.Complete))
                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)

                        Dim gasSpeed = "Special" & T.id.ToString()
                        If GlobalStaffingCrypto.Crypto.RecommendedGasPrice(gasSpeed) = 0 Then
                            gasSpeed = Nothing
                        End If

                        ' send reserve sequence step(5)
                        If RT.reserveWalletID = 0 Then
                            Dim wList = SessionBasket.Apps(T.CustomerID).Select("bankID='" & T.fromAddress & "'").Select(Function(x) New CustomerApp(x, "")).ToList
                            If wList.Count = 1 Then
                                Dim app = wList(0)

                                'Replenish source wallet with eth for gas if needed before sending coins
                                If PendingTransactionHandler.isEthReplenishmentAvailable Then
                                    Dim ethamount As Decimal = If(rCoin.CoinCode.ToLower = "eth", amount, 0)
                                    Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(T, 0, 0, 0, PendingTransactionHandler.EthReplenishment, app.bankID, FiatCode, New Numerics.BigInteger(ethamount * CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))), rCoin, T.toAddress).ConfigureAwait(False)
                                    If rCoin.CoinCode.ToLower <> "btc" AndAlso rCoin.CoinCode.ToLower <> "eth" AndAlso String.IsNullOrEmpty(id) Then
                                        Return eTransactionStatus.Pending
                                    End If
                                End If

                                Dim te = Await PendingTransactionHandler.SendAsync(CN, T, 0, RT.id, 0, app.bankID, app.SecretKey, app.SignerKey, app.secretKeyID, app.signerKeyID, RT.toWallet, rCoin, RT.amount * CDec(Math.Pow(10, rCoin.Decimals)), gasSpeed, Nothing, False).ConfigureAwait(False)
                                If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                                    Await PendingTransactionHandler.RefundBB(T, amount, bbCoin, FiatCode).ConfigureAwait(False)
                                    If te?.LastError IsNot Nothing Then
                                        pList.Clear()
                                        pList.Add(New SqlParameter("@id", T.id))
                                        pList.Add(New SqlParameter("@customerID", T.CustomerID))
                                        pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                        pList.Add(New SqlParameter("@lastError", te.LastError))
                                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                                    End If
                                    Return eTransactionStatus.Cancelled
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
                            Dim pool = Await ReservePoolMgr.ReservePoolAsync(reserveID, rCoin.CoinCode, rCoin.Network).ConfigureAwait(False)
                            If pool IsNot Nothing Then
                                Dim rw = pool.Wallets.FirstOrDefault(Function(x) x.address.ToLower = RT.fromWallet.ToLower)
                                If rw IsNot Nothing Then
                                    'Replenish source wallet with eth for gas if needed before sending coins
                                    If PendingTransactionHandler.isEthReplenishmentAvailable Then
                                        Dim ethamount As Decimal = If(rCoin.CoinCode.ToLower = "eth", amount, 0)
                                        Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(T, 0, 0, 0, PendingTransactionHandler.EthReplenishment, rw.address, FiatCode, New Numerics.BigInteger(ethamount * CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))), rCoin, T.toAddress).ConfigureAwait(False)
                                        If rCoin.CoinCode.ToLower <> "btc" AndAlso rCoin.CoinCode.ToLower <> "eth" AndAlso String.IsNullOrEmpty(id) Then
                                            Return eTransactionStatus.Pending
                                        End If
                                    End If

                                    Dim te = Await PendingTransactionHandler.SendAsync(CN, T, 0, RT.id, 0, rw.address, rw.PrivateKey, rw.SignerKey, rw.privateKeyID, rw.signerKeyID, RT.toWallet, rCoin, CDec(amount * Math.Pow(10, rCoin.Decimals)), gasSpeed, Nothing, False, False, "reserveWithdrawal" & T.id.ToString).ConfigureAwait(False)
                                    If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                                        Await PendingTransactionHandler.RefundBB(T, amount, bbCoin, FiatCode).ConfigureAwait(False)
                                        If te?.LastError IsNot Nothing Then
                                            pList.Clear()
                                            pList.Add(New SqlParameter("@id", T.id))
                                            pList.Add(New SqlParameter("@customerID", T.CustomerID))
                                            pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                            pList.Add(New SqlParameter("@lastError", te.LastError))
                                            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                                        End If
                                        Return eTransactionStatus.Cancelled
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
                            End If
                            Throw New Exception("Cannot find reserve wallet tID:" & T.id)
                        End If
                    ElseIf RT.confirmStatus = eTransactionStatus.Processing OrElse RT.confirmStatus = eTransactionStatus.Complete Then

                        Dim details = T.Details.LastOrDefault(Function(x) x.txID = RT.txID OrElse (x.fromAmount = RT.amount AndAlso x.fromCoinCode.ToLower = RT.coinCode.ToLower))
                        Dim TE As New TransferEvent(rCoin, If(details IsNot Nothing, details.txID, RT.txID)) With {.RawTx = details?.rawTx}
                        Dim pk As String = Nothing
                        If Not String.IsNullOrEmpty(details?.privateKeyID) Then
                            pk = Await GlobalStaffing.Common.GetVaultStringAsync(details.privateKeyID).ConfigureAwait(False)
                        End If

                        ' wait reserve sequеnce step (6)
                        Status = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(TE, pk, rCoin).ConfigureAwait(False)
                        If Status = eTransactionStatus.Complete Then
                            If RT.burnTaskID = 0 Then
                                ' burn BB sequence step(7)

                                Dim taskID = Await GlobalStaffingCrypto.Crypto.BurnCoin(bbCoin, HandlerBase.bbWalletAddress, RT.amount, "BB" & T.id.ToString()).ConfigureAwait(False)
                                If taskID > 0 Then
                                    pList.Clear()
                                    pList.Add(New SqlParameter("@id", -1L))
                                    pList.Add(New SqlParameter("@customerID", T.CustomerID))
                                    pList.Add(New SqlParameter("@opCode", eBBOpCode.Burn))
                                    pList.Add(New SqlParameter("@coinCode", bbCoin.CoinCode))
                                    pList.Add(New SqlParameter("@address", HandlerBase.bbWalletAddress))
                                    pList.Add(New SqlParameter("@amount", RT.amount))
                                    pList.Add(New SqlParameter("@taskID", taskID))
                                    pList.Add(New SqlParameter("@txID", TE.TxID))
                                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                                    pList.Add(New SqlParameter("@parentTransactionID", T.id))

                                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
                                    pList.Clear()
                                    pList.Add(New SqlParameter("@id", T.id))
                                    pList.Add(New SqlParameter("@customerID", T.CustomerID))
                                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                    pList.Add(New SqlParameter("@exchangeState", ExchangeTaskState.BurnBB))
                                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                                Else
                                    Throw New Exception("Burn coins task not started tID: " & T.id)
                                End If
                                RT.burnTaskID = taskID
                                RT.confirmDate = Now
                                Await RT.SaveAsync(CN).ConfigureAwait(False)
                                Return eTransactionStatus.Processing
                            Else
                                ' wait burn BB sequence step(8)
                                Dim result = Await GlobalStaffingCrypto.Crypto.GetBurnTokensTaskResult(RT.burnTaskID).ConfigureAwait(False)
                                If result.IsFinished AndAlso Not result.IsSuccessful Then
                                    pList.Clear()
                                    pList.Add(New SqlParameter("@parentTransactionID", T.id))
                                    pList.Add(New SqlParameter("@txID", TE.TxID))
                                    pList.Add(New SqlParameter("@opCode", eBBOpCode.Burn))
                                    Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetBBCoinBook", pList.ToArray).ConfigureAwait(False)
                                    If DT.Rows.Count = 1 Then
                                        pList.Clear()
                                        pList.Add(New SqlParameter("@id", DT.Rows(0)("id")))
                                        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Cancelled))
                                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
                                    End If
                                    pList.Clear()
                                    pList.Add(New SqlParameter("@lastError", "Burn bb coin failed"))
                                    pList.Add(New SqlParameter("@id", T.id))
                                    pList.Add(New SqlParameter("@customerID", T.CustomerID))
                                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                                End If
                                If result.IsFinished Then
                                    RT.confirmStatus = eTransactionStatus.Complete
                                    RT.confirmDate = Now
                                    Await RT.SaveAsync(CN).ConfigureAwait(False)

                                    'pList.Clear()
                                    'pList.Add(New SqlParameter("@id", T.id))
                                    'pList.Add(New SqlParameter("@customerID", T.CustomerID))
                                    'pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                    'pList.Add(New SqlParameter("@exchangeState", ExchangeTaskState.Complete))
                                    'Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                                    pList.Clear()
                                    pList.Add(New SqlParameter("@parentTransactionID", T.id))
                                    pList.Add(New SqlParameter("@txID", TE.TxID))
                                    pList.Add(New SqlParameter("@opCode", eBBOpCode.Burn))
                                    Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetBBCoinBook", pList.ToArray).ConfigureAwait(False)
                                    If DT.Rows.Count = 1 Then
                                        pList.Clear()
                                        pList.Add(New SqlParameter("@id", DT.Rows(0)("id")))
                                        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
                                    End If

                                    Return eTransactionStatus.Complete
                                End If
                                Return eTransactionStatus.Processing
                            End If
                        ElseIf Status = eTransactionStatus.Cancelled Then
                            Await PendingTransactionHandler.RefundBB(T, amount, bbCoin, FiatCode).ConfigureAwait(False)
                            pList.Clear()
                            pList.Add(New SqlParameter("@lastError", "Reserve transaction was failed"))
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

End Class
