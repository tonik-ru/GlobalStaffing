Public Class SiteMaster
    Inherits MasterPage

    Public WelcomeText As String
    Public AllowInvoices As Boolean
    Public AllowProfiles As Boolean
    Public AllowTransfer As Boolean

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Session.Item("hit") = Now

        Select Case Request.Url.AbsolutePath
            Case "/Profiles", "/Transfer"
                If SessionBasket.CurrentVisitor.IsLoggedIn = False Then
                    SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                    Response.Redirect("~/Login", True)
                    Exit Sub
                End If
            Case Else
                SessionBasket.WaitingURL = ""
        End Select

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
            AllowInvoices = SessionBasket.CurrentVisitor.Customer.User.AllowInvoices
            AllowProfiles = SessionBasket.CurrentVisitor.Customer.User.AllowProfiles
            AllowTransfer = SessionBasket.CurrentVisitor.Customer.User.AllowTransfer
        End If

    End Sub
End Class