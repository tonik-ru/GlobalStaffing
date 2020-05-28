Imports System.Data.SqlClient
Imports Google.Authenticator
Imports Newtonsoft.Json
Imports VaultClient

Public Class Login
    Inherits PageBase

    Public ThemePath As String
    Protected qrNeeded As Boolean = False
    Const loginAttempts As Integer = 1

    Enum eTab
        Login = 0
        Password = 1
        Authenticate = 2
        AccountList = 3
        Register = 4
    End Enum

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If

            altStylePage_wrp.Attributes("class") = "altStylePage_wrp"
            gsLogo.Attributes("class") = "gs-logo-login db text-center"

            ThemePath = "/ContentTheme/" & CType(Web.HttpContext.Current.Items("themes"), Theme).ID & "/"

            If SessionBasket.IsVisitorBlocked(SessionBasket.CurrentVisitor.IPAddress) Then
                LoginShowError("Your access was restricted due to excessive login attempts")
                butLogin.Visible = False
                mvLogin.ActiveViewIndex = eTab.Login
                altStylePage_wrp.Attributes("class") &= " login"
                gsLogo.Attributes("class") &= " lg"
            ElseIf IsPostBack = False Then
                If Request.QueryString("invite") <> "" Then
                    PrepareInvitation()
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
            ElseIf Request.Form("g-Recaptcha-Response") <> "" Then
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

            If qrNeeded = False Then
                divError.Attributes("class") &= " qrNotNeededError"
            End If

        Catch ex As Exception
            LoginShowError(ex.ToString)
        End Try
    End Sub

    Dim isLoginProcessed As Boolean = False
    Private Sub butLogin_Click(sender As Object, e As EventArgs) Handles butLogin.Click
        If isLoginProcessed Then
            Exit Sub
        End If

        Try
            Dim V As Visitor = SessionBasket.CurrentVisitor

            Dim errors As String = ""
            Dim attempts As Integer = SessionBasket.VisitorLoginAttempts(V.IPAddress)
            If attempts + 1 > loginAttempts AndAlso hCaptchaFlag.Value = "1" Then
                If Request.Form("g-Recaptcha-Response") = "" Then
                    errors = "Capcha didn't match"
                ElseIf ReCaptchaClassGS.Validate(Request.Form("g-Recaptcha-Response")) = False Then
                    errors = "Capcha didn't match"
                End If
            End If
            If errors = "" Then
                Dim inviteData As String() = Nothing
                Dim inviteID As Integer = 0
                Try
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
                Catch
                End Try

                errors = V.Login(CN, txtUsername.Text, txtPassword.Text, hFinger.Value, inviteID)

                If Request.Cookies("invite") IsNot Nothing Then
                    Try
                        Response.Cookies.Remove("invite")
                    Catch ex As Exception
                    End Try
                    Dim C As New Web.HttpCookie("invite")
                    C.Expires = Now.AddDays(-1)
                    Response.Cookies.Add(C)
                End If
            End If


            If errors = "" Then
                If V.authorizedDevice AndAlso V.deviceInvalidateDate > DateTime.MinValue AndAlso V.deviceInvalidateDate > V.authorizedDeviceDate Then
                    Try
                        Response.Cookies.Remove("lad")
                    Catch ex As Exception
                    End Try
                    Dim C As New Web.HttpCookie("lad")
                    C.Expires = Now.AddDays(-1)
                    Response.Cookies.Add(C)
                    V.authorizedDevice = False
                    V.authorizedDeviceDate = DateTime.MinValue
                    V.IsDirty = True
                    SessionBasket.Visitor = V
                End If

                SessionBasket.VisitorLoginAttempts(V.IPAddress) = 0

                If V.User.ResetPassRequired Then
                    mvLogin.ActiveViewIndex = eTab.Password
                ElseIf V.DeviceAuthorized = False Then
                    RenderCode(V)
                    mvLogin.ActiveViewIndex = eTab.Authenticate
                Else
                    CheckCompany()
                End If
            Else
                attempts += 1
                SessionBasket.VisitorLoginAttempts(V.IPAddress) = attempts

                If attempts > loginAttempts Then
                    Master.Page.Header.Controls.Add(New LiteralControl("<script src='https://www.google.com/recaptcha/api.js' async defer></script>"))
                    If phCaptcha.Controls.Count = 0 Then
                        phCaptcha.Controls.Add(New LiteralControl("<div Class='g-recaptcha' data-sitekey='6LcD6cwUAAAAALmBvFp7ggHMhdqYHkcBfnVaFAxy' data-callback='redirect'></div>"))
                        hCaptchaFlag.Value = "1"
                    End If
                End If


                divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Error!</strong><br>" & errors & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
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
                errors = "Password cannot be blank"
            ElseIf txtPasswordN.Text <> txtPasswordC.Text Then
                errors = "Password don't match"
            ElseIf Common.ValidatePassword(txtPasswordN.Text) = False Then
                errors = "Password must be at least 8 characters long and include at least one Upper Case, Lower Case, Digit"
            End If

            If errors = "" Then
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@customerID", 0))
                params.Add(New SqlParameter("@id", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(txtPasswordN.Text, Common.Key)))
                params.Add(New SqlParameter("@passResetRequired", 0))

                DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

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
                divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Error!</strong><br>" & errors & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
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


            Dim IsValid As Boolean = SessionBasket.TwoFA(SessionBasket.CurrentVisitor.User, txtToken.Text).Count = 0
            If IsValid = False Then
                LoginShowError("Invalid Code")
            Else
                Dim V As Visitor = SessionBasket.CurrentVisitor

                If chkRememberCode.Checked Then
                    V.SetAuthorizeDeviceCookie(Context.Response)
                End If

                V.authorizedDevice = True
                V.authorizedDeviceDate = Now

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

                DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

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
        ElseIf V.User IsNot Nothing AndAlso V.ActiveCustomer Is Nothing Then
            If V.Customers.Count = 1 Then
                V.ActiveCustomer = V.Customers(0)
                V.IsDirty = True
                SessionBasket.Visitor = V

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
                    cboGroup.Items.Add(New ListItem("Filter Groups", ""))
                    cboGroup.Items(0).Attributes.Add("disabled selected", "")
                    cboGroup.Items.Add(New ListItem("All", "0"))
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
            If SessionBasket.WaitingURL = "" Then
                Response.Redirect("/", True)
            Else
                Response.Redirect(SessionBasket.WaitingURL, True)
            End If
        End If
    End Sub
    Private Sub lnkCompany_Click(sender As Object, e As EventArgs) Handles lnkCompany.Click
        Try
            If SessionBasket.CurrentVisitor.Customers Is Nothing AndAlso SessionBasket.CurrentVisitor.User Is Nothing Then
                Response.Redirect("~/Login", True)
                Exit Sub
            End If

            If hCompany.Value <> "" Then
                SessionBasket.CurrentVisitor.ActiveCustomer = SessionBasket.CurrentVisitor.Customers.FirstOrDefault(Function(x) x.ID = hCompany.Value)
                SessionBasket.CurrentVisitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.Visitor
                CheckCompany()
            End If
        Catch ex As Exception
            LoginShowError(ex.ToString)
        End Try
    End Sub
    Public Sub LoginShowError(text As String)
        divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Error!</strong><br>" & text & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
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
                    C.Item("data") = Request.QueryString("invite")
                    C.Expires = inviteData(0)
                    Response.Cookies.Add(C)
                End If

                txtNewEmail.Text = R("emailAddress").ToString
                txtNewFirst.Text = R("fname").ToString
                txtNewLast.Text = R("lname").ToString
                txtNewUser.Focus()
                mvLogin.ActiveViewIndex = eTab.Register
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
            If String.IsNullOrEmpty(txtNewFirst.Text.Trim) Then
                LoginShowError("First Name cannot be blank")
                Exit Sub
            End If
            If String.IsNullOrEmpty(txtNewEmail.Text.Trim) Then
                LoginShowError("Email Address cannot be blank")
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
                LoginShowError("Password must be at least 8 characters long and include at least one Upper Case, Lower Case, Digit")
                Exit Sub
            End If
            If Len(txtNewUser.Text) < 4 Then
                LoginShowError("Username must be at least 4 characters long")
                Exit Sub
            End If

            Dim R As DataRow = CType(ViewState("inviteData"), DataTable).Rows(0)

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@operatorUserID", R("createBy")))
            params.Add(New SqlParameter("@username", txtNewUser.Text))
            params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(txtNewPassword.Text, Common.Key)))

            params.Add(New SqlParameter("@fname", txtNewFirst.Text.Trim))
            params.Add(New SqlParameter("@lname", txtNewLast.Text.Trim))
            params.Add(New SqlParameter("@emailAddress", txtNewEmail.Text.Trim))

            params.Add(New SqlParameter("@customerID", R("customerID")))
            params.Add(New SqlParameter("@allowTransfer", Convert.ToInt16(R("AllowTransfer"))))
            params.Add(New SqlParameter("@allowProfiles", Convert.ToInt16(R("AllowProfiles"))))
            params.Add(New SqlParameter("@AllowRecipient", Convert.ToInt16(R("AllowRecipient"))))
            params.Add(New SqlParameter("@allowInvoices", Convert.ToInt16(R("AllowInvoices"))))
            params.Add(New SqlParameter("@allowUsers", Convert.ToInt16(R("AllowUsers"))))
            params.Add(New SqlParameter("@allowDepositSchedule", Convert.ToInt16(R("AllowDepositSchedule"))))

            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveUser", params.ToArray)
            ID = DT.Rows(0).Item("id") 'refresh if new record

            'clean up
            DB.ExecuteDT(CN, "spSaveUserInvite", New SqlParameter() {New SqlParameter("@id", R("id"))})  'delete invite
            If Request.Cookies("invite") IsNot Nothing Then
                Try
                    Response.Cookies.Remove("invite")
                Catch ex As Exception
                End Try
                Dim C As New Web.HttpCookie("invite")
                C.Expires = Now.AddDays(-1)
                Response.Cookies.Add(C)
            End If

            'login
            SessionBasket.WaitingURL = ""
            txtUsername.Text = txtNewUser.Text
            txtPassword.Text = txtNewPassword.Text
            mvLogin.ActiveViewIndex = eTab.Login
            butLogin_Click(sender, e)
        Catch ex As Exception
            If ex.ToString.Contains("Username already exists") Then
                LoginShowError("Username already exists.  Please choose another username")
            Else
                LoginShowError(ex.ToString)
            End If
        End Try
    End Sub


    Private Sub butSignupLogin_Click(sender As Object, e As EventArgs) Handles butSignupLogin.Click
        Try
            mvLogin.ActiveViewIndex = eTab.Login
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
