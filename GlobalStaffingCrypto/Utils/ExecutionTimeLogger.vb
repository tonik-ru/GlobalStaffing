Imports System.Runtime.CompilerServices
Imports System.Threading

Public Class ExecutionTime
    Public dt As DateTime
    Public placeTag As String
    Public Action As String
    Public executionTime As TimeSpan
End Class
Public Class ExecutionTimeLogger
    Protected Shared Data As New List(Of ExecutionTime)
    Protected Shared lock As New SemaphoreSlim(1, 1)
    Public Shared Async Function GetCollectedDataAsync() As Task(Of ExecutionTime())
        Await lock.WaitAsync().ConfigureAwait(False)
        Try
            Dim ret = Data.ToArray
            Data.Clear()
            Return ret
        Finally
            lock.Release()
        End Try
    End Function

    Public Shared Async Function Log(action As String, tm As TimeSpan, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task
        Dim item = New ExecutionTime() With {.dt = Now, .placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}", .Action = action, .executionTime = tm}
        Await lock.WaitAsync().ConfigureAwait(False)
        Try
            Data.Add(item)
        Finally
            lock.Release()
        End Try
    End Function

    Public Shared Function Start() As Long
        Return System.Diagnostics.Stopwatch.GetTimestamp()
    End Function
    Public Shared Async Function [Stop](action As String, st As Long, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task
        Dim item = New ExecutionTime() With {.dt = Now, .placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}", .Action = action, .executionTime = New TimeSpan(System.Diagnostics.Stopwatch.GetTimestamp() - st)}
        Await lock.WaitAsync().ConfigureAwait(False)
        Try
            Data.Add(item)
        Finally
            lock.Release()
        End Try
    End Function



End Class
