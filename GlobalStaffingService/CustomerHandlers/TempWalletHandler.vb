
Imports System.Data.SqlClient
Imports System.Net
Imports System.Threading
Imports System.Web.Script.Serialization
Imports GlobalStaffingCrypto

<WorkingPeriod(30.0)>
Public Class TempWalletHandler
    Inherits HandlerBase

    Public Const waitForSignAgrrement As Boolean = False

    Protected Overrides Async Function RunAsync() As Task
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

                        If String.IsNullOrEmpty(TempWalletAgreementHook) Then
                            Dim reserve As Numerics.BigInteger = 0
                            If T.Coin.CoinCode.ToLower = "eth" Then reserve = CoinAmount * CDec(Math.Pow(10, T.Coin.Decimals))
                            Await ReplenishmentHandler.ReplenishGasIfNeeded(PendingTransactionHandler.EthReplenishment, TempWallet, FiatCode, reserve, T.Coin.CoinCode, "").ConfigureAwait(False)
                            Dim Tr = Await GlobalStaffingCrypto.Crypto.SendAsync(TempWallet, TempWalletPrivateKey, IncomingAddress, T.Coin, CoinAmount * CDec(Math.Pow(10, T.Coin.Decimals)), Nothing).ConfigureAwait(False)
                            If Tr Is Nothing OrElse Tr.LastError IsNot Nothing OrElse String.IsNullOrEmpty(Tr.TxID) Then
                                Logger.Log("TempWalletHandler.RunAsync", "Failed to transfer from TempWallet: " & CoinAmount & " - " & TempWallet & " tBlock:" & TempWalletLastBlock & " lblock:" & lastBlockRead & " " & Tr?.LastError?.ToString())
                            Else
                                balance -= CoinAmount * CDec(Math.Pow(10, T.Coin.Decimals))
                                Await GlobalStaffingCrypto.Crypto.WaitReceipt(T.Coin, TempWalletPrivateKey, Tr.TxID).ConfigureAwait(False)
                            End If

                            Continue For
                        End If


                        pList.Clear()
                        T.Amount = CoinAmount * CDec(Math.Pow(10, T.Coin.Decimals))
                        Dim usd As Decimal = CoinAmount * 0.01
                        pList.Add(New SqlParameter("@amount", CoinAmount))
                        pList.Add(New SqlParameter("@source", 3))
                        pList.Add(New SqlParameter("@type", 2))
                        pList.Add(New SqlParameter("@customerID", CustomerID))
                        pList.Add(New SqlParameter("@tempWalletTxID", T.TxID))
                        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spCreateAgreement", pList.ToArray()).ConfigureAwait(False)

                        Dim counter As Integer = DT.Rows(0).Item("counterID")
                        Dim agreementID As Integer = DT.Rows(0).Item("id")

                        'Dim url As String = "https://hooks.zapier.com/hooks/catch/12661/ood2vws/?name=" & SignerName & "&email=" & SignerEmail & "&number=" & counter & "&usd=" & usd & "&usdc=" & CoinAmount & "&dt1=" & dtUA & "&dt2=" & dtUS
                        Dim url As String = TempWalletAgreementHook & "?name=" & SignerName & "&email=" & SignerEmail & "&number=" & counter & "&usd=" & usd & "&usdc=" & CoinAmount & "&dt1=" & dtUA & "&dt2=" & dtUS

                        Dim resp = Await wc.DownloadStringTaskAsync(url).ConfigureAwait(False)
                        Dim ser As New JavaScriptSerializer()
                        Dim o As Object = ser.DeserializeObject(resp)
                        If TypeOf o Is Generic.Dictionary(Of String, Object) Then
                            Dim d = CType(o, Generic.Dictionary(Of String, Object))
                            If d("status") = "success" Then
                                Dim newStatus As Integer = 1
                                Dim lastError As String = Nothing
                                Dim txID As String = Nothing
                                If Not waitForSignAgrrement Then
                                    Await Logger.SendEmailNotificationAsync("agreement", $"{CoinAmount.ToString()} arriving. customer email: {SignerEmail}")
                                    newStatus = 3
                                    Dim reserve As Decimal = 0
                                    If T.Coin.CoinCode.ToLower = "eth" Then
                                        reserve = T.Amount
                                    End If
                                    Await ReplenishmentHandler.ReplenishGasIfNeeded(PendingTransactionHandler.EthReplenishment, TempWallet, FiatCode, reserve, T.Coin.CoinCode, "").ConfigureAwait(False)
                                    Dim tr = Await GlobalStaffingCrypto.Crypto.SendAsync(TempWallet, TempWalletPrivateKey, IncomingAddress, T.Coin, T.Amount, Nothing).ConfigureAwait(False)
                                    If tr Is Nothing OrElse tr.LastError IsNot Nothing OrElse String.IsNullOrEmpty(tr.TxID) Then
                                        Logger.Log("TempWalletHandler.RunAsync", "Failed to transfer from TempWallet: " & CoinAmount & " - " & TempWallet & " tBlock:" & TempWalletLastBlock & " lblock:" & lastBlockRead & " " & " / txID:" & T.TxID & " " & tr?.LastError?.ToString)
                                        lastError = "Failed to transfer from entry wallet"
                                    Else
                                        txID = tr.TxID
                                        balance -= T.Amount
                                        Await GlobalStaffingCrypto.Crypto.WaitReceipt(T.Coin, TempWalletPrivateKey, tr.TxID).ConfigureAwait(False)

                                        Logger.Log("TempWalletHandler.RunAsync", "TEST -  success transfer from TempWallet: " & CoinAmount & " - " & TempWallet & " tBlock:" & TempWalletLastBlock & " lblock:" & lastBlockRead & " " & " / txID:" & T.TxID)
                                    End If
                                End If

                                Dim id As String = d("id")
                                pList.Clear()
                                pList.Add(New SqlParameter("@id", agreementID))
                                pList.Add(New SqlParameter("@documentID", id))
                                pList.Add(New SqlParameter("@status", newStatus))
                                If Not String.IsNullOrEmpty(txID) Then pList.Add(New SqlParameter("@entryWalletTxID", txID))
                                If Not String.IsNullOrEmpty(lastError) Then pList.Add(New SqlParameter("@lastError", lastError))
                                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", pList.ToArray()).ConfigureAwait(False)

                                GlobalStaffing.SessionBasket.ResetExchangeBalances(CustomerID)
                                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, IncomingAddress, "USDC")
                            Else
                                Logger.Log("TempWalletHandler.RunAsync", "response status is not succesful. " + resp)
                            End If
                        Else
                            Logger.Log("TempWalletHandler.RunAsync", "cannot to decode the response. " + resp)
                        End If
                    Next

                    TempWalletLastBlock = CULng(trList.Max(Function(x) x.BlockNumber))
                    pList.Clear()
                    pList.Add(New SqlParameter("@id", CustomerID))
                    pList.Add(New SqlParameter("@tempWalletLastBlock", CLng(TempWalletLastBlock)))
                    Dim dtResult = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateCustomerLastBlock", pList.ToArray()).ConfigureAwait(False)
                Else
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", CustomerID))
                    pList.Add(New SqlParameter("@tempWalletLastBlock", CLng(lastBlockRead)))
                    Dim dtResult = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateCustomerLastBlock", pList.ToArray()).ConfigureAwait(False)
                End If

            Catch ex As Exception
                Logger.Log("TempWalletHandler.RunAsync", ex)
            Finally
                lock.Release()
            End Try
        End If
    End Function
End Class
