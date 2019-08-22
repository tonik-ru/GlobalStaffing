<%@ Page Title="Proxies" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Proxies.aspx.vb" Inherits="GlobalStaffing.Proxies" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="content_title wMod">
        <h2><%: Title %></h2>
    </div>

    <div class="row tight scheduleBoxWrp exchange srchBtnInline">
        <div class="col col-sm-4">
            <asp:Button ID="butRefreshList" runat="server" Text="Refresh List" />
        </div>
    </div>

    <div Class="d-table exchangeResults">
        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        
    </div>
</asp:Content>