Imports System.Web.Routing
Imports Microsoft.AspNet.FriendlyUrls
Imports System.Web.Http
Imports System.Web.Http.WebHost
Imports System.Web.Mvc

Public Module RouteConfig
    Sub RegisterRoutes(ByVal routes As RouteCollection)
        Dim settings As FriendlyUrlSettings = New FriendlyUrlSettings() With {
            .AutoRedirectMode = RedirectMode.Permanent
        }
        routes.EnableFriendlyUrls(settings, New Microsoft.AspNet.FriendlyUrls.Resolvers.IFriendlyUrlResolver() {New MyWebFormsFriendlyUrlResolver()})


        routes.MapPageRoute("InvoiceAddress", "Addresses/{type}", "~/Address.aspx", False)
        routes.MapPageRoute("", "Profile/{type}", "~/Profiles.aspx", False)
        routes.MapPageRoute("", "Pay/{type}", "~/Transfer.aspx", False)
        routes.MapPageRoute("", "Verify/{type}", "~/accountVerification.aspx", False)

        Dim r As Route

        r = routes.MapHttpRoute("ControllerOnly", "api/{controller}")
        r.RouteHandler = New MyHttpControllerRouteHandler()
        r = routes.MapHttpRoute("MyAPI", "api/{controller}/{id}", Nothing, New With {.id = "^\d+$"})
        r.RouteHandler = New MyHttpControllerRouteHandler()
        r = routes.MapHttpRoute("ControllerAndAction", "api/{controller}/{action}")
        r.RouteHandler = New MyHttpControllerRouteHandler()

        routes.MapRoute(name:="SMS", url:="messages/{controller}/{action}")
    End Sub

    Public Class MyHttpControllerHandler
        Inherits HttpControllerHandler
        Implements IRequiresSessionState

        Public Sub New()
            MyBase.New(Nothing)
        End Sub
        Public Sub New(routeData As RouteData)
            MyBase.New(routeData)
        End Sub
    End Class
    Public Class MyHttpControllerRouteHandler
        Inherits HttpControllerRouteHandler

        Protected Overrides Function GetHttpHandler(requestContext As RequestContext) As IHttpHandler
            Return New MyHttpControllerHandler(requestContext.RouteData)
        End Function
    End Class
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

