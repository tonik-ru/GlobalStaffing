Imports System.Data.SqlClient
Imports System.Threading
Imports GlobalStaffingCrypto

Public Class Form1
    Private mainThread As Thread
    Private service As GlobalStaffingService.Service1

    Private Async Sub btnTest_Click(sender As Object, e As EventArgs) Handles btnTest.Click
        Try
            txtRate.Text = Await Global.GlobalStaffing.CoinRates.GetRateCoinMarketCapAsync(txtFrom.Text, txtTo.Text)
        Catch ex As Net.WebException
            MsgBox("WebException: " & ex.Message)
            ex.ToString()
        Catch ex As Exception
            MsgBox("Exception: " & ex.Message)
            ex.ToString()
        End Try
    End Sub

    Private Async Sub btnTest2_Click(sender As Object, e As EventArgs) Handles btnTest2.Click
        System.Net.ServicePointManager.ServerCertificateValidationCallback = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors)
                                                                                 If certificate.Issuer = "CN=TokensExchange.Service" Then Return True
                                                                                 If sslPolicyErrors = Net.Security.SslPolicyErrors.None Then Return True
                                                                                 Return False
                                                                             End Function
        'Dim coins As New List(Of CryptoCoin)
        'coins.Add(New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48", .Decimals = 6})
        'Dim arr = Await GlobalStaffingCrypto.Crypto.GetTransactionHistoryAsync("0x67c577234fF2a3AD6af8B79360b8560e2Be4D5E5", coins, #8/1/2019#, #10/1/2019#).ConfigureAwait(False)
        'Dim ev As TransferEvent = Nothing
        'Dim fromAmount = 308D
        'Dim matchDT = #8/26/2019 19:11#.AddMinutes(15)
        'Dim possibleDT = #8/26/2019 19:11#.AddHours(2)
        'Dim w = arr.Where(Function(x) Not x.Equals(ev) AndAlso x.Coin IsNot Nothing AndAlso (x.Amount / CDec(Math.Pow(10, x.Coin.Decimals))) = fromAmount AndAlso possibleDT >= x.BlockDate)
        'Dim l = String.Join(" ", w.Select(Function(y) y.TxID))
        'l.ToString()


        'Dim pK = GlobalStaffingService.Service1.GetVaultString("pmP2wCAZOn8CuXGX66kwVgMKv896RKPTIP/i65ZVear8AUQyqz7f0+Y72KPX6jOmJ/Ykm0ITDd/6X5/ldVFeat3Lf5CgiSILTXPBtficUueB+AcBkGgkdN9Nbz6Xbjf7rGRW/ybqqcr8Eqj75YIagHvqlRtD6ivOK+NxzJrpRnkZq8g+LUoT41zpsY64XuYNq/Ng2xUKc8lT8sj7ptURhg==")
        'Dim from = Eth.GetWalletAddress(pK)
        'Dim result = Await GlobalStaffingCrypto.Crypto.SendAsync(from, pK, "0x64Dd95d92be538ba37b5C84F4643752A3Eeb4c59",
        '                                      New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48", .Decimals = 6},
        '                                      60790000, Nothing).ConfigureAwait(False)
        'result.ToString()
        Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.DepositScheduleHandler))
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

    Private Async Sub Refund_Click(sender As Object, e As EventArgs) Handles btnRefund.Click
        Dim keyID = "gxz8zhPGPm9Th5506r/dkOpH87cMFurmVnC7NI0WL7A3HhTeWu8Hx0BRzKazWOkFWA9M2ez6rC5hFeTOf5uOxxtfEKKre/XhnaS/Kz3RQLeH1Hn3Vyi2cZP1UBOdey+xtQ/uOn032xNX5kF9bxDraS2YK5bDEIYKdQL+OmS0e0PqiICEcNOUL6iD/Ds7r37X"
        Dim toAddress = "0xFF1a6e1106931CFE34D83216EbCe4156156B57Bc"
        Dim amount = 3039.92D
        Dim coinAmount = CDec(amount * Math.Pow(10, 6))
        Dim pK = GlobalStaffingService.Service1.GetVaultString(keyID)
        Dim from = Eth.GetWalletAddress(pK)
        Dim result = Await GlobalStaffingCrypto.Crypto.SendAsync(from, pK, toAddress,
                                              New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48", .Decimals = 6},
                                              coinAmount, Nothing).ConfigureAwait(False)
        result.ToString()
    End Sub
End Class
