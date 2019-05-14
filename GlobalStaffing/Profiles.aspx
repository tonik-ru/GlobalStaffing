<%@ Page Title="Profiles" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Profiles.aspx.vb" Inherits="GlobalStaffing.Profiles" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script>
        function saveProfile(id) {
            document.getElementById("<%=hAction.ClientID %>").value = "save";
            __doPostBack('<%= updProfiles.ClientID  %>', id);
        }
        function removeProfile(e, id) {
            if (confirm('Are you sure?')) {
                document.getElementById("<%=hAction.ClientID %>").value = "remove";
                __doPostBack('<%= updProfiles.ClientID  %>', id);
            }
        }
    </script>
    <h2><%: Title %>.</h2>

    <asp:UpdatePanel ID="updProfiles" runat="server">
    <ContentTemplate>
        
        
        <asp:HiddenField ID="hAction" runat="server" />
        <asp:HiddenField ID="hActionValue" runat="server" />

        <div id="divProfiles" runat="server">
        </div>

    </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
