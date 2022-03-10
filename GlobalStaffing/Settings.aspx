<%@ Page Title="Settings" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Settings.aspx.vb" Inherits="GlobalStaffing.Settings" EnableEventValidation="False" MaintainScrollPositionOnPostback="True" %>
<%@ Register Src="~/Controls/SettingsSideMenu.ascx" TagPrefix="uc1" TagName="SettingsSideMenu" %>


<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

   <%-- <div class="container mt-4">
        <div id="bbaSvelte-Settings"></div>
    </div>--%>

    <script>
        /* EXTRA DICTIONARY RESOURCES FOR SPECIFIC PAGE */
        langdict.gl_DeviceInvalidated = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Device Invalidated") %>";
        langdict.gl_DeviceName = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Device Name") %>";
        langdict.gh_deviceNameEnter = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "deviceNameEnter") %>";
        langdict.gh_sentVerificationPhone = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "sentVerificationPhone") %>";
        langdict.gh_sentVerificationEmail = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "sentVerificationEmail") %>";
        langdict.gh_enterVerificationCode = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "enterVerificationCode") %>";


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

        function qbDelink() {
            if (document.getElementById("divError"))
                document.getElementById("divError").innerHTML = '';

            if (confirm('This will remove all categories as well. Are you sure')) {
                document.getElementById("<%=hAction.ClientID %>").value = "qbDelink";
                __doPostBack('<%= updUsers.ClientID  %>', '');
            }
        }

        function resetPssword() {
            if (document.getElementById("divError"))
                document.getElementById("divError").innerHTML = '';
            document.getElementById("<%=hAction.ClientID %>").value = "password";
            __doPostBack('<%= updUsers.ClientID  %>', '');
        }
        function resetPin() {
            if (document.getElementById("divError"))
                document.getElementById("divError").innerHTML = '';
            document.getElementById("<%=hAction.ClientID %>").value = "pin";
            __doPostBack('<%= updUsers.ClientID  %>', '');
        }

        function saveUser() {
            if (document.getElementById("divError"))
                document.getElementById("divError").innerHTML = '';
            document.getElementById("<%=hAction.ClientID %>").value = "user";
            __doPostBack('<%= updUsers.ClientID  %>', '');
        }
        function saveNotification() {
            if (document.getElementById("divError"))
                document.getElementById("divError").innerHTML = '';
            document.getElementById("<%=hAction.ClientID %>").value = "notification";
            __doPostBack('<%= updUsers.ClientID  %>', '');
        }
        function removeDevice(el,ids) {
            loading ? loading.classList.add("visible") : void 0;

            postAjax('/api/Site/usersInvalidateDevice', {ids: ids}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                popIt("message", "success", 400, langdict.gl_DeviceInvalidated)
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }      
        
        function renameDevice(el, ids) {
            el.closest(".dataCard").classList.add("n_prox_tmp");
            popIt('form', 'single', 450, langdict.gl_DeviceName, {
                text: langdict.gh_deviceNameEnter,
                input: [{ id: "txtDeviceName", class: "form-control AlignCenter w100 required ", placeholder: langdict.gl_pName, fancy: true }],
                footlink: [{ name: langdict.gl_Confirm, onclick: "saveDevice(\"" + ids + "\")" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }],
            });
        }

        function saveDevice(ids) {
            const e1 = document.getElementById("txtDeviceName");
            executePost({
                send: [{ action: "userSaveDevice", ids: ids, name: e1.value}],
                success: [{ "populateDevice": "data" }]
            });
        }
        function populateDevice(data) {
            let tmpT = x0(".n_prox_tmp");
            highlightArea(true, tmpT);
            overlayBoxClose();
            if (tmpT) {
                tmpT.querySelector(".devices_img span").innerText = data;
                tmpT ? tmpT.classList.remove("n_prox_tmp") : void 0;
            }
        }

        

    </script>


    <asp:UpdatePanel ID="updUsers" runat="server">
    <ContentTemplate>
        <asp:HiddenField ID="hAction" runat="server" />
        <asp:HiddenField ID="hActionValue" runat="server" />
        <asp:HiddenField ID="hActionValue2" runat="server" />
        <asp:HiddenField ID="hRedirect" runat="server" />
        <asp:HiddenField ID="hVerify" Value="" runat="server" ClientIDMode="Static" />

        <%--<div class="page_top_wTabs">
            <div class="container">
                <div class="content_title wMod">
                    <div style="float:right;clear:none; font-size:12px;" class="mdn">ID: <%= CustomerID %></div>
                    <h2><%: Title %></h2>
                </div>
                
            </div>
        </div>--%>

        <div class="container page_main clearfix">

            <div class="Settings_wrp borderRadius">
                <uc1:SettingsSideMenu runat="server" id="SettingsSideMenu" />

                <div class="Settings_content borderRadius" style="margin-bottom:200px;">
                    <div class="switch_tabs_component side">
                        <div class="switch_tabs_content dt w100 m0 bg-white">
                            <div id="security" class="switch_tab_box">
                                <h4 class="t-6 p30 m0 mdn"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Security") %></h4>

                                <div class="switch_tabs w100 sub">
                                    <!-- data-id variation of a sub menu > parent:sub -->
                                    <a class="switch_tab active" data-id="security:access" id="securityAccess"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Access") %></a>
                                    <a class="switch_tab" data-id="security:verify" id="securityVerify"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Verification") %></a>
                                    <a class="switch_tab" data-id="security:history" id="securityHistory"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "History") %></a>
                                    <a class="switch_tab" data-id="security:devices" id="securityDevices"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Devices") %></a>
                                    <a class="switch_tab" data-id="security:eventlog" id="securityEventLog"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Activity") %></a>
                                    <a class="switch_tab" data-id="security:approval" id="securityApproval" data-switchrun="loadAppRules()"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Approval") %></a>
                                </div>
                                
                                <div class="switch_tabs_component sub">
                                    <div id="access" class="switch_tab_box active">
                                        <a href="javascript:void(0)" class="switch_tab_sub_mobTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Access") %></a>
                                        <div class="switch_tab_box_inr">
                                            <div id="rstPass" class="form_regular fl cb mb0 mp0 mpb30">
                                                <h5 class="mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Password") %></h5>
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="txtPassOld"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Old Password") %></label>
                                                    <asp:TextBox ID="txtPassOld" runat="server" CssClass="form-control req" TextMode="Password" ClientIDMode="Static" AutoCompleteType="Disabled"></asp:TextBox>
                                                </div>
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="txtPassNew"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "New Password") %></label>
                                                    <asp:TextBox ID="txtPassNew" runat="server" CssClass="form-control req" TextMode="Password" ClientIDMode="Static" AutoCompleteType="Disabled"></asp:TextBox>
                                                </div>
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="txtPassConfirm"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pConfirmPass") %></label>
                                                    <asp:TextBox ID="txtPassConfirm" runat="server" CssClass="form-control req" TextMode="Password" ClientIDMode="Static" AutoCompleteType="Disabled"></asp:TextBox>
                                                </div>

                                                <input id="butPassword" type="button" value="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Change Password") %>" onclick="pa('resetpass')" class="btn btn-primary btn-w2 fl cl" />
                                            </div>

                                            <hr class="fl cb dt w100 p0 m0">
                                        
                                            <div id="rstPin"  class="form_regular fl cb mb0 mp0 mpb30 mpt30">
                                                <h5 class="mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "PIN code") %></h5>
                                                <div class="fg mb-3" id="oldPINF" runat="server">
                                                    <label class="form-label" for="txtPinOld"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Old PIN") %></label>
                                                    <asp:TextBox ID="txtPinOld" runat="server" CssClass="form-control req" TextMode="Password" ClientIDMode="Static" AutoCompleteType="Disabled"></asp:TextBox>
                                                </div>
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="txtPinNew"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "New PIN") %></label>
                                                    <asp:TextBox ID="txtPinNew" runat="server" CssClass="form-control req" TextMode="Password" pattern="[0-9]*" ClientIDMode="Static" AutoCompleteType="Disabled" MaxLength="10"></asp:TextBox>
                                                </div>
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="txtPinNew"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Confirm PIN") %></label>
                                                    <asp:TextBox ID="txtPinConfirm" runat="server" CssClass="form-control req" TextMode="Password" pattern="[0-9]*" ClientIDMode="Static" AutoCompleteType="Disabled"></asp:TextBox>
                                                </div>

                                                <input id="butPin" type="button" runat="server" onclick="pa('resetpin')" class="btn btn-primary btn-w2 fl cl" />
                                            </div>

                                            <hr class="fl cb dt w100 p0 m0">

                                            <div class="form_regular fl cb mb0 mp0 mpt30">
                                                <h5 class="mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Two-Factor Authentication") %></h5>
                                                <p><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "2faResetInfo") %></p>
                                                <input id="but2fa" type="button" value="Reset Code" onclick="pa('reset2fa')" class="btn btn-primary btn-w2 fl cl" />
                                            </div>
                                        </div>
                                    </div>
                                    <div id="verify" class="switch_tab_box">
                                        <a href="javascript:void(0)" class="switch_tab_sub_mobTitle">Verify</a>
                                        <div class="switch_tab_box_inr">
                                            <div id="security-verify" class="form_regular fl cb mb0 mp0">
                                                <h5 class="mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Verification") %></h5>
                                                <p><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "verificationInfo") %></p>
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="txtFirst"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "First Name") %>:</label>
                                                    <asp:TextBox ID="txtFirst" runat="server" CssClass="form-control mb-3" TextMode="SingleLine"></asp:TextBox>
                                                    <label class="form-label" for="txtLast"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Last Name") %>:</label>
                                                    <asp:TextBox ID="txtLast" runat="server" CssClass="form-control mb-3" TextMode="SingleLine"></asp:TextBox>
                                                    <label class="form-label" for="txtUserEmail"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Email Address") %>:</label>

                                                    <div class="input-group mb-3 accver_verify emailVerify <%=emailVerifiedCls %>">
                                                        <asp:TextBox ID="txtUserEmail" runat="server" CssClass="form-control" TextMode="SingleLine" ClientIDMode="static"></asp:TextBox>
                                                        <div class="input-group-append valbox_email">
                                                            <%=emailVerified %>
                                                            <a class="btn btn-default btn-icon verify_trig" href="javascript:void(0)" onclick="preVerify('email')"><span><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Verify") %></span></a>
                                                        </div>
                                                    </div>

                                                    <label class="form-label" for="txtUserMobile"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Mobile Phone") %>:</label>
                                                    <div class="input-group mb-3 accver_verify phoneVerify <%=phoneVerifiedCls %>">
                                                        <asp:DropDownList ID="cboPhoneCountry" runat="server" CssClass="form-select select2-phonecode" ClientIDMode="Static" onchange="phoneCodeInsert(this)"></asp:DropDownList>
                                                        <asp:TextBox ID="txtUserMobile" runat="server" CssClass="form-control" TextMode="SingleLine" onkeydown="phInput(this)" ClientIDMode="static"></asp:TextBox>
                                                        <div class="input-group-append valbox_phone">
                                                            <%=phoneVerified %>
                                                            <a class="btn btn-default btn-icon verify_trig" href="javascript:void(0)" onclick="preVerify('phone')"><span>Verify</span></a>
                                                        </div>
                                                    </div>

                                                    <br>

                                                    <label class="form-label" for="txtFirst"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Secret Question") %> 1:</label>
                                                    <asp:DropDownList ID="cboQuestion1" runat="server" CssClass="form-select mb-1"></asp:DropDownList>
                                                    <asp:TextBox ID="txtQuestion1" runat="server" CssClass="form-control mb-3" TextMode="SingleLine"></asp:TextBox>

                                                    <label class="form-label" for="txtFirst"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Secret Question") %> 2:</label>
                                                    <asp:DropDownList ID="cboQuestion2" runat="server" CssClass="form-select mb-1"></asp:DropDownList>
                                                    <asp:TextBox ID="txtQuestion2" runat="server" CssClass="form-control mb-3" TextMode="SingleLine"></asp:TextBox>

                                                    <label class="form-label" for="txtFirst"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Secret Question") %> 3:</label>
                                                    <asp:DropDownList ID="cboQuestion3" runat="server" CssClass="form-select mb-1"></asp:DropDownList>
                                                    <asp:TextBox ID="txtQuestion3" runat="server" CssClass="form-control mb-3" TextMode="SingleLine"></asp:TextBox>

                                                    <a href="javascript:void(0)" onclick='pa("resetq")' class="link-icon"><svg class="icon-refresh"><use xlink:href="/ui/public/content/icons/icons.svg#icon-refresh"></use></svg><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Reset Secret Questions") %></a>
                                                
                                                </div>                
                                            
                                                <br>

                                                <div class="fg mb-3">
                                                    <label class="form-label" for="txtEmailSecretCode"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Email Secret Code") %>:</label>
                                                    <asp:TextBox ID="txtUserEmailSecretCode" runat="server" CssClass="form-control"></asp:TextBox>
                                                    <small><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "verificationInfo2") %></small>
                                                </div>
                                                <input id="butSaveUser" type="button" value="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Save") %>" onclick="saveUser()" class="btn btn-primary btn-w2" />
                                            </div>
                                        </div>
                                    </div>
                                    <div id="history" class="switch_tab_box">
                                        <a href="javascript:void(0)" class="switch_tab_sub_mobTitle">History</a>
                                        <div class="switch_tab_box_inr">
                                            <div class="form_regular fl cb mb0 mp0">
                                                <h5 class="mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Self-Destructing History") %></h5>
                                                <p><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "eraseHistoryInfo") %></p>
                                                <asp:DropDownList ID="cboHistory" runat="server" CssClass="form-select" AutoPostBack="True">
                                                </asp:DropDownList>
                                            </div>
                                        </div>
                                    </div>
                                    <div id="devices" class="switch_tab_box">
                                        <a href="javascript:void(0)" class="switch_tab_sub_mobTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Devices") %></a>
                                        <div class="switch_tab_box_inr">
                                            <div class="p30 dt w100 mp0">
                                                <h5 class="mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Devices") %></h5>
                                                <p><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "devicesInfo") %></p>
                                                <asp:PlaceHolder ID="phDevices" runat="server" ></asp:PlaceHolder>
                                            </div>
                                        </div>
                                    </div>
                                    <div id="eventlog" class="switch_tab_box">
                                        <a href="javascript:void(0)" class="switch_tab_sub_mobTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Events") %></a>
                                        <div class="switch_tab_box_inr">
                                            <div class="p30 dt w100 mp0">
                                                <h5 class="mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Recent Activity") %></h5>
                                                <asp:PlaceHolder ID="phEventLog" runat="server" ></asp:PlaceHolder>
                                            </div>
                                        </div>
                                    </div>
                                    <div id="approval" class="switch_tab_box">
                                        <a href="javascript:void(0)" class="switch_tab_sub_mobTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Approval") %></a>
                                        <div class="switch_tab_box_inr">
                                            <div class="p30 dt w100 mp0">                                                
                                                <div id="approvalSimple" class="fg mb-3 active">
                                                    <h5 class="db mb-1"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Admin SMS Verifications") %></h5>
                                                    <p><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "adminSMSInfo") %></p>
                                                    <div class='modCheckBox'>
                                                        <asp:CheckBox runat="server" ID="chkConfirmOutgoing" ClientIDMode="Static" />
                                                        <label class="form-label" for='chkConfirmOutgoing'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "SMS Verifications") %>:</label>
                                                    </div>
                                                </div> 

                                                <hr>

                                                <div id="bbaSvelte-Approvals"></div>

                                                
                                                
    
                                                <%--<div id="approvalAdvanced" class="fg mb-3">
                                                    <h5 class="db mb-1"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Custom Outgoing Rules") %></h5>
                                                    <p><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "adminSMSInfo") %></p>

                                                    <a href="javascript:void(0)" onclick="approvalRulesCall('advanced')" class="btn btn-primary">Add a Rule</a>
                                                    <div id="approvalRulesNew" style="display:none;"></div>
                                                    <div id="approvalRules" style="display:none;"></div>

                                                </div>--%>
<%--                                                <input id="btnApprovalRules" type="button" value="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Save") %>" onclick="pa('approvalrules')" class="btn btn-primary btn-w2" />--%>
                                            
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            </div>

                            <div id="accounting" class="switch_tab_box">
                                <h4 class="t-6 p30 m0 mdn"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Accounting Information") %></h4>

                                <div class="switch_tabs w100 sub">
                                    <!-- data-id variation of a sub menu > parent:sub -->
                                    <a class="switch_tab active" data-id="accounting:billing" id="accountingBilling"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Billing") %></a>
                                    <a class="switch_tab" data-id="accounting:quickbooks" id="accountingQuickBooks"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Quickbooks") %></a>
                                </div>

                                <div class="switch_tabs_component sub">
                                        <div id="billing" class="switch_tab_box active">
                                            <a href="javascript:void(0)" class="switch_tab_sub_mobTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Billing") %></a>
                                            <div class="switch_tab_box_inr">
                                                <div class="form_regular fl cb mb0 mp0">
                                                    <h5 class="mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Billing Information") %></h5>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="txtBillToHTML"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Invoice bill to block") %> (<small><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Name / Address") %></small>):</label>

                                                        <label class="form-label" for="txtPassNew"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Company") %></label>
                                                        <asp:TextBox ID="txtCompany" runat="server" CssClass="form-control req" TextMode="SingleLine" ClientIDMode="Static" AutoCompleteType="Disabled"></asp:TextBox>
                                                    </div>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="txtPassNew"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Phone") %></label>
                                                        <asp:TextBox ID="txtPhone" runat="server" CssClass="form-control req" TextMode="SingleLine" ClientIDMode="Static" AutoCompleteType="Disabled"></asp:TextBox>
                                                    </div>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="txtPassNew"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Country") %></label>
                                                        <asp:TextBox ID="cboCountry" runat="server" CssClass="form-control req" TextMode="SingleLine" ClientIDMode="Static" AutoCompleteType="Disabled"></asp:TextBox>
                                                    </div>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="txtPassNew"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Address 1") %></label>
                                                        <asp:TextBox ID="txtAddress1" runat="server" CssClass="form-control req" TextMode="SingleLine" ClientIDMode="Static" AutoCompleteType="Disabled"></asp:TextBox>
                                                    </div>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="txtPassNew"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Address 2") %></label>
                                                        <asp:TextBox ID="txtAddress2" runat="server" CssClass="form-control req" TextMode="SingleLine" ClientIDMode="Static" AutoCompleteType="Disabled"></asp:TextBox>
                                                    </div>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="txtPassNew"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "City") %></label>
                                                        <asp:TextBox ID="txtCity" runat="server" CssClass="form-control req" TextMode="SingleLine" ClientIDMode="Static" AutoCompleteType="Disabled"></asp:TextBox>
                                                    </div>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="txtPassNew"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "State") %></label>
                                                        <asp:TextBox ID="cboState" runat="server" CssClass="form-control req" TextMode="SingleLine" ClientIDMode="Static" AutoCompleteType="Disabled"></asp:TextBox>
                                                    </div>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="txtPassNew"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Zip") %></label>
                                                        <asp:TextBox ID="txtZip" runat="server" CssClass="form-control req" TextMode="SingleLine" ClientIDMode="Static" AutoCompleteType="Disabled"></asp:TextBox>
                                                        <br>
                                                        <input id="butSaveCustomerBilling" type="button" value="Save" onclick="saveCustomer()" class="btn btn-primary btn-w2 fl cl" />
                                                    </div>
                                                </div>
                                            </div>
                                        </div>

                                        <div id="quickbooks" class="switch_tab_box">
                                            <a href="javascript:void(0)" class="switch_tab_sub_mobTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Quickbooks") %></a>
                                            <div class="switch_tab_box_inr">
                                                <div class="form_regular fl cb mb0 mp0">     
                                                <h5 class="mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Quickbooks Information") %></h5>
                                               <%If HasPublicInvoice Then %>
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="txtCompanyPublic"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Accounting Company Public ID") %>:</label>
                                                    <br />
                                                    <asp:TextBox ID="txtCompanyPublic" runat="server" style="width:33%;display:inline;" CssClass="form-control" ></asp:TextBox> 
                                                    <asp:DropDownList ID="cboProxyPublic" runat="server" style="width:66%;display:inline;" CssClass="form-select"></asp:DropDownList>
                                                    <%If txtCompanyPublic.Text = "" Then  %>
                                                    <button id="butPublicToken" type="button" onclick="getQBURL(1)" class="btn btn-primary btn-sm" style="margin-top:10px;"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Get Token") %></button>
                                                    <%else %>
                                                    <button id="butPublicToken2" type="button" onclick="getQBURL(1)" class="btn btn-primary btn-sm" style="margin-top:10px;"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Refresh Token") %></button>
                                                    <button id="butPublicIncome" type="button" onclick="newIncomeCategory(2)" class="btn btn-primary btn-sm" style="margin-top:10px;"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "New Income Category") %></button>
                                                    <%End if %>
                                                </div>
                                                <hr>
                                                <%End if%>
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="txtCompanyPrivate">Accounting Company <%if HasPublicInvoice Then %>Private <%end if%>ID:</label>
                                                    <br />
                                                    <asp:TextBox ID="txtCompanyPrivate" runat="server" style="width:33%;display:inline;" CssClass="form-control"></asp:TextBox> 
                                                    <asp:DropDownList ID="cboProxyPrivate" runat="server" style="width:66%;display:inline;" CssClass="form-select"></asp:DropDownList>
                                                    <%If txtCompanyPrivate.Text = "" Then  %>
                                                    <button id="butPrivateToken" type="button" onclick="getQBURL(2)" class="btn btn-secondary btn-sm" style="margin-top:10px;"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Get Token") %></button>
                                                    <%else %>
                                                    <button id="butPrivateToken2" type="button" onclick="getQBURL(2)" class="btn btn-secondary btn-sm" style="margin-top:10px;"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Refresh Token") %></button>
                                                    <button id="butPrivateIncome" type="button" onclick="newIncomeCategory(1)" class="btn btn-secondary btn-sm" style="margin-top:10px;"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "New Income Category") %></button>
                                                    <%End if %>
                                                </div>
                                                <hr>
                                                <input id="butSaveCustomerQuickbooks" type="button" value="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Save") %>" onclick="saveCustomer()" class="btn btn-primary btn-w2 fl cl" />
                                                <a href="javascript:void(qbReset())" class="btn btn-default fr cr"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Reset QuickBooks Cache") %></a>
                                                <a href="javascript:void(qbDelink())" class="btn btn-default fr cr"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Remove") %></a>
                                            </div>
                                            </div>
                                        </div>
                                </div>


                            </div>
                            <div id="notify" class="switch_tab_box">
                                <h4 class="t-6 p30 m0 mdn"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Notifications") %></h4>
                                <div id="divNotify" runat="server" class="divNotify w100">
                                    <div class="p30 pt0 mbg-white mp30">        
                                        <p><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "notificationInfo") %></p>

                                        <hr>
                                        <div class='fg mb-3 row'>
                                            <Label Class='col-12 col-md-3 col-form-label'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Outgoing Payment") %>:</label>
                                            <div class='col-9 modCheckBoxesWrp'>
                                                <div class='modCheckBox'>
                                                    <asp:CheckBox runat="server" ID="chkNotifyPaymentSMS" ClientIDMode="Static" />
                                                    <label class="form-label" for='chkNotifyPaymentSMS'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "SMS") %></label>
                                                </div>
                                                <div class='modCheckBox'>
                                                    <asp:CheckBox runat="server" ID="chkNotifyPaymentEmail" ClientIDMode="Static" />
                                                    <label class="form-label" for='chkNotifyPaymentEmail'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Email") %></label>
                                                </div>
                                            </div>
                                        </div>
                                        <div class='fg mb-3 row'>
                                            <Label Class='col-12 col-md-3 col-form-label'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Outgoing Payment Complete") %>:</label>
                                            <div class='col-9 modCheckBoxesWrp'>
                                                <div class='modCheckBox'>
                                                    <asp:CheckBox runat="server" ID="chkNotifyPaymentCompleteSMS" ClientIDMode="Static" />
                                                    <label class="form-label" for='chkNotifyPaymentCompleteSMS'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "SMS") %></label>
                                                </div>
                                                <div class='modCheckBox'>
                                                    <asp:CheckBox runat="server" ID="chkNotifyPaymentCompleteEmail" ClientIDMode="Static" />
                                                    <label class="form-label" for='chkNotifyPaymentCompleteEmail'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Email") %></label>
                                                </div>
                                            </div>
                                        </div>
                                        <div class='fg mb-3 row'>
                                            <Label Class='col-12 col-md-3 col-form-label'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Incoming Payment") %>:</label>
                                            <div class='col-9 modCheckBoxesWrp'>
                                                <div class='modCheckBox'>
                                                    <asp:CheckBox runat="server" ID="chkNotifyIncomeSMS" ClientIDMode="Static" />
                                                    <label class="form-label" for='chkNotifyIncomeSMS'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "SMS") %></label>
                                                </div>
                                                <div class='modCheckBox'>
                                                    <asp:CheckBox runat="server" ID="chkNotifyIncomeEmail" ClientIDMode="Static" />
                                                    <label class="form-label" for='chkNotifyIncomeEmail'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Email") %></label>
                                                </div>
                                            </div>
                                        </div>
                                        <div class='fg mb-3 row'>
                                            <Label Class='col-12 col-md-3 col-form-label'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "New Entity Created") %>:</label>
                                            <div class='col-9 modCheckBoxesWrp'>
                                                <div class='modCheckBox'>
                                                    <asp:CheckBox runat="server" ID="chkNotifyNewPayeeSMS" ClientIDMode="Static" />
                                                    <label class="form-label" for='chkNotifyNewPayeeSMS'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "SMS") %></label>
                                                </div>
                                                <div class='modCheckBox'>
                                                    <asp:CheckBox runat="server" ID="chkNotifyNewPayeeEmail" ClientIDMode="Static" />
                                                    <label class="form-label" for='chkNotifyNewPayeeEmail'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Email") %></label>
                                                </div>
                                            </div>
                                        </div>

                                        <div id="divAdminNotify" runat="server">
                                            <div class='fg mb-3 row'>
                                                <Label Class='col-12 col-md-3 col-form-label'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "User Sign-in") %>:</label>
                                                <div class='col-9 modCheckBoxesWrp'>
                                                    <div class='modCheckBox'>
                                                        <asp:CheckBox runat="server" ID="chkSigninAlertSMS" ClientIDMode="Static" />
                                                        <label class="form-label" for='chkSigninAlertSMS'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "SMS") %></label>
                                                    </div>
                                                </div>
                                            </div>                                                                                   
                                        </div>

                                        <hr>

                                        <input id="butSaveNotification" type="button" value="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Save") %>" onclick="pa('changenotify')" class="btn btn-primary btn-w2" />
                                    </div>

                                </div>
                            </div>
                            <div id="gateway" class="switch_tab_box">
                                <div id="divGateway" runat="server" class="w100">
                                    <h4 class="t-6 p30 m0 mdn"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Gateway") %></h4>

                                    <div class="switch_tabs w100 sub">
                                        <!-- data-id variation of a sub menu > parent:sub -->
                                        <a class="switch_tab active" data-id="gateway:gactivity" id="gatewayActivity"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Activity") %></a>
                                        <a class="switch_tab" data-id="gateway:gsettings" id="gatewaySettings"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Settings") %></a>
                                        <a class="switch_tab" data-id="gateway:gfee" id="gatewayfee" runat="server">Fee Settings</a>
                                    </div>

                                    <div class="switch_tabs_component sub">
                                        <div id="gactivity" class="switch_tab_box active">
                                            <a href="javascript:void(0)" class="switch_tab_sub_mobTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Activity") %></a>
                                            <h4>No Activity</h4>
                                        </div>

                                        <div id="gsettings" class="switch_tab_box">
                                            <a href="javascript:void(0)" class="switch_tab_sub_mobTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Settings") %></a>
                                            <div class="switch_tab_box_inr">
                                                <div class="form_regular fl cb mb0 mp0">
                                                    <h5 class="db mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "API Information") %></h5>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="txtAPIkey"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "API Key") %>:</label>
                                                        <div class="input-group mb-3 btn-combo">
                                                            <asp:TextBox ID="txtAPIkey" runat="server" CssClass="form-control" ReadOnly="True" ClientIDMode="Static"></asp:TextBox>
                                                            <div class="input-group-append">
                                                                <button id="btnMerchAPICopy" data-tooltip="Copy" type="button" onclick="copyTextToClipboard(this,'API KEY')" class="btn btn-default btn-icon"><svg class="icon-files"><use xlink:href="/ui/public/content/icons/icons.svg#icon-files"></use></svg>&nbsp;</button>
                                                            </div>
                                                        </div>
                                                    </div>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="txtAPISecret"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Secret Key") %>:</label>
                                                        <div class="input-group mb-3 btn-combo">
                                                            <asp:TextBox ID="txtAPISecret" runat="server" CssClass="form-control" ReadOnly="True" ClientIDMode="Static"></asp:TextBox>
                                                            <div class="input-group-append">
                                                                <button id="btnMerchAPICopy" data-tooltip="Copy" type="button" onclick="copyTextToClipboard(this,'SECRET KEY')" class="btn btn-default btn-icon"><svg class="icon-files"><use xlink:href="/ui/public/content/icons/icons.svg#icon-files"></use></svg>&nbsp;</button>
                                                            </div>
                                                        </div>
                                                    </div>
                                                    <div class="fg mb-3">
                                                        <a href="javascript:void(0)" class="btn btn-primary" onclick="merchNewApi()">Generate New</a>
                                                    </div>
                                                    <br>

                                                    <h5 class="db mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Billing Information") %></h5>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="cboGatewayRefunds"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Refunds") %>:</label>
                                                        <asp:DropDownList ID="cboGatewayRefunds" runat="server" CssClass="form-select" AutoPostBack="True">
                                                        </asp:DropDownList>
                                                    </div>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="cboGatewayFee"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Transaction Fees") %>:</label>
                                                        <asp:DropDownList ID="cboGatewayFee" runat="server" CssClass="form-select" AutoPostBack="True">
                                                        </asp:DropDownList>
                                                    </div>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="cboGatewayChargeback"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Chargeback") %>:</label>
                                                        <asp:DropDownList ID="cboGatewayChargeback" runat="server" CssClass="form-select" AutoPostBack="True">
                                                        </asp:DropDownList>
                                                    </div>
                                                    <br>

                                                    <h5 class="db mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Payment Method") %></h5>

                                                    <div class="">
                                                        <%= CChtml%>
                                                    </div>
                                                    <br>

                                                    <a href="javascript:void(0)" class="btn btn-primary" onclick="mercCard()">Add New Card</a>
                                                </div>
                                            </div>
                                        </div>

                                        <div id="divGatewayFees" runat="server">
                                            <a href="javascript:void(0)" class="switch_tab_sub_mobTitle">Fee Settings</a>
                                            <div class="switch_tab_box_inr">
                                                <div id="gfee" class="switch_tab_box" >

                                                    <div class="form_regular fl cb mb0 mp0">
                                                        <h5 class="db mb-4">Reserve</h5>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtGatewayReserveD">Reserve $:</label>
                                                            <asp:TextBox ID="txtGatewayReserveD" runat="server" data-format="currency" CssClass="form-control req" ClientIDMode="Static"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtGatewayReserveP">Reserve %:</label>
                                                            <asp:TextBox ID="txtGatewayReserveP" runat="server" CssClass="form-control req" ClientIDMode="Static" TextMode="Number"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtGatewayDaysHold">Days Hold:</label>
                                                            <asp:TextBox ID="txtGatewayDaysHold" runat="server" CssClass="form-control req" ClientIDMode="Static" TextMode="Number"></asp:TextBox>
                                                        </div>            
                                                        <br>

                                                        <h5 class="db mb-4">Charge Fees</h5>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtGatewayCCLocalSwipeFee">CC Local Swipe %:</label>
                                                            <asp:TextBox ID="txtGatewayCCLocalSwipeFee" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtGatewayCCInterSwipeFee">CC Inter Swipe %:</label>
                                                            <asp:TextBox ID="txtGatewayCCInterSwipeFee" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtGatewayDebitLocalSwipeFee">Debit Local Swipe %:</label>
                                                            <asp:TextBox ID="txtGatewayDebitLocalSwipeFee" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtGatewayDebitInterSwipeFee">Debit Inter Swipe %:</label>
                                                            <asp:TextBox ID="txtGatewayDebitInterSwipeFee" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtGatewayCardKeyedSwipeFee">Card Keyed %:</label>
                                                            <asp:TextBox ID="TextBox1" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtGatewayApplePayLocalFee">Applepay Local %:</label>
                                                            <asp:TextBox ID="txtGatewayApplePayLocalFee" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtGatewayApplePayInterFee">Applepay Inter %:</label>
                                                            <asp:TextBox ID="txtGatewayApplePayInterFee" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtGatewayTransactionFee">Transaction $:</label>
                                                            <asp:TextBox ID="txtGatewayTransactionFee" runat="server" CssClass="form-control" data-format="currency"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtGatewayMinMonthlyFee">Min Monthly $:</label>
                                                            <asp:TextBox ID="txtGatewayMinMonthlyFee" runat="server" CssClass="form-control" data-format="currency"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtGatewayChargebackFee">Chargeback $:</label>
                                                            <asp:TextBox ID="txtGatewayChargebackFee" runat="server" CssClass="form-control" data-format="currency"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtGatewayRetrievalFee">Retrieval $:</label>
                                                            <asp:TextBox ID="txtGatewayRetrievalFee" runat="server" CssClass="form-control" data-format="currency"></asp:TextBox>
                                                        </div>
                                                    </div>
                                                        <hr class="fl cb w100 dt p0 m0">
                                                        <div class="form_regular fl cb">
                                                            <input id="butSaveGatewayFee" type="button" value="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Save Settings") %>" class="btn btn-primary btn-w2" />
                                                        </div>
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            </div>
                            <div id="cus" class="switch_tab_box">
                                <div id="divCustomer" runat="server" class="w100">

                                    <h4 class="t-6 p30 m0 mdn"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Customer Information") %></h4>

                                    <div class="switch_tabs w100 sub">
                                        <!-- data-id variation of a sub menu > parent:sub -->
                                        <a class="switch_tab active" data-id="cus:customer" id="cusCustomer"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Customer Settings") %></a>
                                        <a class="switch_tab" data-id="cus:fee" id="cusFee" runat="server">Fee Settings</a>
                                    </div>

                                    <div class="switch_tabs_component sub">
                                    
                                        <div id="customer" class="switch_tab_box active">
                                            <a href="javascript:void(0)" class="switch_tab_sub_mobTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Customer Settings") %></a>
                                            <div class="switch_tab_box_inr">
                                                <div class="form_regular fl cb mb0 mp0">

                                                    <h5 class="db mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Customer Information") %></h5>

                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="cboStatus"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Status") %>:</label>
                                                        <asp:DropDownList ID="cboStatus" runat="server" CssClass="form-select" AutoPostBack="True">
                                                        </asp:DropDownList>
                                                    </div>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="txtName"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Title") %>:</label>
                                                        <asp:TextBox ID="txtName" runat="server" CssClass="form-control"></asp:TextBox>
                                                    </div>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="txtGroup"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Group") %>:</label>
                                                        <asp:TextBox ID="txtGroup" runat="server" CssClass="form-control"></asp:TextBox>
                                                    </div>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="txtGroup"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Max ETH Transaction Cost $") %>:</label>
                                                        <asp:TextBox ID="txtMaxEthGasPrice" runat="server" CssClass="form-control"></asp:TextBox>
                                                    </div>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="txtGroup"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Language") %>:</label>
                                                        <asp:DropDownList ID="cboLanguage" runat="server" CssClass="form-select" AutoPostBack="True">
                                                        </asp:DropDownList>
                                                    </div>



                                                    <br>

                                                    <h5 class="db mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Backup Wallets") %></h5>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="txtDumpETH">Eth / Erc20:</label>
                                                        <asp:TextBox ID="txtDumpETH" runat="server" CssClass="form-control"></asp:TextBox>
                                                    </div>
                                                    <div class="fg mb-3">
                                                        <label class="form-label" for="txtDumpBTC">BTC:</label>
                                                        <asp:TextBox ID="txtDumpBTC" runat="server" CssClass="form-control"></asp:TextBox>
                                                    </div>

                                                    <div id="divSettingsProfile" runat="server">
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="cboTier">Tier:</label>
                                                            <asp:DropDownList ID="cboTier" runat="server" CssClass="form-select" AutoPostBack="True">
                                                                <asp:ListItem Value="1" Text="Tier 1 - Single:100 / Daily:100 / Annual:500"></asp:ListItem>
                                                                <asp:ListItem Value="2" Text="Tier 2 - Single:1000 / Daily:1000 / Annual:10000"></asp:ListItem>
                                                                <asp:ListItem Value="3" Text="Tier 3 - Single:1000 / Daily:10000 / Annual:500000"></asp:ListItem>
                                                                <asp:ListItem Value="4" Text="Tier 4 - Daily:100000 / Annual:5000000"></asp:ListItem>
                                                                <asp:ListItem Value="5" Text="Tier 5 - Annual:10000000"></asp:ListItem>
                                                            </asp:DropDownList>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtTempWallet">Temporary Wallet:</label>
                                                            <asp:TextBox ID="txtTempWallet" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtTempWalletPrivateKey">Temporary Wallet Private Key:</label>
                                                            <asp:TextBox ID="txtTempWalletPrivateKey" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtTempWalletAgreementHook">Temporary Wallet Agreement Webhook:</label>
                                                            <asp:TextBox ID="txtTempWalletAgreementHook" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtTempWalletRightSignatureAPI">Temporary Wallet RighSignature API:</label>
                                                            <asp:TextBox ID="txtTempWalletRightSignatureAPI" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>

                                                        <br>
                                                        <h5 class="db mb-4">Wallets</h5>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtWallet">Balance Wallet:</label>
                                                            <asp:TextBox ID="txtWallet" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtPrivateKey">Balance Wallet Private Key:</label>
                                                            <asp:TextBox ID="txtPrivateKey" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>

                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtRefundWallet">Refund Wallet:</label>
                                                            <asp:TextBox ID="txtRefundWallet" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtRefundWalletPrivateKey">Refund Wallet Private Key:</label>
                                                            <asp:TextBox ID="txtRefundWalletPrivateKey" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>

                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtServiceWallet">Service Wallet:</label>
                                                            <asp:TextBox ID="txtServiceWallet" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtServiceFee">Service Fee %:</label>
                                                            <asp:TextBox ID="txtServiceFee" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtTaxFee">Tax Fee %:</label>
                                                            <asp:TextBox ID="txtTaxFee" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>

                                                        <br>
                                                        <h5 class="db mb-4">Signer Settings</h5>
                                                            <div class="fg mb-3">
                                                                <label class="form-label" for="txtSignerName">Signer Name:</label>
                                                                <asp:TextBox ID="txtSignerName" runat="server" CssClass="form-control"></asp:TextBox>
                                                            </div>
                                                            <div class="fg mb-3">
                                                                <label class="form-label" for="txtSignerEmail">Signer Email:</label>
                                                                <asp:TextBox ID="txtSignerEmail" runat="server" CssClass="form-control"></asp:TextBox>
                                                            </div>
                                                            <div class="fg mb-3 mb0">
                                                                <asp:CheckBox runat="server" id="chkOutgoinAgreement" Text ="&nbsp;Outgoing Agreements" />
                                                            </div>

                                                    </div>
                                                </div>

                                                <hr class="fl cb w100 dt p0 m0">

                                                <div class="form_regular fl cb">
                                                    <input id="butSaveCustomerSettings" type="button" value="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Save Settings") %>" onclick="saveCustomer()" class="btn btn-primary btn-w2" />
                                                </div>
                                            </div>
                                        </div>

                                        <div id="fee" class="switch_tab_box">
                                            <a href="javascript:void(0)" class="switch_tab_sub_mobTitle">Fee Settings</a>
                                            <div class="switch_tab_box_inr">
                                                    <div class="form_regular fl cb mb0 mp0">

                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="cboWalletType">Base Transaction Fee %</label>
                                                            <asp:TextBox ID="txtExchangeFee" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="cboWalletType">Fee Replenishment Min $</label>
                                                            <asp:TextBox ID="txtFeeReplenishMin" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                        <div class="fg mb-3">
                                                            <label class="form-label" for="txtFeeServiceWallet">Fee Wallet:</label>
                                                            <asp:TextBox ID="txtFeeServiceWallet" runat="server" CssClass="form-control"></asp:TextBox>
                                                        </div>
                                                   
                                                    </div>

                                                    <hr class="fl cb w100 dt p0 m0">

                                                    <div class="form_regular fl cb mb0 mp0">
                                                        <div class="fg mb-3">
                                                            <label for="cboWalletType" class="db mb-3 h6 t-6 form-label">Wallet</label>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Type:</label>
                                                                <div class="col-9">
                                                                    <asp:DropDownList ID="cboWalletType" CssClass="form-select" runat="server"><asp:ListItem Value="" Text="None (true cost)" /><asp:ListItem Value="1" Text="Free" /><asp:ListItem Value="2" Text="Cost + Cost Based %" /><asp:ListItem Value="3" Text="Gross Based %" /><asp:ListItem Value="4" Text="Flat $" /></asp:DropDownList>
                                                                </div>
                                                            </div>
      
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Amount:</label> 
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtWalletFee" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletMin" class="col-sm-3 col-form-label">Min $ Profit:</label> 
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtWalletMin" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletMax" class="col-sm-3 col-form-label">Max $ Profit:</label> 
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtWalletMax" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                        </div>
                                                    </div>

                                                    <hr class="fl cb w100 dt p0 m0">

                                                    <div class="form_regular fl cb mb0 mp0">
                                                        <div class="fg mb-3">
                                                            <label for="cboExType" class="db mb-3 h6 t-6 form-label">Exchange</label>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Type:</label>
                                                                <div class="col-9">
                                                                    <asp:DropDownList ID="cboExType" runat="server" CssClass="form-select"><asp:ListItem Value="" Text="None (true cost)" /><asp:ListItem Value="1" Text="Free" /><asp:ListItem Value="2" Text="Cost + Cost Based %" /><asp:ListItem Value="3" Text="Gross Based %" /><asp:ListItem Value="4" Text="Flat $" /></asp:DropDownList>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 t-6 col-form-label">Amount:</label>
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtExFee" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Min $ Profit:</label>
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtExMin" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Max $ Profit:</label>
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtExMax" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                        </div>
                                                   </div>

                                                    <hr class="fl cb w100 dt p0 m0">

                                                    <div class="form_regular fl cb mb0 mp0">
                                                        <div class="fg mb-3">
                                                            <label for="cboAnonymous" class="db mb-3 h6 t-6 form-label">Anonymous</label>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Type:</label>
                                                                <div class="col-9">
                                                                    <asp:DropDownList ID="cboAnonymous" runat="server" CssClass="form-select"><asp:ListItem Value="" Text="None (true cost)" /><asp:ListItem Value="1" Text="Free" /><asp:ListItem Value="2" Text="Cost + Cost Based %" /><asp:ListItem Value="3" Text="Gross Based %" /><asp:ListItem Value="4" Text="Flat $" /></asp:DropDownList>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Amount:</label>
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtAnonymousFee" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Min $ Profit:</label>
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtAnonymousMin" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Max $ Profit:</label>
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtAnonymousMax" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                        </div>
                                                   </div>

                                                    <hr class="fl cb w100 dt p0 m0">

                                                    <div class="form_regular fl cb mb0 mp0">
                                                        <div class="fg mb-3">
                                                            <label for="cboWithdrawCoinbase" class="db mb-3 h6 t-6 form-label">Coinbase Withdrawal</label>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Type:</label>
                                                                <div class="col-9">
                                                                    <asp:DropDownList ID="cboWithdrawCB" runat="server" CssClass="form-select"><asp:ListItem Value="" Text="None (true cost)" /><asp:ListItem Value="1" Text="Free" /><asp:ListItem Value="2" Text="Cost + Cost Based %" /><asp:ListItem Value="3" Text="Gross Based %" /><asp:ListItem Value="4" Text="Flat $" /></asp:DropDownList>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Amount:</label>
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtWithdrawCBFee" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Min $ Profit:</label>
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtWithdrawCBFeeMin" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Max $ Profit:</label>
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtWithdrawCBFeeMax" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                        </div>
                                                    </div>

                                                    <hr class="fl cb w100 dt p0 m0">

                                                    <div class="form_regular fl cb mb0 mp0">
                                                        <div class="fg mb-3">
                                                            <label for="cboWithdrawCoinbase" class="db mb-3 h6 t-6 form-label">Sendwyre Withdrawal USDC</label>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Type:</label>
                                                                <div class="col-9">
                                                                    <asp:DropDownList ID="cboWithdrawSWusdc" runat="server" CssClass="form-select"><asp:ListItem Value="" Text="None (true cost)" /><asp:ListItem Value="1" Text="Free" /><asp:ListItem Value="2" Text="Cost + Cost Based %" /><asp:ListItem Value="3" Text="Gross Based %" /><asp:ListItem Value="4" Text="Flat $" /></asp:DropDownList>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Amount:</label>
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtWithdrawSWusdcFee" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Min $ Profit:</label>
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtWithdrawSWusdcMin" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Max $ Profit:</label>
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtWithdrawSWusdcMax" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                        </div>
                                                   </div>

                                                    <hr class="fl cb w100 dt p0 m0">

                                                    <div class="form_regular fl cb mb0 mp0">
                                                        <div class="fg mb-3">
                                                            <label for="cboWithdrawSWoth" class="db mb-3 h6 t-6 form-label">Sendwyre Withdrawal Other</label>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Type:</label>
                                                                <div class="col-9">
                                                                    <asp:DropDownList ID="cboWithdrawSWoth" runat="server" CssClass="form-select"><asp:ListItem Value="" Text="None (true cost)" /><asp:ListItem Value="1" Text="Free" /><asp:ListItem Value="2" Text="Cost + Cost Based %" /><asp:ListItem Value="3" Text="Gross Based %" /><asp:ListItem Value="4" Text="Flat $" /></asp:DropDownList>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Amount:</label>
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtWithdrawSWothFee" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Min $ Profit:</label>
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtWithdrawSWothMin" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Max $ Profit:</label>
                                                                <div class="col-9">
                                                                    <asp:TextBox ID="txtWithdrawSWothMax" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                        </div>
                                                    </div>

                                                    <hr class="fl cb w100 dt p0 m0">

                                                    <div class="form_regular fl cb mb0 mp0">
                                                        <div class="fg mb-3">
                                                            <label for="cboCard" class="db mb-3 h6 t-6 form-label">Card</label>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Type:</label>
                                                                <div class="col-9">
                                                                    <asp:DropDownList ID="cboCard" runat="server" CssClass="form-select"><asp:ListItem Value="" Text="None (true cost)" /><asp:ListItem Value="1" Text="Free" /><asp:ListItem Value="2" Text="Cost + Cost Based %" /><asp:ListItem Value="3" Text="Gross Based %" /><asp:ListItem Value="4" Text="Flat $" /></asp:DropDownList>
                                                                </div>
                                                            </div>
                                                            <div class="fg mb-3 row">
                                                                <label for="txtWalletFee" class="col-sm-3 col-form-label">Amount:</label>
                                                                <div class="col-9">
                                                                     <asp:TextBox ID="txtCardFee" runat="server" CssClass="form-control"></asp:TextBox>
                                                                </div>
                                                            </div>
                                                        </div>
                                                   </div>

                                                    <hr class="fl cb w100 dt p0 m0">

                                                    <div class="form_regular fl cb">
                                                        <input id="butSaveCustomerFee" type="button" value="Save Settings" onclick="saveCustomer()" class="btn btn-primary btn-w2" />
                                                    </div>
                                            </div>
                                        </div>

                                    </div>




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
            loadSelect2(false);
        });
    });



    let appSimpleInput = x0("#chkConfirmOutgoing");
    let appCustomInput = x0("#chkConfirmOutgoingRules");
    appSimpleInput.addEventListener('change', (event) => {
        approvalRulesCall('basic');
    });

    function showMenuButtons() {
        [].forEach.call(document.querySelectorAll('#approvalRules .wa'), function (element) {
            element.style.display = '';
        });
    }

    function approvalRulesCall(type) {
        if (type == "basic") {
            if (chkConfirmOutgoing.checked) {
                postAjax("/api/Site/usersSaveConfirmPayment", { chkConfirmOutgoing: 1 });
            } else {
                postAjax("/api/Site/usersSaveConfirmPayment", { chkConfirmOutgoing: 0 });
            }
            return;
        }
    }

    //function approvalRulesCall(type,id) {
    //    let el_approvalRulesNew = x0("#approvalRulesNew");
    //    let el_approvalRules = x0("#approvalRules");
    //    dID = id || "";
    //    if (type == "basic") {
    //        if (chkConfirmOutgoing.checked) {
    //            postAjax("/api/Site/usersSaveConfirmPayment", { chkConfirmOutgoing: 1 });
    //        } else {
    //            postAjax("/api/Site/usersSaveConfirmPayment", { chkConfirmOutgoing: 0 });
    //        }
    //        return;
    //    }

    //    if (dID == "") {
    //        el_approvalRules.before(el_approvalRulesNew)
    //        el_approvalRulesNew.style.display = "";
    //        el_approvalRules.style.display = "none";
    //    }
        
    //    loading ? loading.classList.add("visible") : void 0;
    //    postAjax("/api/Site/usersTransactionApprovalRules", {}, function (data) {
    //        loading ? loading.classList.remove("visible") : void 0;
    //        appData = JSON.parse(data);
    //        let dp = "";
    //        let approvees = "";
    //        let types = "";
    //        let dataTo = "";
    //        let dataFrom = "<option value='0'>Any</option>";
    //        let selected = "";

    //        let editApp = "";
    //        if (dID != "") {
    //            editApp = appData.rules[dID]
    //        }

    //        let isEdit = (typeof editApp == "object" ? true : false);

    //        //get type
    //        let typeArray = [{
    //                "name": `Any`,
    //                "id": "0",
    //            },{
    //                "name": `Gift Card`,
    //                "id": "1",
    //            }, {
    //                "name": `Account`,
    //                "id": "2",
    //            }, {
    //                "name": `Profile`,
    //                "id": "3",
    //            }];
    //        let tSelID = (isEdit ? editApp.To.typeID : "") || "0";
    //        typeArray.forEach(function (ta) {
    //            selected = (tSelID == "" ? (ta.id == "0" ? "selected" : "") : (ta.id == tSelID ? "selected" : ""));
    //            types += `<option ` + selected + ` value="` + ta.id +`">` + ta.name + `</option>`;
    //        });

    //        // get users for triggered by box
    //        selected = "";
    //        Object.keys(appData.users).forEach(function (cmi, index) {
    //            selected = (isEdit && editApp.TriggerBy.id == appData.users[cmi].id ? "selected" : "");
    //            if (index == 0) dp = `<option ` + (selected == "" ? "selected": "") +` value="0">Any</option>`;
    //            dp += `<option ` + selected + ` value='` + appData.users[cmi].id + `'>` + appData.users[cmi].name + `</option>`
    //        });

    //        // approvees
    //        let appUsers = ["1", "2", "3", "4", "5"];
    //        let objUsers = Object.keys(appData.users);
    //        let appOpt = "";
    //        let skipNext = [];
    //        let dis = "";
    //        let fillCount = 0;
    //        appUsers.forEach(function (apy, appIndex) {
    //            appOpt = "";
    //            let appIndexI = appIndex + 1;
    //            if (appIndex > 0) {
    //                dis = "disabled";
    //            }
    //            if (appIndexI == 1) {
    //                appIndexI = "1a";
    //            } else if (appIndexI == 2) {
    //                appIndexI = "2a";
    //            }
                
    //            let ruleApprovals = (isEdit ? [editApp.approveBy1.id, editApp.approveBy2.id, editApp.approveBy3.id, editApp.approveBy4.id, editApp.approveBy5.id] : "");
    //            let selC = 0;
    //            objUsers.forEach(function (cmi, index) {
    //                let disp = "";
    //                let sl = ""
    //                if (typeof ruleApprovals == "object" && ruleApprovals[appIndex] == appData.users[cmi].id) {
    //                    sl = "selected";
    //                    dis = "";
    //                    selC += 1;
    //                    fillCount += 1;
    //                }
    //                if (skipNext.includes(appData.users[cmi].id)) {
    //                    disp = "style='display:none;'";
    //                }
    //                //return; // removes this selected user from next approvees dropdowns (approval user must not be selected twice)
    //                appOpt += `<option ` + disp + ` ` + sl + ` value='` + appData.users[cmi].id + `'>` + appData.users[cmi].name + `</option>`;
    //                if (index + 1 == objUsers.length) {                        
    //                        appOpt = `<option  ` + (isEdit && objUsers.includes(editApp.approveBy1.id) ? "" : "selected") + ` value="0">User</option>` + appOpt;
    //                    //if (appIndex == 0) {
    //                    //} else {
    //                    //    appOpt = `<option value="0" ` + (selC < 1 ? "selected" : "") + ` >Disabled</option>` + appOpt;
    //                    //}
    //                }
    //                if (ruleApprovals[appIndex] == appData.users[cmi].id) // ruleApprovals.includes("" + appData.users[cmi].id + "")
    //                    skipNext.push(appData.users[cmi].id);
    //            });
    //            if (appIndexI == "1a") {
    //                approvees += `<div class='appUserAltsW'>`;
    //                approvees += `<select id="appUser` + appIndexI + `" ` + dis + ` value="" name="approveBy` + appIndexI + `" class="tiny` + (appIndex == 0 ? " req" : "") + `" data-acm data-lbl="Approval #` + Math.round(appIndex + 1) + `" onchange="appUserSet()">` + appOpt + `</select>`;
    //                //approvees += `<select id="appUser1b"  value="" name="approveBy1b" class="tiny" data-acm data-lbl="Alternative 1 for #1" onchange="appUserSet()">` + appOpt + `</select>`;
    //                //approvees += `<select id="appUser1c"  value="" name="approveBy1c" class="tiny" data-acm data-lbl="Alternative 2 for #1" onchange="appUserSet()">` + appOpt + `</select>`;
    //                approvees += `</div>`;
    //            } else {
    //                approvees += `<select id="appUser` + appIndexI + `" ` + dis + ` value="" name="approveBy` + appIndexI + `" class="tiny` + (appIndex == 0 ? " req" : "") + `" data-acm data-lbl="Approval #` + Math.round(appIndex + 1) + `" onchange="appUserSet()">` + appOpt + `</select>`;
    //            }
    //        });
            
    //        //get to accounts
    //        selected = "";
    //        let toTypePoint = (tSelID == "2" ? appData.accounts : (tSelID == "3" ? appData.payees : "")) || "";
    //        if (toTypePoint != "") {
    //            Object.keys(toTypePoint).forEach(function (cmi, index) {
    //                if (tSelID == "") {
    //                    selected = (toTypePoint[cmi].id == "0" ? "selected" : "");
    //                } else {
    //                    selected = (toTypePoint[cmi].id == tSelID ? "selected" : "");
    //                }
    //                if (index == 0) dataTo = `<option ` + selected + ` value="0">Any</option>`;
    //                dataTo += `<option ` + selected + ` value='` + toTypePoint[cmi].id + `'>` + toTypePoint[cmi].name + `</option>`
    //            });
    //        } else {
    //            dataTo = `<option ` + selected + ` value="0">Any</option>`;
    //        }

    //        let editID = (isEdit ? editApp.id : "-1") || "-1";


    //        //get from accounts
    //        Object.keys(appData.accounts).forEach(function (cmi) { dataFrom += `<option  value='` + appData.accounts[cmi].id + `'>` + appData.accounts[cmi].name + `</option>` });

    //        el_approvalRulesNew.innerHTML = `<div class="appRuleCont bg-lightgrey p15 b-r mt-3">
    //                                            <div class="appRuleCont_i df flex-wrap w100 mb-3">
    //                                                <input value="`+ editID +`" id="appID" hidden name="id" />
    //                                                <span class="flex-break mb-2 ha"><label class="t-6 mb-0">Rule Settings</label></span>
    //                                                <select id="appType" class="tiny req" data-acm data-lbl="To Account Type" name="toType" `+ (isEdit ? "disabled" : "") +` onchange="appTypeChange(this)">`+ types +`</select>
    //                                                <select id="appTo" class="tiny req" data-acm data-lbl="To Account" name="toID" `+ (isEdit ? "disabled" : "") +`>`+ dataTo + `</select>
    //                                                <span class="flex-break mb-2"></span>
    //                                                <select id="appFrom" class="tiny req" data-acm data-lbl="From Account" name="fromID" `+ (isEdit ? "disabled" : "") +`>`+ dataFrom + `</select>
    //                                                <select id="appTriggerUser" name="triggerBy" class="tiny req" `+ (isEdit ? "disabled" : "") +` data-acm data-lbl="Trigger By">`+ dp + `</select>
    //                                                <span class="flex-break mb-2"></span>
    //                                                <div class="w100"><span class="muted w100 fs80 db mb-2">Amount</span><input id="amountFiat" value="`+ (isEdit ? editApp.amountFiat : "0") +`" class="form-control req" name="amountFiat" data-format="currency" /></div>
    //                                                <div class="w100"><span class="muted w100 fs80 db mb-2">Day Interval</span><input class="form-control req" name="dayInterval" value="`+ (isEdit ? editApp.dayInterval : "1") +`" /></div>
    //                                                <span class="flex-break mb-2 ha"><label class="t-6 mb-0 mt-3">Transfer Approval Order</label></span>
    //                                                `+ approvees +`
    //                                            </div>
    //                                            <a href="javascript:void(0)" onclick="appRuleAction('save')" class="btn btn-primary btn-sm">Save Rule</a>
    //                                            <a href="javascript:void(0)" onclick="appRuleAction('cancel')" class="btn btn-default btn-sm">Cancel</a>
    //                                        </div>`;

    //        appUserSet("load");
    //        autoCM();
    //        formatCurrency();
    //        if (dID != "") {
    //            editRule = x0(".appRule[data-id='" + dID + "']");
    //            if (editRule) {
    //                showMenuButtons();
    //                editRule.querySelector('.wa').style.display = 'none';
    //                editRule.append(el_approvalRulesNew);
    //                el_approvalRulesNew.style.display = "";
                    
    //            }
    //        }
    //        delete dID;
    //    }, function (data) {
    //        loading ? loading.classList.remove("visible") : void 0;
    //        ajaxErrorMulti(data, true);
    //    });

    //}

    //function appUserSet(type) {
    //    //let uID = userbox.id || "";

    //    let gSel = x("select[id^='appUser']");
    //    //let u1 = x0("#appUser1a");
    //    //let u2 = x0("#appUser2a");
    //    //let u3 = x0("#appUser3");
    //    //let u4 = x0("#appUser4");
    //    //let u5 = x0("#appUser5");

    //    for (var i = 0; i < gSel.length; ++i) {
    //        if (i == 0) {
    //            gSel[i].disabled = false;
    //            updateContextMenu(gSel[i]);
    //            continue;
    //        }
    //        if (gSel[i].value == "0" || gSel[i].value == "") {
    //            if (gSel[i - 1] && gSel[i - 1].value != "0" && gSel[i - 1].value != "") {
    //                gSel[i].disabled = false;
    //                updateContextMenu(gSel[i]);
    //            } else {
    //                gSel[i].disabled = true;
    //                updateContextMenu(gSel[i]);
    //            }
    //        } else {
    //            gSel[i].disabled = false;
    //            updateContextMenu(gSel[i]);
    //        }
    //    }

    //    //switch (uID) {
    //    //    case "appUser1a":
    //    //        u2.disabled = false; u2.value = "0"; updateContextMenu(u2);
    //    //        u3.disabled = true; u3.value = "0"; updateContextMenu(u3);
    //    //        u4.disabled = true; u4.value = "0"; updateContextMenu(u4);
    //    //        u5.disabled = true; u5.value = "0"; updateContextMenu(u5);
    //    //        break;
    //    //    case "appUser2a":
    //    //        if (u2.value == "0" || u2.value == "") {
    //    //            u3.disabled = true; u3.value = "0"; updateContextMenu(u3);
    //    //        } else {
    //    //            u3.disabled = false; updateContextMenu(u3);
    //    //        }
    //    //        u4.disabled = true; u4.value = "0"; updateContextMenu(u4);
    //    //        u5.disabled = true; u5.value = "0"; updateContextMenu(u5);
    //    //        break;
    //    //    case "appUser3":
    //    //        if (u3.value == "0" || u3.value == "") {
    //    //            u4.disabled = true; u4.value = "0"; updateContextMenu(u4);
    //    //        } else {
    //    //            u4.disabled = false; updateContextMenu(u4);
    //    //        }
    //    //        u5.disabled = true; u5.value = "0"; updateContextMenu(u5);
    //    //        break;
    //    //    case "appUser4":
    //    //        if (u4.value == "0" || u4.value == "") {
    //    //            u5.disabled = true; u5.value = "0"; updateContextMenu(u5);
    //    //        } else {
    //    //            u5.disabled = false; updateContextMenu(u5);
    //    //        }
    //    //        break;
    //    //}

    //    let tmr = 0;
    //    if (type == "load") {
    //        tmr = 700;
    //    }

    //    setTimeout(function () {
    //        let sValues = [];
    //        let gmSel = x(".gsContextMenu[data-update^='appUser']");
    //        gSel.forEach(function (aU) { sValues.push(aU.value) });

    //        let gArr = [];
    //        x(".gsContextMenu[data-update^='appUser']").forEach(function (gcm) {
    //            gArr.push(gcm);
    //            gcm.querySelectorAll(".gs_cm_item").forEach(function (gcmi) {
    //                gcmi.style.display = "";
    //            });
    //        });

    //        sValues.forEach(function (key) {
    //            if (key == "0") return;
    //            gArr.forEach(function (gcm) {
    //                let gii = gcm.querySelector(".gs_cm_item[value='" + key + "']");
    //                if (gii) {
    //                    gii.style.display = "none";
    //                }
    //            });
    //        });
    //    }, tmr);

    //}


    //function loadAppRules(id) {
    //    postAjax("/api/Site/usersTransactionApprovalRules", {}, function (data) {
    //        let d = JSON.parse(data);
    //        let el_approvalRules = x0("#approvalRules");
    //        el_approvalRules.style.display = "";
            
    //        let rules = d.rules;
    //        if (rules.length == 0) return;
    //        // id means it was added and appending new into list
    //        //if (id != "") {
    //        //    for (let i = 0; i < Object.keys(rules).length; i++) {
    //        //        if (Object.keys(rules)[i] == id) {
    //        //            debugger
    //        //            rules = [{ id: rules[id]}];
    //        //            break;
    //        //        }
    //        //    }
    //        //}
            
    //        let rHTML = "";
    //        // key is id not list count use Object.keys(xxx) to loop
    //        Object.keys(rules).forEach(function (appRule) {
    //            if (id != "")
    //                if (rules[appRule].id != id)
    //                    return;

    //            let approvals = [];
    //            let aHTML = "";
    //            rules[appRule].approveBy1.name != "" ? approvals.push(rules[appRule].approveBy1.name) : "";
    //            rules[appRule].approveBy2.name != "" ? approvals.push(rules[appRule].approveBy2.name) : "";
    //            rules[appRule].approveBy3.name != "" ? approvals.push(rules[appRule].approveBy3.name) : "";
    //            rules[appRule].approveBy4.name != "" ? approvals.push(rules[appRule].approveBy4.name) : "";
    //            rules[appRule].approveBy5.name != "" ? approvals.push(rules[appRule].approveBy5.name) : "";
    //            for (let i = 0; i < approvals.length; i++) {
    //                let icon = "";
    //                let preicon = "";
    //                if (i == 0) {
    //                    preicon = `<span class="apprule-prei" data-tooltip="Approval Order"><svg class="icon-payees"><use xlink:href="/ui/public/content/icons/icons.svg#icon-payees"></use></svg></span>`;
    //                }
    //                if (i+1 != approvals.length) {
    //                    icon = `<span class="apprule-nexti"><svg class="icon-angle-down r270"><use xlink:href="/ui/public/content/icons/icons.svg#icon-angle-down"></use></svg></span>`;
    //                }                                
    //                aHTML += preicon + `<span class="apprule-usern">` + approvals[i] + `</span>` + icon;
    //            }

    //            rHTML += `<div class="appRule df flex-wrap w100 bg-white p15 b-r b-1 mt-2" data-id="` + rules[appRule].id +`">
    //                            <div class="flex-1 w100">
    //                                <label class="t-6 db mb-0 fs80">Triggered by:</label>
    //                                <span class="fs90">`+ rules[appRule].TriggerBy.name +`</span>
    //                            </div>                                
    //                            <div class="flex-1 w100">
    //                                <label class="t-6 db mb-0 fs80">From:</label>
    //                                <span class="fs90">`+ rules[appRule].fromAccountID.name +`</span>
    //                            </div>
    //                            <div class="flex-1 w100">
    //                                <label class="t-6 db mb-0 fs80">To:</label>
    //                                <span class="fs90">`+ rules[appRule].To.name +`</span>
    //                            </div>
    //                            <div class="flex-1 w100">
    //                                <label class="t-6 db mb-0 fs80">Amount:</label>
    //                                <span class="fs90">`+ rules[appRule].amountFiat +`</span>
    //                            </div> 
    //                            <div class="flex-1 w100">
    //                                <label class="t-6 db mb-0 fs80">Day Interval:</label>
    //                                <span class="fs90">`+ rules[appRule].dayInterval +`</span>
    //                            </div>
    //                            <div class="wa">
    //                                <span><select data-acm='icon' data-withouttitle class="fr"><option data-item="appRuleOptions('edit','`+ rules[appRule].id + `')">Edit</option><option data-item="appRuleOptions('remove','` + rules[appRule].id +`')" class="text-danger">Remove</option></select></span>
    //                            </div>
    //                            <span class="flex-break"></span>
    //                            <div class="flex-1 df w100 mt-1">
    //                                <span class='flex-1 w100'>`+ aHTML +`</span>
    //                            </div>
    //                        </div>`;
    //        });
    //        if (id != "") {
    //            if (x0("#approvalRules h6")) {
    //                let el_approvalRulesNew = x0("#approvalRulesNew");
    //                let el_approvalRules = x0("#approvalRules");
    //                el_approvalRules.before(el_approvalRulesNew)
    //                el_approvalRulesNew.style.display = "none";
    //                if (x0(".appRule[data-id='" + id + "']")) {
    //                    x0(".appRule[data-id='" + id + "']").remove();
    //                }
    //                x0("#approvalRules h6").insertAdjacentHTML('afterend', rHTML);
    //            } else {
    //                el_approvalRules.innerHTML = `<h6 class="t-6 mt-4">Approval Rules</h6>` + rHTML;
    //            }
    //        } else {
    //            rHTML == "" ? "" : el_approvalRules.innerHTML = `<h6 class="t-6 mt-4">Approval Rules</h6>` + rHTML;
    //        }
    //        autoCM();
    //        qTipLoad();
    //    });
    //}

    //function appRuleOptions(action, id) {
    //    if (action == "edit") {
    //        approvalRulesCall("", id);
    //    } else if (action == "remove") {
    //        popIt("form", "single", 440, "Remove Confirm", {
    //            icon: "<svg class='icon-exclamation-triangle text-warning'><use xlink:href='/ui/public/content/icons/icons.svg#icon-exclamation-triangle'></use></svg>",
    //            text: "<span class='db text-center'>Sure?</span>",
    //            footlink: [{ name: langdict.gl_Confirm, onclick: `appRuleOptions("cremove", ` + id + `)` }, { name: langdict.gl_Cancel, onclick: "close2fa()", class: "btn btn-danger" }],
    //            //passObject: btnDataset
    //        }, "", true);
    //    } else if (action == "cremove") {
    //        //overlayBoxClose(true);
    //        executePost({ send: [{ action: "usersSaveCustomerApprovalRule" }], data: "id=" + id + "&toType=0", answer: true })
    //        document.addEventListener('usersSaveCustomerApprovalRule', () => {
    //            overlayBoxClose();
    //            if (x0(".appRule[data-id='" + id + "']")) {
    //                x0(".appRule[data-id='" + id + "']").remove();
    //                if (x("#approvalRules .appRule").length === 0) {
    //                    x0("#approvalRules").innerHTML = "";
    //                }
    //            }
    //        });
    //    }
    //}

    //function appRuleAction(action) {
    //    let newRule = x0(".appRuleCont_i");
        
    //    if (action == "cancel") {
    //        let el_approvalRulesNew = x0("#approvalRulesNew");
    //        let el_approvalRules = x0("#approvalRules");
    //        el_approvalRules.before(el_approvalRulesNew)
    //        el_approvalRulesNew.style.display = "none";
    //        el_approvalRules.style.display = "";
    //        showMenuButtons();
    //        return;
    //    }

    //    let formData = generateFormData(newRule);

    //    if (validateForm(newRule)) {
    //        loading ? loading.classList.add("visible") : void 0;
    //        $.ajax({
    //            type: "POST",
    //            url: "/api/Site/usersSaveCustomerApprovalRule",
    //            data: formData,
    //            success: function (data) {
    //                loading ? loading.classList.remove("visible") : void 0;
    //                quickConfirm("Rule was added successfully");

    //                loadAppRules(data)

    //                let el_approvalRules = x0("#approvalRules");
    //                let el_approvalRulesNew = x0("#approvalRulesNew");
    //                el_approvalRulesNew.style.display = "none";
    //                el_approvalRules.style.display = "";
    //                showMenuButtons();
    //            }, error: function (data) {
    //                loading ? loading.classList.remove("visible") : void 0;
    //                ajaxErrorMulti(data, true);
    //            }
    //        });
    //    }
    //}

    //function appTypeChange(type) {
    //    if (typeof appData != "undefined") {
    //        let sType = type.value;
    //        let el_appTo = x0("#appTo");
    //        let dp = "";
    //        if (sType == "3") {
    //            Object.keys(appData.payees).forEach(function (cmi) { dp += `<option value='` + appData.payees[cmi].id + `'>` + appData.payees[cmi].name + `</option>` });
    //            el_appTo.innerHTML = "<option value='0' selected>Any</option>" + dp;
    //            generateContextMenu(el_appTo);
    //        } else if (sType == "2") {
    //            Object.keys(appData.accounts).forEach(function (cmi) { dp += `<option value='` + appData.accounts[cmi].id + `'>` + appData.accounts[cmi].name + `</option>` });
    //            el_appTo.innerHTML = "<option value='0' selected>Any</option>" + dp;
    //            generateContextMenu(el_appTo);
    //        } else if (sType == "1") {
    //            el_appTo.innerHTML = "<option value='0' selected>Any</option>";
    //            generateContextMenu(el_appTo);
    //        } else {
    //            // 0
    //            el_appTo.innerHTML = "<option value='0' selected>Any</option>";
    //            generateContextMenu(el_appTo);
    //        }

    //    }
    //}

    //function appUserAssign(item) {
    //    let autocm = item.closest(".appRuleCont_i");

    //    if (item.classList.contains("active")) {
    //        item.classList.remove("active")
    //    } else {
    //        item.classList.add("active")
    //    }

    //    let usrList = [];
    //    item.parentElement.querySelectorAll(".active").forEach(function (aI) {
    //        usrList.push(aI.innerHTML);
    //    });

    //    let aul = autocm.querySelector(".appUsersList");
    //    if (aul) {
    //        aul.innerHTML = usrList.join(", ");
    //    } else {
    //        autocm.insertAdjacentHTML('afterBegin', '<div class="appUsersList fs100 t-6 mb-1">'+ usrList.join(", ") +'</div>');
    //    }
    //}

    function confirmReset2fa() {
        window.location.href ='/login';
    }

    function confirmResetQ() {
        window.location.href ='/login';
    }

    function mercCard(arg) {
        executePost({
            send: [{ action: "usersPrepareMerchantCard" }],
            data: "",
            success: [{ "mercCardPopup": "data" }]
        });
    }
    function mercCardPopup(data) {
        popIt('form', 'widget-form', 600, 'Add New Card', {
            content: data,
            align: "left",
            footlink: [{ name: langdict.gl_Confirm, onclick: "popItGenericSave(\"frmEdit\")" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }],
        });
    }

    function merchNewApi() {
        executePost({
            send: [{ action: "generateMerchantAPI" }],
            data: "",
            success: [{ "merchAPIReturn": "data" }]
        });
    }

    function merchNewSecret() {
        executePost({
            send: [{ action: "merchNewSecret" }],
            data: "",
            success: [{ "merchSecretReturn": "data" }]
        });
    }

    function merchAPIReturn(data) {
        alert(data);
    }

    function merchSecretReturn(data) {
        alert(data);
    }

    function verify(flag) {
        loading ? loading.classList.add("visible") : void 0;
        var content = "";
        let ttl = langdict.gl_Phone;
        let icon = "phone-ver.svg";
        let text = langdict.gh_sentVerificationPhone;
        if (flag == "email") {
            ttl = langdict.gl_EmailAddess;
            icon = "email-ver.svg";
            text = langdict.gh_sentVerificationEmail;
        }
        if (flag == "phone") {
            x0(".phoneVerify").classList.add("csel");
        }
        postAjax('/api/Site/kycVerify', {id: <%=kycid%>, flag: flag}, function (data) {
            loading ? loading.classList.remove("visible") : void 0;
            content = "<div class='s2fa_content text-center'><img src='/ui/public/content/icons/app/" + icon + "' class='payBill-confirm-icon'><h2>" + ttl + " " + langdict.gl_Verification + "</h2><p>" + text + " " + langdict.gh_enterVerificationCode + "</p><input inputmode='decimal' type='number' id='txtCode' name='txtCode' class='form-control AlignCenter border-round s__2' placeholder='" + langdict.gl_Code + "'/></div><div class='editModuleFooter widget'> <a href='javascript:void(0)' onclick='validate(\"" + flag + "\");' class='btn btn-primary'>" + langdict.gl_Verify + "</a> <a href='javascript:void(0)' onclick='close2fa(false)' class='btn btn-danger'>" + langdict.gl_Cancel + "</a> </div>";
            show2faPopup.setup({
                content: content,
                customclass: "editModule popIt text-center ",
                width: 400,
                onOpen2fa: function () {
                    setTimeout(function () {
                        document.getElementById("txtCode").click();
                        document.getElementById("txtCode").focus();
                    }, 300);
                }
            });
        }, function (data) {
            loading ? loading.classList.remove("visible") : void 0;
            ajaxErrorMulti(data, true);
        });
    }

    function validate(flag) {
        var validate = flag;
        loading ? loading.classList.add("visible") : void 0;
        postAjax('/api/Site/kycValidate', { id: <%=kycid%>, flag: flag, code: document.getElementById("txtCode").value }, function (data) {
            loading ? loading.classList.remove("visible") : void 0;
            if (validate == "phone") {
                x0(".valbox_phone").innerHTML = hClean("<span class='verify_check db'><svg class='icon-checkmark-round text-success'><use xlink:href='/ui/public/content/icons/icons.svg#icon-checkmark-round'></use></svg><span>"+ langdict.gl_VERIFIED +"</span></span>");
                x0("#txtUserMobile").value = data;
                let pwrp = x0(".phoneVerify");
                pwrp.classList.add("ni");
                highlightArea(true, pwrp);
            } else if (validate == "email") {
                x0(".valbox_email").innerHTML = hClean("<span class='verify_check db'><svg class='icon-checkmark-round text-success'><use xlink:href='/ui/public/content/icons/icons.svg#icon-checkmark-round'></use></svg><span>"+ langdict.gl_VERIFIED +"</span></span>");
                let pwrp = x0(".emailVerify");
                pwrp.classList.add("ni");
                highlightArea(true, pwrp);
            }
            close2fa(false);
        }, function (data) {
            loading ? loading.classList.remove("visible") : void 0;
            ajaxErrorMulti(data, true);
        });
    }

    var prm = Sys.WebForms.PageRequestManager.getInstance();
    prm.add_endRequest(function (s, e) {

        if (document.getElementById("<%=hRedirect.ClientID%>").value != '') {
            window.open(document.getElementById("<%=hRedirect.ClientID%>").value);
            document.getElementById("<%=hRedirect.ClientID%>").value = '';
        }

        let hVerify = document.getElementById("hVerify") || "";
        let hVerifyV = "";
        if (hVerify) {
            hVerifyV = hVerify.value;
            hVerify.value = "";
            if (hVerifyV == "phone" || hVerifyV == "email") {
                if (!x0(".OverlayBox")) {
                    verify(hVerifyV);
                }
            }
        }
        loadSelect2(false);
    });

    function preVerify(x) {
        let hVerify = document.getElementById("hVerify");
        let butSave = document.getElementById("butSaveUser");
        hVerify.value = x;
        butSave.click();
    }

    function loadSelect2(clear) {
        head.load({ select2: "/Scripts/select2/select2.min.js" }, { select2css: "/Scripts/select2/select2.min.css" }, function () {
            //$(".select2-phonecode").select2('destroy'); 
            $(".select2-phonecode").select2({
                theme: 'bootstrap4',
                closeOnSelect:false,
                templateSelection: function (item) {
                    return format(item, false, true);
                },
                templateResult: function (item) {
                    return format(item, false, false);
                }
            });
        });

        if (x0("#cboPhoneCountry")) {
            phoneCodeInsert(x0("#cboPhoneCountry"), clear);
        }
    }

    function format(item, state, selection) {
        let badcode = ["ac", "an", "cs", "yu", "zr", "fx", "tp", "nt", "su"];
        if (!item.id) {
            return item.text;
        }

        var countryUrl = "https://cdnjs.cloudflare.com/ajax/libs/flag-icon-css/3.4.6/flags/4x3/";
        var stateUrl = "https://oxguy3.github.io/flags/svg/us/";
        var itemc = item.element.value.toLowerCase();

        if (badcode.includes(item.id.toLowerCase())) {
            countryUrl = "/ui/public/content/icons/";
            stateUrl = "/ui/public/content/icons/";
            itemc = "badflag";
        }

        var url = state ? stateUrl : countryUrl;
            
        var img = $("<img>", {
            class: "img-flag",
            width: 20,
            src: url + itemc + ".svg"
        });

        var span = $("<span>", {
            text: " " + item.text
        });
        span.prepend(img);
        if (selection) {
            return img;
        } else {
            return span;
        }
    }

    function phoneCodeInsert(x, clear) {
        if (x.options.length > 0) {
            let code = x.options[x.selectedIndex].getAttribute("data-code");
            let country = x.options[x.selectedIndex].value;
            let txtPhone = document.getElementById("txtUserMobile");
            let c = clear;
            if (clear == null) { c = true;}
            if (code != "" && code != null) {
                document.querySelector(".phoneVerify").classList.add("csel");
                if (c) {
                    txtPhone.value = "";
                }
                $("#phoneCode").remove();
                $(txtPhone).before("<span id='phoneCode'>"+ code +"</span>")
                if (typeof $(".select2-phonecode").data("select2") != "undefined") {
                    $(".select2-phonecode").select2("close");
                }           
                txtPhone.focus();

                maskPhone("txtUserMobile", country);
            } else {
                document.querySelector(".phoneVerify").classList.remove("csel");
                txtPhone.value = "";
            }
        }
    }

    function phInput(x) {
        let cboCountry = x0("#cboPhoneCountry");
        if (cboCountry.value == "" || cboCountry.value == "0") {
            event.preventDefault();
        }
    }


</script>


    </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
