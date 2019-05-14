Imports System.Web.Optimization

Public Class Global_asax
    Inherits HttpApplication

    Sub Application_Start(sender As Object, e As EventArgs)
        ' Fires when the application is started
        RouteConfig.RegisterRoutes(RouteTable.Routes)
        BundleConfig.RegisterBundles(BundleTable.Bundles)
    End Sub

    Private Sub Global_asax_BeginRequest(sender As Object, e As EventArgs) Handles Me.BeginRequest

    End Sub

    Private Sub Global_asax_AcquireRequestState(sender As Object, e As EventArgs) Handles Me.AcquireRequestState
        Dim Context As Web.HttpContext = Web.HttpContext.Current
        If Context.Session IsNot Nothing Then
            Context.Session.Item("hit") = Now

            Select Case Request.Url.AbsolutePath
                Case "/Profiles", "/Transfer", "/Users", "/Addresses/Profile", "/Addresses/Invoice", "/Schedule", "/Transactions"

                    If SessionBasket.CurrentVisitor.IsLoggedIn = False Then
                        SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                        Response.Redirect("~/Login", True)
                        Exit Sub
                    ElseIf SessionBasket.CurrentVisitor.DeviceAuthorized = False Then
                        SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                        Response.Redirect("~/Login?authonticate=1", True)
                        Exit Sub
                    End If

                    Dim U As User = SessionBasket.CurrentVisitor.Customer.User
                    Dim permssions As Integer = 0
                    If U.SuperUser = False AndAlso U.AllowInvoices = False Then
                        Select Case Request.Url.AbsolutePath
                            Case "/Addresses/Invoice", "/Transactions"
                                Response.Redirect("~/", True)
                        End Select
                    Else
                        permssions += 1
                    End If
                    If U.SuperUser = False AndAlso U.AllowProfiles = False Then
                        Select Case Request.Url.AbsolutePath
                            Case "/Profiles", "/Addresses/Profile"
                                Response.Redirect("~/", True)
                        End Select
                    Else
                        permssions += 1
                    End If
                    If U.SuperUser = False AndAlso U.AllowTransfer = False Then
                        Select Case Request.Url.AbsolutePath
                            Case "/Transfer", "/Schedule"
                                Response.Redirect("~/", True)
                        End Select
                    Else
                        permssions += 1
                    End If
                    If permssions < 3 Then
                        Select Case Request.Url.AbsolutePath
                            Case "/Users"
                                Response.Redirect("~/", True)
                        End Select
                    End If

                Case Else
                    SessionBasket.WaitingURL = ""
            End Select
        End If
    End Sub
End Class