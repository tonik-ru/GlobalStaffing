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
                title: "Password Change",
                mobileSleek: true,
                hideX: true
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

        function emailInvite(el, id) {
            head.ready(["jquery"], function () {
                loading ? loading.classList.add("visible") : void 0;

                $.ajax({
                    type: "POST",
                    url: "/api/Site/usersSendInvite?id=" + id,
                    data: null,
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;

                        popIt('message', 'success', 350, 'User Invite', 'User Invite was sent', {
                            onclose: "window.location.reload()"
                        });

                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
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
                        let user = x0(".grid_regular table").querySelector("tr[data-rowid='" + id + "']  td").innerText;

                        popIt('form', 'single', 600, 'Restrict Payees for "' + user.trim() + '"', {
                            text: data,
                            footlink: [{ name: "Confirm", onclick: "saveRestrictPayees(this," + id + ")" }, { name: "Cancel", onclick: "overlayBoxClose()", class: "btn btn-danger" }],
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
            let checks = document.getElementById("uPayeeRestrict").querySelectorAll("input");
            let ids = [];
            checks.forEach(function (c) {
                if (c.checked == true) {
                    ids.push(c.value);
                }
            });

            head.ready(["jquery"], function () {
                loading ? loading.classList.add("visible") : void 0;

                $.ajax({
                    type: "POST",
                    url: "/api/Site/usersSaveUserProfiles?id=" + id + "&ids=" + ids.join(","),
                    data: null,
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        popIt('message', 'success', 350, 'Restrict Payees', 'Restriction was saved');
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }

        function srchUsrEmail() {

        }

        function usersLookup(obj) {
            let keyword = obj.value;
            let element = obj.element[0];

            postAjax('/api/Site/usersUserLookup', { email: keyword }, function (data) {
                let d = JSON.parse(data);
                let parsed = "";
                for (i = 0; i < d.length; i++) {
                    parsed += "<div class='gs_cm_item' value='0' data-fname='"+ d[i].fname +"' data-lname='"+ d[i].lname +"' data-usern='"+ d[i].username +"'>" + d[i].emailAddress + "</div>";
                }

                let focusedEl = document.activeElement;

                if (data != "" && data != "[]") {
                    $(".ac_popupInr").html(parsed);
                    /* focus on item if only one */
                    let dd = $(element);
                    let ddi = dd.find(".gs_cm_item");
                    if (ddi.length == 1) {
                        ddi.addClass("focus");
                    }
                } else {
                    $(".ac_wrap_tmp .gs_cmw ").remove();
                    $(".ac_wrap_tmp").contents().unwrap();
                    $("body").unbind("click.toggleActiveFunction");
                    if (focusedEl) {
                        focusedEl.click();
                        focusedEl.focus();
                    }
                }

            });
        }

        function usersLookupApply(target) {
            if (target) {
                let fname = target[0].dataset.fname || "";
                let lname = target[0].dataset.lname || "";
                let usern = target[0].dataset.usern || "";
                let email = target[0].textContent || "";

                x0("#txtEmail").value = email;
                x0("#txtFname").value = fname;
                x0("#txtLname").value = lname;
            }
        }


    </script>



     <div class="container page_main clearfix">
        <div class="Settings_wrp borderRadius">
            <uc1:SettingsSideMenu runat="server" ID="SettingsSideMenu" />

            <div class="Settings_content borderRadius">
                 <div class="switch_tabs_component side">
                    <div class="switch_tabs_content dt w100 m0 bg-white mbg-none">
                        <div id="sw_ab" class="switch_tab_box active">
                            <div class="content_title wBtn mdn">
                                <h4 class="t-6">Users</h4>
                                <a href="javascript:void(0)" onclick="execute(event)" data-f="gridEditRow" data-p="this, -1, 0, 600,inviteComplete(), New Invitation"  data-title="Invite User" class="btn btn-primary btn-glow gridAddRowBtn"><svg class="icon-add-plus"><use xlink:href="/Content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn">Invite User</span></a>
                            </div>
                            
                            <%If isMobile Then %>
                            <a href="javascript:void(0)" onclick="execute(event)" data-f="gridEditRow" data-p="this, -1, 0, 600,inviteComplete(), New Invitation"  data-title="Invite User" class="btn btn-primary btn-glow mb-4 fr cb"><svg class="icon-add-plus"><use xlink:href="/Content/icons/icons.svg#icon-add-plus"></use></svg><span>Invite User</span></a>
                            <% End If %>

                            <div Class="grid_regular borderRadius shadow-normal mz85">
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
        </div>
        
         
         
    </div>

</asp:Content>
