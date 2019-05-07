<%@ Page Title="Transfer" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Transfer.aspx.vb" Inherits="GlobalStaffing.Transfer" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <h2><%: Title %></h2>
   
    <div id="divTransaction" runat="server" style="width:400px;">
        Schedule <asp:DropDownList ID="cboSchedule" runat="server"></asp:DropDownList>
        <br />
        Profile <asp:DropDownList ID="cboProfile" runat="server"></asp:DropDownList>
        <br />
        <hr />

        To Wallet <asp:TextBox ID="txtWallet" runat="server"></asp:TextBox> 
        <br />
        To Coin <asp:DropDownList ID="cboCoin" runat="server"></asp:DropDownList>
        <br />
        Amount <asp:TextBox ID="txtAmount" runat="server"></asp:TextBox> 
        <br />
        Type <asp:DropDownList ID="cboType" runat="server"></asp:DropDownList>
        <br />
        Note <asp:TextBox ID="txtNote" runat="server"></asp:TextBox> 
    </div>
</asp:Content>
