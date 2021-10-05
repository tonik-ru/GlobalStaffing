Option Strict On
Imports System.Net.Http
Imports System.Runtime.CompilerServices

Namespace Controller.ErrorHandler
    Module HttpRequestMessageExtensions
        Private Const LogId As String = "LOG_ID"

        <Extension()>
        Sub SetLogId(request As HttpRequestMessage, id As Integer)
            request.Properties(LogId) = id
        End Sub

        <Extension()>
        Function GetLogId(request As HttpRequestMessage) As Integer
            Dim value As Object = Nothing

            If request.Properties.TryGetValue(LogId, value) Then
                Return CInt(value)
            End If

            Return 0
        End Function
    End Module
End Namespace