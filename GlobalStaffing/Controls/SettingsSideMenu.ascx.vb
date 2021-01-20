Public Class SettingsSideMenu
    Inherits System.Web.UI.UserControl

    Public isMobile As Boolean = False

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

        Dim U As User = SessionBasket.CurrentVisitor.User
        If U IsNot Nothing AndAlso SessionBasket.CurrentVisitor.ActiveCustomer IsNot Nothing Then
            lnkUsers.Visible = SessionBasket.CurrentVisitor?.ActiveCustomer?.Permission?.AllowUsers OrElse SessionBasket.CurrentVisitor?.User?.SuperUser
            lnkBilling.Visible = SessionBasket.CurrentVisitor?.ActiveCustomer?.Permission?.AllowTransfer OrElse SessionBasket.CurrentVisitor?.User?.SuperUser

            lnkCustomer.Visible = SessionBasket.CurrentVisitor.ActiveCustomer?.MasterUserID = U.ID OrElse U.SuperUser
            lnkNotify.Visible = True
            lnkGateway.Visible = SessionBasket.CurrentVisitor.ActiveCustomer.BusinessAccountType > 0 OrElse SessionBasket.CurrentVisitor?.User?.SuperUser
        Else
            lnkUsers.Visible = False
            lnkBilling.Visible = False
            lnkCustomer.Visible = False
            lnkNotify.Visible = False
            lnkGateway.Visible = False
        End If

        Dim myBrowserCaps As System.Web.HttpBrowserCapabilities = Request.Browser
        isMobile = myBrowserCaps.IsMobileDevice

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