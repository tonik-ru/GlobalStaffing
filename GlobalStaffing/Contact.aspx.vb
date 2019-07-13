Public Class Contact
    Inherits GlobalStaffing.PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

    End Sub

    Private Sub butMessage_Click(sender As Object, e As EventArgs) Handles butMessage.Click
        Master.ShowError("Message Not Sent")
    End Sub
End Class