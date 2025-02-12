Option Strict On
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Web.Http.ExceptionHandling

Namespace Controller.ErrorHandler
    Public Class CommonExceptionLogger
        Implements IExceptionLogger

        Public Function LogAsync(context As ExceptionLoggerContext, cancellationToken As CancellationToken) As Task Implements IExceptionLogger.LogAsync
            If TypeOf context.Exception Is gsException Then
                'don't log
            ElseIf TypeOf context.Exception Is gsExceptionEx Then
                'don't log
            ElseIf context.Exception.Message.StartsWith("UVE:") OrElse context.Exception.Message.StartsWith("TES:") Then
                'don't log
            Else
                Dim errId = LogError(context.Exception.ToString())
                context.Request.SetLogId(errId)
            End If
            Return Task.FromResult(True)
        End Function

        Private Function LogError(Text As String) As Integer
            Dim Customer As String
            Dim customerID As Integer
            Dim User As String
            Dim userID As Integer
            Try
                customerID = SessionBasket.CurrentVisitor.ActiveCustomer.ID
                Customer = SessionBasket.CurrentVisitor.ActiveCustomer.Name & " (" & SessionBasket.CurrentVisitor.ActiveCustomer.ID & ")"
            Catch ex As Exception
                Customer = "n/a"
            End Try
            Try
                userID = SessionBasket.CurrentVisitor.User.ID
                User = SessionBasket.CurrentVisitor.User.Username & " (" & SessionBasket.CurrentVisitor.User.ID & ")"
            Catch ex As Exception
                User = "n/a"
            End Try

            Dim errID As Integer = 0
            Try
                Dim CN As New SqlClient.SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                Dim params As New List(Of SqlClient.SqlParameter)
                If customerID > 0 Then params.Add(New SqlClient.SqlParameter("@customerID", customerID))
                If userID > 0 Then params.Add(New SqlClient.SqlParameter("@userID", userID))
                params.Add(New SqlClient.SqlParameter("@url", SessionBasket.RequestURL.ToString))
                params.Add(New SqlClient.SqlParameter("@txt", Text))
                Dim DT = DB.ExecuteDT(CN, "spSaveErrorLog", params.ToArray, True)
                errID = CInt(DT.Rows(0)("id"))
            Catch ex As Exception
                IO.File.AppendAllText("c:\log\controllerError.txt", Now & " user: " & User & " customer: " & Customer & " url: " & SessionBasket.RequestURL.ToString & vbCrLf & ex.ToString & vbCrLf & "============" & vbCrLf)
                errID = 0
            End Try

            If errID = 0 Then
                IO.File.AppendAllText("c:\log\controllerError.txt", Now & " user: " & User & " customer: " & Customer & " url: " & SessionBasket.RequestURL.ToString & vbCrLf & Text & vbCrLf & "============" & vbCrLf)
            End If

            Return errID
        End Function
    End Class

End Namespace