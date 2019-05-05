<%@ Page Title="Profiles" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Profiles.aspx.vb" Inherits="GlobalStaffing.Profiles" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script>
        function saveProfile(id) {
            if (document.getElementById("divError"))
                document.getElementById("divError").innerHTML = '';
            document.getElementById("<%=hAction.ClientID %>").value = "save";
            __doPostBack('<%= updProfiles.ClientID  %>', id);
        }
    </script>
    <h2><%: Title %>.</h2>

    <asp:UpdatePanel ID="updProfiles" runat="server">
    <ContentTemplate>
        <div runat="server" id="divError"></div>
        
        <asp:HiddenField ID="hAction" runat="server" />
        <asp:HiddenField ID="hActionValue" runat="server" />

        <div id="divProfiles" runat="server">
        </div>
        <select id="Select1">
            <option value="aa" selected="selected"></option>

        </select>
    </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
