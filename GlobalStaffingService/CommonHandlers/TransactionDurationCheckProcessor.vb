Option Strict On
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingService.Dto

<WorkingPeriod(60)>
Public Class TransactionDurationCheckProcessor
    Inherits CommonHandlerBase

    Private _sdrService As StateDurationRulesService
    Private _etService As EtherTokenService
    Private _rules As List(Of StateDurationCheckRule)
    Private _transactions As List(Of Transaction)
    Private _skipCustomers As HashSet(Of Integer) = New HashSet(Of Integer)()
    Private _msgService As MessagesService

    Private Shared _notifications As Dictionary(Of Integer, List(Of DurationNotification)) = New Dictionary(Of Integer, List(Of DurationNotification))()

    Public Sub New()
        _sdrService = ServiceFactory.GetStateDurationRulesService()
        _etService = ServiceFactory.GetEtherTokenService()
        _msgService = ServiceFactory.GetMessagesService()
    End Sub

    Protected Overrides Function RunAsync() As Task
        Return ProcessRules()
    End Function

    Private Async Function ProcessRules() As Task
        _transactions = Await LoadTransactions().ConfigureAwait(False)

        Logger.Info($"TransactionDurationCheckProcessor.ProcessRules", $"Checking {_transactions.Count} transactions")
        If Not _transactions.Any() Then Return

        _rules = Await _sdrService.GetAllItems().ConfigureAwait(False)

        For Each tx In _transactions
            If ExitRequested Then Exit For

            Await ProcessTransaction(tx).ConfigureAwait(False)
        Next
    End Function

    Private Async Function ProcessTransaction(tx As Transaction) As Task
        If _skipCustomers.Contains(tx.CustomerID) Then Return

        For Each rule In _rules
            If Not Await TransactionMatchesRule(rule, tx).ConfigureAwait(False) Then Continue For

            Dim betterRuleExists = False
            For Each r2 In _rules
                Dim otherMatches = Await TransactionMatchesRule(r2, tx).ConfigureAwait(False) AndAlso IsSecondDurationRuleMatchesBetter(rule, r2)
                If otherMatches Then
                    betterRuleExists = True
                    Exit For
                End If
            Next
            If betterRuleExists Then Continue For

            Dim stateDate = If(rule.MinExchangeState > 0, tx.ExchangeStateDate, tx.confirmDate)
            Dim stateDur = DateTime.Now - stateDate
            Dim maxDuration = TimeSpan.FromSeconds(rule.MaxStateDurationSeconds)
            If maxDuration.TotalHours >= 24 Then
                Dim stateChangeDate = DateTime.UtcNow - stateDur
                stateDur = TimeSpan.FromDays(GetWorkingDays(stateChangeDate, DateTime.UtcNow))
            End If

            If stateDur <= maxDuration Then Continue For

            Dim prevNotifications = GetPrevNotifications(tx)

            Dim notificationsCount = prevNotifications.Count()
            Dim lastNotificationDate = DateTime.MinValue
            If notificationsCount > 0 Then
                lastNotificationDate = prevNotifications.First().Dt
            End If

            'we double 10min interval each time
            If notificationsCount >= 9 Then
                notificationsCount = 9
            End If
            Dim ts = TimeSpan.FromMinutes(10 * Math.Pow(2, notificationsCount - 1))
            If ts.TotalHours > 24 OrElse maxDuration.TotalHours >= 24 Then
                ts = TimeSpan.FromHours(24)
            End If
            If maxDuration.TotalHours < 24 AndAlso ts.TotalSeconds > 3 * stateDur.TotalSeconds Then
                ts = TimeSpan.FromSeconds(ts.TotalSeconds * 3)
            End If

            Dim nextMinDate = lastNotificationDate.Add(ts)

            stateDur = New TimeSpan(stateDur.Days, stateDur.Hours, stateDur.Minutes, 0)

            If DateTime.Now <= nextMinDate Then Continue For

            If tx.type = eTransactionType.VendorAutoPay AndAlso tx.confirmStatus = eTransactionStatus.Pending AndAlso If(tx.LastError, "").ToLower().StartsWith("Not enough balance to complete forced transaction".ToLower()) Then
                _skipCustomers.Add(tx.CustomerID)
                Return
            End If

            Dim msg = $"Transaction {tx.id}, ConfirmStatus: {tx.confirmStatus} for {stateDur:c}. "
            If tx.ExchangeState <> GlobalStaffingCrypto.ExchangeTaskState.New Then msg = msg & $"ExchangeState: {tx.ExchangeState}, "
            msg = msg & $"Amount: {tx.fromAmount} {tx.fromCoinCode}@{tx.fromNetwork}->{tx.toCoinCode}@{tx.Network}"

            Logger.Info($"TransactionDurationCheckProcessor", msg)

            Dim dn = New DurationNotification With
            {
                .TransactionId = tx.id,
                .ConfirmStatus = tx.confirmStatus,
                .ExchangeState = tx.ExchangeState,
                .Dt = DateTime.Now
            }

            AddNotification(dn)

            _msgService.EnqueueMessage(eTelegramDestination.Test, msg)


            Return
        Next
    End Function

    Private Sub AddNotification(dn As DurationNotification)
        Dim lst As List(Of DurationNotification)
        If Not _notifications.TryGetValue(dn.TransactionId, lst) Then
            lst = New List(Of DurationNotification)()
            _notifications(dn.TransactionId) = lst
        End If
        lst.Add(dn)
    End Sub

    Private Function GetPrevNotifications(tx As Transaction) As List(Of DurationNotification)
        Dim prevNotifications As List(Of DurationNotification) = Nothing
        If Not _notifications.TryGetValue(tx.id, prevNotifications) Then
            prevNotifications = New List(Of DurationNotification)()
        End If
        Return prevNotifications
    End Function

    Private Async Function TransactionMatchesRule(r As StateDurationCheckRule, t As Transaction) As Task(Of Boolean)
        Dim token As EtherToken
        If t.ExchangeState < 30 Then 'MoneyArrivedToExchange
            token = Await _etService.ResolveEtherTokenAsync(t.fromCoinCode, t.fromNetwork).ConfigureAwait(False)
        Else
            token = Await _etService.ResolveEtherTokenAsync(t.toCoinCode, t.Network).ConfigureAwait(False)
        End If

        If r.ConfirmStatus <> eTransactionStatus.Unknown AndAlso r.ConfirmStatus <> t.confirmStatus Then Return False
        If (r.MinExchangeState > 0 AndAlso t.ExchangeState < r.MinExchangeState) OrElse (r.MaxExchangeState > 0 AndAlso t.ExchangeState > r.MaxExchangeState) Then Return False
        If r.TokenId.HasValue AndAlso r.TokenId <> token.Id Then Return False

        Return True
    End Function

    Private Function IsSecondDurationRuleMatchesBetter(r1 As StateDurationCheckRule, rOther As StateDurationCheckRule) As Boolean
        If r1 Is rOther Then Return False
        If r1.MinExchangeState <> rOther.MinExchangeState OrElse r1.MaxExchangeState <> rOther.MaxExchangeState Then Return False

        Dim propGetters As List(Of Func(Of StateDurationCheckRule, Object)) = New List(Of Func(Of StateDurationCheckRule, Object))()
        propGetters.Add(Function(x) x.TokenId)
        propGetters.Add(Function(x) x.ConfirmStatus)

        For Each p In propGetters
            Dim pv1 = p(r1)
            Dim pv2 = p(rOther)
            If (pv1 Is Nothing OrElse Object.Equals(pv1, 0)) AndAlso (pv2 IsNot Nothing AndAlso Not Object.Equals(pv2, 0)) Then Return True
        Next

        Return False
    End Function

    Private Async Function LoadTransactions() As Task(Of List(Of Transaction))
        Dim pl = ParametersList.Create("customerID", -1) _
            .Add("type", -1) _
            .Add("status", -1)

        Dim ds = Await DB.ExecuteDSAsync(CN, "spGetTransactions", pl).ConfigureAwait(False)
        Dim txs = ds.Tables(0).Select().Select(Function(x) New Transaction(Nothing, x)) _
            .OrderBy(Function(x) x.id) _
            .ToList()
        Return txs
    End Function

    Private Function GetWorkingDays(ByVal fromDt As DateTime, ByVal toDt As DateTime) As Integer
        Dim totalDays = 0
        Dim dt = fromDt

        While dt < toDt
            If dt.DayOfWeek <> DayOfWeek.Saturday AndAlso dt.DayOfWeek <> DayOfWeek.Sunday Then totalDays += 1
            dt = dt.AddDays(1)
        End While

        Return totalDays
    End Function
End Class
