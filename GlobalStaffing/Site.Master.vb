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

    Public Sub ClearErrors()
        divError.Controls.Clear()
    End Sub
    Public Sub ShowSystemError(text As String)
        divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Unexpected Error!</strong><br>" & text & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
    End Sub
    Public Sub ShowError(text As String)
        divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Error!</strong><br>" & text & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
    End Sub
    Public Sub ShowInfo(text As String)
        divError.Controls.Add(New LiteralControl("<div class='alert alert-success alert-dismissible fade show' role='alert'>" & text & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
    End Sub
End Class