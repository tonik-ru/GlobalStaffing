Option Strict On
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Web.Http.Filters
Imports System.Web.Http.Results

Namespace Controller.Auth
    Public Class SessionAuthAttribute
        Inherits Attribute
        Implements IAuthenticationFilter

        Public ReadOnly Property AllowMultiple As Boolean Implements IFilter.AllowMultiple
            Get
                Return False
            End Get
        End Property

        Public Async Function AuthenticateAsync(context As HttpAuthenticationContext, cancellationToken As CancellationToken) As Task Implements IAuthenticationFilter.AuthenticateAsync
            If Web.HttpContext.Current Is Nothing Then
                context.ErrorResult = New ResponseMessageResult(context.Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request"))
                Return
            ElseIf CInt(Web.HttpContext.Current.Items("sessionExpire")) = 1 Then
                context.ErrorResult = New ResponseMessageResult(context.Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, "Session Expired"))
                Return
            ElseIf SessionBasket.CurrentVisitor.IsLoggedIn = False Then
                context.ErrorResult = New ResponseMessageResult(context.Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, "Session Expired"))
                Dim C_lauc = HttpContext.Current.Request.Cookies("lauc")
                Dim C_lld = HttpContext.Current.Request.Cookies("lld")
                SessionBasket.Visitor.RecordLogoff(C_lauc?.Value, C_lld?.Value)
                Return
            End If

            Dim statusResponse As HttpResponseMessage = Nothing
            If siteCommon.CustomerStatusCheck(context.Request, False, SessionBasket.CurrentVisitor.ActiveCustomer, statusResponse) = False Then
                context.ErrorResult = New ResponseMessageResult(statusResponse)
                Return
            End If

            Dim sessId = Web.HttpContext.Current.Session.SessionID
            context.Principal = New Security.Principal.GenericPrincipal(New Security.Principal.GenericIdentity(sessId), New String() {})
        End Function

        Public Function ChallengeAsync(context As HttpAuthenticationChallengeContext, cancellationToken As CancellationToken) As Task Implements IAuthenticationFilter.ChallengeAsync
            Return Task.FromResult(0)
        End Function
    End Class
End Namespace