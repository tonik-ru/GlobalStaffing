Imports System.Configuration
Imports System.Threading
Imports VaultClient

Public Class Service1

    Public ExitRequested As Boolean
    Protected mainThread As Thread

    Public Property IncomingTransactionTask As Task
    Public Property ScheduleHandlerTask As Task
    Public Property PendingHandlerTask As Task
    Public Property QbTransactionTask As Task
    Public Property MaintenaceTask As Task
    Public Property AgreementHandlerTask As Task
    Public Property TempWalletHandlerTask As Task
    Public Property DailyProxyHandlerTask As Task
    Public Property DailyAgreementHandlerTask As Task

    Shared Sub New()

        AddHandler AppDomain.CurrentDomain.UnhandledException, AddressOf AppDomainUnhandledException
    End Sub

    Sub New()

        ' This call is required by the designer.
        InitializeComponent()

        IncomingTransactionTask = Nothing
        PendingHandlerTask = Nothing
        ScheduleHandlerTask = Nothing
        QbTransactionTask = Nothing
        MaintenaceTask = Nothing
        AgreementHandlerTask = Nothing
        TempWalletHandlerTask = Nothing
        DailyProxyHandlerTask = Nothing
        DailyAgreementHandlerTask = Nothing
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
            Dim nextMaintenance As Date = Now.AddHours(1)
            While Not ExitRequested
                RunIncomingTransactionHandler()
                RunScheduleHandler()
                RunPendingHandler()
                RunQbTransactionHandler()
                RunAgreementHandler()
                RunTempWalletHandler()
                RunDailyAgreementHandler()
                RunDailyProxyHandler()
                If nextMaintenance < Now Then
                    RunMaintenance()
                    nextMaintenance = Now.AddHours(1)
                End If
                Thread.Sleep(100)
            End While
        Catch ex As Exception
        End Try
    End Sub

    Public Sub RunDailyAgreementHandler()
        If DailyAgreementHandlerTask Is Nothing OrElse DailyAgreementHandlerTask.IsCompleted OrElse DailyAgreementHandlerTask.IsFaulted OrElse DailyAgreementHandlerTask.IsCanceled Then
            DailyAgreementHandlerTask = Task.Run(Async Function() As Task
                                                     Await CommonHandlerBase.RunAsync(Of DailyAgreementHandler)().ConfigureAwait(False)
                                                 End Function)
        End If
    End Sub

    Public Sub RunDailyProxyHandler()
        If DailyProxyHandlerTask Is Nothing OrElse DailyProxyHandlerTask.IsCompleted OrElse DailyProxyHandlerTask.IsFaulted OrElse DailyProxyHandlerTask.IsCanceled Then
            DailyProxyHandlerTask = Task.Run(Async Function() As Task
                                                 Await CommonHandlerBase.RunAsync(Of DailyProxyHandler)().ConfigureAwait(False)
                                             End Function)
        End If
    End Sub

    Public Sub RunTempWalletHandler()
        If TempWalletHandlerTask Is Nothing OrElse TempWalletHandlerTask.IsCompleted OrElse TempWalletHandlerTask.IsFaulted OrElse TempWalletHandlerTask.IsCanceled Then
            TempWalletHandlerTask = Task.Run(Async Function() As Task
                                                 Await HandlerBase.RunAsync(Of TempWalletHandler)().ConfigureAwait(False)
                                             End Function)
        End If
    End Sub

    Public Sub RunAgreementHandler()
        If AgreementHandlerTask Is Nothing OrElse AgreementHandlerTask.IsCompleted OrElse AgreementHandlerTask.IsFaulted OrElse AgreementHandlerTask.IsCanceled Then
            AgreementHandlerTask = Task.Run(Async Function() As Task
                                                Await HandlerBase.RunAsync(Of AgreementHandler)().ConfigureAwait(False)
                                            End Function)
        End If
    End Sub

    Public Sub RunPendingHandler()
        If PendingHandlerTask Is Nothing OrElse PendingHandlerTask.IsCompleted OrElse PendingHandlerTask.IsFaulted OrElse PendingHandlerTask.IsCanceled Then
            PendingHandlerTask = Task.Run(Async Function() As Task
                                              Await HandlerBase.RunAsync(Of PendingTransactionHandler)().ConfigureAwait(False)
                                          End Function)
        End If
    End Sub

    Public Sub RunMaintenance()
        If MaintenaceTask Is Nothing OrElse MaintenaceTask.IsCompleted OrElse MaintenaceTask.IsFaulted OrElse MaintenaceTask.IsCanceled Then
            MaintenaceTask = Task.Run(Async Function() As Task
                                          Await GlobalStaffingCrypto.Crypto.PeriodicMaintenance()
                                      End Function)
        End If
    End Sub

    Public Sub RunScheduleHandler()
        Return
        If ScheduleHandlerTask Is Nothing OrElse ScheduleHandlerTask.IsCompleted OrElse ScheduleHandlerTask.IsFaulted OrElse ScheduleHandlerTask.IsCanceled Then
            ScheduleHandlerTask = Task.Run(Async Function() As Task
                                               Await HandlerBase.RunAsync(Of ScheduleHandler)().ConfigureAwait(False)
                                           End Function)
        End If
    End Sub

    Public Sub RunIncomingTransactionHandler()
        If IncomingTransactionTask Is Nothing OrElse IncomingTransactionTask.IsCompleted OrElse IncomingTransactionTask.IsFaulted OrElse IncomingTransactionTask.IsCanceled Then
            IncomingTransactionTask = Task.Run(Async Function() As Task
                                                   Await HandlerBase.RunAsync(Of IncomingTransactionHandler)().ConfigureAwait(False)
                                               End Function)
        End If
    End Sub

    Private Sub RunQbTransactionHandler()
        If QbTransactionTask Is Nothing OrElse QbTransactionTask.IsCompleted OrElse QbTransactionTask.IsFaulted OrElse QbTransactionTask.IsCanceled Then
            QbTransactionTask = Task.Run(Async Function() As Task
                                             Await HandlerBase.RunAsync(Of QbTransactionHandler)().ConfigureAwait(False)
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
