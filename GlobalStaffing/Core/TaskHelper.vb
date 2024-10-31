Option Strict On
Imports System.Runtime.CompilerServices
Imports System.Threading
Imports System.Threading.Tasks

Namespace Core
    Public Module TaskExtensions
        <Extension()>
        Public Async Function TimeoutAfter(Of TResult)(t As Task(Of TResult), millisecondsTimeout As Integer) As Task(Of TResult)
            If t Is Await Task.WhenAny(t, Task.Delay(millisecondsTimeout)).ConfigureAwait(False) Then
                Return Await t.ConfigureAwait(False)
            Else
                Throw New TimeoutException()
            End If
        End Function

        <Extension()>
        Public Async Function TimeoutAfter(Of TResult)(t As Task(Of TResult), timeout As TimeSpan) As Task(Of TResult)
            If t Is Await Task.WhenAny(t, Task.Delay(timeout)).ConfigureAwait(False) Then
                Return Await t.ConfigureAwait(False)
            Else
                Throw New TimeoutException()
            End If
        End Function

        <Extension()>
        Public Async Function TimeoutAfter(t As Task, millisecondsTimeout As Integer) As Task
            If t Is Await Task.WhenAny(t, Task.Delay(millisecondsTimeout)).ConfigureAwait(False) Then
                Await t.ConfigureAwait(False)
            Else
                Throw New TimeoutException()
            End If
        End Function

        <Extension()>
        Public Async Function TimeoutAfter(t As Task, timeout As TimeSpan) As Task
            If t Is Await Task.WhenAny(t, Task.Delay(timeout)).ConfigureAwait(False) Then
                Await t.ConfigureAwait(False)
            Else
                Throw New TimeoutException()
            End If
        End Function
    End Module
End Namespace