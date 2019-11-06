Imports System.Web.Routing
Imports Microsoft.AspNet.FriendlyUrls
Imports System.Web.Http

Public Module RouteConfig
    Sub RegisterRoutes(ByVal routes As RouteCollection)
        Dim settings As FriendlyUrlSettings = New FriendlyUrlSettings() With {
            .AutoRedirectMode = RedirectMode.Permanent
        }
        routes.EnableFriendlyUrls(settings)


        routes.MapPageRoute("InvoiceAddress", "Addresses/{type}", "~/Address.aspx", False)
        routes.MapPageRoute("", "Profile/{type}", "~/Profiles.aspx", False)


        routes.MapHttpRoute("ControllerOnly", "api/{controller}")
        routes.MapHttpRoute("MyAPI", "api/{controller}/{id}", Nothing, New With {.id = "^\d+$"})
        routes.MapHttpRoute("ControllerAndAction", "api/{controller}/{action}")

    End Sub
End Module
