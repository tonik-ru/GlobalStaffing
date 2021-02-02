Public Class SettingsSideMenu
    Inherits System.Web.UI.UserControl

    Public isMobile As Boolean = False

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

        Dim U As User = SessionBasket.CurrentVisitor.User
        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        If U IsNot Nothing AndAlso C IsNot Nothing Then
            lnkUsers.Visible = C.Permission?.AllowUsers OrElse U.SuperUser
            lnkBilling.Visible = C.Permission?.AllowTransfer OrElse U.SuperUser

            lnkCustomer.Visible = C.MasterUserID = U.ID OrElse U.SuperUser
            lnkNotify.Visible = True
            lnkGateway.Visible = C.MasterUserID = U.ID AndAlso (C.BusinessAccountType > 0 OrElse U.SuperUser)
        Else
            lnkUsers.Visible = False
            lnkBilling.Visible = False
            lnkCustomer.Visible = False
            lnkNotify.Visible = False
            lnkGateway.Visible = False
        End If

        Dim myBrowserCaps As System.Web.HttpBrowserCapabilities = Request.Browser
        isMobile = myBrowserCaps.IsMobileDevice And Request.UserAgent.ToLower.Contains("ipad") = False And Request.UserAgent.ToLower.Contains("mobile") = True

        Dim pageName As String = Page.GetType.BaseType.Name
        Select Case pageName
            Case "Users", "Billing"
                lnkCustomer.HRef = "javascript:void(redirectStorage('/settings', 'switchTabsClick', 'cus'))"
                lnkSecurity.HRef = "javascript:void(redirectStorage('/settings', 'switchTabsClick', 'security'))"
                lnkNotify.HRef = "javascript:void(redirectStorage('/settings', 'switchTabsClick', 'notify'))"
                lnkAccounting.HRef = "javascript:void(redirectStorage('/settings', 'switchTabsClick', 'accounting'))"
                lnkGateway.HRef = "javascript:void(redirectStorage('/settings', 'switchTabsClick', 'gateway'))"
        End Select

        If pageName = "Users" Then
            lnkUsers.HRef = "javascript:void(0)"
            lnkUsers.Attributes("class") &= " active"
        ElseIf pageName = "Billing" Then
            lnkBilling.HRef = "javascript:void(0)"
            lnkBilling.Attributes("class") &= " active"
        End If
    End Sub

End Class