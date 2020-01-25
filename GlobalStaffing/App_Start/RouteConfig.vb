Imports System.Web.Routing
Imports Microsoft.AspNet.FriendlyUrls
Imports System.Web.Http

Public Module RouteConfig
    Sub RegisterRoutes(ByVal routes As RouteCollection)
        Dim settings As FriendlyUrlSettings = New FriendlyUrlSettings() With {
            .AutoRedirectMode = RedirectMode.Permanent
        }
        routes.EnableFriendlyUrls(settings, New Microsoft.AspNet.FriendlyUrls.Resolvers.IFriendlyUrlResolver() {New MyWebFormsFriendlyUrlResolver()})


        routes.MapPageRoute("InvoiceAddress", "Addresses/{type}", "~/Address.aspx", False)
        routes.MapPageRoute("", "Profile/{type}", "~/Profiles.aspx", False)
        routes.MapPageRoute("", "Pay/{type}", "~/Transfer.aspx", False)


        routes.MapHttpRoute("ControllerOnly", "api/{controller}")
        routes.MapHttpRoute("MyAPI", "api/{controller}/{id}", Nothing, New With {.id = "^\d+$"})
        routes.MapHttpRoute("ControllerAndAction", "api/{controller}/{action}")

    End Sub
End Module

Public Class MyWebFormsFriendlyUrlResolver
    Inherits Microsoft.AspNet.FriendlyUrls.Resolvers.WebFormsFriendlyUrlResolver

    ''' <summary>
    ''' Disable ".Mobile.Master" master pages.
    ''' </summary>
    Protected Overrides Function TrySetMobileMasterPage(httpContext As HttpContextBase, page As UI.Page, mobileSuffix As String) As Boolean
        If mobileSuffix = "Mobile" Then
            Return False
        Else
            Return MyBase.TrySetMobileMasterPage(httpContext, page, mobileSuffix)
        End If
    End Function
End Class