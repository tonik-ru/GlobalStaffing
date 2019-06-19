Public Class SiteMaster
    Inherits MasterPage

    Public WelcomeText As String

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
            WelcomeText = "<div>Welcome <a href='/Users'>" & WelcomeText & "</a> <a href='/?logoff=1' class='badge badge-primary'>Logoff</a></div>"
            phCompany.Controls.Add(New LiteralControl("<span>" & SessionBasket.CurrentVisitor?.Customer.Name & "</span>"))
            divAvailableFunds.InnerHtml = "Available: <a class='hdr_funds' href='/Transactions'>" & FormatCurrency(SessionBasket.AvailableFunds) & "</a>"
            divAvailableFunds.Visible = True
        Else
            WelcomeText = "<a class='hdr_userName login' href='/Login'>Login</a>"
            divAvailableFunds.Visible = False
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
            Dim errors As New List(Of DataItem)
            errors.Add(New DataItem With {.ID = "critical", .Value = text})
            Response.Clear()
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 410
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