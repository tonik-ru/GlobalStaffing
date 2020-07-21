<%@ Control Language="vb" AutoEventWireup="false" CodeBehind="SettingsSideMenu.ascx.vb" Inherits="GlobalStaffing.SettingsSideMenu" %>

<div class="Settings_sideMenu">
    <div class="switch_tabs w100 side">
        <a class="switch_tab h-primary" id="lnkCustomer" data-id="cus" runat="server">Customer Information</a>
        <a class="switch_tab h-primary" id="lnkSecurity" data-id="security" runat="server">Security</a>
        <a class="switch_tab h-primary" id="lnkUsers" href="/Users" runat="server">Users</a>
        <a class="switch_tab h-primary" id="lnkNotify" data-id="notify" runat="server">Notifications</a>
        <a class="switch_tab h-primary" id="lnkBilling" href="/Billing" runat="server" data-id="billing">Billing</a>
        <a class="switch_tab h-primary" id="lnkAccounting" data-id="accounting" runat="server">Accounting</a>
        <a class="switch_tab h-primary" id="lnkKYC" runat="server" href="/Verify/Personal">Account Verification</a>
    </div>
</div>

