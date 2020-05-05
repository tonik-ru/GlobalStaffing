<%@ Page Title="Payment Schedule" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Schedule.aspx.vb" Inherits="GlobalStaffing.Schedule" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container page_main clearfix">
        <div Class="grid_regular borderRadius shadow-normal">
            <h2><%: Title %></h2>

            <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>
            
            <div class="missingDataMessage mis_payee" id="noSchPMsg" runat="server" visible="false">
                <img src="/Content/images/modules/missingPayees@2x.png" width="105" alt="Missing Payees" />
                <span class="messageTitle">Create Scheduled Payments.</span>
                <span class="messageText">To add a new scheduled payment, create an invoice and set a desired frequency of payments.</span>
                <a href='/Pay/Bill' class="btn btn-lg btn-primary round btn-glow AlignCenter">Create a new invoice</a>
                <br><br>
            </div>
        </div>
    </div>

    <script>
        rajaxSaveURL = "scheduleSave";
        rajaxEditURL = "scheduleEdit";
        rajaxRemoveURL = "scheduleRemove";
    </script>
</asp:Content>
