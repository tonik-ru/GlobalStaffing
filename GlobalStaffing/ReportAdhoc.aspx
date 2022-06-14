<%@ Page Title="Report" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="ReportAdhoc.aspx.vb" Inherits="GlobalStaffing.ReportAdhoc" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="container page_main clearfix">
        <div class="content_title m2 wMod">
            <h2><%: Title %></h2>
        </div>
        <div Class="textcontainer_regular borderRadius shadow-normal">
            <div style="margin-bottom:15px;">
            <asp:DropDownList ID="cboReport" runat="server" AutoPostBack="True">
                <asp:ListItem Value="0">Choose Report</asp:ListItem>
                <asp:ListItem Value="1">Ledger vs Blockchain</asp:ListItem>
                <asp:ListItem Value="2">Gas Station Balance</asp:ListItem>
                <asp:ListItem Value="3">NFT Distribution</asp:ListItem>
                <asp:ListItem Value="4">Running Totals</asp:ListItem>
            </asp:DropDownList>
            </div>

            <asp:MultiView ID="mvReport" runat="server">
                <asp:View ID="vSplash" runat="server">
                    <p>Choose report above</p>
                </asp:View>
                <asp:View ID="vLedgerBlockchain" runat="server">
                </asp:View>
                <asp:View ID="vGasStation" runat="server">
                </asp:View>
                <asp:View ID="vNFTDistribution" runat="server">
                </asp:View>
                <asp:View ID="vRunningTotals" runat="server">
                </asp:View>
            </asp:MultiView>

            <asp:PlaceHolder ID="phResult" runat="server"></asp:PlaceHolder>
        </div>
    </div>

</asp:Content>
