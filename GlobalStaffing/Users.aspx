<%@ Page Title="Users" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Users.aspx.vb" Inherits="GlobalStaffing.Users" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script>
        function editPassword(element, id) {
            content = "<div class='editModuleBody'>" +
                  "<form name='frmPass' id='frmPass'>" +
                  "<div class='form-group row'><Label Class='col-sm-4 col-form-label'>New Passowrd:</label><div class='col-sm-8'><input type='password' id='txtPassword' name='txtPassword' class='form-control' value=''/></div></div>" +
                  "<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Confirm Password:</label><div class='col-sm-8'><input type='password' id='txtPasswordC' name='txtPasswordC' class='form-control' value=''/></div></div>" +
                  "<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Force Reset:</label><div class='col-sm-8'><input type='checkbox' id='chkReset' checked name='chkReset' value='1'/></div></div>" +
                    "<span id='errorMessage'></span>" +
                    "</form>" +
                  "</div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='gridEditSave(this," + id + ",\"frmPass\",\"password\")' class='btn btn-primary'>Save</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";

            overlayBox.setup({
                content: content,
                width: 600,
                customclass: "editModule passChange",
                title: "Password Change"
            });
        }

<%--        function savePassword() {
            if (document.getElementById("txtPassword1").value != document.getElementById("txtPassword2").value) {
                alert('Password must match');
                return 
            }
            document.getElementById("<%=hAction.ClientID %>").value = "password";
            document.getElementById("<%=hActionValue.ClientID %>").value = document.getElementById("txtPassword1").value;
            __doPostBack('<%= updUsers.ClientID  %>', document.getElementById("hPasswordID").value);
        }--%>

        function saveUser(id) {
            if (document.getElementById("divError"))
                document.getElementById("divError").innerHTML = '';
            document.getElementById("<%=hAction.ClientID %>").value = "save";
            __doPostBack('<%= updUsers.ClientID  %>', id);
        }
        function removeUser(element, id) {
            if (confirm("Are you sure you?")) {
                document.getElementById("<%=hAction.ClientID %>").value = "remove";
                __doPostBack('<%= updUsers.ClientID  %>', id);
            }
        }

        function saveCustomer() {
            if (document.getElementById("divError"))
                document.getElementById("divError").innerHTML = '';
            document.getElementById("<%=hAction.ClientID %>").value = "customer";
            __doPostBack('<%= updUsers.ClientID  %>', '');
        }

        function getQBURL(id) {
            document.getElementById("<%=hAction.ClientID %>").value = "qbURL";
            document.getElementById("<%=hActionValue.ClientID %>").value = id;
            __doPostBack('<%= updUsers.ClientID  %>', '');
        }

        function newIncomeCategory(id) {
            var res = prompt('Enter new name for INCOME category', '');
            if (res != '' && res != null && res != undefined) {
                document.getElementById("<%=hAction.ClientID %>").value = "newIncomeCategory";
                document.getElementById("<%=hActionValue.ClientID %>").value = id;
                document.getElementById("<%=hActionValue2.ClientID %>").value = res;

                __doPostBack('<%= updUsers.ClientID  %>', '');
            }
        }

        function qbReset() {
            if (document.getElementById("divError"))
                document.getElementById("divError").innerHTML = '';
            document.getElementById("<%=hAction.ClientID %>").value = "qbReset";
            __doPostBack('<%= updUsers.ClientID  %>', '');
        }

        var prm = Sys.WebForms.PageRequestManager.getInstance();
        prm.add_endRequest(function (s, e) {
            console.log(document.getElementById("<%=hRedirect.ClientID %>").value);
            if (document.getElementById("<%=hRedirect.ClientID%>").value != '') {
                window.open(document.getElementById("<%=hRedirect.ClientID%>").value);
                document.getElementById("<%=hRedirect.ClientID%>").value = '';
            }
        });
    </script>

    <div Class="grid_regular borderRadius shadow-normal">
        <h2><%: Title %></h2>

        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        

        <a href="javascript:void(0)" onclick="gridEditRow(this, -1, 0)" data-title="Add User" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Add User</a>
    </div>



    <asp:UpdatePanel ID="updUsers" runat="server">
    <ContentTemplate>
        
        <asp:HiddenField ID="hAction" runat="server" />
        <asp:HiddenField ID="hActionValue" runat="server" />
        <asp:HiddenField ID="hActionValue2" runat="server" />
        <asp:HiddenField ID="hRedirect" runat="server" />

        <div id="divUsers" runat="server">
        </div>

        <br /><br />
        
        <div class="content_title">
            <h4>Quickbooks Info</h4>
        </div>

        <div class="form_regular fl cb borderRadius shadow-normal">        
            <div class="form-group">
                <label for="txtCompanyPublic">Accounting Company Public ID:</label>
                <asp:TextBox ID="txtCompanyPublic" runat="server" CssClass="form-control"></asp:TextBox> 
                <%If txtCompanyPublic.Text = "" Then  %>
                <button id="butPublicToken" type="button" onclick="getQBURL(1)" class="btn btn-primary btn-sm" style="margin-top:10px;">Get Token</button>
                <%else %>
                <button id="butPublicIncome" type="button" onclick="newIncomeCategory(2)" class="btn btn-primary btn-sm" style="margin-top:10px;">New Income Category</button>
                <%End if %>
            </div>
            <hr>
            <div class="form-group">
                <label for="txtCompanyPrivate">Accounting Company Private ID:</label>
                <asp:TextBox ID="txtCompanyPrivate" runat="server" CssClass="form-control"></asp:TextBox> 
                <%If txtCompanyPrivate.Text = "" Then  %>
                <button id="butPrivateToken" type="button" onclick="getQBURL(2)" class="btn btn-primary btn-sm" style="margin-top:10px;">Get Token</button>
                <%else %>
                <button id="butPrivateIncome" type="button" onclick="newIncomeCategory(1)" class="btn btn-primary btn-sm" style="margin-top:10px;">New Income Category</button>
                <%End if %>
            </div>
            <hr>
            <a href="javascript:void(qbReset())" class="btn btn-primary black wire">Reset QuickBooks Cache</a>
        </div>

        <br><br>        
        
        <div id="divCustomer" runat="server" class="w100">
            <div class="content_title">
                <h4>Customer Info</h4>
            </div>

            <div class="form_regular fl cb borderRadius shadow-normal">        
                <div class="form-group">
                    <label for="txtWallet">Balance Wallet:</label>
                    <asp:TextBox ID="txtWallet" runat="server" CssClass="form-control"></asp:TextBox>
                </div>
                <div class="form-group">
                    <label for="txtPrivateKey">Private Key:</label>
                    <asp:TextBox ID="txtPrivateKey" runat="server" CssClass="form-control"></asp:TextBox>
                </div>
                <div class="form-group">
                    <label for="txtServiceWallet">Service Wallet:</label>
                    <asp:TextBox ID="txtServiceWallet" runat="server" CssClass="form-control"></asp:TextBox>
                </div>
                <div class="form-group">
                    <label for="txtServiceFee">Service Fee %:</label>
                    <asp:TextBox ID="txtServiceFee" runat="server" CssClass="form-control"></asp:TextBox>
                </div>
                <div class="form-group">
                    <label for="txtTempWallet">Temporary Wallet:</label>
                    <asp:TextBox ID="txtTempWallet" runat="server" CssClass="form-control"></asp:TextBox>
                </div>
                <div class="form-group">
                    <label for="txtTempWalletPrivateKey">Temporary Wallet Private Key:</label>
                    <asp:TextBox ID="txtTempWalletPrivateKey" runat="server" CssClass="form-control"></asp:TextBox>
                </div>
                <div class="form-group">
                    <label for="txtTaxFee">Tax Fee %:</label>
                    <asp:TextBox ID="txtTaxFee" runat="server" CssClass="form-control"></asp:TextBox>
                </div>
                <div class="form-group">
                    <label for="txtExchangeFee">Exchange Fee %:</label>
                    <asp:TextBox ID="txtExchangeFee" runat="server" CssClass="form-control"></asp:TextBox>
                </div>
                <div class="form-group">
                    <label for="txtSignerName">Signer Name:</label>
                    <asp:TextBox ID="txtSignerName" runat="server" CssClass="form-control"></asp:TextBox>
                </div>
                <div class="form-group">
                    <label for="txtSignerEmail">Signer Email:</label>
                    <asp:TextBox ID="txtSignerEmail" runat="server" CssClass="form-control"></asp:TextBox>
                </div>
                <input id="butSaveCustomer" type="button" value="Save" onclick="saveCustomer()" class="btn btn-primary" />
            </div>
        </div>




    </ContentTemplate>
    </asp:UpdatePanel>


</asp:Content>
