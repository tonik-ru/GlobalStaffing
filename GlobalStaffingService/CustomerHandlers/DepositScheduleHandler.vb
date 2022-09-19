
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports GlobalStaffingService

<WorkingPeriod(30.0)>
Public Class DepositScheduleHandler
    Inherits HandlerBase
    Protected Transactions As IEnumerable(Of DepositTransaction)
    'Protected PlaidAccounts As IEnumerable(Of PlaidAccount)
    'Protected PlaidTokens As IEnumerable(Of PlaidToken)
    'Protected Deposits As IEnumerable(Of SendWyreDeposit)
    Protected Schedules As IEnumerable(Of GlobalStaffingType.DepositSchedule)
    Private Shared LastSchedulingTime As New Dictionary(Of Integer, Date)
    Private AccountsCache As Dictionary(Of String, PlaidApiClient.Models.ListAccountsResponse)
    Private Shared SessionBasketSync As New Threading.SemaphoreSlim(1, 1)
    Protected Overrides Async Function RunAsync() As Task
        SubTask.Enter("RunAsync")
        Try
            Await SessionBasketSync.WaitAsync()
            'Dim dsDeposits As DataSet
            Dim dtSchedules As DataTable
            Dim dtTransactions As DataTable
            Try
                'dsDeposits = Await GlobalStaffing.SessionBasket.DepositSendWyreAsync(CustomerID).ConfigureAwait(False)
                dtSchedules = Await GlobalStaffing.SessionBasket.DepositScheduleAsync(CustomerID).ConfigureAwait(False)
                dtTransactions = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetPendingDepositTransactions", {New SqlParameter("@customerID", CustomerID)}).ConfigureAwait(False)
            Finally
                SessionBasketSync.Release()
            End Try

            Transactions = dtTransactions.Select.Select(Function(x) New DepositTransaction(x))
            'PlaidAccounts = dsDeposits.Tables(2).Select.Select(Function(x) New PlaidAccount(x))
            'PlaidTokens = dsDeposits.Tables(1).Select.Select(Function(x) New PlaidToken(x, PlaidAccounts))
            'Deposits = dsDeposits.Tables(0).Select.Select(Function(x) New SendWyreDeposit(x, PlaidTokens))
            Schedules = dtSchedules.Select().Select(Function(x) New GlobalStaffingType.DepositSchedule(x, Apps, PlaidTokens))
            AccountsCache = New Dictionary(Of String, PlaidApiClient.Models.ListAccountsResponse)

            'In Progress
            For Each T In Transactions.Where(Function(x) x.confirmStatus = eTransactionStatus.Processing)
                If Service1.isPaused(CustomerID) Then Return
                Await CheckProcessing(T).ConfigureAwait(False)
            Next

            'Pending
            For Each T In Transactions.Where(Function(x) x.confirmStatus = eTransactionStatus.Pending)
                If Service1.isPaused(CustomerID) Then Return
                Await ProcessPending(T).ConfigureAwait(False)
            Next
            Dim lastRun As Date
            If Not LastSchedulingTime.TryGetValue(CustomerID, lastRun) OrElse lastRun.AddMinutes(5) <= Now Then
                LastSchedulingTime(CustomerID) = Now
                For Each S In Schedules.Where(Function(x) x.minBalance > 0 OrElse x.transferAmount > 0)
                    If Service1.isPaused(CustomerID) Then Return
                    If S.active AndAlso (isBankSource(S) OrElse isWalletSource(S)) AndAlso
                        S.lastRun.Date.AddDays(S.frequency) < Now AndAlso
                        Transactions.Where(Function(x) x.scheduleID = S.ID AndAlso x.createDate >= Today).Count = 0 Then
                        Await ProcessItemAsync(S).ConfigureAwait(False)
                    End If
                Next
            End If
            AccountsCache.Clear()
        Catch ex As Exception
            Logger.Log("DepositScheduleHandler.RunAsync", ex)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Function isWalletSource(s As GlobalStaffingType.DepositSchedule) As Boolean
        SubTask.Enter("isWalletSource")
        Try
            Dim fromCoin = CoinList.FindCoin(s.fromApp.bankName, s.fromApp.Network)
            If fromCoin Is Nothing Then Return False
            Dim toCoin = CoinList.FindCoin(s.toApp.bankName, s.toApp.Network)
            If toCoin Is Nothing Then Return False
            If Not GlobalStaffing.Common.isValidCoinAddress(fromCoin.CoinCode, s.fromApp.bankID) OrElse Not GlobalStaffing.Common.isValidCoinAddress(toCoin.CoinCode, s.toApp.bankID) Then Return False
            Return Not String.IsNullOrEmpty(s.fromApp.secretKeyID)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Function isBankSource(s As GlobalStaffingType.DepositSchedule) As Boolean
        SubTask.Enter("isBankSource")
        Try
            Return s.fromApp IsNot Nothing AndAlso s.fromPlaid IsNot Nothing AndAlso Not String.IsNullOrEmpty(s.fromPlaid.accessToken)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function ProcessPending(T As DepositTransaction) As Task
        SubTask.Enter("ProcessPending")
        Try
            Dim lastError As Exception = Nothing
            Dim S = Schedules.FirstOrDefault(Function(x) x.ID = T.scheduleID)

            Try
                If S Is Nothing Then
                    Logger.Log("DepositScheduleHandler.ProcessPending", $"Schedule (ID={T.scheduleID.ToString()}) not found for transaction {T.ID.ToString()}")
                    Return
                End If
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", T.ID))
                pList.Add(New SqlParameter("@confirmDate", Now))
                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                If isBankSource(S) Then
                    'Dim sendWyre = Deposits.FirstOrDefault(Function(x) x.ID = S.sendWyreID)
                    Dim proxy As String = GlobalStaffing.SessionBasket.GetProxy(CustomerID, S.fromApp.proxyID, True)
                    Dim res = Await GlobalStaffingCrypto.Crypto.RequestDeposit(S.fromApp.exchangeID, S.fromApp.apiKey, S.fromApp.SecretKey, S.fromApp.bankID, S.toApp.bankID, Coins(0), T.transferAmount, proxy, "D" + T.ID.ToString()).ConfigureAwait(False)
                    If Not String.IsNullOrEmpty(res.LastError) Then
                        Throw New Exception(res.LastError)
                    End If
                    pList.Add(New SqlParameter("@exchangeTicketID", res.TaskID))
                    pList.Add(New SqlParameter("@exchangeState", res.State))
                ElseIf isWalletSource(S) Then
                    Dim fromCoin = Coins.FindCoin(S.fromApp.bankName, S.fromApp.Network)
                    If fromCoin Is Nothing Then Return
                    Dim toCoin = Coins.FindCoin(S.toApp.bankName, S.toApp.Network)
                    'Dim privateKey = Service1.GetVaultString(S.fromApp.SecretKey)
                    Dim amount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(fromCoin.CoinCode, FiatCode, T.transferAmount).ConfigureAwait(False)
                    Dim regularRepl = ReplenishmentHandler.GetReplenishment(fromCoin)
                    If fromCoin IsNot toCoin Then
                        Dim res = Await GlobalStaffingCrypto.Crypto.Exchange(S.fromApp.bankID, S.fromApp.SecretKey, S.toApp.bankID, fromCoin, toCoin, Now.AddHours(4), 0, amount, -1, Nothing, Nothing, False, "", False, regularRepl.FromAddress, regularRepl.PrivateKey, "", 0, ExchangeApiKey, ExchangeSecretKey, ExchangeProxy, 1D, Nothing, 0, Nothing, TimeSpan.Zero, 0, "", 1, "D" + T.ID.ToString(), 0).ConfigureAwait(False)
                        If res IsNot Nothing Then
                            If Not String.IsNullOrEmpty(res.LastError) Then
                                Throw New Exception(res.LastError)
                            End If
                            pList.Add(New SqlParameter("@exchangeTicketID", res.TaskID))
                            pList.Add(New SqlParameter("@exchangeState", res.State))

                        End If
                    Else
                        If fromCoin.CoinCode.ToLower <> "btc" AndAlso PendingTransactionHandler.IsEthReplenishmentAvailable(fromCoin) Then
                            Dim repl As New EthReplenishment
                            repl.FromAddress = regularRepl.FromAddress
                            repl.PrivateKey = regularRepl.PrivateKey
                            repl.PrivateKeyID = regularRepl.PrivateKeyID
                            repl.LowLimit = 0.5D
                            repl.AmountFiat = 1D
                            Dim reserve As Decimal = 0
                            If fromCoin.CoinCode.ToLower = "eth" Then
                                reserve = amount
                            End If
                            Dim replConfig = New ReplenishmentConfig With {.ReplenishmentType = eReplenishmentType.Regular, .Replenishment = repl}
                            Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(Nothing, 0, 0, 0, replConfig, S.fromApp.bankID, FiatCode, reserve, fromCoin, "").ConfigureAwait(False)
                            If String.IsNullOrEmpty(id) Then
                                Return
                            End If
                        End If
                        Dim res = Await PendingTransactionHandler.SendAsync(CN, Nothing, 0, 0, 0, S.fromApp.bankID, S.fromApp.SecretKey, S.fromApp.SignerKey, S.fromApp.secretKeyID, S.fromApp.signerKeyID, S.toApp.bankID, fromCoin, amount * CDec(Math.Pow(10, fromCoin.Decimals)), Nothing, Nothing, False, False, "deposit" & S.ID).ConfigureAwait(False)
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
                pList.Add(New SqlParameter("@id", S.ID))
                pList.Add(New SqlParameter("@lastRun", Now))
                pList.Add(New SqlParameter("@updateBy", DBNull.Value))
                pList.Add(New SqlParameter("@lastError", lastError.Message))

                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveDepositSchedule", pList.ToArray()).ConfigureAwait(False)

                pList.Clear()
                pList.Add(New SqlParameter("@id", T.ID))
                pList.Add(New SqlParameter("@confirmDate", Now))
                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Unknown))
                Await GlobalStaffing.DB.ExecuteAsync(CN, "spSaveDepositTransaction", pList.ToArray()).ConfigureAwait(False)

                Logger.Log("DepositScheduleHandler.ProcessPending", lastError)
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function CheckProcessing(T As DepositTransaction) As Task
        SubTask.Enter("CheckProcessing")
        Try
            Dim lastError As Exception = Nothing

            Dim S = Schedules.FirstOrDefault(Function(x) x.ID = T.scheduleID)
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
                    'If String.IsNullOrEmpty(result.txID) Then
                    '    pList.Add(New SqlParameter("@txID", result.txID))
                    'End If
                ElseIf Not String.IsNullOrEmpty(T.fromTransactionID) Then
                    If S Is Nothing Then
                        Logger.Log("DepositScheduleHandler.ProcessPending", $"Schedule (ID={T.scheduleID.ToString()}) not found for transaction {T.ID.ToString()}")
                        Return
                    End If
                    Dim coin = Coins.FindCoin(S.fromApp.bankName, S.fromApp.Network)
                    If coin Is Nothing Then
                        Logger.Log("DepositScheduleHandler.ProcessPending", $"Coin ({S.fromApp.bankName}) not found for deposit schedule {S.ID.ToString()}")
                        Return
                    End If
                    newConfirmStatus = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(New TransferEvent(coin, T.fromTransactionID), Nothing, coin, 12).ConfigureAwait(False)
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
                pList.Add(New SqlParameter("@id", S.ID))
                pList.Add(New SqlParameter("@lastRun", Now))
                pList.Add(New SqlParameter("@updateBy", DBNull.Value))
                pList.Add(New SqlParameter("@lastError", lastError.Message))

                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveDepositSchedule", pList.ToArray()).ConfigureAwait(False)
                Logger.Log("DepositScheduleHandler.Checkprocessing", lastError)
            End If
        Finally
            SubTask.Exit()
        End Try

    End Function

    Private Async Function ProcessItemAsync(S As GlobalStaffingType.DepositSchedule) As Task
        SubTask.Enter("ProcessItemAsync")
        Try
            Dim lastError As Exception = Nothing

            Try
                Dim currentBalance As Decimal = 0
                Dim bankBalanace As Decimal = 0
                If isBankSource(S) Then
                    Dim client As New PlaidApiClient.ApiClient(GlobalStaffing.PlaidTokenController.PlaidEnv, GlobalStaffing.PlaidTokenController.client_id, GlobalStaffing.PlaidTokenController.Secret, GlobalStaffing.PlaidTokenController.PLAID_PUBLIC_KEY)
                    Dim accounts As PlaidApiClient.Models.ListAccountsResponse = Nothing
                    If Not AccountsCache.TryGetValue(S.fromPlaid.accessToken, accounts) Then
                        'accounts = Await client.ListAccountsAsync(S.fromPlaid.accessToken).ConfigureAwait(False)
                        accounts = client.GetBalances(S.fromPlaid.accessToken)
                        AccountsCache(S.fromPlaid.accessToken) = accounts
                        IO.File.AppendAllText("c:\log\plaidHit.txt", Now & " - depositSchedule - " & CustomerID & ": " & S.ID & vbCrLf)
                    End If
                    If accounts IsNot Nothing Then
                        Dim match = System.Text.RegularExpressions.Regex.Match(S.fromApp.bankName, "^(.*)(?'mask'\d\d\d\d)$")
                        If match.Success Then
                            Dim mask = match.Groups("mask").Value

                            Dim acc = S.fromPlaid.Accounts.FirstOrDefault(Function(x) If(x.maskCustom = "", x.mask, x.maskCustom) = mask)
                            If acc IsNot Nothing Then
                                Dim tList = Transactions.Where(Function(x) x.scheduleID = S.ID)
                                Dim account = accounts.accounts.FirstOrDefault(Function(x) x.mask = acc.mask)

                                If account IsNot Nothing AndAlso account.balances IsNot Nothing Then
                                    If account.balances.available > 0 Then
                                        currentBalance = account.balances.available
                                    Else
                                        currentBalance = account.balances.current
                                    End If
                                    bankBalanace = currentBalance

                                    If tList.Count > 0 Then
                                        currentBalance -= tList.Sum(Function(y) y.transferAmount)
                                        Dim sd As Date = tList.Min(Function(y) y.createDate)
                                        Dim al As New List(Of String)
                                        al.Add(account.account_id)
                                        Dim trResp = client.ListTransactions(S.fromPlaid.accessToken, sd, Today.AddDays(1), al, 500, 0)
                                        If trResp IsNot Nothing AndAlso trResp.Transactions IsNot Nothing Then
                                            For Each T In trResp.Transactions
                                                Dim amount As Decimal = T.Amount
                                                Dim tr = Transactions.FirstOrDefault(Function(x) x.scheduleID = S.ID AndAlso x.transferAmount = Math.Abs(amount))
                                                If tr IsNot Nothing Then
                                                    currentBalance += amount
                                                    If tr.confirmStatus <> eTransactionStatus.ProcessingInt Then
                                                        tr.confirmStatus = eTransactionStatus.ProcessingInt
                                                        tr.confirmDate = Now
                                                        Dim pList As New List(Of SqlParameter)
                                                        pList.Add(New SqlParameter("@id", tr.ID))
                                                        pList.Add(New SqlParameter("@confirmStatus", tr.confirmStatus))
                                                        pList.Add(New SqlParameter("@confirmDate", tr.confirmDate))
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
                    Dim coin = Coins.FindCoin(S.fromApp.bankName, S.fromApp.Network)
                    If coin Is Nothing Then
                        Logger.Log("DepositScheduleHandler.ProcessPending", $"Coin ({S.fromApp.bankName}) not found for deposit schedule {S.ID.ToString()}")
                        Throw New Exception($"Coin ({S.fromApp.bankName}) not found for deposit schedule {S.ID.ToString()}")
                    End If
                    currentBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(S.fromApp.bankID, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals)) ' TODO make it working for Bitcoin also
                    currentBalance = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(coin.CoinCode, FiatCode, currentBalance).ConfigureAwait(False)
                    If coin.CoinCode.ToLower() = "eth" Then currentBalance -= 1 ' adjust for gas reserve
                    bankBalanace = currentBalance
                End If

                If currentBalance > S.minBalance AndAlso currentBalance >= (S.minBalance + S.transferAmount + 0.31D) Then
                    Dim amount As Decimal = Math.Floor(currentBalance - S.minBalance) ' clear cents to zero to be visible for day cents
                    If S.transferAmount > 0 Then
                        amount = S.transferAmount
                    End If
                    Dim T As New DepositTransaction With {
                                        .ID = -1,
                                        .scheduleID = S.ID,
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
                    If dtSave.Rows.Count > 0 Then
                        T.ID = GlobalStaffing.Common.ConvertInteger(dtSave.Rows(0)("id"))
                        TryCast(Transactions, List(Of DepositTransaction))?.Add(T)
                    End If
                    pList.Clear()
                    pList.Add(New SqlParameter("@id", S.ID))
                    pList.Add(New SqlParameter("@lastRun", Now))
                    pList.Add(New SqlParameter("@updateBy", DBNull.Value))
                    pList.Add(New SqlParameter("@lastcheck", Now))
                    pList.Add(New SqlParameter("@fromBankBalance", bankBalanace))
                    pList.Add(New SqlParameter("@lastError", ""))
                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveDepositSchedule", pList.ToArray()).ConfigureAwait(False)
                Else
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", S.ID))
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
                pList.Add(New SqlParameter("@id", S.ID))
                pList.Add(New SqlParameter("@lastRun", Now))
                pList.Add(New SqlParameter("@updateBy", DBNull.Value))
                pList.Add(New SqlParameter("@lastError", lastError.Message))

                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveDepositSchedule", pList.ToArray()).ConfigureAwait(False)
                Logger.Log("DepositScheduleHandler.ProcessItemAsync", lastError)
            End If

            GlobalStaffing.SessionBasket.ResetDepositSchedule(CustomerID)
        Finally
            SubTask.Exit()
        End Try

    End Function
End Class
