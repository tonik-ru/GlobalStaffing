<%@ Page Language="vb" AutoEventWireup="false" CodeBehind="Terms.aspx.vb" Inherits="GlobalStaffing.Terms" MasterPageFile="~/Site.Master" Title="Terms of Use" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="container page_main clearfix">
        <div class="content_title m2 wMod">
            <h2><%: Title %></h2>
        </div>

        <div Class="textcontainer_regular borderRadius shadow-normal">
            <asp:PlaceHolder ID="phText" runat="server"></asp:PlaceHolder>
         </div>
    </div>

</asp:Content>
