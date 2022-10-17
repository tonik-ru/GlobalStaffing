Option Strict On
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Web.Http.Filters
Imports System.Web.Http.Results

Namespace Controller.Auth
    Public Class OpenAuthAttribute
        Inherits AuthAttributeBase
        Implements IAuthenticationFilter

        Public ReadOnly Property AllowMultiple As Boolean Implements IFilter.AllowMultiple
            Get
                Return False
            End Get
        End Property

        Public Async Function AuthenticateAsync(context As HttpAuthenticationContext, cancellationToken As CancellationToken) As Task Implements IAuthenticationFilter.AuthenticateAsync
            Dim methodName = DirectCast(context.ActionContext.ActionDescriptor, System.Web.Http.Controllers.ReflectedHttpActionDescriptor).ActionName

            If Web.HttpContext.Current Is Nothing Then
                context.ErrorResult = New ResponseMessageResult(context.Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request"))
                ProcessUnathorizedRequest(context.Request, eLevel.Bad, methodName)
                Return
            ElseIf CInt(Web.HttpContext.Current.Items("sessionExpire")) = 1 Then
                ProcessUnathorizedRequest(context.Request, eLevel.Suspicious, methodName)
                context.ErrorResult = New ResponseMessageResult(context.Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, "Session Expired"))
                Return
            End If

            Dim points As New List(Of String)
            Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
            Dim ActiveUser = SessionBasket.CurrentVisitor.User


            If SessionBasket.SystemState = Customer.eActiveStatus.Active OrElse (ActiveUser IsNot Nothing AndAlso ActiveUser.SuperUser) Then
                points.Add("system")
                points.Add("customer")
                points.Add("kycUser")
                points.Add("kycCustomer")

                If ActiveUser IsNot Nothing AndAlso ActiveUser.SuperUser Then
                    points.Add("superUser")
                End If
            End If

            Dim sessId As String = Web.HttpContext.Current.Request.Headers("sid")

            'temp code for old pages to work
            If String.IsNullOrEmpty(sessId) Then
                Dim sid = HttpContext.Current.Request.Cookies("sid")
                If sid IsNot Nothing Then
                    sessId = sid.Value
                End If
            End If

            If String.IsNullOrEmpty(sessId) Then
                sessId = Web.HttpContext.Current.Session.SessionID
                ProcessUnathorizedRequest(context.Request, eLevel.Suspicious, methodName)
            Else
                Try
                    Dim parts As String() = Split(Common.Decrypt(sessId), "~")
                    sessId = parts(1)
                    ProcessUnathorizedRequest(context.Request, eLevel.Good, methodName)
                Catch ex As Exception
                    sessId = Web.HttpContext.Current.Session.SessionID
                    ProcessUnathorizedRequest(context.Request, eLevel.Rogue, methodName)
                End Try
            End If
            context.Principal = New Security.Principal.GenericPrincipal(New Security.Principal.GenericIdentity(sessId), points.ToArray)
        End Function

        Public Function ChallengeAsync(context As HttpAuthenticationChallengeContext, cancellationToken As CancellationToken) As Task Implements IAuthenticationFilter.ChallengeAsync
            Return Task.FromResult(0)
        End Function
    End Class
End Namespace