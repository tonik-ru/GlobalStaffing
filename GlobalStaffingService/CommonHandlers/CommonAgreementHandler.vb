
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto

<WorkingPeriod(30)>
Public Class CommonAgreementHandler
    Inherits CommonHandlerBase

    Private Const waitForSignAgreement As Boolean = False

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@customerID", -1))
            pList.Add(New SqlParameter("@status", -1))
            Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetAgreements", pList.ToArray()).ConfigureAwait(False)
            If dt.Rows.Count = 0 Then Return

            Dim customerIDs As String = String.Join(",", dt.Select().Select(Function(x) x("customerID").ToString()).Distinct())
            pList.Clear()
            pList.Add(New SqlParameter("@getAll", 0))
            pList.Add(New SqlParameter("@ids", customerIDs))
            Dim dsCust = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", pList.ToArray).ConfigureAwait(False)
            dsCust.Relations.Add(New DataRelation("CustomerCoins", dsCust.Tables(0).Columns("id"), dsCust.Tables(1).Columns("customerID")))
            dsCust.Relations.Add(New DataRelation("CustomerAccounts", dsCust.Tables(0).Columns("id"), dsCust.Tables(2).Columns("customerID")))
            dsCust.Relations.Add(New DataRelation("LastBlocks", dsCust.Tables(0).Columns("id"), dsCust.Tables(4).Columns("customerID")))

            Dim Apps As New List(Of CustomerApp)
            dt.Select().Select(Function(x) GlobalStaffing.Common.ConvertInteger(x("customerID"))).Distinct().ToList().ForEach(Sub(y) Apps.AddRange(GlobalStaffing.SessionBasket.Apps(y).Select("archiveDate is null").Select(Function(R) New CustomerApp(R, ""))))

            For Each R As DataRow In dt.Select()
                Dim CustomerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
                If CustomerID = 0 Then Continue For
                If Service1.isPaused(CustomerID) Then Continue For
                Dim appGroupID = GlobalStaffing.Common.ConvertInteger(dsCust.Tables(2).Select($"customerID={CustomerID.ToString()} and typeID=1").FirstOrDefault()("appGroupID"))
                If appGroupID = 0 Then Continue For
                Dim inApp = Apps.FirstOrDefault(Function(x) x.groupID = appGroupID)
                If inApp Is Nothing Then Continue For
                Dim toCoin = CoinList.FindCoin(inApp.bankName, inApp.Network)
                If toCoin Is Nothing Then toCoin = CoinList.FindCoin("USDC", "ETH")
                If GlobalStaffing.Common.ConvertInteger(R("status")) = 3 Then
                    If GlobalStaffing.Common.ConvertInteger(R("source")) = 3 Then 'from Wallet
                        Dim TE As New TransferEvent(toCoin, R("entryWalletTxID").ToString)
                        Dim newConfirmStatus As eTransactionStatus = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(TE, Nothing, toCoin, 12).ConfigureAwait(False)
                        If newConfirmStatus = eTransactionStatus.Complete Then
                            pList.Clear()
                            pList.Add(New SqlParameter("@id", R("id")))
                            pList.Add(New SqlParameter("@status", 4))
                            Dim dtA = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", pList.ToArray()).ConfigureAwait(False)
                            GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, inApp.bankID, inApp.bankName)
                            GlobalStaffing.SessionBasket.ResetExchangeBalances(CustomerID)
                        ElseIf newConfirmStatus = eTransactionStatus.Cancelled Then
                            Dim lastError As String = "Transasation cancelled, will try again "
                            pList.Clear()
                            pList.Add(New SqlParameter("@id", R("id")))
                            pList.Add(New SqlParameter("@status", 2))
                            pList.Add(New SqlParameter("@lastError", lastError))
                            Dim dtA = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", pList.ToArray()).ConfigureAwait(False)

                            Logger.Log("CommonAgreementHandler.RunAsync", lastError & R("id"))
                        End If
                    Else 'from exchange
                        Dim result = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(R("exchangeTask"), True).ConfigureAwait(False)
                        If Not String.IsNullOrEmpty(result.txID) Then
                            pList.Clear()
                            pList.Add(New SqlParameter("@id", R("id")))
                            pList.Add(New SqlParameter("@status", 4))
                            Dim dtA = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", pList.ToArray()).ConfigureAwait(False)
                            GlobalStaffing.SessionBasket.ResetExchangeBalances(CustomerID)
                            GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, inApp.bankID, inApp.bankName)
                        End If
                    End If
                ElseIf GlobalStaffing.Common.ConvertInteger(R("status")) = 2 Then
                    Dim cRow = dsCust.Tables(0).Select($"id={CustomerID.ToString()}").FirstOrDefault()
                    If cRow Is Nothing Then Continue For
                    Dim themeURL = GlobalStaffing.Common.ConvertString(cRow("themeURL"))
                    If String.IsNullOrEmpty(themeURL) Then Continue For
                    Dim TempWallet = GlobalStaffing.Common.ConvertString(cRow("tempWallet"))
                    If String.IsNullOrEmpty(TempWallet) Then Continue For
                    Dim TempWalletPrivateKeyID = GlobalStaffing.Common.ConvertString(cRow("tempWalletPrivateKeyID"))
                    If String.IsNullOrEmpty(TempWalletPrivateKeyID) Then Continue For
                    Dim TempWalletPrivateKey = Await GlobalStaffing.Common.GetVaultStringAsync(TempWalletPrivateKeyID).ConfigureAwait(False)
                    If String.IsNullOrEmpty(TempWalletPrivateKey) Then Continue For
                    Dim FiatCode = GlobalStaffing.Common.ConvertString(cRow("fiatCode"))
                    If String.IsNullOrEmpty(FiatCode) Then FiatCode = "USD"
                    Dim source As Integer = GlobalStaffing.Common.ConvertInteger(R("source"))
                    Dim amount As Decimal = GlobalStaffing.Common.ConvertDecimal(R("amount"))
                    pList.Clear()
                    pList.Add(New SqlParameter("@id", R("id")))
                    Dim lastError As String = Nothing
                    If source = 3 AndAlso waitForSignAgreement Then
                        Dim reserve As Numerics.BigInteger = 0
                        If toCoin.CoinCode.ToLower <> "btc" Then
                            If toCoin.CoinCode.ToLower = "eth" Then reserve = amount * CDec(Math.Pow(10, toCoin.Decimals))
                            Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(themeURL, Nothing, 0, 0, 0, PendingTransactionHandler.EthReplenishment, TempWallet, FiatCode, reserve, toCoin, "", True).ConfigureAwait(False)
                            If String.IsNullOrEmpty(id) Then
                                Return
                            End If
                        End If

                        Dim T = Await PendingTransactionHandler.SendAsync(CN, Nothing, 0, 0, 0, TempWallet, TempWalletPrivateKey, Nothing, TempWalletPrivateKeyID, Nothing, inApp.bankID, toCoin, amount * CDec(Math.Pow(10, toCoin.Decimals)), Nothing, Nothing, False, False, "agrement" & R("id")).ConfigureAwait(False)
                        If T Is Nothing OrElse T.LastError IsNot Nothing OrElse String.IsNullOrEmpty(T.TxID) Then
                            Logger.Log("CommonAgreementHandler.RunAsync", "Failed to transfer from TempWallet: " & amount & " - " & TempWallet & " " & T?.LastError?.ToString())
                            lastError = "Failed to transfer from entry wallet"
                        End If
                        pList.Add(New SqlParameter("@entryWalletTxID", T.TxID))
                        pList.Add(New SqlParameter("@status", 3))
                    Else
                        Continue For
                    End If
                    If Not String.IsNullOrEmpty(lastError) Then
                        pList.Add(New SqlParameter("@lastError", lastError))
                    End If
                    Dim dtA = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", pList.ToArray()).ConfigureAwait(False)
                End If
            Next

        Catch ex As Exception
            Logger.Log("CommonAgreementHandler.RunAsync", ex)
        End Try
    End Function
End Class
