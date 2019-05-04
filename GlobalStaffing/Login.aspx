<%@ Page Title="Login" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Login.aspx.vb" Inherits="GlobalStaffing.Login" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <h2><%: Title %></h2>
    <p>Enter Credentials Below</p>

      <div class="form-group">
        <label for="exampleInputEmail1">Username</label>
        <asp:TextBox ID="txtUsername" runat="server" CssClass="form-control"  aria-describedby="emailHelp" placeholder="Enter Username"></asp:TextBox>
        <small id="emailHelp" class="form-text text-muted">Never share your email with anyone else</small>
      </div>
      <div class="form-group">
        <label for="exampleInputPassword1">Password</label>
        <asp:TextBox ID="txtPassword" runat="server" CssClass="form-control"  aria-describedby="emailHelp" placeholder="Password" TextMode="Password"></asp:TextBox>
      </div>
      
      <asp:Button ID="butLogin" runat="server" Text="Login" CssClass="btn btn-primary" />

    <div runat="server" id="divError">
    </div>
</asp:Content>