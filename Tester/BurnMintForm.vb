Public Class BurnMintForm
    Public Property Coin As String
    Public Property Address As String
    Public Property Amount As Decimal

    Private Sub btnAction_Click(sender As Object, e As EventArgs) Handles btnAction.Click
        Coin = cboCoin.SelectedItem
        Address = txtAddress.Text
        Amount = CDec(txtAmount.Text)
        DialogResult = DialogResult.OK
        Close()
    End Sub

    Private Sub BurnMintForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        cboCoin.SelectedIndex = 0
    End Sub
End Class