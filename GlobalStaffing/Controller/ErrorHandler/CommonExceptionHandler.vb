Option Strict On
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Web.Http.ExceptionHandling
Imports System.Web.Http.Filters
Imports System.Web.Http.Results

Namespace Controller.ErrorHandler
    Public Class CommonExceptionHandler
        Implements IExceptionHandler

        Public Function HandleAsync(context As ExceptionHandlerContext, cancellationToken As CancellationToken) As Task Implements IExceptionHandler.HandleAsync
            Dim ex = context.Exception
            Dim errId = context.Request.GetLogId()
            If TypeOf ex Is gsException Then
                context.Result = New ResponseMessageResult(context.Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message))
            Else
                If HttpContext.Current.Request.IsLocal Then
                    context.Result = New ResponseMessageResult(context.Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, "Unexpected error occured. Error reference Code - " & errId, ex))
                Else
                    context.Result = New ResponseMessageResult(context.Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, "Unexpected error occured. Error reference Code - " & errId))
                End If
            End If
            Return Task.FromResult(True)
        End Function
    End Class
End Namespace