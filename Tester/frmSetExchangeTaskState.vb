Public Class frmSetExchangeTaskState
    Public Property TaskID As Integer
    Public Property NewState As Integer

    Private Sub btnOK_Click(sender As Object, e As EventArgs) Handles btnOK.Click
        Integer.TryParse(txtTaskID.Text, TaskID)
        Integer.TryParse(txtNewState.Text, NewState)
        DialogResult = DialogResult.OK
        Close()
    End Sub
End Class