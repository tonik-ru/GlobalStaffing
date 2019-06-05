Imports System.Threading

Public Class Service1

    Friend ExitRequested As Boolean
    Protected mainThread As Thread

    Public Property IncomingTransactionTask As Task
    Public Property ScheduleHandlerTask As Task

    Sub New()

        AddHandler AppDomain.CurrentDomain.UnhandledException, AddressOf AppDomainUnhandledException

        ' This call is required by the designer.
        InitializeComponent()
        IncomingTransactionTask = Nothing
        ScheduleHandlerTask = Nothing
        ExitRequested = True

    End Sub

    Private Sub AppDomainUnhandledException(sender As Object, e As UnhandledExceptionEventArgs)
        Try
            System.IO.File.AppendAllText("c:\Log\GSS_UnhandledExceptions.log", DateTime.Now.ToString("O") + " - " + e.ExceptionObject.ToString() + Environment.NewLine)
        Catch ex As Exception

        End Try
    End Sub

    Protected Overrides Sub OnStart(ByVal args() As String)
        ExitRequested = False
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

    Private Sub mainLoop()
        Try
            Thread.CurrentThread.Name = "MainLoop"
            While Not ExitRequested
                RunIncomingTransactionHandler()
                RunScheduleHandler()
                Thread.Sleep(10)
            End While
        Catch ex As Exception
        End Try
    End Sub

    Private Sub RunScheduleHandler()
        If ScheduleHandlerTask Is Nothing OrElse ScheduleHandlerTask.IsCompleted OrElse ScheduleHandlerTask.IsFaulted OrElse ScheduleHandlerTask.IsCanceled Then
            ScheduleHandlerTask = Task.Run(Sub() ScheduleHandler.Run())
        End If
    End Sub

    Private Sub RunIncomingTransactionHandler()
        If IncomingTransactionTask Is Nothing OrElse IncomingTransactionTask.IsCompleted OrElse IncomingTransactionTask.IsFaulted OrElse IncomingTransactionTask.IsCanceled Then
            IncomingTransactionTask = Task.Run(Sub() IncomingTransactionHandler.Run())
        End If
    End Sub

End Class
