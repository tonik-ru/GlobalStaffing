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
        'GlobalStaffing.Common.isValidBtcAddress("1AGNa15ZQXAZUgFiqJ2i7Z2DPU2J6hW62i")
        System.Net.ServicePointManager.ServerCertificateValidationCallback = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors)
                                                                                 If certificate.Issuer = "CN=TokensExchange.Service" Then Return True
                                                                                 If sslPolicyErrors = Net.Security.SslPolicyErrors.None Then Return True
                                                                                 Return False
                                                                             End Function

        Await GlobalStaffingService.Logger.SendEmailNotificationAsync("1234", "test message")
        Await GlobalStaffingService.Logger.SendEmailNotificationAsync("5678", "test message 2")
        Await GlobalStaffingService.Logger.SendEmailNotificationAsync("4321", "test message 3")
        'Dim res = Await GlobalStaffing.SessionBasket.ProxyCheckAsync("zproxy.lum-superproxy.io:22225:lum-customer-shoppincartsd-zone-zone2-ip-216.109.167.72:qhg3njehakyz")

        'Dim result As ExchangeTaskResult
        'Try
        '    result = Await Crypto.GetExchangeStatusAsync(19)
        'Catch ex As Exception
        '    ex.ToString()
        'End Try
        'result.ToString()
        'Dim wallet = GlobalStaffingCrypto.Crypto.CreateWallet()
        'Dim key = GlobalStaffingService.Service1.SaveVaultString(wallet.privateKey)

        'Dim key = GlobalStaffingService.Service1.GetVaultString("QMqRCfR8bE2X9xxX9fJ4H4SvUE6gOWuw50DXnBWnzRSyNWKBKMG7rGyOgafIL4m/3helXo/EO93mySwnUqX0PXhmFmpQpFK/IDip1NYywgGC1m/MoAPJfR6tnukgNE3vLXD+6CkM//kVItfQbwjN6kiZaNuLwGeB0FHTlK9KOmZgrildxL+rnGsxBpKklDl9nlcBrLXGL787JkfLOAlrhA==")
        'If service Is Nothing Then service = New GlobalStaffingService.Service1
        'service.ExitRequested = False
        'service.RunPendingHandler()
        'service.RunTempWalletHandler()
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
