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

        function changeMaster() {
            if (confirm("Are you sure you?")) {
                gridEditSave(this, 3, document.forms[0].id, 'changeMaster')
            }
        }

        function inviteComplete() {
            popIt('message', 'success', 350, 'User Invite', 'User Invite was created and sent', {
                onclose: "window.location.reload()"
            });
        }
    </script>

    <div class="container page_main clearfix">
        <div Class="grid_regular borderRadius shadow-normal">
            <div class="title-withbtn">
                <h2>User Permissions</h2>
                <a href="javascript:void(0)" onclick="execute(event)" data-f="gridEditRow" data-p="this, -1, 0, 600,inviteComplete(), New Invitation"  data-title="Invite User" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Invite User</a>
            </div>

            <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        
        </div>



        <asp:UpdatePanel ID="updUsers" runat="server">
        <ContentTemplate>
        
            <asp:HiddenField ID="hAction" runat="server" />
            <asp:HiddenField ID="hActionValue" runat="server" />
            <asp:HiddenField ID="hActionValue2" runat="server" />

            <div id="divUsers" runat="server">
            </div>

        </ContentTemplate>
        </asp:UpdatePanel>
    </div>

</asp:Content>
