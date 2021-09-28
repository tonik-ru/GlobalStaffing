Imports System.Data.SqlClient
Imports Google.Authenticator
Imports Newtonsoft.Json
Imports VaultClient

Public Class Login
    Inherits PageBase

    Public ThemePath As String
    Protected qrNeeded As Boolean = False
    Const captchaAttempts As Integer = 1
    Const forceRegistation As String = "EtkjEzD3nTOL8q"

    Public sumSubToken As String = ""
    Public sumSubFlow As String = ""
    Public sumSubURL As String = ""

    Public userID As String = ""
    Public customerID As String = ""
    Public customerName As String = ""

    Dim KYC As KYC = Nothing


    Enum eTab
        Login = 0
        Password = 1
        Authenticate = 2
        AccountList = 3
        Register = 4
        ForgotPass = 5
        Confirmation = 6
        Verify = 7
        Terms = 8
        Security = 9
        SecurityReset = 10
        KYC = 11
    End Enum

    Enum eKYCMode As Integer
        None = 0
        User = 1
        Customer = 2
    End Enum

    Private Function BlockCheck(BadCaptcha As Boolean, BadLogin As Boolean, Bad2fa As Boolean, mobilePhone As String, emailAddress As String, emailSecurityCode As String) As Boolean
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
            'Dim params As New List(Of SqlParameter)
            'params.Add(New SqlParameter("@operatorUserID", V.User.ID))
            'params.Add(New SqlParameter("@customerID", 0))
            'params.Add(New SqlParameter("@id", V.User.ID))
            'params.Add(New SqlParameter("@blockLevel", blockLevel))
            'params.Add(New SqlParameter("@blockReason", blockReason))
            'DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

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
            isLoginProcessed = True
            LoginShowError(blockMessage)
            butLogin.Visible = False
            mvLogin.ActiveViewIndex = eTab.Login
            altStylePage_wrp.Attributes("class") &= " login"
            gsLogo.Attributes("class") &= " lg"

            Return False
        Else
            Return True
        End If
    End Function

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If

            altStylePage_wrp.Attributes("class") = "altStylePage_wrp"
            gsLogo.Attributes("class") = "gs-logo-login db text-center"

            ThemePath = "/ContentTheme/" & CType(Web.HttpContext.Current.Items("themes"), Theme).ID & "/"

            If BlockCheck(False, False, False, "", "", "") = False Then
                'do nothing 
            ElseIf IsPostBack = False Then
                If Request.QueryString("invite") <> "" Then
                    PrepareInvitation()
                ElseIf Request.QueryString("register") = forceRegistation Then
                    PrepareRegistration()
                ElseIf Request.QueryString("reset") <> "" Then
                    PreparePassReset()
                ElseIf Request.QueryString("Authenticate") = "1" Then
                    RenderCode(SessionBasket.CurrentVisitor)
                    mvLogin.ActiveViewIndex = eTab.Authenticate
                    LoginShowError("Additional Authentication Required")
                ElseIf Request.QueryString("passreset") = "1" Then
                    mvLogin.ActiveViewIndex = eTab.Password
                    LoginShowError("Password Reset Required")
                ElseIf SessionBasket.CurrentVisitor?.User IsNot Nothing AndAlso SessionBasket.CurrentVisitor?.ActiveCustomer Is Nothing Then
                    CheckCompany()
                ElseIf Request.Cookies("invite") IsNot Nothing Then
                    PrepareInvitation()
                Else
                    If Request.QueryString("permission") = "0" Then
                        LoginShowError("You don't have required permission to access this page.")
                    ElseIf Request.QueryString("timeout") = "1" Then
                        LoginShowError("Session Expired.")
                    End If
                    mvLogin.ActiveViewIndex = eTab.Login
                    altStylePage_wrp.Attributes("class") &= " login"
                    gsLogo.Attributes("class") &= " lg"
                End If

                hTempID.Value = SessionBasket.RandomNumber(100, 99999999) * -1

                txtUsername.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "Username"))
                txtPassword.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "Password"))
                txtPasswordN.Attributes.Add("placehoder", LabelMgr.GetText(LabelMgr.eType.Label, "New Password"))
                txtPasswordC.Attributes.Add("placehoder", LabelMgr.GetText(LabelMgr.eType.Label, "pConfirmPass"))
                butauthenticate.Text = LabelMgr.GetText(LabelMgr.eType.Label, "Login")
                butSignupLogin.Text = LabelMgr.GetText(LabelMgr.eType.Label, "Login")
                lnkRetry.Text = LabelMgr.GetText(LabelMgr.eType.Label, "Retry")
                chkRememberCode.Text = LabelMgr.GetText(LabelMgr.eType.Label, "Remember This Device")
                lnkCompany.Text = LabelMgr.GetText(LabelMgr.eType.Label, "Proceed")
                txtNewEmail.Attributes.Add("placehoder", LabelMgr.GetText(LabelMgr.eType.Label, "Email Address"))
                txtNewFirst.Attributes.Add("placehoder", LabelMgr.GetText(LabelMgr.eType.Label, "First Name"))
                txtNewLast.Attributes.Add("placehoder", LabelMgr.GetText(LabelMgr.eType.Label, "Last Name"))
                txtNewUser.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "Username"))
                txtNewPassword.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "Password"))
                txtNewCofirm.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "Password"))
                butPreRegister.Text = LabelMgr.GetText(LabelMgr.eType.Label, "Continue")
                txtForgonEmail.Attributes.Add("placehoder", LabelMgr.GetText(LabelMgr.eType.Label, "Email Address"))
                txtEmailCode.Attributes.Add("placehoder", LabelMgr.GetText(LabelMgr.eType.Label, "pEmailCode"))
                txtMobileCode.Attributes.Add("placehoder", LabelMgr.GetText(LabelMgr.eType.Label, "pSMSCode"))
                butRegister.Text = LabelMgr.GetText(LabelMgr.eType.Label, "Register")
                txtQuestion1m.Attributes.Add("placehoder", LabelMgr.GetText(LabelMgr.eType.Label, "pAnswer"))
                txtQuestion2m.Attributes.Add("placehoder", LabelMgr.GetText(LabelMgr.eType.Label, "pAnswer"))
                txtQuestion3m.Attributes.Add("placehoder", LabelMgr.GetText(LabelMgr.eType.Label, "pAnswer"))
                butSecurity.Text = LabelMgr.GetText(LabelMgr.eType.Label, "Continue")
                butPreRegister2.Text = LabelMgr.GetText(LabelMgr.eType.Label, "Continue")
                butStartRegister.Text = LabelMgr.GetText(LabelMgr.eType.Label, "Agree and Continue")
            ElseIf Request.Form("g-Recaptcha-Response") <> "" AndAlso mvLogin.ActiveViewIndex <> eTab.ForgotPass AndAlso mvLogin.ActiveViewIndex <> eTab.Terms Then
                butLogin_Click(sender, e)
            Else
                If Request.QueryString("Authenticate") = "1" Then
                ElseIf Request.QueryString("passreset") = "1" Then
                ElseIf SessionBasket.CurrentVisitor?.User IsNot Nothing AndAlso SessionBasket.CurrentVisitor?.ActiveCustomer Is Nothing Then
                Else
                    altStylePage_wrp.Attributes("class") &= " login"
                    gsLogo.Attributes("class") &= " lg"
                End If
            End If

            If mvLogin.ActiveViewIndex = eTab.Terms Then
                altStylePage_wrp.Attributes("class") &= " terms"
            End If

            If qrNeeded = False Then
                If divError.Attributes("class").EndsWith("qrNotNeededError") = False Then
                    divError.Attributes("class") &= " qrNotNeededError"
                End If
            End If

            If mvLogin.ActiveViewIndex = eTab.Register Then
                LoadCountryDropdown()
            End If
        Catch ex As Exception
            LoginShowError(ex.ToString)
        End Try

    End Sub

    Private Sub LoadCountryDropdown()
        Dim prevSelection As String = cboPhoneCountry.SelectedValue
        If prevSelection = "" Then
            prevSelection = SessionBasket.CurrentVisitor.LocationCountry
            If prevSelection = "" Then
                prevSelection = "US"
            End If
        End If

        cboPhoneCountry.Items.Clear()
        Dim DS As DataSet = SessionBasket.Countries
        cboPhoneCountry.Items.Add(New ListItem("Country", ""))

        For Each R In DS.Tables(0).Rows
            If R("countryPhoneCode").ToString <> "" Then
                Dim countrybank As ListItem = New ListItem(R("CountryName"), R("countryCode"))
                countrybank.Attributes.Add("data-code", "+" & R("countryPhoneCode"))
                cboPhoneCountry.Items.Add(countrybank)

                If prevSelection = R("countryCode") Then
                    cboPhoneCountry.SelectedIndex = cboPhoneCountry.Items.Count - 1
                End If
            End If
        Next
    End Sub

    Dim isLoginProcessed As Boolean = False
    Private Sub butLogin_Click(sender As Object, e As EventArgs) Handles butLogin.Click
        If isLoginProcessed Then
            Exit Sub
        End If

        Try
            Dim softError As DataItem = Nothing
            Dim blocked As Boolean = False

            Dim V As Visitor = SessionBasket.CurrentVisitor
            Dim attempts As List(Of DateTime) = SessionBasket.IpAddressLoginAttempts(V.IPAddress)
            If attempts.Count >= captchaAttempts AndAlso hCaptchaFlag.Value = "1" Then
                If Request.Form("g-Recaptcha-Response") = "" Then
                    If BlockCheck(True, False, False, "", "", "") = True Then
                        softError = New DataItem() With {.ID = 10, .Value = LabelMgr.GetText(LabelMgr.eType.Err, "loginCaptcha")}
                    Else
                        blocked = True
                    End If
                ElseIf ReCaptchaClassGS.Validate(Request.Form("g-Recaptcha-Response")) = False Then
                    If BlockCheck(True, False, False, "", "", "") = True Then
                        softError = New DataItem() With {.ID = 10, .Value = LabelMgr.GetText(LabelMgr.eType.Err, "loginCaptcha")}
                    Else
                        blocked = True
                    End If
                End If
            End If

            If blocked = False AndAlso softError Is Nothing Then
                Dim inviteData As String() = Nothing
                Dim inviteID As Integer = 0
                Try
                    If ViewState("inviteData") IsNot Nothing Then
                        inviteID = ViewState("inviteData").Rows(0)("id")
                    Else
                        If Request.QueryString("invite") <> "" Then
                            inviteData = Split(Common.Decrypt(Request.QueryString("invite")), ",")
                        ElseIf Request.Cookies("invite") IsNot Nothing Then
                            Dim C As HttpCookie = Request.Cookies("invite")
                            inviteData = Split(Common.Decrypt(C.Item("data")), ",")
                        End If

                        If inviteData IsNot Nothing AndAlso inviteData.Length > 0 Then
                            Dim DT = DB.ExecuteDT(CN, "spGetUserInvite", New SqlParameter() {New SqlParameter("@id", inviteData(1))})
                            inviteID = DT.Rows(0)("id")
                        End If
                    End If
                Catch
                End Try

                softError = V.Login(CN, txtUsername.Text, txtPassword.Text, hFinger.Value, inviteID)
                If softError.ID <> "" AndAlso softError.ID <> "1" Then
                    If BlockCheck(False, True, False, softError.Value2, softError.Value3, softError.Value4) = False Then
                        blocked = True
                        softError = Nothing
                    End If
                ElseIf softError.ID <> "" AndAlso softError.ID = "1" Then
                    If BlockCheck(True, False, False, softError.Value2, softError.Value3, softError.Value4) = False Then
                        blocked = True
                        softError = Nothing
                    End If
                ElseIf softError.ID = "" Then
                    softError = Nothing
                End If

                If Request.Cookies("invite") IsNot Nothing Then
                    Try
                        Response.Cookies.Remove("invite")
                    Catch ex As Exception
                    End Try
                    Dim C As New Web.HttpCookie("invite")
                    C.Path += ";SameSite=Strict"
                    C.Expires = Now.AddDays(-1)
                    Response.Cookies.Add(C)
                End If
            End If



            If blocked = False AndAlso softError Is Nothing Then
                If V.authorizedDevice AndAlso V.deviceInvalidateDate > DateTime.MinValue AndAlso V.deviceInvalidateDate > V.authorizedDeviceDate Then
                    Try
                        Response.Cookies.Remove("lad")
                    Catch ex As Exception
                    End Try
                    Dim C As New Web.HttpCookie("lad")
                    C.Path += ";SameSite=Strict"
                    C.Expires = Now.AddDays(-1)
                    Response.Cookies.Add(C)
                    V.authorizedDevice = False
                    V.authorizedDeviceDate = DateTime.MinValue
                    V.IsDirty = True
                    SessionBasket.Visitor = V
                End If

                SessionBasket.IpAddressLoginAttempts(V.IPAddress) = Nothing

                If V.User.ResetPassRequired Then
                    mvLogin.ActiveViewIndex = eTab.Password
                ElseIf V.DeviceAuthorized = False Then
                    RenderCode(V)
                    mvLogin.ActiveViewIndex = eTab.Authenticate
                Else
                    CheckCompany()
                End If
            Else
                Dim list = SessionBasket.IpAddressLoginAttempts(V.IPAddress)
                list.Add(Now)
                SessionBasket.IpAddressLoginAttempts(V.IPAddress) = list

                If blocked = False AndAlso softError IsNot Nothing Then
                    Master.Page.Header.Controls.Add(New LiteralControl("<script src='https://www.google.com/recaptcha/api.js' async defer></script>"))
                    If phCaptcha.Controls.Count = 0 Then
                        phCaptcha.Controls.Add(New LiteralControl("<div Class='g-recaptcha' data-sitekey='6LcD6cwUAAAAALmBvFp7ggHMhdqYHkcBfnVaFAxy' data-callback='redirect'></div>"))
                        hCaptchaFlag.Value = "1"
                    End If

                    divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert'>" & softError.Value & "<button type='button' class='btn-close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
                End If

                If V.NewBlockLevel > 0 AndAlso V.LoginAttempts = 5 Then
                    SessionBasket.CurrentTheme("").SendAdminAlert("Alert - Password Login attemp - " & SessionBasket.CurrentTheme("").Name, "Alert - Password Login attemp - " & SessionBasket.CurrentTheme("").Name & ".  Username: " & txtUsername.Text)
                ElseIf V.NewBlockLevel = 0 AndAlso list.Count > 6 Then
                    SessionBasket.CurrentTheme("").SendAdminAlert("Alert - Bruteforce attempt - " & SessionBasket.CurrentTheme("").Name, "Alert - Bruteforce attempt - " & SessionBasket.CurrentTheme("").Name & ".  IP: " & V.IPAddress)
                End If
            End If

            isLoginProcessed = True
        Catch ex As Exception
            LoginShowError(ex.ToString)
        End Try
    End Sub

    Private Sub butPass_Click(sender As Object, e As EventArgs) Handles butPass.Click
        Try
            Dim V As Visitor = SessionBasket.CurrentVisitor
            Dim errors As String = ""

            If String.IsNullOrEmpty(txtPasswordN.Text) Then
                errors = LabelMgr.GetText(LabelMgr.eType.Err, "loginPass1")
            ElseIf txtPasswordN.Text <> txtPasswordC.Text Then
                errors = LabelMgr.GetText(LabelMgr.eType.Err, "loginPass2")
            ElseIf Common.ValidatePassword(txtPasswordN.Text) = False Then
                errors = LabelMgr.GetText(LabelMgr.eType.Err, "loginPass3")
            End If

            If errors = "" Then
                Dim params As New List(Of SqlParameter)
                If ViewState("userData") Is Nothing Then
                    'user sets new password
                    params.Add(New SqlParameter("@id", SessionBasket.CurrentVisitor.User.ID))
                    params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
                Else
                    'user reset forgot password through secured link
                    params.Add(New SqlParameter("@id", ViewState("userData")(1)))
                    params.Add(New SqlParameter("@operatorUserID", ViewState("userData")(1)))
                End If

                params.Add(New SqlParameter("@customerID", 0))
                params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(txtPasswordN.Text, Common.Key)))
                params.Add(New SqlParameter("@passResetRequired", 0))

                params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

                DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

                If ViewState("userData") Is Nothing Then
                    'user sets new password
                    SessionBasket.CurrentVisitor.User.ResetPassRequired = False
                    SessionBasket.CurrentVisitor.IsDirty = True
                    SessionBasket.Visitor = SessionBasket.CurrentVisitor

                    If V.DeviceAuthorized = False Then
                        RenderCode(V)
                        mvLogin.ActiveViewIndex = eTab.Authenticate
                    Else
                        CheckCompany()
                    End If
                Else

                    Dim Theme As Theme = SessionBasket.CurrentTheme("")
                    Dim DT = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@customerID", 0), New SqlParameter("@email", ViewState("userData")(3))})
                    Dim R As DataRow = DT.Rows(0)

                    Dim subject As String
                    Dim body As String
                    subject = Theme.Name & " password changed"
                    body = "<h4>Your " & Theme.Name & " account password has been changed! </h4>
                                    <p>If you did not initiate this change, please contact our support team immediately.</p>
                                    <br>
                                    <p>
                                    </p><center>
                                        <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                        </center>
                                    <p></p>
                                    " & If(R("emailSecurityCode").ToString <> "", "<p>Email Security Code: " & R("emailSecurityCode").ToString & "</p>", "")


                    Theme.SendEmail(ViewState("userData")(3), subject, body, "")

                    Response.Redirect("/login?newp=1")
                End If
            Else
                divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert'>" & errors & "<button type='button' class='btn-close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
            End If
        Catch ex As Exception
            LoginShowError(ex.ToString)
        End Try
    End Sub

    Private Sub RenderCode(V As Visitor)
        If V.User.TwoFactorKeyID = "" Then
            qrNeeded = True

            Dim R As Random = New Random(Now.Millisecond)

            Dim i As Integer
            Dim pharse As String = ""
            Dim LetterCode As Integer = 0

            For i = 1 To 7
                If R.Next(1, 3) = 1 Then
                    LetterCode = Math.Min(R.Next(65, 91), 90)
                Else
                    LetterCode = Math.Min(R.Next(48, 58), 57)
                End If

                If pharse <> "" Then
                    If Asc(Right(pharse, 1)) = LetterCode OrElse Chr(LetterCode) = "O" Then
                        i = i - 1
                    Else
                        pharse &= Chr(LetterCode)
                    End If
                Else
                    pharse = Chr(LetterCode)
                End If
            Next

            V.User.TwoFactorKey = pharse
            V.IsDirty = True
            SessionBasket.Visitor = V

        End If

        Dim authenticator As New TwoFactorAuthenticator
        Dim result As SetupCode = authenticator.GenerateSetupCode("GlobalStaffing", "GlobalStaffing", V.User.TwoFactorKey, 300, 300)

        If qrNeeded Then
            imgQR.ImageUrl = result.QrCodeSetupImageUrl
            lblManualSecret.Value = result.ManualEntryKey
        Else
            imgQR.Visible = False
            lblManualSecret.Visible = False
        End If

    End Sub

    Private Sub butAuthenticate_Click(sender As Object, e As EventArgs) Handles butauthenticate.Click
        Try
            Dim authenticator As New TwoFactorAuthenticator
            Dim V As Visitor = SessionBasket.CurrentVisitor


            Dim IsValid As Boolean = SessionBasket.TwoFA(txtToken.Text).Count = 0
            If IsValid = False Then
                Dim list = SessionBasket.IpAddressLoginAttempts(V.IPAddress)
                list.Add(Now)
                SessionBasket.IpAddressLoginAttempts(V.IPAddress) = list

                If BlockCheck(False, False, True, V.User.Mobile, V.User.Email, V.User.emailSecurityCode) = False Then
                    'V.LoginAttempts += 1
                    'V.IsDirty = True
                    'SessionBasket.Visitor = V

                    Response.Redirect("~/Login", True)
                    Exit Sub
                Else
                    LoginShowError("Invalid Authontication Code. " & 3 - V.LoginAttempts & " attempts remain")
                End If
            Else
                SessionBasket.IpAddressLoginAttempts(V.IPAddress) = Nothing

                If chkRememberCode.Checked Then
                    V.SetAuthorizeDeviceCookie(Context.Response)
                End If

                V.authorizedDevice = True
                V.authorizedDeviceDate = Now
                V.User.DeviceStatus = 2

                If V.User.TwoFactorKeyID = "" Then
                    Dim vault As New DataManager(Nothing) With {
                      .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                      .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                      .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                    Dim temp As IStorageKey = vault.AddString(V.User.TwoFactorKey)
                    V.User.TwoFactorKeyID = temp.EncodedKey

                    Dim params As New List(Of SqlParameter)
                    params.Add(New SqlParameter("@operatorUserID", V.User.ID))
                    params.Add(New SqlParameter("@customerID", 0))
                    params.Add(New SqlParameter("@id", V.User.ID))
                    params.Add(New SqlParameter("@twoFactorKeyID", V.User.TwoFactorKeyID))

                    params.Add(New SqlParameter("@dangerScore", V.DangerMgr.DangerScore))
                    params.Add(New SqlParameter("@dangerScoreReason", V.DangerMgr.DangerScoreIDs))

                    DB.ExecuteDT(CN, "spSaveUser", params.ToArray)
                End If


                V.IsDirty = True
                SessionBasket.Visitor = V

                CheckCompany()

            End If
        Catch ex As Exception
            LoginShowError(ex.ToString)
        End Try
    End Sub

    Private Sub CheckCompany()
        Dim V As Visitor = SessionBasket.CurrentVisitor
        cboGroup.Items.Clear()

        If V.DeviceAuthorized = False Then
            RenderCode(V)
            mvLogin.ActiveViewIndex = eTab.Authenticate
        ElseIf V.User IsNot Nothing AndAlso V.User.SecretQuestionsID = "" Then
            cboQuestion1m.Items.Insert(0, New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Choose one"), 0))
            cboQuestion1m.SelectedIndex = 0
            For Each item In SessionBasket.SecretQuestions(1)
                cboQuestion1m.Items.Add(New ListItem(item.Value, item.Key))
            Next
            cboQuestion2m.Items.Insert(0, New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Choose one"), 0))
            cboQuestion2m.SelectedIndex = 0
            For Each item In SessionBasket.SecretQuestions(2)
                cboQuestion2m.Items.Add(New ListItem(item.Value, item.Key))
            Next
            cboQuestion3m.Items.Insert(0, New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Choose one"), 0))
            cboQuestion3m.SelectedIndex = 0
            For Each item In SessionBasket.SecretQuestions(3)
                cboQuestion3m.Items.Add(New ListItem(item.Value, item.Key))
            Next

            mvLogin.ActiveViewIndex = eTab.SecurityReset
        ElseIf V.User IsNot Nothing AndAlso V.ActiveCustomer Is Nothing Then
            If V.Customers.Count = 1 Then
                V.ActiveCustomer = V.Customers(0)
                V.IsDirty = True
                SessionBasket.Visitor = V

                If V.SendSignInNotification(V.ActiveCustomer, eNotificationType.MasterUserAlert) = False Then
                    If V.User.NewDeviceUsed Then
                        V.SendSignInNotification(V.ActiveCustomer, eNotificationType.MasterUserCriticalAlert)
                    End If
                End If

                If CheckKYC() = False Then
                    Exit Sub
                End If

                If SessionBasket.WaitingURL = "" Then
                    Response.Redirect("/", True)
                Else
                    Response.Redirect(SessionBasket.WaitingURL, True)
                End If
            Else
                Dim groupCount As Integer = 0
                Dim companyHTMLPinned As New StringBuilder
                Dim companyHTMLNotPinned As New StringBuilder
                For Each C As Customer In V.Customers
                    If C.Tag <> "" Then
                        groupCount += 1
                    End If

                    If C.PreferedCustomer Then
                        companyHTMLPinned.Append(siteUsers.LoginCompanyItem(C, V.User.ID, True, V.Customers.Count, False))
                    Else
                        companyHTMLNotPinned.Append(siteUsers.LoginCompanyItem(C, V.User.ID, True, V.Customers.Count, False))
                    End If
                Next

                divCompany.InnerHtml = ""

                If companyHTMLPinned.Length > 0 Then
                    divCompany.InnerHtml &= "<ol class='loginCompanyListPinned'>" & companyHTMLPinned.ToString & "</ol>"
                End If

                If groupCount = 0 Then
                    cboGroup.CssClass &= " d-none"
                    recSearchWrp.Attributes("class") = "recSearchWrp p0 small-text w100"

                    divCompany.InnerHtml &= "<ol class='loginCompanyList no_groups'>" & companyHTMLNotPinned.ToString & "</ol>"
                Else
                    divCompany.InnerHtml &= "<ol class='loginCompanyList'>" & companyHTMLNotPinned.ToString & "</ol>"
                End If


                If V.Customers.Count > 7 Then
                    cboGroup.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Filter Groups"), ""))
                    cboGroup.Items(0).Attributes.Add("disabled selected", "")
                    cboGroup.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "All"), "0"))
                    Dim groups As String() = V.Customers.Where(Function(x) x.Tag <> "").Select(Function(x) x.Tag.ToUpper).Distinct.ToArray
                    For Each G As String In groups
                        cboGroup.Items.Add(New ListItem(G, G))
                    Next
                    phCompany.Visible = True
                Else
                    phCompany.Visible = False
                End If
                mvLogin.ActiveViewIndex = eTab.AccountList
            End If
        ElseIf V.ActiveCustomer IsNot Nothing Then
            If CheckKYC() = False Then
                Dim C As Web.HttpCookie = HttpContext.Current.Request.Cookies("lauc")
                If C IsNot Nothing Then
                    C = New Web.HttpCookie("lauc")
                    C.Path += ";SameSite=Strict"
                    C.Expires = Now.AddDays(-1)
                    HttpContext.Current.Response.Cookies.Add(C)
                End If
                V.ActiveCustomer = Nothing
                V.IsDirty = True
                SessionBasket.Visitor = V
                Exit Sub
            End If

            If SessionBasket.WaitingURL = "" Then
                Response.Redirect("/", True)
            Else
                Response.Redirect(SessionBasket.WaitingURL, True)
            End If
        End If
    End Sub

    Private Function CheckKYC() As Boolean
        Dim V As Visitor = SessionBasket.CurrentVisitor
        Dim U As User = V.User
        Dim C As Customer = V.ActiveCustomer
        Dim kycMode As eKYCMode


        If U.KYCBlockLevel = 2 OrElse (C IsNot Nothing AndAlso (C.kycBlockLevel = 2 OrElse C.MasterUserBlock = 2)) Then
            LoginShowError("This account is blocked. Contact support for further assistance.")
            altStylePage_wrp.Attributes("class") &= " login"
            Return False
        ElseIf C IsNot Nothing AndAlso C.MasterUserBlock = 1 Then
            LoginShowError("This account is On-Hold. Contact support for further assistance.")
            altStylePage_wrp.Attributes("class") &= " login"
            Return False
        ElseIf C IsNot Nothing AndAlso C.MasterUserID <> U.ID AndAlso (C.KYCMasterUserBlock = 1 OrElse C.kycBlockLevel = 1) Then
            LoginShowError("This account is On-Hold. Additional verification is required.")
            altStylePage_wrp.Attributes("class") &= " login"
            Return False
        End If


        If U.KYCBlockLevel > 0 OrElse (C IsNot Nothing AndAlso C.kycBlockLevel > 0) Then
            If U.KYCBlockLevel > 0 Then
                kycMode = eKYCMode.User
                kycReason.InnerHtml = U.KYCBlockReason.ToString 'TODO translation
                'LoginShowError(U.KYCBlockReason)
            Else
                kycMode = eKYCMode.Customer
                kycReason.InnerHtml = C.kycBlockReason.ToString 'TODO translation
                'LoginShowError(C.kycBlockReason)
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

                    userID = U.ID
                    customerID = C.ID
                    customerName = C.Name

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
                LoginShowError("Verification information was submitted and awaiting review. If you need immediate assistance please contact us.")
                altStylePage_wrp.Attributes("class") &= " login"
                Return False
            End If

            kycPageTop.Visible = True

            kycTitle.Visible = kycPageTop.Visible
            kycReason.Visible = kycPageTop.Visible
            kycSteps.Visible = kycPageTop.Visible

            hKYCid.Value = KYC.ID

            Select Case kycMode
                Case eKYCMode.User
                    lblTitle1.Visible = False
                    divCustomer.Visible = False
                    divDocBus.Visible = False
                    divSignTitle.Visible = False
                    hKYC.Value = "user"

                Case eKYCMode.Customer
                    divUserAddress.Visible = False
                    divBusiness.Visible = (C.BusinessAccountType > 0)
                    divDocBus.Visible = (C.BusinessAccountType > 0)
                    divSignTitle.Visible = (C.BusinessAccountType > 0)
                    divSumSub.Visible = False
                    kycSteps.Visible = False

                    txtDOB.ReadOnly = True
                    txtSSN.ReadOnly = True
                    txtOccupation.ReadOnly = True
                    txtGross.ReadOnly = True
                    cboIncomeSource.Enabled = False
                    If C.BusinessAccountType > 0 Then
                        hKYC.Value = "account"
                    Else
                        hKYC.Value = "business"
                    End If

            End Select

            mvLogin.ActiveViewIndex = eTab.KYC

            If KYC.CustomerID = 0 Then
                sumSubFlow = "basic-kyc" 'HARCODE FOR NOW, LATER IMPLEMENT SELFIE?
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

            If cboCountryUser.Items.Count = 0 Then
                Dim DS As DataSet = SessionBasket.Countries
                cboCountryUser.Items.Add(New ListItem("Choose a country", ""))
                cboCountryBus.Items.Add(New ListItem("Choose a country", ""))
                'cboCountryBank.Items.Add(New ListItem("Choose a country", ""))
                For Each R As DataRow In DS.Tables(0).Rows
                    cboCountryUser.Items.Add(New ListItem(R("CountryName"), R("countryCode")))
                    cboCountryBus.Items.Add(New ListItem(R("CountryName"), R("countryCode")))
                    'cboCountryBank.Items.Add(New ListItem(R("CountryName"), R("countryCode")))
                Next



                txtFirst.Text = V.User.Fname
                txtLast.Text = V.User.Lname
                txtPhone.Text = V.User.Mobile
                cboPhoneCountry.SelectedValue = V.User.MobileCountryCode
                txtEmail.Text = V.User.Email

                If KYC.Dob > DateTime.MinValue Then txtDOB.Text = KYC.Dob.ToShortDateString
                If KYC.SsnID <> "" Then
                    txtSSN.Text = "**** " & KYC.SSN
                    txtSSN.ReadOnly = True
                End If

                If kycMode = eKYCMode.User OrElse KYC.BusinessAccountType = 0 Then
                    cboCountryUser.SelectedValue = KYC.CountryCode
                    If KYC.CountryCode <> "" Then
                        cboCountry_SelectedIndexChanged(cboCountryUser, EventArgs.Empty)
                    End If
                    txtAddress1User.Text = KYC.Address1
                    txtAddress2User.Text = KYC.Address2
                    txtCityUser.Text = KYC.City
                    cboStateUser.Value = KYC.State
                    txtPostalCodeUser.Text = KYC.PostalCode
                Else
                    cboCountryBus.SelectedValue = KYC.CountryCode
                    If KYC.CountryCode <> "" Then
                        cboCountry_SelectedIndexChanged(cboCountryBus, EventArgs.Empty)
                    End If
                    txtAddress1Bus.Text = KYC.Address1
                    txtAddress2Bus.Text = KYC.Address2
                    txtCityBus.Text = KYC.City
                    cboStateBus.Value = KYC.State
                    txtPostalCodeBus.Text = KYC.PostalCode
                End If


                txtLegalName.Text = KYC.LegalName
                cboCompanyType.SelectedValue = KYC.CompanyType.ToString.Replace("0", "")
                txtTaxID.Text = KYC.TaxID
                txtWebsite.Text = KYC.Website
                If KYC.BusinessDate > DateTime.MinValue Then txtBusinessDate.Text = KYC.BusinessDate.ToShortDateString
                cboPublicBusiness.SelectedValue = KYC.PublicBusiness.ToString.Replace("0", "")
                txtOwner.Text = Join(KYC.BeneficialOwners.ToArray, ",")

                'txtRouting.Text = KYC.BankRoutingNum
                'txtAccount.Text = KYC.BankAccountNum
                'txtNotes.Text = KYC.BankNotes
                txtFullName.Text = KYC.ElectronicSignature1
                txtJobTitle.Text = KYC.ElectronicSignature2

                txtOccupation.Text = KYC.Occupation
                If KYC.GrossIncome > 0 Then txtGross.Text = KYC.GrossIncome
                cboIncomeSource.SelectedIndex = KYC.IncomeSource
                For Each item In chkAccountPurpose.Items
                    If ("," & KYC.AccountPurpose & ",").Contains("," & item.value & ",") Then
                        item.seleced = True
                    End If
                Next
                cboDepositVolume.SelectedIndex = KYC.DepositVolume
                cboDepositNumber.SelectedIndex = KYC.DepositNumber
                cboWithdrawVolume.SelectedIndex = KYC.WithdrawVolume
                cboWithdrawNumber.SelectedIndex = KYC.WithdrawNumber
                txtOperatingAddress.Text = KYC.OperatingAddress


                If kycMode = eKYCMode.User AndAlso sumSubFlow <> "" Then
                    Try
                        Dim countryR = SessionBasket.Countries.Tables(0).Select("countryCode='" & V.User.MobileCountryCode & "'")(0)

                        Dim appToken = ConfigurationManager.AppSettings.Item("sumSubToken")
                        Dim appSecret = ConfigurationManager.AppSettings.Item("subSubSecret")
                        Dim sumSubClient As SumSub.SumSubClient = New SumSub.SumSubClient(appToken, appSecret, ("0" = ConfigurationManager.AppSettings.Item("sumSubEnv")))

                        Dim userIDpass = V.User.ID
                        'userIDpass = 111112
                        sumSubToken = sumSubClient.GetAccessToken("uid" & userIDpass).Token
                    Catch ex As Exception
                        LoginShowError(ex.ToString)
                        sumSubToken = "ERROR"
                        mvLogin.ActiveViewIndex = eTab.Login
                        Return False
                    End Try

                    sumSubURL = If(ConfigurationManager.AppSettings.Item("sumSubEnv") = 0, SumSub.SumSubClient._sumsubTestBaseUrl, SumSub.SumSubClient._sumsubProductionBaseUrl)
                ElseIf C.BusinessAccountType > 0 Then
                    If Request("__EVENTTARGET") = "removeDoc" Then
                        KYC.Documents.Remove(KYC.Documents.FirstOrDefault(Function(x) x.ID = Request("__EVENTARGUMENT")))
                    End If

                    RenderDocuments(KYC)
                End If

                If KYC.ID <= 0 Then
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
            End If


            If KYC.CustomerID = 0 Then
                If kycMode = eKYCMode.User AndAlso sumSubFlow <> "" AndAlso (KYC.RejectDate > DateTime.MinValue OrElse KYC.ApproveDate > DateTime.MinValue) Then
                    butKYC_Click(Me, EventArgs.Empty)
                End If
            End If

            Return False
        End If

        Return True
    End Function

    Private Sub butKYC_Click(sender As Object, e As EventArgs) Handles butKYC.Click
        Try
            Dim V As Visitor = SessionBasket.CurrentVisitor
            Dim U As User = V.User
            Dim C As Customer = V.ActiveCustomer
            Dim KYC As KYC
            Dim kycMode As eKYCMode

            If U.KYCBlockLevel > 0 Then
                kycMode = eKYCMode.User
                KYC = SessionBasket.KYC(U.KYCid)

                If txtOccupation.Text.Trim = "" OrElse
                    Val(txtGross.Text) = 0 OrElse
                    cboIncomeSource.SelectedIndex = 0 OrElse
                    (txtSSN.Text <> "" AndAlso KYC.SsnID = "" AndAlso txtSSN.Text.Trim = "") OrElse
                    txtDOB.Text.Trim = "" OrElse
                    txtAddress1User.Text.Trim = "" Then

                    LoginShowError("All fields are required")
                    Exit Sub
                ElseIf CDate(txtDOB.Text).AddYears(18) > Today Then
                    LoginShowError("You must be 18 years or older in order to use this site")
                    Exit Sub
                End If


                DateTime.TryParse(txtDOB.Text, KYC.Dob)
                If txtSSN.Text <> "" AndAlso KYC.SsnID = "" AndAlso txtSSN.Text.Length > 8 Then
                    Dim vault As New DataManager(Nothing) With {
                      .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                      .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                      .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                    Dim temp As IStorageKey = vault.AddString(txtSSN.Text)
                    KYC.SsnID = temp.EncodedKey
                    KYC.SSN = "**** " & Right(txtSSN.Text, 4)
                    txtSSN.ReadOnly = True
                End If

                KYC.CountryCode = cboCountryUser.SelectedValue
                KYC.Address1 = txtAddress1User.Text
                KYC.Address2 = txtAddress2User.Text
                KYC.City = txtCityUser.Text
                KYC.State = hStateUser.Value
                KYC.PostalCode = txtPostalCodeUser.Text

                KYC.Occupation = txtOccupation.Text
                KYC.GrossIncome = Val(txtGross.Text)
                KYC.IncomeSource = cboIncomeSource.SelectedIndex
            Else
                kycMode = eKYCMode.Customer
                KYC = SessionBasket.KYC(C.KYCid)

                If chkAccountPurpose.Items.OfType(Of ListItem).Where(Function(x) x.Selected).Count = 0 OrElse
                    cboDepositVolume.SelectedIndex = 0 OrElse
                    cboDepositNumber.SelectedIndex = 0 OrElse
                    cboWithdrawVolume.SelectedIndex = 0 OrElse
                    cboWithdrawNumber.SelectedIndex = 0 Then

                    LoginShowError("All fields are required")
                    Exit Sub
                End If

                KYC.AccountPurpose = String.Join(",", chkAccountPurpose.Items.OfType(Of ListItem).Where(Function(x) x.Selected).Select(Function(x) x.Value))
                KYC.DepositVolume = cboDepositVolume.SelectedIndex
                KYC.DepositNumber = cboDepositNumber.SelectedIndex
                KYC.WithdrawVolume = cboWithdrawVolume.SelectedIndex
                KYC.WithdrawNumber = cboWithdrawNumber.SelectedIndex


                If C.BusinessAccountType > 0 Then
                    KYC.LegalName = txtLegalName.Text
                    KYC.CompanyType = cboCompanyType.SelectedValue
                    KYC.TaxID = txtTaxID.Text
                    KYC.Website = txtWebsite.Text
                    DateTime.TryParse(txtBusinessDate.Text, KYC.BusinessDate)
                    KYC.PublicBusiness = cboPublicBusiness.SelectedValue
                    KYC.BeneficialOwners = Split(txtOwner.Text, ",").ToList

                    KYC.CountryCode = cboCountryBus.SelectedValue
                    KYC.Address1 = txtAddress1Bus.Text
                    KYC.Address2 = txtAddress2Bus.Text
                    KYC.City = txtCityBus.Text
                    KYC.State = hStateBus.Value
                    KYC.PostalCode = txtPostalCodeBus.Text

                    KYC.OperatingAddress = txtOperatingAddress.Text
                End If
            End If


            'KYC.BankRoutingNum = txtRouting.Text
            'KYC.BankAccountNum = txtAccount.Text
            'KYC.BankNotes = txtNotes.Text
            KYC.ElectronicSignature1 = txtFullName.Text
            KYC.ElectronicSignature2 = txtJobTitle.Text

            Dim oldID As Integer = KYC.ID

            'KYC.SubmitDate = Now
            KYC.Save(CN)

            If oldID < 0 Then
                SessionBasket.KYC(oldID) = Nothing
                SessionBasket.CurrentVisitor.User.KYCid = KYC.ID
                SessionBasket.CurrentVisitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.CurrentVisitor
            End If
            SessionBasket.KYC(KYC.ID) = KYC
            hKYCid.Value = KYC.ID

            If kycMode = eKYCMode.User Then
                kycStepInfo.Attributes("class") &= kycStepInfo.Attributes("class").Replace("active", "")
                kycStepSumSub.Attributes("class") &= kycStepSumSub.Attributes("class").Replace("active", "")
                kycStepInfo.Attributes("class") &= " done"
                kycStepSumSub.Attributes("class") &= " active"
                divSumSub.Visible = True
                divInfo.Visible = False

                butKYC.Visible = False
                kycCancel.Visible = False

            Else
                divThankyou.Attributes.Add("style", "display:block")
            End If


            'create plaid token for wyre
            'public class CreateAccessTokenResponse
            '{
            '    public string processor_token { get; set; }
            '    public string request_id { get; set; }
            '}
            'var apiClient = CreateClient();
            'var Accounts = apiClient.ListAccounts(token);
            'var Res = apiClient.CreateProcessorToken(token, Accounts.accounts[0].account_id, "wyre");
            'Return Res.processor_token;

        Catch ex As Exception
            LoginShowError(ex.ToString)
        End Try
    End Sub

    Private Sub RenderDocuments(KYC As KYC)
        If KYC.Documents.Count > 0 Then
            phDoc.Controls.Clear()

            Dim html As New StringBuilder
            html.Append("<ul>")
            For Each Doc As KYCdoc In KYC.Documents
                html.Append("<li>
                        " & If(Doc.ID < 0, "<a href='javascript:void(removeDocument(" & Doc.ID & "))'>Remove</a>", "") & "
                        <span>" & Doc.typeID.ToString & "</span>
                    </li>")
            Next
            html.Append("</ul>")

            phDoc.Controls.Add(New LiteralControl(html.ToString))
        End If
    End Sub

    Private Sub cboCountry_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboCountryUser.SelectedIndexChanged, cboCountryBus.SelectedIndexChanged
        Try
            Dim box As DropDownList = sender
            Dim boxState As HtmlSelect = If(box Is cboCountryUser, cboStateUser, cboStateBus)
            Dim hState As HiddenField = If(box Is cboCountryUser, hStateUser, hStateBus)
            Dim DS As DataSet = SessionBasket.Countries
            Dim cR As DataRow = DS.Tables(0).Select("countryCode='" & box.SelectedValue & "'")(0)


            boxState.Items.Clear()
            boxState.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Choose one"), ""))
            For Each R As DataRow In cR.GetChildRows("States")
                boxState.Items.Add(New ListItem(R("State"), R("Abbr")))
                If KYC IsNot Nothing AndAlso KYC.State = R("abbr") Then
                    boxState.SelectedIndex = boxState.Items.Count - 1
                    hState.Value = KYC.State
                End If
            Next
        Catch ex As Exception
            Master.PopError(False, "Error", ex.ToString)
        End Try
    End Sub

    Private Sub lnkCompany_Click(sender As Object, e As EventArgs) Handles lnkCompany.Click
        Try
            If SessionBasket.CurrentVisitor.Customers Is Nothing AndAlso SessionBasket.CurrentVisitor.User Is Nothing Then
                Response.Redirect("~/Login", True)
                Exit Sub
            End If

            If hCompany.Value <> "" Then
                Dim V As Visitor = SessionBasket.CurrentVisitor
                V.ActiveCustomer = V.Customers.FirstOrDefault(Function(x) x.ID = hCompany.Value)
                V.IsDirty = True
                SessionBasket.Visitor = V

                If V.SendSignInNotification(V.ActiveCustomer, eNotificationType.MasterUserAlert) = False Then
                    If V.User.NewDeviceUsed Then
                        V.SendSignInNotification(V.ActiveCustomer, eNotificationType.MasterUserCriticalAlert)
                    End If
                End If

                CheckCompany()
            End If
        Catch ex As Exception
            LoginShowError(ex.ToString)
        End Try
    End Sub
    Public Sub LoginShowError(text As String)
        divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert' style='word-break: break-all'>" & text & "<button type='button' class='btn-close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
    End Sub

    Private Sub PrepareRegistration()
        cboQuestion1.Items.Insert(0, New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Choose one"), 0))
        cboQuestion1.SelectedIndex = 0
        For Each item In SessionBasket.SecretQuestions(1)
            cboQuestion1.Items.Add(New ListItem(item.Value, item.Key))
        Next
        cboQuestion2.Items.Insert(0, New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Choose one"), 0))
        cboQuestion2.SelectedIndex = 0
        For Each item In SessionBasket.SecretQuestions(2)
            cboQuestion2.Items.Add(New ListItem(item.Value, item.Key))
        Next
        cboQuestion3.Items.Insert(0, New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Choose one"), 0))
        cboQuestion3.SelectedIndex = 0
        For Each item In SessionBasket.SecretQuestions(3)
            cboQuestion3.Items.Add(New ListItem(item.Value, item.Key))
        Next


        mvLogin.ActiveViewIndex = eTab.Terms
        hTerms.InnerHtml = SessionBasket.CurrentTheme("").Terms
        hPrivacy.InnerHtml = SessionBasket.CurrentTheme("").Privacy

        Master.Page.Header.Controls.Add(New LiteralControl("<script src='https://www.google.com/recaptcha/api.js' async defer></script>"))
        If phCaptcha3.Controls.Count = 0 Then
            phCaptcha3.Controls.Add(New LiteralControl("<div Class='g-recaptcha' data-sitekey='6LcD6cwUAAAAALmBvFp7ggHMhdqYHkcBfnVaFAxy' data-callback='redirect'></div>"))
            hCaptchaFlag.Value = "1"
        End If
        txtNewUser.Focus()

    End Sub

    Private Sub PrepareInvitation()
        Try
            Dim inviteData As String() = Nothing

            If Request.QueryString("invite") <> "" Then
                inviteData = Split(Common.Decrypt(Request.QueryString("invite")), ",")
            ElseIf Request.Cookies("invite") IsNot Nothing Then
                Dim C As HttpCookie = Request.Cookies("invite")
                inviteData = Split(Common.Decrypt(C.Item("data")), ",")
            End If

            If CDate(inviteData(0)) > Now Then
                Dim DT = DB.ExecuteDT(CN, "spGetUserInvite", New SqlParameter() {New SqlParameter("@id", inviteData(1))})
                Dim R As DataRow = DT.Rows(0)
                ViewState("inviteData") = DT

                If Request.QueryString("invite") <> "" AndAlso Request.Cookies("invite") Is Nothing Then
                    Dim C As New Web.HttpCookie("invite")
                    C.Path += ";SameSite=Strict"
                    C.Item("data") = Request.QueryString("invite")
                    C.Expires = inviteData(0)
                    Response.Cookies.Add(C)
                End If

                txtNewEmail.Text = R("emailAddress").ToString
                txtNewFirst.Text = R("fname").ToString
                txtNewLast.Text = R("lname").ToString

                PrepareRegistration()
            Else
                mvLogin.ActiveViewIndex = eTab.Login
                LoginShowError("Invitation expired")
            End If


        Catch ex As Exception
            If Request.Cookies("invite") IsNot Nothing Then
                Try
                    Response.Cookies.Remove("invite")
                Catch
                End Try
                Dim C As New Web.HttpCookie("invite")
                C.Path += ";SameSite=Strict"
                C.Expires = Now.AddDays(-1)
                Response.Cookies.Add(C)
            End If

            LoginShowError("Invitation not available")
            butLogin.Visible = False
            mvLogin.ActiveViewIndex = eTab.Login
            altStylePage_wrp.Attributes("class") &= " login"
            gsLogo.Attributes("class") &= " lg"
        End Try

    End Sub


    Private Sub butRegister_Click(sender As Object, e As EventArgs) Handles butRegister.Click
        Try
            Dim KYC As KYC = SessionBasket.KYC(hTempID.Value)

            If KYC.EmailVerificationCode = txtEmailCode.Text AndAlso KYC.VerificationDate.AddMinutes(15) > Now Then
                'passed
            Else
                LoginShowError("Email Verification code is incorrect")
                Exit Sub
            End If
            If KYC.MobileVerificationCode = txtMobileCode.Text AndAlso KYC.VerificationDate.AddMinutes(15) > Now Then
                'passed
            Else
                LoginShowError("Mobile Verification code is incorrect")
                Exit Sub
            End If
            Dim phoneInfo As siteKyc.PhoneDetail = ViewState("phoneInfo")
            Dim userPass As String = hPass.Value

            Dim inviteID As Integer = 0
            Dim customerId As Integer = 0

            Dim questions As New List(Of DataItem)
            Dim U As New User
            questions.Add(New DataItem() With {.ID = cboQuestion1.SelectedValue, .Value = txtQuestion1.Text})
            questions.Add(New DataItem() With {.ID = cboQuestion2.SelectedValue, .Value = txtQuestion2.Text})
            questions.Add(New DataItem() With {.ID = cboQuestion3.SelectedValue, .Value = txtQuestion3.Text})
            U.SecretQuestions = questions

            If ViewState("inviteData") IsNot Nothing Then
                Dim R As DataRow = CType(ViewState("inviteData"), DataTable).Rows(0)
                inviteID = R("id")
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

                params.Add(New SqlParameter("@username", txtNewUser.Text))
                params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(userPass, Common.Key)))
                params.Add(New SqlParameter("@fname", txtNewFirst.Text.Trim))
                params.Add(New SqlParameter("@lname", txtNewLast.Text.Trim))
                params.Add(New SqlParameter("@emailAddress", txtNewEmail.Text.Trim))
                params.Add(New SqlParameter("@secretQuestionsID", U.SecretQuestionsID))
                params.Add(New SqlParameter("@emailAddressVerified", 1))
                params.Add(New SqlParameter("@phoneMobileVerified", 1))
                If cboPhoneCountry.SelectedValue <> "" Then params.Add(New SqlParameter("@phoneMobileCountryCode", cboPhoneCountry.SelectedValue))
                params.Add(New SqlParameter("@phoneMobileCarrier", phoneInfo.CarrierName))
                params.Add(New SqlParameter("@phoneMobile", txtNewMobile.Text.Replace(" ", "").Replace("(", "").Replace(")", "").Replace("-", "").Trim))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveUser", params.ToArray)
                ID = DT.Rows(0).Item("id") 'refresh if new record

            ElseIf Request.QueryString("register") = forceRegistation Then
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@operatorUserID", DBNull.Value))
                params.Add(New SqlParameter("@customerID", DBNull.Value))

                params.Add(New SqlParameter("@username", txtNewUser.Text))
                params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(userPass, Common.Key)))
                params.Add(New SqlParameter("@fname", txtNewFirst.Text.Trim))
                params.Add(New SqlParameter("@lname", txtNewLast.Text.Trim))
                params.Add(New SqlParameter("@emailAddress", txtNewEmail.Text.Trim))
                params.Add(New SqlParameter("@secretQuestionsID", U.SecretQuestionsID))
                params.Add(New SqlParameter("@emailAddressVerified", 1))
                params.Add(New SqlParameter("@phoneMobileVerified", 1))
                If cboPhoneCountry.SelectedValue <> "" Then params.Add(New SqlParameter("@phoneMobileCountryCode", cboPhoneCountry.SelectedValue))
                params.Add(New SqlParameter("@phoneMobileCarrier", phoneInfo.CarrierName))
                params.Add(New SqlParameter("@phoneMobile", txtNewMobile.Text.Replace(" ", "").Replace("(", "").Replace(")", "").Replace("-", "").Trim))


                Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveUser", params.ToArray)
                Dim ID As Integer = DT.Rows(0).Item("id") 'refresh if new record

                Dim output = siteUsers.CreateNewCustomer("0xDdE504d0d6111c445199aA25e044691cfB6a720e", "", "", ID, txtNewFirst.Text.Trim & " " & txtNewLast.Text.Trim, 0, 0, 0, "")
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
                            Dim text As String = txtNewFirst.Text.Trim & " " & txtNewLast.Text.Trim & " accepted invitation to your " & Theme.Name & " account. Location: " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated). IP: " & SessionBasket.CurrentVisitor.IPAddress

                            Theme.SendSMS(masterMobile, text)
                        End If

                        Dim masterEmail As String = SessionBasket.EmailNotifications(customerId, eNotificationType.MasterUserAlert)
                        If masterEmail <> "" Then
                            Dim subject As String = "Invitation to your " & Theme.Name & " account was accepted"
                            Dim body As String = "<h4>" & txtNewFirst.Text.Trim & " " & txtNewLast.Text.Trim & " accepted invitation to your " & Theme.Name & " account:</h4>
                            <ul>
                                <li><b>Username:</b> " & txtNewUser.Text & "</li>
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
            If Request.Cookies("invite") IsNot Nothing Then
                Try
                    Response.Cookies.Remove("invite")
                Catch ex As Exception
                End Try
                Dim C As New Web.HttpCookie("invite")
                C.Path += ";SameSite=Strict"
                C.Expires = Now.AddDays(-1)
                Response.Cookies.Add(C)
            End If

            'login
            SessionBasket.WaitingURL = ""
            txtUsername.Text = txtNewUser.Text
            txtPassword.Text = userPass
            mvLogin.ActiveViewIndex = eTab.Login
            butLogin_Click(sender, e)
        Catch ex As Exception
            If ex.ToString.Contains("Username already exists") Then
                LoginShowError("Username already exists.  Please choose another username")
            ElseIf ex.ToString.Contains("Phone number already exists") Then
                LoginShowError("Phone number already exists")
            Else
                LoginShowError(ex.ToString)
            End If
        End Try
    End Sub

    Private Function CheckEmail(EmailAddress As String) As String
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

    Private Function CheckUser(Username As String, Mobile As String) As String
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@username", Username))
        params.Add(New SqlParameter("@phoneMobile", Mobile))
        Dim DT As DataTable = DB.ExecuteDT(CN, "spCheckUser", params.ToArray)
        If DT.Rows(0)(0) <> "" Then
            Return DT.Rows(0)(0)
        Else
            Return ""
        End If
    End Function

    Private Sub butSignupLogin_Click(sender As Object, e As EventArgs) Handles butSignupLogin.Click
        Try
            mvLogin.ActiveViewIndex = eTab.Login
        Catch ex As Exception
            LoginShowError(ex.ToString)
        End Try
    End Sub

    Private Sub lnkForgot_Click(sender As Object, e As EventArgs) Handles lnkForgot.Click
        Try
            Master.Page.Header.Controls.Add(New LiteralControl("<script src='https://www.google.com/recaptcha/api.js' async defer></script>"))
            If phCaptcha2.Controls.Count = 0 Then
                phCaptcha2.Controls.Add(New LiteralControl("<div Class='g-recaptcha' data-sitekey='6LcD6cwUAAAAALmBvFp7ggHMhdqYHkcBfnVaFAxy' data-callback='redirect'></div>"))
                hCaptchaFlag.Value = "1"
            End If
            mvLogin.ActiveViewIndex = eTab.ForgotPass
        Catch ex As Exception
            LoginShowError(ex.ToString)
        End Try
    End Sub

    Private Sub butForgot_Click(sender As Object, e As EventArgs) Handles butForgot.Click
        Try
            If txtForgonEmail.Text.Trim = "" Then
                Exit Sub
            End If

            Dim V As Visitor = SessionBasket.CurrentVisitor
            'If Request.Form("g-Recaptcha-Response") = "" OrElse ReCaptchaClassGS.Validate(Request.Form("g-Recaptcha-Response")) = False Then
            '    If BlockCheck(True, False, False, "", "", "") = True Then
            '        LoginShowError("Captcha didn't match")
            '        phCaptcha2.Controls.Add(New LiteralControl("<div Class='g-recaptcha' data-sitekey='6LcD6cwUAAAAALmBvFp7ggHMhdqYHkcBfnVaFAxy' data-callback='redirect'></div>"))
            '        Exit Sub
            '    Else
            '        Dim list = SessionBasket.IpAddressLoginAttempts(V.IPAddress)
            '        list.Add(Now)
            '        SessionBasket.IpAddressLoginAttempts(V.IPAddress) = list
            '        Exit Sub
            '    End If
            'End If

            Dim DT = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@customerID", 0), New SqlParameter("@email", txtForgonEmail.Text)})
            If DT.Rows.Count > 0 Then
                Dim Theme As Theme = SessionBasket.CurrentTheme("")
                Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(V.IPAddress)
                Dim R As DataRow = DT.Rows(0)

                Dim link As String = "https://" & Request.Url.Host & "/login?reset=" & Server.UrlEncode(Common.Encrypt(Now.AddHours(1) & "," & R("id") & "," & R("username") & "," & txtForgonEmail.Text))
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


                Theme.SendEmail(txtForgonEmail.Text, subject, body, "")
            End If

            mvLogin.ActiveViewIndex = eTab.Confirmation
        Catch ex As Exception
            LoginShowError(ex.ToString)
        End Try
    End Sub

    Public Sub PreparePassReset()
        Try
            Dim userData As String() = Nothing

            If Request.QueryString("reset") <> "" Then
                userData = Split(Common.Decrypt(Request.QueryString("reset")), ",")
            End If

            If CDate(userData(0)) > Now Then
                Dim id As Integer = userData(1)
                Dim username As String = userData(2)
                Dim email As String = userData(3)
                Dim DT = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@email", email), New SqlParameter("@customerID", 0)})
                Dim R As DataRow = DT.Rows(0)
                ViewState("userData") = userData

                txtPasswordN.Focus()
                mvLogin.ActiveViewIndex = eTab.Password
            Else
                mvLogin.ActiveViewIndex = eTab.Login
                LoginShowError("Link expired")
            End If


        Catch ex As Exception
            LoginShowError("Request is not available")
            butLogin.Visible = False
            mvLogin.ActiveViewIndex = eTab.Login
            altStylePage_wrp.Attributes("class") &= " login"
            gsLogo.Attributes("class") &= " lg"
        End Try
    End Sub

    Private Sub butPreRegister_Click(sender As Object, e As EventArgs) Handles butPreRegister.Click
        Try
            If String.IsNullOrEmpty(txtNewFirst.Text.Trim) Then
                LoginShowError("First Name cannot be blank")
                Exit Sub
            End If
            If String.IsNullOrEmpty(txtNewEmail.Text.Trim) Then
                LoginShowError("Email Address cannot be blank")
                Exit Sub
            End If
            If String.IsNullOrEmpty(txtNewMobile.Text.Trim) OrElse cboPhoneCountry.SelectedValue = "" Then
                LoginShowError("Valid mobile phone number is required")
                Exit Sub
            End If
            If String.IsNullOrEmpty(txtNewPassword.Text) Then
                LoginShowError("Password cannot be blank")
                Exit Sub
            End If
            If txtNewPassword.Text <> txtNewCofirm.Text Then
                LoginShowError("Password don't match")
                Exit Sub
            End If
            If Common.ValidatePassword(txtNewPassword.Text) = False Then
                LoginShowError("Password must be at least 8 characters long and include at least one Upper Case, one Lower Case, and one Digit")
                Exit Sub
            End If
            If Len(txtNewUser.Text) < 4 Then
                LoginShowError("Username must be at least 4 characters long")
                Exit Sub
            End If


            Dim KYC As KYC = SessionBasket.KYC(hTempID.Value) 'make sure KYC object is ready for use

            Dim userCheck As String = CheckUser(txtNewUser.Text, txtNewMobile.Text.Trim)
            If userCheck <> "" Then
                If userCheck.Contains("Username") Then
                    txtNewUser.Text = Left(txtNewFirst.Text, 3).Trim & Left(txtNewLast.Text, 3).Trim & KYC.RandomCode(False)
                End If
                LoginShowError(userCheck)
                Exit Sub
            End If
            Dim emailCheck As String = CheckEmail(txtNewEmail.Text.Trim)
            If emailCheck <> "" Then
                LoginShowError(emailCheck)
                Exit Sub
            End If


            Dim phoneInfo = siteKyc.GetPhoneNumberDetails(cboPhoneCountry.SelectedValue, txtNewMobile.Text.Trim)
            If phoneInfo.ErrorText <> "" Then
                LoginShowError(phoneInfo.ErrorText)
                Exit Sub
            Else
                ViewState("phoneInfo") = phoneInfo
                hPass.Value = txtNewPassword.Text
                KYC.EmailAddress = txtNewEmail.Text
                KYC.MobileCountryCode = cboPhoneCountry.SelectedValue
                KYC.Mobile = txtNewMobile.Text
                SessionBasket.KYC(hTempID.Value) = KYC
            End If

            mvLogin.ActiveViewIndex = eTab.Security
        Catch ex As Exception
            If ex.ToString.Contains("Username already exists") Then
                LoginShowError("Username already exists.  Please choose another username")
            Else
                LoginShowError(ex.ToString)
            End If
        End Try
    End Sub

    Private Sub butPreRegister2_Click(sender As Object, e As EventArgs) Handles butPreRegister2.Click
        Try
            If String.IsNullOrEmpty(cboQuestion1.SelectedValue) OrElse txtQuestion1.Text.Trim = "" Then
                LoginShowError("Secret Question 1 is required")
                Exit Sub
            End If
            If String.IsNullOrEmpty(cboQuestion2.SelectedValue) OrElse txtQuestion2.Text.Trim = "" Then
                LoginShowError("Secret Question 2 is required")
                Exit Sub
            End If
            If String.IsNullOrEmpty(cboQuestion3.SelectedValue) OrElse txtQuestion3.Text.Trim = "" Then
                LoginShowError("Secret Question 3 is required")
                Exit Sub
            End If

            siteKyc.VerifyStart(hTempID.Value, "emailphone")
            mvLogin.ActiveViewIndex = eTab.Verify
        Catch ex As Exception
            LoginShowError(ex.ToString)
        End Try
    End Sub

    Private Sub butStartRegister_Click(sender As Object, e As EventArgs) Handles butStartRegister.Click
        Try
            Dim softError As DataItem = Nothing
            Dim blocked As Boolean = False

            Dim V As Visitor = SessionBasket.CurrentVisitor
            Dim attempts As List(Of DateTime) = SessionBasket.IpAddressLoginAttempts(V.IPAddress)
            If hCaptchaFlag.Value = "1" Then
                If Request.Form("g-Recaptcha-Response") = "" Then
                    If BlockCheck(True, False, False, "", "", "") = True Then
                        softError = New DataItem() With {.ID = 10, .Value = "Captcha didn't match"}
                    Else
                        blocked = True
                    End If
                ElseIf ReCaptchaClassGS.Validate(Request.Form("g-Recaptcha-Response")) = False Then
                    If BlockCheck(True, False, False, "", "", "") = True Then
                        softError = New DataItem() With {.ID = 10, .Value = "Captcha didn't match"}
                    Else
                        blocked = True
                    End If
                End If
            End If

            If blocked Then
                LoginShowError("You were temporary blocked")
            ElseIf softError IsNot Nothing Then
                Dim list = SessionBasket.IpAddressLoginAttempts(V.IPAddress)
                list.Add(Now)
                SessionBasket.IpAddressLoginAttempts(V.IPAddress) = list

                LoginShowError(softError.Value)

                Master.Page.Header.Controls.Add(New LiteralControl("<script src='https://www.google.com/recaptcha/api.js' async defer></script>"))
                If phCaptcha3.Controls.Count = 0 Then
                    phCaptcha3.Controls.Add(New LiteralControl("<div Class='g-recaptcha' data-sitekey='6LcD6cwUAAAAALmBvFp7ggHMhdqYHkcBfnVaFAxy' data-callback='redirect'></div>"))
                    hCaptchaFlag.Value = "1"
                End If
            Else
                LoadCountryDropdown()

                altStylePage_wrp.Attributes("class") = altStylePage_wrp.Attributes("class").Replace(" terms", "")

                hCaptchaFlag.Value = ""
                phCaptcha.Controls.Clear()
                mvLogin.ActiveViewIndex = eTab.Register
            End If
        Catch ex As Exception
            LoginShowError(ex.ToString)
        End Try
    End Sub

    Private Sub butSecurity_Click(sender As Object, e As EventArgs) Handles butSecurity.Click
        Try
            If txtQuestion1m.Text.Trim = "" OrElse cboQuestion1m.SelectedIndex <= 0 Then
                LoginShowError("Security Questions are required")
                Exit Sub
            End If
            If txtQuestion2m.Text.Trim = "" OrElse cboQuestion2m.SelectedIndex <= 0 Then
                LoginShowError("Security Questions are required")
                Exit Sub
            End If
            If txtQuestion3m.Text.Trim = "" OrElse cboQuestion3m.SelectedIndex <= 0 Then
                LoginShowError("Security Questions are required")
                Exit Sub
            End If

            Dim questions As New List(Of DataItem)
            questions.Add(New DataItem() With {.ID = cboQuestion1m.SelectedValue, .Value = txtQuestion1m.Text})
            questions.Add(New DataItem() With {.ID = cboQuestion2m.SelectedValue, .Value = txtQuestion2m.Text})
            questions.Add(New DataItem() With {.ID = cboQuestion3m.SelectedValue, .Value = txtQuestion3m.Text})
            SessionBasket.CurrentVisitor.User.SecretQuestions = questions

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@id", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@username", SessionBasket.CurrentVisitor.User.Username))
            params.Add(New SqlParameter("@customerID", 0))
            params.Add(New SqlParameter("@secretQuestionsID", SessionBasket.CurrentVisitor.User.SecretQuestionsID))

            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

            DB.ExecuteDT(CN, "spSaveUser", params.ToArray)
            SessionBasket.CurrentVisitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.Visitor


            CheckCompany()
        Catch ex As Exception
            LoginShowError(ex.ToString)
        End Try
    End Sub


    Public Class ReCaptchaClassGS
        Public Shared Function Validate(ByVal EncodedResponse As String) As String
            Dim client = New System.Net.WebClient()

            Dim PrivateKey As String = "6LcD6cwUAAAAAHjBZWF6AfXp8bnuat44s5XeT1N4"

            Dim GoogleReply = client.DownloadString(String.Format("https://www.google.com/recaptcha/api/siteverify?secret={0}&response={1}", PrivateKey, EncodedResponse))

            Dim captchaResponse = Newtonsoft.Json.JsonConvert.DeserializeObject(Of ReCaptchaClassGS)(GoogleReply)

            Return captchaResponse.Success
        End Function

        <JsonProperty("success")>
        Public Property Success() As String
            Get
                Return m_Success
            End Get
            Set(value As String)
                m_Success = value
            End Set
        End Property
        Private m_Success As String

        <JsonProperty("error-codes")>
        Public Property ErrorCodes() As List(Of String)
            Get
                Return m_ErrorCodes
            End Get
            Set(value As List(Of String))
                m_ErrorCodes = value
            End Set
        End Property

        Private m_ErrorCodes As List(Of String)

    End Class
End Class
