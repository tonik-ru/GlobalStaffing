Public Class SiteMaster
    Inherits MasterPage

    Public WelcomeText As String
    Public AllowInvoices As Boolean
    Public AllowProfiles As Boolean
    Public AllowTransfer As Boolean

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load


        WelcomeText = SessionBasket.CurrentVisitor?.Customer?.User.Fname
        If WelcomeText <> "" Then
            If SessionBasket.CurrentVisitor?.Customer?.User.SuperUser Then
                WelcomeText = "<a Class='navbar-brand' href='/Users'>" & WelcomeText & "</a>"
            Else
                WelcomeText = "<a Class='navbar-brand'>" & WelcomeText & "</a>"
            End If
        Else
            WelcomeText = "<a Class='navbar-brand' href='/Login'>Login</a>"
        End If

        If SessionBasket.CurrentVisitor.IsLoggedIn Then
            Dim U As User = SessionBasket.CurrentVisitor.Customer.User
            AllowInvoices = U.AllowInvoices OrElse U.SuperUser
            AllowProfiles = U.AllowProfiles OrElse U.SuperUser
            AllowTransfer = U.AllowTransfer OrElse U.SuperUser
        End If

    End Sub
End Class