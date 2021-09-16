<%@ Page Title="Contact Us" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Contact.aspx.vb" Inherits="GlobalStaffing.Contact" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="container page_main clearfix">
        <div class="form_regular borderRadius shadow-normal">
            <h5 class="mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Contact Us") %></h5>
            <div class="fg mb-3">
                <label class="form-label" for="txtName"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Your Name") %>:</label>
                 <asp:TextBox ID="txtName" runat="server" type="name" CssClass="form-control" placeholder="Your name"></asp:TextBox>
            </div>
            <div class="fg mb-3">
                <label class="form-label" for="txtEmail"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Your Email Address") %>:</label>
                <div style="zoom:0.001; opacity:0; position:absolute; height:1px; max-height:1px;">
                    <input id="txtEmail" name="txtEmail" value="" vcard_name="vCard.Email" type="email" placeholder="Your email address..." /> (skip this field)
                </div>
                <input id="txtFrom" type="text" name="txtFrom" class="form-control" placeholder="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Your Email Address") %>" />
            </div>

            <div class="fg mb-3">
                <label class="form-label" for="txtMessage"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Your Message") %>:</label>
                <asp:TextBox ID="txtMessage" CssClass="form-control" Columns="40" Rows="5" runat="server" TextMode="MultiLine" MaxLength="1000"></asp:TextBox>
            </div>
               
            <asp:Button ID="butMessage" runat="server" Text="Send Message" CssClass="btn btn-primary" />
        </div>
    </div>

</asp:Content>
