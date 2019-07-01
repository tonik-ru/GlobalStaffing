Imports System.Data.SqlClient
Imports Google.Authenticator
Imports VaultClient

Public Class Login
    Inherits PageBase

    Protected qrNeeded As Boolean = False


    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If IsPostBack = False Then
                If Request.QueryString("authonticate") = "1" Then
                    RenderCode(SessionBasket.CurrentVisitor)
                    mvLogin.ActiveViewIndex = 2
                    Master.ShowError("Additional Authentication Required")
                ElseIf Request.QueryString("passreset") = "1" Then
                    mvLogin.ActiveViewIndex = 1
                    Master.ShowError("Password Reset Required")
                Else
                    If Request.QueryString("permission") = "0" Then
                        Master.ShowError("You don't have required permission.")
                    End If
                    mvLogin.ActiveViewIndex = 0
                End If
            End If

        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try
    End Sub

    Private Sub butLogin_Click(sender As Object, e As EventArgs) Handles butLogin.Click
        Try
            Dim V As Visitor = SessionBasket.CurrentVisitor

            Dim errors As String = V.Login(CN, txtUsername.Text, txtPassword.Text)

            If errors = "" Then
                If V.Customer.User.ResetPassRequired Then
                    mvLogin.ActiveViewIndex = 1
                ElseIf V.DeviceAuthorized = False Then
                    RenderCode(V)
                    mvLogin.ActiveViewIndex = 2
                Else
                    If SessionBasket.WaitingURL = "" Then
                        Response.Redirect("/", True)
                    Else
                        Response.Redirect(SessionBasket.WaitingURL, True)
                    End If
                End If
            Else
                divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Error!</strong><br>" & errors & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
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
                params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.Customer.User.ID))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
                params.Add(New SqlParameter("@id", SessionBasket.CurrentVisitor.Customer.User.ID))
                params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(txtPasswordN.Text, Common.Key)))
                params.Add(New SqlParameter("@passResetRequired", 0))

                DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

                SessionBasket.CurrentVisitor.Customer.User.ResetPassRequired = False
                SessionBasket.CurrentVisitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.CurrentVisitor

                If V.DeviceAuthorized = False Then
                    RenderCode(V)
                    mvLogin.ActiveViewIndex = 2
                Else
                    If SessionBasket.WaitingURL = "" Then
                        Response.Redirect("/", True)
                    Else
                        Response.Redirect(SessionBasket.WaitingURL, True)
                    End If
                End If
            Else
                divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Error!</strong><br>" & errors & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try
    End Sub

    Private Sub RenderCode(V As Visitor)
        If V.Customer.User.TwoFactorKeyID = "" Then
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

            Dim vault As New DataManager(Nothing) With {
              .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
              .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
              .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

            Dim temp As IStorageKey = vault.AddString(pharse)
            pharse = temp.EncodedKey


            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@operatorUserID", V.Customer.User.ID))
            params.Add(New SqlParameter("@customerID", V.Customer.ID))
            params.Add(New SqlParameter("@id", V.Customer.User.ID))
            params.Add(New SqlParameter("@twoFactorKeyID", pharse))

            DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

            V.Customer.User.TwoFactorKeyID = pharse
            V.IsDirty = True
            SessionBasket.Visitor = V
        End If

        Dim authenticator As New TwoFactorAuthenticator
        Dim result As SetupCode = authenticator.GenerateSetupCode("GlobalStaffing", "Login", V.Customer.User.TwoFactorKeyID, 300, 300)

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
            Dim IsValid As Boolean = authenticator.ValidateTwoFactorPIN(SessionBasket.CurrentVisitor.Customer.User.TwoFactorKeyID, txtToken.Text)
            If IsValid = False Then
                Master.ShowError("Invalid Code")
            Else
                Dim C As New Web.HttpCookie("authorizedDevice")
                C.Item("r") = Now.ToString
                C.Expires = Now.AddMonths(1)
                Context.Response.Cookies.Add(C)

                If SessionBasket.WaitingURL = "" Then
                    Response.Redirect("/", True)
                Else
                    Response.Redirect(SessionBasket.WaitingURL, True)
                End If
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try
    End Sub

End Class