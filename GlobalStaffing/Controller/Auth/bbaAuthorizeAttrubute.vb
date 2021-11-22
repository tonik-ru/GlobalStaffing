Imports System.Net.Http
Imports System.Web.Http
Imports System.Web.Http.Controllers

Namespace Controller.Auth
    Public Class bbaAuthorizeAttrubute
        Inherits AuthorizeAttribute

        Private errText As String = ""
        Protected Overrides Function IsAuthorized(actionContext As HttpActionContext) As Boolean
            'Dim currentIdentity = actionContext.RequestContext.Principal.Identity
            Dim p = actionContext.RequestContext.Principal

            Dim methodName = DirectCast(actionContext.ActionDescriptor, System.Web.Http.Controllers.ReflectedHttpActionDescriptor).ActionName
            Select Case methodName.ToLower
                Case "gettransactions", "getaccounts"
                    'allow readonly
                    If (p.IsInRole("customer") OrElse p.IsInRole("viewCustomer")) AndAlso p.IsInRole("kycCustomer") Then
                        Return True
                    End If
                Case "savekyc"
                    'bypass kyc
                    If p.IsInRole("customer") Then
                        Return True
                    End If
                Case Else
                    'strict access
                    If p.IsInRole("customer") AndAlso p.IsInRole("kycCustomer") Then
                        Return True
                    End If
            End Select


            If p.IsInRole("system") = False Then
                errText = "System is offline"
            ElseIf p.IsInRole("customer") = False AndAlso p.IsInRole("viewCustomer") = False Then
                errText = "Account is locked"
            ElseIf p.IsInRole("kycUser") = False Then
                errText = "KYC Block"
            ElseIf p.IsInRole("kycCustomer") = False Then
                errText = "Account KYC Block"
            Else
                errText = "unauthorized route"
            End If
            Return False

        End Function


        Protected Overrides Sub HandleUnauthorizedRequest(actionContext As HttpActionContext)
            Dim methodName = DirectCast(actionContext.ActionDescriptor, System.Web.Http.Controllers.ReflectedHttpActionDescriptor).ActionName
            actionContext.Response = actionContext.Request.CreateErrorResponse(Net.HttpStatusCode.Forbidden, errText)
        End Sub

    End Class
End Namespace