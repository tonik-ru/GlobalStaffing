<%@ Page Title="Login" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Login.aspx.vb" Inherits="GlobalStaffing.Login" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div runat="server" id="divError">
    </div>

    <div class="container page_main">
        <asp:MultiView ID="mvLogin" runat="server">
            <asp:View ID="viewLogin" runat="server">
                <div Class="grid_regular p30 borderRadius shadow-normal loginBoxWrp">
                    <h5 class="mb-4"><%: Title %></h5>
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
                </div>
            </asp:View>

            <asp:View ID="viewResetPass" runat="server">
                <div Class="grid_regular p30 borderRadius shadow-normal loginBoxWrp">
                    <h5 class="mb-4">New Password</h5>
                    <div class="form-group">
                        <label for="exampleInputEmail1">New Password</label>
                        <asp:TextBox ID="txtPasswordN" runat="server" CssClass="form-control"  aria-describedby="emailHelp" placeholder="New Password" TextMode="Password"></asp:TextBox>
                        <small id="emailHelp" class="form-text text-muted">At least 8 characters long and include at least one Upper Case, Lower Case, and Digit</small>
                    </div>
                    <div class="form-group">
                        <label for="exampleInputPassword1">Confirm Password</label>
                        <asp:TextBox ID="txtPasswordC" runat="server" CssClass="form-control"  aria-describedby="emailHelp" placeholder="Confirm Password" TextMode="Password"></asp:TextBox>
                    </div>
                    <asp:Button ID="butPass" runat="server" Text="Proceed" CssClass="btn btn-primary" />
                </div>
            </asp:View>

            <asp:View ID="viewAuthonticate" runat="server">
                <div class="grid_regular p30 borderRadius shadow-normal loginBox2FAWrp <%=If(qrNeeded = False, "qrNotNeeded", "") %>">
                    <h5 class="mb-4">Two-Factor Authentication</h5>
                    <div class="login2FAQRImg">
                        <span class="h4">Scan the QR Code</span>
                        <asp:Image runat="server" ID="imgQR" />
                    </div>
                    <div class="login2FAManual">
                        <h5>Manual Setup Up</h5>
                        <p>Use the following code in your Google Authenticator App to generate your token.</p>
                        <input type="text" readonly value="" runat="server" id="lblManualSecret" class="lblManualSecret form-control" onclick="clipBoard(this)" />
                    </div>
                    <div class="login2FAAction">
                        <p>Enter Your Token:</p>
                        <div class="fa2AuthAct">
                            <asp:TextBox runat="server" ID="txtToken" CssClass="form-control"  placeholder="Token"></asp:TextBox>
                            <asp:Button ID="butAuthonticate" runat="server" Text="Submit" CssClass="btn btn-primary butAuthonticate" />
                        </div>
                        <asp:HyperLink ID="lnkRetry" runat="server" NavigateUrl="~/Login?authonticate=1" Text="Retry" CssClass="lnkRetry"></asp:HyperLink>
                        <div style="display:block;padding-top:10px;">
                            <asp:CheckBox runat="server" ID="chkRememberCode" Text="Remember This Device" ClientIDMode="Static" />
                        </div>
                    </div>
                </div>
            </asp:View>

            <asp:View ID="viewCompany" runat="server">
                <div Class="grid_regular p30 borderRadius shadow-normal loginBoxWrp">
                    <h5 class="mb-4">Choose a Company</h5>
                    <div class="loginCompanySelect">
                        <asp:RadioButtonList runat="server" ID="optCompnay" RepeatLayout="OrderedList" CssClass="loginCompanyList">
                        </asp:RadioButtonList> 
                    </div>
                    <asp:Button ID="lnkCompany" runat="server" Text="Proceed" CssClass="btn btn-primary btn-sm btn-wide" />
                    <a href='/?logoff=1' class='logoff btn btn-default fr' style='font-size:12px; line-height:24px;'>Logoff</a>
                </div>
            </asp:View>
        </asp:MultiView>
    </div>

<script>
    var companySelect = document.querySelector(".loginCompanyList");
    if (companySelect) {
        companySelect.addEventListener("click",function(e) {
            if (e.target && e.target.matches("label")) {
                setTimeout(function () {
                    var clickButton = document.getElementById("<%= lnkCompany.ClientID %>");
                    clickButton.click();
			}, 250);
        }
    });
    }
</script>

</asp:Content>

