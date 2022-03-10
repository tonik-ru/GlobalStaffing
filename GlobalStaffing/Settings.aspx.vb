Imports System.Data.SqlClient
Imports VaultClient

Public Class Settings
    Inherits PageBase

    Public Property HasPublicInvoice As Boolean
    Public Property CustomerID As Integer

    Public kycID As Integer = 0
    Protected phoneVerifiedCls As String
    Protected phoneVerified As String
    Protected emailVerifiedCls As String
    Protected emailVerified As String
    Protected CChtml As String

    Private VerifySuccess As String = "<span class='verify_check db'>
                                                <svg class='icon-checkmark-round text-success'><use xlink:href='/ui/public/content/icons/icons.svg#icon-checkmark-round'></use></svg>
                                                <span>" & LabelMgr.GetText(LabelMgr.eType.Label, "VERIFIED") & "</span>
                                            </span>"
    Private VerifyFail As String = "<span class='verify_check db'>
                                                <svg class='icon-exclamation-triangle text-danger'><use xlink:href='/ui/public/content/icons/icons.svg#icon-exclamation-triangle'></use></svg>
                                                <span class='mdn'>" & LabelMgr.GetText(LabelMgr.eType.Label, "NOT VERIFIED") & "</span>
                                            </span>"
    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If

            HasPublicInvoice = SessionBasket.CurrentVisitor?.ActiveCustomer?.HasPublicInvoice
            CustomerID = SessionBasket.CurrentVisitor?.ActiveCustomer?.ID

            Dim U As User = SessionBasket.CurrentVisitor.User

            kycID = U.KYCid
            If kycID = 0 Then
                Dim Id As Long = CLng(U.ID.ToString & CustomerID.ToString) * -1
                Dim KYC = New KYC
                KYC.ID = Id
                KYC.UserID = U.ID
                KYC.Save(CN)
                U.KYCid = KYC.ID
                SessionBasket.CurrentVisitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.CurrentVisitor
                kycID = KYC.ID
            Else
                SessionBasket.KYC(kycID) = Nothing
            End If


            If U.SuperUser OrElse SessionBasket.CurrentVisitor?.ActiveCustomer.MasterUserID = U.ID Then
                divCustomer.Visible = True
                cusFee.Visible = U.SuperUser
                divSettingsProfile.Visible = U.SuperUser
                divGatewayFees.Visible = U.SuperUser
                gatewayfee.Visible = U.SuperUser

                If U.SuperUser OrElse SessionBasket.CurrentVisitor?.ActiveCustomer.BusinessAccountType > 0 Then
                    Dim setting = SessionBasket.MerchantSettings(CustomerID)
                    If setting.ccID <> "" Then
                        CChtml = "
                            <label class='db t-6 fs90 form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Credit Card") & "</label>
                            <span class='db'><svg class='icon-card svg-18 me-1'><use xlink:href='/ui/public/content/icons/icons.svg#icon-card'></use></svg> ***** " & setting.ccLast4 & "</span>
                            <br>
                            <label class='db t-6 fs90 form-label'>Address</label>
                            <span class='db'>" & setting.FirstName & " " & setting.LastName & "</span>
                            <span class='db'>" & setting.Address1 & "</span>
                            " & If(setting.Address2 <> "", "<span class='db'>" & setting.Address1 & "</span>", "") & "
                            <span class='db'>" & setting.City & "</span>
                            <span class='db'>" & setting.State & "</span>"
                    Else
                        CChtml = "
                            <label class='db t-6 fs90 form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Credit Card") & "</label>
                            <label class='db t-6 fs90 form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Not Setup") & "</label>"
                    End If
                End If
            Else
                divCustomer.Visible = False
            End If

            If SessionBasket.CurrentVisitor.User?.SuperUser OrElse SessionBasket.CurrentVisitor.ActiveCustomer?.MasterUserID = SessionBasket.CurrentVisitor.User.ID Then
                divAdminNotify.Visible = True
            Else
                divAdminNotify.Visible = False
            End If

            If Page.IsPostBack = False Then
                txtQuestion1.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "pAnswer"))
                txtQuestion2.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "pAnswer"))
                txtQuestion3.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "pAnswer"))
                txtCompanyPublic.Attributes.Add("data-tooltip", "qbInfo")
                txtCompanyPrivate.Attributes.Add("data-tooltip", "qbInfo")
                cboProxyPrivate.Attributes.Add("placeholder", "Proxy")
                cboProxyPublic.Attributes.Add("placeholder", "Proxy")
                txtMaxEthGasPrice.Attributes.Add("placeholder", "none")
                txtMaxEthGasPrice.Attributes.Add("data-tooltip", "maxETHPriceInfo")

                cboHistory.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Keep All History"), 0))
                cboHistory.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "1 Week"), 7))
                cboHistory.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "1 Month"), 30))
                cboHistory.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "3 Months"), 90))
                cboHistory.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "6 Months"), 180))
                cboHistory.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "1 Year"), 365))

                cboStatus.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Active"), 1))
                cboStatus.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Locked"), 2))
                cboStatus.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "View Only"), 3))

                cboLanguage.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "English"), "en"))

                For Each value In [Enum].GetValues(GetType(GlobalStaffing.eMerchantFeeRule))
                    cboGatewayFee.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, [Enum].GetName(GetType(GlobalStaffing.eMerchantFeeRule), value)), value))
                    cboGatewayRefunds.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, [Enum].GetName(GetType(GlobalStaffing.eMerchantFeeRule), value)), value))
                    cboGatewayChargeback.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, [Enum].GetName(GetType(GlobalStaffing.eMerchantFeeRule), value)), value))
                Next

                BuildCustomer()

            Else
                Select Case hAction.Value
                    Case "customer"
                        SaveCustomer()
                    Case "qbURL"
                        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", C.ID))

                        If hActionValue.Value = 1 AndAlso txtCompanyPublic.Text.Replace(" ", "") <> "" Then
                            Dim X As New QbOnline.QbMain
                            Dim URL As String = X.GetLoginLinkUri(txtCompanyPublic.Text.Replace(" ", ""), "")
                            hRedirect.Value = URL

                            params.Add(New SqlParameter("@accountingCompanyPublic", txtCompanyPublic.Text.Replace(" ", "")))
                            params.Add(New SqlParameter("@accountingProxyPublicID", cboProxyPublic.SelectedValue))

                            params.Add(New SqlParameter("@versionStamp", C.TimeStamp))
                            Dim dt As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

                            C.TimeStamp = dt.Rows(0).Item("timeStamp")

                            SessionBasket.Visitor.IsDirty = True
                            SessionBasket.Visitor = SessionBasket.Visitor
                        ElseIf hActionValue.Value = 2 AndAlso txtCompanyPrivate.Text.Replace(" ", "") <> "" Then
                            Dim X As New QbOnline.QbMain
                            Dim URL As String = X.GetLoginLinkUri(txtCompanyPrivate.Text.Replace(" ", ""), "")
                            hRedirect.Value = URL

                            params.Add(New SqlParameter("@accountingCompanyPrivate", txtCompanyPrivate.Text.Replace(" ", "")))
                            params.Add(New SqlParameter("@accountingProxyPrivateID", cboProxyPrivate.SelectedValue))

                            params.Add(New SqlParameter("@versionStamp", C.TimeStamp))
                            Dim dt As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

                            C.TimeStamp = dt.Rows(0).Item("timeStamp")

                            SessionBasket.Visitor.IsDirty = True
                            SessionBasket.Visitor = SessionBasket.Visitor
                        Else
                            Master.PopError(False, "Company information Is required", "")
                        End If
                    Case "qbReset"
                        SessionBasket.ResetQbCache()
                        Master.PopError(True, "Cache was cleared", "")
                    Case "qbDelink"
                        SessionBasket.ResetQbCache()

                        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@customerID", C.ID))
                        Dim dt As DataTable = DB.ExecuteDT(CN, "spClearAccountingToken", params.ToArray)
                        C.TimeStamp = dt.Rows(0).Item("timeStamp")
                        C.AccountingCompanyPrivate = ""
                        C.AccountingProxyPrivateID = 0
                        C.AccountingTokenPrivate = ""

                        SessionBasket.Addresses = Nothing
                        SessionBasket.Visitor.IsDirty = True
                        SessionBasket.Visitor = SessionBasket.Visitor

                        Master.PopError(True, "QBO was removed", "")
                    Case "newIncomeCategory"
                        Dim comp As String = ""
                        Dim token As String = ""
                        Dim proxy As String = ""
                        Select Case hActionValue.Value
                            Case "1"
                                token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPrivate
                                comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate
                                proxy = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPrivate
                            Case "2"
                                token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPublic
                                comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic
                                proxy = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPublic
                        End Select

                        Dim client As New QbOnline.QbMain
                        Dim qbClient As QbOnline.Client.Impl.QBOnlineClient = SessionBasket.GetQBclient(comp, token, proxy)

                        Try
                            client.CreateCategory(qbClient, QbOnline.QbMain.eAccountType.Income, hActionValue2.Value, QbOnline.QbMain.eAccountClassification.Revenue)
                            SessionBasket.ResetQbCache()
                            Master.PopError(True, "Income category saved", "")
                        Catch ex As Exception
                            Master.ShowError(ex.ToString)
                        End Try
                    'Case "password"
                    '    If SavePassword() Then
                    '        Master.PopError(True, "Password changed successfully", "")
                    '        Notifications.SendUserNotification("password")
                    '    End If
                    'Case "pin"
                    '    If SavePin() Then
                    '        Master.PopError(True, "PIN Created Successfully", "")
                    '        Notifications.SendUserNotification("pin")
                    '    End If
                    Case "user"
                        Try
                            If SaveUser() Then
                                If hVerify.Value <> "" Then
                                    'do nothing
                                Else
                                    Master.PopError(True, "User Information saved successfully", "")
                                End If
                            Else
                                hVerify.Value = ""
                            End If
                        Catch ex As Exception
                            Master.PopError(True, ex.Message, "")
                        End Try
                        'Case "notification"
                        '    If SessionBasket.CurrentVisitor.User.Mobile = "" AndAlso (chkNotifyPaymentSMS.Checked OrElse
                        '                                                                 chkNotifyPaymentCompleteSMS.Checked OrElse
                        '                                                                 chkNotifyIncomeSMS.Checked OrElse
                        '                                                                 chkNotifyNewPayeeSMS.Checked) Then
                        '        Master.PopError(True, "Mobile Phone number Is required In order To activate SMS Notifications", "")
                        '        chkNotifyPaymentSMS.Checked = False
                        '        chkNotifyPaymentCompleteSMS.Checked = False
                        '        chkNotifyIncomeSMS.Checked = False
                        '        chkNotifyNewPayeeSMS.Checked = False
                        '    End If
                        '    If SessionBasket.CurrentVisitor.User.Email = "" AndAlso (chkNotifyPaymentEmail.Checked OrElse
                        '                                                                chkNotifyPaymentCompleteEmail.Checked OrElse
                        '                                                                chkNotifyIncomeEmail.Checked OrElse
                        '                                                                chkNotifyNewPayeeEmail.Checked) Then
                        '        Master.PopError(True, "Email Addreess Is required In order To activate Email Notifications", "")
                        '        chkNotifyPaymentEmail.Checked = False
                        '        chkNotifyPaymentCompleteEmail.Checked = False
                        '        chkNotifyIncomeEmail.Checked = False
                        '        chkNotifyNewPayeeEmail.Checked = False
                        '    End If

                        '    If chkConfirmOutgoing.Enabled Then 'make sure security settings are saved on customer level
                        '        SaveCustomer()
                        '    End If

                        '    Dim params As New List(Of SqlParameter)
                        '    params.Add(New SqlParameter("@userID", SessionBasket.CurrentVisitor.User.ID))
                        '    params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                        '    params.Add(New SqlParameter("@paymentSMS", chkNotifyPaymentSMS.Checked))
                        '    params.Add(New SqlParameter("@paymentEmail", chkNotifyPaymentEmail.Checked))
                        '    params.Add(New SqlParameter("@incomeSMS", chkNotifyIncomeSMS.Checked))
                        '    params.Add(New SqlParameter("@incomeEmail", chkNotifyIncomeEmail.Checked))
                        '    params.Add(New SqlParameter("@newPayeeSMS", chkNotifyNewPayeeSMS.Checked))
                        '    params.Add(New SqlParameter("@newPayeeEmail", chkNotifyNewPayeeEmail.Checked))
                        '    params.Add(New SqlParameter("@paymentCompleteSMS", chkNotifyPaymentCompleteSMS.Checked))
                        '    params.Add(New SqlParameter("@paymentCompleteEmail", chkNotifyPaymentCompleteEmail.Checked))

                        '    DB.ExecuteDT(CN, "spSaveCustomerNotifications", params.ToArray)
                        '    SessionBasket.Notifications(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing

                        '    Master.ShowInfo("Notifications saved successfully")
                End Select

                hAction.Value = ""
                hActionValue.Value = ""
                hActionValue2.Value = ""
            End If

            If U.MobileVerified = False Then

                Dim prevSelection As String = cboPhoneCountry.SelectedValue
                If prevSelection = "" AndAlso U.MobileCountryCode <> "" Then
                    prevSelection = U.MobileCountryCode
                ElseIf prevSelection = "" Then
                    prevSelection = SessionBasket.CurrentVisitor.LocationCountry
                    If prevSelection = "" Then
                        prevSelection = "US"
                    End If
                End If

                cboPhoneCountry.Items.Clear()
                Dim DS As DataSet = SessionBasket.Countries
                cboPhoneCountry.Items.Add(New ListItem("Country", ""))

                For Each R As DataRow In DS.Tables(0).Rows
                    If R("countryPhoneCode").ToString <> "" Then
                        Dim countrybank As ListItem = New ListItem(R("CountryName"), R("countryCode"))
                        countrybank.Attributes.Add("data-code", "+" & R("countryPhoneCode"))
                        cboPhoneCountry.Items.Add(countrybank)

                        If prevSelection = R("countryCode") Then
                            cboPhoneCountry.SelectedIndex = cboPhoneCountry.Items.Count - 1
                        End If
                    End If
                Next
            End If

            If U.MobileVerified = False Then
                phoneVerifiedCls = "not_verified"
                phoneVerified = VerifyFail
            Else
                cboPhoneCountry.Visible = False
                txtUserMobile.Enabled = False
                phoneVerifiedCls = "is_verified"
                phoneVerified = VerifySuccess
            End If
            If U.EmailVerified = False Then
                emailVerifiedCls = "not_verified"
                emailVerified = VerifyFail
            Else
                txtUserEmail.Enabled = False
                emailVerifiedCls = "is_verified"
                emailVerified = VerifySuccess
            End If

        Catch ex As Exception
            If ex.InnerException IsNot Nothing AndAlso (ex.InnerException.Message.Contains("] Is Not available") OrElse ex.InnerException.Message.Contains("Is outdated")) Then
                Master.PopError(False, "Error", ex.InnerException.Message)
            Else
                Master.PopError(False, "Error", ex.ToString)
            End If
        End Try
    End Sub

    Private Function SaveUser()
        Dim phoneInfo As siteKyc.PhoneDetail = Nothing

        If txtFirst.Text.Trim = "" Then
            Master.PopError(False, LabelMgr.GetText(LabelMgr.eType.Err, "firstRequired"), "")
            Return False
        End If
        If txtUserEmail.Text.Trim = "" Then
            Master.PopError(False, LabelMgr.GetText(LabelMgr.eType.Err, "emailRequired"), "")
            Return False
        End If
        If txtQuestion1.ReadOnly = False AndAlso (txtQuestion1.Text.Trim = "" OrElse cboQuestion1.SelectedIndex <= 0) Then
            Master.PopError(False, LabelMgr.GetText(LabelMgr.eType.Err, "quetionRequired"), "")
            Return False
        End If
        If txtQuestion2.ReadOnly = False AndAlso (txtQuestion2.Text.Trim = "" OrElse cboQuestion2.SelectedIndex <= 0) Then
            Master.PopError(False, LabelMgr.GetText(LabelMgr.eType.Err, "quetionRequired"), "")
            Return False
        End If
        If txtQuestion3.ReadOnly = False AndAlso (txtQuestion3.Text.Trim = "" OrElse cboQuestion3.SelectedIndex <= 0) Then
            Master.PopError(False, LabelMgr.GetText(LabelMgr.eType.Err, "quetionRequired"), "")
            Return False
        End If


        If txtUserMobile.Text <> SessionBasket.CurrentVisitor.User.Mobile Then
            If txtUserMobile.Text.Trim = "" OrElse cboPhoneCountry.SelectedValue = "" Then
                Master.PopError(False, LabelMgr.GetText(LabelMgr.eType.Err, "mobileRequired"), "")
                Return False
            End If

            phoneInfo = siteKyc.GetPhoneNumberDetails(cboPhoneCountry.SelectedValue, txtUserMobile.Text.Trim, "")
            If phoneInfo.ErrorText <> "" Then
                Master.PopError(False, phoneInfo.ErrorText, "")
                Return False
            End If
        End If


        If txtQuestion1.ReadOnly = False AndAlso txtQuestion1.Text.Trim <> "" Then
            Dim questions As New List(Of DataItem)
            questions.Add(New DataItem() With {.ID = cboQuestion1.SelectedValue, .Value = txtQuestion1.Text})
            questions.Add(New DataItem() With {.ID = cboQuestion2.SelectedValue, .Value = txtQuestion2.Text})
            questions.Add(New DataItem() With {.ID = cboQuestion3.SelectedValue, .Value = txtQuestion3.Text})
            SessionBasket.CurrentVisitor.User.SecretQuestions = questions
        End If

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@id", SessionBasket.CurrentVisitor.User.ID))
        params.Add(New SqlParameter("@username", SessionBasket.CurrentVisitor.User.Username))
        params.Add(New SqlParameter("@fname", txtFirst.Text))
        params.Add(New SqlParameter("@lname", txtLast.Text))
        params.Add(New SqlParameter("@emailAddress", txtUserEmail.Text))
        params.Add(New SqlParameter("@emailSecurityCode", txtUserEmailSecretCode.Text))
        If txtUserEmail.Text <> SessionBasket.CurrentVisitor.User.Email Then
            params.Add(New SqlParameter("@emailAddressVerified", 0))
        End If
        If txtUserMobile.Text <> SessionBasket.CurrentVisitor.User.Mobile Then
            If cboPhoneCountry.SelectedValue <> "" Then params.Add(New SqlParameter("@phoneMobileCountryCode", cboPhoneCountry.SelectedValue))
            params.Add(New SqlParameter("@phoneMobileCarrier", phoneInfo.CarrierName))
            params.Add(New SqlParameter("@phoneMobile", txtUserMobile.Text.Replace(" ", "").Replace("(", "").Replace(")", "").Replace("-", "").Trim))
            params.Add(New SqlParameter("@phoneMobileVerified", 0))
        End If
        If Val(cboQuestion1.SelectedValue) > 0 AndAlso txtQuestion1.Text.Trim <> "" Then
            params.Add(New SqlParameter("@secretQuestionsID", SessionBasket.CurrentVisitor.User.SecretQuestionsID))
        End If

        params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
        params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

        Try
            DB.ExecuteDT(CN, "spSaveUser", params.ToArray)
        Catch ex As Exception
            If ex.ToString.Contains("Username already") Then
                Throw New Exception("Username already exists")
            ElseIf ex.ToString.Contains("Phone number already exists") Then
                Throw New Exception("Phone number already exists")
            End If
        End Try


        SessionBasket.CurrentVisitor.User.Fname = txtFirst.Text
        SessionBasket.CurrentVisitor.User.Lname = txtLast.Text
        SessionBasket.CurrentVisitor.User.Email = txtUserEmail.Text
        SessionBasket.CurrentVisitor.User.Mobile = txtUserMobile.Text
        SessionBasket.CurrentVisitor.User.emailSecurityCode = txtUserEmailSecretCode.Text
        SessionBasket.CurrentVisitor.User.Mobile = txtUserMobile.Text

        SessionBasket.CurrentVisitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor

        Return True
    End Function

    'Private Function SavePassword() As Boolean
    '    If Encryptor.EncryptString128Bit(txtPassOld.Text, Common.Key) <> txtPassOld.Text Then
    '        Master.PopError(False, "Old password Is incorrect", "")
    '        Return False
    '    End If
    '    If txtPassNew.Text <> txtPassConfirm.Text Then
    '        Master.PopError(False, "Password didn't match", "")
    '        Return False
    '                    End If
    '                    If Common.ValidatePassword(txtPassNew.Text) = False Then
    '        Master.PopError(False, "Bad password", "Password must be at least 8 characters long and include at least one Upper Case, Lower Case, Digit.")
    '        Return False
    '    End If

    '    Dim params As New List(Of SqlParameter)
    '    params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
    '    params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
    '    params.Add(New SqlParameter("@id", SessionBasket.CurrentVisitor.User.ID))
    '    params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(txtPassNew.Text, Common.Key)))
    '    params.Add(New SqlParameter("@passResetRequired", 0))

    '    params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
    '    params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

    '    DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

    '    SessionBasket.CurrentVisitor.User.Password = Encryptor.EncryptString128Bit(txtPassNew.Text, Common.Key)
    '    SessionBasket.CurrentVisitor.IsDirty = True
    '    SessionBasket.Visitor = SessionBasket.Visitor
    '    Return True
    'End Function
    'Private Function SavePin() As Boolean
    '    If SessionBasket.CurrentVisitor.User.Pin <> txtPinOld.Text Then
    '        Master.PopError(False, "Old PIN is incorrect", "")
    '        Return False
    '    End If
    '    If txtPinNew.Text <> txtPinConfirm.Text Then
    '        Master.PopError(False, "PIN didn't match", "")
    '        Return False
    '    End If

    '    Dim params As New List(Of SqlParameter)
    '    params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
    '    params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
    '    params.Add(New SqlParameter("@id", SessionBasket.CurrentVisitor.User.ID))
    '    params.Add(New SqlParameter("@pin", txtPinNew.Text))

    '    params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
    '    params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

    '    DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

    '    SessionBasket.CurrentVisitor.User.Pin = txtPinNew.Text
    '    SessionBasket.CurrentVisitor.IsDirty = True
    '    SessionBasket.Visitor = SessionBasket.Visitor

    '    Return True
    'End Function

    Private Sub PopulateQBO()
        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

        cboProxyPublic.Items.Clear()
        cboProxyPublic.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Default Proxy"), "-1"))
        For Each R As DataRow In SessionBasket.ProxyZones(C.ID).Select("proxyZoneId <> 1")
            cboProxyPublic.Items.Add(New ListItem(R("name"), R("id")))
            If String.Compare(R("proxy"), C.AccountingProxyPublic, True) = 0 Then
                cboProxyPublic.SelectedIndex = cboProxyPublic.Items.Count - 1
            End If
        Next
        cboProxyPrivate.Items.Clear()
        cboProxyPrivate.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Default Proxy"), "-1"))
        For Each R As DataRow In SessionBasket.ProxyZones(C.ID).Select("proxyZoneId <> 1")
            cboProxyPrivate.Items.Add(New ListItem(R("name"), R("id")))
            If String.Compare(R("proxy"), C.AccountingProxyPrivate, True) = 0 Then
                cboProxyPrivate.SelectedIndex = cboProxyPrivate.Items.Count - 1
            End If
        Next

        txtCompanyPublic.Text = C.AccountingCompanyPublic
        txtCompanyPrivate.Text = C.AccountingCompanyPrivate

        If C.AccountingTokenPublic <> "" Then
            txtCompanyPublic.ReadOnly = True
        End If
        If C.AccountingTokenPrivate <> "" Then
            txtCompanyPrivate.ReadOnly = True
        End If
        txtCompany.Text = C.company
        txtPhone.Text = C.phone
        cboCountry.Text = C.country
        txtAddress1.Text = C.address1
        txtAddress2.Text = C.address2
        txtCity.Text = C.city
        cboState.Text = C.state
        txtZip.Text = C.zip
    End Sub
    Private Sub BuildCustomer()
        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim U As User = SessionBasket.CurrentVisitor.User

        txtName.Text = C.Name
        txtGroup.Text = C.Tag
        If C.MaxEthGasPrice > 0 Then txtMaxEthGasPrice.Text = C.MaxEthGasPrice Else txtMaxEthGasPrice.Text = ""
        txtWallet.Text = C.EntryWallet.Address
        txtPrivateKey.Text = ""
        If C.EntryWallet.PrivateKeyID <> "" Then
            txtPrivateKey.Attributes("placeholder") = "<" & LabelMgr.GetText(LabelMgr.eType.Label, "hidden") & ">"
        End If
        txtTempWallet.Text = C.TempWallet
        txtTempWalletPrivateKey.Text = ""
        If C.TempWalletPrivateKeyID <> "" Then
            txtTempWalletPrivateKey.Attributes("placeholder") = "<" & LabelMgr.GetText(LabelMgr.eType.Label, "hidden") & ">"
        End If
        txtTempWalletAgreementHook.Text = C.TempWalletAgreementHook
        txtTempWalletRightSignatureAPI.Text = C.TempWalletRightSignatureAPI
        txtRefundWallet.Text = C.RefundWallet
        txtRefundWalletPrivateKey.Text = ""
        If C.RefundWalletPrivateKeyID <> "" Then
            txtRefundWalletPrivateKey.Attributes("placeholder") = "<" & LabelMgr.GetText(LabelMgr.eType.Label, "hidden") & ">"
        End If
        txtServiceWallet.Text = C.ServiceWallet
        txtServiceFee.Text = C.ServiceFee
        txtTaxFee.Text = C.TaxFee
        txtExchangeFee.Text = C.ExchangeFee
        txtSignerEmail.Text = C.SignerEmail
        txtSignerName.Text = C.SignerName
        txtDumpBTC.Text = C.BackupWalletBTC
        txtDumpETH.Text = C.BackupWalletETH

        txtFeeServiceWallet.Text = C.FeeServiceWallet
        txtFeeReplenishMin.Text = C.feeReplenishMin
        txtExFee.Text = C.feeExchange
        txtExMin.Text = C.feeExchangeMin
        txtExMax.Text = C.feeExchangeMax
        cboExType.SelectedIndex = C.feeExchangeType
        txtWalletFee.Text = C.feeWallet
        txtWalletMax.Text = C.feeWalletMax
        txtWalletMin.Text = C.feeWalletMin
        cboWalletType.SelectedIndex = C.feeWalletType
        txtAnonymousFee.Text = C.feeAnonymous
        txtAnonymousMin.Text = C.feeAnonymousMin
        txtAnonymousMax.Text = C.feeAnonymousMax
        cboAnonymous.SelectedIndex = C.feeAnonymousType
        txtCardFee.Text = C.feeCard
        cboCard.SelectedIndex = C.feeCardType
        txtWithdrawCBFee.Text = C.feeWithdrawCB
        txtWithdrawCBFeeMax.Text = C.feeWithdrawCBMax
        txtWithdrawCBFeeMin.Text = C.feeWithdrawCBMin
        cboWithdrawCB.SelectedIndex = C.feeWithdrawCBType

        txtWithdrawSWusdcFee.Text = C.feeWithdrawSWusdc
        txtWithdrawSWusdcMax.Text = C.feeWithdrawSWusdcMax
        txtWithdrawSWusdcMin.Text = C.feeWithdrawSWusdcMin
        cboWithdrawSWusdc.SelectedIndex = C.feeWithdrawSWusdcType

        txtWithdrawSWothFee.Text = C.feeWithdrawSWoth
        txtWithdrawSWothMax.Text = C.feeWithdrawSWothMax
        txtWithdrawSWothMin.Text = C.feeWithdrawSWothMin
        cboWithdrawSWoth.SelectedIndex = C.feeWithdrawSWothType

        chkOutgoinAgreement.Checked = C.OutgoingAgreements


        txtFirst.Text = U.Fname
        txtLast.Text = U.Lname
        txtUserEmail.Text = U.Email
        txtUserMobile.Text = U.Mobile
        txtUserEmailSecretCode.Text = U.emailSecurityCode

        If U.EmailVerified Then
            txtUserEmail.Enabled = False
        End If

        txtPinOld.Enabled = (SessionBasket.CurrentVisitor.User.Pin <> "")
        butPin.Value = LabelMgr.GetText(LabelMgr.eType.Label, "Change PIN")
        If SessionBasket.CurrentVisitor.User.Pin = "" Then
            oldPINF.Attributes("class") &= " d-none"
            butPin.Value = LabelMgr.GetText(LabelMgr.eType.Label, "Create PIN")
        End If
        PopulateQBO()

        For Each item As ListItem In cboHistory.Items
            If item.Value = C.HistoryDays Then
                cboHistory.SelectedValue = item.Value
                Exit For
            End If
        Next

        For Each item As ListItem In cboStatus.Items
            If item.Value = C.ActiveStatus Then
                cboStatus.SelectedValue = item.Value
                Exit For
            End If
        Next

        For Each item As ListItem In cboLanguage.Items
            If item.Value = C.DefaultLanguage OrElse C.DefaultLanguage = "" Then
                cboLanguage.SelectedValue = item.Value
                Exit For
            End If
        Next

        For Each item As ListItem In cboTier.Items
            If item.Value = C.TierID Then
                cboTier.SelectedValue = item.Value
                Exit For
            End If
        Next

        If U.SecretQuestionsID = "" Then
            For Each item In SessionBasket.SecretQuestions(1)
                cboQuestion1.Items.Add(New ListItem(item.Value, item.Key))
            Next
            cboQuestion1.Items.Insert(0, New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Choose one"), 0))
            cboQuestion1.SelectedIndex = 0

            For Each item In SessionBasket.SecretQuestions(2)
                cboQuestion2.Items.Add(New ListItem(item.Value, item.Key))
            Next
            cboQuestion2.Items.Insert(0, New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Choose one"), 0))
            cboQuestion2.SelectedIndex = 0

            For Each item In SessionBasket.SecretQuestions(3)
                cboQuestion3.Items.Add(New ListItem(item.Value, item.Key))
            Next
            cboQuestion3.Items.Insert(0, New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Choose one"), 0))
            cboQuestion3.SelectedIndex = 0
        Else
            cboQuestion1.Visible = False
            txtQuestion1.Text = ""
            txtQuestion1.ReadOnly = True
            txtQuestion1.Attributes("placeholder") = LabelMgr.GetText(LabelMgr.eType.Label, "hidden")

            cboQuestion2.Visible = False
            txtQuestion2.Text = ""
            txtQuestion2.ReadOnly = True
            txtQuestion2.Attributes("placeholder") = LabelMgr.GetText(LabelMgr.eType.Label, "hidden")

            cboQuestion3.Visible = False
            txtQuestion3.Text = ""
            txtQuestion3.ReadOnly = True
            txtQuestion3.Attributes("placeholder") = LabelMgr.GetText(LabelMgr.eType.Label, "hidden")
        End If

        cboStatusColor()

        chkNotifyPaymentEmail.Checked = SessionBasket.NotificationActivated(eNotificationType.Payment, eNotificationMethod.Email)
        chkNotifyPaymentSMS.Checked = SessionBasket.NotificationActivated(eNotificationType.Payment, eNotificationMethod.SMS)
        chkNotifyPaymentCompleteEmail.Checked = SessionBasket.NotificationActivated(eNotificationType.PaymentComplete, eNotificationMethod.Email)
        chkNotifyPaymentCompleteSMS.Checked = SessionBasket.NotificationActivated(eNotificationType.PaymentComplete, eNotificationMethod.SMS)
        chkNotifyIncomeEmail.Checked = SessionBasket.NotificationActivated(eNotificationType.Income, eNotificationMethod.Email)
        chkNotifyIncomeSMS.Checked = SessionBasket.NotificationActivated(eNotificationType.Income, eNotificationMethod.SMS)
        chkNotifyNewPayeeEmail.Checked = SessionBasket.NotificationActivated(eNotificationType.NewEntity, eNotificationMethod.Email)
        chkNotifyNewPayeeSMS.Checked = SessionBasket.NotificationActivated(eNotificationType.NewEntity, eNotificationMethod.SMS)

        chkConfirmOutgoing.Checked = C.ConfirmPaymentSMS
        chkConfirmOutgoing.Enabled = (C.MasterUserID = U.ID)
        If chkConfirmOutgoing.Checked AndAlso chkConfirmOutgoing.Enabled = False Then
            chkConfirmOutgoing.CssClass = "checked"
        End If

        chkSigninAlertSMS.Checked = C.SigninAlertSMS
        chkSigninAlertSMS.Enabled = (C.MasterUserID = U.ID)
        If chkSigninAlertSMS.Checked AndAlso chkSigninAlertSMS.Enabled = False Then
            chkSigninAlertSMS.CssClass = "checked"
        End If


        PopulateDevices()
        PopulateEventLog()
    End Sub
    Private Sub PopulateEventLog()
        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetEventLog", New SqlParameter() {New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID), New SqlParameter("@userID", SessionBasket.CurrentVisitor.User.ID)})
        Dim html As New StringBuilder
        html.Append("<table class='w100 cell-valignMiddle noAction styled tiny mz85'>
                    <tr>
                        <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Date") & "</th>
                        <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Customer") & "</th>
                        <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "User") & "</th>
                        <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & "</th>
                        <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Detail") & "</th>
                        <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Score") & "</th>
                    </tr>
                   ")
        Dim count As Integer = 0
        If DT.Rows.Count = 0 Then
            html.Append("<tr><td colspan=5>" & LabelMgr.GetText(LabelMgr.eType.Label, "No records were found") & "</td></tr>")
        Else
            For Each R As DataRow In DT.Rows
                count += 1

                Dim score As String = ""
                If R("dangerScore") IsNot DBNull.Value Then
                    score = R("dangerScore")
                    If SessionBasket.CurrentVisitor.User.SuperUser Then
                        score &= "<span data-tooltip='" & Join(SessionBasket.CurrentVisitor.DangerMgr.DangerScoreCodes(R("dangerScoreReason").ToString), "</br>") & "'><svg class='icon-help-circled svg-16 muted  p-r ms-1 db'><use xlink:href='/ui/public/content/icons/icons.svg#icon-help-circled'></use></svg></span>"
                    End If
                End If
                html.Append("<tr onclick=""gridToggleRow(this)"">
                        <td>" & R("dt") & "</td>
                        <td>" & R("name") & "</td>
                        <td>" & R("createdBy").ToString & "</td>
                        <td Class=""d-none d-lg-table-cell"">" & R("type") & "</td>
                        <td Class=""d-none d-lg-table-cell"">" & R("detail") & "</td>
                        <td Class=""d-none d-lg-table-cell"">" & score & "</td>
                    </tr>")
            Next
        End If
        html.Append("</table>")

        phEventLog.Controls.Add(New LiteralControl(html.ToString))

    End Sub
    Private Sub PopulateDevices()

        Dim DS As DataSet = DB.ExecuteDS(CN, "spGetUserDevice", New SqlParameter() {New SqlParameter("userid", SessionBasket.CurrentVisitor.User.ID)})
        DS.Tables(0).TableName = "Device"
        DS.Tables(1).TableName = "Location"
        DS.Relations.Add(New DataRelation("Location", DS.Tables("Device").Columns("id"), DS.Tables("Location").Columns("id")))

        Dim html As New StringBuilder
        'html.Append("<table class='w100 cell-valignMiddle noAction'>
        '            <tr>
        '                <th>Device</td>
        '                <th>Recent Signin</td>
        '                <th>Browser</td>
        '                <th>IP Address</td>
        '                <th>Location (apprx)</td>
        '                <th>First Signin</td>
        '           ")

        html.Append("<div class='dataCards dc-2 mdc-1 dc-context'>")

        Dim count As Integer = 0
        If DS.Tables("Device").Rows.Count = 0 Then
            html.Append("<div class='p15 db text-center t-6'>" & LabelMgr.GetText(LabelMgr.eType.Label, "No records were found") & "</td></div>")
        Else
            For Each R As DataRow In DS.Tables("Device").Rows
                count += 1

                Dim ipAddress As String = ""
                Try
                    Dim lR As DataRow = R.GetChildRows("Location").First
                    ipAddress = lR("ipAddress")
                Catch
                    ipAddress = LabelMgr.GetText(LabelMgr.eType.Label, "unknown")
                End Try

                Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(ipAddress)
                Dim location As String
                If ipLocation.City <> "" AndAlso ipLocation.StateName <> "" Then
                    location = ipLocation.City & ", " & ipLocation.StateCode & ", " & ipLocation.CountryCode
                ElseIf ipLocation.StateName <> "" Then
                    location = ipLocation.StateName & ", " & ipLocation.CountryCode
                Else
                    location = ipLocation.CountryName
                End If

                'Dim ids As String = Join(Split(R("id").ToString, ",").Distinct.ToArray, ",")

                Dim deviceIcon As String = "unknown.svg"
                Dim OS As String = R("fpOs").ToString.ToLower
                If (OS.Contains("windows")) Then
                    deviceIcon = "windows.svg"
                ElseIf OS.Contains("apple") OrElse OS.Contains("ios") OrElse OS.Contains("mac") Then
                    deviceIcon = "apple.svg"
                ElseIf OS.Contains("android") OrElse OS.Contains("chrome") Then
                    deviceIcon = "android.svg"
                End If

                Dim deviceName As String = LabelMgr.GetText(LabelMgr.eType.Label, "Unrecognized Device")
                If (R("name").ToString <> "") Then
                    deviceName = R("name")
                ElseIf (R("fpOs").ToString <> "") Then
                    deviceName = R("fpOs") & " " & R("fpOsVersion")
                End If

                Dim invalidated As String = ""

                html.Append("<div class='dataCard " & invalidated & "' data-id=''>")
                html.Append("   <div class='dc-content'>")
                html.Append("       <div class='devices_img'><img src='/ui/public/content/icons/app/devices/" & deviceIcon & "'/> <span class='devices_n'>" & deviceName & "</span> </div>")
                html.Append("       <div class='devices_info'>")
                html.Append("           <div class='row'>")
                html.Append("           <div class='col-sm-12 col-6 col-md-6'>")
                html.Append("               <label class='small muted form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Recent Sign in") & "</label>")
                html.Append("               <span class='db'>" & Common.DateText(CDate(R("lastLogin")), 2) & "</span>")
                html.Append("           </div>")
                html.Append("           <div class='col-sm-12 col-6 col-md-6'>")
                html.Append("               <label class='small muted form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "First Sign in") & "</label>")
                html.Append("               <span class='db'>" & CDate(R("createDate")).ToShortDateString & "</span>")
                html.Append("           </div>")
                html.Append("           <div class='col-sm-12 col-6 col-md-6'>")
                html.Append("               <label class='small muted form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Browser") & "</label>")
                html.Append("               <span class='db'>" & R("fpBrowser") & " " & R("fpBrowserVersions") & "</span>")
                html.Append("           </div>")
                html.Append("           <div class='col-sm-12 col-6 col-md-6'>")
                html.Append("               <label class='small muted form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "IP Address") & "</label>")
                html.Append("               <span class='db'>" & ipAddress & "</span>")
                html.Append("           </div>")
                html.Append("           <div class='col-12'>")
                html.Append("               <label class='small muted form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Location") & "</label>")
                html.Append("               <span class='db'>" & location & "</span>")
                html.Append("           </div>")
                html.Append("           </div>") 'end row
                html.Append("       </div>") 'end devices_info
                html.Append("")
                html.Append("   </div>") 'end dc-content
                html.Append("   <div class='dc-cntx'>")
                html.Append("<div class='gsContextMenu' onclick='gsContextMenu(this,event)'>
                                <div Class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                    <a href=""javascript:void(0)"" class='gs_cm_item' onclick=""renameDevice(this, '" & R("id") & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Rename") & "</a>
                                    <a href=""javascript:void(0)"" class='gs_cm_item' onclick=""removeDevice(this, '" & R("id") & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Invalidate") & "</a>
                                </div>
                            </div>")
                html.Append("   </div>") 'end dc-context
                html.Append("</div>") 'end dataCard

                'html.Append("<tr>
                '        <td>" & If(R("name").ToString <> "", R("name"), R("fpOs") & " " & R("fpOsVersion")) & "</td>
                '        <td>" & Common.DateText(CDate(R("lastLogin")), 2) & "</td>
                '        <td>" & R("fpBrowser") & "</td>
                '        <td>" & R("ipAddress") & "</td>
                '        <td>" & location & "</td>
                '        <td>" & CDate(R("createDate")).ToShortDateString & "</td>
                '        <td Class=""action"">
                '            <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                '                <div Class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                '                   <a href="" javascript:void(0)"" class='gs_cm_item' onclick=""renameDevice(this, '" & ids & "')"">Rename</a>
                '                   <a href="" javascript:void(0)"" class='gs_cm_item' onclick=""removeDevice(this, '" & ids & "')"">Invalidate</a>
                '                </div>
                '            </div>
                '       </td>
                '    </tr>")
            Next
        End If

        html.Append("</div>") 'end dataCards

        phDevices.Controls.Add(New LiteralControl(html.ToString))
    End Sub
    Private Sub SaveCustomer()
        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer


        Dim keyID As String = ""
        If txtPrivateKey.Text <> "" Then
            Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}


            If String.IsNullOrEmpty(C.EntryWallet.PrivateKeyID) = False Then
                vault.RemoveData(New StorageKey(C.EntryWallet.PrivateKeyID))
            End If

            Dim temp As IStorageKey = vault.AddString(txtPrivateKey.Text)
            keyID = temp.EncodedKey
        End If

        Dim tempKeyID As String = ""
        If txtTempWalletPrivateKey.Text <> "" Then
            Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}


            If String.IsNullOrEmpty(C.TempWalletPrivateKeyID) = False Then
                vault.RemoveData(New StorageKey(C.TempWalletPrivateKeyID))
            End If

            Dim temp As IStorageKey = vault.AddString(txtTempWalletPrivateKey.Text)
            tempKeyID = temp.EncodedKey
        End If

        Dim refundKeyID As String = ""
        If txtRefundWalletPrivateKey.Text <> "" Then
            Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}


            If String.IsNullOrEmpty(C.RefundWalletPrivateKeyID) = False Then
                vault.RemoveData(New StorageKey(C.RefundWalletPrivateKeyID))
            End If

            Dim temp As IStorageKey = vault.AddString(txtRefundWalletPrivateKey.Text)
            refundKeyID = temp.EncodedKey
        End If

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", C.ID))
        params.Add(New SqlParameter("@versionStamp", C.TimeStamp))
        params.Add(New SqlParameter("@name", txtName.Text))
        params.Add(New SqlParameter("@tag", txtGroup.Text))
        If Val(cboTier.SelectedValue) > 0 Then params.Add(New SqlParameter("@tierID", Val(cboTier.SelectedValue)))
        params.Add(New SqlParameter("@maxEthGasPrice", Val(txtMaxEthGasPrice.Text)))
        'If chkConfirmOutgoing.Enabled Then params.Add(New SqlParameter("@confirmPaymentSMS", chkConfirmOutgoing.Checked))
        'If chkSigninAlertSMS.Enabled Then params.Add(New SqlParameter("@signinAlertSMS", chkSigninAlertSMS.Checked))
        params.Add(New SqlParameter("@entryWallet", txtWallet.Text.Trim))  'TODO: validate wallet type
        params.Add(New SqlParameter("@tempWallet", txtTempWallet.Text.Trim))  'TODO: validate wallet type
        params.Add(New SqlParameter("@refundWallet", txtRefundWallet.Text.Trim))  'TODO: validate wallet type
        If keyID <> "" Then
            params.Add(New SqlParameter("@privateKeyID", keyID))
            C.EntryWallet.PrivateKeyID = keyID
        End If
        If tempKeyID <> "" Then
            params.Add(New SqlParameter("@tempWalletPrivateKeyID", tempKeyID))
            C.TempWalletPrivateKeyID = tempKeyID
        End If
        If refundKeyID <> "" Then
            params.Add(New SqlParameter("@refundWalletPrivateKeyID", refundKeyID))
            C.RefundWalletPrivateKeyID = refundKeyID
        End If
        params.Add(New SqlParameter("@tempWalletAgreementHook", txtTempWalletAgreementHook.Text.Trim))
        params.Add(New SqlParameter("@tempWalletRightSignatureAPI", txtTempWalletRightSignatureAPI.Text.Trim))
        params.Add(New SqlParameter("@serviceWallet", txtServiceWallet.Text.Trim))  'TODO: validate wallet type
        params.Add(New SqlParameter("@feeServiceWallet", txtFeeServiceWallet.Text.Trim))
        params.Add(New SqlParameter("@serviceFee", Val(txtServiceFee.Text)))
        params.Add(New SqlParameter("@taxFee", Val(txtTaxFee.Text)))
        params.Add(New SqlParameter("@exchangeFee", Val(txtExchangeFee.Text)))
        params.Add(New SqlParameter("@company", txtCompany.Text))
        params.Add(New SqlParameter("@address1", txtAddress1.Text))
        params.Add(New SqlParameter("@address2", txtAddress2.Text))
        params.Add(New SqlParameter("@city", txtCity.Text))
        params.Add(New SqlParameter("@state", cboState.Text))
        params.Add(New SqlParameter("@zip", txtZip.Text))
        params.Add(New SqlParameter("@country", cboCountry.Text))
        params.Add(New SqlParameter("@phone", txtPhone.Text))
        params.Add(New SqlParameter("@signerName", txtSignerName.Text.Trim))
        params.Add(New SqlParameter("@signerEmail", txtSignerEmail.Text.Trim))
        params.Add(New SqlParameter("@accountingCompanyPublic", txtCompanyPublic.Text.Replace(" ", "")))
        params.Add(New SqlParameter("@accountingCompanyPrivate", txtCompanyPrivate.Text.Replace(" ", "")))
        params.Add(New SqlParameter("@accountingProxyPrivateID", cboProxyPrivate.SelectedValue))
        params.Add(New SqlParameter("@accountingProxyPublicID", cboProxyPublic.SelectedValue))
        params.Add(New SqlParameter("@backupWalletETH", txtDumpETH.Text))
        params.Add(New SqlParameter("@backupWalletBTC", txtDumpBTC.Text))
        params.Add(New SqlParameter("@feeReplenishMin", Val(txtFeeReplenishMin.Text)))
        params.Add(New SqlParameter("@feeExchange", Val(txtExFee.Text)))
        params.Add(New SqlParameter("@feeExchangeMin", Val(txtExMin.Text)))
        params.Add(New SqlParameter("@feeExchangeMax", Val(txtExMax.Text)))
        params.Add(New SqlParameter("@feeExchangeType", Val(cboExType.SelectedValue)))
        params.Add(New SqlParameter("@feeWallet", Val(txtWalletFee.Text)))
        params.Add(New SqlParameter("@feeWalletMax", Val(txtWalletMax.Text)))
        params.Add(New SqlParameter("@feeWalletMin", Val(txtWalletMin.Text)))
        params.Add(New SqlParameter("@feeWalletType", Val(cboWalletType.SelectedValue)))
        params.Add(New SqlParameter("@feeAnonymous", Val(txtAnonymousFee.Text)))
        params.Add(New SqlParameter("@feeAnonymousMin", Val(txtAnonymousMin.Text)))
        params.Add(New SqlParameter("@feeAnonymousMax", Val(txtAnonymousMax.Text)))
        params.Add(New SqlParameter("@feeAnonymousType", Val(cboAnonymous.SelectedValue)))
        params.Add(New SqlParameter("@feeCard", Val(txtCardFee.Text)))
        params.Add(New SqlParameter("@feeCardType", Val(cboCard.SelectedValue)))
        params.Add(New SqlParameter("@feeWithdrawCB", Val(txtWithdrawCBFee.Text)))
        params.Add(New SqlParameter("@feeWithdrawCBMin", Val(txtWithdrawCBFeeMin.Text)))
        params.Add(New SqlParameter("@feeWithdrawCBMax", Val(txtWithdrawCBFeeMax.Text)))
        params.Add(New SqlParameter("@feeWithdrawCBType", Val(cboWithdrawCB.SelectedValue)))
        params.Add(New SqlParameter("@feeWithdrawSWusdc", Val(txtWithdrawSWusdcFee.Text)))
        params.Add(New SqlParameter("@feeWithdrawSWusdcMin", Val(txtWithdrawSWusdcMin.Text)))
        params.Add(New SqlParameter("@feeWithdrawSWusdcMax", Val(txtWithdrawSWusdcMax.Text)))
        params.Add(New SqlParameter("@feeWithdrawSWusdcType", Val(cboWithdrawSWusdc.SelectedValue)))
        params.Add(New SqlParameter("@feeWithdrawSWoth", Val(txtWithdrawSWothFee.Text)))
        params.Add(New SqlParameter("@feeWithdrawSWothMin", Val(txtWithdrawSWothMin.Text)))
        params.Add(New SqlParameter("@feeWithdrawSWothMax", Val(txtWithdrawSWothMax.Text)))
        params.Add(New SqlParameter("@feeWithdrawSWothType", Val(cboWithdrawSWoth.SelectedValue)))



        If chkOutgoinAgreement.Checked Then
            params.Add(New SqlParameter("@outgoingAgreements", 1))
        Else
            params.Add(New SqlParameter("@outgoingAgreements", 0))
        End If

        C.Name = txtName.Text
        C.Tag = txtGroup.Text
        C.MaxEthGasPrice = Val(txtMaxEthGasPrice.Text)
        C.TierID = Val(cboTier.SelectedValue)
        C.EntryWallet.Address = txtWallet.Text
        C.TempWallet = txtTempWallet.Text
        C.TempWalletAgreementHook = txtTempWalletAgreementHook.Text
        C.TempWalletRightSignatureAPI = txtTempWalletRightSignatureAPI.Text
        C.RefundWallet = txtRefundWallet.Text
        C.ServiceWallet = txtServiceWallet.Text
        C.ServiceFee = Val(txtServiceFee.Text)
        C.TaxFee = Val(txtTaxFee.Text)
        C.ExchangeFee = Val(txtExchangeFee.Text)
        C.company = txtCompany.Text
        C.phone = txtPhone.Text
        C.country = cboCountry.Text
        C.address1 = txtAddress1.Text
        C.address2 = txtAddress2.Text
        C.city = txtCity.Text
        C.state = cboState.Text
        C.zip = txtZip.Text
        C.SignerName = txtSignerName.Text
        C.SignerEmail = txtSignerEmail.Text
        C.OutgoingAgreements = chkOutgoinAgreement.Checked
        C.BackupWalletETH = txtDumpETH.Text
        C.BackupWalletBTC = txtDumpBTC.Text

        C.FeeServiceWallet = txtFeeServiceWallet.Text
        C.feeReplenishMin = txtFeeReplenishMin.Text
        C.feeExchange = txtExFee.Text
        C.feeExchangeMin = txtExMin.Text
        C.feeExchangeMax = txtExMax.Text
        C.feeExchangeType = Val(cboExType.SelectedValue)
        C.feeWallet = txtWalletFee.Text
        C.feeWalletMax = txtWalletMax.Text
        C.feeWalletMin = txtWalletMin.Text
        C.feeWalletType = Val(cboWalletType.SelectedValue)
        C.feeAnonymous = txtAnonymousFee.Text
        C.feeAnonymousMin = txtAnonymousMin.Text
        C.feeAnonymousMax = txtAnonymousMax.Text
        C.feeAnonymousType = Val(cboAnonymous.SelectedValue)
        C.feeWithdrawCB = Val(txtWithdrawCBFee.Text)
        C.feeWithdrawCBType = Val(cboWithdrawCB.SelectedValue)
        C.feeWithdrawCBMax = Val(txtWithdrawCBFeeMax.Text)
        C.feeWithdrawCBMin = Val(txtWithdrawCBFeeMin.Text)
        C.feeWithdrawSWusdc = Val(txtWithdrawSWusdcFee.Text)
        C.feeWithdrawSWusdcType = Val(cboWithdrawSWusdc.SelectedValue)
        C.feeWithdrawSWusdcMax = Val(txtWithdrawSWusdcMax.Text)
        C.feeWithdrawSWusdcMin = Val(txtWithdrawSWusdcMin.Text)
        C.feeWithdrawSWoth = Val(txtWithdrawSWothFee.Text)
        C.feeWithdrawSWothType = Val(cboWithdrawSWoth.SelectedValue)
        C.feeWithdrawSWothMax = Val(txtWithdrawSWothMax.Text)
        C.feeWithdrawSWothMin = Val(txtWithdrawSWothMin.Text)
        C.feeCard = txtCardFee.Text
        C.feeCardType = Val(cboCard.SelectedValue)

        'If chkConfirmOutgoing.Enabled Then
        '    C.ConfirmPaymentSMS = chkConfirmOutgoing.Checked
        '    C.SigninAlertSMS = chkSigninAlertSMS.Checked
        'End If

        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)
        C.TimeStamp = DT.Rows(0).Item("timeStamp")

        CType(Page.Master, SiteMaster).PopError(True, LabelMgr.GetText(LabelMgr.eType.Label, "Save Successful"), "")

        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor
    End Sub

    Private Sub cboStatus_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboStatus.SelectedIndexChanged
        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        C.ActiveStatus = cboStatus.SelectedValue

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", C.ID))
        params.Add(New SqlParameter("@versionStamp", C.TimeStamp))
        params.Add(New SqlParameter("@activeStatus", C.ActiveStatus))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)
        C.TimeStamp = DT.Rows(0).Item("timeStamp")

        CType(Page.Master, SiteMaster).ShowInfo(LabelMgr.GetText(LabelMgr.eType.Label, "Save Successful"))
        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor
        cboStatusColor()
    End Sub

    Private Sub cboLanguage_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboLanguage.SelectedIndexChanged
        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        C.DefaultLanguage = cboLanguage.SelectedValue

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", C.ID))
        params.Add(New SqlParameter("@versionStamp", C.TimeStamp))
        params.Add(New SqlParameter("@language", C.DefaultLanguage))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)
        C.TimeStamp = DT.Rows(0).Item("timeStamp")

        CType(Page.Master, SiteMaster).ShowInfo(LabelMgr.GetText(LabelMgr.eType.Label, "Save Successful"))
        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor
    End Sub

    Private Sub cboStatusColor()
        Select Case SessionBasket.CurrentVisitor?.ActiveCustomer.ActiveStatus
            Case Customer.eActiveStatus.Active
                cboStatus.Attributes("style") = ""
            Case Else
                cboStatus.Attributes("style") = "background-color: orangered; color: white;"
        End Select
    End Sub

    Private Sub cboHistory_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboHistory.SelectedIndexChanged
        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        C.HistoryDays = cboHistory.SelectedValue

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", C.ID))
        params.Add(New SqlParameter("@versionStamp", C.TimeStamp))
        params.Add(New SqlParameter("@historyDays", C.HistoryDays))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)
        C.TimeStamp = DT.Rows(0).Item("timeStamp")

        CType(Page.Master, SiteMaster).ShowInfo(LabelMgr.GetText(LabelMgr.eType.Label, "Save Successful"))
        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor
    End Sub

    Private Sub cboGatewayChargeback_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboGatewayChargeback.SelectedIndexChanged
        Try
            Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
            Dim Settings = SessionBasket.MerchantSettings(C.ID)
            Settings.ChargeBackPaySteps = cboGatewayChargeback.SelectedValue
            Settings.Save(CN)
            SessionBasket.MerchantSettings(C.ID) = Nothing
        Catch ex As Exception
            If ex.InnerException IsNot Nothing AndAlso (ex.InnerException.Message.Contains("] Is Not available") OrElse ex.InnerException.Message.Contains("Is outdated")) Then
                Master.PopError(False, "Error", ex.InnerException.Message)
            Else
                Master.PopError(False, "Error", ex.ToString)
            End If
        End Try
    End Sub

    Private Sub cboGatewayFee_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboGatewayFee.SelectedIndexChanged
        Try
            Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
            Dim Settings = SessionBasket.MerchantSettings(C.ID)
            Settings.FeePaySteps = cboGatewayFee.SelectedValue
            Settings.Save(CN)
            SessionBasket.MerchantSettings(C.ID) = Nothing
        Catch ex As Exception
            If ex.InnerException IsNot Nothing AndAlso (ex.InnerException.Message.Contains("] Is Not available") OrElse ex.InnerException.Message.Contains("Is outdated")) Then
                Master.PopError(False, "Error", ex.InnerException.Message)
            Else
                Master.PopError(False, "Error", ex.ToString)
            End If
        End Try
    End Sub

    Private Sub cboGatewayRefunds_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboGatewayRefunds.SelectedIndexChanged
        Try
            Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
            Dim Settings = SessionBasket.MerchantSettings(C.ID)
            Settings.RefundPaySteps = cboGatewayRefunds.SelectedValue
            Settings.Save(CN)
            SessionBasket.MerchantSettings(C.ID) = Nothing
        Catch ex As Exception
            If ex.InnerException IsNot Nothing AndAlso (ex.InnerException.Message.Contains("] Is Not available") OrElse ex.InnerException.Message.Contains("Is outdated")) Then
                Master.PopError(False, "Error", ex.InnerException.Message)
            Else
                Master.PopError(False, "Error", ex.ToString)
            End If
        End Try
    End Sub
End Class