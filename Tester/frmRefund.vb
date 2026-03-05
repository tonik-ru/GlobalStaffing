Public Class frmRefund

    Public Property TxID As String
    Public Property Coin As String
    Public Property Address As String
    Public Property Amount As Decimal

    Private Sub TypeCheckedChanged(sender As Object, e As EventArgs) Handles RadioButton1.CheckedChanged, RadioButton2.CheckedChanged
        grpTxID.Enabled = RadioButton1.Checked
        grpParameters.Enabled = RadioButton2.Checked
        If grpParameters.Enabled Then
            TxID = ""
            txtTxID.Text = TxID
        End If
    End Sub

    Private Sub frmRefund_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        'cboCoin.SelectedIndex = 0
    End Sub

    Private Sub btnAction_Click(sender As Object, e As EventArgs) Handles btnAction.Click
        If grpTxID.Enabled Then
            TxID = txtTxID.Text
        Else
            TxID = ""
            Coin = cboCoin.SelectedItem
            Address = txtAddress.Text
            Amount = CDec(txtAmount.Text)
        End If
        DialogResult = DialogResult.OK
        Close()
    End Sub
End Class