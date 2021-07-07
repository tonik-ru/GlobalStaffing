Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Runtime.CompilerServices

Namespace Core
    Module SemaphoreSlimExtensions
        <Extension()>
        Async Function UseWaitAsync(ByVal semaphore As SemaphoreSlim, ByVal Optional cancelToken As CancellationToken = Nothing) As Task(Of IDisposable)
            Await semaphore.WaitAsync(cancelToken).ConfigureAwait(False)
            Return New ReleaseWrapper(semaphore)
        End Function

        <Extension()>
        Function UseWait(ByVal semaphore As SemaphoreSlim, ByVal Optional cancelToken As CancellationToken = Nothing) As IDisposable
            semaphore.Wait(cancelToken)
            Return New ReleaseWrapper(semaphore)
        End Function

        Private Class ReleaseWrapper
            Implements IDisposable

            Private ReadOnly _semaphore As SemaphoreSlim
            Private _isDisposed As Boolean

            Public Sub New(ByVal semaphore As SemaphoreSlim)
                _semaphore = semaphore
            End Sub

            Public Sub Dispose() Implements IDisposable.Dispose
                If _isDisposed Then Return
                _semaphore.Release()
                _isDisposed = True
            End Sub
        End Class
    End Module
End Namespace
