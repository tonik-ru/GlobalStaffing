<%@ Page Title="Wallets" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Wallets.aspx.vb" Inherits="GlobalStaffing.Wallets" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
        <div class="title-withbtn">
            <h2><%: Title %></h2>
            <a href="javascript:void(0)" id="butAddNew" onclick="gridEditRow(this, -1, 0, 980);" data-title="Add Wallet" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Add Wallet</a>
        </div>

        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>       
</asp:Content>
