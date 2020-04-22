<%@ Page Title="Account Verification" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="accountVerification.aspx.vb" Inherits="GlobalStaffing.accountVerification" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="accver_top">
        <a id="gsLogo" runat="server" href="/" class="gs-logo-login db fl cl"><img src="/gs-logo-black.png" /></a>
        <a href="/" class="accver_close fr cr btn btn-primary wire black btn-xxs"><svg class="icon-cross-mark"><use xlink:href="/Content/icons/icons.svg#icon-cross-mark"></use></svg>Close</a>
    </div>
    <div class="accver_tabs text-center">
        <h2><%: Title %></h2>
        <div class="switch_tabs buttons AlignCenter">
            <a class="switch_tab <%=IIf(screenMode = eScreenMode.personal, "active", "") %>" data-id="personal"  id="lnkKYCp" href="/Verify/Personal">Personal Verification</a>
            <a class="switch_tab <%=IIf(screenMode = eScreenMode.business, "active", "") %>" data-id="personal"  id="lnkKYCb" href="/Verify/Business">Business Verification</a>
        </div>
    </div>

        <div class="container page_main clearfix">
            <asp:UpdatePanel ID="updUsers" runat="server">
            <ContentTemplate>

                <div id="divCustomer" runat="server" class="w100">

                    <div class="form_verify w70 mw100 borderRadius shadow-normal active">
                        <h4 id="lblTitle1" runat="server" onclick="toggleActive(this,'-1')" data-group='accver'>Personal Information</h4>

                        <div class="form_verify_i">
                            <div class="form-group">
                                <label for="txtFirst">First name:</label>
                                <asp:TextBox ID="txtFirst" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                            </div>
                            <div class="form-group">
                                <label for="txtLast">Last name:</label>
                                <asp:TextBox ID="txtLast" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                            </div>
                            <div class="form-group">
                                <label for="txtDOB">Date of Birth:</label>
                                <asp:TextBox ID="txtDOB" runat="server" CssClass="tinydatepicker-init form-control" placeholder="MM/DD/YYYY" autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                            </div>
                            <div class="form-group">
                                <label for="txtSSN">SSN:</label>
                                <asp:TextBox ID="txtSSN" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                            </div>
                            <div class="form-group">
                                <label for="txtPhone">Phone Number:</label>
                                <div class="input-group mb-3 accver_verify">
                                    <asp:TextBox ID="txtPhone" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                    <div class="input-group-append">
                                        <a href='' class='verify_check'>
                                            <svg class="icon-exclamation-triangle text-danger"><use xlink:href="/Content/icons/icons.svg#icon-exclamation-triangle"></use></svg>
                                            <span>NOT VERIFIED</span>
                                        </a>
                                        <a class="btn btn-default btn-icon verify_trig" href="javascript:void(0)" onclick="verify('phone')"><span>Verify</span></a>
                                    </div>
                                </div>
                            </div>
                            <div class="form-group">
                                <label for="txtPhone">Email Address:</label>
                                <div class="input-group mb-3 accver_verify">
                                    <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                    <div class="input-group-append">
                                        <a href='' class='verify_check'>
                                            <svg class="icon-exclamation-triangle text-danger"><use xlink:href="/Content/icons/icons.svg#icon-exclamation-triangle"></use></svg>
                                            <span>NOT VERIFIED</span>
                                        </a>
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
                                    Directly or indirectly owns more than 25% of the Applicant or has effective control over the Applicant
                                    <label for="txtOwner">First and Last Name:</label>
                                    <asp:TextBox ID="txtOwner" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                </div>
                            </div>

                            <h5 id="lblTitle4" runat="server">Address</h5>

                            <div class="form-group">
                                <label for="txtCountry">Country:</label>
                                <asp:DropDownList ID="cboCountry" runat="server" CssClass="form-control" ClientIDMode="Static" AutoPostBack="True"></asp:DropDownList>
                            </div>
                            <div class="form-group">
                                <label for="txtAddress1">Address 1:</label>
                                <asp:TextBox ID="txtAddress1" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                            </div>
                            <div class="form-group">
                                <label for="txtAddress2">Address 2:</label>
                                <asp:TextBox ID="txtAddress2" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                            </div>
                            <div class="form-group">
                                <label for="txtCity">City:</label>
                                <asp:TextBox ID="txtCity" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                            </div>
                            <div class="form-group">
                                <label for="cboState">State:</label>
                                <asp:DropDownList ID="cboState" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:DropDownList>
                                <asp:TextBox ID="txtState" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                            </div>
                            <div class="form-group">
                                <label for="txtPostalCode">Postal Code:</label>
                                <asp:TextBox ID="txtPostalCode" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                            </div>
                        </div>                                    
                    </div>
                </div>

                <div class="form_verify w70 mw100 borderRadius shadow-normal">
                    <h4 onclick="toggleActive(this,'-1')" data-group='accver'>Verify your identity</h4>
                    <div class="form_verify_i">
                        <div class="form-group">
                            <label>Select the type of document you would like to upload</label>
                            <asp:DropDownList ID="cboDoc" runat="server" CssClass="form-control" ClientIDMode="Static">
                            </asp:DropDownList>
                        </div>
                        <div class="form-group">
                            <div id="docUpload" class="file-dz">
                                <div class="dz-message needsclick">
                                    <button type="button" class="dz-button">Drop files here or click to upload.</button><br>
                                    <span class="note needsclick">You can drop multiple files if you wish to upload more than one image.</span>
                                </div>
                            </div>
                            <br>
                                <input type="file" id="iFile" name="iFile" class="form-control-file documentFile" runat="server" multiple />
                            <small class="db mt-2">You can select multiple files if you wish to upload more than one image.</small>
                        </div>
                        <asp:Button id="butDoc" runat="server" Text="Upload" CssClass="btn btn-primary btn-wide btn-glow"  ClientIDMode="Static"/>
                        <asp:PlaceHolder ID="phDoc" runat="server" ClientIDMode="Static"></asp:PlaceHolder>
                    </div>
                </div>

                <div class="form_verify w70 mw100 borderRadius shadow-normal">
                    <h4 onclick="toggleActive(this,'-1')" data-group='accver'>Bank Connection</h4>
                    <div class="form_verify_i">
                        <asp:DropDownList ID="cboCountryBank" runat="server" CssClass="form-control mb-4" ClientIDMode="Static" onchange="setControls()"></asp:DropDownList>

                        <div id="bankUSA" class="d-none">
                            <a href="" class="btn btn-primary round btn-wide"><svg class="icon-add-plus p-r mr-2 mt--1 svg-17"><use xlink:href="/Content/icons/icons.svg#icon-add-plus"></use></svg><span>Connect Account</span></a>
                        </div>

                        <div id="bankAll" class="d-none">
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
                    </div>
                </div>

                <div class="form_verify w70 mw100 borderRadius shadow-normal">
                    <h4 onclick="toggleActive(this,'-1')" data-group='accver'>Electronic Signature</h4>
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

            </ContentTemplate>
            <Triggers>
                <asp:PostBackTrigger ControlID="butDoc" />
                <asp:AsyncPostBackTrigger ControlID="butSave"/>
            </Triggers>
            </asp:UpdatePanel>

        </div>

    <script>
        function removeDocument(id) {
            __doPostBack('removeDoc', id);
        }

        function setControls() {
            let cboCountryBank = document.getElementById("cboCountryBank");

            if (cboCountryBank) {
                let bankUSA = document.getElementById("bankUSA");
                let bankAll = document.getElementById("bankAll");
                if (cboCountryBank.value == "US" && cboCountryBank.value != "") {
                    bankUSA.classList.remove("d-none");
                    bankAll.classList.add("d-none");
                } else if(cboCountryBank.value != "US" && cboCountryBank.value != "") {
                    bankAll.classList.remove("d-none");
                    bankUSA.classList.add("d-none");
                }
            }
        }

        function assignDateFields() {
            var dateFields = document.querySelectorAll(".tinydatepicker-init");
            dateFields.forEach(function (field) {
                TinyDatePicker(field, { mode: 'dp-below' });
            });
        }

        function dropzones() {
            var myDropzone = new Dropzone("#docUpload", { url: "/Verify/Personal" });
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

            });
        });

    </script>
</asp:Content>
