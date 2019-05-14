<%@ Page Title="Address" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Address.aspx.vb" Inherits="GlobalStaffing.Address" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script>
        function saveAddress(id) {
            document.getElementById("<%=hAction.ClientID %>").value = "save";
            __doPostBack('<%= updAddress.ClientID  %>', id);
        }
        function removeAddress(e, id) {
            if (confirm('Are you sure?')) {
                document.getElementById("<%=hAction.ClientID %>").value = "remove";
                __doPostBack('<%= updAddress.ClientID  %>', id);
            }
        }
    </script>
    <h2><%: Title %></h2>
   
    <asp:UpdatePanel ID="updAddress" runat="server">
    <ContentTemplate>


        <asp:HiddenField ID="hAction" runat="server" />
        <asp:HiddenField ID="hActionValue" runat="server" />

        <div id="divAddresses" runat="server">
        </div>

    </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
