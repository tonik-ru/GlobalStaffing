Imports System.Data.SqlClient
Imports Google.Authenticator
Imports VaultClient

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
        Dim qrNeeded As Boolean = False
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
            params.Add(New SqlParameter("@username", V.Customer.User.Username))
            params.Add(New SqlParameter("@fname", V.Customer.User.Fname))
            params.Add(New SqlParameter("@lname", V.Customer.User.Lname))
            params.Add(New SqlParameter("@allowTransfer", Convert.ToInt16(V.Customer.User.AllowTransfer)))
            params.Add(New SqlParameter("@allowProfiles", Convert.ToInt16(V.Customer.User.AllowProfiles)))
            params.Add(New SqlParameter("@allowInvoices", Convert.ToInt16(V.Customer.User.AllowInvoices)))
            params.Add(New SqlParameter("@password", ""))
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
            lblManualSecret.Text = result.ManualEntryKey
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