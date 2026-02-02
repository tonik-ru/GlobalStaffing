Option Strict On
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.ServiceModel
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Web.Http.ExceptionHandling
Imports System.Web.Http.Filters
Imports System.Web.Http.Results
Imports System.Windows.Interop
Imports Microsoft.VisualBasic.Logging
Imports QbOnline.Extensions

Namespace Controller.ErrorHandler
    Public Class CommonExceptionHandler
        Implements IExceptionHandler

        Public Function HandleAsync(context As ExceptionHandlerContext, cancellationToken As CancellationToken) As Task Implements IExceptionHandler.HandleAsync
            Dim ex = context.Exception
            Dim errId = context.Request.GetLogId()

            Dim errors As New List(Of DataItem)
            If ex.Message.StartsWith("UVE:") Then
                errors.Add(New DataItem With {.ID = "critical", .Value = ex.Message.Replace("UVE:", "")})
            ElseIf ex.Message.Contains("UVE:") Then
                errors.Add(New DataItem With {.ID = "critical", .Value = ex.Message.Substring(ex.Message.IndexOf("UVE:")).Replace("UVE:", "")})
            ElseIf ex.Message.StartsWith("TES: ") Then
                errors.Add(New DataItem With {.ID = "critical", .Value = ex.Message.Replace("TES: ", "")})
            ElseIf TypeOf ex Is gsException Then
                errors.Add(New DataItem With {.ID = "critical", .Value = ex.Message})
            ElseIf TypeOf ex Is ApplicationException Then
                errors.Add(New DataItem With {.ID = "critical", .Value = ex.Message})
            ElseIf TypeOf ex Is gsExceptionEx Then
                errors.Add(New DataItem With {.ID = "critical", .Value = ex.Message, .Value2 = DirectCast(ex, gsExceptionEx).Data1, .Value3 = DirectCast(ex, gsExceptionEx).Data2, .Value4 = DirectCast(ex, gsExceptionEx).info.ToString})
            ElseIf TypeOf ex Is EndpointNotFoundException AndAlso ex.ToString.Contains("TokensExchangeService") Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Exchange serivce is not available.  Please try again in few minutes"})
            Else
                If SessionBasket.IsLocalAccess OrElse ConfigurationManager.AppSettings.Item("showErrorStack") = "1" Then
                    errors.Add(New DataItem With {.ID = "abort", .Value = "Unexpected error occured. We have been notified. Error reference Code - " & errId, .Value3 = ex.ToString})
                Else
                    If ex.ToString.Contains("timeout") Then
                        errors.Add(New DataItem With {.ID = "abort", .Value = "System encounterd timeout. Please try again in a few min. Error reference Code - " & errId})
                    Else
                        errors.Add(New DataItem With {.ID = "abort", .Value = "Unexpected error occured. We have been notified. Error reference Code - " & errId})
                    End If
                End If

                Dim ServerTag = ConfigurationManager.AppSettings.Item("LogServerTag")
                If String.IsNullOrEmpty(ServerTag) Then
                    ServerTag = "not set"
                End If

                Dim txt As String = $"Server: {ServerTag}{vbCrLf}{errId} {vbCrLf} {Left(ex.ToString, 1000)}"
                Dim _msgService As New Biz.Services.MessagesService
                _msgService.EnqueueMessage(eTelegramDestination.BbaWebAlerts, txt)
            End If

            Dim res = context.Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(errors), Encoding.UTF8, "application/json")
            context.Result = New ResponseMessageResult(res)

            'If TypeOf ex Is gsException Then
            '    context.Result = New ResponseMessageResult(context.Request.CreateResponse(Net.HttpStatusCode.Ambiguous, ex.Message))
            'Else
            '    If HttpContext.Current.Request.IsLocal Then
            '        context.Result = New ResponseMessageResult(context.Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, "Unexpected error occured. Error reference Code - " & errId, ex))
            '    Else
            '        context.Result = New ResponseMessageResult(context.Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, "Unexpected error occured. Error reference Code - " & errId))
            '    End If
            'End If
            Return Task.FromResult(True)
        End Function
    End Class
End Namespace