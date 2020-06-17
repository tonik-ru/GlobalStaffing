<%@ Page Title="Settings" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Users.aspx.vb" Inherits="GlobalStaffing.Users" %>
<%@ Register Src="~/Controls/SettingsSideMenu.ascx" TagPrefix="uc1" TagName="SettingsSideMenu" %>


<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script>
        rajaxSaveURL = "usersSave";
        rajaxEditURL = "usersEdit";
        rajaxRemoveURL = "usersRemopve";

        function editPassword(element, id) {
            content = "<div class='editModuleBody'>" +
                  "<form name='frmPass' id='frmPass'>" +
                  "<div class='form-group row'><Label Class='col-sm-4 col-form-label'>New Passowrd:</label><div class='col-sm-8'><input type='password' id='txtPassword' name='txtPassword' class='form-control' value=''/></div></div>" +
                  "<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Confirm Password:</label><div class='col-sm-8'><input type='password' id='txtPasswordC' name='txtPasswordC' class='form-control' value=''/></div></div>" +
                  "<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Force Reset:</label><div class='col-sm-8'><input type='checkbox' id='chkReset' checked name='chkReset' value='1'/></div></div>" +
                    "<span id='errorMessage'></span>" +
                    "</form>" +
                  "</div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='gridEditSave(this," + id + ",\"frmPass\",\"usersPassword\")' class='btn btn-primary'>Save</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";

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
<%--        function removeUser(element, id) {
            if (confirm("Are you sure?")) {
                document.getElementById("<%=hAction.ClientID %>").value = "remove";
                __doPostBack('<%= updUsers.ClientID  %>', id);
            }
        }--%>

        function changeMaster() {
            let cboMaster = document.getElementById("cboMaster");
            if (cboMaster.selectedIndex <= 0) { return false; }
            popIt('form', 'single', 450, 'Change Master User', {
                text: "Master user privileges will be transferred to user <b>\"" + cboMaster.options[cboMaster.selectedIndex].text + "\"</b>. Please confirm the action by pressing on the Confirm button below.",
                footlink: [{ name: "Confirm", onclick: "gridEditSave(this, 0, document.forms[0].id, \"usersChangeMaster\")" }, { name: "Cancel", onclick: "overlayBoxClose()", class: "btn btn-danger" }],
            });
        }

        function inviteComplete() {
            popIt('message', 'success', 350, 'User Invite', 'User Invite was created and sent', {
                onclose: "window.location.reload()"
            });
        }

        function restrictPayees(el, id) {
            head.ready(["jquery"], function () {
                loading ? loading.classList.add("visible") : void 0;

                $.ajax({
                    type: "POST",
                    url: "/api/Site/usersEditUserProfiles?id=" + id,
                    data: null,
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;

                    popIt('form', 'single', 450, 'Change Master User', {
                        text: data,
                        footlink: [{ name: "Confirm", onclick: "saveRestrictPayees(this)" }, { name: "Cancel", onclick: "overlayBoxClose()", class: "btn btn-danger" }],
                    });

                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }
        function saveRestrictPayees(el, id) {

        }

    </script>

     <div class="">
        <div class="container">
            <div class="content_title wBtn">
                <h2><%: Title %></h2>
                <a href="javascript:void(0)" onclick="execute(event)" data-f="gridEditRow" data-p="this, -1, 0, 600,inviteComplete(), New Invitation"  data-title="Invite User" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn"><svg class="icon-add-plus"><use xlink:href="/Content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn">Invite User</span></a>
            </div>

            <div class="switch_tabs">
                <%If AllowCustomerProfile Then %><a class="switch_tab" data-id="sw_ab" href="javascript:void(0)" onclick="redirectStorage('/settings', 'switchTabsClick', 'cus')">Customer Information</a><%End if%>
                <a class="switch_tab active" href="/Users">Users</a>
                <a class="switch_tab" data-id="sw_customers" href="javascript:void(0)" onclick="redirectStorage('/settings', 'switchTabsClick', 'security')">Security</a>
                <a class="switch_tab" data-id="sw_bw" href="javascript:void(0)" onclick="redirectStorage('/settings', 'switchTabsClick', 'notify')">Notifications</a>
                <a class="switch_tab" id="lnkBilling" href="/Billing">Billing</a>
                <a class="switch_tab" data-id="sw_wt" href="javascript:void(0)" onclick="redirectStorage('/settings', 'switchTabsClick', 'qb')">Accounting</a>
            </div>
        </div>
    </div>

     <uc1:SettingsSideMenu runat="server" ID="SettingsSideMenu" />
     <div class="container page_main clearfix">
        <div class="switch_tabs_component">
            <div class="switch_tabs_content">
                <div id="sw_ab" class="switch_tab_box active">
                    <div Class="grid_regular borderRadius shadow-normal">
                        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        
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
                </div>
            </div>
        </div>
    </div>

</asp:Content>
