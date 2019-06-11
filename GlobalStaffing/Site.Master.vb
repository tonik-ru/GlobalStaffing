Public Class SiteMaster
    Inherits MasterPage

    Public WelcomeText As String
    Public AllowInvoices As Boolean
    Public AllowProfiles As Boolean
    Public AllowTransfer As Boolean
    Public isMobile As Boolean = False 'make it work like on sce

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Request.QueryString("logoff") = "1" Then
            SessionBasket.CurrentVisitor.Customer = Nothing
            Response.Redirect("~/", True)
            Exit Sub
        End If

        isMobile = Microsoft.AspNet.FriendlyUrls.Resolvers.WebFormsFriendlyUrlResolver.IsMobileView(New HttpContextWrapper(Context))

        WelcomeText = SessionBasket.CurrentVisitor?.Customer?.User.Fname
        If WelcomeText <> "" Then
            WelcomeText = "Welcome <a class='hdr_userName' href='/Users'>" & WelcomeText & "</a> <a class='hdr_userName' href='/?logoff=1'>Logoff</a>"
            phCompany.Controls.Add(New LiteralControl("<span class='navbar-brand'>" & SessionBasket.CurrentVisitor?.Customer.Name & "</span>"))
        Else
            WelcomeText = "<a class='hdr_userName login' href='/Login'>Login</a>"
        End If

        If SessionBasket.CurrentVisitor.IsLoggedIn Then
            Dim U As User = SessionBasket.CurrentVisitor.Customer.User
            AllowInvoices = U.AllowInvoices OrElse U.SuperUser
            AllowProfiles = U.AllowProfiles OrElse U.SuperUser
            AllowTransfer = U.AllowTransfer OrElse U.SuperUser
        End If

        If isMobile Then
            Body.Attributes("class") &= " rd-m"
        Else
            Body.Attributes("class") &= " rd-d"
        End If

    End Sub

    Public Sub ClearErrors()
        divError.Controls.Clear()
    End Sub
    Public Sub ShowSystemError(text As String)
        If text.Contains("ThreadAbortException") Then
            Exit Sub
        End If

        If Request.Params("action") <> "" Then
            Response.Clear()
            Response.Status = 410
            Response.Write(text)
        Else
            divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Unexpected Error!</strong><br>" & text & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
        End If
    End Sub
    Public Sub ShowError(text As String)
        divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Error!</strong><br>" & text & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
    End Sub
    Public Sub ShowInfo(text As String)
        divError.Controls.Add(New LiteralControl("<div class='alert alert-success alert-dismissible fade show' role='alert'>" & text & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
    End Sub
End Class