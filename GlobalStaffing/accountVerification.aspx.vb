Imports System.Data.SqlClient
Imports VaultClient

Public Class accountVerification
    Inherits PageBase

    Protected screenMode As eScreenMode
    Protected kyc As KYC = Nothing
    Protected phoneVerified As String
    Protected phoneVerifiedCls As String
    Protected emailVerified As String
    Protected emailVerifiedCls As String
    Protected ThemePath As String

    Protected Enum eScreenMode As Integer
        None = 0
        personal = 1
        business = 2
    End Enum

    Const VerifySuccess As String = "<span class='verify_check db'>
                                                <svg class='icon-checkmark-round text-success'><use xlink:href='/ui/public/content/icons/icons.svg#icon-checkmark-round'></use></svg>
                                                <span>VERIFIED</span>
                                            </span>"
    Const VerifyFail As String = "<span class='verify_check db'>
                                                <svg class='icon-exclamation-triangle text-danger'><use xlink:href='/ui/public/content/icons/icons.svg#icon-exclamation-triangle'></use></svg>
                                                <span class='mdn'>NOT VERIFIED</span>
                                            </span>"

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try

            Try
                screenMode = [Enum].Parse(GetType(eScreenMode), Page.RouteData.Values("type").ToString.ToLower)
            Catch
                Master.ShowError("Invalid request")
                kyc = New KYC
                updUsers.Visible = False
                Exit Sub
                screenMode = eScreenMode.None
            End Try
            ThemePath = "/ui/public/contentTheme/" & CType(Web.HttpContext.Current.Items("themes"), Theme).ID & "/"

            kyc_form.Visible = True
            kyc_form_success.Visible = False

            bankUSA.Visible = SessionBasket.Plaids.Tables("Plaid").Rows.Count = 0

            If Not Page.IsPostBack Then
                Dim DS As DataSet = SessionBasket.Countries
                cboCountry.Items.Add(New ListItem("Choose a country", ""))
                cboCountryBank.Items.Add(New ListItem("Choose a country", ""))
                cboPhoneCountry.Items.Add(New ListItem("Country", ""))
                For Each R As DataRow In DS.Tables(0).Rows
                    cboCountry.Items.Add(New ListItem(R("CountryName"), R("countryCode")))
                    cboCountryBank.Items.Add(New ListItem(R("CountryName"), R("countryCode")))

                    If R("countryPhoneCode").ToString <> "" Then
                        Dim countrybank As ListItem = New ListItem(R("CountryName"), "+" & R("countryPhoneCode"))
                        countrybank.Attributes.Add("data-code", R("countryCode"))
                        cboPhoneCountry.Items.Add(countrybank)
                        'cboPhoneCountry.Items.Add(New ListItem(R("CountryName"), "+" & R("countryPhoneCode")))
                    End If
                Next

                cboDoc.Items.Add(New ListItem("Choose a document type", ""))
                Select Case screenMode
                    Case eScreenMode.personal
                        cboDoc.Items.Add(New ListItem("Passport (face photo page)", "1"))
                        cboDoc.Items.Add(New ListItem("Driver's License  (front and back)", "2"))
                        cboDoc.Items.Add(New ListItem("Identity Card (front and back)", "3"))
                    Case eScreenMode.business
                        cboDoc.Items.Add(New ListItem("Company Identification", "4"))
                        cboDoc.Items.Add(New ListItem("Identification of Beneficial Owners", "5"))
                End Select
            End If

            Dim U As User = SessionBasket.CurrentVisitor.User
            Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

            Select Case screenMode
                Case eScreenMode.personal
                    lblTitle1.InnerText = "Personal Information"
                    lblTitle2.InnerText = ""
                    lblTitle2.Visible = False
                    lblTitle3.InnerText = ""
                    lblTitle3.Visible = False
                    lblTitle4.InnerText = ""
                    lblTitle4.Visible = False
                    divBusiness.Visible = False

                    If U.KYCid <> 0 Then
                        kyc = SessionBasket.KYC(U.KYCid)
                    Else
                        Dim Id As Long = CLng(U.ID.ToString & C.ID.ToString) * -1
                        kyc = SessionBasket.KYC(Id)
                        U.KYCid = Id
                        kyc.ID = Id
                        kyc.UserID = U.ID
                        SessionBasket.CurrentVisitor.IsDirty = True
                        SessionBasket.Visitor = SessionBasket.CurrentVisitor
                    End If
                Case eScreenMode.business
                    lblTitle2.Visible = True
                    lblTitle3.Visible = True
                    lblTitle4.Visible = True
                    lblTitle1.InnerText = "Business Information"
                    lblTitle2.InnerText = "Business Details"
                    lblTitle3.InnerText = "Beneficial Owners"
                    lblTitle4.InnerText = "Business Address"
                    txtFirst.ReadOnly = True
                    txtLast.ReadOnly = True
                    txtDOB.ReadOnly = True
                    txtSSN.ReadOnly = True
                    cboPhoneCountry.Enabled = False
                    txtPhone.ReadOnly = True
                    txtEmail.ReadOnly = True

                    If C.KYCid <> 0 Then
                        kyc = SessionBasket.KYC(C.KYCid)
                    Else
                        Dim Id As Long = CLng(C.ID.ToString & U.ID.ToString) * -1
                        kyc = SessionBasket.KYC(Id)
                        C.KYCid = Id
                        kyc.ID = Id
                        kyc.UserID = U.ID
                        kyc.CustomerID = C.ID
                        SessionBasket.CurrentVisitor.IsDirty = True
                        SessionBasket.Visitor = SessionBasket.CurrentVisitor
                    End If
            End Select

            If Page.IsPostBack Then
                If Request("__EVENTTARGET") = "removeDoc" Then
                    kyc.Documents.Remove(kyc.Documents.FirstOrDefault(Function(x) x.ID = Request("__EVENTARGUMENT")))
                End If
            Else
                txtFirst.Text = U.Fname
                txtLast.Text = U.Lname
                txtPhone.Text = U.Mobile
                cboPhoneCountry.SelectedValue = U.MobileCountryCode
                txtEmail.Text = U.Email

                If kyc.Dob > DateTime.MinValue Then txtDOB.Text = kyc.Dob.ToShortDateString
                If kyc.SsnID <> "" Then
                    txtSSN.Text = "**** " & kyc.SSN
                    txtSSN.ReadOnly = True
                End If
                txtLegalName.Text = kyc.LegalName
                cboCompanyType.SelectedValue = kyc.CompanyType
                txtTaxID.Text = kyc.TaxID
                txtWebsite.Text = kyc.Website
                If kyc.BusinessDate > DateTime.MinValue Then txtBusinessDate.Text = kyc.BusinessDate.ToShortDateString
                cboPublicBusiness.SelectedValue = kyc.PublicBusiness
                txtOwner.Text = Join(kyc.BeneficialOwners.ToArray, ",")
                cboCountry.SelectedValue = kyc.CountryCode
                If kyc.CountryCode <> "" Then
                    cboCountry_SelectedIndexChanged(cboCountry, EventArgs.Empty)
                End If
                txtAddress1.Text = kyc.Address1
                txtAddress2.Text = kyc.Address2
                txtCity.Text = kyc.City
                cboState.SelectedValue = kyc.State
                txtPostalCode.Text = kyc.PostalCode

                txtRouting.Text = kyc.BankRoutingNum
                txtAccount.Text = kyc.BankAccountNum
                txtNotes.Text = kyc.BankNotes
                txtFullName.Text = kyc.ElectronicSignature1
                txtJobTitle.Text = kyc.ElectronicSignature2
            End If

            phoneVerified = If(kyc.MobileVerified, VerifySuccess, VerifyFail)
            phoneVerifiedCls = If(kyc.MobileVerified, "is_verified", "not_verified")
            emailVerified = If(kyc.EmailVerified, VerifySuccess, VerifyFail)
            emailVerifiedCls = If(kyc.EmailVerified, "is_verified", "not_verified")

            RenderDocuments()

        Catch ex As Exception
            Master.PopError(False, "Error", ex.ToString)
        End Try
    End Sub

    Private Sub RenderDocuments()
        If kyc.Documents.Count > 0 Then
            phDoc.Controls.Clear()

            Dim html As New StringBuilder
            html.Append("<ul>")
            For Each Doc As KYCdoc In kyc.Documents
                html.Append("<li>
                        " & If(Doc.ID < 0, "<a href='javascript:void(removeDocument(" & Doc.ID & "))'>Remove</a>", "") & "
                        <span>" & Doc.typeID.ToString & "</span>
                    </li>")
            Next
            html.Append("</ul>")

            phDoc.Controls.Add(New LiteralControl(html.ToString))
        End If
    End Sub

    Private Sub butSave_Click(sender As Object, e As EventArgs) Handles butSave.Click
        Try
            Select Case screenMode
                Case eScreenMode.personal
                    If hVerify.Value = "" Then
                        If txtFirst.Text.Trim = "" Then
                            Master.ShowError("First Name is required")
                            Exit Sub
                        End If
                        If txtEmail.Text.Trim = "" Then
                            Master.ShowError("Email Address is required")
                            Exit Sub
                        End If
                    End If

                    If txtPhone.Text.Trim <> "" Then
                        txtPhone.Text = txtPhone.Text.Replace(" ", "").Replace("(", "").Replace(")", "").Replace("-", "")
                    End If

                    Dim params As New List(Of SqlParameter)
                    params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
                    params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                    params.Add(New SqlParameter("@id", SessionBasket.CurrentVisitor.User.ID))
                    params.Add(New SqlParameter("@username", SessionBasket.CurrentVisitor.User.Username))
                    params.Add(New SqlParameter("@fname", txtFirst.Text.Trim))
                    params.Add(New SqlParameter("@lname", txtLast.Text.Trim))
                    params.Add(New SqlParameter("@emailAddress", txtEmail.Text.Trim))
                    If txtEmail.Text <> SessionBasket.CurrentVisitor.User.Email Then
                        params.Add(New SqlParameter("@emailAddressVerified", 0))
                        kyc.EmailVerified = 0
                    End If
                    If cboPhoneCountry.SelectedValue <> "" Then params.Add(New SqlParameter("@phoneMobileCountryCode", cboPhoneCountry.SelectedValue))
                    params.Add(New SqlParameter("@phoneMobile", txtPhone.Text.Trim))
                    If txtPhone.Text <> SessionBasket.CurrentVisitor.User.Mobile Then
                        params.Add(New SqlParameter("@phoneMobileVerified", 0))
                        kyc.MobileVerified = 0
                    End If
                    params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                    params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))
                    DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

                    SessionBasket.CurrentVisitor.User.Fname = txtFirst.Text.Trim
                    SessionBasket.CurrentVisitor.User.Lname = txtLast.Text.Trim
                    SessionBasket.CurrentVisitor.User.Email = txtEmail.Text.Trim
                    SessionBasket.CurrentVisitor.User.Mobile = txtPhone.Text.Trim
                    SessionBasket.CurrentVisitor.IsDirty = True
                    SessionBasket.Visitor = SessionBasket.Visitor

                    kyc.Mobile = txtPhone.Text.Trim
                    kyc.EmailAddress = txtEmail.Text.Trim
                    kyc.FirstName = txtFirst.Text.Trim
                    kyc.LastName = txtLast.Text.Trim

            End Select

            DateTime.TryParse(txtDOB.Text, kyc.Dob)
            If txtSSN.Text <> "" AndAlso kyc.SsnID = "" AndAlso txtSSN.Text.Length > 8 Then
                Dim vault As New DataManager(Nothing) With {
              .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
              .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
              .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                Dim temp As IStorageKey = vault.AddString(txtSSN.Text)
                kyc.SsnID = temp.EncodedKey
                kyc.SSN = "**** " & Right(txtSSN.Text, 4)
                txtSSN.ReadOnly = True
            End If

            kyc.LegalName = txtLegalName.Text
            kyc.CompanyType = cboCompanyType.SelectedValue
            kyc.TaxID = txtTaxID.Text
            kyc.Website = txtWebsite.Text
            DateTime.TryParse(txtBusinessDate.Text, kyc.BusinessDate)
            kyc.PublicBusiness = cboPublicBusiness.SelectedValue
            kyc.BeneficialOwners = Split(txtOwner.Text, ",").ToList
            kyc.CountryCode = cboCountry.SelectedValue
            kyc.Address1 = txtAddress1.Text
            kyc.Address2 = txtAddress2.Text
            kyc.City = txtCity.Text
            kyc.State = cboState.SelectedValue
            kyc.PostalCode = txtPostalCode.Text

            kyc.BankRoutingNum = txtRouting.Text
            kyc.BankAccountNum = txtAccount.Text
            kyc.BankNotes = txtNotes.Text
            kyc.ElectronicSignature1 = txtFullName.Text
            kyc.ElectronicSignature2 = txtJobTitle.Text

            Dim oldID As Integer = kyc.ID

            kyc.Save(CN)

            If oldID < 0 Then
                SessionBasket.KYC(oldID) = Nothing
                SessionBasket.CurrentVisitor.User.KYCid = ID
                SessionBasket.CurrentVisitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.CurrentVisitor
            End If
            SessionBasket.KYC(kyc.ID) = kyc

            If hVerify.Value = "" Then
                kyc_form.Visible = False
                kyc_form_success.Visible = True
            End If
        Catch ex As Exception
            Master.PopError(False, "Error", ex.ToString)
        End Try
    End Sub


    Private Sub cboCountry_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboCountry.SelectedIndexChanged
        Try
            Dim DS As DataSet = SessionBasket.Countries
            Dim cR As DataRow = DS.Tables(0).Select("countryCode='" & cboCountry.SelectedValue & "'")(0)

            cboState.Items.Clear()
            cboState.Items.Add(New ListItem("Choose One", ""))
            For Each R As DataRow In cR.GetChildRows("States")
                cboState.Items.Add(New ListItem(R("State"), R("Abbr")))
            Next
        Catch ex As Exception
            Master.PopError(False, "Error", ex.ToString)
        End Try
    End Sub
End Class