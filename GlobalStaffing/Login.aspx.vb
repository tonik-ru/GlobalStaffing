Imports Google.Authenticator

Public Class Login
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If IsPostBack = False Then
                If Request.QueryString("authonticate") = "1" Then
                    RenderCode(SessionBasket.CurrentVisitor)
                    mvLogin.ActiveViewIndex = 1
                Else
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
                If V.DeviceAuthorized = False Then
                    RenderCode(V)
                    mvLogin.ActiveViewIndex = 1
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
        Dim authenticator As New TwoFactorAuthenticator
        Dim result As SetupCode = authenticator.GenerateSetupCode("GlobalStaffing", "Login", V.Customer.User.TwoFactorKeyID, 300, 300)
        imgQR.ImageUrl = result.QrCodeSetupImageUrl
        lblManualSecret.Text = result.ManualEntryKey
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