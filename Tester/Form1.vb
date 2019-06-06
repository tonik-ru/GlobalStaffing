Public Class Form1
    Private Sub btnTest_Click(sender As Object, e As EventArgs) Handles btnTest.Click
        txtRate.Text = Global.GlobalStaffing.CounRates.GetRateCoinMarketCap(txtFrom.Text, txtTo.Text)
    End Sub
End Class
