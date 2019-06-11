<%@ Page Title="Recipients" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Recipient.aspx.vb" Inherits="GlobalStaffing.Recipient" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script>
        function saveTransfer() {
            __doPostBack('', '');
        }
    </script>


    <div Class="grid_regular borderRadius shadow-normal">
        <h2><%: Title %></h2>

        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        

        <a href="javascript:void(0)" onclick="gridEditRow(this, -1)" data-title="Add Receiptant" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Add Recipient</a>
    </div>

   
</asp:Content>
