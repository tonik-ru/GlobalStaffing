<%@ Page Title="Login" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Loginold.aspx.vb" Inherits="GlobalStaffing.Login" %>


<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <link href="/Content/pgCSS/login.css" rel="stylesheet">
    <script src="https://static.sumsub.com/idensic/static/sns-websdk-builder.js"></script>

    <div id="altStylePage_wrp" runat="server">
        <a id="gsLogo" runat="server" href="~/" class="gs-logo-login db text-center"><img src="<%=ThemePath %>logo-alt.png" /></a>

        <!-- KYC Header and Steps -->
        <div id="kycPageTop" class="kycPageTop mb-r-tl10 mb-r-tr10 tb-r-tl10 tb-r-tr10 mbb-lightgrey tbb-lightgrey" runat="server" visible="false">
            <h2 id="kycTitle" runat="server" class="text-center t-6 mb-2 dt w100" visible="false">Account Verification</h2>
            <div id="kycReason" runat="server" class="kycReason" visible="false"></div>
            <div id="kycSteps" runat="server" class="kycSteps mmb0" visible="false">
                <span id="kycStepInfo" runat="server" class="kyc_s s1 active"><i></i>Information</span>
                <span id="kycStepSumSub" runat="server" class="kyc_s s2"><i></i>Identity</span>
            </div>
        </div>

        <div runat="server" id="divError" class="divError">
        </div>

        <input type="hidden" id="hCompany" runat="server"  />
        <input type="hidden" id="hCaptchaFlag" runat="server"  />
        <input type="hidden" id="hTempID" runat="server"  />
        <input type="hidden" id="hPass" runat="server"  />
        <input type="hidden" id="hKYC" runat="server" />
        <input type="hidden" id="hKYCid" runat="server" />

        <div id="hTerms" runat="server" style="display:none"></div>
        <div id="hPrivacy" runat="server" style="display:none"></div>

        <script>
            let v_hKYC = document.getElementById("<%=hKYC.ClientID %>").value;
            if (v_hKYC != "" && body) {
                body.classList.add("kyc");
            } else {
                body.classList.remove("kyc");
            }


            function launchWebSdk(name) {
                let accessToken = "<%=sumSubToken%>";
                if (accessToken != "" && accessToken != "ERROR") {
                    let applicantEmail = "";
                    let applicantPhone = "";

                    let snsWebSdkInstance = snsWebSdk.Builder("<%=sumSubURL%>", name)
                        .withAccessToken(accessToken, () => {
                            // EXPIRATION HANDLER
                            /* generate a new token and launch WebSDK again */
                        })
                        .withConf({
                            lang: "en",
                            uiConf: {
                                customCss: "https://www.globaltest.com/Content/sumsub.css"
                            },
                            onMessage: (type, payload) => {
                                console.log('WebSDK onMessage', type, payload)
                                
                                ////if (typeof type != "undefined" && type.toString() == "idCheck.onResize") {
                                ////    let iframe = document.querySelector('#sum' + name + " iframe");
                                ////    let el_section = iframe.contentWindow.querySelector("section.content");
                                ////    console.log(el_section)
                                ////}
                                 
                                let status = "";
                                if (typeof type != "undefined" && type == "idCheck.applicantStatus") {
                                    status = payload.reviewStatus;
                                }
                                if (status == "pending") {
                                    /* verification pending, show thank you */
                                    let el_divSumSub = x0(".divSumSub");
                                    let el_divThankyou = x0(".divThankyou");
                                    let el_kycAction = x0(".kycAction");
                                    let el_kycSteps = x0(".kycSteps");
                                    if (el_divSumSub) {
                                        el_divSumSub.remove();
                                        if (el_divThankyou) { el_divThankyou.style.display = ""; }
                                        el_kycAction.style.display = "none";
                                        if (el_kycSteps) {
                                            x0(".kyc_s.active") ? x0(".kyc_s.active").classList.remove("active") : void 0;
                                            x0(".kyc_s.active") ? x0(".kyc_s.active").classList.add("done") : void 0;
                                        }
                                    }
                                    //__doPostBack('', '');
                                }
                            },
                            onError: (error) => {
                                console.log('WebSDK onError', error)
                            },
                        }).build()

                    snsWebSdkInstance.launch('#sumSubWrap');
                }
            }

        </script>

        <asp:MultiView ID="mvLogin" runat="server">
            <asp:View ID="viewLogin" runat="server">
                <div class="login_box_wrp">
                    <div class="login_fields">
                        <asp:TextBox ID="txtUsername" runat="server" type="text" AutoCompleteType="None" name="Username" CssClass="form-control un" aria-describedby="emailHelp"></asp:TextBox>
                        <asp:TextBox ID="txtPassword" runat="server" type="password" name="Password" CssClass="form-control pass" aria-describedby="emailHelp" TextMode="Password"></asp:TextBox>
                    </div>
                    <small id="emailHelp" class="login_pass_note"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "loginInfo") %></small>
                    <asp:HiddenField ID="hFinger" runat="server" ClientIDMode="Static" />
                    <asp:PlaceHolder ID="phCaptcha" runat="server"></asp:PlaceHolder>
                    <div class="d-grid gap-2">
                        <asp:Button ID="butLogin" runat="server" Text="Login" CssClass="btn btn-primary btn-lg login_btn" OnClientClick="showLoad()" />
                    </div>
                    <span class="AlignCenter dt mt-2">
                        <asp:LinkButton ID="lnkForgot" runat="server" Text="Forgot Password?" CssClass="login_pass_note"></asp:LinkButton>
                    </span>
                </div>
            </asp:View>

            <asp:View ID="viewResetPass" runat="server">
                <div Class="grid_regular p30 borderRadius shadow-normal loginBoxWrp" style="max-width:400px;">
                    <h5 class="mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Password Change") %></h5>
                    <div class="fg mb-3">
                        <asp:TextBox ID="txtPasswordN" runat="server" CssClass="form-control"  aria-describedby="emailHelp" TextMode="Password"></asp:TextBox>
                        <small id="emailHelp" class="form-text text-muted text-left smaller"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "loginInfo2") %></small>
                    </div>
                    <div class="fg mb-3">
                        <asp:TextBox ID="txtPasswordC" runat="server" CssClass="form-control"  aria-describedby="emailHelp" TextMode="Password"></asp:TextBox>
                    </div>
                    <div class="d-grid gap-2">
                        <asp:Button ID="butPass" runat="server" Text="Proceed" CssClass="btn btn-primary btn-lg mt-4 mb-3" OnClientClick="showLoad()" />
                    </div>
                    <a href="/login" class="btn-default btn btn-xs"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Cancel") %></a>
                </div>
            </asp:View>

            <asp:View ID="viewauthenticate" runat="server">
                <div class="login_box_wrp wide">
                    <div class="loginBox2FAWrp <%=If(qrNeeded = False, "qrNotNeeded", "") %>">
                        <h5><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Two-Factor Authentication") %></h5>
                        <div class="login2FA_left">
                            <div class="login2FAQRImg">
                                <span class="h4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Scan QR Code") %></span>
                                <asp:Image runat="server" ID="imgQR" />
                            </div>
                            <a href="javascript:void(0)" onclick="twofaManualSet(0)" id="2faManual" class="btn btn-xs btn-primary black round wire AlignCenter"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Manual Setup") %></a>
                            <div class="login2FAManual d-none">
                                <span class="h4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Copy the Code") %></span>
                                <p><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Copy the Code") %></p>
                                <input type="text" readonly value="" runat="server" id="lblManualSecret" class="lblManualSecret form-control" />
                            </div>
                            <a href="javascript:void(0)" onclick="twofaManualSet(1)" id="2faQR" class="btn btn-xs btn-primary black round wire d-none AlignCenter"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Scan QR Code") %></a>
                        </div>
                        <div class="login2FA_right">
                            <div class="login2FAAction">
                                <span class="h4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Enter Your Token") %></span>
                                <p><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "loginInfo3") %></p>
                                <div class="fa2AuthAct">
                                    <asp:TextBox runat="server" ID="txtToken" CssClass="form-control"  placeholder="Token" TextMode="Number" pattern="[0-9]*" autocomplete="off"></asp:TextBox>
                                    <asp:Button ID="butauthenticate" runat="server" Text="Login" CssClass="btn btn-primary butauthenticate" OnClientClick="showLoad()" />
                                </div>
                                <asp:HyperLink ID="lnkRetry" runat="server" NavigateUrl="~/Login?authenticate=1" Text="Retry" CssClass="lnkRetry"></asp:HyperLink>
                                <div class="db mt-3">
                                    <asp:CheckBox runat="server" ID="chkRememberCode" Text="Remember This Device" CssClass="custom-checkbox" ClientIDMode="Static" />
                                </div>
                            </div>
                        </div>
                    </div>
                </div>
            </asp:View>            

            <asp:View ID="viewCompany" runat="server">

                <div Class="grid_regular borderRadius shadow-normal loginBoxWrp p0 bg-blur">
                    <div id="login_selcomp_hdr" runat="server" class="p30 pb15 pt20 mp15 login_selcomp_hdr bg-blur p-r z5">
                        <h5 class="mb-0"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Choose a Company") %></h5>
                        <div class="loginCompanySelect">
                            <asp:PlaceHolder ID="phCompany" runat="server">
                                <div class="d-flex">
                                    <asp:DropDownList ID="cboGroup" runat="server"  CssClass="form-select small-text me-3 w35 mw45" onchange="filterGroup(this)" ClientIDMode="Static"></asp:DropDownList>

                                    <div id="recSearchWrp" runat="server" class="recSearchWrp p0 w65 mw55 small-text">
                                        <span data-icon="<svg class='icon-search-find'><use xlink:href='/ui/src/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/ui/src/content/icons/icons.svg#icon-search-find"></use></svg></span>
                                        <input type="text" id="recSearch" class="recSearch form-control small-text" onkeyup="searchUsers()" onpaste="searchUsers()" placeholder="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pSearch") %>" autocomplete="off">
                                    </div>
                                </div>
                            </asp:PlaceHolder>
                        </div>
                    </div>
                    <div class="p30 pt15 pb10 mp15 db w100 loginCompanyLst">
                        <div id="divCompany" runat="server">

                        </div>
                    </div>
                    <asp:Button ID="lnkCompany" runat="server" Text="Proceed" CssClass="btn btn-primary btn-sm btn-wide ch_comp_proc" OnClientClick="showLoad()" />
                    <a href='/?logoff=1' class='logoff btn btn-default AlignCenter btn-sm btn-widi mb-4 mt-3' style='font-size:12px; line-height:24px;'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Logoff") %></a>
                </div>
            </asp:View>

            <asp:View ID="viewRegister" runat="server">
                <div class="registerSteps ni ns bbl0 bbr0">
                    <a href="javascript:void(0)" class="active text-primary"><svg class="icon-payees svg-21"><use xlink:href="/ui/src/content/icons/icons.svg#icon-payees"></use></svg><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Personal") %></a>
                    <a href="javascript:void(0)"><svg class="icon-shield svg-24"><use xlink:href="/ui/src/content/icons/icons.svg#icon-shield"></use></svg><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Security") %></a>
                    <a href="javascript:void(0)"><svg class="icon-unlock-alt svg-24"><use xlink:href="/ui/src/content/icons/icons.svg#icon-unlock-alt"></use></svg><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Verification") %></a>
                </div>

                <div Class="grid_regular p0 pb30 borderRadius shadow-normal loginBoxWrp registerBox btl0 btr0">

                    <div class="db w100 p30 pb10 text-left">
                        <h5 class="mb-4 t-6 text-left"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "New User Information") %></h5>
                        <div class='fg mb-3 row'>
                            <Label Class='col-sm-4 col-form-label'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Email Address") %>:</label>
                            <div class='col-sm-8'>
                                <asp:TextBox runat="server" ID="txtNewEmail" CssClass="form-control"  placeholder="Email"></asp:TextBox>
                            </div>
                        </div>
                        <div class='fg mb-3 row'>
                            <Label Class='col-sm-4 col-form-label'>First Name:</label>
                            <div class='col-sm-8'>
                                <asp:TextBox runat="server" ID="txtNewFirst" CssClass="form-control"  placeholder="First Name"></asp:TextBox>
                            </div>
                        </div>
                        <div class='fg mb-3 row'>
                            <Label Class='col-sm-4 col-form-label'>Last Name:</label>
                            <div class='col-sm-8'>
                                <asp:TextBox runat="server" ID="txtNewLast" CssClass="form-control"  placeholder="Last Name"></asp:TextBox>
                            </div>
                        </div>
                        <div class='fg mb-3 row'>
                            <label Class='col-sm-4 col-form-label' for="txtNewMobile"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Mobile Phone") %>:</label>
                            <div class='col-sm-8'>
                                <div class="input-group mb-3 accver_verify phoneVerify">
                                    <asp:DropDownList ID="cboPhoneCountry" runat="server" CssClass="form-control select2-phonecode" ClientIDMode="Static" onchange="phoneCodeInsert(this)"></asp:DropDownList>
                                    <asp:TextBox ID="txtNewMobile" runat="server" CssClass="form-control" TextMode="SingleLine" onkeydown="phInput(this)" ClientIDMode="static"></asp:TextBox>
                                </div>
                            </div>
                        </div>
                        <div class='fg mb-3 row'>
                            <Label Class='col-sm-4 col-form-label'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Username") %>:</label>
                            <div class='col-sm-8'>
                                <asp:TextBox runat="server" ID="txtNewUser" CssClass="form-control"  placeholder="Username"></asp:TextBox>
                            </div>
                        </div>
                        <div class='fg mb-3 row'>
                            <Label Class='col-sm-4 col-form-label'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Password") %>:</label>
                            <div class='col-sm-8'>
                                <asp:TextBox ID="txtNewPassword" runat="server" CssClass="form-control" placeholder="Password" TextMode="Password"></asp:TextBox>
                            </div>
                        </div>
                        <div class='fg mb-3 row'>
                            <Label Class='col-sm-4 col-form-label'>Confirm Password:</label>
                            <div class='col-sm-8'>
                                <asp:TextBox ID="txtNewCofirm" runat="server" CssClass="form-control" placeholder="Password" TextMode="Password"></asp:TextBox>
                            </div>
                        </div>

                        <div class="loginBoxWrp nb mt-4">
                            <div class="d-grid gap-2">
                                <asp:Button ID="butPreRegister" runat="server" Text="Continue" CssClass="btn btn-primary btn-lg register_proc" OnClientClick="showLoad()" />
                            </div>
                        </div>
                    </div>
                    <hr>
                    <span class="db cb t-6 mb-2"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "haveaccount") %></span>
                    <asp:Button ID="butSignupLogin" runat="server" Text="Login" CssClass="btn btn-link t-6 btn-sm regbox_loginbtn" OnClientClick="showLoad()"/>
                </div>
            </asp:View>

            <asp:View ID="viewForgot" runat="server">
                <div Class="grid_regular p30 borderRadius shadow-normal loginBoxWrp" style="max-width:400px;">
                    <h5 class="mb-3"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Recover Your Password") %></h5>
                    <p class="mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "recoverPass") %></p>
                    <div class="fg mb-3">
                        <asp:TextBox ID="txtForgonEmail" runat="server" CssClass="form-control"  aria-describedby="emailHelp" TextMode="SingleLine" placeholder="Email Address..."></asp:TextBox>
                    </div>
                    <asp:PlaceHolder ID="phCaptcha2" runat="server"></asp:PlaceHolder>

                    <div class="d-grid gap-2">
                        <asp:Button ID="butForgot" runat="server" Text="Proceed" CssClass="btn btn-primary btn-lg mb-3" OnClientClick="showLoad()"/>
                    </div>
                    <a href="/login" class="btn-default btn btn-xs"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Cancel") %></a>
                </div>
            </asp:View>

            <asp:View ID="viewConfirmation" runat="server">
                <div Class="grid_regular p30 borderRadius shadow-normal loginBoxWrp">
                    <h4 class="mb-3"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Check Your Inbox") %></h4>
                    <p class="mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "emailSent") %></p>

                    <a href ="/Login" Class="btn btn-default"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Close") %></a>
                </div>
            </asp:View>

            <asp:View ID="viewVerify" runat="server">
                <div class="registerSteps ni ns">
                    <a href="javascript:void(0)" class="done"><svg class="icon-check svg-24"><use xlink:href="/ui/src/content/icons/icons.svg#icon-check"></use></svg><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Personal") %></a>
                    <a href="javascript:void(0)" class="done"><svg class="icon-check svg-24"><use xlink:href="/ui/src/content/icons/icons.svg#icon-check"></use></svg><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Security") %></a>
                    <a href="javascript:void(0)" class="active text-primary"><svg class="icon-unlock-alt svg-24"><use xlink:href="/ui/src/content/icons/icons.svg#icon-unlock-alt"></use></svg><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Verification") %></a>
                </div>

                <div Class="grid_regular p0 pb30 borderRadius shadow-normal loginBoxWrp registerBox btl0 btr0">
                    <div class="db w100 p30 pb10 text-left">
                        <h5 class="mb-4 t-6 text-left"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Enter Your Verification Codes") %></h5>
                        <p class="mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "emailCodeInfo") %></p>

                        <asp:TextBox ID="txtEmailCode" runat="server" CssClass="form-control mb-3 s__2 text-center AlignCenter" TextMode="SingleLine" placeholder="Email code" autocomplete="off"></asp:TextBox>
                        <asp:TextBox ID="txtMobileCode" runat="server" CssClass="form-control mb-5 s__2 text-center AlignCenter" TextMode="SingleLine" placeholder="SMS code" autocomplete="off"></asp:TextBox>

                        <div class="loginBoxWrp nb mt-4 d-grid gap-2">
                            <asp:Button ID="butRegister" runat="server" Text="Register" CssClass="btn btn-primary btn-lg register_proc" OnClientClick="showLoad()" />
                        </div>
                    </div>
                </div>
            </asp:View>

            <asp:View ID="viewTerms" runat="server">
                <div Class="grid_regular p30 borderRadius shadow-normal loginBoxWrp">
                    <h4 class="mb-4"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Terms of Use") %></h4>
                    <div class="mb-4 text-left w100 AlignCenter" style="max-width:300px;">
                        <div class="reg_s1_policy db mb-3">
                            <a href="javascript:void(0)" class="db h6 t-6 p0 mb-1" onclick="showPolicy('Terms of Use','hTerms')"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Terms of Use") %></a>
                            <span class="db"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "termsInfo") %></span>
                        </div>
                        <div class="reg_s1_policy db">
                            <a href="javascript:void(0)" class="db h6 t-6 p0 mb-1" onclick="showPolicy('Privacy Policy','hPrivacy')"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Privacy Policy") %></a>
                            <span class="db"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "privacyInfo") %></span>
                        </div>
                    </div>

                    <asp:PlaceHolder ID="phCaptcha3" runat="server"></asp:PlaceHolder>

                    <div class="loginBoxWrp nb mt-4 d-grid gap-2">
                        <asp:Button ID="butStartRegister" runat="server" Text="" CssClass="btn btn-primary btn-lg register_proc" OnClientClick="showLoad()" />
                    </div>
                </div>
            </asp:View>

            <asp:View ID="viewSecurity" runat="server">
                <div class="registerSteps ni ns">
                    <a href="javascript:void(0)" class="done"><svg class="icon-check svg-24"><use xlink:href="/ui/src/content/icons/icons.svg#icon-check"></use></svg><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Personal") %></a>
                    <a href="javascript:void(0)" class="active text-primary"><svg class="icon-shield svg-24"><use xlink:href="/ui/src/content/icons/icons.svg#icon-shield"></use></svg><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Security") %></a>
                    <a href="javascript:void(0)"><svg class="icon-unlock-alt svg-24"><use xlink:href="/ui/src/content/icons/icons.svg#icon-unlock-alt"></use></svg><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Verification") %></a>
                </div>


                <div Class="grid_regular p0 pb30 borderRadius shadow-normal loginBoxWrp registerBox btl0 btr0">
                    <div class="db w100 p30 pb10 text-left">
                        <h5 class="mb-4 t-6 text-left"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Your Account Recovery Secure Questions") %></h5>
                        <div class='fg mb-3 row'>
                            <Label Class='col-sm-4 col-form-label'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Secret Question") %> 1:</label>
                            <div class='col-sm-8'>
                                <asp:DropDownList ID="cboQuestion1" runat="server" CssClass="form-control mb-2"></asp:DropDownList>
                                <asp:TextBox ID="txtQuestion1" runat="server" CssClass="form-control" TextMode="SingleLine" placeholder="Answer"></asp:TextBox>
                            </div>
                        </div>
                        <div class='fg mb-3 row'>
                            <Label Class='col-sm-4 col-form-label'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Secret Question") %> 2:</label>
                            <div class='col-sm-8'>
                                <asp:DropDownList ID="cboQuestion2" runat="server" CssClass="form-control mb-2"></asp:DropDownList>
                                <asp:TextBox ID="txtQuestion2" runat="server" CssClass="form-control" TextMode="SingleLine" placeholder="Answer"></asp:TextBox>
                            </div>
                        </div>
                        <div class='fg mb-3 row'>
                            <Label Class='col-sm-4 col-form-label'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Secret Question") %> 3:</label>
                            <div class='col-sm-8'>
                                <asp:DropDownList ID="cboQuestion3" runat="server" CssClass="form-control mb-2"></asp:DropDownList>
                                <asp:TextBox ID="txtQuestion3" runat="server" CssClass="form-control" TextMode="SingleLine" placeholder="Answer"></asp:TextBox>
                            </div>
                        </div>
                        <div class="loginBoxWrp nb mt-4 d-grid gap-2">
                            <asp:Button ID="butPreRegister2" runat="server" Text="" CssClass="btn btn-primary btn-lg register_proc" OnClientClick="showLoad()" />
                        </div>
                    </div>

                </div>
            </asp:View>

            <asp:View ID="viewMissingSecurity" runat="server">
                <div Class="grid_regular p0 pb30 borderRadius shadow-normal loginBoxWrp registerBox">
                    <div class="db w100 p30 pb10 text-left">
                        <h5 class="mb-4 t-6 text-left"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Your Account Recovery Secure Questions") %></h5>
                        <div class='fg mb-3 row'>
                            <Label Class='col-sm-4 col-form-label'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Secret Question") %> 1:</label>
                            <div class='col-sm-8'>
                                <asp:DropDownList ID="cboQuestion1m" runat="server" CssClass="form-control mb-2"></asp:DropDownList>
                                <asp:TextBox ID="txtQuestion1m" runat="server" CssClass="form-control" TextMode="SingleLine" placeholder=""></asp:TextBox>
                            </div>
                        </div>
                        <div class='fg mb-3 row'>
                            <Label Class='col-sm-4 col-form-label'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Secret Question") %> 2:</label>
                            <div class='col-sm-8'>
                                <asp:DropDownList ID="cboQuestion2m" runat="server" CssClass="form-control mb-2"></asp:DropDownList>
                                <asp:TextBox ID="txtQuestion2m" runat="server" CssClass="form-control" TextMode="SingleLine" placeholder=""></asp:TextBox>
                            </div>
                        </div>
                        <div class='fg mb-3 row'>
                            <Label Class='col-sm-4 col-form-label'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Secret Question") %> 3:</label>
                            <div class='col-sm-8'>
                                <asp:DropDownList ID="cboQuestion3m" runat="server" CssClass="form-control mb-2"></asp:DropDownList>
                                <asp:TextBox ID="txtQuestion3m" runat="server" CssClass="form-control" TextMode="SingleLine" placeholder=""></asp:TextBox>
                            </div>
                        </div>
                        <div class="loginBoxWrp nb mt-4 d-grid gap-2">
                            <asp:Button ID="butSecurity" runat="server" Text="" CssClass="btn btn-primary btn-lg register_proc" OnClientClick="showLoad()" />
                        </div>
                    </div>

                </div>
            </asp:View>

            <asp:View ID="viewKYC" runat="server">
                <div id="kyc_form" runat="server">

                   <div class="w100">
                        <asp:UpdatePanel ID="pnlKYC" runat="server" RenderMode="Inline" ClientIDMode="Static">
                        <ContentTemplate>

                            <div id="divInfo" runat="server" class="form_verify divInfo mw100 borderRadius shadow-popup mshadow_n tshadow_n mb-r-0 tb-r-0">
    <%--                            <h4 data-group='accver' onclick="toggleActive(this,'-1', '', '', true)">Personal Information</h4>--%>
                                <div class="form_verify_i">
                                    <h5 class="mt0">User Information</h5>
                                    <div class="row med">
                                        <div class="col-lg-6">
                                            <div class="fg mb-3">
                                                <label class="form-label" for="txtFirst">First name:</label>
                                                <asp:TextBox ID="txtFirst" runat="server" CssClass="form-control req" ClientIDMode="Static" ReadOnly="True"></asp:TextBox>
                                            </div>
                                        </div>
                                        <div class="col-lg-6">
                                            <div class="fg mb-3">
                                                <label class="form-label" for="txtLast">Last name:</label>
                                                <asp:TextBox ID="txtLast" runat="server" CssClass="form-control req" ClientIDMode="Static" ReadOnly="True"></asp:TextBox>
                                            </div>
                                        </div>
                                    </div>
                                    <div class="fg mb-3">
                                        <label class="form-label" for="txtPhone">Phone Number:</label>
                                        <div class="input-group mb-3 accver_verify phoneVerify">
                                            <asp:DropDownList ID="DropDownList1" runat="server" CssClass="form-control select2-phonecode" ClientIDMode="Static" onchange="phoneCodeInsert(this)" Enabled="False"></asp:DropDownList>
                                            <asp:TextBox ID="txtPhone" type="tel" runat="server" CssClass="form-control e-kp req" ClientIDMode="Static" ReadOnly="True"></asp:TextBox>
                                        </div>
                                    </div>
                                    <div class="fg mb-3">
                                        <label class="form-label" for="txtEmail">Email Address:</label>
                                        <div class="input-group mb-3 accver_verify emailVerify">
                                            <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control req" ClientIDMode="Static" ReadOnly="True"></asp:TextBox>
                                        </div>
                                    </div>

                                    <div class="row med">
                                        <div class="col-lg-6">
                                            <div class="fg mb-3">
                                                <label class="form-label" for="txtDOB">Date of Birth:</label>
                                                <asp:TextBox ID="txtDOB" runat="server" CssClass="tinydatepicker-init form-control req tinydatepicker-init" placeholder="MM/DD/YYYY" autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                            </div>
                                        </div>
                                        <div class="col-lg-6">
                                            <div class="fg mb-3">
                                                <label class="form-label" for="txtSSN">Social Security Number:</label>
                                                <asp:TextBox ID="txtSSN" runat="server" CssClass="form-control req" ClientIDMode="Static"></asp:TextBox>
                                            </div>
                                        </div>
                                    </div>
                                    <div class="row med">
                                        <div class="col-lg-4">
                                            <div class="fg mb-3">
                                                <label class="form-label" for="txtOccupation">Occupation:</label>
                                                <asp:TextBox ID="txtOccupation" runat="server" CssClass="form-control req" autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                            </div>
                                        </div>
                                        <div class="col-lg-4">
                                            <div class="fg mb-3">
                                                <label class="form-label" for="txtGross">Gross Income:</label>
                                                <asp:TextBox ID="txtGross" runat="server" CssClass="form-control req" ClientIDMode="Static" TextMode="Number"></asp:TextBox>
                                            </div>
                                        </div>
                                        <div class="col-lg-4">
                                            <div class="fg mb-3">
                                                <label class="form-label" for="cboIncomeSource">Source of Income:</label>
                                                <asp:DropDownList ID="cboIncomeSource" runat="server" CssClass="form-control req" ClientIDMode="Static">
                                                    <asp:ListItem Value="" Text="Choose" />
                                                    <asp:ListItem Value="1" Text="Salary/Earnings" />
                                                    <asp:ListItem Value="2" Text="Personal Savings" />
                                                    <asp:ListItem Value="3" Text="Pensions" />
                                                    <asp:ListItem Value="4" Text="Inheritance" />
                                                    <asp:ListItem Value="5" Text="Investment" />
                                                    <asp:ListItem Value="6" Text="Other" />
                                                </asp:DropDownList>
                                            </div>
                                        </div>
                                    </div>

                                    <div id="divUserAddress" runat="server">
                                        <h5>Address</h5>
                                        <div class="fg mb-3">
                                            <label class="form-label" for="cboCountryUser">Country:</label>
                                            <asp:DropDownList ID="cboCountryUser" runat="server" CssClass="form-control select2-country cboCountry req" onchange="getStates()" ClientIDMode="Static"></asp:DropDownList>
                                        </div>
                                        <div class="fg mb-3">
                                            <label class="form-label" for="txtAddress1User">Address 1:</label>
                                            <asp:TextBox ID="txtAddress1User" runat="server" CssClass="form-control req" ClientIDMode="Static"></asp:TextBox>
                                        </div>
                                        <div class="fg mb-3">
                                            <label class="form-label" for="txtAddress2User">Address 2:</label>
                                            <asp:TextBox ID="txtAddress2User" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                        </div>
                                        <div class="fg mb-3" data-switch="city">
                                            <label class="form-label" for="txtCityUser">City:</label>
                                            <asp:TextBox ID="txtCityUser" runat="server" CssClass="form-control req" ClientIDMode="Static"></asp:TextBox>
                                        </div>
                                        <div class="row med">
                                            <div class=" col-8 col-md-6" id="divStateUser" runat="server">
                                                <div class="fg mb-3" data-switch="state">
                                                    <label class="form-label" for="cboStateUser">State:</label>
                                                    <select ID="cboStateUser" runat="server" Class="form-select req cboState" onchange="selStateUSC(this, 'hStateUser')"></select>
                                                    <asp:HiddenField ID="hStateUser" runat="server" ClientIDMode="Static" />
                                                </div>
                                            </div>
                                            <div class=" col-4 col-md-6">
                                                <div class="fg mb-3" data-switch="postal">
                                                    <label class="form-label" for="txtPostalCodeUser">Postal Code:</label>
                                                    <asp:TextBox ID="txtPostalCodeUser" runat="server" CssClass="form-control req" ClientIDMode="Static"></asp:TextBox>
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                </div><!-- end form_verify_i -->

                                <div id="divCustomer" runat="server" class="form_verify_i mt0 pt0">
                                    <h5 id="lblTitle1" runat="server" class="mt0">Account Information</h5>
                                    <div class="fg mb-3" >
                                        <label class="form-label" for="chkAccountPurpose">Purpose of This Account:</label>
                                        <asp:CheckBoxList ID="chkAccountPurpose" runat="server" CssClass="custom-checkbox dt req" ClientIDMode="Static" RepeatDirection=Horizontal RepeatLayout=Flow>
                                            <asp:ListItem Value="1" Text="Long-term savings" />
                                            <asp:ListItem Value="2" Text="Short-term savings" />
                                            <asp:ListItem Value="3" Text="Retirement Investments" />
                                            <asp:ListItem Value="4" Text="Short-term Investments" />
                                            <asp:ListItem Value="5" Text="Long-term Investments" />
                                            <asp:ListItem Value="6" Text="Coin Exchange" />
                                            <asp:ListItem Value="7" Text="Trading" />
                                        </asp:CheckBoxList>
                                    </div>
                                    <div class="row">
                                        <div class="col-lg-6">
                                            <div class="fg mb-3">
                                                <label class="form-label" for="cboDepositNumber">Monthly Deposits:</label>
                                                <asp:DropDownList ID="cboDepositNumber" runat="server" CssClass="form-control req" ClientIDMode="Static">
                                                    <asp:ListItem Value="" Text="Choose" />
                                                    <asp:ListItem Value="1" Text="0-2" />
                                                    <asp:ListItem Value="2" Text="3-5" />
                                                    <asp:ListItem Value="3" Text="6-10" />
                                                    <asp:ListItem Value="4" Text="11-20" />
                                                    <asp:ListItem Value="5" Text="21-30" />
                                                    <asp:ListItem Value="6" Text="31+" />
                                                </asp:DropDownList>
                                            </div>
                                        </div>
                                        <div class="col-lg-6">
                                            <div class="fg mb-3">
                                                <label class="form-label" for="cboDepositVolume">Total Monthly Deposit Volumne:</label>
                                                <asp:DropDownList ID="cboDepositVolume" runat="server" CssClass="form-control req" ClientIDMode="Static">
                                                    <asp:ListItem Value="" Text="Choose" />
                                                    <asp:ListItem Value="1" Text="$0 - $100" />
                                                    <asp:ListItem Value="2" Text="$100 - $500" />
                                                    <asp:ListItem Value="3" Text="$500 - $1,000" />
                                                    <asp:ListItem Value="4" Text="$1,000 - $5,000" />
                                                    <asp:ListItem Value="5" Text="$5,000 - $10,000" />
                                                    <asp:ListItem Value="6" Text="$10,000 - $30,000" />
                                                    <asp:ListItem Value="7" Text="$30,000 - $50,000" />
                                                    <asp:ListItem Value="8" Text="$50,000+" />
                                                </asp:DropDownList>
                                            </div>
                                        </div>
                                    </div>
                                    <div class="row">
                                        <div class="col-lg-6">
                                            <div class="fg mb-3">
                                                <label class="form-label" for="cboWithdrawNumber">Monthly Withdrawals:</label>
                                                <asp:DropDownList ID="cboWithdrawNumber" runat="server" CssClass="form-control req" ClientIDMode="Static">
                                                    <asp:ListItem Value="" Text="Choose" />
                                                    <asp:ListItem Value="1" Text="0-2" />
                                                    <asp:ListItem Value="2" Text="3-5" />
                                                    <asp:ListItem Value="3" Text="6-10" />
                                                    <asp:ListItem Value="4" Text="11-20" />
                                                    <asp:ListItem Value="5" Text="21-30" />
                                                    <asp:ListItem Value="6" Text="31+" />
                                                </asp:DropDownList>
                                            </div>
                                        </div>
                                        <div class="col-lg-6">
                                            <div class="fg mb-3">
                                                <label class="form-label" for="cboWithdrawVolume">Total Monthly Withdrawal Volumne:</label>
                                                <asp:DropDownList ID="cboWithdrawVolume" runat="server" CssClass="form-control req" ClientIDMode="Static">
                                                    <asp:ListItem Value="" Text="Choose" />
                                                    <asp:ListItem Value="1" Text="$0 - $100" />
                                                    <asp:ListItem Value="2" Text="$100 - $500" />
                                                    <asp:ListItem Value="3" Text="$500 - $1,000" />
                                                    <asp:ListItem Value="4" Text="$1,000 - $5,000" />
                                                    <asp:ListItem Value="5" Text="$5,000 - $10,000" />
                                                    <asp:ListItem Value="6" Text="$10,000 - $30,000" />
                                                    <asp:ListItem Value="7" Text="$30,000 - $50,000" />
                                                    <asp:ListItem Value="8" Text="$50,000+" />
                                                </asp:DropDownList>
                                            </div>
                                        </div>
                                    </div>

                                    <div id="divBusiness" runat="server">
                                        <div class="row">
                                            <div class="col-lg-6">
                                                <div class="fg mb-3" >
                                                    <label class="form-label" for="txtLegalName">Legal Name:</label>
                                                    <asp:TextBox ID="txtLegalName" runat="server" CssClass="form-control req" ClientIDMode="Static"></asp:TextBox>
                                                </div>
                                            </div>
                                            <div class="col-lg-6">
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="cboCompanyType">Company Type:</label>
                                                    <asp:DropDownList ID="cboCompanyType" runat="server" CssClass="form-control req" ClientIDMode="Static">
                                                        <asp:ListItem Value="" Text="Choose" />
                                                        <asp:ListItem Value="1" Text="General Partnership" />
                                                        <asp:ListItem Value="2" Text="For-profit Corporation (Inc)" />
                                                        <asp:ListItem Value="3" Text="Limited Company" />
                                                        <asp:ListItem Value="4" Text="Limited Liability Company (LLC)" />
                                                        <asp:ListItem Value="5" Text="Limited Liability Partnership (LLP)" />
                                                        <asp:ListItem Value="6" Text="Limited Partnership (LP)" />
                                                        <asp:ListItem Value="7" Text="Non-profit Corporation" />
                                                        <asp:ListItem Value="8" Text="Sole Proprietorship" />
                                                        <asp:ListItem Value="9" Text="Other" />
                                                    </asp:DropDownList>
                                                </div>
                                            </div>
                                        </div>

                                        <div class="row">
                                            <div class="col-lg-6">
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="txtTaxID">Tax Identification Number:</label>
                                                    <asp:TextBox ID="txtTaxID" runat="server" CssClass="form-control req" ClientIDMode="Static"></asp:TextBox>
                                                </div>
                                            </div>
                                            <div class="col-lg-6">
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="txtBusinessDate">Date of Business Established:</label>
                                                    <asp:TextBox ID="txtBusinessDate" runat="server" CssClass="tinydatepicker-init form-control req tinydatepicker-init" placeholder="MM/DD/YYYY" autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                                </div>
                                            </div>
                                        </div>

                                        <div class="row">
                                            <div class="col-lg-6">
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="cboPublicBusiness">Is Your Institution Publicly Owned?</label>
                                                    <asp:DropDownList ID="cboPublicBusiness" runat="server" CssClass="form-control req" ClientIDMode="Static">
                                                        <asp:ListItem Value="" Text="Choose" />
                                                        <asp:ListItem Value="1" Text="No" />
                                                        <asp:ListItem Value="2" Text="Yes" />
                                                    </asp:DropDownList>
                                                </div>
                                            </div>
                                            <div class="col-lg-6">
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="txtWebsite">Website:</label>
                                                    <asp:TextBox ID="txtWebsite" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                                </div>
                                            </div>
                                        </div>

                                        <h5 class="mb-1">Beneficial Owners</h5>
                                        <p class="mb-4">Directly or indirectly owns more than 10% of the Applicant or has effective control over the Applicant.</p>

                                        <div class="fg mb-3">
                                            <label class="form-label" for="txtOwner">First And Last Name With Address Through Comma:</label>
                                            <asp:TextBox ID="txtOwner" runat="server" CssClass="form-control" ClientIDMode="Static" placeholder="First Name Last Name Address, First Name Last Name Address,..."></asp:TextBox>
                                        </div>

                                        <h5>Business Registered Address</h5>
                                        <div class="fg mb-3">
                                            <label class="form-label" for="cboCountryBus">Country:</label>
                                            <asp:DropDownList ID="cboCountryBus" runat="server" CssClass="form-control select2-country cboCountry req" onchange="getStates()" ClientIDMode="Static"></asp:DropDownList>
                                        </div>
                                        <div class="fg mb-3">
                                            <label class="form-label" for="txtAddress1Bus">Address 1:</label>
                                            <asp:TextBox ID="txtAddress1Bus" runat="server" CssClass="form-control req" ClientIDMode="Static"></asp:TextBox>
                                        </div>
                                        <div class="fg mb-3">
                                            <label class="form-label" for="txtAddress2Bus">Address 2:</label>
                                            <asp:TextBox ID="txtAddress2Bus" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                        </div>
                                        <div class="fg mb-3">
                                            <label class="form-label" for="txtCityBus">City:</label>
                                            <asp:TextBox ID="txtCityBus" runat="server" CssClass="form-control req" ClientIDMode="Static"></asp:TextBox>
                                        </div>
                                        <div class="row">
                                            <div class="col-6" id="divStateBus" runat="server">
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="cboStateBus">State:</label>
                                                    <select id="cboStateBus" runat="server" Class="form-select req cboState"></select>
                                                    <asp:HiddenField ID="hStateBus" runat="server" />
                                                </div>
                                            </div>
                                            <div class="col-6">
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="txtPostalCodeBus">Postal Code:</label>
                                                    <asp:TextBox ID="txtPostalCodeBus" runat="server" CssClass="form-control req" ClientIDMode="Static"></asp:TextBox>
                                                </div>
                                            </div>
                                        </div>
                                        <div class="fg mb-3">
                                            <label class="form-label" for="txtOperatingAddress">Operating Address (if different):</label>
                                            <asp:TextBox ID="txtOperatingAddress" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                        </div>
                                    </div>
                            
                                </div>    

                                <div id="div1" runat="server" class="form_verify_i mt0 pt0">
                                    <h5 class="mt0">Bank Connection</h5>

                                    <h6 class="mb-3"><small class="db fl cb" style="line-height:13px;">Option 1:</small><span class="db fl cb">Enter bank information manually</span></h6>
                                    <div id="bankAll" >
                                        <div class="row med">
                                            <div class="col-12 col-md-6">
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="txtRouting">Routing Number:</label>
                                                    <asp:TextBox ID="txtRouting" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                                </div>
                                            </div>
                                            <div class="col-12 col-md-6">
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="txtAccount">Account Number:</label>
                                                    <asp:TextBox ID="txtAccount" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                                </div>
                                            </div>
                                        </div>
                                        <div class="row med">
                                            <div class="col-12 col-md-6">
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="cboAccountType">Account Type:</labe>
                                                    <asp:DropDownList ID="cboAccountType" runat="server" CssClass="form-control" ClientIDMode="Static">
                                                        <asp:ListItem Value="0" Text="Choose One" />
                                                        <asp:ListItem Value="1" Text="Checking" />
                                                        <asp:ListItem Value="2" Text="Saving" />
                                                    </asp:DropDownList>
                                                </div>
                                            </div>
                                            <div class="col-12 col-md-6">
                                                <div class="fg mb-3">
                                                    <label class="form-label" for="txtNotes">Additional Information:</label>
                                                    <asp:TextBox ID="txtNotes" runat="server" CssClass="form-control" placeholder='Notes for our compliance team' ClientIDMode="Static"></asp:TextBox>
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                    <hr>
                                    <div class="fg mb-3 connectAcc">
                                        <script src="https://cdn.plaid.com/link/v2/stable/link-initialize.js" async></script>
                                        <h6 class="mb-3 mt-3"><small class="db fl cb" style="line-height:13px;">Option 2:</small><span class="db fl cb">Connect your bank account using Plaid (US only)</span></h6>
                                        <a id="connectPlaid" href="javascript:void(0)" onclick="initPlaid()" class="btn btn-default round"><svg class="icon-add-plus p-r me-2 svg-14"><use xlink:href="/ui/src/content/icons/icons.svg#icon-add-plus"></use></svg><span>Connect With Plaid</span></a>
                                        <div id="cPlaidOK" class="dn-i"><span class="svg-success-circle l m">Plaid Connected Successfully.</span></div>
                                    </div>
                                </div>


                                <div id="divDocBus" runat="server" class="form_verify_i mt0 pt0">
                                    <h5 class="mt0 mb-1">Business Verify</h5>
                                    <label class="form-label mb-3">All documents are required. Please provide the reason for not submitting any of the documents.</label>
                                    <div class="fg mb-3 mb0">
    <%--                                    <asp:DropDownList ID="cboDoc" runat="server" CssClass="form-control" ClientIDMode="Static">
                                            <asp:ListItem Value="1" Text="Company Identification" />
                                            <asp:ListItem Value="2" Text="Identification of Beneficial Owners" />
                                            <asp:ListItem Value="3" Text="Business Bank Statmements (last 3 months)" />
                                            <asp:ListItem Value="4" Text="End-of-year financial statement" />
                                        </asp:DropDownList>--%>
                                        <br>
                                        <div class="row">
                                            <div class="col-lg-6">
                                                <div id="docCI" class="docBusUploader file-dz req" data-req="" data-itemvalue="1">
                                                    <div class="dz-message needsclick">
                                                        <img class="uploader-note-img img-30 AlignCenter mb-2" src="/ui/src/content/icons/upload.svg"/>
                                                        <span class="h4 df flex-hc flex-vm">Company Identification</span>
                                                        <span class="note needsclick"><span class="btn btn-sm btn-primary round">Upload</span><i class="db cb mt-1">(5mb max.)</i></span>
                                                    </div>
                                                </div>
                                            </div>
                                            <div class="col-lg-6">
                                                <div id="docIBO" class="docBusUploader file-dz req" data-req="" data-itemvalue="2">
                                                    <div class="dz-message needsclick">
                                                        <img class="uploader-note-img img-30 AlignCenter mb-2" src="/ui/src/content/icons/upload.svg"/>
                                                        <span class="h4 df flex-hc flex-vm">Identification of Beneficial Owners</span>
                                                        <span class="note needsclick"><span class="btn btn-sm btn-primary round">Upload</span><i class="db cb mt-1">(5mb max.)</i></span>
                                                    </div>
                                                </div>
                                            </div>
                                        </div>
                                        <div class="row">
                                            <div class="col-lg-6">
                                                <div id="docBBS" class="docBusUploader file-dz" data-req="" data-itemvalue="3">
                                                    <div class="dz-message needsclick">
                                                        <img class="uploader-note-img img-30 AlignCenter mb-2" src="/ui/src/content/icons/upload.svg"/>
                                                        <span class="h4 df flex-hc flex-vm">Business Bank Statmements (last 3 months)</span>
                                                        <span class="note needsclick"><span class="btn btn-sm btn-primary round">Upload</span><i class="db cb mt-1">(5mb max. each)</i></span>
                                                    </div>
                                                </div>
                                            </div>
                                            <div class="col-lg-6">
                                                <div id="docEFS" class="docBusUploader file-dz" data-req="" data-itemvalue="4">
                                                    <div class="dz-message needsclick">
                                                        <img class="uploader-note-img img-30 AlignCenter mb-2" src="/ui/src/content/icons/upload.svg"/>
                                                        <span class="h4 df flex-hc flex-vm">End-of-year financial statement</span>
                                                        <span class="note needsclick"><span class="btn btn-sm btn-primary round">Upload</span><i class="db cb mt-1">(5mb max.)</i></span>
                                                    </div>
                                                </div>
                                            </div>
                                        </div>

                                        <asp:PlaceHolder ID="phDoc" runat="server" ClientIDMode="Static"></asp:PlaceHolder>      
                                    
                                    </div>
                                </div>

                                <div id="eSign" class="form_verify_i mt0 pt0 clearfix">
                                    <h5 class="mt0">Electronic Signature</h5>
                                    <div class="fg mb-3">
                                        <label class="form-label" for="txtFullName">Full Name:</label>
                                        <asp:TextBox ID="txtFullName" runat="server" CssClass="form-control req" placeholder='First and Last Name' ClientIDMode="Static"></asp:TextBox>
                                    </div>
                                    <div class="fg mb-3" id="divSignTitle" runat="server">
                                        <label class="form-label" for="txtJobTitle">Job Title:</label>
                                        <asp:TextBox ID="txtJobTitle" runat="server" CssClass="form-control req" placeholder='' ClientIDMode="Static"></asp:TextBox>
                                    </div>
                                    <div class="fg mb-3 fl cb w100 mb0">
                                        <div class="area_highlight mb-4">
                                            <div class="custom-checkbox b-r">
                                                <input type="checkbox" name="term" id="term" value="1" class="req" />
                                                <label for="term" class="t-6 form-label">I confirm that all information submitted, to the best of my knowledge, is true, accurate and up-to-date.</label>
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            </div> <!-- end divInfo -->

                            <div id="divSumSub" runat="server" class="form_verify mw100 bg-transparent divSumSub clearfix" visible="false">
                                <div id="sumSubWrap" class="sumSubWrap"></div>
                            </div>

                            <div id="divThankyou" runat="server" class="form_verify mw100 bg-white mw100 borderRadius shadow-popup mshadow_n tshadow_n mb-r-0 tb-r-0 divThankyou clearfix" style="display:none">
                                <div class="form_verify_i">
                                    <span class="AlignCenter mt-3"><label class='icon-checkanim' for='check'><div class='check-icon'></div></label></span>
                                    <h3 class="text-center">Thank you for trusting us.</h3>
                                    <p class="text-center">Your KYC was submitted successfully. We are waiting for your identity verification.<br>Once it is verified, you will be notified by our team.</p>
                                    <a href="/?logoff=1" class="btn btn-primary btn-lg btn-wide round btn-glow AlignCenter mt-5 mb-3">Logout</a>
                                </div>
                            </div>

                            <div class="kycAction mbg-white tbg-white clearfix fl cb w100 mpb40 tpb40">
                                <asp:Button id="butKYC" runat="server" Text="Submit For Approval" CssClass="btn btn-primary btn-lg btn-wide round btn-glow AlignCenter mt-5 mb-3 mmt-3 mmb-3 tmt-3 tmb-3"  ClientIDMode="Static" OnClientClick="return submitKyc()"/>
                                <a id="kycCancel" href="/?logoff=1" runat="server" class="btn btn-default round AlignCenter">Logout</a>
                            </div>

                        </ContentTemplate>
                        <Triggers>
                            <asp:AsyncPostBackTrigger ControlID="butKYC"/>
                        </Triggers>
                       </asp:UpdatePanel>

                   </div> <!-- end w100 -->
            </div> <!-- end kyc_form -->
            </asp:View>
        </asp:MultiView>
    </div>



<script>

    /* EXTRA DICTIONARY RESOURCES FOR SPECIFIC PAGE */
    langdict.gl_GroupName = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Group Name") %>";
    langdict.gh_editGroupName = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "editGroupName") %>";
    langdict.gh_sentVerificationPhone = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "sentVerificationPhone") %>";
    langdict.gh_sentVerificationEmail = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "sentVerificationEmail") %>";
    langdict.gh_enterVerificationCode = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "enterVerificationCode") %>";
    langdict.gl_PassChangeSuccess = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "PassChangeSuccess") %>";
    langdict.gh_newPasswordLogin = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "newPasswordLogin") %>";


    var prm = Sys.WebForms.PageRequestManager.getInstance();
        prm.add_endRequest(EndRequest);

    function EndRequest(sender, args) {
        runSumSub();
        loading ? loading.classList.remove("visible") : void 0;
    }

    function runSumSub() {
        let el_divSumSub = x0(".divSumSub");
        if (el_divSumSub && v_hKYC != "") {
            launchWebSdk("<%=sumSubFlow %>");
        }
    }

    function showLoad() {
        loading ? loading.classList.add("visible") : void 0;
    }

    function showPolicy(title,a) {
        popIt("message", "info", 700, title, {
                text: document.querySelector("div[id$='" + a + "']").innerHTML,
                footlink: [{ name: langdict.gl_Close, onclick: "overlayBoxClose()", class: "btn btn-primary" }],
            });
    }

    function submitKyc() {
        return validateForm(x0(".divInfo"));
    }

    head.load({ dz: "/Scripts/dropzone/dropzone.min.js" }, function () {
        head.load({ dzcss: "/Scripts/dropzone/dropzone.min.css" });
        dropzones();
    });

    head.load({ tinypicker: "/Scripts/tiny-date-picker.min.js" }, { tinypickercss: "/ui/src/css/tiny-date-picker.min.css" }, function () {
        assignDP();
    });  

    async function initPlaid() {
        const fetchLinkToken = async () => {
            const response = await fetch('/api/PlaidToken/CreateLinkToken?cID=<%=customerID %>&cName=<%=customerName%>', { method: 'POST' });
            const responseJSON = await response.json();
            return responseJSON.link_token;
        };
        const configs = {
            // 1. Pass a new link_token to Link.
            token: await fetchLinkToken(),
            onSuccess: async function (public_token, metadata) {
                bankAddFinalize(public_token, metadata)
            },
            onExit: async function (err, metadata) {
                // 2b. Gracefully handle the invalid link token error. A link token
                // can become invalidated if it expires, has already been used
                // for a link session, or is associated with too many invalid logins.
                //if (err != null && err.error_code === 'INVALID_LINK_TOKEN') {
                //    linkHandler.destroy();
                //    linkHandler = Plaid.create({
                //        ...configs,
                //        token: await fetchLinkToken(),
                //    });
                //}
                if (err != null) {
                    // Handle any other types of errors.
                }
                // metadata contains information about the institution that the
                // user selected and the most recent API request IDs.
                // Storing this information can be helpful for support.
            },
        };

        var linkHandler = Plaid.create(configs);
            linkHandler.open();
    };

    function bankAddFinalize(token, metadata) {
            if (typeof metadata != "undefined" && metadata) {
                loading ? loading.classList.add("visible") : void 0;

                $.post(window.location.protocol + "//" + window.location.host + '/api/PlaidToken/RetrieveToken', {
                    public_token: token,
                    institution_id: metadata["institution"].institution_id,
                    institution_name: metadata["institution"].name,
                    accounts: metadata["accounts"],
                    userID: "<%= userID %>",
                    customerID: "<%= customerID  %>",
                    name: metadata["institution"].name
                }).done(function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    x0("#connectPlaid").classList.add("dn-i");
                    x0("#cPlaidOK").classList.remove("dn-i");
                    
                });
            } else {
                loading ? loading.classList.remove("visible") : void 0;
                popIt("message", "danger", 350, langdict.ge_PlaidError, langdict.ge_plaidErrorContactUs);
            }
        }

    function assignDP() {
        var dateFields = document.querySelectorAll(".tinydatepicker-init");
            dateFields.forEach(function (field) {
            if (!field.readOnly && !field.disabled) {
                let mode = 'dp-below';
                if (isMobile) {
                    mode = 'dp-modal';
                }
                TinyDatePicker(field, { mode: mode });
            }
        });
    }

    function dropzones() {
        let el_uploader = x(".docBusUploader");
            //if (typeof myDropzone != "undefined") {
            //    myDropzone.destroy();
        //}
        let v_hKYCid = document.getElementById("<%=hKYCid.ClientID %>").value || "";        
        let itemVal = "";

        el_uploader.forEach(function (uploader) {
            itemVal = uploader.getAttribute("data-itemvalue");
            myDropzone = new Dropzone(uploader, {
                url: "/api/Site/kycUpload?action=upload&id="+ v_hKYCid +"&doc=" + itemVal,
                maxFilesize: 5,
                maxFiles: 3,
                acceptedFiles: "image/jpeg,image/png,image/gif",
                //timeout: 120000,
                timeout: 120000,
                error: function (error, errorMsg) {
                    if (error.accepted == false && error.previewElement) {
                        error.previewElement.remove();
                    }
                    //uploader.querySelector(".note").style.display = "";
                    //uploader.querySelector(".uploader-note-img").style.display = "";
                    //uploader.querySelector(".icon-checkanim") ? uploader.querySelector(".icon-checkanim").remove() : void 9;
                    uploader.classList.remove("dz-started");
                    //uploader.classList.add("dz-error");
                    //uploader.querySelector(".note").innerText = errorMsg;
                    //uploader.querySelector(".uploader-note-img").setAttribute("src", "/ui/src/content/icons/warning-red.svg");

                    popIt("message", "danger", 500, "Documents Upload", errorMsg);
                },
                success: function (data) {
                    console.log(data)
                    let uploadCount = uploader.querySelector(".uploadCount");
                    if (uploadCount) {
                        let n = parseInt(uploadCount.innerText);
                        uploadCount.remove();
                        uploadCount = "<div class='uploadCount'>" + (n + 1) + " Files Uploaded</div>";
                    } else {
                        uploadCount = "<div class='uploadCount'>1 File Uploaded</div>"
                    }
                    uploader.setAttribute("data-req", "pass");
                    uploader.classList.remove("error");
                    uploader.classList.remove("dz-started");
                    uploader.classList.remove("dz-error");
                    uploader.classList.add("dz-success");
                    uploader.querySelector(".uploader-note-img").style.display = "none";
                    //uploader.querySelector(".note").style.display = "none";
                    if (!uploader.querySelector(".icon-checkanim")) {
                        uploader.querySelector(".dz-message").insertAdjacentHTML("afterbegin", iconset.checkanim);
                    }
                    uploader.insertAdjacentHTML("afterbegin", uploadCount);
                }
            });
        });
    }

    function addClickEventForPinnedCustomers(companySelectPinned) {
        companySelectPinned.addEventListener("click", function (e) {
            if (e.target && e.target.matches("label") || (e.target && e.target.closest("label"))) {
                if (e.target.classList.contains("log_cmpt_edit") || e.target.closest(".log_cmpt_edit") || e.target.closest(".log_cmpt_pin")) { return false;}
                setTimeout(function () {
                    var clickButton = document.getElementById("<%= lnkCompany.ClientID %>");
                    let id = e.target.closest("li").querySelector("input").value;
                    document.getElementById("<%=hCompany.ClientID %>").value = id
                    clickButton.click();
                }, 250);
            }
        });
    }

    var recSearchTmr;
    function searchUsers() {
        clearTimeout(recSearchTmr);
        recSearchTmr = setTimeout(function () {
            var icon = $(".recSearchWrp:visible").find("span");
            icon.html("<div class='inlineLoader-small'></div>");
            var input, filter, table, tr, td, i, txtValue;
            input = $(".recSearch:visible");
            filter = input[0].value.toUpperCase();
            table = x0(".loginCompanyLst");
            tr = table.querySelectorAll("li");
            let cboGroup = document.getElementById("cboGroup").value.toString().toLowerCase() || "";

            // Loop through all table rows, and hide those who don't match the search query
            for (i = 0; i < tr.length; i++) {
                td = tr[i].querySelectorAll(".log_cmpt_grp");
                var found = false;
                var isFiltered = false;
                var groupName = tr[i].querySelector(".log_cmpt_comp");
                tdsearch: for (a = 0; a < td.length; a++) {
                    if (td[a]) {
                        txtValue = td[a].textContent || td[a].innerText;
                        if (txtValue.toUpperCase().indexOf(filter) > -1) {
                            found = true;
                            if (cboGroup != "" && cboGroup != 0 && cboGroup != "0") {
                                if ((groupName == null) || groupName && groupName.innerText.toString().toLowerCase() != cboGroup) {
                                    found = false;
                                }
                            }
                            break tdsearch;
                        } else {
                            //tr[i].style.display = "none";
                            found = false;
                        }
                    }
                }
                if (found) {
                    tr[i].style.display = "";
                } else {
                    tr[i].style.display = "none";
                }
            }
            setTimeout(function () {
                icon.html(icon[0].getAttribute("data-icon"));
            }, 100);
        }, 250);
    }

    var companySelect = x0(".loginCompanyList");
    var companySelectPinned = x0(".loginCompanyListPinned")
    if (companySelect) {
        companySelect.addEventListener("click", function (e) {
            if (e.target && e.target.matches("label") || (e.target && e.target.closest("label"))) {
                if (e.target.classList.contains("log_cmpt_edit") || e.target.closest(".log_cmpt_edit") || e.target.closest(".log_cmpt_pin")) { return false;}
                setTimeout(function () {
                    var clickButton = document.getElementById("<%= lnkCompany.ClientID %>");
                    let id = e.target.closest("li").querySelector("input").value;
                    document.getElementById("<%=hCompany.ClientID %>").value = id;
                    let companyStore = localStorage.getItem('cSwitch');
                    if (companyStore) {
                        let c = companyStore.split(",");
                        if ($.inArray(String(id), c) < 0) {
                            c.unshift(id);
                            if (c.length > 5) {
                                c.pop();
                            }
                            localStorage.setItem('cSwitch', c.join(","));
                        }
                    } else {
                        localStorage.setItem('cSwitch', id);
                    }
                    clickButton.click();
			    }, 250);
            }
        });
    }
    if (companySelectPinned) {
        addClickEventForPinnedCustomers(companySelectPinned);
    }

    function twofaManualSet(f) {
        var qr = document.querySelector(".login2FAQRImg");
        var qrb = document.getElementById("2faQR");
        var man = document.querySelector(".login2FAManual");
        var manb = document.getElementById("2faManual");
        if (f == 0) {
            qr.classList.add("d-none");
            qrb.classList.remove("d-none");
            man.classList.remove("d-none");
            manb.classList.add("d-none");
        } else {
            qr.classList.remove("d-none");
            qrb.classList.add("d-none");
            man.classList.add("d-none");
            manb.classList.remove("d-none");
        }
    }

    function editCustomer(id, tag, element) {
        element.classList.add("edcs_tmpc");
        popIt("form", "single", 400, langdict.gl_GroupName, {
            text: langdict.gh_editGroupName,
            input: [{ id: "txtTag", value: tag, class: "form-control s__2 AlignCenter", style: "width:100%;" }],
            footlink: [{ name: langdict.gl_Confirm, onclick: "saveCustomer(\"" + id + "\")" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }],
            onopen: "markCompany()",
            onclose: "editCusClose()"
        });
    }

    function markCompany(x) {
        let edtb = document.querySelector(".edcs_tmpc");
        edtb.closest("li").classList.add("cur_edt");
        edtb.classList.remove("edcs_tmpc");
    }

    function editCusClose() {
        document.querySelector(".cur_edt").classList.remove("cur_edt");
    }

    function saveCustomer(id, tag) {
        loading ? loading.classList.add("visible") : void 0;

        postAjax('/api/Site/usersChangeGroup', { id: id, group: document.getElementById("txtTag").value}, function (data) {
            loading ? loading.classList.remove("visible") : void 0;
            document.querySelector(".cur_edt").innerHTML = data;
            let loginCompanyList = document.querySelector(".loginCompanyList");
            let cnt = 0;
            loginCompanyList.querySelectorAll("li").forEach(function (ele) {
                let t = ele.querySelector(".log_cmpt_comp") || "";
                if (t != "") {
                    cnt += 1;
                }
            });
            if (cnt > 0) {
                loginCompanyList.classList.remove("no_groups");
            } else {
                loginCompanyList.classList.add("no_groups");
            }
            overlayBoxClose();
            highlightArea(true, document.querySelector(".cur_edt"));
            editCusClose();
        }, function (data) {
            loading ? loading.classList.remove("visible") : void 0;
            ajaxErrorMulti(data, true);
        });
    }

    <%--function handleTokenKeyup(e) {
        if (e.target.value.length === 6) {
            document.getElementById('<%=butauthenticate.ClientID%>').click();
        }
    }--%>

    head.ready(["jquery"], function () {
        $(document).ready(function () {
            loadSelect2(false);

            <%--const tokenField = document.getElementById('<%=txtToken.ClientID%>');
            if (tokenField) {
                tokenField && tokenField.addEventListener('keyup', handleTokenKeyup);
            }--%>
        });
    });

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
        postAjax('/api/Site/kycVerify', {id: 1, flag: flag}, function (data) {
            loading ? loading.classList.remove("visible") : void 0;
            content = "<div class='s2fa_content text-center'><img src='/ui/src/content/icons/app/" + icon + "' class='payBill-confirm-icon'><h2>" + ttl + " " + langdict.gl_Verification + "</h2><p>" + text + " " + langdict.gh_enterVerificationCode + "</p><input type='number' inputmode='decimal' id='txtCode' name='txtCode' class='form-control AlignCenter border-round s__2' placeholder='" + langdict.gl_Code + "'/></div><div class='editModuleFooter widget'> <a href='javascript:void(0)' onclick='validate(\"" + flag + "\");' class='btn btn-primary'>" + langdict.gl_Verify + "</a> <a href='javascript:void(0)' onclick='close2fa(false)' class='btn btn-danger'>" + langdict.gl_Cancel + "</a> </div>";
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
        postAjax('/api/Site/kycValidate', { id: 1, flag: flag, code: document.getElementById("txtCode").value }, function (data) {
            loading ? loading.classList.remove("visible") : void 0;
            if (validate == "phone") {
                x0(".valbox_phone").innerHTML = "<span class='verify_check db'><svg class='icon-checkmark-round text-success'><use xlink:href='/ui/src/content/icons/icons.svg#icon-checkmark-round'></use></svg><span>"+ langdict.gl_VERIFIED +"</span></span>";
                x0("#txtNewMobile").value = data;
                let pwrp = x0(".phoneVerify");
                pwrp.classList.add("ni");
                highlightArea(true, pwrp);
            } else if (validate == "email") {
                x0(".valbox_email").innerHTML = "<span class='verify_check db'><svg class='icon-checkmark-round text-success'><use xlink:href='/ui/src/content/icons/icons.svg#icon-checkmark-round'></use></svg><span>"+ langdict.gl_VERIFIED +"</span></span>";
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
            countryUrl = "/ui/src/content/icons/";
            stateUrl = "/ui/src/content/icons/";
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
        let code = x.options[x.selectedIndex].getAttribute("data-code");
        let country = x.options[x.selectedIndex].value;
        let txtPhone = document.getElementById("txtNewMobile");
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
            /* !! */
            maskPhone("txtNewMobile", country);
        } else {
            document.querySelector(".phoneVerify").classList.remove("csel");
            txtPhone.value = "";
        }
    }

    function phInput(x) {
        let cboCountry = x0("#cboPhoneCountry");
        if (cboCountry.value == "" || cboCountry.value == "0") {
            event.preventDefault();
        }
    }



    window.onload = function () {
        head.ready(["jquery"], function () {
            var box = document.getElementById('<%=hFinger.ClientID%>');
            if (box) {
                //box.value = collectFingerprint()
                setTimeout(function () {
                    box.value = collectFingerprint()
                },10);
            }

            setTimeout(function () {
                let recSearch = document.getElementById("recSearch");
                if (recSearch) {
                    recSearch.click();
                    recSearch.focus();
                }
            }, 100);

            let urlpass = window.location.search || "";
            if (urlpass != "" && urlpass == "?newp=1") {
                popIt("message", "success", 500, langdict.gl_PassChangeSuccess, {
                    text: langdict.gh_newPasswordLogin,
                    footlink: [{ name: langdict.gl_Login, onclick: "overlayBoxClose()", class: "btn btn-primary" }],
                });

                window.history.pushState({}, document.title, removeParams("newp"));
            }

            let sumbSubBox = x0(".divSumSub");
            if (sumbSubBox) {
                runSumSub();
            }

        });          
    };
</script>

</asp:Content>

