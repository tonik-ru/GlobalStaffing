Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports GlobalStaffingService.ScheduleHandler

<WorkingPeriod(30)>
Public Class CommonDepositSchedule
    Inherits CommonHandlerBase

    Private dtSchedules As DataTable
    Private dsCust As DataSet
    Private Apps As List(Of CustomerApp)
    Private AccountsCache As Dictionary(Of String, PlaidApiClient.Models.ListAccountsResponse)

    Protected Overrides Async Function RunAsync() As Task
        Try
            dtSchedules = Await GlobalStaffing.SessionBasket.AllDepositSchedulesAsync().ConfigureAwait(False)
            Dim customerIDs As String = String.Join(",", dtSchedules.Select().Select(Function(x) x("customerID").ToString()).Distinct())
            If String.IsNullOrEmpty(customerIDs) Then Return
            dsCust = Await LoadCustomers(customerIDs).ConfigureAwait(False)
            Dim appIDs = dtSchedules.Select().Select(Function(x) GlobalStaffing.Common.ConvertInteger(x("fromAppID"))).ToList

            appIDs.AddRange(dtSchedules.Select().Select(Function(x) GlobalStaffing.Common.ConvertInteger(x("toAppID"))))
            Apps = GetCustomerApps(customerIDs, appIDs.Distinct)

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@customerID", -1))
            Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetPendingDepositTransactions", pList.ToArray()).ConfigureAwait(False)
            If dt.Rows.Count > 0 Then
                Await ProcessTransactions(dt).ConfigureAwait(False)
            End If
            Await ProcessSchedules(dt).ConfigureAwait(False)
        Catch ex As Exception
            Logger.Log("CommonDepositSchedule.RunAsync", ex)
        End Try
    End Function

    Private Async Function ProcessTransactions(dt As DataTable) As Task
        For Each R As DataRow In dt.Select("confirmStatus=4") 'In Progress
            If Service1.isPaused(GlobalStaffing.Common.ConvertInteger(R("customerID"))) Then Continue For
            Dim T = New DepositTransaction(R)
            Await CheckProcessing(T).ConfigureAwait(False)
        Next
        For Each R As DataRow In dt.Select("confirmStatus=1") 'Pending
            If Service1.isPaused(GlobalStaffing.Common.ConvertInteger(R("customerID"))) Then Continue For
            Dim T = New DepositTransaction(R)
            Await ProcessPending(T).ConfigureAwait(False)
        Next
    End Function

    Private Async Function CheckProcessing(T As DepositTransaction) As Task
        Try

            Dim lastError As Exception = Nothing

            Dim S = dtSchedules.Select($"id={T.scheduleID}").FirstOrDefault()
            Try
                Dim newConfirmStatus = eTransactionStatus.Processing
                Dim pList As New List(Of SqlParameter)
                If T.exchangeTicketID > 0 Then
                    Dim result = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(T.exchangeTicketID, True).ConfigureAwait(False)
                    If result.Status = ExchangeTaskStatus.StatusCancelled Then
                        newConfirmStatus = eTransactionStatus.Cancelled
                    ElseIf result.Status = ExchangeTaskStatus.StatusCompleted AndAlso Not String.IsNullOrEmpty(result.txID) Then
                        newConfirmStatus = eTransactionStatus.Complete

                        pList.Add(New SqlParameter("@fromTransactionID", result.outTxID))
                        pList.Add(New SqlParameter("@toTransactionID", result.txID))
                    End If
                    pList.Add(New SqlParameter("@exchangeState", result.State))
                ElseIf Not String.IsNullOrEmpty(T.fromTransactionID) Then
                    If S Is Nothing Then
                        Logger.Log("CommonDepositSchedule.CheckProcessing", $"Schedule (ID={T.scheduleID.ToString()}) not found for transaction {T.ID.ToString()}")
                        Return
                    End If
                    Dim coin = CoinList.FindCoin(GlobalStaffing.Common.ConvertString(S("fromBankName")), GlobalStaffing.Common.ConvertString(S("fromNetwork")))
                    If coin Is Nothing Then
                        Logger.Log("CommonDepositSchedule.CheckProcessing", $"Coin ({GlobalStaffing.Common.ConvertString(S("fromBankName"))}) not found for deposit schedule {S("id")}")
                        Return
                    End If
                    Dim tsr = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(New TransferEvent(coin, T.fromTransactionID), Nothing, coin, 12).ConfigureAwait(False)
                    newConfirmStatus = tsr.Status
                End If
                pList.Add(New SqlParameter("@id", T.ID))
                pList.Add(New SqlParameter("@confirmDate", Now))
                pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                Await GlobalStaffing.DB.ExecuteAsync(CN, "spSaveDepositTransaction", pList.ToArray()).ConfigureAwait(False)
            Catch ex As Exception
                lastError = ex
            End Try

            If lastError IsNot Nothing Then
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", S("id")))
                pList.Add(New SqlParameter("@lastRun", Now))
                pList.Add(New SqlParameter("@updateBy", DBNull.Value))
                pList.Add(New SqlParameter("@lastError", lastError.Message))

                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveDepositSchedule", pList.ToArray()).ConfigureAwait(False)
                Logger.Log("CommonDepositSchedule.Checkprocessing", lastError)
            End If
        Catch ex As Exception
            Logger.Log("CommonDepositSchedule.CheckProcessing", ex)
        End Try

    End Function

    Private Async Function ProcessPending(T As DepositTransaction) As Task
        Try
            Dim lastError As Exception = Nothing
            Dim S = dtSchedules.Select($"id={T.scheduleID}").FirstOrDefault()
            Dim C = dsCust.Tables(0).Select($"id={T.customerID}").FirstOrDefault()
            Dim fromApp = Apps.FirstOrDefault(Function(x) x.ID = GlobalStaffing.Common.ConvertInteger(S("fromAppID")))
            Dim toApp = Apps.FirstOrDefault(Function(x) x.ID = GlobalStaffing.Common.ConvertInteger(S("toAppID")))
            If fromApp Is Nothing Then
                Logger.Log("CommonDepositSchedule.ProcessPending", $"FromApp is not found. Schedule ID={T.scheduleID}, appID={S("fromAppID")}")
                Return
            End If
            If toApp Is Nothing Then
                Logger.Log("CommonDepositSchedule.ProcessPending", $"ToApp is not found. Schedule ID={T.scheduleID}, appID={S("toAppID")}")
                Return
            End If
            If fromApp.isViewOnly Then
                Logger.Log("CommonDepositSchedule.ProcessPending", $"FromApp is view only. Schedule ID={T.scheduleID}")
                Return
            End If
            Try
                If S Is Nothing Then
                    Logger.Log("CommonDepositSchedule.ProcessPending", $"Schedule (ID={T.scheduleID}) not found for transaction {T.ID}")
                    Return
                End If
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", T.ID))
                pList.Add(New SqlParameter("@confirmDate", Now))
                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                If isBankSource(S) Then
                    Dim toCoin = CoinList.FindCoin(toApp.bankName, toApp.Network)
                    'Dim sendWyre = Deposits.FirstOrDefault(Function(x) x.ID = S.sendWyreID)
                    Dim proxy As String = GlobalStaffing.SessionBasket.GetProxy(T.customerID, fromApp.proxyID, True)
                    Dim res = Await GlobalStaffingCrypto.Crypto.RequestDeposit(fromApp.exchangeID, fromApp.apiKey, fromApp.SecretKey, fromApp.bankID, toApp.bankID, toCoin, T.transferAmount, proxy, "D" + T.ID.ToString()).ConfigureAwait(False)
                    If Not String.IsNullOrEmpty(res.LastError) Then
                        Throw New Exception(res.LastError)
                    End If
                    pList.Add(New SqlParameter("@exchangeTicketID", res.TaskID))
                    pList.Add(New SqlParameter("@exchangeState", res.State))
                ElseIf isWalletSource(S) Then
                    Dim fromCoin = CoinList.FindCoin(fromApp.bankName, fromApp.Network)
                    If fromCoin Is Nothing Then Return
                    Dim toCoin = CoinList.FindCoin(toApp.bankName, toApp.Network)
                    'Dim privateKey = Service1.GetVaultString(S.fromApp.SecretKey)
                    Dim amount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(fromCoin.CoinCode, GlobalStaffing.Common.ConvertString(C("fiatCode")), T.transferAmount).ConfigureAwait(False)
                    Dim regularRepl = ReplenishmentHandler.GetReplenishment(GlobalStaffing.Common.ConvertString(C("themeURL")), fromCoin)
                    If C("allowGasReplenishment") = 0 Then
                        regularRepl.FromAddress = Nothing
                        regularRepl.PrivateKeyId = Nothing
                    End If
                    If Not String.IsNullOrEmpty(C("gasWallet")) Then
                        regularRepl.FromAddress = C("gasWallet")
                        regularRepl.PrivateKeyId = C("gasWalletPrivateKeyID")
                        regularRepl.PrivateKey = Await GlobalStaffing.Common.GetVaultStringAsync(regularRepl.PrivateKeyId).ConfigureAwait(False)
                    End If
                    If fromCoin IsNot toCoin Then
                        Dim res = Await GlobalStaffingCrypto.Crypto.Exchange(fromApp.bankID, fromApp.SecretKey, toApp.bankID, fromCoin, toCoin, Now.AddHours(4), 0, amount, -1, Nothing, Nothing, False, "", False, regularRepl.FromAddress, regularRepl.PrivateKey, "", 0, GlobalStaffing.Common.ConvertString(C("exchangeApiKey")), Await GlobalStaffing.Common.GetVaultStringAsync(GlobalStaffing.Common.ConvertString(C("exchangeSecretKeyID"))).ConfigureAwait(False), GlobalStaffing.Common.ConvertString(C("exchangeProxy")), 1D, Nothing, 0, Nothing, TimeSpan.Zero, 0, "", 1, "D" + T.ID.ToString(), 0).ConfigureAwait(False)
                        If res IsNot Nothing Then
                            If Not String.IsNullOrEmpty(res.LastError) Then
                                Throw New Exception(res.LastError)
                            End If
                            pList.Add(New SqlParameter("@exchangeTicketID", res.TaskID))
                            pList.Add(New SqlParameter("@exchangeState", res.State))

                        End If
                    Else
                        If fromCoin.CoinCode.ToLower <> "btc" AndAlso PendingTransactionHandler.IsEthReplenishmentAvailable(GlobalStaffing.Common.ConvertString(C("themeURL")), fromCoin) Then
                            Dim reserve As Decimal = 0
                            If fromCoin.CoinCode.ToLower = "eth" Then
                                reserve = amount
                            End If
                            Dim replConfig = HandlerBase.GetReplenishmentConfig(eReplenishmentType.Regular, C, fromApp)
                            Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(GlobalStaffing.Common.ConvertString(C("themeURL")), Nothing, 0, 0, 0, replConfig, fromApp.bankID, GlobalStaffing.Common.ConvertString(C("fiatCode")), reserve, fromCoin, "", False).ConfigureAwait(False)
                            If String.IsNullOrEmpty(id) Then
                                Return
                            End If
                        End If
                        Dim res = Await PendingTransactionHandler.SendAsync(CN, Nothing, 0, 0, 0, fromApp.bankID, fromApp.SecretKey, fromApp.SignerKey, fromApp.secretKeyID, fromApp.signerKeyID, toApp.bankID, fromCoin, amount * CDec(Math.Pow(10, fromCoin.Decimals)), Nothing, Nothing, False, False, "deposit" & GlobalStaffing.Common.ConvertInteger(S("id"))).ConfigureAwait(False)
                        If res IsNot Nothing Then
                            If res.LastError Is Nothing AndAlso Not String.IsNullOrEmpty(res.TxID) Then
                                pList.Add(New SqlParameter("@fromTransactionID", res.TxID))
                                pList.Add(New SqlParameter("@toTransactionID", res.TxID))
                            End If
                        End If
                    End If
                End If
                Await GlobalStaffing.DB.ExecuteAsync(CN, "spSaveDepositTransaction", pList.ToArray()).ConfigureAwait(False)
            Catch ex As Exception
                lastError = ex
            End Try

            If lastError IsNot Nothing Then
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", GlobalStaffing.Common.ConvertInteger(S("id"))))
                pList.Add(New SqlParameter("@lastRun", Now))
                pList.Add(New SqlParameter("@updateBy", DBNull.Value))
                pList.Add(New SqlParameter("@lastError", lastError.Message))

                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveDepositSchedule", pList.ToArray()).ConfigureAwait(False)

                pList.Clear()
                pList.Add(New SqlParameter("@id", T.ID))
                pList.Add(New SqlParameter("@confirmDate", Now))
                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Unknown))
                Await GlobalStaffing.DB.ExecuteAsync(CN, "spSaveDepositTransaction", pList.ToArray()).ConfigureAwait(False)

                Logger.Log("CommonDepositSchedule.ProcessPending", lastError)
            End If
        Catch ex As Exception
            Logger.Log("CommonDepositSchedule.ProcessPending", ex)
        End Try

    End Function

    Private Function isBankSource(s As DataRow) As Boolean
        Return Not Convert.IsDBNull(s("fromAppID")) AndAlso Not Convert.IsDBNull(s("fromPlaidTokenID"))
    End Function

    Private Function isWalletSource(s As DataRow) As Boolean
        Dim fromCoin = CoinList.FindCoin(GlobalStaffing.Common.ConvertString(s("frombankName")), GlobalStaffing.Common.ConvertString(s("fromNetwork")))
        If fromCoin Is Nothing Then Return False
        Dim toCoin = CoinList.FindCoin(GlobalStaffing.Common.ConvertString(s("tobankName")), GlobalStaffing.Common.ConvertString(s("toNetwork")))
        If toCoin Is Nothing Then Return False
        If Not GlobalStaffing.Common.isValidCoinAddress(fromCoin, GlobalStaffing.Common.ConvertString(s("fromBankID"))) OrElse Not GlobalStaffing.Common.isValidCoinAddress(toCoin, GlobalStaffing.Common.ConvertString(s("toBankID"))) Then Return False
        Return True
        'next line moved to caller method and converted to error throw
        'Return Not String.IsNullOrEmpty(s.fromApp.secretKeyID)
    End Function

    Private Async Function ProcessSchedules(dtTransactions As DataTable) As Task
        Try
            For Each S In dtSchedules.Select("active>0 and (minBalance>0 or transferAmount>0)")
                If Service1.isPaused(GlobalStaffing.Common.ConvertInteger(S("customerID"))) Then Continue For
                If GlobalStaffing.Common.ConvertBoolean(S("active")) AndAlso (isBankSource(S) OrElse isWalletSource(S)) AndAlso
                    GlobalStaffing.Common.ConvertDate(S("lastRun")).Date.AddDays(GlobalStaffing.Common.ConvertInteger(S("frequency"))) < Now AndAlso
                    GlobalStaffing.Common.ConvertDate(S("lastTxDate")) < Today Then
                    Await ProcessItemAsync(S, dtTransactions).ConfigureAwait(False)
                End If
            Next
        Finally
            AccountsCache?.Clear()
        End Try
    End Function

    Private Async Function ProcessItemAsync(S As DataRow, dtTransactions As DataTable) As Task
        Dim lastError As Exception = Nothing

        Try
            Dim currentBalance As Decimal = 0
            Dim bankBalanace As Decimal = 0
            Dim fromApp = Apps.FirstOrDefault(Function(x) x.ID = GlobalStaffing.Common.ConvertInteger(S("fromAppID")))
            If isBankSource(S) Then
                Dim dsPlaids = SessionBasket.Plaids(GlobalStaffing.Common.ConvertInteger(S("customerID")))
                Dim Plaids = dsPlaids.Tables(1).Select.Select(Function(x) New PlaidAccount(x)).ToList()
                Dim R = dsPlaids.Tables(0).Select($"id={GlobalStaffing.Common.ConvertInteger(S("fromPlaidTokenID"))}").FirstOrDefault()
                Dim fromPlaid = New PlaidToken(R, Plaids)

                Dim client As New PlaidApiClient.ApiClient(GlobalStaffing.PlaidTokenController.PlaidEnv, GlobalStaffing.PlaidTokenController.client_id, GlobalStaffing.PlaidTokenController.Secret, GlobalStaffing.PlaidTokenController.PLAID_PUBLIC_KEY)
                Dim accounts As PlaidApiClient.Models.ListAccountsResponse = Nothing
                If Not AccountsCache.TryGetValue(fromPlaid.accessToken, accounts) Then
                    'accounts = Await client.ListAccountsAsync(S.fromPlaid.accessToken).ConfigureAwait(False)
                    accounts = client.GetBalances(fromPlaid.accessToken)
                    AccountsCache(fromPlaid.accessToken) = accounts
                    IO.File.AppendAllText("c:\log\plaidHit.txt", Now & " - depositSchedule - " & GlobalStaffing.Common.ConvertInteger(S("customerID")) & ": " & S("id").ToString() & vbCrLf)
                End If
                If accounts IsNot Nothing Then
                    Dim match = System.Text.RegularExpressions.Regex.Match(fromApp.bankName, "^(.*)(?'mask'\d\d\d\d)$")
                    If match.Success Then
                        Dim mask = match.Groups("mask").Value

                        Dim acc = fromPlaid.Accounts.FirstOrDefault(Function(x) If(x.maskCustom = "", x.mask, x.maskCustom) = mask)
                        If acc IsNot Nothing Then
                            Dim tRows = dtTransactions.Select($"scheduleID={S("id")}")
                            Dim account = accounts.accounts.FirstOrDefault(Function(x) x.mask = acc.mask)

                            If account IsNot Nothing AndAlso account.balances IsNot Nothing Then
                                If account.balances.available > 0 Then
                                    currentBalance = account.balances.available
                                Else
                                    currentBalance = account.balances.current
                                End If
                                bankBalanace = currentBalance

                                If tRows.Count > 0 Then
                                    currentBalance -= tRows.Sum(Function(y) GlobalStaffing.Common.ConvertDecimal(y("transferAmount")))
                                    Dim sd As Date = tRows.Min(Function(y) GlobalStaffing.Common.ConvertDate(y("createDate")))
                                    Dim al As New List(Of String)
                                    al.Add(account.account_id)
                                    Dim trResp = client.ListTransactions(fromPlaid.accessToken, sd, Today.AddDays(1), al, 500, 0)
                                    If trResp IsNot Nothing AndAlso trResp.Transactions IsNot Nothing Then
                                        For Each T In trResp.Transactions
                                            Dim amount As Decimal = T.Amount
                                            Dim tr = tRows.FirstOrDefault(Function(x) GlobalStaffing.Common.ConvertDecimal(x("transferAmount")) = Math.Abs(amount))
                                            If tr IsNot Nothing Then
                                                currentBalance += amount
                                                If GlobalStaffing.Common.ConvertInteger(tr("confirmStatus")) <> eTransactionStatus.ProcessingInt Then
                                                    Dim confirmStatus = eTransactionStatus.ProcessingInt
                                                    Dim confirmDate = Now
                                                    Dim pList As New List(Of SqlParameter)
                                                    pList.Add(New SqlParameter("@id", tr("id")))
                                                    pList.Add(New SqlParameter("@confirmStatus", tr("confirmStatus")))
                                                    pList.Add(New SqlParameter("@confirmDate", tr("confirmDate")))
                                                    pList.Add(New SqlParameter("@fromTransactionID", T.TransactionId))
                                                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveDepositTransaction", pList.ToArray()).ConfigureAwait(False)
                                                End If
                                            End If
                                        Next
                                    End If
                                End If
                            End If
                        End If
                    End If
                End If
            Else
                Dim coin = CoinList.FindCoin(fromApp.bankName, fromApp.Network)
                If coin Is Nothing Then
                    Logger.Log("DepositScheduleHandler.ProcessPending", $"Coin ({fromApp.bankName}) not found for deposit schedule {S("id")}")
                    Throw New Exception($"Coin ({fromApp.bankName}) not found for deposit schedule {S("id")}")
                End If
                currentBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(fromApp.bankID, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals)) ' TODO make it working for Bitcoin also
                Dim FiatCode = GlobalStaffing.Common.ConvertString(dsCust.Tables(0).Select($"id={S("customerID")}").First()("fiatCode"))
                currentBalance = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(coin.CoinCode, FiatCode, currentBalance).ConfigureAwait(False)
                If coin.CoinCode.ToLower() = "eth" Then currentBalance -= 1 ' adjust for gas reserve
                bankBalanace = currentBalance
            End If
            Dim minBalance = GlobalStaffing.Common.ConvertDecimal(S("minBalance"))
            Dim transferAmount = GlobalStaffing.Common.ConvertDecimal(S("transferAmount"))
            If currentBalance > minBalance AndAlso currentBalance >= (minBalance + transferAmount + 0.31D) Then
                Dim amount As Decimal = Math.Floor(currentBalance - minBalance) ' clear cents to zero to be visible for day cents
                If transferAmount > 0 Then
                    amount = transferAmount
                End If
                Dim T As New DepositTransaction With {
                                    .ID = -1,
                                    .scheduleID = S("id"),
                                    .createDate = Now,
                                    .startingBalance = currentBalance,
                                    .transferAmount = amount + (Today.Day * 0.01D),
                                    .confirmDate = Now,
                                    .confirmStatus = eTransactionStatus.Pending
                                }
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", T.ID))
                pList.Add(New SqlParameter("@scheduleID", T.scheduleID))
                pList.Add(New SqlParameter("@createDate", T.createDate))
                pList.Add(New SqlParameter("@startingBalance", T.startingBalance))
                pList.Add(New SqlParameter("@transferAmount", T.transferAmount))
                pList.Add(New SqlParameter("@confirmDate", T.confirmDate))
                pList.Add(New SqlParameter("@confirmStatus", T.confirmStatus))
                Dim dtSave = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveDepositTransaction", pList.ToArray()).ConfigureAwait(False)
                'If dtSave.Rows.Count > 0 Then
                '    T.ID = GlobalStaffing.Common.ConvertInteger(dtSave.Rows(0)("id"))
                '    TryCast(Transactions, List(Of DepositTransaction))?.Add(T)
                'End If
                pList.Clear()
                pList.Add(New SqlParameter("@id", S("id")))
                pList.Add(New SqlParameter("@lastRun", Now))
                pList.Add(New SqlParameter("@updateBy", DBNull.Value))
                pList.Add(New SqlParameter("@lastcheck", Now))
                pList.Add(New SqlParameter("@fromBankBalance", bankBalanace))
                pList.Add(New SqlParameter("@lastError", ""))
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveDepositSchedule", pList.ToArray()).ConfigureAwait(False)
            Else
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", S("id")))
                pList.Add(New SqlParameter("@updateBy", DBNull.Value))
                pList.Add(New SqlParameter("@lastcheck", Now))
                pList.Add(New SqlParameter("@fromBankBalance", bankBalanace))
                pList.Add(New SqlParameter("@lastError", ""))

                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveDepositSchedule", pList.ToArray()).ConfigureAwait(False)
            End If
        Catch ex As Exception
            lastError = ex
        End Try

        If lastError IsNot Nothing Then
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", S("id")))
            pList.Add(New SqlParameter("@lastRun", Now))
            pList.Add(New SqlParameter("@updateBy", DBNull.Value))
            pList.Add(New SqlParameter("@lastError", lastError.Message))

            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveDepositSchedule", pList.ToArray()).ConfigureAwait(False)
            Logger.Log("DepositScheduleHandler.ProcessItemAsync", lastError)
        End If

        GlobalStaffing.SessionBasket.ResetDepositSchedule(GlobalStaffing.Common.ConvertInteger(S("customerID")))
    End Function

End Class
