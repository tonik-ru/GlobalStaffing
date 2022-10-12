Imports System.Configuration
Imports System.Threading
Imports VaultClient

Public Class Service1

    Public ExitRequested As Boolean
    Protected mainThread As Thread

    Public Property MaintenaceTask As Task

    Shared Sub New()

    End Sub

    Sub New()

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

    Public Sub mainLoop()
        Try
            Thread.CurrentThread.Name = "MainLoop"
            HandlerBase.CN = New SqlClient.SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim Handlers As New List(Of Type)
            Dim CommonHandlers As New List(Of Type)

            Dim HandlerTasks As New Dictionary(Of String, Task)

            Dim hb = GetType(HandlerBase)
            Dim chb = GetType(CommonHandlerBase)
            Dim types = System.Reflection.Assembly.GetExecutingAssembly().GetTypes()
            For Each T In types
                If T.IsSubclassOf(hb) Then
                    Handlers.Add(T)
                ElseIf T.IsSubclassOf(chb) Then
                    CommonHandlers.Add(T)
                End If
            Next

            GlobalStaffing.WalletPoolMgr.Load()

            Dim nextMaintenance As Date = Now.AddHours(1)
            While Not ExitRequested
                For Each T In Handlers
                    If isHandlerPaused(T.FullName) Then Continue For
                    Dim maxRunTime = TimeSpan.FromSeconds(180)
                    Dim strtTimeArray As DailyStartTimeAttribute() = T.GetCustomAttributes(GetType(DailyStartTimeAttribute), True)
                    If strtTimeArray?.Length > 0 Then
                        maxRunTime = strtTimeArray(0).maxRunTime
                    Else
                        Dim attrArray As WorkingPeriodAttribute() = T.GetCustomAttributes(GetType(WorkingPeriodAttribute), True)
                        If attrArray IsNot Nothing AndAlso attrArray.Length > 0 Then
                            maxRunTime = attrArray(0).maxRunTime
                        End If
                    End If

                    Dim typename = T.FullName
                    Dim task As Task = Nothing
                    HandlerTasks.TryGetValue(typename, task)
                    If task Is Nothing OrElse task.IsCompleted OrElse task.IsFaulted OrElse task.IsCanceled Then
                        HandlerTasks(typename) = Task.Run(Async Function() As Task
                                                              Await HandlerBase.RunAsync(T).ConfigureAwait(False)
                                                          End Function)
                    Else
                        HandlerBase.TaskListSync.Wait()
                        Dim Ttasks As HandlerBase()
                        Try
                            Ttasks = HandlerBase.TaskList.Where(Function(x) x.GetType() Is T AndAlso x.StartTime > #2022-1-1#).ToArray
                        Finally
                            HandlerBase.TaskListSync.Release()
                        End Try
                        If Ttasks.Any Then
                            Dim start = Ttasks.Min(Function(y) y.StartTime)
                            Dim runTime = Now - start
                            If runTime > maxRunTime Then
                                Dim handler = Ttasks.FirstOrDefault(Function(x) x.StartTime = start)
                                HandlerBase.Logger.Log("GS service", "Task stuck: " & handler.TaskName & ", run time: " & runTime.ToString)
                                HandlerBase.TaskListSync.Wait()
                                Try
                                    HandlerBase.TaskList.Remove(handler)
                                    handler.Dispose()
                                Finally
                                    HandlerBase.TaskListSync.Release()
                                End Try
                            End If
                        End If
                    End If
                Next
                For Each T In CommonHandlers
                    If isHandlerPaused(T.FullName) Then Continue For
                    Dim maxRunTime = TimeSpan.FromSeconds(180)
                    Dim strtTimeArray As DailyStartTimeAttribute() = T.GetCustomAttributes(GetType(DailyStartTimeAttribute), True)
                    If strtTimeArray?.Length > 0 Then
                        maxRunTime = strtTimeArray(0).maxRunTime
                    Else
                        Dim attrArray As WorkingPeriodAttribute() = T.GetCustomAttributes(GetType(WorkingPeriodAttribute), True)
                        If attrArray IsNot Nothing AndAlso attrArray.Length > 0 Then
                            maxRunTime = attrArray(0).maxRunTime
                        End If
                    End If
                    Dim typename = T.FullName
                    Dim task As Task = Nothing
                    HandlerTasks.TryGetValue(typename, task)
                    If task Is Nothing OrElse task.IsCompleted OrElse task.IsFaulted OrElse task.IsCanceled Then
                        HandlerTasks(typename) = Task.Run(Async Function() As Task
                                                              Await CommonHandlerBase.RunAsync(T).ConfigureAwait(False)
                                                          End Function)
                    Else
                        Dim handler As CommonHandlerBase
                        CommonHandlerBase.TaskListSync.Wait()
                        Try
                            handler = CommonHandlerBase.TaskList.FirstOrDefault(Function(x) x.GetType() Is T AndAlso x.StartTime > #2022-1-1#)
                        Finally
                            CommonHandlerBase.TaskListSync.Release()
                        End Try
                        If handler IsNot Nothing Then
                            Dim runTime = Now - handler.StartTime
                            If runTime > maxRunTime Then
                                HandlerBase.Logger.Log("GS service", "Task stuck: " & T.FullName & ", run time: " & runTime.ToString)
                                CommonHandlerBase.TaskListSync.Wait()
                                Try
                                    CommonHandlerBase.TaskList.Remove(handler)
                                Finally
                                    CommonHandlerBase.TaskListSync.Release()
                                End Try
                            End If
                        End If
                    End If
                Next

                If Not Handlers.Contains(GetType(PendingTransactionHandler)) Then
                    Handlers.Add(GetType(PendingTransactionHandler))
                End If
                If Not Handlers.Contains(GetType(BalanceTrackingHandler)) Then
                    Handlers.Add(GetType(BalanceTrackingHandler))
                End If
                If Not Handlers.Contains(GetType(IncomingTransactionHandler)) Then
                    Handlers.Add(GetType(IncomingTransactionHandler))
                End If
                If Not Handlers.Contains(GetType(InterestWalletHandler)) Then
                    Handlers.Add(GetType(InterestWalletHandler))
                End If
                If Not Handlers.Contains(GetType(ReplenishmentHandler)) Then
                    Handlers.Add(GetType(ReplenishmentHandler))
                End If
                If Not Handlers.Contains(GetType(TempWalletHandler)) Then
                    Handlers.Add(GetType(TempWalletHandler))
                End If

                If Not CommonHandlers.Contains(GetType(AdjustTransactionHandler)) Then
                    CommonHandlers.Add(GetType(AdjustTransactionHandler))
                End If
                If Not CommonHandlers.Contains(GetType(GasPriceHandler)) Then
                    CommonHandlers.Add(GetType(GasPriceHandler))
                End If
                If Not CommonHandlers.Contains(GetType(NftFeeHandler)) Then
                    CommonHandlers.Add(GetType(NftFeeHandler))
                End If
                If Not CommonHandlers.Contains(GetType(NftHarvestStatsHandler)) Then
                    CommonHandlers.Add(GetType(NftHarvestStatsHandler))
                End If
                If Not CommonHandlers.Contains(GetType(NftIncomeHandler)) Then
                    CommonHandlers.Add(GetType(NftIncomeHandler))
                End If
                If Not CommonHandlers.Contains(GetType(ReserveHandler)) Then
                    CommonHandlers.Add(GetType(ReserveHandler))
                End If
                If Not CommonHandlers.Contains(GetType(StorageWalletBalanceHandler)) Then
                    CommonHandlers.Add(GetType(StorageWalletBalanceHandler))
                End If
                If Not CommonHandlers.Contains(GetType(WalletConsolidationConfirmationHandler)) Then
                    CommonHandlers.Add(GetType(WalletConsolidationConfirmationHandler))
                End If


                If nextMaintenance < Now Then
                    RunMaintenance()
                    nextMaintenance = Now.AddHours(1)
                End If
                Thread.Sleep(100)
            End While

        Catch ex As Reflection.ReflectionTypeLoadException
            IO.File.AppendAllText("c:\Log\GSS_UnhandledExceptions.log", Now & " - loop error " & ex.ToString & vbCrLf & Join(ex.LoaderExceptions.Select(Function(x) x.ToString).ToArray, vbCrLf) & vbCrLf)
        Catch ex As Exception
            IO.File.AppendAllText("c:\Log\GSS_UnhandledExceptions.log", Now & " - loop error " & ex.ToString & vbCrLf)
        End Try
    End Sub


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
        End SyncLock
    End Sub

    Friend Shared Sub DecrementWorkingThreads(customerID As Integer)
        Dim cnt As WorkingInfo = Nothing
        SyncLock customerWorkingInfos
            If customerWorkingInfos.TryGetValue(customerID, cnt) Then
                cnt.Counter -= 1
            End If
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
        Dim hm = GlobalStaffing.SessionBasket.HandlerManagement.Result
        If hm IsNot Nothing Then
            Dim retVal As Boolean
            If hm.TryGetValue(handler, retVal) Then
                Return retVal
            End If
            Return False
        End If
        Return False
    End Function
End Class
