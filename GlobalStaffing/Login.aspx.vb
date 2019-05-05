Public Class Login
    Inherits System.Web.UI.Page

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

    End Sub

    Private Sub butLogin_Click(sender As Object, e As EventArgs) Handles butLogin.Click
        Dim V As Visitor = SessionBasket.CurrentVisitor
        Dim errors As String = V.Login(txtUsername.Text, txtPassword.Text)
        errors = "somethine happened"
        If errors = "" Then
            If SessionBasket.WaitingURL = "" Then
                Response.Redirect("/", True)
            Else
                Response.Redirect(SessionBasket.WaitingURL, True)
            End If
        Else
            divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Error!</strong><br>" & errors & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
        End If

    End Sub
End Class