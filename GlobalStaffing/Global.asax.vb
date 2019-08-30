Imports System.Net.Security
Imports System.Web.Optimization

Public Class Global_asax
    Inherits HttpApplication

    Sub Application_Start(sender As Object, e As EventArgs)
        ' Fires when the application is started
        RouteConfig.RegisterRoutes(RouteTable.Routes)
        BundleConfig.RegisterBundles(BundleTable.Bundles)

        Dim f = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors) As Boolean
                    Return True
                End Function

        Net.ServicePointManager.ServerCertificateValidationCallback = f
    End Sub

    Private Sub Global_asax_BeginRequest(sender As Object, e As EventArgs) Handles Me.BeginRequest
        If Request.IsSecureConnection = False Then
            Response.Redirect(Request.Url.ToString.Replace("http:/", "https:/"), True)
        End If
        Threading.Thread.CurrentThread.CurrentUICulture = New Globalization.CultureInfo("en-US")
    End Sub

    Private Sub Global_asax_AcquireRequestState(sender As Object, e As EventArgs) Handles Me.AcquireRequestState
        Dim Context As Web.HttpContext = Web.HttpContext.Current
        If Context.Session IsNot Nothing Then
            Context.Session.Item("hit") = Now

            Select Case Request.Url.AbsolutePath
                Case "/Transfer", "/Profiles", "/Recipient", "/Schedule", "/Transactions", "/Users", "/Deposits", "/Settings", "/Exchanges", "/Proxies"

                    If SessionBasket.CurrentVisitor.IsLoggedIn = False Then
                        If Request.Params("action") <> "" Then
                            Web.HttpContext.Current.Items("sessionExpire") = 1
                        Else
                            SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                            Response.Redirect("~/Login", True)
                        End If
                        Exit Sub
                    ElseIf SessionBasket.CurrentVisitor.User.ResetPassRequired Then
                        If Request.Params("action") <> "" Then
                            Web.HttpContext.Current.Items("sessionExpire") = 1
                        Else
                            SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                            Response.Redirect("~/Login?passreset=1", True)
                        End If
                        Exit Sub
                    ElseIf SessionBasket.CurrentVisitor.DeviceAuthorized = False Then
                        SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                        Response.Redirect("~/Login?authonticate=1", True)
                        Exit Sub
                    End If

                    Dim U As UserPermission = SessionBasket.CurrentVisitor.ActiveCustomer.Permission

                    If SessionBasket.CurrentVisitor.User.SuperUser = False AndAlso U.AllowProfiles = False Then
                        Select Case Request.Url.AbsolutePath
                            Case "/Profiles"
                                If Request.Params("action") <> "" Then
                                    Web.HttpContext.Current.Items("sessionExpire") = 1
                                Else
                                    SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                                    Response.Redirect("~/Login?permission=0", True)
                                End If
                                Exit Sub
                        End Select
                    End If

                    If SessionBasket.CurrentVisitor.User.SuperUser = False AndAlso U.AllowRecipient = False Then
                        Select Case Request.Url.AbsolutePath
                            Case "/Recipient"
                                If Request.Params("action") <> "" Then
                                    Web.HttpContext.Current.Items("sessionExpire") = 1
                                Else
                                    SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                                    Response.Redirect("~/Login?permission=0", True)
                                End If
                                Exit Sub
                        End Select
                    End If

                    If SessionBasket.CurrentVisitor.User.SuperUser = False AndAlso U.AllowTransfer = False Then
                        Select Case Request.Url.AbsolutePath
                            Case "/Transfer", "/Schedule", "/Deposits"
                                If Request.Params("action") <> "" Then
                                    Web.HttpContext.Current.Items("sessionExpire") = 1
                                Else
                                    SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                                    Response.Redirect("~/Login?permission=0", True)
                                End If
                                Exit Sub
                        End Select
                    End If

                    If SessionBasket.CurrentVisitor.User.SuperUser = False AndAlso U.AllowUsers = False Then
                        Select Case Request.Url.AbsolutePath
                            Case "/Users"
                                If Request.Params("action") <> "" Then
                                    Web.HttpContext.Current.Items("sessionExpire") = 1
                                Else
                                    SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                                    Response.Redirect("~/Login?permission=0", True)
                                End If
                                Exit Sub
                        End Select
                    End If

                    If SessionBasket.CurrentVisitor.User.SuperUser = False AndAlso U.AllowInvoices = False AndAlso U.AllowInternalInvoices = False Then
                        Select Case Request.Url.AbsolutePath
                            Case "/Transactions"
                                If Request.Params("action") <> "" Then
                                    Web.HttpContext.Current.Items("sessionExpire") = 1
                                Else
                                    SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                                    Response.Redirect("~/Login?permission=0", True)
                                End If
                                Exit Sub
                        End Select
                    End If

                    If SessionBasket.CurrentVisitor.User.SuperUser = False Then
                        Select Case Request.Url.AbsolutePath
                            Case "/Exchanges", "/Proxies"
                                If Request.Params("action") <> "" Then
                                    Web.HttpContext.Current.Items("sessionExpire") = 1
                                Else
                                    SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                                    Response.Redirect("~/Login?permission=0", True)
                                End If
                                Exit Sub
                        End Select
                    End If

                    SessionBasket.WaitingURL = ""
                Case Else
                    If Request.Url.AbsolutePath <> "/Login" Then
                        SessionBasket.WaitingURL = ""
                    End If
            End Select
        End If
    End Sub

    Private Sub Global_asax_EndRequest(sender As Object, e As EventArgs) Handles Me.EndRequest

    End Sub
End Class