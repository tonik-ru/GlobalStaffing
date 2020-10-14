Imports System.Data.SqlClient
Imports GlobalStaffing
Imports Nethereum.Hex.HexTypes

<WorkingPeriod(60)>
Public Class AdjustTransactionHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactionDetails", New SqlParameter() {}).ConfigureAwait(False)
            Dim details = DT.Select().Select(Function(x) New TransactionDetail(x)).ToList
            For Each D In details.Where(Function(x) x.dt.AddMinutes(2) < Now AndAlso x.customerID > 0 AndAlso Not x.Status.HasValue AndAlso String.IsNullOrEmpty(x.privateKeyID) = False).OrderBy(Function(x) x.dt)
                If D.fromCoinCode.ToLower <> "btc" Then
                    Await CheckTx(D, details).ConfigureAwait(False)
                End If
            Next


        Catch ex As Exception
            Logger.Log("AdjustTransactionHandler.RunAsync", ex)
        End Try
    End Function

    Private Async Function CheckTx(D As TransactionDetail, details As List(Of TransactionDetail)) As Task
        Try
            If D.dt.AddMinutes(2) > Now Then Return

            Dim pList As New List(Of SqlParameter)
            Dim coin = CoinList.FirstOrDefault(Function(x) x.CoinCode.ToLower = D.fromCoinCode.ToLower)
            Dim T = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(D.txID, coin).ConfigureAwait(False)
            If T IsNot Nothing Then
                If T.blockNum > 0 Then
                    If T.ConfirmStatus = eTransactionStatus.Cancelled Then
                        Await SetStatus(D.id, 1).ConfigureAwait(False)
                    Else
                        Await SetStatus(D.id, 2).ConfigureAwait(False)
                    End If
                Else
                    Dim pk As String = Nothing, sk As String = Nothing
                    If Not String.IsNullOrEmpty(D.privateKeyID) Then pk = Await Common.GetVaultStringAsync(D.privateKeyID).ConfigureAwait(False)
                    If Not String.IsNullOrEmpty(D.signerKeyID) Then sk = Await Common.GetVaultStringAsync(D.signerKeyID).ConfigureAwait(False)
                    If Not String.IsNullOrEmpty(pk) Then
                        Dim maxGasSpeed As String
                        Select Case D.transactionSpeed
                            Case eTransferSpeed.Safe
                                maxGasSpeed = "safeLow"
                            Case eTransferSpeed.Normal
                                maxGasSpeed = "average"
                            Case eTransferSpeed.Fast
                                maxGasSpeed = "fast"
                            Case eTransferSpeed.Urgent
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
                        Dim nonceToLow As Boolean = False
                        Dim lastError As Exception = Nothing
                        Try
                            teNew = Await GlobalStaffingCrypto.Crypto.AdjustGasPriceAsync(te, pk, sk, coin, maxGasSpeed).ConfigureAwait(False)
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
                            Await FindExecutedTransaction(D, details.Where(Function(x) x.fromWallet = D.fromWallet AndAlso x.nonce = D.nonce)).ConfigureAwait(False)
                            Return
                        End If
                        If teNew.TxID <> te.TxID Then
                            pList.Add(New SqlParameter("@transactionID", If(D.transactionID > 0, D.transactionID, DBNull.Value)))
                            If D.intermediateID > 0 Then pList.Add(New SqlParameter("@intermediateID", D.intermediateID))
                            If D.reserveID > 0 Then pList.Add(New SqlParameter("@reserveID", D.reserveID))
                            If D.investID > 0 Then pList.Add(New SqlParameter("@investID", D.investID))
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
                            If String.IsNullOrEmpty(D.groupID) = False Then pList.Add(New SqlParameter("@groupID", D.groupID))

                            Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransactionDetail", pList.ToArray).ConfigureAwait(False)
                        Else
                            Await SetError(D.id, "Gas not adjusted. Possibly max allowed gas reached").ConfigureAwait(False)
                        End If
                    End If
                End If
            Else
                Dim te As New GlobalStaffingCrypto.TransferEvent(coin, D.txID) With {
                        .Amount = D.fromAmount,
                        .From = D.fromWallet,
                        .GasLimit = D.gasLimit,
                        .GasPrice = D.gasPrice,
                        .Nonce = D.nonce,
                        .[To] = D.toWallet
                        }

                Dim pk As String = Nothing, sk As String = Nothing

                If Not String.IsNullOrEmpty(D.privateKeyID) Then pk = Await Common.GetVaultStringAsync(D.privateKeyID).ConfigureAwait(False)

                If D.dt.AddMinutes(10) > Now AndAlso String.IsNullOrEmpty(D.rawTx) = False Then 'up to 10 min
                    te.RawTx = D.rawTx
                    Dim lastError As Exception = Nothing
                    Try
                        Await GlobalStaffingCrypto.Crypto.SendTransaction(coin, pk, te).ConfigureAwait(False)
                    Catch ex As Exception
                        lastError = ex
                    End Try
                    If lastError IsNot Nothing Then
                        Await SetError(D.id, "Gas not adjusted. " & lastError.Message).ConfigureAwait(False)
                    End If
                ElseIf D.dt.AddDays(3) > Now Then 'up to 3 days
                    If Not String.IsNullOrEmpty(D.signerKeyID) Then sk = Await Common.GetVaultStringAsync(D.signerKeyID).ConfigureAwait(False)
                    Dim teNew = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(te.From, pk, sk, te.To, te.Coin, te.Amount, "safeLow", D.txID, New HexBigInteger(te.Nonce)).ConfigureAwait(False)
                    Await GlobalStaffingCrypto.Crypto.SendTransaction(te.Coin, pk, teNew).ConfigureAwait(False)

                    If teNew.TxID <> te.TxID Then
                        pList.Add(New SqlParameter("@transactionID", If(D.transactionID > 0, D.transactionID, DBNull.Value)))
                        If D.intermediateID > 0 Then pList.Add(New SqlParameter("@intermediateID", D.intermediateID))
                        If D.reserveID > 0 Then pList.Add(New SqlParameter("@reserveID", D.reserveID))
                        If D.investID > 0 Then pList.Add(New SqlParameter("@investID", D.investID))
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
                        If String.IsNullOrEmpty(D.groupID) = False Then pList.Add(New SqlParameter("@groupID", D.groupID))

                        Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransactionDetail", pList.ToArray).ConfigureAwait(False)
                    Else
                        Await SetError(D.id, "Gas not adjusted. Possibly max allowed gas reached").ConfigureAwait(False)
                    End If
                End If
                If String.IsNullOrEmpty(D.rawTx) Then
                    'транзакция не найдена на блокчейне
                    If D.dt.AddDays(3) < Now Then
                        ' Транзакция висит уже неделю - отменяем
                        Await SetStatus(D.id, 1).ConfigureAwait(False)
                    End If
                Else

                End If
            End If
        Catch ex As Exception
            Logger.Log("AdjustTransactionHandler.CheckTx id:" & D.id & " / tID:" & D.transactionID, ex)
        End Try

    End Function

    Private Async Function FindExecutedTransaction(D As TransactionDetail, details As IEnumerable(Of TransactionDetail)) As Task
        For Each det In details.OrderByDescending(Function(x) x.dt)
            Dim coin As GlobalStaffingCrypto.CryptoCoin = CoinList.FirstOrDefault(Function(x) x.CoinCode.ToLower = det.fromCoinCode.ToLower)
            Dim T = Await GlobalStaffingCrypto.Crypto.GetTransactionByHash(coin, det.txID).ConfigureAwait(False)
            If T IsNot Nothing AndAlso T.BlockNumber > 0 Then
                Await SetStatus(det.id, 2).ConfigureAwait(False)
                Return
            End If
        Next

    End Function

    Private Async Function SetStatus(ID As Integer, status As Integer) As Task
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@id", ID))
        pList.Add(New SqlParameter("@status", status))
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransactionDetail", pList.ToArray).ConfigureAwait(False)
    End Function

    Private Async Function SetError(ID As Integer, text As String) As Task
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@id", ID))
        pList.Add(New SqlParameter("@lastError", text))
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransactionDetail", pList.ToArray).ConfigureAwait(False)
    End Function
End Class
