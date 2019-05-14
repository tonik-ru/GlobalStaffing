<%@ Page Title="Schedule" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Schedule.aspx.vb" Inherits="GlobalStaffing.Schedule" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script>
        function saveSchedule(id) {
            document.getElementById("<%=hAction.ClientID %>").value = "save";
            __doPostBack('<%= updSchedule.ClientID  %>', id);
        }
        function removeSchedule(e, id) {
            if (confirm('Are you sure?')) {
                document.getElementById("<%=hAction.ClientID %>").value = "remove";
                __doPostBack('<%= updSchedule.ClientID  %>', id);
            }
        }
    </script>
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
