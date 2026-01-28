Option Strict On
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingService.Dto
Imports GlobalStaffing.Core.CacheManager.CacheExtensions

<WorkingPeriod(120)>
Public Class TransactionDurationCheckHandler
    Inherits CommonHandlerBase

    Private _sdrService As StateDurationRulesService
    Private _etService As EtherTokenService
    Private _rules As List(Of StateDurationCheckRule)
    Private _transactions As List(Of Transaction)
    Private _skipCustomers As HashSet(Of Integer) = New HashSet(Of Integer)()
    Private _msgService As MessagesService
    Private _custProfiles As Dictionary(Of Integer, List(Of DestinationProfile)) = New Dictionary(Of Integer, List(Of DestinationProfile))()
    Private _cache As NamedCache

    Private Shared _notifications As Dictionary(Of Integer, List(Of DurationNotification)) = New Dictionary(Of Integer, List(Of DurationNotification))()

    Public Sub New()
        _sdrService = ServiceFactory.GetStateDurationRulesService()
        _etService = ServiceFactory.GetEtherTokenService()
        _msgService = ServiceFactory.GetMessagesService()
        _cache = ServiceFactory.GetJsonCache()
    End Sub

    Protected Overrides Function RunAsync() As Task
        Return ProcessRules()
    End Function

    Private Async Function ProcessRules() As Task
        _transactions = Await LoadTransactions().ConfigureAwait(False)

        Logger.Info($"TransactionDurationCheckHandler.ProcessRules", $"Checking {_transactions.Count} transactions")
        If Not _transactions.Any() Then Return

        _rules = Await _sdrService.GetAllItems().ConfigureAwait(False)
        _rules = _rules.Where(Function(x) x.IsActive).ToList()

        For Each tx In _transactions
            If ExitRequested Then Exit For

            Try
                Await ProcessTransaction(tx).ConfigureAwait(False)
            Catch ex As Exception
                Logger.Info($"TransactionDurationCheckHandler.ProcessRules Id: {tx.id}", ex.ToString())
            End Try
        Next
    End Function

    Private Async Function GetDestinationProfile(customerId As Integer, id As Integer) As Task(Of DestinationProfile)
        Dim custProfiles As List(Of DestinationProfile) = Nothing
        If Not _custProfiles.TryGetValue(customerId, custProfiles) Then
            Dim dsProfiles = Await SessionBasket.ProfilesForCustomerAsync(customerId).ConfigureAwait(False)
            custProfiles = dsProfiles.Tables(0).Select().Select(Function(x) New DestinationProfile(x)).ToList()
            _custProfiles(customerId) = custProfiles
        End If

        Return custProfiles.FirstOrDefault(Function(x) x.ID = id)
    End Function

    'we care only about Wyre, because it takes up to 3 business days
    'all the rest should be fast, so no significant difference if this is wallet->binance, or wallet->wallet transfer.
    'if we want, we can hanle this with ExchangeState parameter
    Private Async Function GetTargetExchange(tx As Transaction) As Task(Of eExchangeType)
        Dim p = Await GetDestinationProfile(tx.CustomerID, tx.profileID).ConfigureAwait(False)
        'If p Is Nothing Then Throw New ApplicationException($"Profile Id: {tx.profileID} not found")
        If p Is Nothing Then Return eExchangeType.None

        If p.withdrawExchangeID > 0 Then Return DirectCast(p.withdrawExchangeID, eExchangeType)
        Return eExchangeType.None
    End Function

    Private Async Function ProcessTransaction(tx As Transaction) As Task
        Dim skipErrors = {"Not enough balance to complete forced transaction", "Transfer amount exceeds balance"}
        Dim skipErrors2 = {"Not enough balance to complete transaction", "Waiting in queue for transaction"}

        If (tx.type = eTransactionType.VendorAutoPay AndAlso skipErrors.Any(Function(x) If(tx.LastError, "").ToLower().Contains(x.ToLower()))) Then
            _skipCustomers.Add(tx.CustomerID)
            Return
        ElseIf skipErrors2.Any(Function(x) If(tx.LastError, "").ToLower().Contains(x.ToLower())) Then
            Return
        ElseIf tx.confirmStatus = eTransactionStatus.AdminConfirmation Then
            Return
        End If

        If _skipCustomers.Contains(tx.CustomerID) Then Return

        For Each rule In _rules
            If Not Await TransactionMatchesRule(rule, tx).ConfigureAwait(False) Then Continue For

            Dim betterRuleExists = False
            For Each r2 In _rules
                betterRuleExists = Await TransactionMatchesRule(r2, tx).ConfigureAwait(False) AndAlso IsSecondDurationRuleMatchesBetter(rule, r2)
                If betterRuleExists Then Exit For
            Next
            If betterRuleExists Then Continue For

            'Dim stateDate = If(rule.MinExchangeState > 0, tx.ExchangeStateDate, If(tx.confirmDate.Year > 2000, tx.confirmDate, tx.createDate))
            Dim stateDate = tx.createDate
            Dim stateDur = DateTime.Now - stateDate
            Dim maxDuration = TimeSpan.FromSeconds(rule.MaxStateDurationSeconds)
            If maxDuration.TotalHours >= 24 Then
                Dim stateChangeDate = DateTime.UtcNow - stateDur
                stateDur = TimeSpan.FromDays(GetWorkingDays(stateChangeDate, DateTime.UtcNow))
            End If

            If stateDur <= maxDuration Then Continue For
            stateDur = New TimeSpan(stateDur.Days, stateDur.Hours, stateDur.Minutes, 0)
            'Dim prevNotifications = GetPrevNotifications(tx)
            Dim lastNotification = GetLastNotification(tx)

            Dim notificationsCount = 0
            Dim lastNotificationDate = DateTime.MinValue
            If lastNotification IsNot Nothing Then
                notificationsCount = lastNotification.Count
                lastNotificationDate = lastNotification.LastDt
            End If

            'we double 10min interval each time
            'If notificationsCount >= 9 Then
            '    notificationsCount = 9
            'End If
            'Dim ts = TimeSpan.FromMinutes(10 * Math.Pow(2, notificationsCount - 1))
            'If ts.TotalHours > 24 OrElse maxDuration.TotalHours >= 24 OrElse stateDur.TotalHours >= 24 Then
            '    ts = TimeSpan.FromHours(24)
            'End If
            'If maxDuration.TotalHours < 24 AndAlso ts.TotalSeconds > 3 * stateDur.TotalSeconds AndAlso stateDur.TotalHours < 24 Then
            '    ts = TimeSpan.FromSeconds(ts.TotalSeconds * 3)
            'End If
            Dim ts As TimeSpan
            If lastNotificationDate = DateTime.MinValue Then
                ts = TimeSpan.FromHours(2)
            Else
                ts = TimeSpan.FromHours(24)
            End If

            Dim nextMinDate = lastNotificationDate.Add(ts)

            If DateTime.Now <= nextMinDate Then Continue For

            Dim msg = $"Transaction {tx.id}, ConfirmStatus: {tx.confirmStatus} for {stateDur:c}. "
            If tx.ExchangeState <> GlobalStaffingCrypto.ExchangeTaskState.New Then msg &= $"ExchangeState: {tx.ExchangeState}, "
            msg &= $"Amount: {tx.fromAmount} {FormatCoinNetwork(tx.fromCoinCode, tx.fromNetwork)}->{FormatCoinNetwork(tx.toCoinCode, tx.Network)}"
            If Not String.IsNullOrEmpty(tx.LastError) Then msg &= $" Error: {tx.LastError}"

            Logger.Info($"TransactionDurationCheckHandler", msg)

            If lastNotification Is Nothing Then
                lastNotification = New DurationNotification With
                {
                    .TransactionId = tx.id
                }
            End If

            AddNotificationV2(lastNotification)

            '_msgService.EnqueueMessage(eTelegramDestination.Test, msg)

            If Not String.IsNullOrEmpty(tx.notificationChatID) Then
                msg = $"Server: {Logger.ServerTag}
Transaction {tx.id} delayed. Processing for {stateDur:c}. Amount: {tx.fromAmount} {FormatCoinNetwork(tx.fromCoinCode, tx.fromNetwork)}->{FormatCoinNetwork(tx.toCoinCode, tx.Network)} {If(tx.notes <> "", vbCrLf & "Detail: " & tx.notes, "")} {vbCrLf}Account: {tx.CustomerName} / {tx.CustomerID}"
                _msgService.EnqueueMessage(tx.notificationChatID, msg)
            End If

            Return
        Next
    End Function

    Private Function FormatCoinNetwork(coinCode As String, network As String) As String
        If String.Compare(coinCode, network, True) = 0 Then Return coinCode
        Return $"{coinCode}@{network}"
    End Function

    Private Sub AddNotification(dn As DurationNotification)
        Dim lst As List(Of DurationNotification)
        If Not _notifications.TryGetValue(dn.TransactionId, lst) Then
            lst = New List(Of DurationNotification)()
            _notifications(dn.TransactionId) = lst
        End If
        lst.Add(dn)
    End Sub

    Private Sub AddNotificationV2(dn As DurationNotification)
        Dim key = $"DCN_{dn.TransactionId}"
        dn.Count += 1
        dn.LastDt = DateTime.Now
        _cache.Insert(key, dn, New CreatePolicy(TimeSpan.FromHours(72), True), True, False)
    End Sub

    Private Function GetLastNotification(tx As Transaction) As DurationNotification
        Dim key = $"DCN_{tx.id}"
        Return _cache.Get(Of DurationNotification)(key)
        'If dn Is Nothing Then
        '    dn = New DurationNotification With {.TransactionId = tx.id}
        'End If
        'Return dn
    End Function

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
            token = Await _etService.ResolveEtherTokenAsync(t.toCoinCode, If(Not String.IsNullOrEmpty(t.Network), t.Network, t.fromNetwork)).ConfigureAwait(False)
        End If

        Dim targetExchange = Await GetTargetExchange(t).ConfigureAwait(False)

        If r.ExchangeId.HasValue AndAlso r.ExchangeId <> targetExchange Then Return False

        If r.ConfirmStatus <> eTransactionStatus.Unknown AndAlso r.ConfirmStatus <> t.confirmStatus Then Return False
        If (r.MinExchangeState > 0 AndAlso t.ExchangeState < r.MinExchangeState) OrElse (r.MaxExchangeState > 0 AndAlso t.ExchangeState > r.MaxExchangeState) Then Return False
        If r.TokenId.HasValue AndAlso r.TokenId <> token?.Id Then Return False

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
            .Add("status", -1) _
            .Add("fromDt", Today.AddDays(-5))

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
