
Imports System.Data.SqlClient
Imports GlobalStaffingCrypto
Imports GlobalStaffingService

<WorkingPeriod(30.0)>
Public Class DepositScheduleHandler
    Inherits HandlerBase
    Protected Transactions As IEnumerable(Of DepositTransaction)
    Protected PlaidAccounts As IEnumerable(Of PlaidAccount)
    Protected PlaidTokens As IEnumerable(Of PlaidToken)
    Protected Deposits As IEnumerable(Of SendWyreDeposit)
    Protected Schedules As IEnumerable(Of DepositSchedule)
    Private Shared LastSchedulingTime As New Dictionary(Of Integer, Date)
    Private AccountsCache As Dictionary(Of String, PlaidApiClient.Models.ListAccountsResponse)
    Private Shared SessionBasketSync As New Threading.SemaphoreSlim(1, 1)
    Protected Overrides Async Function RunAsync() As Task
        Try
            Await SessionBasketSync.WaitAsync()
            Dim dsDeposits As DataSet
            Dim dtSchedules As DataTable
            Dim dtTransactions As DataTable
            Try
                dsDeposits = Await GlobalStaffing.SessionBasket.DepositSendWyreAsync(CustomerID).ConfigureAwait(False)
                dtSchedules = Await GlobalStaffing.SessionBasket.DepositScheduleAsync(CustomerID).ConfigureAwait(False)
                dtTransactions = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetPendingDepositTransactions", {New SqlParameter("@customerID", CustomerID)}).ConfigureAwait(False)
            Finally
                SessionBasketSync.Release()
            End Try

            Transactions = dtTransactions.Select.Select(Function(x) New DepositTransaction(x))
            PlaidAccounts = dsDeposits.Tables(2).Select.Select(Function(x) New PlaidAccount(x))
            PlaidTokens = dsDeposits.Tables(1).Select.Select(Function(x) New PlaidToken(x, PlaidAccounts))
            Deposits = dsDeposits.Tables(0).Select.Select(Function(x) New SendWyreDeposit(x, PlaidTokens))
            Schedules = dtSchedules.Select.Select(Function(x) New DepositSchedule(x, Deposits))
            AccountsCache = New Dictionary(Of String, PlaidApiClient.Models.ListAccountsResponse)

            'In Progress
            For Each T In Transactions.Where(Function(x) x.confirmStatus = 4)
                Await CheckProcessing(T).ConfigureAwait(False)
            Next

            'Pending
            For Each T In Transactions.Where(Function(x) x.confirmStatus = 1)
                Await ProcessPending(T).ConfigureAwait(False)
            Next
            Dim lastRun As Date
            If Not LastSchedulingTime.TryGetValue(CustomerID, lastRun) OrElse lastRun.AddMinutes(5) <= Now Then
                LastSchedulingTime(CustomerID) = Now
                For Each S In Schedules
                    If S.active AndAlso S.Deposit IsNot Nothing AndAlso S.PlaidToken IsNot Nothing AndAlso
                        Not String.IsNullOrEmpty(S.PlaidToken.accessToken) AndAlso
                        S.lastRun.Date.AddDays(S.frequency) < Now AndAlso
                        Transactions.Where(Function(x) x.scheduleID = S.ID AndAlso x.createDate >= Today).Count = 0 Then
                        Await ProcessItemAsync(S).ConfigureAwait(False)
                    End If
                Next

            End If
            AccountsCache.Clear()
        Catch ex As Exception
            Logger.Log("DepositScheduleHandler.RunAsync", ex)
        End Try
    End Function

    Private Async Function ProcessPending(T As DepositTransaction) As Task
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
            pList.Add(New SqlParameter("@confirmStatus", 4))
            If S.sendWyreID <> 0 AndAlso S.fromPlaidTokenID <> 0 Then
                Dim sendWyre = Deposits.FirstOrDefault(Function(x) x.ID = S.sendWyreID)

                Dim res = Await Crypto.SendWyre(sendWyre.sendWyreApiKey, sendWyre.sendWyreSecretKey, S.fromBankID, S.toBankID, Coins(0), T.transferAmount, sendWyre.sendWyreProxy).ConfigureAwait(False)
                pList.Add(New SqlParameter("@exchangeTicketID", res.TaskID))
                pList.Add(New SqlParameter("@exchangeState", res.State))
            Else
                Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode = S.fromBankName)
                If coin Is Nothing Then Return
                If coin.CoinCode.ToLower = "btc" Then
                    'TODO send BTC through exchange service
                Else
                    Dim res = Await Crypto.SendAsync(S.fromBankID, S.fromSecretKeyID, S.toBankID, coin, T.transferAmount, Nothing).ConfigureAwait(False)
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
            Logger.Log("DepositScheduleHandler.ProcessPending", lastError)
        End If


    End Function

    Private Async Function CheckProcessing(T As DepositTransaction) As Task
        Dim lastError As Exception = Nothing

        Dim S = Schedules.FirstOrDefault(Function(x) x.ID = T.scheduleID)
        Try
            Dim newConfirmStatus = 4
            Dim pList As New List(Of SqlParameter)
            If T.exchangeTicketID > 0 Then
                Dim result = Await Crypto.GetExchangeStatusAsync(T.exchangeTicketID).ConfigureAwait(False)
                If result.Status = ExchangeTaskStatus.StatusCancelled Then
                    newConfirmStatus = 3
                ElseIf result.Status = ExchangeTaskStatus.StatusCompleted AndAlso Not String.IsNullOrEmpty(result.txID) Then
                    newConfirmStatus = 2

                    pList.Add(New SqlParameter("@fromTransactionID", result.txID))
                    pList.Add(New SqlParameter("@toTransactionID", result.outTxID))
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
                Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode = S.fromBankName)
                If coin Is Nothing Then
                    Logger.Log("DepositScheduleHandler.ProcessPending", $"Coin ({S.fromBankName}) not found for deposit schedule {S.ID.ToString()}")
                    Return
                End If
                Dim result = Await Crypto.GetTransactionStatusAsync(T.fromTransactionID, coin).ConfigureAwait(False)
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

    End Function

    Private Async Function ProcessItemAsync(S As DepositSchedule) As Task
        Dim lastError As Exception = Nothing

        Try
            Dim currentBalance As Decimal = 0
            Dim bankBalanace As Decimal = 0
            If S.sendWyreID <> 0 AndAlso S.fromPlaidTokenID <> 0 Then
                Dim client As New PlaidApiClient.ApiClient(GlobalStaffing.PlaidTokenController.PlaidEnv, GlobalStaffing.PlaidTokenController.client_id, GlobalStaffing.PlaidTokenController.Secret, GlobalStaffing.PlaidTokenController.PLAID_PUBLIC_KEY)
                Dim accounts As PlaidApiClient.Models.ListAccountsResponse = Nothing
                If Not AccountsCache.TryGetValue(S.PlaidToken.accessToken, accounts) Then
                    accounts = Await client.ListAccountsAsync(S.PlaidToken.accessToken).ConfigureAwait(False)
                    AccountsCache(S.PlaidToken.accessToken) = accounts
                End If
                If accounts IsNot Nothing Then
                    Dim match = System.Text.RegularExpressions.Regex.Match(S.fromBankName, "^(.*)(?'mask'\d\d\d\d)$")
                    If match.Success Then
                        Dim mask = match.Groups("mask").Value

                        Dim acc = S.PlaidToken.Accounts.FirstOrDefault(Function(x) If(x.maskCustom = "", x.mask, x.maskCustom) = mask)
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
                                Dim trResp = client.ListTransactions(S.PlaidToken.accessToken, sd, Today.AddDays(1), al, 500, 0)
                                If trResp IsNot Nothing AndAlso trResp.Transactions IsNot Nothing Then
                                    For Each T In trResp.Transactions
                                        Dim amount As Decimal = T.Amount
                                        Dim tr = Transactions.FirstOrDefault(Function(x) x.scheduleID = S.ID AndAlso x.transferAmount = Math.Abs(amount))
                                        If tr IsNot Nothing Then
                                            currentBalance += amount
                                            If tr.confirmStatus <> 5 Then
                                                tr.confirmStatus = 5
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
            Else
                Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode = S.fromBankName)
                If coin Is Nothing Then
                    Logger.Log("DepositScheduleHandler.ProcessPending", $"Coin ({S.fromBankName}) not found for deposit schedule {S.ID.ToString()}")
                    Return
                End If
                currentBalance = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(S.fromBankID, coin).ConfigureAwait(False) ' TODO make it working for Bitcoin also
                bankBalanace = currentBalance
            End If

            If currentBalance > S.minBalance AndAlso currentBalance >= (S.minBalance + S.transferAmount + 0.31D) Then
                Dim amount As Decimal = currentBalance - S.minBalance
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
                                    .confirmStatus = 1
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
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveDepositSchedule", pList.ToArray()).ConfigureAwait(False)
            Else
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", S.ID))
                pList.Add(New SqlParameter("@updateBy", DBNull.Value))
                pList.Add(New SqlParameter("@lastcheck", Now))
                pList.Add(New SqlParameter("@fromBankBalance", bankBalanace))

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

    End Function
End Class
