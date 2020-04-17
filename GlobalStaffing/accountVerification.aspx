<%@ Page Title="Account Verification" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="accountVerification.aspx.vb" Inherits="GlobalStaffing.accountVerification" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

        <div class="page_top_wTabs">
            <div class="container">
                <div class="content_title wMod">
                    <h2><%: Title %></h2>
                </div>
                <div class="switch_tabs">
                    <a class="switch_tab" data-id="personal"  id="lnkKYCp" runat="server" href="/Verify/Personal">Personal Verification</a>
                    <a class="switch_tab" data-id="personal"  id="lnkKYCb" runat="server" href="/Verify/Business">Business Verification</a>
                </div>
            </div>
        </div>

        <div class="container page_main clearfix">
            <div class="switch_tabs_component">
                <div class="switch_tabs_content">
                    <div id="personal" class="switch_tab_box">
                        <asp:UpdatePanel ID="updUsers" runat="server">
                        <ContentTemplate>

                            <div id="divCustomer" runat="server" class="w100">

                                <div class="form_regular fl cl w48 mw100 mcb borderRadius shadow-normal">
                                    <h4 class="mb-5" id="lblTitle1" runat="server">Personal Information</h4>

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
                                        <asp:TextBox ID="txtPhone" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                        <label for="txtPhone">NOT VERIFIED:</label>
                                    </div>
                                    <div class="form-group">
                                        <label for="txtPhone">Email Address:</label>
                                        <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                        <label for="txtEmail">NOT VERIFIED:</label>
                                    </div>

                                    <h4 class="mb-5" id="lblTitle2" runat="server">Business Details</h4>
                                    <div id="divBusiness" runat="server">
                                        <div class="form-group" >
                                            <label for="txtLegalName">Legal Name:</label>
                                            <asp:TextBox ID="txtLegalName" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                        </div>
                                        <div class="form-group">
                                            <label for="txtCountry">Company Type:</label>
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
                                            <label for="txtBusinessDate">Is your institution publicly owned?</label>
                                            <asp:DropDownList ID="cboPublicBusiness" runat="server" CssClass="form-control" ClientIDMode="Static">
                                                <asp:ListItem Value="0" Text="Choose One" />
                                                <asp:ListItem Value="1" Text="No" />
                                                <asp:ListItem Value="2" Text="Yes" />
                                            </asp:DropDownList>
                                        </div>

                                        <h4 class="mb-5" id="lblTitle3" runat="server">Beneficial Owners</h4>
                                        <div class="form-group">
                                            Directly or indirectly owns more than 25% of the Applicant or has effective control over the Applicant
                                            <label for="txtOwner">First and Last Name:</label>
                                            <asp:TextBox ID="txtOwner" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:TextBox>
                                        </div>
                                    </div>

                                    

                                    <h4 class="mb-5" id="lblTitle4" runat="server">Address</h4>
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

                            <div class="form_regular fl cl w48 mw100 mcb borderRadius shadow-normal">
                                <h4 class="mb-5">Verify your identity</h4>
                                Select the type of document you would like to upload

                                <asp:DropDownList ID="cboDoc" runat="server" CssClass="form-control" ClientIDMode="Static">
                                </asp:DropDownList>
                                <input type="file" id="iFile" name="iFile" runat="server" />
                                <asp:Button id="butDoc" runat="server" Text="Upload" CssClass="btn btn-primary btn-wide btn-glow fl cl"  ClientIDMode="Static"/>
                                <asp:PlaceHolder ID="phDoc" runat="server" ClientIDMode="Static"></asp:PlaceHolder>
                            </div>

                            <div class="form_regular fl cl w48 mw100 mcb borderRadius shadow-normal">
                                <h4 class="mb-5">Bank Connection</h4>

                                <asp:DropDownList ID="cboCountryBank" runat="server" CssClass="form-control" ClientIDMode="Static"></asp:DropDownList>

                                <div id="bankUSA">
                                    <a href="">Connect Account</a>
                                    or
                                </div>
                                <div id="bankAll">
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

                            <div class="form_regular fl cl w48 mw100 mcb borderRadius shadow-normal">
                                <h4 class="mb-5">Electronic Signature</h4>

                                <div class="form-group">
                                    <label for="txtFullName">Full Name:</label>
                                    <asp:TextBox ID="txtFullName" runat="server" CssClass="form-control" placeholder='First and Last Name' ClientIDMode="Static"></asp:TextBox>
                                </div>
                                <div class="form-group">
                                    <label for="txtJobTitle">Job Title:</label>
                                    <asp:TextBox ID="txtJobTitle" runat="server" CssClass="form-control" placeholder='' ClientIDMode="Static"></asp:TextBox>
                                </div>
                                <div class="form-group">
                                    I confirm that all information submitted, to the best of my knowledge, is true, accurate and up-to-date.
                                    <br />
                                    <input type="checkbox" value="1" /> I agree
                                </div>
                            </div>

                            <asp:Button id="butSave" runat="server" Text="Save" CssClass="btn btn-primary btn-wide btn-glow fl cl"  ClientIDMode="Static"/>

                        </ContentTemplate>
                        <Triggers>
                            <asp:PostBackTrigger ControlID="butDoc" />
                            <asp:AsyncPostBackTrigger ControlID="butSave"/>
                        </Triggers>
                        </asp:UpdatePanel>

                    </div>
                </div>
            </div>
        </div>

    <script>
        function removeDocument(id) {
            __doPostBack('removeDoc', id);
        }

        function assignDateFields() {
            var dateFields = document.querySelectorAll(".tinydatepicker-init");
            dateFields.forEach(function (field) {
                TinyDatePicker(field, { mode: 'dp-below' });
            });
        }

        head.load({ tinypicker: "/Scripts/tiny-date-picker.min.js" }, { tinypickercss: "/Scripts/tiny-date-picker.min.css" }, function () {
            assignDateFields();

        });    
    </script>
</asp:Content>
