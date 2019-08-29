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
        Dim balance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync("0x8844b65E2045d799B82116cd642038aDE76acE48", GlobalStaffingService.PendingTransactionHandler.ethcoin).ConfigureAwait(False)) / CDec(Math.Pow(10, GlobalStaffingService.PendingTransactionHandler.ethcoin.Decimals))
        Dim C As New GlobalStaffingCrypto.CryptoCoin() With {.CoinCode = "USDC", .ContractAddress = "0xA0b86991c6218b36c1d19D4a2e9Eb0cE3606eB48", .Decimals = 6}
        balance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync("0x8844b65E2045d799B82116cd642038aDE76acE48", C).ConfigureAwait(False)) / CDec(Math.Pow(10, C.Decimals))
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
