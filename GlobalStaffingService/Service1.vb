Imports System.Configuration
Imports System.Threading
Imports VaultClient

Public Class Service1

    Public ExitRequested As Boolean
    Protected mainThread As Thread

    Public Property MaintenaceTask As Task

    Shared Sub New()

        AddHandler AppDomain.CurrentDomain.UnhandledException, AddressOf AppDomainUnhandledException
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
        ExitRequested = False

        Dim f = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors) As Boolean
                    Return True
                End Function

        Net.ServicePointManager.ServerCertificateValidationCallback = f

        mainTimer.Start()
    End Sub

    Protected Overrides Sub OnStop()
        mainTimer.Stop()
        ExitRequested = True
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

            Dim nextMaintenance As Date = Now.AddHours(1)
            While Not ExitRequested
                For Each T In Handlers
                    Dim typename = T.FullName
                    Dim task As Task = Nothing
                    HandlerTasks.TryGetValue(typename, task)
                    If task Is Nothing OrElse task.IsCompleted OrElse task.IsFaulted OrElse task.IsCanceled Then
                        HandlerTasks(typename) = Task.Run(Async Function() As Task
                                                              Await HandlerBase.RunAsync(T).ConfigureAwait(False)
                                                          End Function)
                    End If
                Next
                For Each T In CommonHandlers
                    Dim typename = T.FullName
                    Dim task As Task = Nothing
                    HandlerTasks.TryGetValue(typename, task)
                    If task Is Nothing OrElse task.IsCompleted OrElse task.IsFaulted OrElse task.IsCanceled Then
                        HandlerTasks(typename) = task.Run(Async Function() As Task
                                                              Await CommonHandlerBase.RunAsync(T).ConfigureAwait(False)
                                                          End Function)
                    End If
                Next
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
                                          Await GlobalStaffingCrypto.Crypto.PeriodicMaintenance()
                                      End Function)
        End If
    End Sub

    Public Shared Function GetVaultString(keyID As String) As String
        If String.IsNullOrEmpty(keyID) = False Then
            Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}


            Return vault.GetString(0, New StorageKey(keyID))
        Else
            Return ""
        End If
    End Function

    Public Shared Function SaveVaultString(data As String) As IStorageKey
        If String.IsNullOrEmpty(data) Then Return Nothing
        Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}
        Return vault.AddString(data)
    End Function

End Class
