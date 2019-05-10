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
                    'TODO: extra vaidation based on user permissions
                    If SessionBasket.CurrentVisitor.IsLoggedIn = False Then
                        SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                        Response.Redirect("~/Login", True)
                        Exit Sub
                    ElseIf SessionBasket.CurrentVisitor.DeviceAuthorized = False Then
                        SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                        Response.Redirect("~/Login?authonticate=1", True)
                        Exit Sub
                    End If
                Case Else
                    SessionBasket.WaitingURL = ""
            End Select
        End If
    End Sub
End Class