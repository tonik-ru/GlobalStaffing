<%@ Page Title="Account Verification" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="accountVerification.aspx.vb" Inherits="GlobalStaffing.accountVerification" %>


<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
<script src="https://cdn.plaid.com/link/v2/stable/link-initialize.js"></script>

    <div class="page_top_wTabs">
        <div class="accver_top">
            <a id="gsLogo" runat="server" href="/" class="gs-logo-login db fl cl"><img src="/gs-logo-black.png" /></a>
            <a href="/" class="accver_close fr cr btn btn-primary wire black btn-xxs"><svg class="icon-cross-mark"><use xlink:href="/Content/icons/icons.svg#icon-cross-mark"></use></svg>Close</a>
        </div>
        <div class="accver_tabs text-center">
            <h2 class="mb-4"><%: Title %></h2>
            <div class="switch_tabs buttons AlignCenter">
                <a class="switch_tab <%=IIf(screenMode = eScreenMode.personal, "active", "") %>" data-id="personal"  id="lnkKYCp" href="/Verify/Personal">Personal Verification</a>
                <a class="switch_tab <%=IIf(screenMode = eScreenMode.business, "active", "") %>" data-id="personal"  id="lnkKYCb" href="/Verify/Business">Business Verification</a>
            </div>
        </div>
    </div>

    <div class="container page_main clearfix">
        <asp:UpdatePanel ID="updUsers" runat="server">
        <ContentTemplate>
            <asp:HiddenField ID="hVerify" Value="" runat="server" ClientIDMode="Static" />

            <div id="kyc_form" runat="server">

                <div id="divCustomer" runat="server" class="w100">

                    <div class="form_verify w70 mw100 borderRadius shadow-normal active">
                        <h4 id="lblTitle1" runat="server" onclick="toggleActive(this,'-1', '', '', true)" data-group='accver'>Personal Information</h4>

                        <div class="form_verify_i">
                            <div class="row">
                                <div class="col-lg-6">
                                    <div class="form-group">
                                        <label for="txtFirst">First name:</label>
                                        <asp:TextBox ID="txtFirst" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                    </div>
                                </div>
                                <div class="col-lg-6">
                                    <div class="form-group">
                                        <label for="txtLast">Last name:</label>
                                        <asp:TextBox ID="txtLast" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                    </div>
                                </div>
                            </div>
                            <div class="row">
                                <div class="col-lg-6">
                                    <div class="form-group">
                                        <label for="txtDOB">Date of Birth:</label>
                                        <asp:TextBox ID="txtDOB" runat="server" CssClass="tinydatepicker-init form-control" placeholder="MM/DD/YYYY" autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                    </div>
                                </div>
                                <div class="col-lg-6">
                                    <div class="form-group">
                                        <label for="txtSSN">Social Security Number:</label>
                                        <asp:TextBox ID="txtSSN" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                    </div>
                                </div>
                            </div>

                            <div class="form-group">
                                <label for="txtPhone">Phone Number:</label>
                                <div class="input-group mb-3 accver_verify phoneVerify <%=phoneVerifiedCls %>">
                                    <asp:DropDownList ID="cboPhoneCountry" runat="server" CssClass="form-control select2-phonecode" ClientIDMode="Static" onchange="phoneCodeInsert(this)"></asp:DropDownList>
                                    <asp:TextBox ID="txtPhone" type="tel" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                    <div class="input-group-append valbox_phone">
                                        <%=phoneVerified %>
                                        <a class="btn btn-default btn-icon verify_trig" href="javascript:void(0)" onclick="preVerify('phone')"><span>Verify</span></a>
                                    </div>
                                </div>
                            </div>
                            <div class="form-group">
                                <label for="txtEmail">Email Address:</label>
                                <div class="input-group mb-3 accver_verify emailVerify <%=emailVerifiedCls %>">
                                    <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                    <div class="input-group-append valbox_email">
                                        <%=emailVerified %>
                                        <a class="btn btn-default btn-icon verify_trig" href="javascript:void(0)" onclick="verify('email')"><span>Verify</span></a>
                                    </div>
                                </div>
                            </div>

                            <h5 id="lblTitle2" runat="server">Business Details</h5>

                            <div id="divBusiness" runat="server">
                                <div class="form-group" >
                                    <label for="txtLegalName">Legal Name:</label>
                                    <asp:TextBox ID="txtLegalName" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                </div>
                                <div class="form-group">
                                    <label for="cboCompanyType">Company Type:</label>
                                    <asp:DropDownList ID="cboCompanyType" runat="server" CssClass="form-control" ClientIDMode="Static">
                                        <asp:ListItem Value="0" Text="Choose One" />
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
                                <div class="form-group">
                                    <label for="txtTaxID">Tax Identification Number:</label>
                                    <asp:TextBox ID="txtTaxID" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                </div>
                                <div class="form-group">
                                    <label for="txtWebsite">Website:</label>
                                    <asp:TextBox ID="txtWebsite" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                </div>
                                <div class="form-group">
                                    <label for="txtBusinessDate">Date Business Established:</label>
                                    <asp:TextBox ID="txtBusinessDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="MM/DD/YYYY" autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                </div>
                                <div class="form-group">
                                    <label for="cboPublicBusiness">Is your institution publicly owned?</label>
                                    <asp:DropDownList ID="cboPublicBusiness" runat="server" CssClass="form-control" ClientIDMode="Static">
                                        <asp:ListItem Value="0" Text="Choose One" />
                                        <asp:ListItem Value="1" Text="No" />
                                        <asp:ListItem Value="2" Text="Yes" />
                                    </asp:DropDownList>
                                </div>

                                <h5 id="lblTitle3" runat="server">Beneficial Owners</h5>

                                <div class="form-group">
                                    <p>Directly or indirectly owns more than 25% of the Applicant or has effective control over the Applicant.</p>
                                    <label for="txtOwner">First and Last Name:</label>
                                    <asp:TextBox ID="txtOwner" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                </div>
                            </div>

                            <h5 id="lblTitle4" runat="server">Address</h5>

                            <div class="form-group">
                                <label for="txtCountry">Country:</label>
                                <asp:DropDownList ID="cboCountry" runat="server" CssClass="form-control select2-country cboCountry" onchange="getStates()" ClientIDMode="Static"></asp:DropDownList>
                            </div>
                            <div class="form-group">
                                <label for="txtAddress1">Address 1:</label>
                                <asp:TextBox ID="txtAddress1" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                            </div>
                            <div class="form-group">
                                <label for="txtAddress2">Address 2:</label>
                                <asp:TextBox ID="txtAddress2" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                            </div>
                            <div class="row">
                                <div class="col-3">
                                    <div class="form-group">
                                        <label for="txtPostalCode">Postal Code:</label>
                                        <asp:TextBox ID="txtPostalCode" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                    </div>
                                </div>
                                <div class="col-9">
                                    <div class="form-group">
                                        <label for="txtCity">City:</label>
                                        <asp:TextBox ID="txtCity" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                    </div>
                                </div>
                            </div>
                            <div class="form-group">
                                <label for="cboState">State:</label>
                                <asp:DropDownList ID="cboState" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:DropDownList>
                            </div>
                            
                            <a href="javascript:void(0)" onclick="accverNextStep(2)" class="btn btn-primary round fr cb btn-sm mb-4 mt-1">Continue <svg class="icon-angle-down r270 svg-22 p-b" style="margin-top:-2px"><use xlink:href="/Content/icons/icons.svg#icon-angle-down"></use></svg></a>
                        </div>    
                    </div>
                </div>

                <div class="form_verify w70 mw100 borderRadius shadow-normal">
                    <h4 onclick="toggleActive(this,'-1', '', '', false)" data-group='accver'>Verify your identity</h4>
                    <div class="form_verify_i">
                        <div class="form-group">
                            <label>Select the type of document you would like to upload</label>
                            <asp:DropDownList ID="cboDoc" runat="server" CssClass="form-control" ClientIDMode="Static" onchange="setControls();dropzones()">
                            </asp:DropDownList>
                        </div>
                        <div class="form-group">
                            <div id="docUpload" class="file-dz d-none">
                                <div class="dz-message needsclick">
                                    <button type="button" class="dz-button">Drop files here or click to upload.</button><br>
                                    <span class="note needsclick">You can drop multiple files if you wish to upload more than one image.</span>
                                </div>
                            </div>
                        </div>
                        <asp:PlaceHolder ID="phDoc" runat="server" ClientIDMode="Static"></asp:PlaceHolder>
                        
                        <a href="javascript:void(0)" onclick="accverNextStep(3)" class="btn btn-primary round fr cb btn-sm mb-4 mt-1">Continue <svg class="icon-angle-down r270 svg-22 p-b" style="margin-top:-2px"><use xlink:href="/Content/icons/icons.svg#icon-angle-down"></use></svg></a>
                    </div>
                </div>

                <div class="form_verify w70 mw100 borderRadius shadow-normal">
                    <h4 onclick="toggleActive(this,'-1', '', '', true)" data-group='accver'>Bank Connection</h4>
                    <div class="form_verify_i">
                        <asp:DropDownList ID="cboCountryBank" runat="server" CssClass="form-control select2-country" ClientIDMode="Static" Visible="false" onchange="setControls()"></asp:DropDownList>
                        <div id="bankUSA" runat="server">
                            <div class="form-group connectAcc">
                                <h5 class="db mt-0 mb-1">Connect your bank account (US only)</h5>
                                <small class="db mt-1 mb-4">You can use Plaid to easily connect your bank account (US only), otherwise please enter them manually below.</small>
                                <a href="javascript:void(0)" onclick="newPlaidAccount()" class="btn btn-default round"><svg class="icon-add-plus p-r mr-2 svg-14"><use xlink:href="/Content/icons/icons.svg#icon-add-plus"></use></svg><span>Connect Account</span></a>
                            </div>
                            <div class="form-group connectedAcc d-none">
                                <label class="db">Connected bank account</label>
                                <p class="text-success t-6"><svg class="icon-checkmark-round svg-20"><use xlink:href="/Content/icons/icons.svg#icon-checkmark-round"></use></svg> Successfully connected bank account.</p>
                            </div>
                            <hr class="mt-4 mb-4">
                        </div>

                        <div id="bankAll" >
                            <h5 class="db mt-0 mb-4">Enter your bank account information</h5>
                            <div class="form-group">
                                <label for="txtRouting">Routing Number:</label>
                                <asp:TextBox ID="txtRouting" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                            </div>
                            <div class="form-group">
                                <label for="txtAccount">Account Number:</label>
                                <asp:TextBox ID="txtAccount" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                            </div>
                            <div class="form-group">
                                <label for="cboAccountType">Account Type:</label>
                                <asp:DropDownList ID="cboAccountType" runat="server" CssClass="form-control" ClientIDMode="Static">
                                    <asp:ListItem Value="0" Text="Choose One" />
                                    <asp:ListItem Value="1" Text="Checking" />
                                    <asp:ListItem Value="2" Text="Saving" />
                                </asp:DropDownList>
                            </div>
                            <div class="form-group">
                                <label for="txtNotes">Additional Information:</label>
                                <asp:TextBox ID="txtNotes" runat="server" CssClass="form-control" placeholder='Notes for our compliance team' ClientIDMode="Static"></asp:TextBox>
                            </div>
                        </div>
                        
                        <a href="javascript:void(0)" id="bankNextBtn" onclick="accverNextStep(4)" class="btn btn-primary round fr cb btn-sm mb-4 mt-1">Continue <svg class="icon-angle-down r270 svg-22 p-b" style="margin-top:-2px"><use xlink:href="/Content/icons/icons.svg#icon-angle-down"></use></svg></a>
                    </div>
                </div>

                <div class="form_verify w70 mw100 borderRadius shadow-normal">
                    <h4 onclick="toggleActive(this,'-1', '', '', false)" data-group='accver'>Electronic Signature</h4>
                    <div class="form_verify_i">
                        <div class="form-group">
                            <label for="txtFullName">Full Name:</label>
                            <asp:TextBox ID="txtFullName" runat="server" CssClass="form-control" placeholder='First and Last Name' ClientIDMode="Static"></asp:TextBox>
                        </div>
                        <div class="form-group">
                            <label for="txtJobTitle">Job Title:</label>
                            <asp:TextBox ID="txtJobTitle" runat="server" CssClass="form-control" placeholder='' ClientIDMode="Static"></asp:TextBox>
                        </div>
                        <div class="form-group">
                            <div class="custom-checkbox">
                                <input type="checkbox" name="term" id="term" value="1" />
                                <label for="term" class="t-6">I confirm that all information submitted, to the best of my knowledge, is true, accurate and up-to-date.</label>
                            </div>
                        </div>
                    </div>
                </div>

                <asp:Button id="butSave" runat="server" Text="Submit" CssClass="btn btn-primary btn-lg btn-wide round btn-glow AlignCenter mt-5"  ClientIDMode="Static"/>

                <a href="/" class="muted AlignCenter mt-3">Cancel</a>

            </div> <!-- end kyc_form -->

            <div id="kyc_form_success" runat="server">
                <div class="w70 mw100 borderRadius shadow-normal dt AlignCenter p30">
                    <svg class="icon-checkmark-round svg-40 text-success mb-3"><use xlink:href="/Content/icons/icons.svg#icon-checkmark-round"></use></svg>
                    <h5>Verfication Submitted Successfully</h5>
                    <p>Our team will contact you if any additional information is needed.</p>
                    <br>
                    <a href="/" class="btn btn-primary round">Close</a>
                </div>
            </div>

        </ContentTemplate>
        <Triggers>
            <asp:AsyncPostBackTrigger ControlID="butSave"/>
        </Triggers>
        </asp:UpdatePanel>

    </div>

    <script>
        function removeDocument(id) {
            __doPostBack('removeDoc', id);
        }

        function preVerify(x) {
            let hVerify = document.getElementById("hVerify");
            let butSave = document.getElementById("butSave");
            hVerify.value = x;
            butSave.click();
        }

        function verify(flag) {
            loading ? loading.classList.add("visible") : void 0;
            var content = "";
            let ttl = "Phone";
            let icon = "phone-ver.svg";
            if (flag == "email") {
                ttl = "Email Addess";
                icon = "email-ver.svg";
            }
            postAjax('/api/Site/kycVerify', {id: <%=kyc.id%>, flag: flag}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                content = "<div class='s2fa_content text-center'><img src='/Content/icons/app/"+ icon +"' class='payBill-confirm-icon'><h2>"+ ttl +" Verification</h2><p>Please enter your verification code</p><input type='number' id='txtCode' name='txtCode' class='form-control AlignCenter border-round fancy' placeholder='Code...'/></div><div class='editModuleFooter widget'> <a href='javascript:void(0)' onclick='validate(\"" + flag + "\");' class='btn btn-primary'>Verify</a> <a href='javascript:void(0)' onclick='close2fa(false)' class='btn btn-danger'>Cancel</a> </div>";
                show2faPopup.setup({
                    content: content,
                    customclass: "editModule popIt text-center ",
                    width: 400
                });
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }
        function validate(flag) {
            var validate = flag;
            loading ? loading.classList.add("visible") : void 0;
            postAjax('/api/Site/kycValidate', {id: <%=kyc.id%>, flag: flag, code: document.getElementById("txtCode").value}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                if (validate == "phone") {
                    x0(".valbox_phone .verify_check").innerHTML = "<svg class='icon-checkmark-round text-success'><use xlink:href='/Content/icons/icons.svg#icon-checkmark-round'></use></svg><span>VERIFIED</span>";
                    highlightArea(true, x0(".phoneVerify"));
                } else if (validate == "email") {
                    x0(".valbox_email").innerHTML = "<svg class='icon-checkmark-round text-success'><use xlink:href='/Content/icons/icons.svg#icon-checkmark-round'></use></svg><span>VERIFIED</span>";
                    highlightArea(true, x0(".emailVerify"));
                }
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }

        function setControls() {
            let cboCountryBank = document.getElementById("cboCountryBank");
            let cboDoc = document.getElementById("cboDoc");

            if (cboDoc) {
                if (cboDoc.value == "") {
                    document.getElementById("docUpload").classList.add("d-none");
                } else {
                    document.getElementById("docUpload").classList.remove("d-none");
                }
            }
        }

        function accverNextStep(n) {
            head.ready(["jquery"], function () {
                let current = $(".form_verify.active");
                let next = $(".form_verify").eq(n-1) || "";
                if (next != "") {
                    current.removeClass("active");
                    next.addClass("active");
                }
            }); 
        }

        function assignDateFields() {
            var dateFields = document.querySelectorAll(".tinydatepicker-init");
            dateFields.forEach(function (field) {
                TinyDatePicker(field, { mode: 'dp-below' });
            });
        }

        function dropzones() {
            let cboDoc = document.getElementById("cboDoc");
            if (typeof myDropzone != "undefined") {
                myDropzone.destroy();
            }
            myDropzone = new Dropzone("#docUpload", {
                url: "/api/Site/kycUpload?action=upload&id=<%=kyc.id%>&doc=" + cboDoc.value,
                maxFilesize: 5,
                maxFiles: 3,
                acceptedFiles: "image/jpeg,image/png,image/gif",
                timeout: 120000,
                error: function (error) {
                    console.log(error)
                    if (error.accepted == false && error.previewElement) {
                        error.previewElement.remove();
                    }

                    document.getElementById("docUpload").classList.remove("dz-started");
                    var wasSuccess = false;
                    myDropzone.files.forEach(function (file) {
                        if (file.accepted) {
                            wasSuccess = true;
                            document.getElementById("docUpload").classList.add("dz-started");
                        }
                    });
                    if (!wasSuccess) {
                        popIt("message", "danger", 500, "Documents Upload", "There was a problem with your uploaded document(s). Please upload only jpg/png/gif, up to 3 images, and not exceeding 5MB.");
                    }
                },
                success: function (data) {
                    console.log(data)
                }
            });
        }

        function getStates() {
            let cboCountry = x0(".cboCountry");
            if (cboCountry.value != "") {
                executePost({
                    send: [{ action: "kycCountryStates" }],
                    data: "code=" + cboCountry.value,
                    success: [{ "renderStates": "data" }]
                });
            }
        }

        function renderStates(data) {
            let states = data || "";
            let cboState = document.getElementById("cboState");
            cboState.innerHTML = "";

            if (states != "") {
                if (typeof states.ID != "undefined") {
                    var opt = document.createElement('option');
                    opt.value = states.ID;
                    opt.innerHTML = states.Value;
                    cboState.appendChild(opt);
                    cboState.setAttribute("disabled", "disabled");
                } else {
                    var opt = document.createElement('option');
                    opt.value = "";
                    opt.innerHTML = "Choose a state";
                    cboState.appendChild(opt);
                    cboState.removeAttribute("disabled");
                    for (var i = 0; i < states.length; i++) {
                        if (states[i].Value != "") {
                            var opt = document.createElement('option');
                            opt.value = states[i].ID;
                            opt.innerHTML = states[i].Value;
                            cboState.appendChild(opt);
                        }
                    }
                }
                
            }
        }

        function phoneCodeInsert(x) {
            let code = x.options[x.selectedIndex].getAttribute("data-code");
            let txtPhone = document.getElementById("txtPhone");

            if (code != "" && code != null) {
                document.querySelector(".phoneVerify").classList.add("csel");
                txtPhone.value = "+" + code;
                //$(':focus').blur();
                $(".select2-phonecode").select2("close");
                txtPhone.focus();
                
            } else {
                document.querySelector(".phoneVerify").classList.remove("csel");
                txtPhone.value = "";
            }
        }

        function newPlaidAccount() {
            var handler = Plaid.create({
                clientName: 'Plaid Quickstart',
                env: '<%= GlobalStaffing.PlaidTokenController.PLAID_ENV %>',
              key: '<%= GlobalStaffing.PlaidTokenController.PLAID_PUBLIC_KEY %>',
              product: ['auth'],
              onLoad: function () {
                  // Optional, called when Link loads
              },
                onSuccess: function (public_token, metadata) {
                    bankAddFinalize(public_token, metadata);
                  //popIt("form", "single", 500, "Bank name", {
                  //    text: "Enter name for selected bank",
                  //    input: [{ id: "bankAddName", value: metadata["institution"].name, class: "form-control fancy AlignCenter", style: "width:100%;" }],
                  //    footlink: [{ name: "OK", onclick: "bankAddFinalize(\"" + public_token + "\", " + chainFunctionCall + ")" }, { name: "Cancel", onclick: "overlayBoxClose()", class: "btn btn-danger" }],
                  //    toggle: [{ id: "createAcc", class: "AlignCenter", label: "Create a New Account", checked: false, runAfter: "bridgeNewAccount()" }],
                  //    passObject: metadata
                  //});
              },
                onExit: function (err, metadata) {
                    if (err != null && err != "") {
                        loading ? loading.classList.remove("visible") : void 0;
                        popIt("message", "danger", 350, "Plaid Error", "Plaid could not be added. Please try again or contact our support team.");
                    }
              },
              onEvent: function (eventName, metadata) {
              }
          })
            handler.open();
        }

        function bankAddFinalize(token, metadata) {
            loading ? loading.classList.add("visible") : void 0;
            $.post(window.location.protocol + "//" + window.location.host + '/api/PlaidToken/RetrieveToken', {
                public_token: token,
                institution_id: metadata["institution"].institution_id,
                institution_name: metadata["institution"].name,
                accounts: metadata["accounts"],
                userID: <%= GlobalStaffing.SessionBasket.CurrentVisitor.User.ID %>,
                customerID: <%=GlobalStaffing.SessionBasket.CurrentVisitor.ActiveCustomer.ID %>,
                name: "Primary Bank"
            }).done(function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                document.querySelector(".connectAcc").classList.add("d-none");
                document.querySelector(".connectedAcc").classList.remove("d-none");
            });
         }

        head.load({ tinypicker: "/Scripts/tiny-date-picker.min.js" }, { tinypickercss: "/Scripts/tiny-date-picker.min.css" }, function () {
            assignDateFields();
        });  

        head.load({ dz: "/Scripts/dropzone/dropzone.min.js" }, function () {
            head.load({ dzcss: "/Scripts/dropzone/dropzone.min.css" });
            dropzones();
        });    

        head.ready(["jquery"], function () {
            $(document).ready(function () {
                setControls();
                loadSelect2();
            });
        });

        var prm = Sys.WebForms.PageRequestManager.getInstance();
        prm.add_endRequest(EndRequest);

        function EndRequest(sender, args) {
            let hVerify = document.getElementById("hVerify") || "";
            let hVerifyV = "";
            if (hVerify) {
                hVerifyV = hVerify.value;
                hVerify.value = "";
                if (hVerifyV == "phone" || hVerifyV == "email") {
                    verify(hVerifyV);
                }
            }
 
            setControls();
            loadSelect2();
        }

        function loadSelect2() {
            head.load({ select2: "/Scripts/select2/select2.min.js" }, { select2css: "/Scripts/select2/select2.min.css" }, function () {
                $(".select2-country").select2({
                    theme: 'bootstrap4',
                    templateResult: function (item) {
                        return format(item, false);
                    }
                });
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
                countryUrl = "/Content/icons/";
                stateUrl = "/Content/icons/";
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

    </script>
</asp:Content>
