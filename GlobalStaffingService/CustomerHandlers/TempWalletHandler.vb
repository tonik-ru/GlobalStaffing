
Imports System.Data.SqlClient
Imports System.Net
Imports System.Threading
Imports System.Web.Script.Serialization
Imports GlobalStaffing
Imports GlobalStaffingCrypto

<WorkingPeriod(30.0)>
Public Class TempWalletHandler
    Inherits HandlerBase

    Public Const waitForSignAgrrement As Boolean = False

    Protected Overrides Async Function RunAsync() As Task
        SubTask.Enter("RunAsync")
        Try

            If Not GasMgr.IsGasPriceReady(CheckingWallet.network) Then Return
            Dim lock = Await GetHandlerLock(CustomerID).ConfigureAwait(False)
            If Await lock.WaitAsync(0).ConfigureAwait(False) Then
                Try

                    If StartDate > Now Then Return
                    If String.IsNullOrEmpty(TempWallet) Then Return
                    Dim coinList = Coins.Where(Function(x) x.CoinCode.ToLower = CheckingWallet.CoinCode.ToLower).ToList
                    Dim lastBlockRead = (Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(coinList.First).ConfigureAwait(False)) - 10
                    Dim trans = Await GlobalStaffingCrypto.Crypto.GetNewTransactionsAsync(TempWallet, coinList, StartDate.ToUniversalTime, TempWalletLastBlock + 1).ConfigureAwait(False)
                    Dim trList = trans.Where(Function(x) CULng(x.BlockNumber) <= lastBlockRead).ToList
                    If trList IsNot Nothing AndAlso trList.Count > 0 Then
                        Dim dtUS As String = Today.ToString("MM.dd.yyyy")
                        Dim dtUA As String = Today.ToString("dd.MM.yyyy")
                        Dim balance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(TempWallet, coinList.First).ConfigureAwait(False))
                        Dim wc As New WebClient

                        Dim pList As New List(Of SqlParameter)
                        For Each T In trList
                            If Service1.isPaused(CustomerID) Then Return
                            If T.Amount = 0 OrElse T.Amount > balance Then
                                Continue For
                            End If

                            Dim CoinAmount As Decimal = Math.Floor(CDec(T.Amount) / CDec(Math.Pow(10, T.Coin.Decimals - 2))) / 100

                            If String.IsNullOrEmpty(TempWalletAgreementHook) OrElse String.IsNullOrEmpty(TempWalletRightSignatureAPI) Then
                                If Customer.allowGasReplenish Then
                                    Dim reserve As Numerics.BigInteger = 0
                                    If T.Coin.CoinCode.ToLower = "eth" Then reserve = CoinAmount * CDec(Math.Pow(10, T.Coin.Decimals))
                                    Dim x = New GlobalStaffing.Transaction With {.id = 0, .Details = New List(Of GlobalStaffing.TransactionDetail), .transactionSpeed = GlobalStaffing.eTransferSpeed.Urgent}
                                    Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(Me.Customer.themeURL, x, 0, 0, 0, PendingTransactionHandler.EthReplenishment, TempWallet, FiatCode, reserve, T.Coin, "", True, Apps).ConfigureAwait(False)
                                    If String.IsNullOrEmpty(id) Then
                                        Return
                                    End If
                                End If

                                Dim TT As New GlobalStaffing.Transaction With {.id = 0, .Details = New List(Of GlobalStaffing.TransactionDetail)}
                                Dim Tr = Await PendingTransactionHandler.SendAsync(CN, TT, 0, 0, 0, TempWallet, TempWalletPrivateKey, Nothing, tempWalletPrivateKeyID, Nothing, IncomingAddress, T.Coin, CoinAmount * CDec(Math.Pow(10, T.Coin.Decimals)), Nothing, Nothing, False, True, "tw-" & T.TxID).ConfigureAwait(False)
                                If Tr Is Nothing OrElse Tr.LastError IsNot Nothing OrElse String.IsNullOrEmpty(Tr.TxID) Then
                                    Logger.Log("TempWalletHandler.RunAsync", "Failed to transfer from TempWallet: " & CoinAmount & " - " & TempWallet & " tBlock:" & TempWalletLastBlock & " lblock:" & lastBlockRead & " " & Tr?.LastError?.ToString())
                                Else
                                    balance -= CoinAmount * CDec(Math.Pow(10, T.Coin.Decimals))
                                End If

                                Continue For
                            End If

                            pList.Clear()
                            T.Amount = CoinAmount * CDec(Math.Pow(10, T.Coin.Decimals))
                            Dim usd As Decimal = Math.Ceiling(CoinAmount * 0.01 * 100) / 100
                            pList.Add(New SqlParameter("@amount", CoinAmount))
                            pList.Add(New SqlParameter("@source", 3))
                            pList.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.ServiceFee))
                            pList.Add(New SqlParameter("@customerID", CustomerID))
                            pList.Add(New SqlParameter("@tempWalletTxID", T.TxID))
                            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spCreateAgreement", pList.ToArray()).ConfigureAwait(False)

                            Dim counter As Integer = DT.Rows(0).Item("counterID")
                            Dim agreementID As Integer = DT.Rows(0).Item("id")

                            Dim newStatus As Integer = 1
                            'Dim lastError As String = Nothing
                            Dim txID As String = Nothing
                            If Not waitForSignAgrrement Then
                                Await Logger.SendEmailNotificationAsync("agreement", $"{CoinAmount.ToString()} arriving. customer email: {SignerEmail}")
                                newStatus = 3
                                If Customer.allowGasReplenish Then
                                    Dim reserve As Decimal = 0
                                    If T.Coin.CoinCode.ToLower = "eth" Then
                                        reserve = T.Amount
                                    End If
                                    Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(Me.Customer.themeURL, Nothing, 0, 0, 0, PendingTransactionHandler.EthReplenishment, TempWallet, FiatCode, reserve, T.Coin, "", True, Apps).ConfigureAwait(False)
                                    If String.IsNullOrEmpty(id) Then
                                        Return
                                    End If
                                End If
                                Dim TT As New GlobalStaffing.Transaction With {.id = 0, .Details = New List(Of GlobalStaffing.TransactionDetail)}
                                Dim tr = Await PendingTransactionHandler.SendAsync(CN, TT, 0, 0, 0, TempWallet, TempWalletPrivateKey, Nothing, tempWalletPrivateKeyID, Nothing, IncomingAddress, T.Coin, T.Amount, Nothing, Nothing, False, True).ConfigureAwait(False)
                                If tr Is Nothing OrElse tr.LastError IsNot Nothing OrElse String.IsNullOrEmpty(tr.TxID) Then
                                    Throw New Exception("Failed to transfer from TempWallet: " & CoinAmount & " - " & TempWallet & " tBlock:" & TempWalletLastBlock & " lblock:" & lastBlockRead & " " & " / txID:" & T.TxID & " " & tr?.LastError?.ToString)
                                    'lastError = "Failed to transfer from entry wallet"
                                Else
                                    txID = tr.TxID
                                    balance -= T.Amount

                                    Logger.Log("TempWalletHandler.RunAsync", "TEST -  success transfer from TempWallet: " & CoinAmount & " - " & TempWallet & " tBlock:" & TempWalletLastBlock & " lblock:" & lastBlockRead & " " & " / txID:" & T.TxID)
                                End If
                            End If

                            Dim docID As String = ""
                            Try
                                Dim client = New RightSignatureApi.ApiClient(Convert.ToBase64String(System.Text.Encoding.Default.GetBytes(TempWalletRightSignatureAPI)))
                                Dim r3 = Await client.GetReusableTemplates()
                                Dim tempTemplate = r3.ReusableTemplates.Where(Function(x) x.Name = TempWalletAgreementHook).First()
                                Dim r4 = Await client.GetReusableTemplate(tempTemplate.Id)
                                Dim Template = r4.ReusableTemplate

                                Dim doc = New RightSignatureApi.Model.SendDocumentRequest With {
                                    .Name = TempWalletAgreementHook,
                                    .ExpiresIn = 30,
                                    .Message = "Signature required",
                                    .CallbackUrl = "https://portal.globalstaffing.io/api/RightSignature/ProcessNotification" '"http://ca01dc9fad09.ngrok.io/api/Rightsignature/ProcessNotification"
                            }

                                Dim docBuilder = New RightSignatureApi.SendDocumentBuilder(doc, Template)
                                docBuilder.AddRole("Signer", SignerName, SignerEmail)

                                docBuilder.AddFieldByName("usd", usd)
                                docBuilder.AddFieldByName("usdc", CoinAmount)
                                docBuilder.AddFieldByName("number", counter)
                                docBuilder.AddFieldByName("dt1", dtUA)
                                docBuilder.AddFieldByName("dt2", dtUS)

                                Dim r5 = Await client.SendDocument(Template.Id, docBuilder.Build())
                                docID = r5.Document.Id
                            Catch ex As Exception
                                Logger.Log("TempWalletHandler.RunAsync", "error making agreement " + ex.ToString)
                            End Try

                            pList.Clear()
                            pList.Add(New SqlParameter("@id", agreementID))
                            pList.Add(New SqlParameter("@documentID", docID))
                            pList.Add(New SqlParameter("@status", newStatus))
                            If Not String.IsNullOrEmpty(txID) Then pList.Add(New SqlParameter("@entryWalletTxID", txID))
                            'If Not String.IsNullOrEmpty(lastError) Then pList.Add(New SqlParameter("@lastError", lastError))
                            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", pList.ToArray()).ConfigureAwait(False)

                            'GlobalStaffing.SessionBasket.ResetExchangeBalances(CustomerID)
                            GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, IncomingAddress, "USDC")
                        Next

                        TempWalletLastBlock = CULng(trList.Max(Function(x) x.BlockNumber))
                        pList.Clear()
                        pList.Add(New SqlParameter("@id", CustomerID))
                        pList.Add(New SqlParameter("@blockchain", "ETH"))
                        pList.Add(New SqlParameter("@tempWalletLastBlock", CLng(TempWalletLastBlock)))
                        Dim dtResult = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateCustomerLastBlock", pList.ToArray()).ConfigureAwait(False)
                    Else
                        Dim pList As New List(Of SqlParameter)
                        pList.Add(New SqlParameter("@id", CustomerID))
                        pList.Add(New SqlParameter("@blockchain", "ETH"))
                        pList.Add(New SqlParameter("@tempWalletLastBlock", CLng(lastBlockRead)))
                        Dim dtResult = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateCustomerLastBlock", pList.ToArray()).ConfigureAwait(False)
                    End If

                Catch ex As Exception
                    If Not isDisposed Then
                        Logger.Log("TempWalletHandler.RunAsync customerid " & CustomerID, ex)
                    End If
                Finally
                    lock.Release()
                End Try
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function
End Class
