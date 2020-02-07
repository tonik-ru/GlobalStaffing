Imports System.Data.SqlClient
Imports Google.Authenticator
Imports Newtonsoft.Json
Imports VaultClient

Public Class Login
    Inherits PageBase

    Protected qrNeeded As Boolean = False
    Const loginAttempts As Integer = 1

    Enum eTab
        Login = 0
        Password = 1
        Authonticate = 2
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

            If SessionBasket.IsVisitorBlocked Then
                LoginShowError("Your access was restricted due to excessive login attempts")
                butLogin.Visible = False
                mvLogin.ActiveViewIndex = eTab.Login
                altStylePage_wrp.Attributes("class") &= " login"
                gsLogo.Attributes("class") &= " lg"
            ElseIf IsPostBack = False Then
                If Request.QueryString("invite") <> "" Then
                    Dim inviteData As String
                    Try
                        inviteData = Common.Decrypt(Request.QueryString("invite"))
                        mvLogin.ActiveViewIndex = eTab.Register
                    Catch ex As Exception
                        LoginShowError("Invitation not available")
                        butLogin.Visible = False
                        mvLogin.ActiveViewIndex = eTab.Login
                        altStylePage_wrp.Attributes("class") &= " login"
                        gsLogo.Attributes("class") &= " lg"
                    End Try
                ElseIf Request.QueryString("authonticate") = "1" Then
                    RenderCode(SessionBasket.CurrentVisitor)
                    mvLogin.ActiveViewIndex = eTab.Authonticate
                    LoginShowError("Additional Authentication Required")
                ElseIf Request.QueryString("passreset") = "1" Then
                    mvLogin.ActiveViewIndex = eTab.Password
                    LoginShowError("Password Reset Required")
                ElseIf SessionBasket.CurrentVisitor?.User IsNot Nothing AndAlso SessionBasket.CurrentVisitor?.ActiveCustomer Is Nothing Then
                    CheckCompany()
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
                If Request.QueryString("authonticate") = "1" Then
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

    Private Sub butLogin_Click(sender As Object, e As EventArgs) Handles butLogin.Click
        Try
            Dim V As Visitor = SessionBasket.CurrentVisitor

            Dim errors As String = ""
            If Val(Session("loginAttempts")) > loginAttempts Then
                If Request.Form("g-Recaptcha-Response") = "" Then
                    errors = "Capcha didn't match"
                ElseIf ReCaptchaClassGS.Validate(Request.Form("g-Recaptcha-Response")) = False Then
                    errors = "Capcha didn't match"
                End If
            End If
            If errors = "" Then
                errors = V.Login(CN, txtUsername.Text, txtPassword.Text, hFinger.Value)
            End If


            If errors = "" Then
                Session("loginAttempts") = ""
                If V.User.ResetPassRequired Then
                    mvLogin.ActiveViewIndex = eTab.Password
                ElseIf V.DeviceAuthorized = False Then
                    RenderCode(V)
                    mvLogin.ActiveViewIndex = eTab.Authonticate
                Else
                    CheckCompany()
                End If
            Else
                Session("loginAttempts") = Val(Session("loginAttempts")) + 1

                If Val(Session("loginAttempts")) > loginAttempts Then
                    Master.Page.Header.Controls.Add(New LiteralControl("<script src='https://www.google.com/recaptcha/api.js' async defer></script>"))
                    phCaptcha.Controls.Add(New LiteralControl("<div Class='g-recaptcha' data-sitekey='6LcD6cwUAAAAALmBvFp7ggHMhdqYHkcBfnVaFAxy' data-callback='redirect'></div>"))
                End If


                divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Error!</strong><br>" & errors & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
            End If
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
                    mvLogin.ActiveViewIndex = eTab.Authonticate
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

    Private Sub butAuthonticate_Click(sender As Object, e As EventArgs) Handles butAuthonticate.Click
        Try
            Dim authenticator As New TwoFactorAuthenticator
            Dim IsValid As Boolean = authenticator.ValidateTwoFactorPIN(SessionBasket.CurrentVisitor.User.TwoFactorKey, txtToken.Text, New TimeSpan(0, 0, 60))
            If IsValid = False Then
                LoginShowError("Invalid Code")
            Else
                If chkRememberCode.Checked Then
                    Dim C As New Web.HttpCookie("authorizedDevice")
                    C.Item("r") = Now.ToString
                    C.Expires = Now.AddMonths(1)
                    Context.Response.Cookies.Add(C)
                End If

                Dim V As Visitor = SessionBasket.CurrentVisitor
                V.authorizedDevice = True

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
        optCompnay.Items.Clear()

        If V.DeviceAuthorized = False Then
            RenderCode(V)
            mvLogin.ActiveViewIndex = eTab.Authonticate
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
                For Each C As Customer In V.Customers
                    optCompnay.Items.Add(New ListItem With {.Text = C.Name, .Value = C.ID, .Selected = C.PreferedCustomer})
                Next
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

            If optCompnay.SelectedValue <> "" Then
                SessionBasket.CurrentVisitor.ActiveCustomer = SessionBasket.CurrentVisitor.Customers.FirstOrDefault(Function(x) x.ID = optCompnay.SelectedValue)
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
End Class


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