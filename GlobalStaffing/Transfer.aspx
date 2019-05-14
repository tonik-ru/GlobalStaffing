<%@ Page Title="Transfer" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Transfer.aspx.vb" Inherits="GlobalStaffing.Transfer" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script>
        function saveTransfer() {
            __doPostBack('', '');
        }
    </script>
    <h2><%: Title %></h2>
   
    <div id="divTransaction" runat="server" style="width:400px;">
        Schedule <asp:DropDownList ID="cboSchedule" runat="server" CssClass="form-control" AutoPostBack="True"></asp:DropDownList>
        <br />
        Profile <asp:DropDownList ID="cboProfile" runat="server" CssClass="form-control" AutoPostBack="True"></asp:DropDownList>
        <br />
        <hr />

        To Wallet <asp:TextBox ID="txtWallet" runat="server" CssClass="form-control" Enabled="False"></asp:TextBox> 
        <br />
        To Coin <asp:DropDownList ID="cboCoin" runat="server" CssClass="form-control" Enabled="False"></asp:DropDownList>
        <br />
        Amount <asp:TextBox ID="txtAmount" runat="server" CssClass="form-control" Enabled="False"></asp:TextBox> 
        <br />
        Type <asp:DropDownList ID="cboType" runat="server" CssClass="form-control" Enabled="False"></asp:DropDownList>
        <br />
        Note <asp:TextBox ID="txtNote" runat="server" CssClass="form-control"></asp:TextBox> 
        <br />
        <asp:Button ID="butSaveTransfer" runat="server" Text="Initiate Transfer" CssClass="btn btn-primary" />
    </div>
</asp:Content>
