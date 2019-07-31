Public Class _Default
    Inherits Page
    Public WelcomeText As String


    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load

        WelcomeText = SessionBasket.CurrentVisitor?.Customer?.User.Fname
        If WelcomeText <> "" Then
            hpLogin.Visible = False
        End If

    End Sub
End Class