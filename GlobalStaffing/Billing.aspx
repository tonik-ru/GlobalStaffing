<%@ Page Title="Billing" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Billing.aspx.vb" Inherits="GlobalStaffing.Billing" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="page_top_wTabs">
        <div class="container">
            <div class="content_title wMod">
                <h2><%: Title %></h2>
            </div>
            <div class="switch_tabs">
                <a class="switch_tab" data-id="cus" id="lnkCustomer" runat="server">Customer Information</a>
                <a class="switch_tab" id="A1" href="/Users">User Permissions</a>
                <a class="switch_tab" data-id="security">Security</a>
                <a class="switch_tab" data-id="notify" id="lnkNotify" runat="server">Notifications</a>
                <a class="switch_tab active" id="A2" href="/Billing">Billing</a>
                <a class="switch_tab" data-id="qb">QuickBooks</a>
            </div>
        </div>
    </div>

     <div class="container page_main clearfix">
        <div class="switch_tabs_component">
            <div class="switch_tabs_content">
                <div id="sw_ab" class="switch_tab_box active">
                    <div Class="grid_regular borderRadius shadow-normal">
                        Current Fee Account Balance <asp:Label ID="lblCurrentBalance" runat="server"></asp:Label>
                    </div>

                    <div Class="grid_regular borderRadius shadow-normal">
                        Autho Replenish
                        <asp:DropDownList ID="cboAutoReplenish" ClientIDMode="Static" runat="server">
                            <asp:ListItem Value="0">Off</asp:ListItem>
                            <asp:ListItem Value="5">$5.00</asp:ListItem>
                            <asp:ListItem Value="10">$10.00</asp:ListItem>
                            <asp:ListItem Value="20">$20.00</asp:ListItem>
                            <asp:ListItem Value="50">$50.00</asp:ListItem>
                            <asp:ListItem Value="100">$100.00</asp:ListItem>
                        </asp:DropDownList>
                    </div>

                    <div Class="grid_regular borderRadius shadow-normal">
                        Transaction History
                        <asp:PlaceHolder ID="phTransactions" runat="server"></asp:PlaceHolder>   
                    </div>

                    <div Class="grid_regular borderRadius shadow-normal">
                        Fees
                        <asp:PlaceHolder ID="phFees" runat="server"></asp:PlaceHolder>   
                    </div>

                </div>
            </div>
        </div>
    </div>
</asp:Content>
