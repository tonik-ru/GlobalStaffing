Public Class Proxies
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

    End Sub

    Private Sub butRefreshList_Click(sender As Object, e As EventArgs) Handles butRefreshList.Click
        Try

        Catch ex As Exception
            Master.ShowError(ex.ToString)
        End Try
    End Sub
End Class