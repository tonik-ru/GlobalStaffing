Imports System.Data.SqlClient
Imports GlobalStaffing
Imports Nethereum.Hex.HexTypes
Imports Nethereum.Hex.HexConvertors.Extensions
Imports GlobalStaffingCrypto.extListOfCryptoCoin
Imports System.Threading
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffingCrypto
Imports Org.BouncyCastle.Ocsp

<WorkingPeriod(60)>
Public Class AdjustTransactionHandler
    Inherits CommonHandlerBase

    Private Shared LockedTransactions As New Dictionary(Of Integer, SemaphoreSlim)
    Private Shared LockObj As New SemaphoreSlim(1, 1)

    Private Shared Async Function LockTransaction(tID As Integer) As Task(Of Boolean)
        If Await LockObj.WaitAsync(200) Then
            Try
                Dim lock As SemaphoreSlim
                If LockedTransactions.ContainsKey(tID) Then
                    lock = LockedTransactions(tID)
                Else
                    lock = New SemaphoreSlim(1, 1)
                    LockedTransactions(tID) = lock
                End If
                Return Await lock.WaitAsync(100).ConfigureAwait(False)

            Finally
                LockObj.Release()
            End Try
        End If
        Return False
    End Function

    Private Shared Async Function ReleaseTransaction(tID As Integer) As Task
        Await LockObj.WaitAsync().ConfigureAwait(False)
        Try
            If LockedTransactions.ContainsKey(tID) Then
                LockedTransactions(tID).Release()
                LockedTransactions.Remove(tID)
            End If
        Finally
            LockObj.Release()
        End Try
    End Function

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactionDetails", New SqlParameter() {}).ConfigureAwait(False)
            Dim details = DT.Select("network<>'BB'").Select(Function(x) New TransactionDetail(x)).ToList
            Dim used As New HashSet(Of String)
            Dim list = details.Where(Function(x) x.dt.AddMinutes(2) < Now AndAlso x.customerID > 0 AndAlso x.SignStatus = GlobalStaffingCrypto.eSignTransactionStatus.FullSigned AndAlso Not x.Status.HasValue AndAlso String.IsNullOrEmpty(x.privateKeyID) = False).OrderBy(Function(x) x.dt).ToList
            If list.Count > 0 Then
                For Each D In list
                    'TODO add network column to details table to search proper coin
                    'Dim fromCoin = CoinList.FindCoin(D.fromCoinCode, Nothing)
                    If D.Network <> "BB" AndAlso Await LockTransaction(D.transactionID).ConfigureAwait(False) Then
                        Try
                            Dim usedKey = D.fromWallet.ToLower & "-" & D.nonce.ToString & D.transactionID
                            Dim fromCoin = CoinList.FindCoin(D.fromCoinCode, D.Network)
                            If used.Contains(usedKey) Then
                                Continue For
                            End If

                            If Await CheckTx(D, details).ConfigureAwait(False) Then
                                used.Add(usedKey)
                            End If
                        Finally
                            ReleaseTransaction(D.transactionID).GetAwaiter().GetResult()
                        End Try
                    End If
                Next
            ElseIf details.Count > 0 Then
                list = details.Where(Function(x) x.dt.AddMinutes(2) < Now AndAlso x.customerID > 0 AndAlso x.Status.HasValue AndAlso x.Status = False AndAlso String.IsNullOrEmpty(x.privateKeyID) = False).OrderBy(Function(x) x.dt).ToList
            End If

        Catch ex As Exception
            Logger.Log("AdjustTransactionHandler.RunAsync", ex)
        End Try
    End Function

    Private Async Function CheckTx(D As TransactionDetail, details As List(Of TransactionDetail)) As Task(Of Boolean)
        Dim nonceToLow As Boolean = False
        If Await FindExecutedTransaction(D, details.Where(Function(x) x.fromWallet = D.fromWallet AndAlso x.nonce = D.nonce AndAlso x.transactionID = D.transactionID AndAlso x.fromAmount = D.fromAmount)).ConfigureAwait(False) IsNot Nothing Then Return True
        'Dim checkAllDetails = (D.fromCoinCode = "BTC")
        'D = details.Where(Function(x) x.transactionID = D.transactionID).OrderByDescending(Function(x) x.id).First
        Try
            Dim coin = CoinList.FindCoin(D.fromCoinCode, D.Network)

            Dim adjustInterval = GlobalStaffingCrypto.Crypto.GetAdjustInterval(coin)
            If D.dt + adjustInterval > DateTime.Now Then Return False

            'If D.dt.AddMinutes(10) > Now And 

            Dim pList As New List(Of SqlParameter)
            'TODO add network column to details table to search proper coin
            'Dim coin = CoinList.FindCoin(D.fromCoinCode, Nothing)

            Dim T = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(D.txID, coin, CryptoExtDataHelper.CreateExtData(D)).ConfigureAwait(False)
            For Each det In details.Where(Function(x) x.fromWallet = D.fromWallet AndAlso x.nonce = D.nonce AndAlso x.transactionID = D.transactionID AndAlso x.fromAmount = D.fromAmount AndAlso x.id <> D.id).OrderByDescending(Function(o) o.id)
                T = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(det.txID, coin, CryptoExtDataHelper.CreateExtData(D)).ConfigureAwait(False)
                If T IsNot Nothing Then
                    D = det
                    Exit For
                End If
            Next
            If T IsNot Nothing Then
                If T.blockNum > 0 Then
                    If T.ConfirmStatus = eTransactionStatus.Cancelled Then
                        Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, eTransactionStatus.Cancelled, D)

                        pList.Clear()
                        pList.Add(New SqlParameter("@id", D.transactionID))
                        pList.Add(New SqlParameter("@customerID", D.customerID))
                        pList.Add(New SqlParameter("@txID", D.txID))
                        pList.Add(New SqlParameter("@createBy", DBNull.Value))

                        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                    Else
                        If D.isGas Then
                            Dim X = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(D.txID, ReplenishmentHandler.ethcoin).ConfigureAwait(False)
                            Dim gasUsedFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("eth", D.FiatCode, X.gasUsedEth).ConfigureAwait(False)
                            If gasUsedFiat <> 0 Then
                                Await PendingTransactionHandler.InsertTransactionFeeAsync(D.customerID, D.transactionID, 0, -gasUsedFiat, -gasUsedFiat, GlobalStaffing.eTransactrionFeeType.Gas, D.txID, 0, 0).ConfigureAwait(False)
                            End If
                        End If

                        Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, eTransactionStatus.Complete, D)
                    End If
                    Return True

                    'ElseIf checkAllDetails OrElse D Is details.Where(Function(x) x.fromWallet = D.fromWallet AndAlso x.nonce = D.nonce).OrderBy(Function(z) z.gasPrice).Last() Then
                Else 'If D Is details.Where(Function(x) x.transactionID = D.transactionID).OrderByDescending(Function(x) x.id).First() Then
                    If Await isColdWallet(D).ConfigureAwait(False) Then
                        Return True
                    End If
                    Dim pk As String = Nothing, sk As String = Nothing
                    If Not String.IsNullOrEmpty(D.privateKeyID) Then pk = Await GlobalStaffing.Common.GetVaultStringAsync(D.privateKeyID).ConfigureAwait(False)
                    If Not String.IsNullOrEmpty(D.signerKeyID) Then sk = Await GlobalStaffing.Common.GetVaultStringAsync(D.signerKeyID).ConfigureAwait(False)
                    If Not String.IsNullOrEmpty(pk) Then
                        Dim maxGasSpeed As String
                        Select Case D.transactionSpeed
                            Case eTransferSpeed.Safe
                                maxGasSpeed = "safeLow"
                            Case eTransferSpeed.Normal
                                maxGasSpeed = "average"
                            Case eTransferSpeed.Fast
                                maxGasSpeed = "fast"
                            Case eTransferSpeed.Urgent, eTransferSpeed.Immediate
                                maxGasSpeed = "fastest"
                            Case Else
                                maxGasSpeed = Nothing
                        End Select
                        ' транзакция есть на блокчейне, но еще не выполнена - пора повышать газ
                        Dim te As New GlobalStaffingCrypto.TransferEvent(coin, T.txID) With {
                        .Amount = T.amount,
                        .From = T.From,
                        .GasLimit = T.gasLimit,
                        .GasPrice = T.gasPrice,
                        .Nonce = T.Nonce,
                        .[To] = T.To
                        }
                        Dim teNew As GlobalStaffingCrypto.TransferEvent = Nothing
                        Dim lastError As Exception = Nothing
                        Try
                            teNew = Await GlobalStaffingCrypto.Crypto.AdjustGasPriceAsync(te, pk, sk, coin, maxGasSpeed, Nothing, D.AllowDecrease).ConfigureAwait(False)
                        Catch ex As Exception
                            If ex.ToString.IndexOf("nonce too low") > -1 Then
                                nonceToLow = True
                            Else
                                lastError = ex
                            End If
                        End Try
                        If lastError IsNot Nothing Then
                            Await SetError(D.id, "Gas not adjusted. " & lastError.Message).ConfigureAwait(False)
                            Throw lastError
                        ElseIf nonceToLow Then
                            nonceToLow = False
                            Await FindExecutedTransaction(D, details.Where(Function(x) x.fromWallet = D.fromWallet AndAlso x.nonce = D.nonce)).ConfigureAwait(False)
                            Return True
                        End If
                        If teNew.TxID <> te.TxID Then
                            pList.Add(New SqlParameter("@transactionID", If(D.transactionID > 0, D.transactionID, DBNull.Value)))
                            If D.intermediateID > 0 Then pList.Add(New SqlParameter("@intermediateID", D.intermediateID))
                            If D.reserveID > 0 Then pList.Add(New SqlParameter("@reserveID", D.reserveID))
                            If D.investID > 0 Then pList.Add(New SqlParameter("@investID", D.investID))
                            If coin.isEthBlockchain OrElse coin.isbbEthBlockchain Then
                                teNew.From = teNew.From.EnsureHexPrefix
                                teNew.To = teNew.To.EnsureHexPrefix
                            End If
                            pList.Add(New SqlParameter("@txID", teNew.TxID))
                            pList.Add(New SqlParameter("@rawTx", teNew.RawTx))
                            pList.Add(New SqlParameter("@fromWallet", teNew.From))
                            pList.Add(New SqlParameter("@toWallet", teNew.To))
                            pList.Add(New SqlParameter("@fromCoinCode", coin.CoinCode))
                            pList.Add(New SqlParameter("@fromAmount", teNew.Amount))
                            pList.Add(New SqlParameter("@gasLimit", CDec(teNew.GasLimit)))
                            pList.Add(New SqlParameter("@gasPrice", CDec(teNew.GasPrice)))
                            pList.Add(New SqlParameter("@nonce", CDec(teNew.Nonce)))
                            pList.Add(New SqlParameter("@isGas", If(D.isGas, 1, 0)))
                            pList.Add(New SqlParameter("@pkID", D.privateKeyID))
                            pList.Add(New SqlParameter("@skID", D.signerKeyID))
                            pList.Add(New SqlParameter("@network", D.Network))
                            pList.Add(New SqlParameter("@allowDecrease", D.AllowDecrease))
                            pList.Add(New SqlParameter("@signStatus", teNew.SignStatus))

                            If String.IsNullOrEmpty(D.groupID) = False Then pList.Add(New SqlParameter("@groupID", D.groupID))

                            Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransactionDetail", pList.ToArray).ConfigureAwait(False)
                            CommonPendingTransactionHandler.NeedRefresh(D.transactionID) = True
                        Else
                            Await SetError(D.id, "Gas not adjusted. Possibly max allowed gas reached").ConfigureAwait(False)
                        End If
                        Return True
                    End If
                End If
            Else
                ''for BTC we should not send once more
                'If D.fromCoinCode = "BTC" Then Return False

                If Await isColdWallet(D).ConfigureAwait(False) Then
                    Return True
                End If

                Dim sentTransaction As Boolean = False
                Dim te As New GlobalStaffingCrypto.TransferEvent(coin, D.txID) With {
                        .Amount = D.fromAmount,
                        .From = D.fromWallet,
                        .GasLimit = D.gasLimit,
                        .GasPrice = D.gasPrice,
                        .Nonce = D.nonce,
                        .[To] = D.toWallet
                        }

                Dim pk As String = Nothing, sk As String = Nothing

                If Not String.IsNullOrEmpty(D.privateKeyID) Then pk = Await GlobalStaffing.Common.GetVaultStringAsync(D.privateKeyID).ConfigureAwait(False)

                If D.dt.AddMinutes(10) > Now AndAlso String.IsNullOrEmpty(D.rawTx) = False Then 'up to 10 min (we won't get here if adjustInterval is more than 10 min)
                    te.RawTx = D.rawTx
                    Dim lastError As Exception = Nothing
                    Try
                        Await GlobalStaffingCrypto.Crypto.SendTransaction(coin, pk, te).ConfigureAwait(False)
                        sentTransaction = True
                    Catch ex As Exception
                        If ex.ToString.IndexOf("nonce too low") > -1 Then
                            nonceToLow = True
                        Else
                            lastError = ex
                        End If
                    End Try
                    If lastError IsNot Nothing Then
                        Await SetError(D.id, "Gas not adjusted. " & lastError.Message).ConfigureAwait(False)
                    ElseIf nonceToLow Then
                        nonceToLow = False
                        Await FindExecutedTransaction(D, details.Where(Function(x) x.fromWallet = D.fromWallet AndAlso x.nonce = D.nonce)).ConfigureAwait(False)
                        Return True
                    End If
                ElseIf D.dt.AddDays(3) > Now Then 'up to 3 days
                    If Not String.IsNullOrEmpty(D.signerKeyID) Then sk = Await GlobalStaffing.Common.GetVaultStringAsync(D.signerKeyID).ConfigureAwait(False)
                    Dim teNew = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(te.From, pk, sk, te.To, te.Coin, te.Amount, "safeLow", D.txID, New HexBigInteger(te.Nonce), Nothing, Nothing, D.AllowDecrease).ConfigureAwait(False)
                    If teNew.SignStatus <> eSignTransactionStatus.FullSigned Then
                        Await GlobalStaffingCrypto.Crypto.SignTransaction(teNew.Coin, pk, teNew).ConfigureAwait(False)
                    End If
                    Try
                        Await GlobalStaffingCrypto.Crypto.SendTransaction(te.Coin, pk, teNew).ConfigureAwait(False)
                    Catch ex As Exception
                        If ex.ToString.IndexOf("nonce too low") > -1 Then
                            nonceToLow = True
                        Else
                            Throw New Exception("Error in gas price adjuster", ex)
                        End If
                    End Try

                    If teNew.TxID <> te.TxID Then
                        sentTransaction = True
                        pList.Add(New SqlParameter("@transactionID", If(D.transactionID > 0, D.transactionID, DBNull.Value)))
                        If D.intermediateID > 0 Then pList.Add(New SqlParameter("@intermediateID", D.intermediateID))
                        If D.reserveID > 0 Then pList.Add(New SqlParameter("@reserveID", D.reserveID))
                        If D.investID > 0 Then pList.Add(New SqlParameter("@investID", D.investID))
                        If coin.isEthBlockchain OrElse coin.isbbEthBlockchain Then
                            teNew.From = teNew.From.EnsureHexPrefix
                            teNew.To = teNew.To.EnsureHexPrefix
                        End If
                        pList.Add(New SqlParameter("@txID", teNew.TxID))
                        pList.Add(New SqlParameter("@rawTx", teNew.RawTx))
                        pList.Add(New SqlParameter("@fromWallet", teNew.From))
                        pList.Add(New SqlParameter("@toWallet", teNew.To))
                        pList.Add(New SqlParameter("@fromCoinCode", coin.CoinCode))
                        pList.Add(New SqlParameter("@fromAmount", teNew.Amount))
                        pList.Add(New SqlParameter("@gasLimit", CDec(teNew.GasLimit)))
                        pList.Add(New SqlParameter("@gasPrice", CDec(teNew.GasPrice)))
                        pList.Add(New SqlParameter("@nonce", CDec(teNew.Nonce)))
                        pList.Add(New SqlParameter("@isGas", If(D.isGas, 1, 0)))
                        pList.Add(New SqlParameter("@pkID", D.privateKeyID))
                        pList.Add(New SqlParameter("@skID", D.signerKeyID))
                        pList.Add(New SqlParameter("@network", D.Network))
                        pList.Add(New SqlParameter("@allowDecrease", D.AllowDecrease))
                        pList.Add(New SqlParameter("@signStatus", teNew.SignStatus))
                        If String.IsNullOrEmpty(D.groupID) = False Then pList.Add(New SqlParameter("@groupID", D.groupID))

                        Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransactionDetail", pList.ToArray).ConfigureAwait(False)
                        CommonPendingTransactionHandler.NeedRefresh(D.transactionID) = True
                    Else
                        Await SetError(D.id, "Gas not adjusted. Possibly max allowed gas reached").ConfigureAwait(False)
                    End If
                End If

                If String.IsNullOrEmpty(D.rawTx) Then
                    'транзакция не найдена на блокчейне
                    If D.dt.AddDays(3) < Now Then
                        ' if the transaction is stuck for 3 days, we cancel it
                        Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, eTransactionStatus.Cancelled, D)
                    End If
                Else

                End If

                Return sentTransaction
            End If
        Catch ex As Exception
            Logger.Log("AdjustTransactionHandler.CheckTx id:" & D.id & " / tID:" & D.transactionID, ex)

            If ex.ToString.IndexOf("nonce too low") > -1 Then
                nonceToLow = True
            End If
        End Try

        If nonceToLow Then
            Await FindExecutedTransaction(D, details.Where(Function(x) x.fromWallet = D.fromWallet AndAlso x.nonce = D.nonce)).ConfigureAwait(False)
            Return True
        End If

        Return False
    End Function

    Private Async Function isColdWallet(D As TransactionDetail) As Task(Of Boolean)
        ' check if cold wallet then set exchange state and return
        Dim row = SessionBasket.Apps(D.customerID).Select($"bankID='{D.fromWallet}' and bankName='{D.fromCoinCode}' and network = '{D.Network}'").FirstOrDefault()
        If row IsNot Nothing AndAlso row("coldStorageID").ToString <> "" Then
            If D.ExchangeState <> GlobalStaffingCrypto.ExchangeTaskState.ColdStorageAwaitingRestart AndAlso
                D.dt.AddMinutes(10) <= Now Then
                ' процедура spSaveMpcSignTransactionStatus сбросит confirmStatus до -2 и exchangeState установит в 201 (ждем перезапуска транзакции через UI)
                Dim dt = Await DB.ExecuteDSAsyncV2(CN, "spSaveMpcSignTransactionStatus", New SqlParameter() {
                                             New SqlParameter("@transationID", D.transactionID),
                                             New SqlParameter("@status", 0)}, "AdjustTransactionHandler.isColdWallet").ConfigureAwait(False)
                CommonPendingTransactionHandler.NeedRefresh(D.transactionID) = True
            End If
            Return True
        End If
        Return False
    End Function

    Public Async Function FindExecutedTransaction(D As TransactionDetail, details As IEnumerable(Of TransactionDetail)) As Task(Of TransactionDetail)
        If D Is Nothing Or details Is Nothing Then Return Nothing
        For Each det In details.OrderByDescending(Function(x) x.dt)
            'TODO add network column to details table to search proper coin
            If D.Network.ToLower() <> det.Network.ToLower() OrElse D.fromCoinCode.ToLower() <> det.fromCoinCode.ToLower() Then Continue For

            Dim coin As GlobalStaffingCrypto.CryptoCoin = CoinList.FindCoin(det.fromCoinCode, det.Network)
            Dim T = Await GlobalStaffingCrypto.Crypto.GetTransactionByHash(coin, det.txID).ConfigureAwait(False)
            If T IsNot Nothing AndAlso T.BlockNumber > 0 Then
                If det.isGas Then
                    Dim X = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(det.txID, ReplenishmentHandler.ethcoin).ConfigureAwait(False)
                    Dim gasUsedFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("eth", det.FiatCode, X.gasUsedEth).ConfigureAwait(False)
                    If gasUsedFiat <> 0 Then
                        Await PendingTransactionHandler.InsertTransactionFeeAsync(det.customerID, det.transactionID, 0, -gasUsedFiat, -gasUsedFiat, GlobalStaffing.eTransactrionFeeType.Gas, det.txID, 0, 0).ConfigureAwait(False)
                    End If
                End If

                Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, eTransactionStatus.Complete, det).ConfigureAwait(False)
                Return det
            End If
        Next

        Return Nothing
    End Function

    Private Async Function SetError(ID As Integer, text As String) As Task
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@id", ID))
        pList.Add(New SqlParameter("@lastError", text))
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransactionDetail", pList.ToArray).ConfigureAwait(False)
    End Function
End Class
