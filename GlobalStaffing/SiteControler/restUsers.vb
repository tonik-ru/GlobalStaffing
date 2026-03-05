Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Http.Results
Imports System.Xml
Imports System.Xml.Serialization
Imports Antlr.Runtime
Imports Fido2NetLib
Imports Fido2NetLib.Objects
Imports GlobalStaffing.Auth
Imports GlobalStaffing.Core.CacheManager.CacheExtensions
Imports GlobalStaffing.Nft
Imports GlobalStaffing.SessionBasket
Imports Org.BouncyCastle.Asn1.X509.Qualified
Imports Org.BouncyCastle.Ocsp
Imports Soss.Client
Imports Spritz.GraphQL
Imports SumSub.Models
Imports VaultClient
Imports WyreApi.Model

Public Class restUsers
    Public Const captchaAttempts As Integer = 1
    Const forceRegistation As String = "EtkjEzD3nTOL8q"
    Private Shared _jsCache As NamedCache

    Shared Sub New()
        _jsCache = Biz.Services.ServiceFactory.GetJsonCache()
    End Sub

    Public Shared Function Login(Request As HttpRequestMessage, req As LoginInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim output As New LoginResult With {.errors = New List(Of DataItem)}
        Dim V As Visitor = SessionBasket.CurrentVisitor
        Dim softError As DataItem = Nothing
        Dim blockError As DataItem = Nothing
        Dim validationError As DataItem = Nothing

        If V.User IsNot Nothing AndAlso (req.twoFA <> "" OrElse req.biometric IsNot Nothing) Then
            Dim reset2fa As Boolean = False
            If String.IsNullOrWhiteSpace(req.twoFArr) = False Then
                reset2fa = True
            End If

            Dim mes As String = ""

            If req.twoFA <> "" Then
                mes = V.Authonticate2FA(CN, req.twoFA, reset2fa)
            Else 'biometric
                mes = V.AuthonticateBiometric(req.biometric)
            End If

            If mes <> "" Then
                Dim bmes = BlockCheck(False, False, True, V.User.Mobile, V.User.Email, V.User.emailSecurityCode)
                If bmes = "" Then
                    validationError = New DataItem() With {.ID = "critical", .Value = mes, .Value3 = "enter2fa"}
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
            If Not IsLocalAccess() Then
                If attempts.Count > captchaAttempts OrElse req.captcha <> "" Then
                    If req.captcha = "" OrElse ReCaptchaClassGS.ValidateV3(SessionBasket.CurrentTheme("").recaptchaServer, req.captcha) = False Then 'Request.Form("g-Recaptcha-Response")
                        Dim mes = BlockCheck(True, False, False, "", "", "")
                        If mes = "" Then
                            softError = New DataItem() With {.ID = 10, .Value = LabelMgr.GetText(LabelMgr.eType.Err, "loginCaptcha"), .Value3 = "badCaptcha"}
                        Else
                            blockError = New DataItem() With {.ID = "critical", .Value = mes}
                        End If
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

                Dim U As New User(userInfo("email"), SessionBasket.CurrentTheme("").ID)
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

                    validationError = New DataItem() With {.ID = "info", .Value = "Reset password email was sent"}
                Else
                    validationError = New DataItem() With {.ID = "info", .Value = "Password Required"}
                    IO.File.AppendAllText("c:\log\forgotPassword.txt", $"{Now} - {SessionBasket.CurrentVisitor.IPAddress} - {req.emailAddress}{vbCrLf}{vbCrLf}")
                    'Dim mes = BlockCheck(False, True, False, "", "", "")
                    'If mes <> "" Then
                    '    blockError = New DataItem() With {.ID = "critical", .Value = mes}
                    '    softError = Nothing
                    'End If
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
                                validationError = New DataItem() With {.ID = "critical", .Value = "Invitation expired", .Value3 = "InvitationExpired"}
                            End If
                        End If
                    Catch
                        validationError = New DataItem() With {.ID = "critical", .Value = "Invitation expired", .Value3 = "InvitationExpired"}
                    End Try
                End If

                If validationError Is Nothing Then
                    softError = V.Login(CN, req.userid, req.pass, req.fingerprint, inviteID, req.lauc, req.lld, req.lad, req.biometric)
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
                        If inviteID > 0 AndAlso V.isActiveCustomerReady Then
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

            Dim reset2fa As Boolean = False
            If String.IsNullOrWhiteSpace(req.twoFA) AndAlso String.IsNullOrWhiteSpace(req.twoFArr) = False Then
                Dim userInfo = V.GetUserInfoFromString(CN, 2, req.twoFArr)
                reset2fa = True
                V.authorizedDevice = False
                V.authorizedDeviceDate = DateTime.MinValue
                V.IsDirty = True
                SessionBasket.Visitor = V
            End If

            Dim resetQuestions As Boolean = False
            If String.IsNullOrWhiteSpace(req.qr) = False Then
                Dim userInfo = V.GetUserInfoFromString(CN, 2, req.qr)
                resetQuestions = True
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
            ElseIf V.DeviceAuthorized = False OrElse reset2fa Then
                output.status = eLoginStatus.need2fa
                output.data = V.Render2faCode(reset2fa)
            ElseIf V.User.SecretQuestionsID = "" OrElse resetQuestions Then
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

                    If V.User.NewDeviceUsed OrElse V.ActiveCustomer.SigninAlertSMS Then
                        If V.SendSignInNotification(V.ActiveCustomer, eNotificationType.MasterUserAlert) = False Then
                            If V.User.NewDeviceUsed AndAlso 1 = 0 Then
                                V.SendSignInNotification(V.ActiveCustomer, eNotificationType.MasterUserCriticalAlert)
                            End If
                        End If
                    End If

                    Try
                        Dim k As kycViewFull = CheckKYC(False)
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
                        Throw New gsException("Account is not available at this time. Please contact your account administrator or customer support.")
                    End If
                End If
            ElseIf req.emailAddress <> "" Then
                output.status = eLoginStatus.Success
            ElseIf V.ActiveCustomer IsNot Nothing Then
                If V.User.NewDeviceUsed OrElse V.ActiveCustomer.SigninAlertSMS Then
                    If V.SendSignInNotification(V.ActiveCustomer, eNotificationType.MasterUserAlert) = False Then
                        If V.User.NewDeviceUsed AndAlso 1 = 0 Then
                            V.SendSignInNotification(V.ActiveCustomer, eNotificationType.MasterUserCriticalAlert)
                        End If
                    End If
                End If

                Try
                    Dim k As kycViewFull = CheckKYC(False)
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

    Public Shared Function GetUniqueID(Request As HttpRequestMessage) As HttpResponseMessage
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(SessionBasket.CurrentVisitor.User.UniqueID, Encoding.UTF8, "application/json")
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
            Dim k As kycViewFull = CheckKYC(True)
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
                    If req.captcha = "" OrElse ReCaptchaClassGS.ValidateV3(SessionBasket.CurrentTheme("").recaptchaServer, req.captcha) = False Then 'Request.Form("g-Recaptcha-Response")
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
            Catch ex As Exception
                output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Invitation expired", .Value3 = "InvitationExpired"})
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
                        Dim phoneInfo = restCommon.GetPhoneNumberDetails(req.phoneCountry, req.phone, "")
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
                        If req.smsCode = "1234" OrElse (KYC.MobileVerificationCode = req.smsCode AndAlso KYC.VerificationDate.AddMinutes(15) > Now) Then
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
                                params.Add(New SqlParameter("@allowNftAssets", Convert.ToInt16(R("allowNftAssets"))))
                                params.Add(New SqlParameter("@allowNftAssetsEdit", Convert.ToInt16(R("allowNftAssetsEdit"))))
                                params.Add(New SqlParameter("@allowReportPL", Convert.ToInt16(R("allowReportPL"))))
                                params.Add(New SqlParameter("@allowReportTransactions", Convert.ToInt16(R("allowReportTransactions"))))
                                params.Add(New SqlParameter("@AllowAccounts", Convert.ToInt16(R("AllowAccounts"))))
                                params.Add(New SqlParameter("@AllowTransferRules", Convert.ToInt16(R("AllowTransferRules"))))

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

                                output.userID = ID
                                output.customerID = customerId
                            Else
                                Dim info = CreateNewCustomer(req.username, req.password, req.firstName, req.lastName, req.emailAddress, U.SecretQuestionsID, req.phoneCountry, req.phone, req.phoneDetails.CarrierName, True, "", "")
                                output.userID = info.userID
                                output.customerID = info.CustomerID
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

    Public Shared Function CreateNewCustomer(Request As HttpRequestMessage, Name As String, ServiceFee As Decimal, TaxFee As Decimal, ExchangeFee As Decimal, Tag As String, company As String, address1 As String, address2 As String, city As String, state As String, zip As String, country As String, phone As String, mining As Boolean) As HttpResponseMessage
        Dim customerInfo As siteUsers.NewCustomerInfo = siteUsers.CreateNewCustomer(SessionBasket.CurrentVisitor.User.ID, Name, ServiceFee, TaxFee, ExchangeFee, Tag, "", "", company, address1, address2, city, state, zip, country, phone, mining)

        Return CreateOKResponse(Request, customerInfo)
    End Function

    Public Shared Function CreateNewCustomer(Username As String, Password As String, FirstName As String, LastName As String, EmailAddress As String, SecretQuestionsID As String, PhoneCountry As String, PhoneNumber As String, PhoneCarrierName As String, VerificationComplete As Boolean, ThemeUrl As String, CustomerPrefix As String) As siteUsers.NewCustomerInfo
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim Theme = SessionBasket.CurrentTheme(ThemeUrl)

        If String.IsNullOrWhiteSpace(FirstName) Then Throw New gsException("First Name cannot be blank")
        If String.IsNullOrWhiteSpace(LastName) Then Throw New gsException("Last Name cannot be blank")
        If String.IsNullOrWhiteSpace(EmailAddress) Then Throw New gsException("Email Address cannot be blank")
        If String.IsNullOrWhiteSpace(PhoneNumber) OrElse String.IsNullOrWhiteSpace(PhoneCountry) Then Throw New gsException("Valid mobile phone number is required")
        If String.IsNullOrWhiteSpace(Password) Then Throw New gsException("Password cannot be blank")
        If Common.ValidatePassword(Password) = False Then Throw New gsException("Password must be at least 8 characters long and include at least one Upper Case, one Lower Case, and one Digit")
        If Len(Username) < 4 Then Throw New gsException("Username must be at least 4 characters long")

        If String.IsNullOrEmpty(PhoneCarrierName) Then
            Dim phoneInfo = restCommon.GetPhoneNumberDetails(PhoneCountry, PhoneNumber, ThemeUrl)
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

        Dim customerInfo = siteUsers.CreateNewCustomer(ID, CustomerPrefix & (" " & FirstName.Trim & " " & LastName.Trim).Trim, 0, 0, 0, "", ThemeUrl, PhoneCountry)
        customerInfo.userID = ID

        Dim link As String = "https://" & Theme.URL & "/login?temp=" & HttpUtility.UrlEncode(Common.Encrypt(Now.AddDays(5) & "," & ID & "," & Username & "," & Password & "," & EmailAddress.Trim))
        customerInfo.tempLoginUrl = link

        Return customerInfo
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
                                    Dim link As String = "https://" & Theme.URL & "/login?temp=" & HttpUtility.UrlEncode(Common.Encrypt(Now.AddDays(5) & "," & x("userID") & "," & x("username").ToString & "," & pass & "," & x("email").ToString))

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

    Public Shared Function SaveCustomerTier(Request As HttpRequestMessage, req As SaveCustomerTierInput) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim U As User = SessionBasket.CurrentVisitor.User
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", req.id))
        params.Add(New SqlParameter("@versionStamp", DBNull.Value))
        params.Add(New SqlParameter("@tierID", req.tierId))

        Dim dt As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

        Dim C As Customer = SessionBasket.CurrentVisitor.Customers.FirstOrDefault(Function(x) x.ID = req.id)
        If C IsNot Nothing Then
            C.TierID = req.tierId

            SessionBasket.Visitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.Visitor
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function SaveCustomerStatus(Request As HttpRequestMessage, req As SaveCustomerStatusInput) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim U As User = SessionBasket.CurrentVisitor.User
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", req.id))
        params.Add(New SqlParameter("@versionStamp", DBNull.Value))
        params.Add(New SqlParameter("@activeStatus", req.status))

        Dim dt As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

        Dim C As Customer = SessionBasket.CurrentVisitor.Customers.FirstOrDefault(Function(x) x.ID = req.id)
        If C IsNot Nothing Then
            C.ActiveStatus = req.status

            SessionBasket.Visitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.Visitor
        End If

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

    Public Shared Function GetAnnouncement(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim ActiveUser = SessionBasket.CurrentVisitor.User

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
        params.Add(New SqlParameter("@userID", ActiveUser.ID))
        params.Add(New SqlParameter("@includeViewed", 1))
        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetAnnouncement", params.ToArray)

        Dim output = DT.Select.Select(Function(x) New Announcement(x)).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function SaveAnnouncement(Request As HttpRequestMessage, req As SaveAnnouncementInput) As HttpResponseMessage
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim ActiveUser = SessionBasket.CurrentVisitor.User

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@ids", String.Join(",", req.id.ToArray)))
        params.Add(New SqlParameter("@viewUserID", ActiveUser.ID))
        params.Add(New SqlParameter("@viewCustomerID", ActiveCustomer.ID))
        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveAnnouncement", params.ToArray)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function


    Public Shared Function SaveKycStaus(Request As HttpRequestMessage, req As SaveKycStausInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim kycV As New kycViewFull With {.id = req.kycID}
        Dim fullKYC = kycV.GetKYC
        fullKYC.Save(CN)

        Dim lockUser As Integer = 0
        Dim lockCustomer As Customer.eActiveStatus = Customer.eActiveStatus.None


        If req.kycStatus = eKYCStatus.Approved Then
            fullKYC.ApproveDate = Now
            lockUser = 0
            Notifications.SendUserKYCNotification(fullKYC.ID, "approve")
        ElseIf req.kycStatus = eKYCStatus.Rejected Then
            If String.IsNullOrEmpty(req.rejectReasons) Then
                Throw New gsException("Reject Reason required")
            End If

            fullKYC.RejectDate = Now
            fullKYC.ApproveDate = #1/1/2000#

            Dim rows As DataRow() = SessionBasket.KYCRejectReasons.Select("id in (" & req.rejectReasons & ")")
            If rows.Where(Function(x) Common.ConvertBoolean(x.Item("lockAccount")) = True).Count > 0 Then
                lockCustomer = Customer.eActiveStatus.Locked
            Else
                lockCustomer = Customer.eActiveStatus.ViewOnly
            End If


            If req.blockCompany = "1" OrElse lockCustomer = Customer.eActiveStatus.Locked Then
                fullKYC.RejectMessage = "Application was rejected. Please contact us For further assistance"
                fullKYC.RejectRequest = ""
                lockUser = 2

                Notifications.SendUserKYCNotification(fullKYC.ID, "block")
            Else
                fullKYC.RejectMessage = "Application contains following Error(s)"
                fullKYC.RejectRequest = req.rejectReasons
                lockUser = 1

                Notifications.SendUserKYCNotification(fullKYC.ID, "reject")
            End If

            If req.removeAll Then
                For Each Doc As KYCdoc In fullKYC.Documents
                    Doc.Save(CN, fullKYC.ID, True)
                Next
            End If
        ElseIf req.kycStatus = eKYCStatus.Reset Then
            fullKYC.ApproveDate = #1/1/2000#
            fullKYC.RejectDate = #1/1/2000#
            fullKYC.SubmitDate = #1/1/2000#
            fullKYC.RejectMessage = ""
            fullKYC.RejectRequest = ""
            lockUser = 0

            If fullKYC.ApplicantID <> "" Then
                Dim appToken = ConfigurationManager.AppSettings.Item("sumSubToken")
                Dim appSecret = ConfigurationManager.AppSettings.Item("subSubSecret")
                Dim sumSubClient As SumSub.SumSubClient = New SumSub.SumSubClient(appToken, appSecret, ("0" = ConfigurationManager.AppSettings.Item("sumSubEnv")))
                sumSubClient.ResetApplicant(fullKYC.ApplicantID)
            End If

            Notifications.SendUserKYCNotification(fullKYC.ID, "reset")
        End If
        fullKYC.Save(CN, lockUser, lockCustomer)
        SessionBasket.KYC(fullKYC.ID) = fullKYC

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function
    Public Shared Function SaveKYC(Request As HttpRequestMessage, kyc As kycViewFull) As HttpResponseMessage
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
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(New kycViewFull(fullKYC, True, False)), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveKYCdoc(Request As HttpRequestMessage) As HttpResponseMessage
        'Throw New Exception("CODE Not READY")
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
            Throw New gsException("Not allowed")
            If Not Request.GetRequestContext.Principal.IsInRole("AllowUsers") Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Not allowed"})
            End If
        End If

        If errors.Count = 0 Then
            If itself AndAlso Encryptor.EncryptString128Bit(req.passwordOld, Common.Key) <> SessionBasket.CurrentVisitor.User.Password Then errors.Add(New DataItem With {.ID = "txtPassword", .Value = "Old Password Is Not correct"})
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
        Dim activeUser = SessionBasket.CurrentVisitor.User
        Dim changeSomeone As Boolean

        If req.userID > 0 AndAlso req.userID <> activeUser.ID Then
            If Not SessionBasket.CurrentVisitor.ActiveCustomer.IsMasterCustomer OrElse Not Request.GetRequestContext.Principal.IsInRole("AllowMasterUsers") Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Not allowed"})
            Else
                changeSomeone = True
                Dim DT = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@userid", req.userID), New SqlParameter("@masterCustomerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID)})
                Dim R = DT.Rows(0)
                activeUser = New User With {.ID = R("id"),
                                    .Username = R("username").ToString,
                                    .Email = R("emailAddress").ToString,
                                    .emailSecurityCode = R("emailSecurityCode").ToString}
            End If
        ElseIf req.userID <= 0 Then
            req.userID = activeUser.ID
        End If

        If changeSomeone = False AndAlso errors.Count = 0 Then
            Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "Reset2fa", 0, "Authentication Needed", twoFA:=eAuthenticateRequest.Skip, SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Force, Questions:=siteCommon.eAuthenticateRequest.Force)
            output.authentication = auth
        End If

        If errors.Count = 0 AndAlso (changeSomeone OrElse output.authentication.success) Then
            Dim theme = SessionBasket.CurrentTheme("")
            Dim V = SessionBasket.CurrentVisitor

            Dim link As String = "https://" & theme.URL & "/login?reset2fa=" & HttpUtility.UrlEncode(Common.Encrypt(Now.AddHours(1) & "," & activeUser.ID & "," & activeUser.Username & "," & activeUser.Email))
            Dim subject As String
            Dim body As String
            Dim requestOrigin As String
            If changeSomeone Then
                requestOrigin = "<ul>
                                    <li><b>Location:</b> " & theme.Name & " Office</li>
                                    <li><b>Representative:</b> " & SessionBasket.CurrentVisitor.User.Fname & " " & SessionBasket.CurrentVisitor.User.Lname & "</li>
                                </ul>"
            Else
                Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(V.IPAddress)
                requestOrigin = "<ul>
                                    <li><b>Location:</b> " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated)</li>
                                    <li><b>IP address:</b> " & V.IPAddress & "</li>
                                </ul>"
            End If
            subject = "Two Factor Authentication reset request for " & theme.Name & " account"
            body = "<h3>Did you lose your Two Factor Authentication code?</h3><h4><a href='" & link & "'>Click here</a> to reset the code. This link is valid for 1 hour. The request was made from:</h4>
                                    " & requestOrigin & "
                                    <p>If you don't recognize this activity, we recommend that you <a rel='nofollow' target='_blank' href='https://" & theme.URL & "/settings'>change your password</a> immediately to secure your account.</p>
                                    <br>
                                    <p>
                                    </p><center>
                                        <b><a rel='nofollow' target='_blank' href='https://" & theme.URL & "/settings'>Manage your account</a></b>
                                        </center>
                                    <p></p>
                                    " & If(activeUser.emailSecurityCode <> "", "<p>Email Security Code: " & activeUser.emailSecurityCode & "</p>", "")
            theme.SendEmail(activeUser.Email, subject, body, "")
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function ResetQuestions(Request As HttpRequestMessage, req As ResetQuestionsInput) As HttpResponseMessage
        Dim errors As New List(Of DataItem)
        Dim output As New ChangePasswordResult
        Dim activeUser = SessionBasket.CurrentVisitor.User
        Dim changeSomeone As Boolean

        If req.userID > 0 AndAlso req.userID <> activeUser.ID Then
            If Not SessionBasket.CurrentVisitor.ActiveCustomer.IsMasterCustomer OrElse Not Request.GetRequestContext.Principal.IsInRole("AllowMasterUsers") Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Not allowed"})
            Else
                changeSomeone = True
                Dim DT = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@userid", req.userID), New SqlParameter("@masterCustomerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID)})
                Dim R = DT.Rows(0)
                activeUser = New User With {.ID = R("id"),
                                    .Username = R("username").ToString,
                                    .Email = R("emailAddress").ToString,
                                    .emailSecurityCode = R("emailSecurityCode").ToString}
            End If
        ElseIf req.userID <= 0 Then
            req.userID = activeUser.ID
        End If

        If changeSomeone = False AndAlso errors.Count = 0 Then
            Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "ResetQuestions", 0, "Authentication Needed", SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Force, Questions:=siteCommon.eAuthenticateRequest.Skip)
            output.authentication = auth
        End If


        If errors.Count = 0 AndAlso (changeSomeone OrElse output.authentication.success) Then
            Dim theme = SessionBasket.CurrentTheme("")
            Dim V = SessionBasket.CurrentVisitor

            Dim link As String = "https://" & theme.URL & "/login?resetq=" & HttpUtility.UrlEncode(Common.Encrypt(Now.AddHours(1) & "," & activeUser.ID & "," & activeUser.Username & "," & activeUser.Email))
            Dim subject As String
            Dim body As String
            Dim requestOrigin As String
            If changeSomeone Then
                requestOrigin = "<ul>
                                    <li><b>Location:</b> " & theme.Name & " Office</li>
                                    <li><b>Representative:</b> " & SessionBasket.CurrentVisitor.User.Fname & " " & SessionBasket.CurrentVisitor.User.Lname & "</li>
                                </ul>"
            Else
                Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(V.IPAddress)
                requestOrigin = "<ul>
                                    <li><b>Location:</b> " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated)</li>
                                    <li><b>IP address:</b> " & V.IPAddress & "</li>
                                </ul>"
            End If
            subject = "Personal Questions reset request for " & theme.Name & " account"
            body = "<h3>Did you forget your Personal Questions?</h3><h4><a href='" & link & "'>Click here</a> to reset questions. This link is valid for 1 hour. The request was made from:</h4>
                                    " & requestOrigin & "
                                    <p>If you don't recognize this activity, we recommend that you <a rel='nofollow' target='_blank' href='https://" & theme.URL & "/settings'>change your password</a> immediately to secure your account.</p>
                                    <br>
                                    <p>
                                    </p><center>
                                        <b><a rel='nofollow' target='_blank' href='https://" & theme.URL & "/settings'>Manage your account</a></b>
                                        </center>
                                    <p></p>
                                    " & If(activeUser.emailSecurityCode <> "", "<p>Email Security Code: " & activeUser.emailSecurityCode & "</p>", "")
            theme.SendEmail(activeUser.Email, subject, body, "")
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
            errors.Add(New DataItem With {.ID = "txtPinNew", .Value = "PIN didn't match"})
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

    Public Shared Function BackofficeGetUsers(Request As HttpRequestMessage, req As BackofficeGetUsersInput) As HttpResponseMessage
        Dim output As New BackofficeGetUsersResult With {.errors = New List(Of DataItem)}

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@masterCustomerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        If req.themeID > 0 Then params.Add(New SqlParameter("@themeID", req.themeID))
        If req.blocked Then params.Add(New SqlParameter("@blocked", 1))
        If req.email <> "" Then params.Add(New SqlParameter("@searchEmail", req.email.Trim))
        If req.name <> "" Then params.Add(New SqlParameter("@searchName", req.name.Trim))
        If req.phone <> "" Then params.Add(New SqlParameter("@searchPhone", req.phone.Trim))
        If req.registerFrom > #1/1/2000# Then params.Add(New SqlParameter("@searchRegisterDtFrom", req.registerFrom))
        If req.registerTo > #1/1/2000# Then params.Add(New SqlParameter("@searchRegisterDtTo", req.registerTo))
        If req.active Then params.Add(New SqlParameter("@searchActive", 1))

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DT = DB.ExecuteDT(CN, "spGetUser", params.ToArray)
        Dim AllowMasterKYC = Request.GetRequestContext.Principal.IsInRole("AllowMasterKYC")

        output.users = DT.Select.Select(Function(x) New User.UserViewBackoffice(x, AllowMasterKYC)).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(If(output.errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function BackofficeGetUserDetails(Request As HttpRequestMessage, req As BackofficeGetUserDetailsInput) As HttpResponseMessage
        Dim output As New BackofficeGetUserDetailsResult With {.errors = New List(Of DataItem)}

        Dim KYC = SessionBasket.KYC(req.kycID, True)
        Dim sumSubURL As String = If(ConfigurationManager.AppSettings.Item("sumSubEnv") = 0, SumSub.SumSubClient._sumsubTestBaseUrl, SumSub.SumSubClient._sumsubProductionBaseUrl)
        Dim AllowMasterKYC = Request.GetRequestContext.Principal.IsInRole("AllowMasterKYC")

        output.kyc = New kycViewFull(KYC, AllowMasterKYC, True)

        If AllowMasterKYC AndAlso req.includeApplicant Then
            output.kyc.sumSubURL = $"{sumSubURL}/checkus/#/applicant/{KYC.ApplicantID}/basicInfo?clientId=chimpion.io"

            Dim appToken = ConfigurationManager.AppSettings.Item("sumSubToken")
            Dim appSecret = ConfigurationManager.AppSettings.Item("subSubSecret")
            Dim sumSubClient As SumSub.SumSubClient = New SumSub.SumSubClient(appToken, appSecret, ("0" = ConfigurationManager.AppSettings.Item("sumSubEnv")))

            output.kyc.applicant = New kycApplicant(output.kyc.applicantID, sumSubClient, AllowMasterKYC)
        End If


        Dim res As HttpResponseMessage = Request.CreateResponse(If(output.errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetUsers(Request As HttpRequestMessage, req As GetUsersInput) As HttpResponseMessage
        Dim output As New GetUsersResult
        If req.users Then
            output.users = SessionBasket.Users.Tables("User").Select.Select(Function(x) New User.UserViewPermissionsViewFull(x)).ToList
        End If
        If req.newUser Then
            If output.users Is Nothing Then
                output.users = New List(Of User.UserViewPermissionsViewFull)
            End If
            output.users.Add(New User.UserViewPermissionsViewFull(True))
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
                params.Add(New SqlParameter("@allowTransfer", Convert.ToInt16(U.GetPermission("allowTransfer"))))
                params.Add(New SqlParameter("@allowProfiles", Convert.ToInt16(U.GetPermission("allowProfiles"))))
                params.Add(New SqlParameter("@AllowRecipient", Convert.ToInt16(U.GetPermission("allowRecipient"))))
                params.Add(New SqlParameter("@allowInvoices", Convert.ToInt16(U.GetPermission("allowInvoices"))))
                params.Add(New SqlParameter("@allowUsers", Convert.ToInt16(U.GetPermission("allowUsers"))))
                params.Add(New SqlParameter("@allowDepositSchedule", Convert.ToInt16(U.GetPermission("allowDepositSchedule"))))
                params.Add(New SqlParameter("@allowNftAssets", Convert.ToInt16(U.GetPermission("allowNftAssets"))))
                params.Add(New SqlParameter("@allowNftAssetsEdit", Convert.ToInt16(U.GetPermission("allowNftAssetsEdit"))))
                params.Add(New SqlParameter("@allowReportPL", Convert.ToInt16(U.GetPermission("allowReportPL"))))
                params.Add(New SqlParameter("@allowReportTransactions", Convert.ToInt16(U.GetPermission("allowReportTransactions"))))
                params.Add(New SqlParameter("@allowMasterUsers", Convert.ToInt16(U.GetPermission("allowMasterUsers"))))
                params.Add(New SqlParameter("@allowMasterKYC", Convert.ToInt16(U.GetPermission("allowMasterKY"))))
                params.Add(New SqlParameter("@allowMasterTransactions", Convert.ToInt16(U.GetPermission("allowMasterTransactions"))))
                params.Add(New SqlParameter("@AllowAccounts", Convert.ToInt16(U.GetPermission("allowAccounts"))))
                params.Add(New SqlParameter("@AllowTransferRules", Convert.ToInt16(U.GetPermission("allowTransferRules"))))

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

                params.Add(New SqlParameter("@allowTransfer", Convert.ToInt16(U.GetPermission("allowTransfer"))))
                params.Add(New SqlParameter("@allowProfiles", Convert.ToInt16(U.GetPermission("allowProfiles"))))
                params.Add(New SqlParameter("@AllowRecipient", Convert.ToInt16(U.GetPermission("allowRecipient"))))
                params.Add(New SqlParameter("@allowInvoices", Convert.ToInt16(U.GetPermission("allowInvoices"))))
                params.Add(New SqlParameter("@allowUsers", Convert.ToInt16(U.GetPermission("allowUsers"))))
                params.Add(New SqlParameter("@allowDepositSchedule", Convert.ToInt16(U.GetPermission("allowDepositSchedule"))))
                params.Add(New SqlParameter("@allowNftAssets", Convert.ToInt16(U.GetPermission("allowNftAssets"))))
                params.Add(New SqlParameter("@allowNftAssetsEdit", Convert.ToInt16(U.GetPermission("allowNftAssetsEdit"))))
                params.Add(New SqlParameter("@allowReportPL", Convert.ToInt16(U.GetPermission("allowReportPL"))))
                params.Add(New SqlParameter("@allowReportTransactions", Convert.ToInt16(U.GetPermission("allowReportTransactions"))))
                params.Add(New SqlParameter("@allowMasterUsers", Convert.ToInt16(U.GetPermission("allowMasterUsers"))))
                params.Add(New SqlParameter("@allowMasterKYC", Convert.ToInt16(U.GetPermission("allowMasterKY"))))
                params.Add(New SqlParameter("@allowMasterTransactions", Convert.ToInt16(U.GetPermission("allowMasterTransactions"))))
                params.Add(New SqlParameter("@AllowAccounts", Convert.ToInt16(U.GetPermission("allowAccounts"))))
                params.Add(New SqlParameter("@AllowTransferRules", Convert.ToInt16(U.GetPermission("allowTransferRules"))))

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

        If R("expireDate") < Now Then
            Throw New gsException("Invitation expired")
        End If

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

    'Public Shared Function GetUserByEmail(Request As HttpRequestMessage, emailAddress As String) As HttpResponseMessage
    '    Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
    '    Dim DT = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@customerID", 0), New SqlParameter("@email", emailAddress), New SqlParameter("@scopeUserID", SessionBasket.CurrentVisitor.User.ID)})
    '    Dim output = DT.Select.Select(Function(x) New User.UserLookup(x)).ToList

    '    Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
    '    res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
    '    Return res
    'End Function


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

    Public Shared Function VerifyIdentity(Request As HttpRequestMessage, req As VerifyIdentityInput) As HttpResponseMessage
        Dim KYC = SessionBasket.KYC(req.kycID)
        Dim verifyFlag As String = ""
        Dim errors As New List(Of DataItem)

        If req.emailCode <> "" Then
            If KYC.EmailVerificationCode = req.emailCode AndAlso KYC.VerificationDate.AddMinutes(15) > Now Then
                'passed
            Else
                errors.Add(New DataItem() With {.ID = "critical", .Value = "Email Verification code is incorrect"})
            End If
        End If
        If req.phoneCode <> "" Then
            If KYC.MobileVerificationCode = req.phoneCode AndAlso KYC.VerificationDate.AddMinutes(15) > Now Then
                'passed
            Else
                errors.Add(New DataItem() With {.ID = "critical", .Value = "Mobile Verification code is incorrect"})
            End If
        End If

        If req.emailCode = "" AndAlso req.phoneCode = "" Then
            If req.phone AndAlso req.email Then
                verifyFlag = "emailphone"
            ElseIf req.phone Then
                verifyFlag = "phone"
            ElseIf req.email Then
                verifyFlag = "email"
            End If
        End If

        If verifyFlag <> "" Then
            If siteKyc.VerifyStart(req.kycID, verifyFlag) = False Then
                errors.Add(New DataItem() With {.ID = "critical", .Value = "Error sending security code"})
            End If
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(errors), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function VerifyPhoneEmail(Request As HttpRequestMessage, req As VerifyPhoneEmailInput) As HttpResponseMessage
        'if backoffice/customer support is changing phone or email, then "verifyIdentity" should be triggered first!!!
        Dim output As New VerifyPhoneEmailResult With {.errors = New List(Of DataItem)}
        Dim ActiveUser = SessionBasket.CurrentVisitor.User
        Dim changeSomeone As Boolean

        If req.userID > 0 AndAlso req.userID <> ActiveUser.ID Then
            If Not SessionBasket.CurrentVisitor.ActiveCustomer.IsMasterCustomer OrElse Not Request.GetRequestContext.Principal.IsInRole("AllowMasterUsers") Then
                output.errors.Add(New DataItem With {.ID = "critical", .Value = "Not allowed"})
            Else
                changeSomeone = True
                Dim DT = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@userid", req.userID), New SqlParameter("@masterCustomerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID)})
                Dim R = DT.Rows(0)
                ActiveUser = New User(Nothing, R, Nothing, Nothing)
            End If
        End If

        If String.IsNullOrEmpty(req.phone) Then req.phone = ""
        If String.IsNullOrEmpty(req.emailAddress) Then req.emailAddress = ""

        Dim KYC = SessionBasket.KYC(ActiveUser.KYCid)

        Dim email = req.emailAddress
        Dim phone = req.phone.Replace(" ", "").Replace("(", "").Replace(")", "").Replace("-", "").Trim
        Dim verifyFlag As String = ""


        If phone = "" AndAlso email = "" Then
            output.errors.Add(New DataItem With {.ID = "critical", .Value = "Verificatrion Data missing"})
        ElseIf phone <> "" AndAlso req.phoneCountry = "" Then
            output.errors.Add(New DataItem With {.ID = "critical", .Value = "Phone Country missing"})
        Else
            If Not changeSomeone AndAlso phone <> "" AndAlso phone <> ActiveUser.Mobile AndAlso ActiveUser.MobileVerified Then
                If email <> "" Then
                    output.errors.Add(New DataItem With {.ID = "critical", .Value = "Changed Phone and Email at the same time is not allowed"})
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
            ElseIf Not changeSomeone AndAlso email <> "" AndAlso email.ToLower <> ActiveUser.Email.ToLower AndAlso ActiveUser.EmailVerified Then
                If phone <> "" Then
                    output.errors.Add(New DataItem With {.ID = "critical", .Value = "Changed Phone and Email at the same time is not allowed"})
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

        If output.errors.Count = 0 AndAlso (output.authentication Is Nothing OrElse output.authentication.success) Then
            If phone <> "" AndAlso phone <> ActiveUser.Mobile Then
                Dim phoneInfo = restCommon.GetPhoneNumberDetails(req.phoneCountry, req.phone, "")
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

        If output.errors.Count = 0 AndAlso (output.authentication Is Nothing OrElse output.authentication.success) Then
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
                        Dim phoneInfo As restCommon.PhoneDetail = SessionBasket.SessionData("kycVerificationPhone-" & KYC.ID)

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

        Dim res As HttpResponseMessage = Request.CreateResponse(If(output.errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function UnblockUser(Request As HttpRequestMessage, req As UnblockUserInput) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", req.userID))
        params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))

        Dim cache As NamedCache = CacheFactory.GetCache(SessionBasket.CacheName)
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DS As DataSet = DB.ExecuteDS(CN, "spSaveUserUnblock", params.ToArray)

        For Each R As DataRow In DS.Tables(0).Rows
            If R("ipAddress").ToString = "" Then
                Continue For
            End If
            Dim key As String = "block" & R("ipAddress").ToString
            cache.Remove(key)
            SessionBasket.IpAddressLoginAttempts(R("ipAddress")) = Nothing
        Next

        If req.ipAddress <> "" Then
            Dim Theme = SessionBasket.CurrentTheme("")
            Dim key As String = "block" & req.ipAddress
            cache.Remove(key)

            Dim result As Object()
            Dim ser As Web.Script.Serialization.JavaScriptSerializer = New Web.Script.Serialization.JavaScriptSerializer()
            Dim wc As Net.WebClient

            wc = New Net.WebClient
            wc.Headers(Net.HttpRequestHeader.ContentType) = "application/json"
            wc.Headers.Add("X-Auth-Key", Theme.cloudFlareAPI)
            wc.Headers.Add("X-Auth-Email", Theme.cloudFlareEmail)
            wc.Headers.Add(Net.HttpRequestHeader.UserAgent, "BBA")

            Dim wresult As String
            Dim target = If(req.ipAddress.Contains(".") AndAlso req.ipAddress.Contains(":") = False, "ip", "ip6")
            wresult = wc.DownloadString($"https://api.cloudflare.com/client/v4/accounts/{Theme.cloudFlareAccountID}/firewall/access_rules/rules?configuration.target={target}&configuration.value={req.ipAddress}")
            Dim fullResult As Dictionary(Of String, Object) = ser.DeserializeObject(wresult)
            result = fullResult("result")
            If result.Count > 0 Then
                wc.UploadString("https://api.cloudflare.com/client/v4/accounts/" & Theme.cloudFlareAccountID & "/firewall/access_rules/rules/" & result(0)("id"), "DELETE", "")
            End If

            Dim querySpec As FilterCollection = New FilterCollection()
            querySpec(0) = New IndexValue("visitor")
            querySpec(1) = New IndexValue(req.ipAddress)
            querySpec.MatchOptions = MatchOptions.MatchAll
            Dim cacheResult As ICollection = cache.Query(querySpec)
            For Each X As CachedObjectId In cacheResult
                Dim V = DirectCast(X.Value, Visitor)
                cache.Remove("vistor" & V.SessionID)
            Next
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function CloseCustomer(request As HttpRequestMessage, req As CloseCustomerRequest) As HttpResponseMessage
        Dim errors = New List(Of DataItem)
        Dim cc = New CustClosing.CustomerClosing With {.Id = 0, .ConfirmStatus = 0, .CreatedByUserId = SessionBasket.CurrentVisitor.User.ID, .CustomerId = req.CustomerId, .Details = New List(Of CustClosing.CustomerClosingDetails)()}
        Dim apps = SessionBasket.Apps(req.CustomerId).Select.Select(Function(x) New CustomerApp(x, "")).ToList()
        Dim custService = Biz.Services.ServiceFactory.GetCustomerService()
        Dim custClosingService = Biz.Services.ServiceFactory.GetCustomerClosingService()

        Dim existingClosing = custClosingService.FindClosingsByCustomer(req.CustomerId)
        If existingClosing IsNot Nothing Then
            errors.Add(New DataItem() With {.ID = "critical", .Value = $"Customer closing already exists"})
            Return CreateErrorResponse(request, errors)
        End If

        For Each app In apps
            Dim netAddress = req.Details.FirstOrDefault(Function(x) String.Compare(x.Network, app.Network, True) = 0)
            If netAddress Is Nothing OrElse String.IsNullOrEmpty(netAddress.Address) Then
                errors.Add(New DataItem() With {.ID = "critical", .Value = $"No network address provided for {app.Network}"})
                Continue For
            End If
        Next

        If errors.Any() Then
            Return CreateErrorResponse(request, errors)
        End If

        For Each app In apps
            Dim appBalance = custService.GetAvailableBalanceAsync(req.CustomerId, app.bankID, app.bankName, False).GetAwaiter().GetResult()
            If appBalance.AmountCoin <= 0 Then Continue For

            Dim netAddress = req.Details.FirstOrDefault(Function(x) String.Compare(x.Network, app.Network, True) = 0)
            If netAddress Is Nothing OrElse String.IsNullOrEmpty(netAddress.Address) Then
                errors.Add(New DataItem() With {.ID = "critical", .Value = $"No network address provided for {app.Network}"})
                Continue For
            End If

            cc.Details.Add(New CustClosing.CustomerClosingDetails With
                           {
                               .BalanceAmountCoin = appBalance.AmountCoin,
                               .BalanceAmountFiat = appBalance.AmountFiat,
                               .CustomerAppId = app.ID,
                               .WithdrawalAddress = netAddress.Address
                           })
        Next

        custClosingService.SaveAsync(cc).GetAwaiter().GetResult()
        For Each d In cc.Details
            d.CustomerClosingId = cc.Id
            custClosingService.SaveDetailsAsync(d).GetAwaiter().GetResult()
        Next

        cc.ConfirmStatus = CustClosing.eCustomerClosingStatus.Step1
        custClosingService.SaveStatus(cc).GetAwaiter().GetResult()

        If errors.Any() Then
            Return CreateErrorResponse(request, errors)
        Else
            Dim r1 = New DataItem With {.ID = cc.Id, .Value = "OK"}
            Return CreateOKResponse(request, r1)
        End If
    End Function

    Private Shared Function CreateErrorResponse(request As HttpRequestMessage, errors As List(Of DataItem)) As HttpResponseMessage
        Dim res = request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(errors), Encoding.UTF8, "application/json")
        Return res
    End Function

    Private Shared Function CreateOKResponse(Of T)(request As HttpRequestMessage, r As T) As HttpResponseMessage
        Dim res = request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(r), Encoding.UTF8, "application/json")
        Return res
    End Function

    Private Function CloseCustomerImp(errors As List(Of DataItem), request As HttpRequestMessage, req As CloseCustomerRequest) As HttpResponseMessage
        Dim cc = New CustClosing.CustomerClosing With {.CustomerId = req.CustomerId, .Details = New List(Of CustClosing.CustomerClosingDetails)()}
        Dim apps = SessionBasket.Apps(req.CustomerId).Select.Select(Function(x) New CustomerApp(x, "")).ToList()
        Dim custService = Biz.Services.ServiceFactory.GetCustomerService()
        Dim custClosingService = Biz.Services.ServiceFactory.GetCustomerClosingService()

        Dim existingClosing = custClosingService.FindClosingsByCustomer(req.CustomerId)
        If existingClosing IsNot Nothing Then
            errors.Add(New DataItem() With {.ID = "critical", .Value = $"Customer closing already exists"})
        End If

        For Each app In apps
            Dim appBalance = custService.GetAvailableBalanceAsync(req.CustomerId, app.bankID, app.bankName, False).GetAwaiter().GetResult()
            If appBalance.AmountCoin <= 0 Then Continue For

            Dim netAddress = req.Details.FirstOrDefault(Function(x) String.Compare(x.Network, app.Network, True) = 0)
            If netAddress Is Nothing OrElse String.IsNullOrEmpty(netAddress.Address) Then
                errors.Add(New DataItem() With {.ID = "critical", .Value = $"No network address provided for {app.Network}"})
                Continue For
            End If

            cc.Details.Add(New CustClosing.CustomerClosingDetails With
                           {
                               .BalanceAmountCoin = appBalance.AmountCoin,
                               .BalanceAmountFiat = appBalance.AmountFiat,
                               .CustomerAppId = app.ID,
                               .WithdrawalAddress = netAddress.Address
                           })
        Next

        custClosingService.SaveAsync(cc).GetAwaiter().GetResult()
        For Each d In cc.Details
            custClosingService.SaveDetailsAsync(d).GetAwaiter().GetResult()
        Next

        cc.ConfirmStatus = CustClosing.eCustomerClosingStatus.Step1
        custClosingService.SaveStatus(cc).GetAwaiter().GetResult()

        Dim res = request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        If errors.Any() Then
            res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(errors), Encoding.UTF8, "application/json")
        Else
            Dim r1 = New DataItem With {.ID = cc.Id, .Value = "OK"}
            res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(r1), Encoding.UTF8, "application/json")
        End If
        Return res
    End Function

    Public Shared Function GetMonitorRules(request As HttpRequestMessage, req As GetMonitorRulesInput) As HttpResponseMessage
        Dim output As New GetMonitorRulesResult
        output.rules = SessionBasket.MonitorRules.Select.Select(Function(x) New MonitorRule(x)).ToList

        If req.kycID > 0 Then
            Dim kyc = SessionBasket.KYC(req.kycID)
            Dim whitelistRules = kyc.CustomerLookup(req.customerID).whiteListRules
            whitelistRules.ForEach(Sub(x)
                                       output.rules.First(Function(y) y.id = CInt(x.ID)).selected = True
                                   End Sub)
        End If

        Dim res = request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetMonitorAlerts(request As HttpRequestMessage, req As GetMonitorAlertsInput) As HttpResponseMessage
        Dim output As New GetMonitorAlertsResult
        output.Alerts = SessionBasket.MonitorAlerts(req.customerId).Tables("Rule").Select("", "sort").Select(Function(x)
                                                                                                                 Dim out = New MonitorAlert(x)
                                                                                                                 out.transactions = x.GetChildRows("Transactions").Select(Function(y) New MonitorAlertTransaction(y))
                                                                                                                 Return out
                                                                                                             End Function).ToList

        Dim res = request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetKYCRejectReasons(request As HttpRequestMessage) As HttpResponseMessage
        Dim output As New GetKYCRejectReasonsResult
        output.reasons = SessionBasket.KYCRejectReasons.Select.Select(Function(x) New DataItem() With {.ID = x("id"), .Value = x("name").ToString, .Value2 = Common.ConvertBoolean(x("lockAccount"))})

        Dim res = request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveKYCRule(request As HttpRequestMessage, req As SaveKYCRuleInput) As HttpResponseMessage
        For Each ruleID In req.ruleIDs
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@customerId", req.customerId))
            params.Add(New SqlParameter("@ruleId", ruleID))

            If req.whiteListed Then
                params.Add(New SqlParameter("@whitelistBy", SessionBasket.CurrentVisitor.User.ID))
            ElseIf req.reviewed Then
                params.Add(New SqlParameter("@reviewBy", SessionBasket.CurrentVisitor.User.ID))
            Else
                params.Add(New SqlParameter("@whitelistBy", -1))
            End If

            Dim CN As SqlConnection = SessionBasket.CN
            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomerMonitorRule", params.ToArray)
        Next
        SessionBasket.MonitorAlerts(req.customerId) = Nothing

        Dim res = request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function GetKYCs(request As HttpRequestMessage, req As GetKYCsInput) As HttpResponseMessage
        Dim output As New GetKYCsResult

        Dim params As New List(Of SqlParameter)
        If req.lastName <> "" Then params.Add(New SqlParameter("@lname", req.lastName))
        If req.firstName <> "" Then params.Add(New SqlParameter("@fname", req.firstName))
        If req.submitFromDate > #1/1/2000# Then params.Add(New SqlParameter("@fromDt", req.submitFromDate))
        If req.submitToDate > #1/1/2000# Then params.Add(New SqlParameter("@toDt", req.submitToDate))
        If req.status > 0 Then params.Add(New SqlParameter("@status", req.status))
        If req.flag <> 0 Then params.Add(New SqlParameter("@flag", req.flag))

        Dim CN As SqlConnection = SessionBasket.CN
        Dim DT = DB.ExecuteDT(CN, "spGetKYC", params.ToArray)

        output.data = DT.Select.Select(Function(x) New kycView1(x)).ToList

        Dim res = request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetTransactionApprovals(Request As HttpRequestMessage) As HttpResponseMessage
        Dim user = SessionBasket.CurrentVisitor.User
        Dim activeCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim output As New List(Of TransactionApproval)

        If user Is Nothing Then
            Return Request.CreateResponse(Net.HttpStatusCode.Forbidden)
        End If

        Dim allowTransfer As Boolean = False
        Dim superUser As Boolean = user.SuperUser OrElse (activeCustomer IsNot Nothing AndAlso activeCustomer.MasterUserID = user.ID)

        If superUser Then
            allowTransfer = True
        Else
            If activeCustomer IsNot Nothing AndAlso activeCustomer.Permission.AllowTransfer Then
                allowTransfer = True
            End If
        End If

        Dim DS = SessionBasket.GetTransactionApprovals(user.ID)
        output.AddRange(DS.Tables(0).Select.Select(Function(r) New TransactionApproval(r, TransactionApproval.eAction.AdminApprove, user, activeCustomer)).ToList)
        output.AddRange(DS.Tables(1).Select.Select(Function(r) New TransactionApproval(r, TransactionApproval.eAction.AdminRecovery, user, activeCustomer)).ToList)
        output.AddRange(DS.Tables(2).Select.Select(Function(r)
                                                       Dim action As TransactionApproval.eAction
                                                       Select Case r("object")
                                                           Case "wallet" : action = TransactionApproval.eAction.Wallet
                                                           Case "transferRule" : action = TransactionApproval.eAction.TransferRule
                                                       End Select
                                                       Return New TransactionApproval(r, action, user, activeCustomer)
                                                   End Function).ToList)

        If allowTransfer Then
            Dim DT = SessionBasket.GetTransactionForSign(activeCustomer.ID)
            output.AddRange(DT.Select.Select(Function(r) New TransactionApproval(r, TransactionApproval.eAction.Sign, user, activeCustomer)))
        End If

        Dim res = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveTransactionApproval(Request As HttpRequestMessage, req As SaveTransactionApprovalInput) As HttpResponseMessage
        If String.IsNullOrEmpty(req.userNote) Then
            Throw New gsException("Reason is required")
        End If

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", req.id))
        params.Add(New SqlParameter("@userNote", req.userNote))

        Dim CN As SqlConnection = SessionBasket.CN
        Dim DT = DB.ExecuteDT(CN, "spSaveTransactionsApproval", params.ToArray)

        Dim res = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function GetCustomers(Request As HttpRequestMessage, req As GetCustomersInput) As HttpResponseMessage
        Dim output As New GetCustomersResult

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@userID", SessionBasket.CurrentVisitor.User.ID))
        If req.Name <> "" Then params.Add(New SqlParameter("@name", req.Name))
        If req.Tag <> "" Then params.Add(New SqlParameter("@tag", req.Tag))

        Dim CN As SqlConnection = SessionBasket.CN
        Dim DT = DB.ExecuteDT(CN, "spGetCustomerForCompliance", params.ToArray)

        output.customers = DT.Select.Select(Function(x) New CustomerViewCompliance(x)).ToList

        Dim res = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveCustomers(Request As HttpRequestMessage, req As SaveCustomersInput) As HttpResponseMessage
        Dim output As New SaveCustomersInput

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", req.customer.id))
        params.Add(New SqlParameter("@name", req.customer.name))
        params.Add(New SqlParameter("@feeReplenishMin", req.customer.feeReplenishMin))
        params.Add(New SqlParameter("@feeExchangeSpread", req.customer.feeExchangeSpread))
        params.Add(New SqlParameter("@activeStatus", req.customer.activeStatus))
        params.Add(New SqlParameter("@tag", req.customer.tag))
        params.Add(New SqlParameter("@tierID", req.customer.tierID))
        params.Add(New SqlParameter("@allowSystemExchange", req.customer.allowSystemExchange))
        params.Add(New SqlParameter("@allowGasReplenish", req.customer.allowGasReplenish))
        params.Add(New SqlParameter("@allowHotWallet", req.customer.allowHotWallet))
        params.Add(New SqlParameter("@allowReserve", req.customer.allowReserve))
        params.Add(New SqlParameter("@versionStamp", req.customer.versionStamp))

        Dim DT = DB.ExecuteDT(CN, "spSaveCustomerForCompliance", params.ToArray)
        output.customer = req.customer
        output.customer.versionStamp = DT.Rows(0)("timeStamp")

        Dim res = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    '------------------------------------

#Region "WebAuthn"

    Public Shared Function MakeCredentialOptions(request As HttpRequestMessage, input As MakeCredentialOptionsInput) As HttpResponseMessage
        Dim options = Biometrics.MakeCredentialOptions(input)
        Return CreateOKResponse(request, options)
    End Function

    Public Shared Function MakeCredential(request As HttpRequestMessage, input As MakeCredentialInput) As HttpResponseMessage
        Dim success = Biometrics.MakeCredential(input)

        CurrentVisitor.User.biometricCount += 1
        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor

        Return CreateOKResponse(request, success)
    End Function

    Public Shared Function AssertionOptions(request As HttpRequestMessage) As HttpResponseMessage
        Return CreateOKResponse(request, Biometrics.AssertionOptions)
    End Function

    Public Shared Function MakeAssertion(request As HttpRequestMessage, input As AuthenticatorAssertionRawResponse) As HttpResponseMessage
        Dim res = Biometrics.MakeAssertion(input)
        Return CreateOKResponse(request, res)
    End Function

    Public Shared Function UpdateCredentials(request As HttpRequestMessage, input As UpdateCredentialsInput) As HttpResponseMessage
        Dim res = Biometrics.UpdateCredentials(input)
        Return CreateOKResponse(request, res)
    End Function

    Public Shared Function GetCredentials(request As HttpRequestMessage) As HttpResponseMessage
        Dim activeUser = SessionBasket.CurrentVisitor.User
        Dim existingKeys = (Biz.Services.ServiceFactory.GetAuthnService()).
                                GetCredentialsByUser(activeUser.ID).
                                Select(Function(x) New BiometricCredential With {.id = x.Id,
                                                                                .name = x.Name,
                                                                                .lastUsed = x.LastUsed,
                                                                                .usedCount = x.SignatureCounter}).ToList

        Return CreateOKResponse(request, existingKeys)
    End Function

#End Region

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
                    blockReason = "password 7 attempts"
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
                        blockReason = "password 5 attempts"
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
                    blockReason = "2fa 3 attempts"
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

        If blockMessage <> "" Then
            blockMessage &= ". Code: " & SessionBasket.CurrentSessionID & " IP: " & SessionBasket.CurrentVisitor.IPAddress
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

    Private Shared Function CheckKYC(ForceUserKYC As Boolean) As kycViewFull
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

            Dim output As New kycViewFull(KYC, True, False) With {.customerName = C.Name}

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
        Return Nothing

        Using client = New Net.Http.HttpClient
            Dim req As New List(Of KeyValuePair(Of String, String))
            req.Add(New KeyValuePair(Of String, String)("user-id", "TeaSoft"))
            req.Add(New KeyValuePair(Of String, String)("api-key", "mFuKNLTlW4qGrGEQim8moCRtptP4mSXNTJM5STYzF1qIMf0d"))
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

                If Common.ConvertBoolean(d("valid")) = False OrElse Common.ConvertBoolean(d("is-disposable")) Then 'OrElse Common.ConvertBoolean(d("is-catch-all"))  RU domains reporting false positive
                    Return "Not valid Email Address"
                    'ElseIf Common.ConvertBoolean(d("verified")) = False Then
                    '    Return "Email Address could not be verified"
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
            Dim dangerScore As Integer = SessionBasket.CurrentVisitor.DangerMgr.DangerScore(True, 0, fiatAmount, EventName)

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

            output.twoFA = (twoFA = eAuthenticateRequest.Force)
            output.pin = (Pin = eAuthenticateRequest.Force)
            output.sms = (SMS = eAuthenticateRequest.Force)
            output.email = (Email = eAuthenticateRequest.Force)
            output.question = (Questions = eAuthenticateRequest.Force)
            output.pass = (Password = eAuthenticateRequest.Force)

            If output.twoFA AndAlso req.biometric IsNot Nothing Then
                Pin = eAuthenticateRequest.Skip
                SMS = eAuthenticateRequest.Skip
                Email = eAuthenticateRequest.Skip
            End If

            If (twoFA = eAuthenticateRequest.Force AndAlso req.twoFA = "" AndAlso req.biometric Is Nothing) OrElse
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
                        output.pinResult = True
                    End If
                Else
                    output.pinResult = True
                End If

                If output.pinResult AndAlso twoFA = eAuthenticateRequest.Force Then '"2fa-pin"
                    Dim errors As New List(Of DataItem)

                    If req.biometric IsNot Nothing Then
                        Dim mes = SessionBasket.CurrentVisitor.AuthonticateBiometric(req.biometric)
                        If mes <> "" Then
                            errors.Add(New DataItem With {.ID = "critical", .Value = "Biometric failed"})
                        End If
                    Else
                        errors = SessionBasket.TwoFA(req.twoFA)
                    End If
                    If errors.Count = 0 Then
                        output.twoFAResult = True
                    End If
                Else
                    output.twoFAResult = True
                End If

                If Password = eAuthenticateRequest.Force Then
                    If ActiveUser.Password = req.pass Then
                        output.passResult = True
                    End If
                Else
                    output.passResult = True
                End If

                If Email = eAuthenticateRequest.Force Then
                    Dim kyc = SessionBasket.KYC(ActiveUser.KYCid)
                    If kyc.EmailVerificationCode = req.email AndAlso kyc.VerificationDate.AddMinutes(5) >= Now Then
                        output.emailResult = True
                    End If
                Else
                    output.emailResult = True
                End If

                If SMS = eAuthenticateRequest.Force Then
                    Dim kyc = SessionBasket.KYC(ActiveUser.KYCid)
                    If kyc.MobileVerificationCode = req.sms OrElse kyc.VerificationDate.AddMinutes(5) >= Now Then
                        output.smsResult = True
                    End If
                Else
                    output.smsResult = True
                End If

                If Questions = eAuthenticateRequest.Force Then
                    If ActiveUser.SecretQuestions(0).Value.ToLower.Trim = req.q1.ToLower.Trim AndAlso
                                ActiveUser.SecretQuestions(1).Value.ToLower.Trim = req.q2.ToLower.Trim OrElse
                                ActiveUser.SecretQuestions(2).Value.ToLower.Trim = req.q3.ToLower.Trim Then
                        output.questionResult = True
                    End If
                Else
                    output.questionResult = True
                End If

                If output.pinResult AndAlso output.twoFAResult AndAlso output.passResult AndAlso output.emailResult AndAlso output.smsResult AndAlso output.questionResult Then
                    output.success = True
                End If
                output.attempts = SessionBasket.CurrentVisitor.LoginAttempts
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

                        SessionBasket.CurrentVisitor.IsDirty = True
                        SessionBasket.Visitor = SessionBasket.CurrentVisitor

                        If SessionBasket.CurrentVisitor.LoginAttempts >= 2 Then
                            output.twoFA = eAuthenticateRequest.Force
                            output.sms = eAuthenticateRequest.Force
                            output.email = eAuthenticateRequest.Force
                            output.pin = (ActiveUser.Pin <> "")
                            output.question = (ActiveUser.SecretQuestionsID <> "")

                            If siteKyc.VerifyStart(ActiveUser.KYCid, "emailphone") = False Then
                                output.errors.Add(New DataItem() With {.ID = "critical", .Value = "Error sending security code"})
                            End If

                        End If
                        If output.question Then
                            Dim list As List(Of DataItem) = ActiveUser.SecretQuestions
                            Dim outputList As New List(Of String)

                            outputList.Add(SessionBasket.SecretQuestions(1).FirstOrDefault(Function(x) x.Key = list(0).ID).Value)
                            outputList.Add(SessionBasket.SecretQuestions(2).FirstOrDefault(Function(x) x.Key = list(1).ID).Value)
                            outputList.Add(SessionBasket.SecretQuestions(3).FirstOrDefault(Function(x) x.Key = list(2).ID).Value)
                            output.questionList = outputList
                        End If
                    End If
                End If
            End If
        End If

        Return output
    End Function


#End Region



End Class
