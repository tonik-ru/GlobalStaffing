<%@ Page Title="Contact Us" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Contact.aspx.vb" Inherits="GlobalStaffing.Contact" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div Class="grid_regular borderRadius shadow-normal">
        <h2><%: Title %></h2>

        Name <asp:TextBox ID="txtName" runat="server"></asp:TextBox>
        
        Email Address <span style="display:none"><input id="txtEmail" name="txtEmail" type="email" value="" /></span> <asp:TextBox ID="txtFrom" type="email" runat="server"></asp:TextBox>
        
        Message <asp:TextBox ID="txtMessage" Columns="40" Rows="5" runat="server" TextMode="MultiLine" MaxLength="1000"></asp:TextBox>

        <asp:Button ID="butMessage" runat="server" Text="Send Message" />
    </div>

</asp:Content>
