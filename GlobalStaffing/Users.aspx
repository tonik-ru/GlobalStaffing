<%@ Page Title="Settings" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Users.aspx.vb" Inherits="GlobalStaffing.Users" %>
<%@ Register Src="~/Controls/SettingsSideMenu.ascx" TagPrefix="uc1" TagName="SettingsSideMenu" %>


<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cupertino-pane">
        <div class="content"></div>    
    </div>
    <script src="https://unpkg.com/cupertino-pane/dist/cupertino-pane.min.js"></script>
    <style>
        .cupertino-pane .Settings_content { display:table !important; width:100%;}
        .cupertino-pane {
            margin-top: 35px;
        }
        .cupertino-pane-wrapper { z-index:999;}
    </style>
    <script>
        rajaxSaveURL = "usersSave";
        rajaxEditURL = "usersEdit";
        rajaxRemoveURL = "usersRemopve";

        /* EXTRA DICTIONARY RESOURCES FOR SPECIFIC PAGE */
        langdict.gl_NewPassowrd = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "New Passowrd") %>";
        langdict.gl_pConfirmPass = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pConfirmPass") %>";
        langdict.gl_ForceReset = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Force Reset") %>";
        langdict.gl_PasswordChange = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Password Change") %>";
        langdict.gl_ChangeMasterUser = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Change Master User") %>";
        langdict.gh_userPrivilegesTransfer = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "userPrivilegesTransfer") %>";
        langdict.gh_pleaseConfirmAction = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "pleaseConfirmAction") %>";
        langdict.gl_UserInvite = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "User Invite") %>";
        langdict.gl_userInviteSent = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "userInviteSent") %>";
        langdict.gl_RestrictPayeesFor = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Restrict Payees for") %>";
        langdict.gl_RestrictPayees = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Restrict Payees") %>";
        langdict.gl_restrictionSaved = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "restrictionSaved") %>";


        function editPassword(element, id) {
            content = "<div class='editModuleBody'>" +
                "<h2 class='mSleek_title'>" + langdict.gl_NewPassowrd +  "</h2>" +
                  "<form name='frmPass' id='frmPass' autocomplete='off'>" +
                  "<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>"+ langdict.gl_NewPassowrd +":</label><div class='col-sm-8'><input type='password' id='txtPassword' name='txtPassword' class='form-control' value=''/></div></div>" +
                  "<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>"+ langdict.gl_pConfirmPass +":</label><div class='col-sm-8'><input type='password' id='txtPasswordC' name='txtPasswordC' class='form-control' value=''/></div></div>" +
                  "<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>"+ langdict.gl_ForceReset +":</label><div class='col-sm-8'><input type='checkbox' id='chkReset' checked name='chkReset' value='1'/></div></div>" +
                    "<span id='errorMessage'></span>" +
                    "</form>" +
                  "</div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='gridEditSave(this," + id + ",\"frmPass\",\"usersPassword\")' class='btn btn-primary'>"+ langdict.gl_Save +"</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>"+ langdict.gl_Cancel +"</a> </div>";

            overlayBox.setup({
                content: content,
                width: 600,
                customclass: "editModule passChange widget-form",
                title: langdict.gl_PasswordChange,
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
            popIt('form', 'single', 450, langdict.gl_ChangeMasterUser, {
                text: langdict.gh_userPrivilegesTransfer + " <b>\"" + cboMaster.options[cboMaster.selectedIndex].text + "\"</b>. " + langdict.gh_pleaseConfirmAction,
                footlink: [{ name: langdict.gl_Confirm, onclick: "gridEditSave(this, 0, document.forms[0].id, \"usersChangeMaster\")" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }],
            });
        }

        function inviteComplete() {
            popIt('message', 'success', 350, langdict.gl_UserInvite, langdict.gl_userInviteSent, {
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

                        popIt('message', 'success', 350, langdict.gl_UserInvite, langdict.gl_userInviteSent, {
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

                        popIt('form', 'single', 600, langdict.gl_RestrictPayeesFor + ' "' + user.trim() + '"', {
                            text: data,
                            footlink: [{ name: langdict.gl_Confirm, onclick: "saveRestrictPayees(this," + id + ")" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }],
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
                        popIt('message', 'success', 350, langdict.gl_RestrictPayees, langdict.gl_restrictionSaved);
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
                    <div class="switch_tabs_content dt w100 m0 bg-white">
                        <div id="sw_ab" class="switch_tab_box active">
                            <div class="content_title wBtn mdn">
                                <h4 class="t-6">Users</h4>
                                <a href="javascript:void(0)" onclick="execute(event)" data-f="gridEditRow" data-p="this, -1, 0, 600,inviteComplete(), New Invitation"  data-title="Invite User" class="btn btn-primary btn-glow btn-lg gridAddRowBtn"><svg class="icon-add-plus"><use xlink:href="/ui/src/content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn">Invite User</span></a>
                            </div>
                            
                            <%If isMobile Then %>
                            <a href="javascript:void(0)" onclick="execute(event)" data-f="gridEditRow" data-p="this, -1, 0, 600,inviteComplete(), New Invitation"  data-title="Invite User" class="btn btn-primary btn-glow btn-lg mb-4 fr cb"><svg class="icon-add-plus"><use xlink:href="/ui/src/content/icons/icons.svg#icon-add-plus"></use></svg><span>Invite User</span></a>
                            <% End If %>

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
        </div>
        
         
         
    </div>


    <script>

        head.ready(["jquery"], function () {
            $(document).ready(function () {
                if (localStorage.invite) {
                    gridEditRow("", -1, 0, 600, "inviteComplete()", "New Invitation");
                    localStorage.removeItem("invite");
                }
            });
        });


    </script>

</asp:Content>
