Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Runtime.CompilerServices
Imports WyreApi.Model

Namespace Core
    Public Module SemaphoreSlimExtensions
        <Extension()>
        Async Function UseWaitAsync(semaphore As SemaphoreSlim, Optional cancelToken As CancellationToken = Nothing) As Task(Of IDisposable)
            Await semaphore.WaitAsync(cancelToken).ConfigureAwait(False)
            Return New ReleaseWrapper(semaphore)
        End Function

        <Extension()>
        Function UseWait(semaphore As SemaphoreSlim, Optional cancelToken As CancellationToken = Nothing) As IDisposable
            semaphore.Wait(cancelToken)
            Return New ReleaseWrapper(semaphore)
        End Function

        <Extension()>
        Async Function ExecuteLockedAsync(Of TResult)(semaphore As SemaphoreSlim, func As Func(Of Task(Of TResult)), Optional cancelToken As CancellationToken = Nothing) As Task(Of TResult)
            Await semaphore.WaitAsync(cancelToken).ConfigureAwait(False)
            Try
                Return Await func().ConfigureAwait(False)
            Finally
                semaphore.Release()
            End Try
        End Function

        <Extension()>
        Async Function ExecuteLockedAsync(semaphore As SemaphoreSlim, func As Func(Of Task), Optional cancelToken As CancellationToken = Nothing) As Task
            Await semaphore.WaitAsync(cancelToken).ConfigureAwait(False)
            Try
                Await func().ConfigureAwait(False)
            Finally
                semaphore.Release()
            End Try
        End Function

        <Extension()>
        Async Function ExecuteLockedAsync(Of TResult)(semaphore As SemaphoreSlim, func As Func(Of TResult), Optional cancelToken As CancellationToken = Nothing) As Task(Of TResult)
            Await semaphore.WaitAsync(cancelToken).ConfigureAwait(False)
            Try
                Return func()
            Finally
                semaphore.Release()
            End Try
        End Function

        <Extension()>
        Async Function ExecuteLockedAsync(semaphore As SemaphoreSlim, func As Action, Optional cancelToken As CancellationToken = Nothing) As Task
            Await semaphore.WaitAsync(cancelToken).ConfigureAwait(False)
            Try
                func()
            Finally
                semaphore.Release()
            End Try
        End Function

        <Extension()>
        Sub ExecuteLocked(semaphore As SemaphoreSlim, func As Action, Optional cancelToken As CancellationToken = Nothing)
            semaphore.Wait(cancelToken)
            Try
                func()
            Finally
                semaphore.Release()
            End Try
        End Sub

        Private Class ReleaseWrapper
            Implements IDisposable

            Private ReadOnly _semaphore As SemaphoreSlim
            Private _isDisposed As Boolean

            Public Sub New(semaphore As SemaphoreSlim)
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
