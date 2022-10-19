Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Threading
Imports GlobalStaffing

Public MustInherit Class CommonHandlerBase

    Protected Shared Logger As New Logger
    Public Shared ReadOnly TaskList As New List(Of CommonHandlerBase)
    Public Shared TaskListSync As New SemaphoreSlim(1, 1)
    Public Property StartTime As Date

    Public Shared Async Function RunAsync(Of T As {CommonHandlerBase, New})() As Task
        Await RunAsync(GetType(T)).ConfigureAwait(False)
    End Function

    Public Shared Async Function RunAsync(T As Type) As Task
        If ExitRequested Then Return
        Dim period As Long = (Stopwatch.Frequency * 15L)
        Dim startTime As TimeSpan? = Nothing
        Dim type As String = T.FullName
        Try
            'Await ReplenishmentHandler.InitReplenishments().ConfigureAwait(False)

            Dim strtTimeArray As DailyStartTimeAttribute() = T.GetCustomAttributes(GetType(DailyStartTimeAttribute), True)
            If strtTimeArray?.Length > 0 Then
                startTime = strtTimeArray(0).startTime
            Else
                Dim attrArray As WorkingPeriodAttribute() = T.GetCustomAttributes(GetType(WorkingPeriodAttribute), True)
                If attrArray IsNot Nothing AndAlso attrArray.Length > 0 Then
                    period = attrArray(0).Period
                End If
            End If
            Dim timestamp = Stopwatch.GetTimestamp()
            Dim last As Long = 0
            Dim lastDate As Date
            If (startTime.HasValue AndAlso Now.TimeOfDay >= startTime.Value AndAlso (Not LastDateRun.TryGetValue(type, lastDate) OrElse lastDate < Today)) _
                OrElse (Not startTime.HasValue AndAlso (Not LastRun.TryGetValue(type, last) OrElse (last + period) <= timestamp OrElse (last > 0 AndAlso timestamp < 0))) Then

                Await HandlerBase.runLock.WaitAsync().ConfigureAwait(False)
                Try
                    IO.File.AppendAllText("c:\log\gs_taskstart.txt", Now & " - start - " & type & vbCrLf)
                Finally
                    HandlerBase.runLock.Release()
                End Try

                Dim instance As CommonHandlerBase = Activator.CreateInstance(T)
                Await TaskListSync.WaitAsync()
                Try
                    TaskList.Add(instance)
                Finally
                    TaskListSync.Release()
                End Try
                instance.StartTime = Now

                instance.CoinList = Await GetCoinList.ConfigureAwait(False)

                Await instance.RunAsync().ConfigureAwait(False)

                Await HandlerBase.runLock.WaitAsync().ConfigureAwait(False)
                Try
                    Dim elapsed = New TimeSpan(Stopwatch.GetTimestamp() - timestamp)
                    IO.File.AppendAllText("c:\log\gs_taskstart.txt", Now & " - stop  - " & type & If(elapsed.TotalSeconds > 1, " " & elapsed.TotalSeconds, "") & vbCrLf)
                Finally
                    HandlerBase.runLock.Release()
                End Try

                LastRun(type) = Stopwatch.GetTimestamp()
                If startTime.HasValue Then LastDateRun(type) = Now
                Try
                    If instance IsNot Nothing Then
                        Await TaskListSync.WaitAsync.ConfigureAwait(False)
                        Try
                            TaskList.Remove(instance)
                        Finally
                            TaskListSync.Release()
                        End Try
                    End If
                Catch
                End Try

            End If
        Catch ex As Exception
            Logger.Log(T.Name, ex)
            LastRun(type) = Stopwatch.GetTimestamp() - period / 2
        End Try
    End Function

    Protected Shared ReadOnly Property LastRun As New Dictionary(Of String, Long)
    Protected Shared ReadOnly Property LastDateRun As New Dictionary(Of String, Date)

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

End Class
