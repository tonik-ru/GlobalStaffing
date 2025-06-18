Imports GlobalStaffing

<WorkingPeriod(30, 600)>
Public Class InvestHandler
    Inherits CommonHandlerBase
    Protected runningTask As Task
    Protected lastRun As Long
    Protected lOffers As New List(Of IInvestOffer)

    Protected Overrides Async Function RunAsync() As Task
        Dim tm = (Stopwatch.GetTimestamp() - lastRun) / Stopwatch.Frequency
        If tm >= 300 Then ' start task every 5 minutes if previous task was finished
            If runningTask Is Nothing OrElse runningTask.IsCanceled OrElse runningTask.IsCompleted OrElse runningTask.IsFaulted Then
                lastRun = Stopwatch.GetTimestamp()
                runningTask = Task.Run(Async Sub() Await ProcessTasks().ConfigureAwait(False))
            End If
        End If
    End Function

    Private Async Function ProcessTasks() As Task
        Await UpdateOffers().ConfigureAwait(False)
        Await UpdateRunningInvestments().ConfigureAwait(False)
    End Function

    Private Async Function UpdateOffers() As Task

    End Function

    Private Async Function UpdateRunningInvestments() As Task

    End Function

End Class
