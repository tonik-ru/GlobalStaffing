Imports System.Data.SqlClient
Imports GlobalStaffingCrypto

Public Class Form1
    Private Async Sub btnTest_Click(sender As Object, e As EventArgs) Handles btnTest.Click
        txtRate.Text = Await Global.GlobalStaffing.CoinRates.GetRateCoinMarketCapAsync(txtFrom.Text, txtTo.Text)
    End Sub

    Private Sub btnTest2_Click(sender As Object, e As EventArgs) Handles btnTest2.Click
        Dim service = New GlobalStaffingService.Service1
        service.RunIncomingTransactionHandler()
    End Sub

End Class
