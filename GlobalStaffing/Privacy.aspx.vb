Public Class Privacy
    Inherits System.Web.UI.Page

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        If phText.Controls.Count = 0 Then
            phText.Controls.Add(New LiteralControl(SessionBasket.CurrentTheme("").Terms))
        End If
    End Sub

End Class