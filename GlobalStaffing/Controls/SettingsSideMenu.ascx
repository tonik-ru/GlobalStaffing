<%@ Control Language="vb" AutoEventWireup="false" CodeBehind="SettingsSideMenu.ascx.vb" Inherits="GlobalStaffing.SettingsSideMenu" %>

<div class="Settings_sideMenu mdf mw100">
    <div class="switch_tabs side">
        <span class="switch_tab_s_title">User Settings</span>
        <a class="switch_tab h-primary" id="lnkSecurity" data-id="security" runat="server"><svg class="icon-shield svg-20 mr-1"><use xlink:href="/Content/icons/icons.svg#icon-shield"></use></svg>Security</a>
        <a class="switch_tab h-primary" id="lnkCustomer" data-id="cus" runat="server"><svg class="icon-customer svg-22 mr-1"><use xlink:href="/Content/icons/icons.svg#icon-customer"></use></svg>Customer Information</a>
        <a class="switch_tab h-primary" id="lnkUsers" href="/Users" runat="server"><svg class="icon-payees svg-18 mr-1"><use xlink:href="/Content/icons/icons.svg#icon-payees"></use></svg>Users</a>
        <a class="switch_tab h-primary" id="lnkNotify" data-id="notify" runat="server"><svg class="icon-commenting-o svg-20 mr-1"><use xlink:href="/Content/icons/icons.svg#icon-commenting-o"></use></svg>Notifications</a>
        <span class="switch_tab_s_title">Account Settings</span>
        <a class="switch_tab h-primary" id="lnkBilling" href="/Billing" runat="server" data-id="billing"><svg class="icon-invest svg-18 mr-1"><use xlink:href="/Content/icons/icons.svg#icon-invest"></use></svg>Billing</a>
        <a class="switch_tab h-primary" id="lnkAccounting" data-id="accounting" runat="server"><svg class="icon-table svg-20 mr-1"><use xlink:href="/Content/icons/icons.svg#icon-table"></use></svg>QuickBooks</a>
        <a class="switch_tab h-primary" id="lnkGateway" data-id="gateway" runat="server"><svg class="icon-sce-cart2 svg-20 mr-1""><use xlink:href="/Content/icons/icons.svg#icon-sce-cart2"></use></svg>Processing Gateway</a>
        <a class="switch_tab h-primary" id="lnkKYC" runat="server" href="/Verify/Personal"><svg class="icon-check svg-20 mr-1"><use xlink:href="/Content/icons/icons.svg#icon-check"></use></svg>Account Verification</a>
    </div>

    <%--<%If isMobile AndAlso lnkUsers.Attributes("class").Contains("active") Then %>
    <a href="javascript:void(0)" onclick="execute(event)" data-f="gridEditRow" data-p="this, -1, 0, 600,inviteComplete(), New Invitation"  data-title="Invite User" class="btn btn-primary btn-glow mob_pg_mainActBtn"><svg class="icon-add-plus"><use xlink:href="/Content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn">Invite User</span></a>
    <% End If %>--%>

</div>

