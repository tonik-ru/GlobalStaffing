Imports System.Configuration
Imports System.Runtime.InteropServices
Imports System.ServiceProcess
Imports System.Threading
Imports System.Web
Imports GlobalStaffing
Imports GlobalStaffing.Core
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffingService.Model
Imports VaultClient

Public Class Service1

    Public ExitRequested As Boolean
    Protected mainThread As Thread
    Private Shared ServicePaused As Boolean
    Protected Shared HandlerManagement As IReadOnlyDictionary(Of String, Boolean)

    Const SIMULTANEOUSLY_RUNNING_HANDLERS As Integer = 20
    Const SIMULTANEOUSLY_RUNNING_TASKS As Integer = 500

    Public Property MaintenaceTask As Task
    Protected args() As String
    Private Shared Instance As Service1

    Shared Sub New()

    End Sub

    Sub New()
        Instance = Me
        ' This call is required by the designer.
        InitializeComponent()

        MaintenaceTask = Nothing
        ExitRequested = True

    End Sub

    Private Shared Sub AppDomainUnhandledException(sender As Object, e As UnhandledExceptionEventArgs)
        Try
            System.IO.File.AppendAllText("c:\Log\GSS_UnhandledExceptions.log", DateTime.Now.ToString("O") + " - " + e.ExceptionObject.ToString() + Environment.NewLine)
        Catch ex As Exception

        End Try
    End Sub

    Protected Overrides Sub OnStart(ByVal args() As String)
        Me.args = args
        AddHandler AppDomain.CurrentDomain.UnhandledException, AddressOf AppDomainUnhandledException
        ExitRequested = False
        HandlerBase.ExitRequested = False
        CommonHandlerBase.ExitRequested = False
        Dim p = System.Diagnostics.Process.GetCurrentProcess()
        p.ProcessorAffinity() = (p.ProcessorAffinity().ToInt64() And (-4))

        Dim f = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors) As Boolean
                    Return True
                End Function

        Net.ServicePointManager.ServerCertificateValidationCallback = f
        Net.ServicePointManager.DefaultConnectionLimit = 100

        GlobalStaffingCrypto.Services.ServiceFactory.RegisterSingletonService(Of GlobalStaffingCrypto.Services.IWyreWalletService)(Function() GlobalStaffing.Biz.Services.ServiceFactory.GetWyreCustomerWalletService())
        GlobalStaffingCrypto.Services.ServiceFactory.RegisterSingletonService(Of GlobalStaffingCrypto.Services.IWyreApiKeyService)(Function() GlobalStaffing.Biz.Services.ServiceFactory.GetWyreApiKeyService())
        GlobalStaffing.Biz.Services.ServiceFactory.RegisterSingletonService(Of GlobalStaffing.ILogger)(Function() New Logger())
        mainTimer.Start()
    End Sub

    Protected Overrides Sub OnStop()
        mainTimer.Stop()
        ExitRequested = True
        HandlerBase.ExitRequested = True
        CommonHandlerBase.ExitRequested = True
        RemoveHandler AppDomain.CurrentDomain.UnhandledException, AddressOf AppDomainUnhandledException
    End Sub

    Private Sub mainTimer_Elapsed(sender As Object, e As Timers.ElapsedEventArgs) Handles mainTimer.Elapsed
        If Not ExitRequested Then
            If mainThread Is Nothing _
                OrElse mainThread.ThreadState = ThreadState.Aborted _
                OrElse mainThread.ThreadState = ThreadState.Stopped _
                OrElse mainThread.ThreadState = ThreadState.Suspended Then
                mainThread = New Thread(AddressOf mainLoop)
            End If

            If Not mainThread.IsAlive Then
                mainThread.Start()
            End If
        End If
    End Sub

    Private Function CreateHandlersList() As List(Of HandlerInfo)
        Dim handlers = New List(Of HandlerInfo)()
        Dim hb = GetType(HandlerBase)
        Dim chb = GetType(CommonHandlerBase)

        Dim types = Reflection.Assembly.GetExecutingAssembly().GetTypes()
        For Each t In types
            If Not (t.IsSubclassOf(hb) OrElse t.IsSubclassOf(chb)) Then Continue For
            If t.GetCustomAttributes(GetType(ObsoleteHandlerAttribute), False).Length > 0 Then Continue For

            Dim hi = HandlerInfoFactory.CreateHandlerInfo(t)

            If t.IsSubclassOf(hb) Then
                hi.InstanceStarter = Function(x) HandlerBase.RunAsync(x)
                hi.ReadyToRun = Function(x) HandlerBase.ReadyToRun(x)
            ElseIf t.IsSubclassOf(chb) Then
                hi.InstanceStarter = Function(x) CommonHandlerBase.RunAsync(x)
                hi.ReadyToRun = Function(x) CommonHandlerBase.ReadyToRun(x)
            End If

            handlers.Add(hi)
        Next

        Return handlers
    End Function

    Private Sub RemoveExpiredHandlerTasks(ti As HandlerInfo)
        Dim expiredTasks As List(Of HandlerRunInfo)
        Using ti.SyncRoot.UseWait()
            expiredTasks = ti.Tasks.Where(Function(x)
                                              Return (ti.MaxRunTime > TimeSpan.Zero AndAlso
                                              (DateTime.Now - If(CDate(x.Instance.StartTime) > CDate(x.Instance.InLoopTime), CDate(x.Instance.StartTime), CDate(x.Instance.InLoopTime)) > ti.MaxRunTime)) OrElse
                                              x.FinishTime.HasValue
                                          End Function).ToList()
        End Using

        For Each handler In expiredTasks
            Dim runTime = DateTime.Now - handler.StartTime
            If Not handler.FinishTime.HasValue Then
                Dim ts As String = Nothing
                If handler.Instance.GetType().IsSubclassOf(GetType(HandlerBase)) Then
                    ts = DirectCast(handler.Instance, HandlerBase).SubTask.ToString()
                ElseIf handler.Instance.GetType().IsSubclassOf(GetType(CommonHandlerBase)) Then
                    ts = DirectCast(handler.Instance, CommonHandlerBase).SubTask.ToString()
                End If
                HandlerBase.Logger.Log("GS service", $"Task stuck: {handler.TaskName}, run time: {runTime}" & If(Not String.IsNullOrEmpty(ts), ", task stack: " & ts, ""))
            End If

            Using ti.SyncRoot.UseWait()
                ti.Tasks.Remove(handler)
            End Using
            Dim disposableHandler = TryCast(handler.Instance, IDisposable)
            If disposableHandler IsNot Nothing Then
                handler.Instance.Dispose()
            End If
        Next
    End Sub

    Public Function IsHandlerReadyToRun(hi As HandlerInfo) As Boolean
        If hi.ReadyToRun?.Invoke(hi) Then Return True

        If totalTaskCount > 500 Then
            Return False
        End If

        If (hi.DailyStartTime.HasValue AndAlso Now.TimeOfDay >= hi.DailyStartTime.Value AndAlso hi.LastRunDate < Today) _
            OrElse (Not hi.DailyStartTime.HasValue AndAlso (hi.LastRunDate + New TimeSpan(hi.Period)) <= DateTime.Now) Then

            Return True
        Else
            Return False
        End If
    End Function

    Public Sub mainLoop()
        Try
            Thread.CurrentThread.Name = "MainLoop"
            ExecutionTimeLogger.Log("MainLoop started", TimeSpan.Zero).GetAwaiter().GetResult()
            HandlerBase.CN = New SqlClient.SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            GlobalStaffing.WalletPoolMgr.Load()

            Dim handlers = CreateHandlersList()

            Dim nextMaintenance As Date = Now.AddHours(1)
            Dim handlersToRun As New Queue(Of HandlerInfo)
            Dim runningHandlers As New List(Of HandlerInfo)
            Try
                Dim dummy1 = New ReplenishmentHandler ' must create shared members of HandlerBase
                Dim dummy2 = New CommonIncomingTransactionHandler ' must create shared members of CommonHandlerBase
            Catch ex As Exception

            End Try

            While Not ExitRequested
                Task.Run(Async Sub()
                             nextMaintenance = Await MainLoopRun(handlers, nextMaintenance, handlersToRun, runningHandlers).ConfigureAwait(False)
                         End Sub).TimeoutAfter(TimeSpan.FromSeconds(10)).Wait()
            End While

        Catch ex As Reflection.ReflectionTypeLoadException
            IO.File.AppendAllText("c:\Log\GSS_UnhandledExceptions.log", Now & " - loop error " & ex.ToString & vbCrLf & Join(ex.LoaderExceptions.Select(Function(x) x.ToString).ToArray, vbCrLf) & vbCrLf)
        Catch ex As TimeoutException
            IO.File.AppendAllText("c:\Log\GSS_UnhandledExceptions.log", Now & " - timeout in loop" & vbCrLf)
        Catch ex As Exception
            IO.File.AppendAllText("c:\Log\GSS_UnhandledExceptions.log", Now & " - loop error " & ex.ToString & vbCrLf)
        End Try
    End Sub

    Private Async Function MainLoopRun(handlers As List(Of HandlerInfo), nextMaintenance As Date, handlersToRun As Queue(Of HandlerInfo), runningHandlers As List(Of HandlerInfo)) As Task(Of Date)
        If ServicePaused Then
            Thread.Sleep(100)
            Return nextMaintenance
        End If
        HandlerManagement = SessionBasket.HandlerManagement().GetAwaiter().GetResult()
        For Each h In handlers
            If isHandlerPaused(h.Type.FullName) Then Continue For

            RemoveExpiredHandlerTasks(h)

            Dim t1 = h.StarterTask
            If (t1 Is Nothing OrElse t1.IsCompleted OrElse t1.IsFaulted OrElse t1.IsCanceled) Then
                If runningHandlers.Contains(h) Then
                    runningHandlers.Remove(h)
                End If
                If IsHandlerReadyToRun(h) Then
                    If h.Type = GetType(CommonPendingTransactionHandler) Then
                        h.StarterTask = Task.Run(Function() h.InstanceStarter(h))
                        runningHandlers.Add(h)
                    ElseIf handlersToRun.Contains(h) = False Then
                        handlersToRun.Enqueue(h)
                    End If
                    'h.StarterTask = Task.Run(Function() h.InstanceStarter(h))
                End If
            End If
        Next

        While handlersToRun.Any AndAlso runningHandlers.Count < SIMULTANEOUSLY_RUNNING_HANDLERS AndAlso runningHandlers.Sum(Function(x) x.Tasks.Count) < SIMULTANEOUSLY_RUNNING_TASKS
            Dim h = handlersToRun.Dequeue()
            h.StarterTask = Task.Run(Function() h.InstanceStarter(h))
            runningHandlers.Add(h)
        End While

        If nextMaintenance < Now Then
            RunMaintenance()
            nextMaintenance = Now.AddHours(1)
        End If
        Thread.Sleep(100)
        Return nextMaintenance
    End Function

    Public Sub RunMaintenance()
        If MaintenaceTask Is Nothing OrElse MaintenaceTask.IsCompleted OrElse MaintenaceTask.IsFaulted OrElse MaintenaceTask.IsCanceled Then
            MaintenaceTask = Task.Run(Async Function() As Task
                                          Dim t1 As Task = FloatingWalletHandler.RunAsync()
                                          Dim t2 = GlobalStaffingCrypto.Crypto.PeriodicMaintenance()
                                          Await Task.WhenAll(t1, t2)
                                      End Function)
        End If
    End Sub

    Friend Class WorkingInfo
        Public Counter As Long
        Public LastIncrement As DateTime
        Public Paused As Boolean
    End Class

    Friend Shared customerWorkingInfos As New Dictionary(Of Integer, WorkingInfo)
    Friend Shared totalTaskCount As Long

    Friend Shared Sub IncrementWorkingThreads(customerID As Integer)
        Dim cnt As WorkingInfo = Nothing
        SyncLock customerWorkingInfos
            If Not customerWorkingInfos.TryGetValue(customerID, cnt) Then
                cnt = New WorkingInfo
                cnt.Counter = 0
                cnt.Paused = False
                customerWorkingInfos(customerID) = cnt
            End If
            cnt.Counter += 1
            cnt.LastIncrement = Now

            totalTaskCount += 1
        End SyncLock
    End Sub

    Friend Shared Sub DecrementWorkingThreads(customerID As Integer)
        Dim cnt As WorkingInfo = Nothing
        SyncLock customerWorkingInfos
            If customerWorkingInfos.TryGetValue(customerID, cnt) Then
                cnt.Counter -= 1
            End If

            totalTaskCount -= 1
        End SyncLock
    End Sub

    Friend Shared Sub CustomerSetPause(customerID As Integer, pause As Boolean)
        Dim cnt As WorkingInfo = Nothing
        SyncLock customerWorkingInfos
            If customerWorkingInfos.TryGetValue(customerID, cnt) Then
                cnt.Paused = pause
            End If
        End SyncLock
    End Sub

    Friend Shared Function isPaused(customerID As Integer) As Boolean
        Dim cnt As WorkingInfo = Nothing
        SyncLock customerWorkingInfos
            If customerWorkingInfos.TryGetValue(customerID, cnt) Then
                Return cnt.Paused
            Else
                Return False
            End If
        End SyncLock
    End Function
    Friend Shared Function CustomerThreads(customerID As Integer) As Long
        Dim cnt As WorkingInfo = Nothing
        SyncLock customerWorkingInfos
            If customerWorkingInfos.TryGetValue(customerID, cnt) Then
                Return cnt.Counter
            Else
                Return 0
            End If
        End SyncLock
    End Function

    Friend Shared Function isHandlerPaused(handler As String) As Boolean
        If HandlerManagement Is Nothing Then
            HandlerManagement = GlobalStaffing.SessionBasket.HandlerManagement.GetAwaiter().GetResult()
        End If
        If HandlerManagement IsNot Nothing Then
            Dim retVal As Boolean
            If HandlerManagement.TryGetValue(handler, retVal) Then
                Return retVal
            End If
            Return False
        End If
        Return False
    End Function

    Friend Shared Async Function ServiceSetPause(isPaused As Boolean) As Task
        ServicePaused = isPaused
    End Function

    Friend Shared Async Function RestartService() As Task
        Try
            Await ExecutionTimeLogger.Log("Restarting...", TimeSpan.Zero).ConfigureAwait(False)
            Instance.OnStop()
            Await Task.Delay(10000).ConfigureAwait(False)
            CommonPendingTransactionHandler.OnStop()
            Instance.OnStart(Instance.args)
            Await ExecutionTimeLogger.Log("Restart done", TimeSpan.Zero).ConfigureAwait(False)
        Catch
        End Try
    End Function

End Class
