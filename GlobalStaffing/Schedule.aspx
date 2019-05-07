<%@ Page Title="Schedule" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Schedule.aspx.vb" Inherits="GlobalStaffing.Schedule" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <h2><%: Title %></h2>

    <asp:UpdatePanel ID="updSchedule" runat="server">
    <ContentTemplate>
        
        
        <asp:HiddenField ID="hAction" runat="server" />
        <asp:HiddenField ID="hActionValue" runat="server" />

        <div id="divSchedule" runat="server">
        </div>

    </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
