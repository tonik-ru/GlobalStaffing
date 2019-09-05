Imports System.Data.SqlClient
Imports System.Threading
Imports GlobalStaffingCrypto

Public Class Form1
    Private mainThread As Thread
    Private service As GlobalStaffingService.Service1

    Private Async Sub btnTest_Click(sender As Object, e As EventArgs) Handles btnTest.Click
        txtRate.Text = Await Global.GlobalStaffing.CoinRates.GetRateCoinMarketCapAsync(txtFrom.Text, txtTo.Text)
    End Sub

    Private Async Sub btnTest2_Click(sender As Object, e As EventArgs) Handles btnTest2.Click
        System.Net.ServicePointManager.ServerCertificateValidationCallback = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors)
                                                                                 If certificate.Issuer = "CN=TokensExchange.Service" Then Return True
                                                                                 If sslPolicyErrors = Net.Security.SslPolicyErrors.None Then Return True
                                                                                 Return False
                                                                             End Function
        'Dim key = GlobalStaffingService.Service1.SaveVaultString("52F5FA0A45A4FDF5AB45D0E26D70E97C517371002B6DDBED16D97A71CDBFC14E")
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.PendingTransactionHandler))
        Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.QbTransactionHandler))
        Dim result = Await Crypto.GetExchangeStatusAsync(50).ConfigureAwait(False)

    End Sub

    Private Sub btnRun_Click(sender As Object, e As EventArgs) Handles btnRun.Click
        If service Is Nothing Then service = New GlobalStaffingService.Service1
        service.ExitRequested = False
        If mainThread Is Nothing _
                OrElse mainThread.ThreadState = ThreadState.Aborted _
                OrElse mainThread.ThreadState = ThreadState.Stopped _
                OrElse mainThread.ThreadState = ThreadState.Suspended Then
            mainThread = New Thread(AddressOf service.mainLoop)
        End If

        If Not mainThread.IsAlive Then
            mainThread.Start()
        End If

    End Sub
End Class
