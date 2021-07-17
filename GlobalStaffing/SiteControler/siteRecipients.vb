Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization

Public Class siteRecipients

    Shared Function GetHtmlContent(Id As String, R As DataRow, categoryHTML As StringBuilder, venderHTML As StringBuilder) As StringBuilder
        Dim html As New StringBuilder
        If Id = "sw_company" Then
            html.Append("<div id='" & Id & "' class='row switch_tab_box active'>")
            html.Append("<div class='col-lg-6 col-sm-12'>")
            If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
                html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & ":</label><div class='col-sm-9'><select id='cboType' onChange='getQBLookup(this)' name='cboType' class='form-control'><option value='1' " & If(R("type").ToString = "1", " selected ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Private") & "</option><option value='2' " & If(R("type").ToString = "2", " selected ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Public") & "</option><option value='3' " & If(R("type").ToString = "3", " selected ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Internal") & "</option></select></div></div>")
            Else
                html.Append("<input type='hidden' id='cboType' name='cboType' value='1'/>")
            End If
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Name") & ":</label><div class='col-sm-9'><input type='text' id='txtName' name='txtName' class='form-control' value='" & R("name").ToString & "'/></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Email") & ":</label><div class='col-sm-9'><input type='text' id='txtEmail' name='txtEmail' class='form-control' value='" & R("emailAddress").ToString & "'/></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label twoline'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Company") & " /<br>Full Name:</label><div class='col-sm-9'><input type='text' id='txtCompany' name='txtCompany' class='form-control' value='" & R("company").ToString & "'/></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Phone") & ":</label><div class='col-sm-9'><input type='text' id='txtPhone' name='txtPhone' class='form-control' value='" & R("phone").ToString & "'/></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "EIN") & ":</label><div class='col-sm-9'><input type='text' id='txtEIN' name='txtEIN' class='form-control' value='" & R("ein").ToString & "'/></div></div>")

            html.Append("</div>") 'end first col
            html.Append("<div class='col-lg-6 col-sm-12'>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Country") & ":</label><div class='col-sm-9'><select id='cboCountry' name='cboCountry' class='form-control select2-country cboCountry' onchange='getStates()'>")
            html.Append("<option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose one") & "</Option>")
            Dim DS As DataSet = SessionBasket.Countries
            Dim selectedCountry As DataRow = Nothing
            For Each cR As DataRow In DS.Tables(0).Rows
                If cR("countryCode").ToString = R("country").ToString Then
                    selectedCountry = cR
                End If
                html.Append("<option value='" & cR("countryCode") & "'" & If(cR("countryCode").ToString = R("country").ToString, " selected", "") & ">" & cR("CountryName") & "</Option>")
            Next
            html.Append("</select></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Address 1") & ":</label><div class='col-sm-9'><input type='text' id='txtAddress1' name='txtAddress1' class='form-control' AutoCompleteType='HomeStreetAddress' value='" & R("address1").ToString & "'/></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Address 2") & ":</label><div class='col-sm-9'><input type='text' id='txtAddress2' name='txtAddress2' class='form-control' value='" & R("address2").ToString & "'/></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "City") & ":</label><div class='col-sm-9'><input type='text' id='txtCity' name='txtCity' class='form-control' AutoCompleteType='HomeCity' value='" & R("city").ToString & "'/></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "State") & ":</label><div class='col-sm-9'><select id='cboState' name='cboState' class='form-control'>")
            If selectedCountry IsNot Nothing Then
                For Each cR As DataRow In selectedCountry.GetChildRows("States")
                    html.Append("<option value='" & cR("abbr").ToString.Replace("XX", "") & "'" & If(cR("abbr") = R("state").ToString, " selected", "") & ">" & If(cR("state").ToString = "", cR("abbr").ToString, cR("state").ToString.Replace("XX", "None")) & "</Option>")
                Next
            Else
                html.Append("<option value='' selected>" & LabelMgr.GetText(LabelMgr.eType.Label, "None") & "</Option>")
            End If
            html.Append("</select></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Zip") & ":</label><div class='col-sm-9'><input type='text' id='txtZip' name='txtZip' class='form-control' AutoCompleteType='HomeZipCode' value='" & R("zip").ToString & "'/></div></div>")
            html.Append("</div>") 'end second col
            html.Append("</div>") 'end row switch_tab_box
        ElseIf Id = "sw_quickbooks" Then
            Dim triggerHTML As New StringBuilder
            triggerHTML.Append("<option value=''>-" & LabelMgr.GetText(LabelMgr.eType.Label, "none") & "-</option>")
            For Each row In SessionBasket.AgreementTriggers.Rows
                triggerHTML.Append("<option value='" & row("id") & "' " & If(R("triggerID").ToString = row("id").ToString, " selected ", "") & ">" & row("name") & "</option>")
            Next

            Dim catHTML As New StringBuilder
            catHTML.Append("<option value=''>-" & LabelMgr.GetText(LabelMgr.eType.Label, "none") & "-</option>")
            For Each row In SessionBasket.AddressCategories.Select("typeID=1", "name")
                catHTML.Append("<option value='" & row("id") & "' " & If(R("categoryID").ToString = row("id").ToString, " selected ", "") & ">" & row("name") & "</option>")
            Next

            html.Append("<div id='" & Id & "' class='row switch_tab_box'>")
            html.Append("<div class='col-lg-6 col-sm-12'>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Category") & ":</label><div class='col-sm-8'><select id='cboCategory' name='cboCategory' class='form-control' onChange='checkNewCat(this)'>" & catHTML.ToString & "</select></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Agreement") & ":</label><div class='col-sm-8'><select id='cboTrigger' name='cboTrigger' class='form-control'" & If(SessionBasket.CurrentVisitor?.ActiveCustomer?.OutgoingAgreements = False, "disabled='disabled'", "") & " >" & triggerHTML.ToString & "</select></div></div>")
            html.Append("</div>") 'end col
            html.Append("<div class='col-lg-6 col-sm-12'>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "QBO Vendor") & ":</label><div class='col-sm-8'><select id='cboVendorQBO' name='cboVendorQBO' class='form-control' onChange='checkNewVendor(this,""" & Left(R("name").ToString, 16) & """)'>" & venderHTML.ToString & "</select></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "QBO Category") & ":</label><div class='col-sm-8'><select id='cboCategoryQBO' name='cboCategoryQBO' class='form-control' onChange='checkNewCat(this)'>" & categoryHTML.ToString & "</select></div></div>")
            html.Append("</div>") 'end col
            html.Append("</div>") 'end switch_tab_box
        ElseIf Id = "sw_bank" Then
            html.Append("<div id='" & Id & "' class='row switch_tab_box'>")
            html.Append("<div class='col-lg-6 col-sm-12'>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Wire Type") & ":</label><div class='col-sm-8'><select id='cboBankCompanyType' name='cboBankCompanyType' class='form-control'>")
            html.Append("<option value='0'" & If(Val(R("bankCompanyType").ToString) = 0, " selected", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Individual") & "</Option>")
            html.Append("<option value='1'" & If(Val(R("bankCompanyType").ToString) = 1, " selected", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Corporate") & "</Option>")
            html.Append("</select></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Account Type") & ":</label><div class='col-sm-8'><select id='cboBankAccountType' name='cboBankAccountType' class='form-control'>")
            html.Append("<option value='0'" & If(Val(R("bankAccountType").ToString) = 0, " selected", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Checking") & "</Option>")
            html.Append("<option value='1'" & If(Val(R("bankAccountType").ToString) = 1, " selected", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Saving") & "</Option>")
            html.Append("</select></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Currency") & ":</label><div class='col-sm-8'><select id='cboBankCurrency' name='cboBankCurrency' class='form-control'>")
            html.Append("<option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose One") & "</Option>")
            html.Append("<option value='EUR'" & If(R("bankCurrency").ToString = "EUR", " selected", "") & ">EUR</Option>")
            html.Append("<option value='USD'" & If(R("bankCurrency").ToString = "USD", " selected", "") & ">USD</Option>")
            html.Append("<option value='UAH'" & If(R("bankCurrency").ToString = "UAH", " selected", "") & ">UAH</Option>")
            html.Append("<option value='GBP'" & If(R("bankCurrency").ToString = "GBP", " selected", "") & ">GBP</Option>")
            html.Append("</select></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Country") & ":</label><div class='col-sm-8'><select id='cboBankCountry' name='cboBankCountry' class='form-control'>")
            html.Append(Join(SessionBasket.SendWyreCountries.Select(Function(x) "<option value='" & x.ID & "'" & If(R("bankCountry").ToString = x.ID, " selected", "") & ">" & x.Value & "</Option>").ToArray, " "))
            html.Append("</select></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "First Name") & ":</label><div class='col-sm-8'><input type='text' id='txtBankFirstName' name='txtBankFirstName' class='form-control' value='" & R("bankFirstName").ToString & "'/></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Last Name") & ":</label><div class='col-sm-8'><input type='text' id='txtBankLastName' name='txtBankLastName' class='form-control' value='" & R("bankLastName").ToString & "'/></div></div>")
            html.Append("</div>") 'end first col
            html.Append("<div class='col-lg-6 col-sm-12'>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Account #") & ":</label><div class='col-sm-8'><input type='text' id='txtBankAccountNum' name='txtBankAccountNum' class='form-control' value='" & R("bankAccountNum").ToString & "'/></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Routing #") & ":</label><div class='col-sm-8'><input type='text' id='txtBankRoutingNum' name='txtBankRoutingNum' class='form-control' value='" & R("bankRoutingNum").ToString & "'/></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Swift #") & ":</label><div class='col-sm-8'><input type='text' id='txtBankSwiftBic' name='txtBankSwiftBic' class='form-control' value='" & R("bankSwiftBic").ToString & "'/></div></div>")
            html.Append("</div>") 'end second col
            html.Append("</div>") 'end switch_tab_box
        End If
        Return html
    End Function

    Public Shared Function Edit(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim DT As DataTable = SessionBasket.Addresses
        Dim R As DataRow = Nothing
        If ReqParams("id") <> "-1" AndAlso ReqParams("id") <> "" Then
            R = DT.Select("id=" & ReqParams("id"))(0)
        ElseIf Val(ReqParams("clonefromid")) > 0 Then
            R = DT.Select("id=" & ReqParams("clonefromid"))(0)
        End If

        If R Is Nothing Then
            R = DT.NewRow
            R("type") = 1
        End If
        Dim html As New StringBuilder

        Dim venderHTML As New StringBuilder
        Dim categoryHTML As New StringBuilder
        Dim triggerHTML As New StringBuilder

        Try
            venderHTML.Append("<option value=''>-none-</option>")
            If SessionBasket.QBvendors(Val(R("type").ToString))?.Count > 0 Then
                For Each item As DataItem In SessionBasket.QBvendors(Val(R("type").ToString))
                    venderHTML.Append("<option value='" & item.ID & "' " & If(R("accountingVendor").ToString = item.ID, " selected ", "") & ">" & item.Value & "</option>")
                Next
            End If
            If SessionBasket.QBvendors(Val(R("type").ToString)) IsNot Nothing Then
                venderHTML.Append("<option value='-1'>-- " & LabelMgr.GetText(LabelMgr.eType.Label, "new record") & " --</option>")
            End If
        Catch ex As Exception
            venderHTML.Append("<option value='" & R("accountingVendor").ToString & "'>" & LabelMgr.GetText(LabelMgr.eType.Label, "ERROR RETRIEVING") & "</option>")
        End Try
        Try
            categoryHTML.Append("<option value=''>-" & LabelMgr.GetText(LabelMgr.eType.Label, "none") & "-</option>")
            If SessionBasket.QBcategories(Val(R("type").ToString))?.Count > 0 Then
                For Each item As DataItem In SessionBasket.QBcategories(Val(R("type").ToString))
                    categoryHTML.Append("<option value='" & item.ID & "' " & If(R("accountingCategory").ToString = item.ID, " selected ", "") & ">" & item.Value & "</option>")
                Next
                categoryHTML.Append("<option value='-1'>-- " & LabelMgr.GetText(LabelMgr.eType.Label, "new record") & " --</option>")
            End If
        Catch ex As Exception
            categoryHTML.Append("<option value='" & R("accountingCategory").ToString & "'>" & LabelMgr.GetText(LabelMgr.eType.Label, "ERROR RETRIEVING") & "</option>")
        End Try

        html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='switch_tabs'><a class='switch_tab active' data-id='sw_company'>Contact</a><a class='switch_tab' data-id='sw_bank'>Banking</a><a class='switch_tab' data-id='sw_quickbooks'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Accounting") & "</a></div>")
        html.Append("<div class='switch_tabs_component edit_recipient container'>")
        html.Append("<div class='switch_tabs_content'>")
        html.Append(GetHtmlContent("sw_company", R, categoryHTML, venderHTML))
        html.Append(GetHtmlContent("sw_quickbooks", R, categoryHTML, venderHTML))
        html.Append(GetHtmlContent("sw_bank", R, categoryHTML, venderHTML))

        html.Append("</div>") 'end switch_tabs_content
        html.Append("</div>") 'end switch_tabs_component
        html.Append("</div>") 'end gEditPopMainRow

        html.Append("<input type='hidden' id='hCategory' name='hCategory' value=''/>")
        html.Append("<input type='hidden' id='hVendor' name='hVendor' value=''/>")

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent("<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "</form>")
        Return res

    End Function

    Public Shared Function Save(Request As HttpRequestMessage, Delete As Boolean) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim Id As Integer = ReqParams("id"),
            TypeID As Integer = ReqParams("cboType"),
            Name As String = ReqParams("txtName"),
            Email As String = ReqParams("txtEmail"),
            EIN As String = ReqParams("txtEIN"),
            Company As String = ReqParams("txtCompany"),
            Country As String = ReqParams("cboCountry"),
            Address1 As String = ReqParams("txtAddress1"),
            Address2 As String = ReqParams("txtAddress2"),
            City As String = ReqParams("txtCity"),
            State As String = ReqParams("cboState"),
            Zip As String = ReqParams("txtZip"),
            Phone As String = ReqParams("txtPhone"),
            AccountingVendor As String = ReqParams("cboVendorQBO"),
            AccountingCategory As String = ReqParams("cboCategoryQBO"),
            CategoryID As String = ReqParams("cboCategory"),
            TriggerID As String = ReqParams("cboTrigger"),
            bankCompanyType As String = ReqParams("cboBankCompanyType"),
            bankAccountType As String = ReqParams("cboBankAccountType"),
            bankCurrency As String = ReqParams("cboBankCurrency"),
            bankCountry As String = ReqParams("cboBankCountry"),
            bankFirstName As String = ReqParams("txtBankFirstName"),
            bankLastName As String = ReqParams("txtBankLastName"),
            bankAccountNum As String = ReqParams("txtBankAccountNum"),
            bankRoutingNum As String = ReqParams("txtBankRoutingNum"),
            bankSwiftBic As String = ReqParams("txtBankSwiftBic")


        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = Id = -1
        Dim resetQB As Boolean = False

        If TypeID <> -1 AndAlso Not Delete Then
            If TypeID < 1 Then errors.Add(New DataItem With {.ID = "cboType", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "typeRquired")})
            If String.IsNullOrEmpty(Name) Then errors.Add(New DataItem With {.ID = "txtName", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "NameRequired")})
            If String.IsNullOrEmpty(Company) Then errors.Add(New DataItem With {.ID = "txtCompany", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "companyRequired")})
            If TypeID = "1" AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.OutgoingAgreements AndAlso String.IsNullOrEmpty(Email) Then
                errors.Add(New DataItem With {.ID = "txtEmail", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "emailRequired")})
            End If

            If bankAccountNum <> "" OrElse bankSwiftBic <> "" Then
                If TypeID <> 1 Then
                    errors.Add(New DataItem With {.ID = "cboBankCompanyType", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "privateWire")})
                Else
                    If String.IsNullOrEmpty(bankCompanyType) Then errors.Add(New DataItem With {.ID = "cboBankCompanyType", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "companyTypeRequired")})
                    If String.IsNullOrEmpty(bankAccountType) Then errors.Add(New DataItem With {.ID = "cboBankAccountType", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "accountTypeRequired")})
                    If String.IsNullOrEmpty(bankCurrency) Then errors.Add(New DataItem With {.ID = "cboBankCurrency", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "currencyRequired")})
                    If String.IsNullOrEmpty(bankFirstName) Then errors.Add(New DataItem With {.ID = "txtBankFirstName", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "firstRequired")})
                    If String.IsNullOrEmpty(bankLastName) Then errors.Add(New DataItem With {.ID = "txtBankLastName", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "lastRequired")})
                End If
            End If
        End If

        If errors.Count = 0 Then
            If AccountingVendor = "-1" Then
                Dim comp As String = ""
                Dim token As String = ""
                Dim proxyKey As String = ""
                Select Case TypeID
                    Case "1"
                        token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPrivate
                        comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate
                        proxyKey = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPrivate
                    Case "2"
                        token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPublic
                        comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic
                        proxyKey = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPublic
                End Select


                Dim client As New QbOnline.QbMain
                Dim qbClient As QbOnline.Client.Impl.QBOnlineClient = SessionBasket.GetQBclient(comp, token, proxyKey)

                Try
                    AccountingVendor = client.CreateVendor(qbClient, Left(ReqParams("hVendor"), 16), Company, Phone, Country, City, State, Zip, Address1, Address2)
                Catch ex As Exception
                    errors.Add(New DataItem With {.ID = "cboVendorQBO", .Value = "Vendor could not be saved - " & ex.ToString})
                End Try
                resetQB = True
            End If
        End If

        If errors.Count = 0 Then
            If AccountingCategory = "-1" Then
                Dim comp As String = ""
                Dim token As String = ""
                Dim proxyKey As String = ""
                Select Case TypeID
                    Case "1"
                        token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPrivate
                        comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate
                        proxyKey = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPrivate
                    Case "2"
                        token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPublic
                        comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic
                        proxyKey = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPublic
                End Select

                Dim client As New QbOnline.QbMain
                Dim qbClient As QbOnline.Client.Impl.QBOnlineClient = SessionBasket.GetQBclient(comp, token, proxyKey)

                Try
                    AccountingCategory = client.CreateCategory(qbClient, QbOnline.QbMain.eAccountType.Expense, ReqParams("hCategory"), QbOnline.QbMain.eAccountClassification.Expense, "OfficeGeneralAdministrativeExpenses")
                Catch ex As Exception
                    If ex.ToString.Contains("subscription period ended") Then
                        errors.Add(New DataItem With {.ID = "cboCategoryQBO", .Value = "Category could not be saved - Your Quickbooks billing subscription has expired, please renew it and try again"})
                    Else
                        errors.Add(New DataItem With {.ID = "cboCategoryQBO", .Value = "Category could not be saved - " & ex.ToString})
                    End If
                End Try
                resetQB = True
            End If
        End If

        If resetQB Then
            SessionBasket.ResetQbCache()
        End If

        If errors.Count = 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", Id))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@company", Company))
            params.Add(New SqlParameter("@address1", Address1))
            params.Add(New SqlParameter("@address2", Address2))
            params.Add(New SqlParameter("@city", City))
            params.Add(New SqlParameter("@state", State))
            params.Add(New SqlParameter("@zip", Zip))
            params.Add(New SqlParameter("@country", Country))
            params.Add(New SqlParameter("@name", Name))
            params.Add(New SqlParameter("@emailAddress", Email))
            params.Add(New SqlParameter("@ein", EIN))
            If Val(TriggerID) > 0 Then params.Add(New SqlParameter("@triggerID", TriggerID))
            params.Add(New SqlParameter("@phone", Phone))

            params.Add(New SqlParameter("@bankCompanyType", bankCompanyType))
            params.Add(New SqlParameter("@bankAccountType", bankAccountType))
            params.Add(New SqlParameter("@bankCurrency", bankCurrency))
            params.Add(New SqlParameter("@bankCountry", bankCountry))
            params.Add(New SqlParameter("@bankFirstName", bankFirstName))
            params.Add(New SqlParameter("@bankLastName", bankLastName))
            params.Add(New SqlParameter("@bankAccountNum", bankAccountNum))
            params.Add(New SqlParameter("@bankRoutingNum", bankRoutingNum))
            params.Add(New SqlParameter("@bankSwiftBic", bankSwiftBic))


            params.Add(New SqlParameter("@type", If(Delete, -1, TypeID)))
            params.Add(New SqlParameter("@accountingVendor", AccountingVendor))
            params.Add(New SqlParameter("@accountingCategory", AccountingCategory))
            If CategoryID <> "" Then params.Add(New SqlParameter("@categoryID", CategoryID))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))



            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
            Id = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.Addresses = Nothing

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            If Not Delete Then 'not delete
                DT = SessionBasket.Addresses
                Dim rows As DataRow() = DT.Select("id=" & Id)
                If rows.Count > 0 Then
                    res.Content = New StringContent(BuildGridRow(rows(0), True))
                End If
            End If

            Return res
        Else
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If

    End Function
    Public Shared Function BuildGridRow(R As DataRow, IncludeRow As Boolean) As String
        Dim typeName As String = ""
        If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
            Select Case R("type")
                Case 1 : typeName = "<td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Private") & "</td>"
                Case 2 : typeName = "<td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Public") & "</td>"
                Case 3 : typeName = "<td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Internal") & "</td>"
            End Select
        End If


        Dim vendor As String = ""
        Dim category As String = ""
        Dim qboExists As Boolean = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate <> "" OrElse SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic <> ""

        If qboExists Then

            Try
                vendor = SessionBasket.QBvendors(R("type")).FirstOrDefault(Function(x) x.ID = R("accountingVendor").ToString)?.Value
            Catch ex As Exception
                'do nothing.  profile page should've showed error already
            End Try
            Try
                category = SessionBasket.QBcategories(R("type")).FirstOrDefault(Function(x) x.ID = R("accountingCategory").ToString)?.Value
            Catch ex As Exception
                'do nothing.  profile page should've showed error already
            End Try

            If String.IsNullOrEmpty(vendor) AndAlso R("accountingVendor").ToString <> "" Then
                vendor = "- " & LabelMgr.GetText(LabelMgr.eType.Label, "missing") & " -"
            End If
            If String.IsNullOrEmpty(category) AndAlso R("accountingCategory").ToString <> "" Then
                category = "- " & LabelMgr.GetText(LabelMgr.eType.Label, "missing") & " -"
            End If
        End If

        Dim country As String = ""
        If R("country").ToString <> "" Then
            Dim rows As DataRow() = SessionBasket.Countries.Tables(0).Select("countrycode='" & R("country") & "'")
            If rows.Count > 0 Then
                country = rows(0)("countryName")
            Else
                country = LabelMgr.GetText(LabelMgr.eType.Label, "unknown")
            End If
        Else
            country = "--"
        End If

        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                " & typeName &
            "                <td>" & R("name").ToString & "</td>" &
            "                <td Class=""d-none d-lg-table-cell"">" & R("Company").ToString & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & country & "</td>" &
            "                <td Class=""multiline d-none d-lg-table-cell"">" &
                                R("address1").ToString & " " & R("address2").ToString & "<br/>" & R("city").ToString & If(R("address1").ToString <> "", ", ", "") & R("state").ToString & " " & R("zip").ToString & "<br/>" & R("phone").ToString &
            "                </td>" &
            If(qboExists, "                <td Class=""text-center d-none d-lg-table-cell"">" & vendor & "</td>", "") &
            If(qboExists, "                <td Class=""text-center d-none d-lg-table-cell"">" & category & "</td>", "") &
            "                <td Class=""action"">" &
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                        <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                        <a href=""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditRow(this, " & R("id") & ", 0,800)"" data-load='autocompleteActions'>Edit</a>
                                        <a href=""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditRow(this, -1 , " & R("id") & ", 800,'','Add Recipient')"" data-load='autocompleteActions'>Clone</a>" &
            If(Common.ConvertBoolean(R("locked")), "", "<a href=""javascript:void(0)"" class='gs_cm_item text-danger' data-name='" & R("name").ToString & "' onclick=""gridRowRemove(this, " & R("id") & ")"">Remove</a>") &
            "                       </div>" &
            "                    </div>" &
            "                </td>" &
            If(IncludeRow, "</tr>", "")

    End Function

    Public Shared Function GetQBLookup(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim output As New List(Of List(Of DataItem))

        output.Add(SessionBasket.QBvendors(ReqParams("type")))
        output.Add(SessionBasket.QBcategories(ReqParams("type")))

        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
        Return res
    End Function


End Class
