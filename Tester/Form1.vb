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

        Dim res = Await GlobalStaffing.SessionBasket.ProxyCheckAsync("zproxy.lum-superproxy.io:22225:lum-customer-shoppincartsd-zone-zone2-ip-216.109.167.72:qhg3njehakyz")

        'Dim result As ExchangeTaskResult
        'Try
        '    result = Await Crypto.GetExchangeStatusAsync(19)
        'Catch ex As Exception
        '    ex.ToString()
        'End Try
        'result.ToString()
        'Dim wallet = GlobalStaffingCrypto.Crypto.CreateWallet()
        'Dim key = GlobalStaffingService.Service1.SaveVaultString(wallet.privateKey)

        'Dim key = GlobalStaffingService.Service1.GetVaultString("ChEkZitwSDunbvveIDWrANUa6yDA6LK3D4UvsfAlG3EL63Kpa+Ep1jd4vt0auinoPlwTu19VWDR6+N7ZPo/oIi/dwCb6/fLOWCpm7StxW01/MVKQShHRx6ML047TKeGdJupHD53ocDu4uJeyqsZK2pwtM5k1xtgiWan8MTsbTZ1IAphaq4uXH8sZuwkkOYyfFYdn0IMv2rY0Fo8tFz9P7g==")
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
