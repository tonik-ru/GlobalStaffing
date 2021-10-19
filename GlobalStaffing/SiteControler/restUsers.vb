Imports System.Data.SqlClient
Imports System.Net.Http

Public Class restUsers
    Const captchaAttempts As Integer = 1

    Public Shared Function Login(Request As HttpRequestMessage, req As LoginInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim output As New LoginResult With {.errors = New List(Of DataItem)}
        Dim V As Visitor = SessionBasket.CurrentVisitor
        Dim softError As DataItem = Nothing
        Dim blockError As DataItem = Nothing

        Dim attempts As List(Of DateTime) = SessionBasket.IpAddressLoginAttempts(V.IPAddress)
        If attempts.Count > captchaAttempts OrElse req.captcha <> "" Then
            If req.captcha = "" OrElse ReCaptchaClassGS.Validate(req.captcha) = False Then 'Request.Form("g-Recaptcha-Response")
                Dim mes = BlockCheck(True, False, False, "", "", "")
                If mes = "" Then
                    softError = New DataItem() With {.ID = 10, .Value = LabelMgr.GetText(LabelMgr.eType.Err, "loginCaptcha")}
                Else
                    blockError = New DataItem() With {.ID = "critical", .Value = mes}
                End If
            End If
        End If

        If blockError Is Nothing AndAlso softError Is Nothing AndAlso req.inviteData <> "" Then
            Dim inviteData As String() = Nothing
            Dim inviteID As Integer = 0
            Try
                inviteData = Split(Common.Decrypt(req.inviteData), ",")

                Dim sessionInviteData As DataTable = SessionBasket.SessionData("inviteData")
                If sessionInviteData IsNot Nothing AndAlso sessionInviteData.Rows(0)("id") = inviteData(1) Then
                    inviteID = inviteData(1)
                ElseIf inviteData IsNot Nothing AndAlso inviteData.Length > 0 Then
                    Dim DT = DB.ExecuteDT(CN, "spGetUserInvite", New SqlParameter() {New SqlParameter("@id", inviteData(1))})
                    inviteID = DT.Rows(0)("id")
                End If
            Catch
            End Try

            softError = V.Login(CN, req.userid, req.pass, req.fingerprint, inviteID)
            If softError.ID <> "" AndAlso softError.ID <> "1" Then
                Dim mes = BlockCheck(False, True, False, softError.Value2, softError.Value3, softError.Value4)
                If mes <> "" Then
                    blockError = New DataItem() With {.ID = "critical", .Value = mes}
                    softError = Nothing
                End If
            ElseIf softError.ID <> "" AndAlso softError.ID = "1" Then
                Dim mes = BlockCheck(True, False, False, softError.Value2, softError.Value3, softError.Value4) = False
                If mes <> "" Then
                    blockError = New DataItem() With {.ID = "critical", .Value = mes}
                    softError = Nothing
                End If
            ElseIf softError.ID = "" Then
                softError = Nothing
            End If
        End If


        If blockError Is Nothing AndAlso softError Is Nothing AndAlso V.User IsNot Nothing Then
            If V.authorizedDevice AndAlso V.deviceInvalidateDate > DateTime.MinValue AndAlso V.deviceInvalidateDate > V.authorizedDeviceDate Then
                V.authorizedDevice = False
                V.authorizedDeviceDate = DateTime.MinValue
                V.IsDirty = True
                SessionBasket.Visitor = V
            End If

            SessionBasket.IpAddressLoginAttempts(V.IPAddress) = Nothing

            If V.User.ResetPassRequired Then
                output.status = eLoginStatus.passReset
            ElseIf V.DeviceAuthorized = False Then
                output.status = eLoginStatus.need2fa
                output.data = V.Render2faCode
            ElseIf V.User.SecretQuestionsID = "" Then
                output.status = eLoginStatus.missingQuestions
                output.data = SecretQuestionList()
            ElseIf V.ActiveCustomer Is Nothing Then
                If V.Customers.Count = 1 Then
                    V.ActiveCustomer = V.Customers(0)
                    V.IsDirty = True
                    SessionBasket.Visitor = V

                    If V.SendSignInNotification(V.ActiveCustomer, eNotificationType.MasterUserAlert) = False Then
                        If V.User.NewDeviceUsed Then
                            V.SendSignInNotification(V.ActiveCustomer, eNotificationType.MasterUserCriticalAlert)
                        End If
                    End If

                    Try
                        Dim k As kycView1 = CheckKYC()
                        If k Is Nothing Then
                            output.status = eLoginStatus.Success
                            If SessionBasket.WaitingURL = "" Then
                                output.waitingURL = "/"
                            Else
                                output.waitingURL = SessionBasket.WaitingURL
                            End If
                        Else
                            output.status = eLoginStatus.needKYC
                            output.data = k
                        End If
                    Catch ex As gsException
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = ex.Message})
                    End Try
                Else
                    output.status = eLoginStatus.chooseCustomer
                    output.data = CustomerList(V.Customers)
                End If
            Else
                Throw New gsException("unexpected route")
            End If
        Else
            Dim list = SessionBasket.IpAddressLoginAttempts(V.IPAddress)
            list.Add(Now)
            SessionBasket.IpAddressLoginAttempts(V.IPAddress) = list

            If blockError Is Nothing AndAlso softError IsNot Nothing Then
                output.captcha = True
                output.errors.Add(softError)
            Else
                output.errors.Add(blockError)
                output.block = True
            End If

            If V.NewBlockLevel > 0 AndAlso V.LoginAttempts = 5 Then
                SessionBasket.CurrentTheme("").SendAdminAlert("Alert - Password Login attemp - " & SessionBasket.CurrentTheme("").Name, "Alert - Password Login attemp - " & SessionBasket.CurrentTheme("").Name & ".  Username: " & req.userid)
            ElseIf V.NewBlockLevel = 0 AndAlso list.Count > 6 Then
                SessionBasket.CurrentTheme("").SendAdminAlert("Alert - Bruteforce attempt - " & SessionBasket.CurrentTheme("").Name, "Alert - Bruteforce attempt - " & SessionBasket.CurrentTheme("").Name & ".  IP: " & V.IPAddress)
            End If
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(output.errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function



    Private Shared Function BlockCheck(BadCaptcha As Boolean, BadLogin As Boolean, Bad2fa As Boolean, mobilePhone As String, emailAddress As String, emailSecurityCode As String) As String
        Dim blockMessage As String = ""
        Dim blockReason As String = ""
        Dim blockLevel As Integer = 0
        Dim smsMessage As String = ""

        Dim V As Visitor = SessionBasket.CurrentVisitor
        Dim visitorAttemps As Integer = V.LoginAttempts

        If BadLogin Then
            If visitorAttemps >= 7 OrElse V.BlockLevel = 2 OrElse V.NewBlockLevel = 2 Then
                blockMessage = LabelMgr.GetText(LabelMgr.eType.Err, "loginHold")
                If V.BlockLevel <> 2 Then
                    blockReason = "password 7 attemps"
                    blockLevel = 2
                    smsMessage = visitorAttemps & " invalid login attempts detected"
                End If
            ElseIf visitorAttemps >= 5 OrElse V.BlockLevel = 1 OrElse V.NewBlockLevel = 1 Then
                Dim C As Web.HttpCookie = HttpContext.Current.Request.Cookies("lauc")
                Dim C2 As Web.HttpCookie = HttpContext.Current.Request.Cookies("lld")

                If C IsNot Nothing OrElse C2 IsNot Nothing Then 'known device
                    If V.BlockLevel = 1 Then
                        blockMessage = LabelMgr.GetText(LabelMgr.eType.Err, "loginHold")
                    Else
                        blockMessage = LabelMgr.GetText(LabelMgr.eType.Err, "loginHold2")
                        blockReason = "password 5 attemps"
                        blockLevel = 1
                        smsMessage = visitorAttemps & " invalid login attempts detected"
                    End If
                Else
                    blockMessage = LabelMgr.GetText(LabelMgr.eType.Err, "loginBlock")
                    SessionBasket.SetIPBlock(V.IPAddress, 1000)
                End If

            End If
        End If

        If Bad2fa AndAlso blockMessage = "" Then
            If visitorAttemps >= 3 Then
                If V.BlockLevel = 1 Then
                    blockMessage = LabelMgr.GetText(LabelMgr.eType.Err, "loginHold")
                Else
                    blockMessage = LabelMgr.GetText(LabelMgr.eType.Err, "loginHold2")
                    blockReason = "2fa 3 attemps"
                    blockLevel = 1
                    smsMessage = visitorAttemps & " invalid authentication attempts detected"
                End If
            End If
        End If

        If BadCaptcha AndAlso blockMessage = "" Then
            Dim attempts As List(Of DateTime) = SessionBasket.IpAddressLoginAttempts(V.IPAddress)

            If attempts.Where(Function(x) x.AddHours(1) >= Now).Count >= 6 Then
                SessionBasket.SetIPBlock(V.IPAddress, 60)
                blockMessage = LabelMgr.GetText(LabelMgr.eType.Err, "loginBlock1h")
                If visitorAttemps = 5 Then
                    smsMessage = visitorAttemps & " captcha attempts detected"
                End If
            ElseIf attempts.Where(Function(x) x.AddMinutes(5) >= Now).Count >= 5 Then
                SessionBasket.SetIPBlock(V.IPAddress, 5)
                blockMessage = LabelMgr.GetText(LabelMgr.eType.Err, "loginBlock5m")
                If visitorAttemps = 5 Then
                    smsMessage = visitorAttemps & " invalid login attempts detected"
                End If
            End If
        End If

        If SessionBasket.IsIpBlockedUntil() > DateTime.MinValue AndAlso blockMessage = "" Then
            Dim until As String = SessionBasket.IsIpBlockedUntil().ToShortDateString & " " & SessionBasket.IsIpBlockedUntil().ToShortTimeString
            blockMessage = LabelMgr.GetText(LabelMgr.eType.Err, "loginRestrict").Replace("XXX", until)
            If visitorAttemps = 5 Then
                smsMessage = visitorAttemps & " invalid login attempts detected"
            End If
        End If


        If blockLevel > 0 AndAlso blockReason <> "" Then
            SessionBasket.CurrentVisitor.BlockLevel = blockLevel
            SessionBasket.CurrentVisitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.CurrentVisitor
        End If

        If smsMessage <> "" Then
            If mobilePhone <> "" OrElse emailAddress <> "" Then
                Dim Theme As Theme = SessionBasket.CurrentTheme("")
                Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(V.IPAddress)

                If mobilePhone <> "" Then
                    Dim text As String
                    If blockLevel = 2 Then
                        text = smsMessage & " into " & Theme.Name & " account. 
                                                    For security reasons your account was placed on-hold. Please contact us for further assistance"
                    ElseIf blockLevel = 1 AndAlso smsMessage <> "" Then
                        text = smsMessage & " into " & Theme.Name & " account. 
                                                    Location: " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated). IP: " & V.IPAddress & ". 
                                                    Was this you?  Reply: Yes / No within 10 min"
                        SessionBasket.SMSRequest(mobilePhone) = blockReason & "~" & Theme.URL
                    Else
                        text = smsMessage & " into " & Theme.Name & " account. Location: " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated). IP: " & V.IPAddress
                    End If

                    Theme.SendSMS(mobilePhone, text)
                End If

                If emailAddress <> "" Then
                    Dim subject As String = ""
                    Dim body As String = ""
                    If blockLevel = 2 OrElse (blockLevel = 1 AndAlso mobilePhone = "") Then
                        subject = "Your " & Theme.Name & " account is on hold"

                        body = "<h3>For security reasons your account was placed on-hold</h3>
                                    <h4>" & visitorAttemps & " invalid login attempts detected into " & Theme.Name & " account in past 4 hours :</h4>
                                    <ul>
                                        <li><b>Location:</b> " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated)</li>
                                        <li><b>IP address:</b> " & V.IPAddress & "</li>
                                    </ul>
                                    <p>Please contact us for further assistance.</p>
                                    <br>
                                    <p>
                                    </p><center>
                                        <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                        </center>
                                    <p></p>
                                    " & If(emailSecurityCode <> "", "<p>Email Security Code: " & emailSecurityCode & "</p>", "")
                    ElseIf blockLevel = 0 Then
                        subject = "Excessive login attempts detected into your " & Theme.Name & " account"
                        body = "<h4>" & visitorAttemps & " invalid login attempts detected into " & Theme.Name & " account in past 4 hours :</h4>
                                    <ul>
                                        <li><b>Location:</b> " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated)</li>
                                        <li><b>IP address:</b> " & V.IPAddress & "</li>
                                    </ul>
                                    <p>If you don't recognize this activity, we recommend that you <a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>change your password</a> immediately to secure your account.</p>
                                    <br>
                                    <p>
                                    </p><center>
                                        <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                        </center>
                                    <p></p>
                                    " & If(emailSecurityCode <> "", "<p>Email Security Code: " & emailSecurityCode & "</p>", "")
                    End If

                    If subject <> "" Then
                        Theme.SendEmail(emailAddress, subject, body, "")
                    End If
                End If
            End If
        End If

        Return blockMessage
    End Function

    Private Shared Function SecretQuestionList() As Dictionary(Of Integer, List(Of LookupItem))
        Dim output As New Dictionary(Of Integer, List(Of LookupItem))

        Dim list As List(Of LookupItem)

        list = New List(Of LookupItem)
        For Each item In SessionBasket.SecretQuestions(1)
            list.Add(New LookupItem With {.ID = item.Key, .Value = item.Value})
        Next
        output.Add(1, list)

        list = New List(Of LookupItem)
        For Each item In SessionBasket.SecretQuestions(2)
            list.Add(New LookupItem With {.ID = item.Key, .Value = item.Value})
        Next
        output.Add(2, list)

        list = New List(Of LookupItem)
        For Each item In SessionBasket.SecretQuestions(3)
            list.Add(New LookupItem With {.ID = item.Key, .Value = item.Value})
        Next
        output.Add(3, list)

        Return output
    End Function

    Private Shared Function CustomerList(Customers As List(Of Customer)) As Dictionary(Of String, Object)
        Dim V As Visitor = SessionBasket.CurrentVisitor
        Dim output As New Dictionary(Of String, Object)

        Dim groupCount As Integer = 0
        Dim companyPinned As New List(Of Customer.CustomerView2)
        Dim companyNotPinned As New List(Of Customer.CustomerView2)
        Dim groups As String() = V.Customers.Where(Function(x) x.Tag <> "").Select(Function(x) x.Tag.ToUpper).Distinct.ToArray

        For Each C As Customer In Customers
            If C.Tag <> "" Then
                groupCount += 1
            End If

            If C.PreferedCustomer Then
                companyPinned.Add(New Customer.CustomerView2(C, V.User.ID))
            Else
                companyNotPinned.Add(New Customer.CustomerView2(C, V.User.ID))
            End If
        Next

        output.Add("pinned", companyPinned)
        output.Add("notpinned", companyNotPinned)
        output.Add("groups", groups)

        Return output
    End Function

    Private Shared Function CheckKYC() As kycView1
        Dim V As Visitor = SessionBasket.CurrentVisitor
        Dim U As User = V.User
        Dim C As Customer = V.ActiveCustomer

        If U.KYCBlockLevel = 2 OrElse (C IsNot Nothing AndAlso (C.kycBlockLevel = 2 OrElse C.MasterUserBlock = 2)) Then
            Throw New gsException("This account is blocked. Contact support for further assistance.")
        ElseIf C IsNot Nothing AndAlso C.MasterUserBlock = 1 Then
            Throw New gsException("This account is On-Hold. Contact support for further assistance.")
        ElseIf C IsNot Nothing AndAlso C.MasterUserID <> U.ID AndAlso (C.KYCMasterUserBlock = 1 OrElse C.kycBlockLevel = 1) Then
            Throw New gsException("This account is On-Hold. Additional verification is required.")
        End If

        If U.KYCBlockLevel > 0 OrElse (C IsNot Nothing AndAlso C.kycBlockLevel > 0) Then
            Dim KYC As KYC = Nothing
            Dim kycMode As eKYCMode
            Dim kycReason As String

            If U.KYCBlockLevel > 0 Then
                kycMode = eKYCMode.User
                kycReason = U.KYCBlockReason.ToString 'TODO translation
            Else
                kycMode = eKYCMode.Customer
                kycReason = C.kycBlockReason.ToString 'TODO translation
            End If

            Select Case kycMode
                Case eKYCMode.User
                    If U.KYCid <> 0 Then
                        KYC = SessionBasket.KYC(U.KYCid)
                    Else
                        Dim Id As Long = CLng(U.ID.ToString & C.ID.ToString) * -1
                        KYC = SessionBasket.KYC(Id)
                        U.KYCid = Id
                        KYC.ID = Id
                        KYC.UserID = U.ID
                        SessionBasket.CurrentVisitor.IsDirty = True
                        SessionBasket.Visitor = SessionBasket.CurrentVisitor
                    End If
                Case eKYCMode.Customer

                    'userID = U.ID
                    'customerID = C.ID
                    'customerName = C.Name

                    If C.KYCid <> 0 Then
                        KYC = SessionBasket.KYC(C.KYCid)
                    Else
                        Dim Id As Long = CLng(C.ID.ToString & U.ID.ToString) * -1
                        KYC = SessionBasket.KYC(Id)
                        C.KYCid = Id
                        KYC.ID = Id
                        KYC.UserID = U.ID
                        KYC.CustomerID = C.ID
                        SessionBasket.CurrentVisitor.IsDirty = True
                        SessionBasket.Visitor = SessionBasket.CurrentVisitor
                    End If
            End Select

            If KYC.SubmittedOn > KYC.ApproveDate AndAlso KYC.SubmittedOn > KYC.RejectDate AndAlso KYC.SubmittedOn > U.KYCBlockDate Then
                Throw New gsException("Verification information was submitted and awaiting review. If you need immediate assistance please contact us.")
            End If

            Return New kycView1(KYC) With {.customerName = C.Name}
        Else
            Return Nothing
        End If
    End Function

    'Private Shared Function CheckKYCaaa() As String
    '    Dim V As Visitor = SessionBasket.CurrentVisitor
    '    Dim U As User = V.User
    '    Dim C As Customer = V.ActiveCustomer
    '    Dim kycMode As eKYCMode


    '    If U.KYCBlockLevel = 2 OrElse (C IsNot Nothing AndAlso (C.kycBlockLevel = 2 OrElse C.MasterUserBlock = 2)) Then
    '        LoginShowError("This account is blocked. Contact support for further assistance.")
    '        altStylePage_wrp.Attributes("class") &= " login"
    '        Return False
    '    ElseIf C IsNot Nothing AndAlso C.MasterUserBlock = 1 Then
    '        LoginShowError("This account is On-Hold. Contact support for further assistance.")
    '        altStylePage_wrp.Attributes("class") &= " login"
    '        Return False
    '    ElseIf C IsNot Nothing AndAlso C.MasterUserID <> U.ID AndAlso (C.KYCMasterUserBlock = 1 OrElse C.kycBlockLevel = 1) Then
    '        LoginShowError("This account is On-Hold. Additional verification is required.")
    '        altStylePage_wrp.Attributes("class") &= " login"
    '        Return False
    '    End If


    '    If U.KYCBlockLevel > 0 OrElse (C IsNot Nothing AndAlso C.kycBlockLevel > 0) Then
    '        If U.KYCBlockLevel > 0 Then
    '            kycMode = eKYCMode.User
    '            kycReason.InnerHtml = U.KYCBlockReason.ToString 'TODO translation
    '            'LoginShowError(U.KYCBlockReason)
    '        Else
    '            kycMode = eKYCMode.Customer
    '            kycReason.InnerHtml = C.kycBlockReason.ToString 'TODO translation
    '            'LoginShowError(C.kycBlockReason)
    '        End If

    '        Select Case kycMode
    '            Case eKYCMode.User
    '                If U.KYCid <> 0 Then
    '                    KYC = SessionBasket.KYC(U.KYCid)
    '                Else
    '                    Dim Id As Long = CLng(U.ID.ToString & C.ID.ToString) * -1
    '                    KYC = SessionBasket.KYC(Id)
    '                    U.KYCid = Id
    '                    KYC.ID = Id
    '                    KYC.UserID = U.ID
    '                    SessionBasket.CurrentVisitor.IsDirty = True
    '                    SessionBasket.Visitor = SessionBasket.CurrentVisitor
    '                End If
    '            Case eKYCMode.Customer

    '                userID = U.ID
    '                customerID = C.ID
    '                customerName = C.Name

    '                If C.KYCid <> 0 Then
    '                    KYC = SessionBasket.KYC(C.KYCid)
    '                Else
    '                    Dim Id As Long = CLng(C.ID.ToString & U.ID.ToString) * -1
    '                    KYC = SessionBasket.KYC(Id)
    '                    C.KYCid = Id
    '                    KYC.ID = Id
    '                    KYC.UserID = U.ID
    '                    KYC.CustomerID = C.ID
    '                    SessionBasket.CurrentVisitor.IsDirty = True
    '                    SessionBasket.Visitor = SessionBasket.CurrentVisitor
    '                End If
    '        End Select

    '        If KYC.SubmittedOn > KYC.ApproveDate AndAlso KYC.SubmittedOn > KYC.RejectDate AndAlso KYC.SubmittedOn > U.KYCBlockDate Then
    '            LoginShowError("Verification information was submitted and awaiting review. If you need immediate assistance please contact us.")
    '            altStylePage_wrp.Attributes("class") &= " login"
    '            Return False
    '        End If

    '        kycPageTop.Visible = True

    '        kycTitle.Visible = kycPageTop.Visible
    '        kycReason.Visible = kycPageTop.Visible
    '        kycSteps.Visible = kycPageTop.Visible

    '        hKYCid.Value = KYC.ID

    '        Select Case kycMode
    '            Case eKYCMode.User
    '                lblTitle1.Visible = False
    '                divCustomer.Visible = False
    '                divDocBus.Visible = False
    '                divSignTitle.Visible = False
    '                hKYC.Value = "user"

    '            Case eKYCMode.Customer
    '                divUserAddress.Visible = False
    '                divBusiness.Visible = (C.BusinessAccountType > 0)
    '                divDocBus.Visible = (C.BusinessAccountType > 0)
    '                divSignTitle.Visible = (C.BusinessAccountType > 0)
    '                divSumSub.Visible = False
    '                kycSteps.Visible = False

    '                txtDOB.ReadOnly = True
    '                txtSSN.ReadOnly = True
    '                txtOccupation.ReadOnly = True
    '                txtGross.ReadOnly = True
    '                cboIncomeSource.Enabled = False
    '                If C.BusinessAccountType > 0 Then
    '                    hKYC.Value = "account"
    '                Else
    '                    hKYC.Value = "business"
    '                End If

    '        End Select

    '        mvLogin.ActiveViewIndex = eTab.KYC

    '        If KYC.CustomerID = 0 Then
    '            sumSubFlow = "basic-kyc" 'HARCODE FOR NOW, LATER IMPLEMENT SELFIE?
    '            'If KYC.ApproveDate > DateTime.MinValue Then
    '            '    sumSubFlow = "Selfie"
    '            'ElseIf KYC.RejectDate > DateTime.MinValue Then
    '            '    If KYC.RejectRequest <> "" Then
    '            '        sumSubFlow = "Selfie"
    '            '    Else
    '            '        sumSubFlow = "Selfie"
    '            '    End If
    '            'ElseIf KYC.RejectDate = DateTime.MinValue Then
    '            '    sumSubFlow = "basic-kyc"
    '            'End If
    '        End If

    '        If cboCountryUser.Items.Count = 0 Then
    '            Dim DS As DataSet = SessionBasket.Countries
    '            cboCountryUser.Items.Add(New ListItem("Choose a country", ""))
    '            cboCountryBus.Items.Add(New ListItem("Choose a country", ""))
    '            'cboCountryBank.Items.Add(New ListItem("Choose a country", ""))
    '            For Each R As DataRow In DS.Tables(0).Rows
    '                cboCountryUser.Items.Add(New ListItem(R("CountryName"), R("countryCode")))
    '                cboCountryBus.Items.Add(New ListItem(R("CountryName"), R("countryCode")))
    '                'cboCountryBank.Items.Add(New ListItem(R("CountryName"), R("countryCode")))
    '            Next



    '            txtFirst.Text = V.User.Fname
    '            txtLast.Text = V.User.Lname
    '            txtPhone.Text = V.User.Mobile
    '            cboPhoneCountry.SelectedValue = V.User.MobileCountryCode
    '            txtEmail.Text = V.User.Email

    '            If KYC.Dob > DateTime.MinValue Then txtDOB.Text = KYC.Dob.ToShortDateString
    '            If KYC.SsnID <> "" Then
    '                txtSSN.Text = "**** " & KYC.SSN
    '                txtSSN.ReadOnly = True
    '            End If

    '            If kycMode = eKYCMode.User OrElse KYC.BusinessAccountType = 0 Then
    '                cboCountryUser.SelectedValue = KYC.CountryCode
    '                If KYC.CountryCode <> "" Then
    '                    cboCountry_SelectedIndexChanged(cboCountryUser, EventArgs.Empty)
    '                End If
    '                txtAddress1User.Text = KYC.Address1
    '                txtAddress2User.Text = KYC.Address2
    '                txtCityUser.Text = KYC.City
    '                cboStateUser.Value = KYC.State
    '                txtPostalCodeUser.Text = KYC.PostalCode
    '            Else
    '                cboCountryBus.SelectedValue = KYC.CountryCode
    '                If KYC.CountryCode <> "" Then
    '                    cboCountry_SelectedIndexChanged(cboCountryBus, EventArgs.Empty)
    '                End If
    '                txtAddress1Bus.Text = KYC.Address1
    '                txtAddress2Bus.Text = KYC.Address2
    '                txtCityBus.Text = KYC.City
    '                cboStateBus.Value = KYC.State
    '                txtPostalCodeBus.Text = KYC.PostalCode
    '            End If


    '            txtLegalName.Text = KYC.LegalName
    '            cboCompanyType.SelectedValue = KYC.CompanyType.ToString.Replace("0", "")
    '            txtTaxID.Text = KYC.TaxID
    '            txtWebsite.Text = KYC.Website
    '            If KYC.BusinessDate > DateTime.MinValue Then txtBusinessDate.Text = KYC.BusinessDate.ToShortDateString
    '            cboPublicBusiness.SelectedValue = KYC.PublicBusiness.ToString.Replace("0", "")
    '            txtOwner.Text = Join(KYC.BeneficialOwners.ToArray, ",")

    '            'txtRouting.Text = KYC.BankRoutingNum
    '            'txtAccount.Text = KYC.BankAccountNum
    '            'txtNotes.Text = KYC.BankNotes
    '            txtFullName.Text = KYC.ElectronicSignature1
    '            txtJobTitle.Text = KYC.ElectronicSignature2

    '            txtOccupation.Text = KYC.Occupation
    '            If KYC.GrossIncome > 0 Then txtGross.Text = KYC.GrossIncome
    '            cboIncomeSource.SelectedIndex = KYC.IncomeSource
    '            For Each item In chkAccountPurpose.Items
    '                If ("," & KYC.AccountPurpose & ",").Contains("," & item.value & ",") Then
    '                    item.seleced = True
    '                End If
    '            Next
    '            cboDepositVolume.SelectedIndex = KYC.DepositVolume
    '            cboDepositNumber.SelectedIndex = KYC.DepositNumber
    '            cboWithdrawVolume.SelectedIndex = KYC.WithdrawVolume
    '            cboWithdrawNumber.SelectedIndex = KYC.WithdrawNumber
    '            txtOperatingAddress.Text = KYC.OperatingAddress


    '            If kycMode = eKYCMode.User AndAlso sumSubFlow <> "" Then
    '                Try
    '                    Dim countryR = SessionBasket.Countries.Tables(0).Select("countryCode='" & V.User.MobileCountryCode & "'")(0)

    '                    Dim appToken = ConfigurationManager.AppSettings.Item("sumSubToken")
    '                    Dim appSecret = ConfigurationManager.AppSettings.Item("subSubSecret")
    '                    Dim sumSubClient As SumSub.SumSubClient = New SumSub.SumSubClient(appToken, appSecret, ("0" = ConfigurationManager.AppSettings.Item("sumSubEnv")))

    '                    Dim userIDpass = V.User.ID
    '                    'userIDpass = 111112
    '                    sumSubToken = sumSubClient.GetAccessToken("uid" & userIDpass).Token
    '                Catch ex As Exception
    '                    LoginShowError(ex.ToString)
    '                    sumSubToken = "ERROR"
    '                    mvLogin.ActiveViewIndex = eTab.Login
    '                    Return False
    '                End Try

    '                sumSubURL = If(ConfigurationManager.AppSettings.Item("sumSubEnv") = 0, SumSub.SumSubClient._sumsubTestBaseUrl, SumSub.SumSubClient._sumsubProductionBaseUrl)
    '            ElseIf C.BusinessAccountType > 0 Then
    '                If Request("__EVENTTARGET") = "removeDoc" Then
    '                    KYC.Documents.Remove(KYC.Documents.FirstOrDefault(Function(x) x.ID = Request("__EVENTARGUMENT")))
    '                End If

    '                RenderDocuments(KYC)
    '            End If

    '            If KYC.ID <= 0 Then
    '                Dim oldID As Integer = KYC.ID
    '                KYC.Save(CN)

    '                If oldID < 0 Then
    '                    SessionBasket.KYC(oldID) = Nothing
    '                    If kycMode = eKYCMode.User Then
    '                        U.KYCid = KYC.ID
    '                    ElseIf kycMode = eKYCMode.Customer Then
    '                        U.KYCid = KYC.ID
    '                        C.KYCid = KYC.ID
    '                    End If
    '                    SessionBasket.CurrentVisitor.IsDirty = True
    '                    SessionBasket.Visitor = SessionBasket.CurrentVisitor
    '                End If
    '                SessionBasket.KYC(KYC.ID) = KYC
    '            End If
    '        End If


    '        If KYC.CustomerID = 0 Then
    '            If kycMode = eKYCMode.User AndAlso sumSubFlow <> "" AndAlso (KYC.RejectDate > DateTime.MinValue OrElse KYC.ApproveDate > DateTime.MinValue) Then
    '                butKYC_Click(Me, EventArgs.Empty)
    '            End If
    '        End If

    '        Return False
    '    End If

    '    Return True
    'End Function
End Class
