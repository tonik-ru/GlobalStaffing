<%@ Page Title="Deposits" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Deposits.aspx.vb" Inherits="GlobalStaffing.Deposits" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div Class="grid_regular borderRadius shadow-normal">
        <h2><%: Title %></h2>

        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        
    </div>
</asp:Content>