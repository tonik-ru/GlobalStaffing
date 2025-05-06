
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto

<ObsoleteHandler("CommonAgreementHandler is calling instead")>
<WorkingPeriod(30.0)>
Public Class AgreementHandler
    Inherits HandlerBase

    Public Const waitForSignAgrrement As Boolean = False

    Protected Overrides Async Function RunAsync() As Task
        SubTask.Enter("RunAsync")
        Try

            Dim currentRow As DataRow = Nothing
            Dim pList As New List(Of SqlParameter)
            Dim lastException As Exception = Nothing
            Try
                Dim toCoin = Coins.FindCoin(CheckingWallet.CoinCode, CheckingWallet.network)

                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@status", 3))   'waiting to transfer to entry wallet
                Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetAgreements", pList.ToArray()).ConfigureAwait(False)
                If dt.Rows.Count > 0 Then
                    For Each R As DataRow In dt.Rows
                        If Service1.isPaused(CustomerID) Then Return
                        currentRow = R
                        If GlobalStaffing.Common.ConvertInteger(R("source")) = 3 Then 'from Wallet
                            Dim TE As New TransferEvent(toCoin, R("entryWalletTxID").ToString)

                            Dim tsr = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(TE, Nothing, toCoin, 12).ConfigureAwait(False)
                            Dim newConfirmStatus As eTransactionStatus = tsr.Status
                            If newConfirmStatus = eTransactionStatus.Complete Then
                                pList.Clear()
                                pList.Add(New SqlParameter("@id", R("id")))
                                pList.Add(New SqlParameter("@status", 4))
                                Dim dtA = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", pList.ToArray()).ConfigureAwait(False)
                                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, IncomingAddress, "USDC")
                                'GlobalStaffing.SessionBasket.ResetExchangeBalances(CustomerID)
                            ElseIf newConfirmStatus = eTransactionStatus.Cancelled Then
                                Dim lastError As String = "Transasation cancelled, will try again "
                                pList.Clear()
                                pList.Add(New SqlParameter("@id", R("id")))
                                pList.Add(New SqlParameter("@status", 2))
                                pList.Add(New SqlParameter("@lastError", lastError))
                                Dim dtA = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", pList.ToArray()).ConfigureAwait(False)

                                Logger.Log("AgreementHandler.RunAsync", lastError & R("id"))
                            End If
                        Else 'from exchange
                            Dim result = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(R("exchangeTask"), True).ConfigureAwait(False)
                            If Not String.IsNullOrEmpty(result.txID) Then
                                pList.Clear()
                                pList.Add(New SqlParameter("@id", R("id")))
                                pList.Add(New SqlParameter("@status", 4))
                                Dim dtA = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", pList.ToArray()).ConfigureAwait(False)
                                'GlobalStaffing.SessionBasket.ResetExchangeBalances(CustomerID)
                                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, IncomingAddress, "USDC")
                            End If
                        End If
                    Next
                End If

                pList.Clear()

                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@status", 2))  'agreemennt signed
                dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetAgreements", pList.ToArray()).ConfigureAwait(False)
                If dt.Rows.Count > 0 Then
                    For Each R As DataRow In dt.Rows
                        If Service1.isPaused(CustomerID) Then Return
                        currentRow = R
                        Dim source As Integer = GlobalStaffing.Common.ConvertInteger(R("source"))
                        Dim amount As Decimal = GlobalStaffing.Common.ConvertDecimal(R("amount"))

                        pList.Clear()
                        pList.Add(New SqlParameter("@id", R("id")))
                        Dim lastError As String = Nothing
                        If source = 3 AndAlso waitForSignAgrrement Then
                            Dim reserve As Numerics.BigInteger = 0
                            If Customer.allowGasReplenish AndAlso toCoin.CoinCode.ToLower <> "btc" Then
                                If toCoin.CoinCode.ToLower = "eth" Then reserve = amount * CDec(Math.Pow(10, toCoin.Decimals))
                                Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(Me.Customer.themeURL, Nothing, 0, 0, 0, PendingTransactionHandler.EthReplenishment, TempWallet, FiatCode, reserve, toCoin, "", True, Apps).ConfigureAwait(False)
                                If String.IsNullOrEmpty(id) Then
                                    Return
                                End If
                            End If

                            Dim T = Await PendingTransactionHandler.SendAsync(CN, Nothing, 0, 0, 0, TempWallet, TempWalletPrivateKey, Nothing, tempWalletPrivateKeyID, Nothing, IncomingAddress, toCoin, amount * CDec(Math.Pow(10, toCoin.Decimals)), Nothing, Nothing, False, False, "agrement" & R("id")).ConfigureAwait(False)
                            If T Is Nothing OrElse T.LastError IsNot Nothing OrElse String.IsNullOrEmpty(T.TxID) Then
                                Logger.Log("AgreementHandler.RunAsync", "Failed to transfer from TempWallet: " & amount & " - " & TempWallet & " " & T?.LastError?.ToString())
                                lastError = "Failed to transfer from entry wallet"
                            End If
                            pList.Add(New SqlParameter("@entryWalletTxID", T.TxID))
                            pList.Add(New SqlParameter("@status", 3))
                        Else
                            'Dim amountFiat As Decimal = If(source = 2, amount, 0)  'convert USD if needed
                            'Dim result = Await GlobalStaffingCrypto.Crypto.Transfer(IncomingAddress, toCoin, amountFiat, amount, GlobalStaffingCrypto.ExchangeService.Exchange.Coinbase, apiKey, apiSecretKey, GlobalStaffingCrypto.ExchangeService.ExchangeUrgency.Level1, Proxy).ConfigureAwait(False)

                            'pList.Add(New SqlParameter("@exchangeTask", result.TaskID))
                            'pList.Add(New SqlParameter("@status", 3))
                            Continue For
                        End If
                        If Not String.IsNullOrEmpty(lastError) Then
                            pList.Add(New SqlParameter("@lastError", lastError))
                        End If
                        Dim dtA = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", pList.ToArray()).ConfigureAwait(False)
                    Next
                End If


            Catch ex As Exception
                If Not isDisposed Then
                    Logger.Log("AgreementHandler.RunAsync", ex)
                End If
                If currentRow IsNot Nothing Then
                    lastException = ex
                End If
            End Try
            If lastException IsNot Nothing Then
                Try
                    pList.Clear()
                    pList.Add(New SqlParameter("@id", currentRow("id")))
                    pList.Add(New SqlParameter("@lastError", "Unexpected error: " & lastException.Message))
                    Dim dtA = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", pList.ToArray()).ConfigureAwait(False)
                Catch ex As Exception
                    If Not isDisposed Then
                        Logger.Log("AgreementHandler.RunAsync.ExceptionHandler", ex)
                    End If
                End Try
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function
End Class
