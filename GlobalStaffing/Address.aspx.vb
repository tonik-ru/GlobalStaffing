Public Class Address
    Inherits Page

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Dim type As String
        type = Page.RouteData.Values("type")
        If String.IsNullOrEmpty(type) Then
            Response.Redirect("~/", True)
        ElseIf type = "Invoice" Then
            Me.Title = "Invoice Addresses"
        ElseIf type = "Profile" Then
            Me.Title = "Profile Addresses"
        Else
            Response.Redirect("~/", True)
        End If
    End Sub
End Class