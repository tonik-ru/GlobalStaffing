<%@ Page Title="Contact Us" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Contact.aspx.vb" Inherits="GlobalStaffing.Contact" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="container page_main clearfix">
        <div class="form_regular borderRadius shadow-normal">
            <h5 class="mb-4"><%: Title %></h5>
            <div class="form-group">
                <label for="txtName">Your Name:</label>
                 <asp:TextBox ID="txtName" runat="server" type="name" CssClass="form-control" placeholder="Your name"></asp:TextBox>
            </div>
            <div class="form-group">
                <label for="txtEmail">Your Email Address:</label>
                <span style="display:none"><input id="txtEmail" name="txtEmail" value="" placeholder="Your email address" /></span>
                <asp:TextBox ID="txtFrom" type="text" runat="server" CssClass="form-control" placeholder="Your email address"></asp:TextBox>
            </div>

            <div class="form-group">
                <label for="txtMessage">Your Message:</label>
                <asp:TextBox ID="txtMessage" CssClass="form-control" Columns="40" Rows="5" runat="server" TextMode="MultiLine" MaxLength="1000"></asp:TextBox>
            </div>
               
            <asp:Button ID="butMessage" runat="server" Text="Send Message" CssClass="btn btn-primary" />
        </div>
    </div>

</asp:Content>
