Option Strict On
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Web.Http.Filters
Imports System.Web.Http.Results

Namespace Controller.Auth
    Public Class SessionAuthAttribute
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
                ProcessUnathorizedRequest(context, eLevel.Suspicious, methodName)
                Return
            ElseIf CInt(Web.HttpContext.Current.Items("sessionExpire")) = 1 Then
                context.ErrorResult = New ResponseMessageResult(context.Request.CreateErrorResponse(Net.HttpStatusCode.Unauthorized, "Session Expired"))
                ProcessUnathorizedRequest(context, eLevel.Suspicious, methodName)
                Return
            ElseIf SessionBasket.CurrentVisitor.IsLoggedIn = False Then
                context.ErrorResult = New ResponseMessageResult(context.Request.CreateErrorResponse(Net.HttpStatusCode.Unauthorized, "Session Expired"))
                Dim C_lauc = HttpContext.Current.Request.Cookies("lauc")
                Dim C_lld = HttpContext.Current.Request.Cookies("lld")
                SessionBasket.Visitor.RecordLogoff(C_lauc?.Value, C_lld?.Value)
                ProcessUnathorizedRequest(context, eLevel.Suspicious, methodName)
                Return
            End If

            Dim points As New List(Of String)
            Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
            Dim ActiveUser = SessionBasket.CurrentVisitor.User

            If SessionBasket.SystemState = Customer.eActiveStatus.Active OrElse ActiveUser.SuperUser Then
                points.Add("system")

                If ActiveCustomer IsNot Nothing AndAlso (ActiveCustomer.ActiveStatus = Customer.eActiveStatus.Active OrElse ActiveUser.SuperUser) Then
                    points.Add("customer")
                ElseIf ActiveCustomer IsNot Nothing AndAlso (ActiveCustomer.ActiveStatus = Customer.eActiveStatus.ViewOnly OrElse ActiveUser.SuperUser) Then
                    points.Add("viewCustomer")
                End If

                If ActiveCustomer IsNot Nothing Then
                    If ActiveUser.SuperUser OrElse ActiveUser.ID = ActiveCustomer.MasterUserID OrElse ActiveCustomer.Permission.AllowDepositSchedule Then points.Add("AllowDepositSchedule")
                    If ActiveUser.SuperUser OrElse ActiveUser.ID = ActiveCustomer.MasterUserID OrElse ActiveCustomer.Permission.AllowInternalInvoices Then points.Add("AllowInternalInvoices")
                    If ActiveUser.SuperUser OrElse ActiveUser.ID = ActiveCustomer.MasterUserID OrElse ActiveCustomer.Permission.AllowInvoices Then points.Add("AllowInvoices")
                    If ActiveUser.SuperUser OrElse ActiveUser.ID = ActiveCustomer.MasterUserID OrElse ActiveCustomer.Permission.AllowProfiles Then points.Add("AllowProfiles")
                    If ActiveUser.SuperUser OrElse ActiveUser.ID = ActiveCustomer.MasterUserID OrElse ActiveCustomer.Permission.AllowRecipient Then points.Add("AllowRecipient")
                    If ActiveUser.SuperUser OrElse ActiveUser.ID = ActiveCustomer.MasterUserID OrElse ActiveCustomer.Permission.AllowTransfer Then points.Add("AllowTransfer")
                    If ActiveUser.SuperUser OrElse ActiveUser.ID = ActiveCustomer.MasterUserID OrElse ActiveCustomer.Permission.AllowUsers Then points.Add("AllowUsers")
                    If ActiveUser.SuperUser OrElse ActiveUser.ID = ActiveCustomer.MasterUserID OrElse ActiveCustomer.Permission.AllowNftAssets Then points.Add("AllowNftAssets")
                    If ActiveUser.SuperUser OrElse ActiveUser.ID = ActiveCustomer.MasterUserID OrElse ActiveCustomer.Permission.AllowNftAssetsEdit Then points.Add("AllowNftAssetsEdit")
                    If ActiveUser.SuperUser OrElse ActiveUser.ID = ActiveCustomer.MasterUserID OrElse ActiveCustomer.Permission.AllowReports Then points.Add("AllowReports")
                    If ActiveUser.SuperUser OrElse ActiveUser.ID = ActiveCustomer.MasterUserID OrElse ActiveCustomer.Permission.AllowAccounts Then points.Add("AllowAccounts")
                    If ActiveUser.SuperUser OrElse ActiveUser.ID = ActiveCustomer.MasterUserID OrElse ActiveCustomer.Permission.AllowTransferRules Then points.Add("AllowTransferRules")

                    If ActiveCustomer.IsMasterCustomer Then
                        points.Add("master")

                        If ActiveUser.SuperUser OrElse ActiveCustomer.Permission.AllowMasterKYC Then points.Add("AllowMasterKYC")
                        If ActiveUser.SuperUser OrElse ActiveCustomer.Permission.AllowMasterUsers Then points.Add("AllowMasterUsers")
                        If ActiveUser.SuperUser OrElse ActiveCustomer.Permission.AllowMasterTransactions Then points.Add("AllowMasterTransactions")
                    End If

                    If ActiveUser.SuperUser OrElse ActiveUser.ID = ActiveCustomer.MasterUserID Then
                        points.Add("owner")
                    End If
                End If
            End If
            If ActiveUser.KYCBlockLevel = 0 Then
                points.Add("kycUser")

                If ActiveCustomer.kycBlockLevel = 0 AndAlso ActiveCustomer.KYCMasterUserBlock = 0 Then
                    points.Add("kycCustomer")
                End If

                If ActiveUser.SuperUser Then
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
                ProcessUnathorizedRequest(context, eLevel.Rogue, methodName)
            Else
                Try
                    Dim parts As String() = Split(Common.Decrypt(sessId), "~")
                    ProcessUnathorizedRequest(context, eLevel.Good, methodName)
                    If CDate(parts(0)) < Now Then
                        context.ErrorResult = New ResponseMessageResult(context.Request.CreateErrorResponse(Net.HttpStatusCode.Unauthorized, "Token Expired"))
                        Return
                    End If
                    sessId = parts(1)
                Catch ex As Exception
                    context.ErrorResult = New ResponseMessageResult(context.Request.CreateErrorResponse(Net.HttpStatusCode.Unauthorized, "Bad Header"))
                    ProcessUnathorizedRequest(context, eLevel.Rogue, methodName)
                    Return
                End Try
            End If
            context.Principal = New Security.Principal.GenericPrincipal(New Security.Principal.GenericIdentity(sessId), points.ToArray)
        End Function

        Public Function ChallengeAsync(context As HttpAuthenticationChallengeContext, cancellationToken As CancellationToken) As Task Implements IAuthenticationFilter.ChallengeAsync
            Return Task.FromResult(0)
        End Function
    End Class
End Namespace