<%@ Control Language="vb" AutoEventWireup="false" CodeBehind="SettingsSideMenu.ascx.vb" Inherits="GlobalStaffing.SettingsSideMenu" %>

<div class="Settings_sideMenu mdf mw100">
    <div class="switch_tabs w100 side">
        <a class="switch_tab h-primary" id="lnkSecurity" data-id="security" runat="server">Security</a>
        <a class="switch_tab h-primary" id="lnkCustomer" data-id="cus" runat="server">Customer Information</a>
        <a class="switch_tab h-primary" id="lnkUsers" href="/Users" runat="server">Users</a>
        <a class="switch_tab h-primary" id="lnkNotify" data-id="notify" runat="server">Notifications</a>
        <a class="switch_tab h-primary" id="lnkBilling" href="/Billing" runat="server" data-id="billing">Billing</a>
        <a class="switch_tab h-primary" id="lnkAccounting" data-id="accounting" runat="server">Accounting</a>
        <a class="switch_tab h-primary" id="lnkKYC" runat="server" href="/Verify/Personal">Account Verification</a>
    </div>

    <%If isMobile AndAlso lnkUsers.Attributes("class").Contains("active") Then %>
    <a href="javascript:void(0)" onclick="execute(event)" data-f="gridEditRow" data-p="this, -1, 0, 600,inviteComplete(), New Invitation"  data-title="Invite User" class="btn btn-primary btn-glow mob_pg_mainActBtn"><svg class="icon-add-plus"><use xlink:href="/Content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn">Invite User</span></a>
    <% End If %>

</div>

