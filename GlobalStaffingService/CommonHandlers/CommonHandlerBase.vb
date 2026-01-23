Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Threading
Imports GlobalStaffing
Imports GlobalStaffing.Core
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffingService.HandlerBase
Imports GlobalStaffingService.Model

Public MustInherit Class CommonHandlerBase

    Protected Shared Logger As New Logger
    Public Shared ReadOnly TaskList As New List(Of CommonHandlerBase)
    Public Shared TaskListSync As New SemaphoreSlim(1, 1)
    Private _StartTime As Date
    Private _InLoopTime As Date
    Public Property StartTime As Date
        Get
            Return _StartTime
        End Get
        Set(value As Date)
            _StartTime = value
            _InLoopTime = value
        End Set
    End Property
    Public Property InLoopTime As Date
        Get
            Return _InLoopTime
        End Get
        Set(value As Date)
            _InLoopTime = value
        End Set
    End Property
    Public Shared Function ReadyToRun(hi As HandlerInfo) As Boolean
        If hi.Type.FullName = "GlobalStaffingService.CommonPendingTransactionHandler" Then
            Return CommonPendingTransactionHandler.ReadyToRun()
        End If
        Return False
    End Function
    Public Shared Async Function RunAsync(Of T As {CommonHandlerBase, New})() As Task
        Await RunAsync(GetType(T)).ConfigureAwait(False)
    End Function

    Public Shared Function RunAsync(T As Type) As Task
        Dim hi = HandlerInfoFactory.CreateHandlerInfo(T)
        Return RunAsync(hi)
    End Function

    Public Shared Async Function RunAsync(hi As HandlerInfo) As Task
        If ExitRequested Then Return
        Dim period = hi.Period
        Dim startTime = hi.DailyStartTime
        Dim type As String = hi.Type.FullName
        Try
            'Await ReplenishmentHandler.InitReplenishments().ConfigureAwait(False)

            Dim timestamp = Stopwatch.GetTimestamp()
            Dim last As Long = 0
            Dim lastDate As Date

            'this is just a safety trigger. we have the same check in Service1
            Dim UnscheduledRun As Boolean = ReadyToRun(hi)
            If UnscheduledRun = False Then
                If Not ((startTime.HasValue AndAlso Now.TimeOfDay >= startTime.Value AndAlso (Not LastDateRun.TryGetValue(type, lastDate) OrElse lastDate < Today)) _
                OrElse (Not startTime.HasValue AndAlso (Not LastRun.TryGetValue(type, last) OrElse (last + period) <= timestamp OrElse (last > 0 AndAlso timestamp < 0)))) Then Return
            End If

            Using Await HandlerBase.runLock.UseWaitAsync().ConfigureAwait(False)
                HandlerBase.logGsStartFile.Info($"start {If(UnscheduledRun, "unscheduled ", "")}", $"{type}")
            End Using

            Dim instance As CommonHandlerBase = Activator.CreateInstance(hi.Type)

            Dim hri = New HandlerRunInfo With {.Instance = instance, .TaskName = hi.Type.FullName, .StartTime = Now}
            Using Await hi.SyncRoot.UseWaitAsync().ConfigureAwait(False)
                hi.Tasks.Add(hri)
            End Using

            'Await TaskListSync.WaitAsync()
            'Try
            '    TaskList.Add(instance)
            'Finally
            '    TaskListSync.Release()
            'End Try
            instance.StartTime = Now

            instance.CoinList = Await GetCoinList.ConfigureAwait(False)

            'if we don't use TimeoutAfter here and task stuck forever, it will not be restarted by Service1
            Await instance.RunAsync().TimeoutAfter(hi.MaxRunTime.TotalMilliseconds).ConfigureAwait(False)

            Using Await HandlerBase.runLock.UseWaitAsync().ConfigureAwait(False)
                Dim elapsed = New TimeSpan(Stopwatch.GetTimestamp() - timestamp)
                HandlerBase.logGsStartFile.Info($"stop {If(UnscheduledRun, "unscheduled ", "")}", $"{type}{If(elapsed.TotalSeconds > 1, " " & elapsed.TotalSeconds, "")}")
            End Using

            hri.FinishTime = DateTime.Now
            hi.LastRunDate = DateTime.Now
            LastRun(type) = Stopwatch.GetTimestamp()
            If startTime.HasValue Then LastDateRun(type) = Now

            'Using Await hi.SyncRoot.UseWaitAsync().ConfigureAwait(False)
            '    hi.Tasks.Remove(hri)
            'End Using

            'Try
            '    If instance IsNot Nothing Then
            '        Await TaskListSync.WaitAsync.ConfigureAwait(False)
            '        Try
            '            TaskList.Remove(instance)
            '        Finally
            '            TaskListSync.Release()
            '        End Try
            '    End If
            'Catch
            'End Try
        Catch ex As Exception
            Logger.Log(hi.Type.Name, ex)
            LastRun(type) = Stopwatch.GetTimestamp() - period / 2
            hi.LastRunDate = DateTime.Now - New TimeSpan(period / 2)
        End Try
    End Function
    'Private Shared __cachedCustomers As List(Of Customer)
    'Public Shared Property CachedCustomers As List(Of Customer)
    '    Get
    '        If __cachedCustomers Is Nothing Then
    '            Threading.Thread.MemoryBarrier()
    '            __cachedCustomers = Biz.Services.ServiceFactory.GetCustomerService().GetAll()
    '        End If
    '        Dim ret = __cachedCustomers
    '        Threading.Thread.MemoryBarrier()
    '        Return ret
    '    End Get
    '    Set(value As List(Of Customer))
    '        Threading.Thread.MemoryBarrier()
    '        __cachedCustomers = value
    '    End Set
    'End Property
    Protected Shared ReadOnly Property LastRun As Dictionary(Of String, Long)
    Protected Shared ReadOnly Property LastDateRun As Dictionary(Of String, Date)

    Shared Sub New()
        'CachedCustomers = Biz.Services.ServiceFactory.GetCustomerService().GetAll()
        LastRun = New Dictionary(Of String, Long)
        LastDateRun = New Dictionary(Of String, Date)
    End Sub

    Protected Sub New()
        CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
    End Sub

    Protected MustOverride Async Function RunAsync() As Task
    Public Shared ExitRequested As Boolean

    Property CN As SqlConnection
    Property CoinList As List(Of GlobalStaffingCrypto.CryptoCoin)

    Private Shared Coins As List(Of GlobalStaffingCrypto.CryptoCoin) = Nothing
    Private Shared coinLock As New Threading.SemaphoreSlim(1, 1)
    Public Shared Async Function GetCoinList() As Task(Of List(Of GlobalStaffingCrypto.CryptoCoin))
        Await coinLock.WaitAsync().ConfigureAwait(False)

        Try
            If Coins Is Nothing Then
                Coins = Await SessionBasket.AllCoins.ConfigureAwait(False)
            End If
        Finally
            coinLock.Release()
        End Try

        Return Coins
    End Function

    Protected Async Function LoadCustomers(customerIDs As String) As Task(Of DataSet)
        Using cn2 = New SqlConnection(CN.ConnectionString)
            Return Await LoadCustomers(cn2, customerIDs).ConfigureAwait(False)
        End Using
    End Function
    Protected Shared Async Function LoadCustomers(CN As SqlConnection, customerIDs As String) As Task(Of DataSet)
        Dim pList As New List(Of SqlParameter)
        If Not String.IsNullOrEmpty(customerIDs) Then
            pList.Add(New SqlParameter("@getAll", 0))
            pList.Add(New SqlParameter("@ids", customerIDs))
        End If
        Dim ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", pList.ToArray).ConfigureAwait(False)
        ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
        ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))
        ds.Relations.Add(New DataRelation("LastBlocks", ds.Tables(0).Columns("id"), ds.Tables(4).Columns("customerID")))
        Return ds
    End Function

    Protected Function GetCustomerApps(customerIDs As String, appIDs As IEnumerable(Of Integer)) As List(Of CustomerApp)
        If appIDs IsNot Nothing AndAlso appIDs.Count > 0 Then
            Return GetCustomerApps(customerIDs, String.Join(",", appIDs))
        Else
            Return GetCustomerApps(customerIDs)
        End If
    End Function
    Protected Function GetCustomerApps(customerIDs As String, Optional appIDs As String = Nothing) As List(Of CustomerApp)
        Dim ids = customerIDs.Split(",").Select(Function(x) CInt(x)).Distinct().ToList
        Dim dsApps As New DataSet
        ids.ForEach(Sub(x) dsApps.Merge(GlobalStaffing.SessionBasket.Apps(x).DataSet, False, MissingSchemaAction.AddWithKey))
        If String.IsNullOrEmpty(appIDs) Then
            Return dsApps.Tables(0).Select("archiveDate is null").Select(Function(R) New CustomerApp(R, "")).ToList()
        Else
            Return dsApps.Tables(0).Select($"archiveDate is null and id in({appIDs})").Select(Function(R) New CustomerApp(R, "")).ToList()
        End If
    End Function

    Public Property SubTask As New TaskStack

End Class
