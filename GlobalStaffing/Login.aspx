<%@ Page Title="Login" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Login.aspx.vb" Inherits="GlobalStaffing.Login" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <asp:MultiView ID="mvLogin" runat="server">
        <asp:View ID="viewLogin" runat="server">
            <h2><%: Title %></h2>
            <p>Enter Credentials Below</p>

              <div class="form-group">
                <label for="exampleInputEmail1">Username</label>
                <asp:TextBox ID="txtUsername" runat="server" CssClass="form-control"  aria-describedby="emailHelp" placeholder="Enter Username"></asp:TextBox>
                <small id="emailHelp" class="form-text text-muted">Never share your username with anyone else</small>
              </div>
              <div class="form-group">
                <label for="exampleInputPassword1">Password</label>
                <asp:TextBox ID="txtPassword" runat="server" CssClass="form-control"  aria-describedby="emailHelp" placeholder="Password" TextMode="Password"></asp:TextBox>
              </div>
      
              <asp:Button ID="butLogin" runat="server" Text="Login" CssClass="btn btn-primary" />
        </asp:View>
        <asp:View ID="viewAuthonticate" runat="server">
            <h2>Two-Factor Authentication</h2>
            <div>
                <asp:Image runat="server" ID="imgQR" />
            </div>
            <div>
                <h5>Manual Setup Up</h5>
                <p>Type the following code in your Google Authenticator App</p>
                <p><asp:Label runat="server" id="lblManualSecret"></asp:Label> </p>
                <p>Enter Token:</p>
                <asp:TextBox runat="server" ID="txtToken" CssClass="form-control"  placeholder="Enter Code"></asp:TextBox>
                <asp:Button ID="butAuthonticate" runat="server" Text="Submit" CssClass="btn btn-primary" />

                <br /><br />

                <asp:HyperLink ID="lnkRetry" runat="server" NavigateUrl="~/Login?authonticate=1" Text="Retry"></asp:HyperLink>
            </div>
        </asp:View>

    </asp:MultiView>


    <div runat="server" id="divError">
    </div>
</asp:Content>