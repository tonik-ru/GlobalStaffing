Option Strict On
Imports System.Threading

Namespace Core
    Public Class Executor
        Public Shared Function ExecuteWithRetry(Of TResult)(func As Func(Of TResult), retries As Integer, Optional millisecondsDelay As Integer = 1000) As TResult
            For i = 1 To retries
                Try
                    Dim r = func()
                    Return r
                Catch err As Exception
                    If i = retries Then Throw
                    If millisecondsDelay > 0 Then Thread.Sleep(millisecondsDelay)
                End Try
            Next

            Return Nothing
        End Function

        Public Shared Sub ExecuteWithRetry(act As System.Action, retries As Integer, millisecondsDelay As Integer)
            For i = 1 To retries
                Try
                    act()
                    Return
                Catch err As Exception
                    If i = retries Then Throw
                    If millisecondsDelay > 0 Then Thread.Sleep(millisecondsDelay)
                End Try
            Next
        End Sub

        Public Shared Async Function ExecuteWithRetryAsync(Of TResult)(func As Func(Of Task(Of TResult)), retries As Integer, Optional millisecondsDelay As Integer = 1000) As Task(Of TResult)
            For i = 1 To retries
                Try
                    Dim r = Await func().ConfigureAwait(False)
                    Return r
                Catch err As Exception
                    If i = retries Then Throw
                End Try
                If millisecondsDelay > 0 Then Await Task.Delay(millisecondsDelay)
            Next

            Return Nothing
        End Function

        Public Shared Async Function ExecuteWithRetryAsync(act As Func(Of Task), retries As Integer, Optional millisecondsDelay As Integer = 1000) As Task
            For i = 1 To retries
                Try
                    Await act().ConfigureAwait(False)
                    Return
                Catch err As Exception
                    If i = retries Then Throw
                End Try
                If millisecondsDelay > 0 Then Await Task.Delay(millisecondsDelay)
            Next
        End Function
    End Class
End Namespace