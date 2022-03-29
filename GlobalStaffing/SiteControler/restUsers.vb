Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Xml
Imports System.Xml.Serialization
Imports VaultClient

Public Class restUsers
    Public Const captchaAttempts As Integer = 1
    Const forceRegistation As String = "EtkjEzD3nTOL8q"

    Public Shared Function Login(Request As HttpRequestMessage, req As LoginInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim output As New LoginResult With {.errors = New List(Of DataItem)}
        Dim V As Visitor = SessionBasket.CurrentVisitor
        Dim softError As DataItem = Nothing
        Dim blockError As DataItem = Nothing
        Dim validationError As DataItem = Nothing

        If V.User IsNot Nothing AndAlso req.twoFA <> "" Then
            Dim mes As String = V.Authonticate2FA(CN, req.twoFA)
            If mes <> "" Then
                Dim bmes = BlockCheck(False, False, True, V.User.Mobile, V.User.Email, V.User.emailSecurityCode)
                If bmes = "" Then
                    validationError = New DataItem() With {.ID = "critical", .Value = mes}
                Else
                    blockError = New DataItem() With {.ID = "critical", .Value = bmes}
                End If
            Else
                If req.twoFAr Then
                    output.lad = Common.Encrypt(Now.ToString & "~" & V.IPAddress & "~" & V.User.FingerprintData("os") & "~" & V.User.FingerprintData("osVersion") & "~" & V.User.FingerprintData("browser") & "~" & V.User.FingerprintData("browserVersion") & "~" & V.User.FingerprintData("resolution"))
                End If
            End If
        End If

        If V.User IsNot Nothing AndAlso req.q1 > 0 Then
            Dim mes As String = V.SaveQuestionAnswers(CN, req.q1, req.a1, req.q2, req.a2, req.q3, req.a3)
            If mes <> "" Then
                validationError = New DataItem() With {.ID = "critical", .Value = mes}
            End If
        End If

        If blockError Is Nothing AndAlso validationError Is Nothing Then
            Dim attempts As List(Of DateTime) = SessionBasket.IpAddressLoginAttempts(V.IPAddress)
            If attempts.Count > captchaAttempts OrElse req.captcha <> "" Then
                If req.captcha = "" OrElse ReCaptchaClassGS.ValidateV3(req.captcha) = False Then 'Request.Form("g-Recaptcha-Response")
                    Dim mes = BlockCheck(True, False, False, "", "", "")
                    If mes = "" Then
                        softError = New DataItem() With {.ID = 10, .Value = LabelMgr.GetText(LabelMgr.eType.Err, "loginCaptcha")}
                    Else
                        blockError = New DataItem() With {.ID = "critical", .Value = mes}
                    End If
                End If
            End If
        End If

        If blockError Is Nothing AndAlso softError Is Nothing AndAlso validationError Is Nothing Then
            If String.IsNullOrWhiteSpace(req.passr) = False Then
                'user resetting forgot password
                Dim mes As String = V.ResetPassword(CN, req.passn, req)
                If mes <> "" Then
                    validationError = New DataItem() With {.ID = "critical", .Value = mes}
                End If
            ElseIf String.IsNullOrWhiteSpace(req.passn) = False Then
                'user setting new password
                Dim mes As String = V.ResetPassword(CN, req.passn, Nothing)
                If mes <> "" Then
                    validationError = New DataItem() With {.ID = "critical", .Value = mes}
                End If
            End If

            If req.tempData <> "" AndAlso req.tempData <> "" Then
                'user coming in first time with temporary link

                Dim userInfo = V.GetUserInfoFromString(CN, 1, req.tempData)

                Dim U As New User(userInfo("email"))
                Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "welcomeLink", 0, "Welcome", SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Skip, Questions:=siteCommon.eAuthenticateRequest.Skip, twoFA:=siteCommon.eAuthenticateRequest.Skip, Pin:=eAuthenticateRequest.Skip, Password:=eAuthenticateRequest.Skip, User:=U)
                output.authentication = auth
                If output.authentication.success = False Then
                    validationError = New DataItem() With {.ID = "critical", .Value = "Authentication needed or failed"}
                Else
                    Dim mes As String = V.ResetTempPassword(CN, req)
                    If mes <> "" Then
                        validationError = New DataItem() With {.ID = "critical", .Value = mes}
                    End If
                End If
            End If

            If req.emailAddress <> "" Then 'forgot password
                Dim DT = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@customerID", 0), New SqlParameter("@email", req.emailAddress)})
                If DT.Rows.Count > 0 Then
                    Dim Theme As Theme = SessionBasket.CurrentTheme("")
                    Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(V.IPAddress)
                    Dim R As DataRow = DT.Rows(0)

                    Dim link As String = "https://" & Theme.URL & "/login?reset=" & HttpUtility.UrlEncode(Common.Encrypt(Now.AddHours(1) & "," & R("id") & "," & R("username") & "," & req.emailAddress))
                    Dim subject As String
                    Dim body As String
                    subject = "Password reset request for " & Theme.Name & " account"
                    body = "<h3>Did you forget your password?</h3><h4><a href='" & link & "'>Click here</a> to change your password. This link is valid for 1 hour. The request was made from:</h4>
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
                                    " & If(R("emailSecurityCode").ToString <> "", "<p>Email Security Code: " & R("emailSecurityCode").ToString & "</p>", "")


                    Theme.SendEmail(req.emailAddress, subject, body, "")

                    validationError = New DataItem() With {.ID = "info", .Value = "Password Required"}
                End If
            ElseIf validationError Is Nothing AndAlso (V.User Is Nothing OrElse (String.IsNullOrWhiteSpace(req.userid) = False AndAlso V.User.Username.ToLower <> req.userid.ToLower)) Then
                Dim inviteData As String() = Nothing
                Dim inviteID As Integer = 0
                If String.IsNullOrWhiteSpace(req.inviteData) = False Then
                    Try
                        inviteData = Split(Common.Decrypt(HttpUtility.UrlDecode(req.inviteData)), ",")

                        Dim sessionInviteData As DataTable = SessionBasket.SessionData("inviteData")
                        If sessionInviteData IsNot Nothing AndAlso sessionInviteData.Rows(0)("id") = inviteData(1) Then
                            inviteID = inviteData(1)
                        ElseIf inviteData IsNot Nothing AndAlso inviteData.Length > 0 Then
                            Dim DT = DB.ExecuteDT(CN, "spGetUserInvite", New SqlParameter() {New SqlParameter("@id", inviteData(1))})
                            If DT.Rows(0)("expireDate") Is DBNull.Value OrElse CDate(DT.Rows(0)("expireDate")) > Now Then
                                inviteID = DT.Rows(0)("id")
                                SessionBasket.SessionData("inviteData") = DT
                            Else
                                validationError = New DataItem() With {.ID = "critical", .Value = "Invitation expired"}
                            End If
                        End If
                    Catch
                        validationError = New DataItem() With {.ID = "critical", .Value = "Invitation expired"}
                    End Try
                End If

                If validationError Is Nothing Then
                    softError = V.Login(CN, req.userid, req.pass, req.fingerprint, inviteID, req.lauc, req.lld, req.lad)
                    If softError.ID <> "" AndAlso softError.ID <> "1" Then
                        Dim mes = BlockCheck(False, True, False, softError.Value2, softError.Value3, softError.Value4)
                        If mes <> "" Then
                            blockError = New DataItem() With {.ID = "critical", .Value = mes}
                            softError = Nothing
                        End If
                    ElseIf softError.ID <> "" AndAlso softError.ID = "1" Then
                        Dim mes = BlockCheck(True, False, False, softError.Value2, softError.Value3, softError.Value4)
                        If mes <> "" Then
                            blockError = New DataItem() With {.ID = "critical", .Value = mes}
                            softError = Nothing
                        End If
                    ElseIf softError.ID = "" Then
                        softError = Nothing
                        If inviteID > 0 Then
                            SessionBasket.Users = Nothing
                        End If
                    End If
                End If
            End If
        End If


        If blockError Is Nothing AndAlso softError Is Nothing AndAlso validationError Is Nothing AndAlso V.User IsNot Nothing Then
            If V.authorizedDevice AndAlso V.deviceInvalidateDate > DateTime.MinValue AndAlso V.deviceInvalidateDate > V.authorizedDeviceDate Then
                V.authorizedDevice = False
                V.authorizedDeviceDate = DateTime.MinValue
                V.IsDirty = True
                SessionBasket.Visitor = V
            End If

            SessionBasket.IpAddressLoginAttempts(V.IPAddress) = Nothing

            output.lauc = Common.Encrypt(V.User.ID & "~" & 0)
            output.lld = Common.Encrypt(Now.ToString & "~" & V.User.ID)
            output.lad = Common.Encrypt(Now.ToString & "~" & V.IPAddress & "~" & V.User.FingerprintData("os") & "~" & V.User.FingerprintData("osVersion") & "~" & V.User.FingerprintData("browser") & "~" & V.User.FingerprintData("browserVersion") & "~" & V.User.FingerprintData("resolution"))

            If V.ActiveCustomer IsNot Nothing AndAlso String.IsNullOrEmpty(req.switchC) = False Then
                V.ActiveCustomer = Nothing
            End If

            If V.User.ResetPassRequired Then
                output.status = eLoginStatus.passReset
            ElseIf V.DeviceAuthorized = False Then
                output.status = eLoginStatus.need2fa
                output.data = V.Render2faCode
            ElseIf V.User.SecretQuestionsID = "" Then
                output.status = eLoginStatus.missingQuestions
                output.data = SecretQuestionList()
            ElseIf V.ActiveCustomer Is Nothing Then
                Dim selectedCustomer As Customer = Nothing
                If String.IsNullOrEmpty(req.switchC) = False Then
                    Try
                        Dim switchData = Split(Common.Decrypt(HttpUtility.UrlDecode(req.switchC)), ",")
                        Dim c As Integer = switchData(0),
                            d As DateTime = switchData(1)

                        Dim Cust As Customer = SessionBasket.CurrentVisitor.Customers.FirstOrDefault(Function(x) x.ID = c)
                        If Cust IsNot Nothing Then
                            If V.User.KYCBlockLevel = 2 OrElse (Cust IsNot Nothing AndAlso (Cust.kycBlockLevel = 2 OrElse Cust.MasterUserBlock = 2)) Then
                                output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Blocked by compliance"})
                                selectedCustomer = Nothing
                            ElseIf Cust IsNot Nothing AndAlso Cust.MasterUserBlock = 1 Then
                                output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Account Owner blocked by compliance"})
                                selectedCustomer = Nothing
                            ElseIf Cust IsNot Nothing AndAlso Cust.MasterUserID <> V.User.ID AndAlso (Cust.KYCMasterUserBlock = 1 OrElse Cust.kycBlockLevel = 1) Then
                                output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Account Owner blocked by compliance"})
                                selectedCustomer = Nothing
                            Else
                                selectedCustomer = Cust
                            End If
                        End If
                    Catch ex As Exception
                    End Try
                ElseIf req.customerID > 0 Then
                    selectedCustomer = V.Customers.FirstOrDefault(Function(x) x.ID = req.customerID)
                ElseIf V.Customers.Count = 1 Then
                    selectedCustomer = V.Customers(0)
                End If

                If selectedCustomer IsNot Nothing Then
                    output.lauc = Common.Encrypt(V.User.ID & "~" & selectedCustomer.ID)

                    V.ActiveCustomer = selectedCustomer
                    V.IsDirty = True
                    SessionBasket.Visitor = V

                    If V.SendSignInNotification(V.ActiveCustomer, eNotificationType.MasterUserAlert) = False Then
                        If V.User.NewDeviceUsed Then
                            V.SendSignInNotification(V.ActiveCustomer, eNotificationType.MasterUserCriticalAlert)
                        End If
                    End If

                    Try
                        Dim k As kycView1 = CheckKYC(False)
                        If k Is Nothing Then
                            output.lauc = Common.Encrypt(V.User.ID & "~" & V.ActiveCustomer.ID)
                            output.status = eLoginStatus.Success
                            If SessionBasket.WaitingURL = "" Then
                                output.waitingURL = "/"
                            Else
                                output.waitingURL = SessionBasket.WaitingURL
                            End If
                        Else
                            output.status = eLoginStatus.needKYC
                            output.data = k
                            output.lookup = KYCLookup()
                        End If
                    Catch ex As gsException
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = ex.Message})
                    End Try
                Else
                    output.status = eLoginStatus.chooseCustomer
                    output.data = restCommon.CustomerList(V.Customers)

                    If output.data("pinned").count = 0 AndAlso output.data("notpinned").count = 0 Then
                        Throw New gsException("Account is not available at this time")
                    End If
                End If
            ElseIf req.emailAddress <> "" Then
                output.status = eLoginStatus.Success
            ElseIf V.ActiveCustomer IsNot Nothing Then
                If V.SendSignInNotification(V.ActiveCustomer, eNotificationType.MasterUserAlert) = False Then
                    If V.User.NewDeviceUsed Then
                        V.SendSignInNotification(V.ActiveCustomer, eNotificationType.MasterUserCriticalAlert)
                    End If
                End If

                Try
                    Dim k As kycView1 = CheckKYC(False)
                    If k Is Nothing Then
                        output.lauc = Common.Encrypt(V.User.ID & "~" & V.ActiveCustomer.ID)
                        output.status = eLoginStatus.Success
                        If SessionBasket.WaitingURL = "" Then
                            output.waitingURL = "/"
                        Else
                            output.waitingURL = SessionBasket.WaitingURL
                        End If
                    Else
                        output.status = eLoginStatus.needKYC
                        output.data = k
                        output.lookup = KYCLookup()
                    End If
                Catch ex As gsException
                    output.errors.Add(New DataItem() With {.ID = "critical", .Value = ex.Message})
                End Try
            Else
                'do nothing
                output.status = eLoginStatus.Success
                'Throw New gsException("unexpected route")
            End If
        Else
            Dim list = SessionBasket.IpAddressLoginAttempts(V.IPAddress)

            If validationError Is Nothing Then
                list.Add(Now)
                SessionBasket.IpAddressLoginAttempts(V.IPAddress) = list

                If blockError Is Nothing AndAlso softError IsNot Nothing Then
                    output.captcha = True
                    output.errors.Add(softError)
                Else
                    output.errors.Add(blockError)
                    output.block = True
                End If

            ElseIf validationError.Value <> "Authentication needed or failed" Then
                output.errors.Add(validationError)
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

    Public Shared Function Logoff(Request As HttpRequestMessage, req As LogoffInput) As HttpResponseMessage
        If req.switch Then
            SessionBasket.CurrentVisitor.ActiveCustomer = Nothing
            SessionBasket.Visitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.Visitor
        Else
            'logoff
            SessionBasket.CurrentVisitor.User = Nothing
            SessionBasket.Visitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.Visitor
            SessionBasket.Visitor.RecordLogoff(req.lauc, req.lld)
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function GetKYC(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As New GetKycResult With {.errors = New List(Of DataItem)}

        Try
            Dim k As kycView1 = CheckKYC(True)
            If k Is Nothing Then
                output.status = eLoginStatus.Success
            Else
                output.status = eLoginStatus.needKYC
                output.data = k
                output.lookup = KYCLookup()
            End If
        Catch ex As gsException
            output.errors.Add(New DataItem() With {.ID = "critical", .Value = ex.Message})
        End Try

        Dim res As HttpResponseMessage = Request.CreateResponse(If(output.errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function Register(Request As HttpRequestMessage, req As RegisterInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim output As New RegisterResult With {.errors = New List(Of DataItem)}

        If req.registerKey <> forceRegistation AndAlso String.IsNullOrWhiteSpace(req.inviteData) Then
            output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Registration is not available"})
        End If
        If String.IsNullOrWhiteSpace(req.tempID) Then
            req.tempID = SessionBasket.RandomNumber(100, 99999999) * -1
        End If
        output.tempID = req.tempID

        If output.errors.Count = 0 Then
            Select Case req.wizardStep
                Case eRegisterStep.Start
                    output.terms = SessionBasket.CurrentTheme("").Terms
                    output.privacy = SessionBasket.CurrentTheme("").Privacy
                Case eRegisterStep.VerifyCaptcha
                    Dim V As Visitor = SessionBasket.CurrentVisitor
                    Dim attempts As List(Of DateTime) = SessionBasket.IpAddressLoginAttempts(V.IPAddress)
                    If req.captcha = "" OrElse ReCaptchaClassGS.ValidateV3(req.captcha) = False Then 'Request.Form("g-Recaptcha-Response")
                        Dim mes = BlockCheck(True, False, False, "", "", "")
                        If mes = "" Then
                            'soft error
                            Dim list = SessionBasket.IpAddressLoginAttempts(V.IPAddress)
                            list.Add(Now)
                            SessionBasket.IpAddressLoginAttempts(V.IPAddress) = list
                            output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Captcha didn't match"})
                        Else
                            'block error
                            output.errors.Add(New DataItem() With {.ID = "critical", .Value = "You were temporary blocked"})
                        End If
                    End If
            End Select
        End If

        Dim inviteData As String() = Nothing
        Dim inviteDT As DataTable = Nothing
        Dim inviteID As Integer = 0
        If req.inviteData <> "" Then
            Try
                inviteData = Split(Common.Decrypt(HttpContext.Current.Server.UrlDecode(req.inviteData)), ",")

                Dim sessionInviteData As DataTable = SessionBasket.SessionData("inviteData")
                If sessionInviteData IsNot Nothing AndAlso sessionInviteData.Rows(0)("id") = inviteData(1) Then
                    inviteDT = sessionInviteData
                    inviteID = inviteData(1)
                ElseIf inviteData IsNot Nothing AndAlso inviteData.Length > 0 Then
                    inviteDT = DB.ExecuteDT(CN, "spGetUserInvite", New SqlParameter() {New SqlParameter("@id", inviteData(1))})
                    If inviteDT.Rows(0)("expireDate") Is DBNull.Value OrElse CDate(inviteDT.Rows(0)("expireDate")) > Now Then
                        inviteID = inviteDT.Rows(0)("id")
                        SessionBasket.SessionData("inviteData") = inviteDT
                    Else
                        Throw New gsException("Expired")
                    End If
                End If
            Catch
                output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Invitation expired"})
            End Try
        End If

        If output.errors.Count = 0 Then
            Select Case req.wizardStep
                Case eRegisterStep.VerifyCaptcha

                    output.questions = SecretQuestionList()

                    If inviteDT IsNot Nothing Then
                        output.emailAddress = inviteDT.Rows(0)("emailAddress").ToString
                        output.firstName = inviteDT.Rows(0)("fname").ToString
                        output.lastName = inviteDT.Rows(0)("lname").ToString
                    End If

                Case eRegisterStep.VerifyRegistrationInfo, eRegisterStep.Register
                    Dim isCheckUser As Boolean = True
                    Dim isCheckEmail As Boolean = True
                    Dim isCheckPhone As Boolean = True

                    If req.wizardStep = eRegisterStep.Register Then
                        Dim savedReq As RegisterInputForBasket = SessionBasket.SessionData("regisration-" & req.tempID) 'saved from VerifyRegistrationInfo step
                        If savedReq IsNot Nothing Then
                            If savedReq.phone = req.phone Then isCheckPhone = False
                            If savedReq.emailAddress = req.emailAddress Then isCheckEmail = False
                            If savedReq.username = req.username Then isCheckUser = False
                        End If
                    End If

                    If String.IsNullOrWhiteSpace(req.firstName) Then output.errors.Add(New DataItem() With {.ID = "critical", .Value = "First Name cannot be blank"})
                    If String.IsNullOrWhiteSpace(req.lastName) Then output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Last Name cannot be blank"})
                    If String.IsNullOrWhiteSpace(req.emailAddress) Then output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Email Address cannot be blank"})
                    If String.IsNullOrWhiteSpace(req.phone) OrElse String.IsNullOrWhiteSpace(req.phoneCountry) Then output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Valid mobile phone number is required"})
                    If String.IsNullOrWhiteSpace(req.password) Then output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Password cannot be blank"})
                    If Common.ValidatePassword(req.password) = False Then output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Password must be at least 8 characters long and include at least one Upper Case, one Lower Case, and one Digit"})
                    If Len(req.username) < 4 Then output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Username must be at least 4 characters long"})
                    If req.username.ToLower = req.emailAddress.ToLower Then output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Username cannot be your email address"})
                    If req.username.ToLower = req.lastName.ToLower Then output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Username cannot be your last name"})
                    If req.username.ToLower = req.firstName.ToLower Then output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Username cannot be your first name"})

                    If req.q1 <= 0 OrElse String.IsNullOrWhiteSpace(req.a1) Then output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Secret Question 1 is required", .Value2 = "q"})
                    If req.q2 <= 0 OrElse String.IsNullOrWhiteSpace(req.a2) Then output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Secret Question 2 is required", .Value2 = "q"})
                    If req.q3 <= 0 OrElse String.IsNullOrWhiteSpace(req.a1) Then output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Secret Question 3 is required", .Value2 = "q"})

                    Dim KYC As KYC = SessionBasket.KYC(req.tempID) 'make sure KYC object is ready for use

                    If (isCheckUser OrElse isCheckEmail OrElse isCheckPhone) AndAlso output.errors.Count = 0 Then
                        Dim userCheck As String = CheckUser(req.username, req.phone, req.emailAddress)
                        If userCheck <> "" Then
                            If userCheck.Contains("Username") Then
                                output.username = Left(req.firstName, 3).Trim & Left(req.lastName, 3).Trim & KYC.RandomCode(False)
                            End If
                            output.errors.Add(New DataItem() With {.ID = "critical", .Value = userCheck})
                        End If
                    End If

                    If isCheckEmail AndAlso output.errors.Count = 0 Then
                        Dim emailCheck As String = CheckEmail(req.emailAddress)
                        If emailCheck <> "" Then
                            output.errors.Add(New DataItem() With {.ID = "critical", .Value = emailCheck})
                        End If
                    End If

                    If isCheckPhone AndAlso output.errors.Count = 0 Then
                        Dim phoneInfo = siteKyc.GetPhoneNumberDetails(req.phoneCountry, req.phone, "")
                        If phoneInfo.ErrorText <> "" Then
                            output.errors.Add(New DataItem() With {.ID = "critical", .Value = phoneInfo.ErrorText})
                        Else
                            KYC.EmailAddress = req.emailAddress
                            KYC.MobileCountryCode = req.phoneCountry
                            KYC.Mobile = req.phone
                            SessionBasket.KYC(req.tempID) = KYC

                            output.phoneDetails = phoneInfo
                        End If
                    End If

                    If output.errors.Count = 0 AndAlso req.wizardStep = eRegisterStep.Register Then
                        If KYC.EmailVerificationCode = req.emailCode AndAlso KYC.VerificationDate.AddMinutes(15) > Now Then
                            'passed
                        Else
                            output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Email Verification code is incorrect"})
                        End If
                        If KYC.MobileVerificationCode = req.smsCode AndAlso KYC.VerificationDate.AddMinutes(15) > Now Then
                            'passed
                        Else
                            output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Mobile Verification code is incorrect"})
                        End If
                    End If

                    If output.errors.Count = 0 Then

                        If req.wizardStep = eRegisterStep.VerifyRegistrationInfo Then
                            SessionBasket.SessionData("regisration-" & req.tempID) = req.GetObjectForBasket
                            siteKyc.VerifyStart(req.tempID, "emailphone")

                        ElseIf req.wizardStep = eRegisterStep.Register Then
                            Dim customerId As Integer = 0

                            Dim questions As New List(Of DataItem)
                            Dim U As New User
                            questions.Add(New DataItem() With {.ID = req.q1, .Value = req.a1})
                            questions.Add(New DataItem() With {.ID = req.q2, .Value = req.a2})
                            questions.Add(New DataItem() With {.ID = req.q3, .Value = req.a3})
                            U.SecretQuestions = questions

                            If inviteDT IsNot Nothing Then
                                Dim R As DataRow = inviteDT.Rows(0)
                                customerId = R("customerID")

                                Dim params As New List(Of SqlParameter)
                                params.Add(New SqlParameter("@id", -1))
                                params.Add(New SqlParameter("@operatorUserID", R("createBy")))
                                params.Add(New SqlParameter("@customerID", R("customerID")))
                                params.Add(New SqlParameter("@allowTransfer", Convert.ToInt16(R("AllowTransfer"))))
                                params.Add(New SqlParameter("@allowProfiles", Convert.ToInt16(R("AllowProfiles"))))
                                params.Add(New SqlParameter("@AllowRecipient", Convert.ToInt16(R("AllowRecipient"))))
                                params.Add(New SqlParameter("@allowInvoices", Convert.ToInt16(R("AllowInvoices"))))
                                params.Add(New SqlParameter("@allowUsers", Convert.ToInt16(R("AllowUsers"))))
                                params.Add(New SqlParameter("@allowDepositSchedule", Convert.ToInt16(R("AllowDepositSchedule"))))

                                params.Add(New SqlParameter("@username", req.username))
                                params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(req.password, Common.Key)))
                                params.Add(New SqlParameter("@fname", req.firstName.Trim))
                                params.Add(New SqlParameter("@lname", req.lastName.Trim))
                                params.Add(New SqlParameter("@emailAddress", req.emailAddress.Trim))
                                params.Add(New SqlParameter("@secretQuestionsID", U.SecretQuestionsID))
                                params.Add(New SqlParameter("@emailAddressVerified", 1))
                                params.Add(New SqlParameter("@phoneMobileVerified", 1))
                                If req.phoneCountry <> "" Then params.Add(New SqlParameter("@phoneMobileCountryCode", req.phoneCountry))
                                params.Add(New SqlParameter("@phoneMobileCarrier", Left(req.phoneDetails.CarrierName, 50)))
                                params.Add(New SqlParameter("@phoneMobile", req.phone.Replace(" ", "").Replace("(", "").Replace(")", "").Replace("-", "").Trim))

                                Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveUser", params.ToArray)
                                Dim ID As Integer = DT.Rows(0).Item("id") 'refresh if new record

                            Else
                                CreateNewCustomer(req.username, req.password, req.firstName, req.lastName, req.emailAddress, U.SecretQuestionsID, req.phoneCountry, req.phone, req.phoneDetails.CarrierName, True, "", "")
                            End If

                            'clean up
                            If inviteID > 0 Then
                                DB.ExecuteDT(CN, "spSaveUserInvite", New SqlParameter() {New SqlParameter("@id", inviteID)})  'delete invite

                                If customerId > 0 Then
                                    Try
                                        Dim Theme As Theme = SessionBasket.CurrentTheme("")
                                        Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(SessionBasket.CurrentVisitor.IPAddress)
                                        Dim masterMobile As String = SessionBasket.SMSNotifications(customerId, eNotificationType.MasterUserAlert)
                                        If masterMobile <> "" Then
                                            Dim text As String = req.firstName.Trim & " " & req.lastName.Trim & " accepted invitation to your " & Theme.Name & " account. Location: " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated). IP: " & SessionBasket.CurrentVisitor.IPAddress

                                            Theme.SendSMS(masterMobile, text)
                                        End If

                                        Dim masterEmail As String = SessionBasket.EmailNotifications(customerId, eNotificationType.MasterUserAlert)
                                        If masterEmail <> "" Then
                                            Dim subject As String = "Invitation to your " & Theme.Name & " account was accepted"
                                            Dim body As String = "<h4>" & req.firstName.Trim & " " & req.lastName.Trim & " accepted invitation to your " & Theme.Name & " account:</h4>
                                                    <ul>
                                                        <li><b>Username:</b> " & req.username & "</li>
                                                        <li><b>Location:</b> " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated)</li>
                                                        <li><b>IP address:</b> " & SessionBasket.CurrentVisitor.IPAddress & "</li>
                                                    </ul>
                                                    <p>If you don't recognize this activity, we recommend that you <a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>change your password</a> immediately to secure your account.</p>
                                                    <br>
                                                    <p>
                                                    </p><center>
                                                        <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                                        </center>
                                                    <p></p>"

                                            Theme.SendEmail(masterEmail, subject, body, "")
                                        End If
                                    Catch ex As Exception
                                        SessionBasket.CurrentVisitor.LogError("login.butRegister", ex.ToString)
                                    End Try
                                End If
                            End If


                        End If
                    End If
            End Select
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(output.errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function CreateNewCustomer(Username As String, Password As String, FirstName As String, LastName As String, EmailAddress As String, SecretQuestionsID As String, PhoneCountry As String, PhoneNumber As String, PhoneCarrierName As String, VerificationComplete As Boolean, ThemeUrl As String, CustomerPrefix As String) As siteUsers.NewCustomerInfo
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        If String.IsNullOrWhiteSpace(FirstName) Then Throw New gsException("First Name cannot be blank")
        If String.IsNullOrWhiteSpace(LastName) Then Throw New gsException("Last Name cannot be blank")
        If String.IsNullOrWhiteSpace(EmailAddress) Then Throw New gsException("Email Address cannot be blank")
        If String.IsNullOrWhiteSpace(PhoneNumber) OrElse String.IsNullOrWhiteSpace(PhoneCountry) Then Throw New gsException("Valid mobile phone number is required")
        If String.IsNullOrWhiteSpace(Password) Then Throw New gsException("Password cannot be blank")
        If Common.ValidatePassword(Password) = False Then Throw New gsException("Password must be at least 8 characters long and include at least one Upper Case, one Lower Case, and one Digit")
        If Len(Username) < 4 Then Throw New gsException("Username must be at least 4 characters long")

        If String.IsNullOrEmpty(PhoneCarrierName) Then
            Dim phoneInfo = siteKyc.GetPhoneNumberDetails(PhoneCountry, PhoneNumber, ThemeUrl)
            If phoneInfo.ErrorText <> "" Then
                Throw New gsException(phoneInfo.ErrorText)
            Else
                PhoneCarrierName = Left(phoneInfo.CarrierName, 50)
            End If
        End If

        Dim emailCheck As String = CheckEmail(EmailAddress)
        If emailCheck <> "" Then
            Throw New gsException(emailCheck)
        End If

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", -1))
        params.Add(New SqlParameter("@operatorUserID", DBNull.Value))
        params.Add(New SqlParameter("@customerID", DBNull.Value))

        params.Add(New SqlParameter("@username", Username))
        params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(Password, Common.Key)))
        params.Add(New SqlParameter("@fname", FirstName.Trim))
        params.Add(New SqlParameter("@lname", LastName.Trim))
        params.Add(New SqlParameter("@emailAddress", EmailAddress.Trim))
        If String.IsNullOrEmpty(SecretQuestionsID) = False Then
            params.Add(New SqlParameter("@secretQuestionsID", SecretQuestionsID))
        End If
        If VerificationComplete Then
            params.Add(New SqlParameter("@emailAddressVerified", 1))
            params.Add(New SqlParameter("@phoneMobileVerified", 1))
        End If
        If PhoneCountry <> "" Then params.Add(New SqlParameter("@phoneMobileCountryCode", PhoneCountry))
        params.Add(New SqlParameter("@phoneMobileCarrier", PhoneCarrierName))
        params.Add(New SqlParameter("@phoneMobile", PhoneNumber.Replace(" ", "").Replace("(", "").Replace(")", "").Replace("-", "").Trim))
        If CustomerPrefix <> "" Then params.Add(New SqlParameter("@returnExisting", 1))

        Dim DT As DataTable
        Try
            DT = DB.ExecuteDT(CN, "spSaveUser", params.ToArray)
        Catch ex As Exception When ex.ToString.Contains("already exists")
            Throw New gsException(ex.InnerException.Message)
        End Try
        Dim ID As Integer = DT.Rows(0).Item("id") 'refresh if new record
        If ID <= 0 Then
            IO.File.AppendAllText("c:\log\userRegisterError.txt", Now & " - " & DB.ConvertToString("spSaveUser", params.ToArray) & vbCrLf)
            Throw New gsException("User wasn't saved")
        End If

        Dim customerInfo = siteUsers.CreateNewCustomer("0xDdE504d0d6111c445199aA25e044691cfB6a720e", "", "", ID, CustomerPrefix & (" " & FirstName.Trim & " " & LastName.Trim).Trim, 0, 0, 0, "", ThemeUrl)

        Dim Theme = SessionBasket.CurrentTheme(ThemeUrl)
        Dim link As String = "https://" & Theme.URL & "/login?temp=" & HttpUtility.UrlEncode(Common.Encrypt(Now.AddDays(1) & "," & ID & "," & username & "," & Password & "," & EmailAddress.Trim))
        customerInfo.tempLoginUrl = link

        Return customerInfo
    End Function

    Public Shared Function SaveNFTWithdrawAmount(Request As HttpRequestMessage, req As SaveNFTWithdrawAmountInput) As HttpResponseMessage
        Dim NFT = SessionBasket.NFTs().FirstOrDefault(Function(x) x.id = req.nftID)
        NFT.harvestList(0).minimalPaymentAmount = req.amount

        Using client = New HttpClient
            Dim url = "http://199.19.74.152:8002/ViaBtcService/rest/UpdateMinimalPayment"
            Dim payload = "{""request"": {""ApiKey"": """ & NFT.harvestList(0).apiKey & """,""SubAccountId"": " & NFT.harvestList(0).userID & ",""MinimalPaymentAmount"": """ & req.amount & """}}"

            Dim reqH = New HttpRequestMessage(HttpMethod.Post, url) With {
                                        .Content = New StringContent(payload, Text.Encoding.UTF8, "application/json")
                                    }

            Try
                Dim resH = System.Threading.Tasks.Task.Run(Async Function() Await client.SendAsync(reqH).ConfigureAwait(False)).GetAwaiter.GetResult
            Catch ex As Net.WebException
                Dim sr As New IO.StreamReader(ex.Response.GetResponseStream())
                Throw New Exception(sr.ReadToEnd)
            End Try
        End Using


        Dim xmlserializer = New XmlSerializer(GetType(List(Of NFTHarvestData)))
        Dim xml = ""
        Dim emptyNamespaces = New XmlSerializerNamespaces({XmlQualifiedName.Empty})
        Using strignWriter = New IO.StringWriter
            Dim writerSettings = New XmlWriterSettings() With {.Indent = False, .OmitXmlDeclaration = True}
            Using writer = XmlWriter.Create(strignWriter, writerSettings)
                xmlserializer.Serialize(writer, NFT.harvestList, emptyNamespaces)
                xml = strignWriter.ToString()
            End Using
        End Using

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", req.nftID))
        params.Add(New SqlParameter("@harvestData", xml))

        Dim output As New SaveNFTResult
        Dim DT = DB.ExecuteDT(CN, "spSaveNFT", params.ToArray, True)
        output.id = DT.Rows(0).Item("id")

        SessionBasket.NFTs = Nothing

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function SaveNFT(req As SaveNFTInput) As SaveNFTResult
        If req.id <= 0 Then
            Throw New gsException("ID required")
        End If
        If req.harvestData Is Nothing Then
            Throw New gsException("harvest data required")
        End If
        If req.harvestData.FirstOrDefault(Function(x) x.accessKey = "" OrElse x.userID = "" OrElse x.type = eNFTHarvestDataType.None) IsNot Nothing Then
            Throw New gsException("invalid harvest data")
        End If

        Dim xmlserializer = New XmlSerializer(GetType(List(Of NFTHarvestData)))
        Dim xml = ""
        Dim emptyNamespaces = New XmlSerializerNamespaces({XmlQualifiedName.Empty})
        Using strignWriter = New IO.StringWriter
            Dim writerSettings = New XmlWriterSettings() With {.Indent = False, .OmitXmlDeclaration = True}
            Using writer = XmlWriter.Create(strignWriter, writerSettings)
                xmlserializer.Serialize(writer, req.harvestData, emptyNamespaces)
                xml = strignWriter.ToString()
            End Using
        End Using

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", req.id))
        params.Add(New SqlParameter("@harvestData", xml))

        Dim output As New SaveNFTResult
        Dim DT = DB.ExecuteDT(CN, "spSaveNFT", params.ToArray, True)
        output.id = DT.Rows(0).Item("id")

        Return output
    End Function
    Public Shared Function GetNFTDocument(Request As HttpRequestMessage, req As GetNFTDocumentInput) As HttpResponseMessage
        Dim NFT = SessionBasket.NFTs().FirstOrDefault(Function(X) X.id = req.id)

        If req.type = eNFTDocumentType.LegalContract Then
            Dim filename As String = ConfigurationManager.AppSettings.Item("nftContractPath") & NFT.name & "." & NFT.id & ".pdf"
            Dim content = Convert.ToBase64String(IO.File.ReadAllBytes(filename))

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            res.Content = New StringContent(content)
            Return res
        Else
            Throw New gsException("invalid request")
        End If
    End Function

    Public Shared Function MintNFT(req As MintNFTInput) As MintNFTResult
        Try
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)
            Dim dtOwners As DataTable
            Dim output As New MintNFTResult With {.owners = New List(Of NFTOwner2)}
            Dim coinCode As String = "BTC"
            Dim network As String = "BTC"

            Dim DT As DataTable
            'validation
            If req.assets.Count = 0 OrElse req.assets.FirstOrDefault(Function(x) x.SerialNumber = "" OrElse x.minerPower = 0 OrElse x.minerName = "" OrElse x.Name = "") IsNot Nothing Then
                Throw New gsException("One or more assets is not valid")
            End If
            If String.IsNullOrWhiteSpace(req.name) OrElse req.name = "" Then
                Throw New gsException("Name is not valid")
            End If
            If req.legalAgreementPDF Is Nothing OrElse req.legalAgreementPDF.Length = 0 Then
                Throw New gsException("Agreement is required")
            End If
            If req.nftType = 0 Then
                Throw New gsException("NFT Type is required")
            End If
            If req.startDate = DateTime.MinValue Then
                Throw New gsException("Start Date is required")
            End If
            'If req.vendorFee Is Nothing OrElse req.vendorFee.Count = 0 Then
            '    Throw New gsException("Management Fees are missing")
            'End If

            params.Add(New SqlParameter("@serialNumbers", Join(req.assets.Select(Function(x) x.SerialNumber).ToArray, ",")))
            Dim dsNFT = DB.ExecuteDS(CN, "spGetNFT", params.ToArray)
            dsNFT.Tables(0).TableName = "nft"
            dsNFT.Tables(1).TableName = "details"
            dsNFT.Tables(2).TableName = "customer"
            If dsNFT.Tables("details").Rows.Count > 0 AndAlso dsNFT.Tables("nft")(0)("tokenID").ToString <> "" Then
                Throw New gsException("One or more serial numbers already belong to another NFT")
            End If



            'find existing customers
            params.Clear()
            params.Add(New SqlParameter("@emailList", Join(req.owners.Select(Function(x) x.emailAddress).ToArray, ",")))
            params.Add(New SqlParameter("@customerIDs", Join(req.owners.Select(Function(x) x.customerID.ToString).ToArray, ",")))
            dtOwners = DB.ExecuteDT(CN, "spGetCustomerByEmail", params.ToArray)
            If dtOwners.Select("customerID is null").Count > 0 Then
                Throw New gsException("One or more email cannot be mapped")
            ElseIf dtOwners.Rows.Count <> req.owners.Count Then
                Throw New gsException("One or more email cannot be mapped")
            ElseIf dtOwners.Rows.Count = 0 Then
                Throw New gsException("No email to map")
            End If
            For Each O In req.owners
                Dim rows = dtOwners.Select("customerID=" & O.customerID & " and email='" & O.emailAddress & "'")
                If rows.Count <> 1 Then
                    Throw New gsException("One or more email cannot be mapped due to conflict")
                End If
            Next

            Dim ids As String() = dtOwners.Rows.Cast(Of DataRow).Select(Function(x) x("customerID").ToString).Distinct.ToArray
            Dim names As String() = dtOwners.Rows.Cast(Of DataRow).Select(Function(x) x("name").ToString).Distinct.ToArray

            'create Cochain deposit wallet
            If dsNFT.Tables("nft").Rows.Count = 0 OrElse dsNFT.Tables("nft")(0)("bankID").ToString = "" Then
                For Each A In req.assets.Where(Function(x) x.MinerName <> "" AndAlso x.MinerName.IndexOf(".") > 0)
                    A.MinerName = Split(A.MinerName, ".")(1) 'remove Username
                Next

                Dim xmlserializerA = New XmlSerializer(GetType(List(Of NFTAsset)))
                Dim xmlDetails = ""
                Dim xmlFees = ""
                Dim emptyNamespaces = New XmlSerializerNamespaces({XmlQualifiedName.Empty})
                Using strignWriter = New IO.StringWriter
                    Dim writerSettings = New XmlWriterSettings() With {.Indent = False, .OmitXmlDeclaration = True}
                    Using writer = XmlWriter.Create(strignWriter, writerSettings)
                        xmlserializerA.Serialize(writer, req.assets, emptyNamespaces)
                        xmlDetails = strignWriter.ToString()
                    End Using
                End Using
                If req.vendorFee IsNot Nothing Then
                    Dim xmlserializerF = New XmlSerializer(GetType(List(Of NFTFeeDetail)))
                    Using strignWriter = New IO.StringWriter
                        Dim writerSettings = New XmlWriterSettings() With {.Indent = False, .OmitXmlDeclaration = True}
                        Using writer = XmlWriter.Create(strignWriter, writerSettings)
                            xmlserializerF.Serialize(writer, req.vendorFee, emptyNamespaces)
                            xmlFees = strignWriter.ToString()
                        End Using
                    End Using
                End If

                Dim depositWallet As WalletBasket
                Dim coin = New CryptoCoin() With {.CoinCode = coinCode, .Network = network}
                depositWallet = WalletPoolMgr.GetWalletsAsync(coin).GetAwaiter.GetResult
                output.depositAddress = depositWallet.Address

                coin = New CryptoCoin() With {.CoinCode = "ETH", .Network = "ETH"}
                Dim bbWallet As WalletBasket = WalletPoolMgr.GetWalletsAsync(coin).GetAwaiter.GetResult

                params.Clear()
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", dtOwners.Rows(0)("masterCustomerID")))
                params.Add(New SqlParameter("@groupID", DBNull.Value))
                params.Add(New SqlParameter("@name", "nft " & Left(Join(names, ","), 100)))
                params.Add(New SqlParameter("@SecretKeyID", depositWallet.EncodedKey))
                params.Add(New SqlParameter("@BankID", depositWallet.Address))
                params.Add(New SqlParameter("@BankName", coinCode))
                params.Add(New SqlParameter("@network", network))
                params.Add(New SqlParameter("@ClearGas", eChoice.No))
                params.Add(New SqlParameter("@UseIntermediate", eChoice.No))
                params.Add(New SqlParameter("@locked", 1))
                params.Add(New SqlParameter("@lockedType", eAppLockType.NftDeposit))
                params.Add(New SqlParameter("@tag", "nft-" & Join(ids, ",")))
                params.Add(New SqlParameter("@bbwallet", bbWallet.Address))
                params.Add(New SqlParameter("@bbSecretKeyID", bbWallet.EncodedKey))
                DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
                Dim appID As Integer = DT.Rows(0).Item("id")

                params.Clear()
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", dtOwners.Rows(0)("masterCustomerID")))
                params.Add(New SqlParameter("@typeID", eAccountType.InternalUse))
                params.Add(New SqlParameter("@name", "nft payout - " & Left(Join(names, ","), 100)))
                params.Add(New SqlParameter("@appID", appID))
                params.Add(New SqlParameter("@favorite ", 0))
                DT = DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)

                params.Clear()
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@depostAppID", appID))
                params.Add(New SqlParameter("@type", req.nftType))
                params.Add(New SqlParameter("@name", req.name))
                params.Add(New SqlParameter("@details", xmlDetails))
                params.Add(New SqlParameter("@vendorFees", xmlFees))
                params.Add(New SqlParameter("@bbWallet", bbWallet.Address))
                params.Add(New SqlParameter("@coinCode", coinCode))
                params.Add(New SqlParameter("@startDate", req.startDate))
                params.Add(New SqlParameter("@locationName", req.locationName))
                params.Add(New SqlParameter("@locationCost", req.locationCost))
                DT = DB.ExecuteDT(CN, "spSaveNFT", params.ToArray, True)

                output.nftID = DT.Rows(0)("id")

                params.Clear()
                params.Add(New SqlParameter("@id", output.nftID))
                dsNFT = DB.ExecuteDS(CN, "spGetNFT", params.ToArray)
                dsNFT.Tables(0).TableName = "nft"
                dsNFT.Tables(1).TableName = "details"
                dsNFT.Tables(2).TableName = "customer"
            Else
                output.depositAddress = dsNFT.Tables("nft")(0)("bankID").ToString
                output.nftID = dsNFT.Tables("nft")(0)("id")
            End If



            'create nft holder wallet for each customer
            For Each O In req.owners
                Dim owner As New NFTOwner2 With {.customerID = O.customerID, .emailAddress = O.emailAddress}
                Dim R = dtOwners.Select("customerID=" & O.customerID & " and email='" & O.emailAddress & "'")(0)

                Dim nftStorageApp
                Dim appID As Integer
                If Common.ConvertInteger(R("nftID")) = 0 Then
                    Dim Coin = New CryptoCoin() With {.CoinCode = "ETH", .Network = "ETH"}
                    Dim newWallet As WalletBasket = WalletPoolMgr.GetWalletsAsync(Coin).GetAwaiter.GetResult

                    params.Clear()
                    params.Add(New SqlParameter("@id", -1))
                    params.Add(New SqlParameter("@customerID", R("CustomerID")))
                    params.Add(New SqlParameter("@groupID", DBNull.Value))
                    params.Add(New SqlParameter("@name", "Asset Storage"))
                    params.Add(New SqlParameter("@SecretKeyID", newWallet.EncodedKey))
                    params.Add(New SqlParameter("@BankID", newWallet.Address))
                    params.Add(New SqlParameter("@bbwallet", newWallet.Address))
                    params.Add(New SqlParameter("@bbSecretKeyID", newWallet.EncodedKey))
                    params.Add(New SqlParameter("@BankName", ""))
                    params.Add(New SqlParameter("@network", ""))
                    params.Add(New SqlParameter("@ClearGas", eChoice.No))
                    params.Add(New SqlParameter("@UseIntermediate", eChoice.No))
                    params.Add(New SqlParameter("@locked", 1))
                    params.Add(New SqlParameter("@lockedType", eAppLockType.NftStorage))
                    params.Add(New SqlParameter("@tag", "asset"))
                    DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
                    appID = DT.Rows(0)("id")

                    params.Clear()
                    params.Add(New SqlParameter("@id", -1))
                    params.Add(New SqlParameter("@customerID", R("CustomerID")))
                    params.Add(New SqlParameter("@typeID", eAccountType.StorageWallet))
                    params.Add(New SqlParameter("@name", "Asset Storage"))
                    params.Add(New SqlParameter("@appID", appID))
                    params.Add(New SqlParameter("@favorite ", 1))
                    DT = DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)

                    SessionBasket.Apps(R("CustomerID")) = Nothing

                    nftStorageApp = SessionBasket.Apps(R("CustomerID")).Select("id = " & appID)(0)
                Else
                    nftStorageApp = SessionBasket.Apps(R("CustomerID")).Select("id = " & R("nftID"))(0)
                End If
                owner.storageAddress = nftStorageApp("bbWallet").ToString
                owner.ownership = O.ownershipPercent

                output.owners.Add(owner)

                'save nft mapping
                If dsNFT.Tables("customer").Select("customerID = " & R("CustomerID")).Count = 0 Then
                    params.Clear()
                    params.Add(New SqlParameter("@id", -1))
                    params.Add(New SqlParameter("@customerID", R("CustomerID")))
                    params.Add(New SqlParameter("@appID", nftStorageApp("id")))
                    params.Add(New SqlParameter("@nftID", output.nftID))
                    params.Add(New SqlParameter("@ownership", O.ownershipPercent))
                    DT = DB.ExecuteDT(CN, "spSaveNFTmapping", params.ToArray)
                End If

                'create nftStorage by Coin
                If SessionBasket.Apps(R("CustomerID")).Select("bankName = '" & coinCode & "' and network = '" & network & "' and bbwallet = '" & nftStorageApp("bbwallet") & "'").Count = 0 Then
                    params.Clear()
                    params.Add(New SqlParameter("@id", -1))
                    params.Add(New SqlParameter("@customerID", R("CustomerID")))
                    params.Add(New SqlParameter("@groupID", DBNull.Value))
                    params.Add(New SqlParameter("@name", "Asset Storage " & coinCode))
                    params.Add(New SqlParameter("@SecretKeyID", nftStorageApp("SecretKeyID")))
                    params.Add(New SqlParameter("@BankID", nftStorageApp("BankID")))
                    params.Add(New SqlParameter("@bbwallet", nftStorageApp("bbwallet")))
                    params.Add(New SqlParameter("@bbSecretKeyID", nftStorageApp("bbSecretKeyID")))
                    params.Add(New SqlParameter("@BankName", coinCode))
                    params.Add(New SqlParameter("@network", network))
                    params.Add(New SqlParameter("@ClearGas", eChoice.No))
                    params.Add(New SqlParameter("@UseIntermediate", eChoice.No))
                    params.Add(New SqlParameter("@locked", 1))
                    params.Add(New SqlParameter("@lockedType", eAppLockType.SubApp))
                    params.Add(New SqlParameter("@tag", "asset"))
                    params.Add(New SqlParameter("@createLinkCustomerID", dsNFT.Tables("nft")(0)("vendorCustomerID")))

                    DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
                    appID = DT.Rows(0)("id")

                    params.Clear()
                    params.Add(New SqlParameter("@id", -1))
                    params.Add(New SqlParameter("@customerID", R("CustomerID")))
                    params.Add(New SqlParameter("@typeID", eAccountType.StorageWallet))
                    params.Add(New SqlParameter("@name", "Asset Storage " & coinCode))
                    params.Add(New SqlParameter("@appID", appID))
                    params.Add(New SqlParameter("@favorite ", 1))
                    DT = DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)

                    SessionBasket.Apps(R("CustomerID")) = Nothing
                End If

            Next


            'mint NFT
            Dim nft As New Models.MintNftRequestData
            nft.ContractDate = Now
            nft.ExternalId = output.nftID
            nft.NftContract = req.nftType
            nft.SerialNumbers = req.assets.Select(Function(x) New Models.MintTaskSerialNumber With {.SerialNumber = x.SerialNumber}).ToList
            nft.TokenDistributions = output.owners.Select(Function(x) New Models.MintTaskTokenDistribution With {.Address = x.storageAddress, .Shares = x.ownership}).ToList
            nft.WaitForResult = True

            Dim nftRes = System.Threading.Tasks.Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.MintNft(nft)).GetAwaiter.GetResult()
            Dim nftRes2 = System.Threading.Tasks.Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.GetMintNftTaskStatus(nftRes.TaskId)).GetAwaiter.GetResult()
            params.Clear()
            params.Add(New SqlParameter("@id", output.nftID))
            params.Add(New SqlParameter("@mintTaskID", nftRes.TaskId))
            params.Add(New SqlParameter("@tokenID", nftRes2.MintedToken.TokenId))
            params.Add(New SqlParameter("@contractTokenID", nftRes2.MintedToken.ContractTokenId))
            params.Add(New SqlParameter("@contractAddress", nftRes2.MintedToken.ContractAddress))
            DT = DB.ExecuteDT(CN, "spSaveNFT", params.ToArray)
            SessionBasket.NFTLookup = Nothing


            'save legal document
            Dim attachmentPath As String = ConfigurationManager.AppSettings.Item("nftContractPath")
            If Not IO.Directory.Exists(attachmentPath) Then
                IO.Directory.CreateDirectory(attachmentPath)
            End If
            Dim filename As String = req.name & "." & output.nftID & ".pdf"

            Using file = New IO.FileStream(attachmentPath & filename, IO.FileMode.Create, IO.FileAccess.Write)
                Dim ms = New IO.MemoryStream(req.legalAgreementPDF)
                ms.CopyTo(file)
            End Using

            Return output
        Catch ex As gsException
            Throw
        Catch ex As Exception
            Throw New Exception(ex.ToString & " - " & Newtonsoft.Json.JsonConvert.SerializeObject(req))
        End Try
    End Function

    Public Shared Function GetCustomersByEmail(EmailAddress As String) As List(Of LookupItemEx)
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        If String.IsNullOrWhiteSpace(EmailAddress) OrElse EmailAddress = "" Then
            Throw New gsException("EmailAddress is not valid")
        End If

        Dim params As New List(Of SqlParameter)
        Dim dt As DataTable
        params.Add(New SqlParameter("@emailList", EmailAddress))
        dt = DB.ExecuteDT(CN, "spGetCustomerByEmail", params.ToArray)

        Return dt.Select.Select(Function(x)
                                    Dim Theme = SessionBasket.CurrentTheme(x("url"))
                                    Dim pass = Common.Decrypt(x("password"))
                                    Dim link As String = "https://" & Theme.URL & "/login?temp=" & HttpUtility.UrlEncode(Common.Encrypt(Now.AddDays(1) & "," & x("userID") & "," & x("username").ToString & "," & pass & "," & x("email").ToString))

                                    Return New LookupItemEx With {.ID = x("customerID"),
                                                    .Value = x("name").ToString,
                                                    .Data1 = link}
                                End Function).ToList
    End Function

    Public Shared Function SaveCustomerPin(Request As HttpRequestMessage, req As SaveCustomerPinInput) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim C As Customer = SessionBasket.CurrentVisitor.Customers.FirstOrDefault(Function(x) x.ID = req.id)
        Dim U As User = SessionBasket.CurrentVisitor.User
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@userID", U.ID))
        params.Add(New SqlParameter("@customerID", req.id))
        params.Add(New SqlParameter("@pin", req.pinned))

        Dim dt As DataTable = DB.ExecuteDT(CN, "spSavePreferedCustomer", params.ToArray)

        C.PreferedCustomer = req.pinned

        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function SaveCustomerGroup(Request As HttpRequestMessage, req As SaveCustomerGroupInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim C As Customer = SessionBasket.CurrentVisitor.Customers.FirstOrDefault(Function(x) x.ID = req.id)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", req.id))
        params.Add(New SqlParameter("@tag", req.groupName.Replace(" ", "")))

        params.Add(New SqlParameter("@versionStamp", C.TimeStamp))
        Dim dt As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

        C.Tag = req.groupName.Replace(" ", "")
        C.TimeStamp = dt.Rows(0).Item("timeStamp")

        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function SaveCustomerMaster(Request As HttpRequestMessage, NewUserID As Integer) As HttpResponseMessage
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim ActiveUser = SessionBasket.CurrentVisitor.User

        If ActiveCustomer.MasterUserID <> ActiveUser.ID Then
            Throw New gsException("Change is not allowed")
        End If

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", ActiveCustomer.ID))
        params.Add(New SqlParameter("@masterUserID", NewUserID))
        params.Add(New SqlParameter("@updateBy", ActiveUser.ID))
        params.Add(New SqlParameter("@versionStamp", ActiveCustomer.TimeStamp))
        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

        ActiveCustomer.TimeStamp = DT.Rows(0).Item("timeStamp")
        ActiveCustomer.MasterUserID = NewUserID
        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function SaveKYC(Request As HttpRequestMessage, kyc As kycView1) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim oldID As Integer = kyc.id

        Dim fullKYC = kyc.GetKYC
        fullKYC.Save(CN)

        SessionBasket.KYC(oldID) = Nothing
        If oldID < 0 Then
            Dim V As Visitor = SessionBasket.CurrentVisitor
            Dim U As User = V.User
            Dim C As Customer = V.ActiveCustomer

            If kyc.kycMode = eKYCMode.User Then
                U.KYCid = kyc.id
            ElseIf kyc.kycMode = eKYCMode.Customer Then
                U.KYCid = kyc.id
                C.KYCid = kyc.id
            End If
            SessionBasket.CurrentVisitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.CurrentVisitor
        End If
        SessionBasket.KYC(kyc.id) = fullKYC

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(New kycView1(fullKYC)), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveKYCdoc(Request As HttpRequestMessage) As HttpResponseMessage
        'Throw New Exception("CODE NOT READY")
        If Not Request.Content.IsMimeMultipartContent() Then
            Throw New Http.HttpResponseException(Net.HttpStatusCode.UnsupportedMediaType)
        End If

        Dim root As String = HttpContext.Current.Server.MapPath("~/App_Data")
        Dim Provider = New MultipartFormDataStreamProvider(root)

        System.Threading.Tasks.Task.Run(Async Function() Await Request.Content.ReadAsMultipartAsync(Provider)).GetAwaiter.GetResult()

        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim KYC = SessionBasket.KYC(ActiveCustomer.KYCid)
        Dim docType As KYCdoc.eType = KYCdoc.eType.None
        Try
            docType = Provider.FormData("type")
        Catch ex As Exception
        End Try
        If docType = KYCdoc.eType.None Then
            Throw New Http.HttpResponseException(Net.HttpStatusCode.PreconditionFailed)
        End If
        'For Each key In Provider.FormData.AllKeys
        '    For Each value In Provider.FormData.GetValues(key)
        '        Debug.Print(value)
        '    Next
        'Next

        For Each file As MultipartFileData In Provider.FileData
            Dim f = New IO.FileInfo(file.LocalFileName)
            If f.Length > 5 * (1024 * 1024) Then
                Throw New Http.HttpResponseException(Net.HttpStatusCode.LengthRequired)
            End If

            Dim filename As String = file.Headers.ContentDisposition.FileName.Replace("""", "").ToLower

            Select Case IO.Path.GetExtension(filename)
                Case ".jpeg", ".jpg", ".jpe", ".bmp", ".gif", ".png", ".tif", ".tiff", ".webp", ".pdf"
                    'good
                Case Else
                    Throw New Http.HttpResponseException(Net.HttpStatusCode.PreconditionFailed)
            End Select

            Dim m_Bytes As Byte()
            Using helper As New IO.MemoryStream
                Dim fs = New IO.FileStream(file.LocalFileName, IO.FileMode.Open, IO.FileAccess.Read)
                Dim MS = New IO.MemoryStream()
                fs.CopyTo(MS)
                m_Bytes = MS.ToArray
            End Using

            Dim doc As New KYCdoc With {.ID = (KYC.Documents.Count + 1) * -1,
                                            .typeID = docType,
                                            .Filename = filename}
            doc.SetImage(m_Bytes)
            doc.IsDirty = False

            KYC.Documents.Add(doc)

            'IO.File.Delete(file.LocalFileName) 'file is locked by another processs
        Next

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        KYC.Save(CN)
        SessionBasket.KYC(KYC.ID) = KYC

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function ChangePassword(Request As HttpRequestMessage, req As ChangePasswordInput) As HttpResponseMessage
        Dim errors As New List(Of DataItem)
        Dim output As New ChangePasswordResult

        Dim itself As Boolean
        If req.userID <= 0 Then
            itself = True
            req.userID = SessionBasket.CurrentVisitor.User.ID
        ElseIf req.userID = SessionBasket.CurrentVisitor.User.ID Then
            itself = True
        End If

        If Not itself Then
            If Not Request.GetRequestContext.Principal.IsInRole("AllowUsers") Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Not allowed"})
            End If
        End If

        If errors.Count = 0 Then
            If itself AndAlso Encryptor.EncryptString128Bit(req.passwordOld, Common.Key) <> SessionBasket.CurrentVisitor.User.Password Then errors.Add(New DataItem With {.ID = "txtPassword", .Value = "Old Password is not correct"})
            If String.IsNullOrEmpty(req.passwordNew) Then errors.Add(New DataItem With {.ID = "txtPassword", .Value = "Password cannot be blank"})
            If req.passwordNew <> req.confirmPassword Then errors.Add(New DataItem With {.ID = "txtPasswordC", .Value = "Password don't match"})
            If Common.ValidatePassword(req.passwordNew) = False Then errors.Add(New DataItem With {.ID = "txtPassword", .Value = "Password must be at least 8 characters long and include at least one Upper Case, Lower Case, Digit"})
        End If

        If errors.Count = 0 Then
            If itself Then
                Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "ResetPassword", 0, "Authentication Needed", SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Force, Questions:=siteCommon.eAuthenticateRequest.Force)
                output.authentication = auth
            Else
                Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "ResetPassword", 0, "Authentication Needed")
                output.authentication = auth
            End If

            If output.authentication.success Then
                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@id", req.userID))
                params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(req.passwordNew, Common.Key)))
                params.Add(New SqlParameter("@passResetRequired", If(req.resetRequired = "1", 1, 0)))
                params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

                DB.ExecuteDT(CN, "spSaveUser", params.ToArray)
            End If
        Else
            output.errors = errors
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function Reset2fa(Request As HttpRequestMessage, req As reset2faInput) As HttpResponseMessage
        Dim errors As New List(Of DataItem)
        Dim output As New ChangePasswordResult

        Dim itself As Boolean
        If req.userID <= 0 Then
            itself = True
            req.userID = SessionBasket.CurrentVisitor.User.ID
        ElseIf req.userID = SessionBasket.CurrentVisitor.User.ID Then
            itself = True
        End If

        If Not itself Then
            If Not Request.GetRequestContext.Principal.IsInRole("AllowUsers") Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Not allowed"})
            End If
        End If

        If itself Then
            Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "Reset2fa", 0, "Authentication Needed", twoFA:=eAuthenticateRequest.Skip, SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Force, Questions:=siteCommon.eAuthenticateRequest.Force)
            output.authentication = auth
        Else
            Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "Reset2fa", 0, "Authentication Needed")
            output.authentication = auth
        End If

        If output.authentication.success Then
            Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@id", req.userID))
            params.Add(New SqlParameter("@twoFactorKeyID", ""))
            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

            DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

            DB.ExecuteDT(CN, "spSaveUserDeviceInvalidate", New SqlParameter() {New SqlParameter("@userID", ReqParams("id"))})

            If itself Then
                If SessionBasket.CurrentVisitor.User.TwoFactorKeyID <> "" Then
                    Dim vault As New DataManager(Nothing) With {
                                  .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                                  .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                                  .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}
                    vault.RemoveData(New StorageKey(SessionBasket.CurrentVisitor.User.TwoFactorKeyID))
                End If

                SessionBasket.CurrentVisitor.User.TwoFactorKeyID = ""
                SessionBasket.CurrentVisitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.Visitor

                Notifications.SendUserNotification("2fa")
            Else
                'TODO .. remove old 2fa from vault
            End If
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function ResetQuestions(Request As HttpRequestMessage, req As ResetQuestionsInput) As HttpResponseMessage
        Dim errors As New List(Of DataItem)
        Dim output As New ResetQuestionsResult

        Dim itself As Boolean
        If req.userID <= 0 Then
            itself = True
            req.userID = SessionBasket.CurrentVisitor.User.ID
        ElseIf req.userID = SessionBasket.CurrentVisitor.User.ID Then
            itself = True
        End If

        If Not itself Then
            If Not Request.GetRequestContext.Principal.IsInRole("AllowUsers") Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Not allowed"})
            End If
        End If

        If itself Then
            Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "ResetQuestions", 0, "Authentication Needed", SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Force, Questions:=siteCommon.eAuthenticateRequest.Skip)
            output.authentication = auth
        Else
            Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "ResetQuestions", 0, "Authentication Needed")
            output.authentication = auth
        End If

        If output.authentication.success Then
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@customerID", 0))
            params.Add(New SqlParameter("@id", req.userID))
            params.Add(New SqlParameter("@secretQuestionsID", ""))
            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

            SessionBasket.CurrentVisitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.Visitor

            If itself Then
                SessionBasket.CurrentVisitor.User.SecretQuestions = Nothing
            Else
                'TODO .. remove old questions from vault
            End If
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function ResetPin(Request As HttpRequestMessage, req As ResetPinInput) As HttpResponseMessage
        Dim output As New ResetPinResult
        Dim errors As New List(Of DataItem)

        Dim ID As Integer = SessionBasket.CurrentVisitor.User.ID


        If SessionBasket.CurrentVisitor.User.Pin <> req.pinOld Then
            errors.Add(New DataItem With {.ID = "txtPassword", .Value = "Existing PIN is incorrect"})
        End If
        If req.pinNew <> req.pinConfirm Then
            errors.Add(New DataItem With {.ID = "txtPinNew", .Value = "Pin	PIN didn't match"})
        End If

        If errors.Count = 0 Then
            Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "ResetPin", 0, "Authentication Needed", Pin:=siteCommon.eAuthenticateRequest.Skip, SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Force, Questions:=siteCommon.eAuthenticateRequest.Force)
            output.authentication = auth

            If output.authentication.success Then
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@operatorUserID", ID))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@id", ID))
                params.Add(New SqlParameter("@pin", req.pinNew))

                params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

                SessionBasket.CurrentVisitor.User.Pin = req.pinNew
                SessionBasket.CurrentVisitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.Visitor
            End If
        Else
            output.errors = errors
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveEmailSecurityCode(Request As HttpRequestMessage, req As SaveEmailSecurityCodeInput) As HttpResponseMessage
        Dim output As New SaveEmailSecurityCodeResult
        Dim errors As New List(Of DataItem)

        Dim ID As Integer = SessionBasket.CurrentVisitor.User.ID

        Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "ResetEmailCode", 0, "Authentication Needed", Pin:=siteCommon.eAuthenticateRequest.Skip, SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Force, Questions:=siteCommon.eAuthenticateRequest.Force)
        output.authentication = auth

        If output.authentication.success Then
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@operatorUserID", ID))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@emailSecurityCode", req.emailCode))

            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

            SessionBasket.CurrentVisitor.User.emailSecurityCode = req.emailCode
            SessionBasket.CurrentVisitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.Visitor
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetUsers(Request As HttpRequestMessage, req As GetUsersInput) As HttpResponseMessage
        Dim output As New GetUsersResult
        If req.users Then
            output.users = SessionBasket.Users.Tables("User").Select.Select(Function(x) New User.UserViewPermissions(x)).ToList
        End If
        If req.newUser Then
            If output.users Is Nothing Then
                output.users = New List(Of User.UserViewPermissions)
            End If
            output.users.Add(New User.UserViewPermissions(True))
        End If
        If req.invites Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim DT = DB.ExecuteDT(CN, "spGetUserInvite", New SqlParameter() {New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID)})
            output.invites = DT.Select.Select(Function(x) New InviteView(x)).ToList
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveUser(Request As HttpRequestMessage, req As SaveUserInput) As HttpResponseMessage
        Dim errors As New List(Of DataItem)
        Dim output As New SaveUserResult

        Dim DT As DataTable
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim U = req.user

        If U.status = eStatus.Invalid OrElse U.status = eStatus.Existing Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Status is not supported"})
        ElseIf U.status <> eStatus.NewAdded Then
            If U.id > 0 AndAlso U.inviteID > 0 Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "ID conflict"})
            End If
        End If

        If U.status = eStatus.NewAdded Then
            If String.IsNullOrEmpty(U.firstName) Then errors.Add(New DataItem With {.ID = "txtFname", .Value = "First Name is required"})
            If String.IsNullOrEmpty(U.emailAddress) Then errors.Add(New DataItem With {.ID = "txtEmail", .Value = "Email is required"})
            If U.inviteExpireMin < 1 Then errors.Add(New DataItem With {.ID = "cboExpire", .Value = "Expiration is required"})
        End If

        If errors.Count = 0 Then
            Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "UserPermission", 0, "Authentication Needed")
            output.authentication = auth
        End If

        If errors.Count = 0 AndAlso output.authentication.success Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            If U.status = eStatus.NewAdded Then
                Dim expireDate As DateTime = Now.AddMinutes(U.inviteExpireMin + 2)

                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@fname", U.firstName))
                params.Add(New SqlParameter("@lname", U.lastName))
                params.Add(New SqlParameter("@emailAddress", U.emailAddress))
                params.Add(New SqlParameter("@expireDate", expireDate))
                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                params.Add(New SqlParameter("@allowTransfer", Convert.ToInt16(U.allowTransfer)))
                params.Add(New SqlParameter("@allowProfiles", Convert.ToInt16(U.allowProfiles)))
                params.Add(New SqlParameter("@AllowRecipient", Convert.ToInt16(U.allowRecipient)))
                params.Add(New SqlParameter("@allowInvoices", Convert.ToInt16(U.allowInvoices)))
                params.Add(New SqlParameter("@allowUsers", Convert.ToInt16(U.allowUsers)))
                params.Add(New SqlParameter("@allowDepositSchedule", Convert.ToInt16(U.allowDepositSchedule)))

                DT = DB.ExecuteDT(CN, "spSaveUserInvite", params.ToArray)
                U.inviteID = DT.Rows(0).Item("id") 'refresh if new record

                Dim theme As Theme = SessionBasket.CurrentTheme("")
                Dim link As String = "https://" & theme.URL & "/login?invite=" & HttpContext.Current.Server.UrlEncode(Common.Encrypt(expireDate & "," & U.inviteID))
                theme.SendEmail(U.emailAddress, theme.Name & " invitation", "<p>" & U.firstName & "</p><p>Below is invitation link to your " & theme.Name & " account</p><a href='" & link & "'>Invitation</a>", "")
            ElseIf U.id > 0 Then
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                params.Add(New SqlParameter("@id", U.id))
                If U.status = eStatus.Deleted Then
                    params.Add(New SqlParameter("@username", ""))
                    If U.deleteAll Then
                        params.Add(New SqlParameter("@removeFlag", 1))
                    End If
                Else
                    params.Add(New SqlParameter("@username", U.username))
                End If
                params.Add(New SqlParameter("@allowTransfer", Convert.ToInt16(U.allowTransfer)))
                params.Add(New SqlParameter("@allowProfiles", Convert.ToInt16(U.allowProfiles)))
                params.Add(New SqlParameter("@AllowRecipient", Convert.ToInt16(U.allowRecipient)))
                params.Add(New SqlParameter("@allowInvoices", Convert.ToInt16(U.allowInvoices)))
                params.Add(New SqlParameter("@allowUsers", Convert.ToInt16(U.allowUsers)))
                params.Add(New SqlParameter("@allowDepositSchedule", Convert.ToInt16(U.allowDepositSchedule)))
                params.Add(New SqlParameter("@allowInternalInvoices", Convert.ToInt16(U.allowInternalInvoices)))

                params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

                DT = DB.ExecuteDT(CN, "spSaveUser", params.ToArray)
                U.id = DT.Rows(0).Item("id") 'refresh if new record

                SessionBasket.Users = Nothing
            ElseIf U.inviteID > 0 AndAlso U.status = eStatus.Deleted Then
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", U.inviteID))
                DB.ExecuteDT(CN, "spSaveUserInvite", params.ToArray)
            End If
        Else
            output.errors = errors
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SendInvite(Request As HttpRequestMessage, inviteID As Integer) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DT = DB.ExecuteDT(CN, "spGetUserInvite", New SqlParameter() {New SqlParameter("@id", inviteID)})
        Dim R As DataRow = DT.Rows(0)

        Dim Theme = SessionBasket.CurrentTheme("")

        Dim link As String = "https://" & Theme.URL & "/login?invite=" & HttpContext.Current.Server.UrlEncode(Common.Encrypt(R("expireDate") & "," & inviteID))
        Theme.SendEmail(R("emailAddress"), Theme.Name & " invitation", "<p>" & R("fname").ToString & "</p><p>Below is invitation link to your " & Theme.Name & " account</p><a href='" & link & "'>Invitation</a>", "")

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function GetUserProfiles(Request As HttpRequestMessage, userID As Integer) As HttpResponseMessage
        Dim dtPermission As DataTable = SessionBasket.Users.Tables(1)
        Dim output As New List(Of UserProfile)

        For Each rP As DataRow In SessionBasket.Profiles.Select("active=1")
            Dim checked As Boolean = dtPermission.Select("userid=" & userID & " and profileID =" & rP("id")).Count > 0

            Dim x As New UserProfile With {.id = rP("id"), .name = rP("name").ToString, .type = rP("type"), .selected = checked}
            output.Add(x)
        Next

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveUserProfiles(Request As HttpRequestMessage, req As SaveUserProfilesInput) As HttpResponseMessage
        Dim output As New ResetPinResult

        Dim ActiveUser = SessionBasket.CurrentVisitor.User
        Dim ids As String = String.Join(",", req.ids)

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        DB.ExecuteDT(CN, "spSaveUserDestinationProfile", New SqlParameter() {New SqlParameter("@createBy", ActiveUser.ID), New SqlParameter("@userID", req.userID), New SqlParameter("@profileIDs", ids)})

        SessionBasket.Users = Nothing
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function GetUserByEmail(Request As HttpRequestMessage, emailAddress As String) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DT = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@customerID", 0), New SqlParameter("@email", emailAddress), New SqlParameter("@scopeUserID", SessionBasket.CurrentVisitor.User.ID)})
        Dim output = DT.Select.Select(Function(x) New User.UserLookup(x)).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function


    Public Shared Function CheckUser(Username As String, Mobile As String, Email As String) As String
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@username", Username))
        params.Add(New SqlParameter("@phoneMobile", Mobile))
        params.Add(New SqlParameter("@emailAddress", Email))
        Dim DT As DataTable = DB.ExecuteDT(CN, "spCheckUser", params.ToArray)
        If DT.Rows(0)(0) <> "" Then
            Return DT.Rows(0)(0)
        Else
            Return ""
        End If
    End Function


    Public Shared Function VerifyPhoneEmail(Request As HttpRequestMessage, req As VerifyPhoneEmailInput) As HttpResponseMessage
        Dim ActiveUser = SessionBasket.CurrentVisitor.User
        Dim KYC = SessionBasket.KYC(ActiveUser.KYCid)

        Dim output As New VerifyPhoneEmailResult
        Dim errors As New List(Of DataItem)

        Dim email = req.emailAddress
        Dim phone = req.phone.Replace(" ", "").Replace("(", "").Replace(")", "").Replace("-", "").Trim
        Dim verifyFlag As String = ""


        If phone = "" AndAlso email = "" Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Verificatrion Data missing"})
        ElseIf phone <> "" AndAlso req.phoneCountry = "" Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Phone Country missing"})
        Else
            If phone <> "" AndAlso phone <> ActiveUser.Mobile AndAlso ActiveUser.MobileVerified Then
                If email <> "" Then
                    errors.Add(New DataItem With {.ID = "critical", .Value = "Changed Phone and Email at the same time is not allowed"})
                Else
                    Dim check = CheckUser("", phone, "")
                    If check <> "" Then
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = check})
                    Else
                        Dim dt As DateTime
                        If DateTime.TryParse(SessionBasket.SessionData("kycVerificationAuth-" & KYC.ID), dt) = False Then
                            Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "ResetPhone", 0, "Authentication Needed", twoFA:=eAuthenticateRequest.Force, SMS:=siteCommon.eAuthenticateRequest.Skip, Email:=siteCommon.eAuthenticateRequest.Force, Questions:=siteCommon.eAuthenticateRequest.Force)
                            output.authentication = auth
                            verifyFlag = "phone"

                            If auth.success Then
                                SessionBasket.SessionData("kycVerificationAuth-" & KYC.ID, 5) = Now
                            End If
                        End If
                    End If
                End If
            ElseIf email <> "" AndAlso email.ToLower <> ActiveUser.Email.ToLower AndAlso ActiveUser.EmailVerified Then
                If phone <> "" Then
                    errors.Add(New DataItem With {.ID = "critical", .Value = "Changed Phone and Email at the same time is not allowed"})
                Else
                    Dim check = CheckUser("", "", email)
                    If check <> "" Then
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = check})
                    Else
                        Dim emailCheck As String = CheckEmail(req.emailAddress)
                        If emailCheck <> "" Then
                            output.errors.Add(New DataItem() With {.ID = "critical", .Value = emailCheck})
                        Else
                            Dim dt As DateTime
                            If DateTime.TryParse(SessionBasket.SessionData("kycVerificationAuth-" & KYC.ID), dt) = False Then
                                Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "ResetEmail", 0, "Authentication Needed", twoFA:=eAuthenticateRequest.Force, SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Skip, Questions:=siteCommon.eAuthenticateRequest.Force)
                                output.authentication = auth
                                verifyFlag = "email"

                                If auth.success Then
                                    SessionBasket.SessionData("kycVerificationAuth-" & KYC.ID, 5) = Now
                                End If
                            End If
                        End If
                    End If
                End If
            Else
                If phone <> "" AndAlso email <> "" Then
                    verifyFlag = "emailphone"
                ElseIf phone <> "" Then
                    verifyFlag = "phone"
                ElseIf email <> "" Then
                    verifyFlag = "email"
                End If
            End If
        End If

        If errors.Count = 0 AndAlso (output.authentication Is Nothing OrElse output.authentication.success) Then
            If phone <> "" AndAlso phone <> ActiveUser.Mobile Then
                Dim phoneInfo = siteKyc.GetPhoneNumberDetails(req.phoneCountry, req.phone, "")
                If phoneInfo.ErrorText <> "" Then
                    output.errors.Add(New DataItem() With {.ID = "critical", .Value = phoneInfo.ErrorText})
                Else
                    SessionBasket.SessionData("kycVerificationPhone-" & KYC.ID) = phoneInfo
                    KYC.MobileCountryCode = req.phoneCountry
                    KYC.Mobile = phone
                    SessionBasket.KYC(KYC.ID) = KYC
                End If
            End If

            If email <> "" AndAlso email.ToLower <> ActiveUser.Email.ToLower Then
                KYC.EmailAddress = req.emailAddress
                SessionBasket.KYC(KYC.ID) = KYC
            End If
        End If

        If errors.Count = 0 AndAlso (output.authentication Is Nothing OrElse output.authentication.success) Then
            Dim sendCodes As Boolean = False
            If (verifyFlag = "emailphone" OrElse verifyFlag = "phone") AndAlso req.phoneCode = "" Then
                sendCodes = True
            End If
            If (verifyFlag = "emailphone" OrElse verifyFlag = "email") AndAlso req.emailCode = "" Then
                sendCodes = True
            End If

            If sendCodes Then
                If siteKyc.VerifyStart(ActiveUser.KYCid, verifyFlag) = False Then
                    output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Error sending security code"})
                End If
            Else
                If (verifyFlag = "emailphone" OrElse verifyFlag = "email") Then
                    If KYC.EmailVerificationCode = req.emailCode AndAlso KYC.VerificationDate.AddMinutes(15) > Now Then
                        'passed
                    Else
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Email Verification code is incorrect"})
                    End If
                End If

                If (verifyFlag = "emailphone" OrElse verifyFlag = "phone") Then
                    If KYC.MobileVerificationCode = req.phoneCode AndAlso KYC.VerificationDate.AddMinutes(15) > Now Then
                        'passed
                    Else
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Mobile Verification code is incorrect"})
                    End If
                End If


                If output.errors.Count = 0 Then
                    Dim params As New List(Of SqlParameter)
                    params.Add(New SqlParameter("@id", ActiveUser.ID))
                    params.Add(New SqlParameter("@operatorUserID", ActiveUser.ID))
                    params.Add(New SqlParameter("@customerID", 0))
                    params.Add(New SqlParameter("@username", ActiveUser.Username))

                    If (verifyFlag = "emailphone" OrElse verifyFlag = "email") Then
                        params.Add(New SqlParameter("@emailAddress", KYC.EmailAddress))
                        params.Add(New SqlParameter("@emailAddressVerified", 1))
                    End If

                    If (verifyFlag = "emailphone" OrElse verifyFlag = "phone") Then
                        Dim phoneInfo As siteKyc.PhoneDetail = SessionBasket.SessionData("kycVerificationPhone-" & KYC.ID)

                        params.Add(New SqlParameter("@phoneMobile", KYC.Mobile))
                        params.Add(New SqlParameter("@phoneMobileCarrier", Left(phoneInfo.CarrierName, 50)))
                        params.Add(New SqlParameter("@phoneMobileCountryCode", KYC.MobileCountryCode))
                        params.Add(New SqlParameter("@phoneMobileVerified", 1))
                    End If

                    Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                    Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

                    output.success = True

                    SessionBasket.SessionData("kycVerificationAuth-" & KYC.ID) = Nothing
                    SessionBasket.SessionData("kycVerificationPhone-" & KYC.ID) = Nothing
                End If
            End If
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function


    '---------------------------------------
#Region "Private"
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

    Friend Shared Function SecretQuestionList() As Dictionary(Of Integer, List(Of LookupItem))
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

    Private Shared Function CheckKYC(ForceUserKYC As Boolean) As kycView1
        Dim V As Visitor = SessionBasket.CurrentVisitor
        Dim U As User = V.User
        Dim C As Customer = V.ActiveCustomer

        'If ForceUserKYC = False AndAlso C.StartDate.AddMonths(1) < Today Then
        '    ForceUserKYC = True
        'End If

        If U.KYCBlockLevel = 2 OrElse (C IsNot Nothing AndAlso (C.kycBlockLevel = 2 OrElse C.MasterUserBlock = 2)) Then
            V.ActiveCustomer = Nothing
            V.IsDirty = True
            SessionBasket.Visitor = V
            Throw New gsException("This account is blocked. Contact support for further assistance.")
            'ElseIf C IsNot Nothing AndAlso C.MasterUserBlock = 1 Then
            '    V.ActiveCustomer = Nothing
            '    V.IsDirty = True
            '    SessionBasket.Visitor = V
            '    Throw New gsException("This account is On-Hold. Contact support for further assistance.")
        ElseIf C IsNot Nothing AndAlso C.MasterUserID <> U.ID AndAlso (C.KYCMasterUserBlock = 1 OrElse C.kycBlockLevel = 1) Then
            V.ActiveCustomer = Nothing
            V.IsDirty = True
            SessionBasket.Visitor = V
            Throw New gsException("This account is On-Hold. Additional verification is required.")
        End If

        If (U.KYCBlockLevel > 1 OrElse ForceUserKYC) OrElse (C IsNot Nothing AndAlso C.kycBlockLevel > 1) Then
            Dim KYC As KYC = Nothing
            Dim kycMode As eKYCMode
            Dim kycReason As String

            If (U.KYCBlockLevel > 0 OrElse ForceUserKYC) Then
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

            If KYC.ID <= 0 Then
                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                Dim oldID As Integer = KYC.ID
                KYC.Save(CN)

                If oldID < 0 Then
                    SessionBasket.KYC(oldID) = Nothing
                    If kycMode = eKYCMode.User Then
                        U.KYCid = KYC.ID
                    ElseIf kycMode = eKYCMode.Customer Then
                        U.KYCid = KYC.ID
                        C.KYCid = KYC.ID
                    End If
                    SessionBasket.CurrentVisitor.IsDirty = True
                    SessionBasket.Visitor = SessionBasket.CurrentVisitor
                End If
                SessionBasket.KYC(KYC.ID) = KYC
            End If

            Dim output As New kycView1(KYC) With {.customerName = C.Name}

            Select Case kycMode
                Case eKYCMode.User
                    output.kycMode = "user"
                Case eKYCMode.Customer
                    If C.BusinessAccountType > 0 Then
                        output.kycMode = "account"
                    Else
                        output.kycMode = "business"
                    End If
            End Select

            If KYC.CustomerID = 0 Then
                output.sumSubFlow = "basic-kyc" 'HARCODE FOR NOW, LATER IMPLEMENT SELFIE?
                'If KYC.ApproveDate > DateTime.MinValue Then
                '    sumSubFlow = "Selfie"
                'ElseIf KYC.RejectDate > DateTime.MinValue Then
                '    If KYC.RejectRequest <> "" Then
                '        sumSubFlow = "Selfie"
                '    Else
                '        sumSubFlow = "Selfie"
                '    End If
                'ElseIf KYC.RejectDate = DateTime.MinValue Then
                '    sumSubFlow = "basic-kyc"
                'End If
            End If

            If kycMode = eKYCMode.User AndAlso output.sumSubFlow <> "" Then
                Try
                    Dim countryR = SessionBasket.Countries.Tables(0).Select("countryCode='" & V.User.MobileCountryCode & "'")(0)

                    Dim appToken = ConfigurationManager.AppSettings.Item("sumSubToken")
                    Dim appSecret = ConfigurationManager.AppSettings.Item("subSubSecret")
                    Dim sumSubClient As SumSub.SumSubClient = New SumSub.SumSubClient(appToken, appSecret, ("0" = ConfigurationManager.AppSettings.Item("sumSubEnv")))

                    Dim userIDpass = V.User.ID
                    'userIDpass = 111112
                    output.sumSubToken = sumSubClient.GetAccessToken("uid" & userIDpass, "basic-kyc-level").Token
                Catch ex As Exception
                    output.sumSubToken = "ERROR"
                    Throw New gsException("Error retrieving sumsub token")
                End Try

                output.sumSubURL = If(ConfigurationManager.AppSettings.Item("sumSubEnv") = 0, SumSub.SumSubClient._sumsubTestBaseUrl, SumSub.SumSubClient._sumsubProductionBaseUrl)
            End If

            Return output
        Else
            Return Nothing
        End If
    End Function

    Private Shared Function CheckEmail(EmailAddress As String) As String
        Using client = New Net.Http.HttpClient
            Dim req As New List(Of KeyValuePair(Of String, String))
            req.Add(New KeyValuePair(Of String, String)("user-id", "dss021"))
            req.Add(New KeyValuePair(Of String, String)("api-key", "r7yxuw1DGbVc827PZLdiUBiYhYebdSlCpoGs6vftGw4OuzrN"))
            req.Add(New KeyValuePair(Of String, String)("email", EmailAddress))

            Dim content = New Net.Http.FormUrlEncodedContent(req)
            Dim res = client.PostAsync("https://neutrinoapi.net/email-verify", content).GetAwaiter.GetResult 'email-validate
            Dim response = res.Content.ReadAsStringAsync.GetAwaiter.GetResult

            Dim ser = New System.Web.Script.Serialization.JavaScriptSerializer
            Dim obj = ser.DeserializeObject(response)
            If TypeOf obj Is Dictionary(Of String, Object) Then
                Dim d = CType(obj, Dictionary(Of String, Object))

                If d.ContainsKey("api-error-msg") AndAlso Not String.IsNullOrEmpty(d("api-error-msg")) Then
                    Throw New gsException("Error while performing email check. " & d("api-error-msg"))
                End If

                If Common.ConvertBoolean(d("valid")) = False OrElse Common.ConvertBoolean(d("is-disposable")) OrElse Common.ConvertBoolean(d("is-catch-all")) Then
                    Return "Not valid Email Address"
                ElseIf Common.ConvertBoolean(d("verified")) = False Then
                    Return "Email Address could not be verified"
                End If
                'Debug.Print(d("valid"))
                'Debug.Print(d("syntax-error"))
                'Debug.Print(d("domain-error"))
                'Debug.Print(d("is-freemail"))
                'Debug.Print(d("is-disposable"))
                'Debug.Print(d("is-personal"))

                'Debug.Print(d("is-deferred"))
                'Debug.Print(d("verified"))
                'Debug.Print(d("is-catch-all"))
            End If
        End Using

        Return Nothing
    End Function

    Private Shared Function KYCLookup() As Dictionary(Of String, List(Of LookupItem))
        Dim output As New Dictionary(Of String, List(Of LookupItem))

        Dim list As List(Of LookupItem)

        list = New List(Of LookupItem)
        list.Add(New LookupItem With {.ID = 1, .Value = "Salary/Earnings"})
        list.Add(New LookupItem With {.ID = 2, .Value = "Personal Savings"})
        list.Add(New LookupItem With {.ID = 3, .Value = "Pensions"})
        list.Add(New LookupItem With {.ID = 4, .Value = "Inheritance"})
        list.Add(New LookupItem With {.ID = 5, .Value = "Investment"})
        list.Add(New LookupItem With {.ID = 6, .Value = "Other"})
        output.Add("incomeSource", list)

        list = New List(Of LookupItem)
        list.Add(New LookupItem With {.ID = 1, .Value = "Long-term savings"})
        list.Add(New LookupItem With {.ID = 2, .Value = "Short-term savings"})
        list.Add(New LookupItem With {.ID = 3, .Value = "Retirement Investments"})
        list.Add(New LookupItem With {.ID = 4, .Value = "Short-term Investments"})
        list.Add(New LookupItem With {.ID = 5, .Value = "Long-term Investments"})
        list.Add(New LookupItem With {.ID = 6, .Value = "Coin Exchange"})
        list.Add(New LookupItem With {.ID = 7, .Value = "Trading"})
        output.Add("accountPurpose", list)

        list = New List(Of LookupItem)
        list.Add(New LookupItem With {.ID = 1, .Value = "0-2"})
        list.Add(New LookupItem With {.ID = 2, .Value = "3-5"})
        list.Add(New LookupItem With {.ID = 3, .Value = "6-10"})
        list.Add(New LookupItem With {.ID = 4, .Value = "11-20"})
        list.Add(New LookupItem With {.ID = 5, .Value = "21-30"})
        list.Add(New LookupItem With {.ID = 6, .Value = "31+"})
        output.Add("monthlyDeposit", list)

        list = New List(Of LookupItem)
        list.Add(New LookupItem With {.ID = 1, .Value = "$0 - $100"})
        list.Add(New LookupItem With {.ID = 2, .Value = "$100 - $500"})
        list.Add(New LookupItem With {.ID = 3, .Value = "$500 - $1,000"})
        list.Add(New LookupItem With {.ID = 4, .Value = "$1,000 - $5,000"})
        list.Add(New LookupItem With {.ID = 5, .Value = "$5,000 - $10,000"})
        list.Add(New LookupItem With {.ID = 6, .Value = "$10,000 - $30,000"})
        list.Add(New LookupItem With {.ID = 7, .Value = "$30,000 - $50,000"})
        list.Add(New LookupItem With {.ID = 8, .Value = "$50,000+"})
        output.Add("depositVolume", list)

        list = New List(Of LookupItem)
        list.Add(New LookupItem With {.ID = 1, .Value = "0-2"})
        list.Add(New LookupItem With {.ID = 2, .Value = "3-5"})
        list.Add(New LookupItem With {.ID = 3, .Value = "6-10"})
        list.Add(New LookupItem With {.ID = 4, .Value = "11-20"})
        list.Add(New LookupItem With {.ID = 5, .Value = "21-30"})
        list.Add(New LookupItem With {.ID = 6, .Value = "31+"})
        output.Add("monthlyWithdrawal", list)

        list = New List(Of LookupItem)
        list.Add(New LookupItem With {.ID = 1, .Value = "$0 - $100"})
        list.Add(New LookupItem With {.ID = 2, .Value = "$100 - $500"})
        list.Add(New LookupItem With {.ID = 3, .Value = "$500 - $1,000"})
        list.Add(New LookupItem With {.ID = 4, .Value = "$1,000 - $5,000"})
        list.Add(New LookupItem With {.ID = 5, .Value = "$5,000 - $10,000"})
        list.Add(New LookupItem With {.ID = 6, .Value = "$10,000 - $30,000"})
        list.Add(New LookupItem With {.ID = 7, .Value = "$30,000 - $50,000"})
        list.Add(New LookupItem With {.ID = 8, .Value = "$50,000+"})
        output.Add("withdrawVolume", list)


        list = New List(Of LookupItem)
        list.Add(New LookupItem With {.ID = 1, .Value = "General Partnership"})
        list.Add(New LookupItem With {.ID = 2, .Value = "For-profit Corporation (Inc)"})
        list.Add(New LookupItem With {.ID = 3, .Value = "Limited Company"})
        list.Add(New LookupItem With {.ID = 4, .Value = "Limited Liability Company (LLC)"})
        list.Add(New LookupItem With {.ID = 5, .Value = "Limited Liability Partnership (LLP)"})
        list.Add(New LookupItem With {.ID = 6, .Value = "Limited Partnership (LP)"})
        list.Add(New LookupItem With {.ID = 7, .Value = "Non-profit Corporation"})
        list.Add(New LookupItem With {.ID = 8, .Value = "Sole Proprietorship"})
        list.Add(New LookupItem With {.ID = 9, .Value = "Other"})
        output.Add("companyType", list)

        list = New List(Of LookupItem)
        list.Add(New LookupItem With {.ID = 1, .Value = "Checking"})
        list.Add(New LookupItem With {.ID = 2, .Value = "Saving"})
        output.Add("accountType", list)


        Return output
    End Function


    Public Enum eAuthenticateRequest
        System = 0
        Force = 1
        Skip = 2
    End Enum

    Friend Shared Function AuthenticationNeeded(Request As HttpRequestMessage, req As UserAuthenticationInput, EventName As String, fiatAmount As Decimal, Title As String, Optional Password As eAuthenticateRequest = eAuthenticateRequest.System, Optional twoFA As eAuthenticateRequest = eAuthenticateRequest.System, Optional Pin As eAuthenticateRequest = eAuthenticateRequest.System, Optional SMS As eAuthenticateRequest = eAuthenticateRequest.System, Optional Email As eAuthenticateRequest = eAuthenticateRequest.System, Optional Questions As eAuthenticateRequest = eAuthenticateRequest.System, Optional User As User = Nothing) As UserAuthenticationResult
        Dim ActiveUser = If(User IsNot Nothing, User, SessionBasket.CurrentVisitor.User)
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim output As New UserAuthenticationResult With {.success = False, .errors = New List(Of DataItem)}

        If SessionBasket.SystemState <> Customer.eActiveStatus.Active AndAlso ActiveUser.SuperUser = False Then
            output.errors.Add(New DataItem() With {.ID = "critical", .Value = "System is paused"})
        ElseIf ActiveCustomer IsNot Nothing AndAlso ActiveCustomer.ActiveStatus <> Customer.eActiveStatus.Active Then
            output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Account is restricted"})
        End If

        If output.errors.Count = 0 Then
            Dim dangerScore As Integer = SessionBasket.CurrentVisitor.DangerMgr.DangerScore(True, fiatAmount, EventName)

            If Password = eAuthenticateRequest.System Then Password = eAuthenticateRequest.Skip
            If twoFA = eAuthenticateRequest.System Then twoFA = If(ActiveUser.SecurityType = "2fa-pin" OrElse ActiveUser.SecurityType = "2fa", eAuthenticateRequest.Force, eAuthenticateRequest.Skip)
            If Pin = eAuthenticateRequest.System Then Pin = If(ActiveUser.SecurityType = "2fa-pin" OrElse ActiveUser.SecurityType = "pin", eAuthenticateRequest.Force, eAuthenticateRequest.Skip)
            If SMS = eAuthenticateRequest.System Then SMS = eAuthenticateRequest.Skip
            If Email = eAuthenticateRequest.System Then Email = eAuthenticateRequest.Skip
            If Questions = eAuthenticateRequest.System Then Questions = eAuthenticateRequest.Skip

            If (Pin = eAuthenticateRequest.Force OrElse twoFA = eAuthenticateRequest.Force) AndAlso
                SMS = eAuthenticateRequest.Skip AndAlso
                Email = eAuthenticateRequest.Skip AndAlso
                Questions = eAuthenticateRequest.Skip AndAlso
                Password = eAuthenticateRequest.Skip Then

                If ActiveUser.SecurityType = "none" Then
                    output.success = True
                    Return output
                End If
            End If

            Dim verificationFlag As String = ""

            If String.IsNullOrEmpty(EventName) = False AndAlso req.eventID = 0 Then
                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                Dim DT As DataTable
                Dim pList = New List(Of SqlParameter)
                pList.Add(New SqlParameter("@createdBy", ActiveUser.ID))
                pList.Add(New SqlParameter("@typeID", 12))
                pList.Add(New SqlParameter("@customerID", ActiveCustomer?.ID))
                pList.Add(New SqlParameter("@userID", ActiveUser.ID))
                pList.Add(New SqlParameter("@details", EventName))
                pList.Add(New SqlParameter("@flag", 1))
                pList.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                pList.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))
                DT = DB.ExecuteDT(CN, "spSaveEventLog", pList.ToArray)
                output.eventID = DT.Rows(0).Item("id")

                ActiveUser.VerificationAttempts += 1
                SessionBasket.CurrentVisitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.CurrentVisitor
            ElseIf req.eventID > 0 Then
                output.eventID = req.eventID
            End If

            If Email = eAuthenticateRequest.Force Then
                verificationFlag = "email"
            End If
            If SMS = eAuthenticateRequest.Force Then
                verificationFlag &= "phone"
            End If

            If (twoFA = eAuthenticateRequest.Force AndAlso req.twoFA = "") OrElse
                (Pin = eAuthenticateRequest.Force AndAlso req.pin = "") OrElse
                (SMS = eAuthenticateRequest.Force AndAlso req.sms = "") OrElse
                (Email = eAuthenticateRequest.Force AndAlso req.email = "") OrElse
                (Questions = eAuthenticateRequest.Force AndAlso req.q1 = "") OrElse
                (Password = eAuthenticateRequest.Force AndAlso req.pass = "") Then


                If verificationFlag <> "" Then
                    If siteKyc.VerifyStart(ActiveUser.KYCid, verificationFlag) = False Then
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Error sending security code"})
                    End If
                End If

                output.twoFA = (twoFA = eAuthenticateRequest.Force)
                output.pin = (Pin = eAuthenticateRequest.Force)
                output.sms = (SMS = eAuthenticateRequest.Force)
                output.email = (Email = eAuthenticateRequest.Force)
                output.question = (Questions = eAuthenticateRequest.Force)
                output.pass = (Password = eAuthenticateRequest.Force)

                If output.question Then
                    Dim list As List(Of DataItem) = ActiveUser.SecretQuestions
                    Dim outputList As New List(Of String)

                    outputList.Add(SessionBasket.SecretQuestions(1).FirstOrDefault(Function(x) x.Key = list(0).ID).Value)
                    outputList.Add(SessionBasket.SecretQuestions(2).FirstOrDefault(Function(x) x.Key = list(1).ID).Value)
                    outputList.Add(SessionBasket.SecretQuestions(3).FirstOrDefault(Function(x) x.Key = list(2).ID).Value)
                    output.questionList = outputList
                End If
            Else

                If Pin = eAuthenticateRequest.Force Then '"2fa-pin" 
                    If ActiveUser.Pin = req.pin Then
                        output.pin = True
                    End If
                Else
                    output.pin = True
                End If

                If output.pin AndAlso twoFA = eAuthenticateRequest.Force Then '"2fa-pin"
                    Dim errors = SessionBasket.TwoFA(req.twoFA)
                    If errors.Count = 0 Then
                        output.twoFA = True
                    End If
                Else
                    output.twoFA = True
                End If

                If output.twoFA AndAlso Password = eAuthenticateRequest.Force Then
                    If ActiveUser.Password = req.pass Then
                        output.pass = True
                    End If
                Else
                    output.pass = True
                End If

                If output.pass AndAlso Email = eAuthenticateRequest.Force Then
                    Dim kyc = SessionBasket.KYC(ActiveUser.KYCid)
                    If kyc.EmailVerificationCode = req.email AndAlso kyc.VerificationDate.AddMinutes(5) >= Now Then
                        output.email = True
                    End If
                Else
                    output.email = True
                End If

                If output.email = True AndAlso SMS = eAuthenticateRequest.Force Then
                    Dim kyc = SessionBasket.KYC(ActiveUser.KYCid)
                    If kyc.MobileVerificationCode = req.sms OrElse kyc.VerificationDate.AddMinutes(5) >= Now Then
                        output.sms = True
                    End If
                Else
                    output.sms = True
                End If

                If output.sms = True AndAlso Questions = eAuthenticateRequest.Force Then
                    If ActiveUser.SecretQuestions(0).Value.ToLower.Trim = req.q1.ToLower.Trim AndAlso
                                ActiveUser.SecretQuestions(1).Value.ToLower.Trim = req.q2.ToLower.Trim OrElse
                                ActiveUser.SecretQuestions(2).Value.ToLower.Trim = req.q3.ToLower.Trim Then
                        output.sms = True
                    End If
                Else
                    output.sms = True
                End If

                If output.pin AndAlso output.twoFA AndAlso output.pass AndAlso output.email AndAlso output.sms Then
                    output.success = True
                End If

                If output.success Then
                    If output.eventID > 0 Then
                        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                        Dim pList = New List(Of SqlParameter)
                        pList.Add(New SqlParameter("@id", output.eventID))
                        pList.Add(New SqlParameter("@flag", 0))
                        DB.ExecuteDT(CN, "spSaveEventLog", pList.ToArray)

                        ActiveUser.VerificationAttempts -= 1
                        SessionBasket.CurrentVisitor.IsDirty = True
                        SessionBasket.Visitor = SessionBasket.CurrentVisitor
                    End If
                Else
                    If output.eventID > 0 Then
                        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                        Dim pList = New List(Of SqlParameter)
                        pList.Add(New SqlParameter("@id", output.eventID))
                        pList.Add(New SqlParameter("@flag", 2))
                        DB.ExecuteDT(CN, "spSaveEventLog", pList.ToArray)
                    End If
                End If
            End If
        End If

        Return output
    End Function


#End Region



End Class
