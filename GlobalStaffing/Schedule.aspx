<%@ Page Title="Schedule" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Schedule.aspx.vb" Inherits="GlobalStaffing.Schedule" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div Class="grid_regular borderRadius shadow-normal">
        <h2><%: Title %></h2>

        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        
    </div>
</asp:Content>
