<%@ Page Title="Users" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Users.aspx.vb" Inherits="GlobalStaffing.Users" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script>
        function editPassword(element, id) {
            content = "<div class='editModuleBody'>" +
                  "<form name='frmPass' id='frmPass'>" +
                  "<div class='form-group row'><Label Class='col-sm-4 col-form-label'>New Passowrd:</label><div class='col-sm-8'><input type='password' id='txtPassword' name='txtPassword' class='form-control' value=''/></div></div>" +
                  "<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Confirm Password:</label><div class='col-sm-8'><input type='password' id='txtPasswordC' name='txtPasswordC' class='form-control' value=''/></div></div>" +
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

        function savePassword() {
            if (document.getElementById("txtPassword1").value != document.getElementById("txtPassword2").value) {
                alert('Password must match');
                return 
            }
            document.getElementById("<%=hAction.ClientID %>").value = "password";
            document.getElementById("<%=hActionValue.ClientID %>").value = document.getElementById("txtPassword1").value;
            __doPostBack('<%= updUsers.ClientID  %>', document.getElementById("hPasswordID").value);
        }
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
    </script>

    <div Class="grid_regular borderRadius shadow-normal">
        <h2><%: Title %></h2>

        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        

        <a href="javascript:void(0)" onclick="gridEditRow(this, -1)" data-title="Add User" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Add User</a>
    </div>



    <asp:UpdatePanel ID="updUsers" runat="server">
    <ContentTemplate>

        
        <asp:HiddenField ID="hAction" runat="server" />
        <asp:HiddenField ID="hActionValue" runat="server" />

        <div id="divUsers" runat="server">
        </div>

        <br /><br />
        <div id="divCustomer" runat="server" style="width:800px;">
            <h4>Customer Info</h4>
            <table width="100%" cellpadding="3">
                <tr>
                    <td valign="top" width="400px">
                        Balance Wallet <asp:TextBox ID="txtWallet" runat="server" CssClass="form-control"></asp:TextBox>
                        <br />
                        Private Key <asp:TextBox ID="txtPrivateKey" runat="server" CssClass="form-control"></asp:TextBox>
                        <br />
                        Service Wallet <asp:TextBox ID="txtServiceWallet" runat="server" CssClass="form-control"></asp:TextBox>
                        <br />
                    </td>
                    <td valign="top">
                        Service Fee %<asp:TextBox ID="txtServiceFee" runat="server" CssClass="form-control"></asp:TextBox>
                        <br />
                        Tax Fee %<asp:TextBox ID="txtTaxFee" runat="server" CssClass="form-control"></asp:TextBox>
                        <br />
                        Exchange Fee %<asp:TextBox ID="txtExchangeFee" runat="server" CssClass="form-control"></asp:TextBox>
                    </td>
                    <td valign="top">
                        Accounting Token External<asp:TextBox ID="txtTokenExternal" runat="server" CssClass="form-control"></asp:TextBox>
                        <br />
                        Accounting Token Internal<asp:TextBox ID="txtTokenInternal" runat="server" CssClass="form-control"></asp:TextBox>
                    </td>
                </tr>
            </table>
            <input id="butSaveCustomer" type="button" value="Save" onclick="javascript:void(saveCustomer())" class="btn btn-primary" />
        </div>
    </ContentTemplate>
    </asp:UpdatePanel>


</asp:Content>
