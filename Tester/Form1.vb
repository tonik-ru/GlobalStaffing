Imports System.Data.SqlClient
Imports System.Threading
Imports GlobalStaffingCrypto
Imports GlobalStaffing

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
        Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12
        System.Net.ServicePointManager.ServerCertificateValidationCallback = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors)
                                                                                 If certificate.Issuer = "CN=TokensExchange.Service" Then Return True
                                                                                 If sslPolicyErrors = Net.Security.SslPolicyErrors.None Then Return True
                                                                                 Return False
                                                                             End Function
        ' Debug wallets Vault keys:
        ' -------------------------
        ' 0xD628 - JAZlJ7dQ47MQnCJlLnNZHkORGdn6x33lm0EU8Kg0CgX2W4lOMQoSbZxAOgbydWUSw0wKvrnbxerOdwuv/kI7T0CqoHnzI4EM+zd53ciepEDR9j6ePNLJcH7dWENHUdpJeNdLertJLx3ARQYT0pzh8+CB68JWyJ4DuZCF6YxKcqK/sHgOWZJM/w4W4DhkMi7B6ShC2VkauDhyQ4Q/Lx3+0Q==
        ' 0x8844 - 2L9DFRkri0KkQcV8N6Ez9ucqfzct8xQIL28gsxeqhtpqgsHiUk3xs8abA8MS+xG+nxdrdYyPLJ638+/WG7YQMiUniQnVRT9OQ5S5t3XeUN3dIaij783klQW1X7FxJyxGaqUEIzLuGsTbZY36V2FKn4DtALDJf7gP4zZKPafi92lzXUdJyBSbu/3LloD7ezXW66Gq/Wq50CIlCbpzuf3EDw==
        ' 0x780a - FUl4EuKP1vUu1B5ZSyj1foftSXKaJLIxd2d6H2KdiwGRlvKRWCmxfihfbdcBJ5kIbPqpLrL3qPX3EKtl8OTqCxnzk+rDjeXAJQJhsbE3QfX75RbbqD/mfzDIYsTRZCf4CMEQggO5R8e2q1OrKbSOML9BKbr1M/1hB38ss2IapjxO8gGAuQj8AcZTwwptIFIr
        ' 0x300A - d7a/J8/RUQdEyKbsewGNuqkQuW6R9IA3PvnjVejf+pgZkfH+ERT+U7StG3DOXamLRh3ru58cR4kGUmyIeMtFt/SNAtgTnqTPfv3GkWhyQbSQW11xufBp77bQj8ZOtFNG3dmXiQK5FvcU0FuLL2yZ6Fuzzts32r1pmfA/Dc5s3hecTLLm++zUIlrY/xCwrwve
        ' -------------------------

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



        '**** replace transaction
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.GasPriceHandler)).ConfigureAwait(False)
        ''ETH REFUND
        'Dim amount As Decimal = 0.009416245347134325D
        'Dim nonce As Numerics.BigInteger = 976
        'Dim pK = "48EF64896F3515BF844990F87933EECFFBBC1B4F63F7A407A00B159E300928CE" 'Common.GetVaultString("UaWfrw0kpm0fFqd+WXSms0/p6RbiTobXXmcecZvIWVx8XNUknJnZeK8yfo6Tdg2jd5RK7KFRxf+BYjfWfP7gDpiGTtJZu0gFc4tPjJPLL+PhOrfY7trDYrcOE9R8UM3+VNtgM1Nvj12+Y5R6ieEyHQ==")
        'Dim from = Eth.GetWalletAddress(pK)
        'Dim result = Await GlobalStaffingCrypto.Eth.SendAsync(from, pK, "0xD62897AbcBC39d0d90c8CD400396365D67166004",
        '                                      New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18},
        '                                      amount * CDec(Math.Pow(10, 18)), "fastest", 3, nonce).ConfigureAwait(False)
        'result.ToString()

        'USDC REFUND
        'Dim amount As Decimal = 2
        'Dim nonce As Numerics.BigInteger = 160
        'Dim pK = GlobalStaffingService.Service1.GetVaultString("IW40EajDh/Uf03LGpvNVBNAPp+jTvUNGE+36wUqHsT9hHnt4ncobUMjX6AWdPjQPe60ovGQt4izpc+N6HDv2Yd4ewgGBA9LHA2CIxOPKedghaoyITUC+euayTZdQLb57PcC0aCESkasckBLbCdRuwhMC/EqDbk/YE1K3kQVyki6ZxeJDjrdbz04sSsWcjD27")
        'Dim from = Eth.GetWalletAddress(pK)
        'Dim result = Await GlobalStaffingCrypto.Eth.SendAsync(from, pK, "0xDdE504d0d6111c445199aA25e044691cfB6a720e",
        '                                      New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48", .Decimals = 6},
        '                                      amount * cdec(Math.Pow(10, 6)), "fastest", 3, nonce).ConfigureAwait(False)
        'result.ToString()

        '**** end replace transaction


        'Dim api As New CoinLoanApi.ApiClient("25ccadf387c0a0f47af56905f271b262", "623f37e4827f79ccece6abd9acf6915315041f048c664387197ac4b1ad111cda", "coinloan", "fH33avstOkRzhp8Qc8")
        'Dim Res = Await api.GetAccountList().ConfigureAwait(False)
        'Dim result = Await api.DepositAddress("usdc").ConfigureAwait(False)
        ''Dim res = Await api.PaymentWithdrawal(result, 20000, "usdc").ConfigureAwait(False)
        'Try
        '    Dim result2 = Await api.GetTransaction("O4W1MEYMC7W4").ConfigureAwait(False)
        '    result2.ToString()
        'Catch ex As Exception
        '    Res.ToString()
        'End Try
        'Try
        '    Dim result3 = Await api.PaymentList().ConfigureAwait(False)
        '    result3.ToString()
        'Catch ex As Exception
        '    Res.ToString()
        'End Try

        'Dim result1 = Await api.Balances().ConfigureAwait(False)
        'result.ToString()
        'Dim Result = Await Crypto.GetExchangeStatusAsync(2086)
        'Dim coin As New CryptoCoin() With {.CoinCode = "eth"}
        'Dim rec = Await Crypto.GetTransactionDetailsAsync("0x0b492eceb398df33b12261081f8c7b9c0968fa262d1dd169f2afc7200f308b8b", coin)
        'rec.ToString()
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.InterestWalletHandler), 1)
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.DailyProxyHandler))

        GlobalStaffing.WalletPoolMgr.Load()
        Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.ReserveHandler))
        Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.GasPriceHandler))
        Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.PendingTransactionHandler), 8)


        'GlobalStaffingService.ReplenishmentHandler.ReplenishGasIfNeeded(GlobalStaffingService.PendingTransactionHandler.IntermediateReplenishment, "0x5967E6e9Bde7304a8D0520FbEE0e03Dc1A8d19E3", "USD", 0, "ETH", "").GetAwaiter.GetResult()

        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.IncomingTransactionHandler))

        'Dim c As New GlobalStaffingCrypto.ExchangeService.TokensExchangeServiceClient
        'Dim req As New GlobalStaffingCrypto.ExchangeService.GetBalancesRequest With {
        '    .Exchange = GlobalStaffingCrypto.ExchangeService.Exchange.SendWyre,
        '    .ExchangeApi = New GlobalStaffingCrypto.ExchangeService.ExchangeApi With {
        '        .ApiKey = "AK-47ZMFEXA-XGARH4HP-VVA6ALQE-XQ79WBHQ",
        '        .ApiSecret = GlobalStaffingService.Service1.GetVaultString("tR0k8e9PemO0He6jMyJEq6Pv/sqSvBcVDvRGYJ7mgKYWzfjZM71IbrDVyKFx0BH3zEF3IuV00cGydpnzduM9g4sHYkbQLAEG7/15BQOMRiUEK7ZYtcX/EHWLO5PlBSccgTZ2B9CTLZrTa71Hro09FvVpBaL3o0jZJhqwbKdpn8nmamCfAhcNIMnXl5kT4Gv07Cn1El2NUsca/8X/Mm+4yg==")
        '    },
        '    .Proxy = If(String.IsNullOrEmpty("zproxy.lum-superproxy.io:22225:lum-customer-shoppincartsd-zone-gsproxies-country-us-state-ut-city-ogden-session-u5552h:qehmk8tl1sj6"), Nothing, New GlobalStaffingCrypto.ExchangeService.ProxyAccount With {.RawData = "zproxy.lum-superproxy.io:22225:lum-customer-shoppincartsd-zone-gsproxies-country-us-state-ut-city-ogden-session-u5552h:qehmk8tl1sj6"})
        '}

        'Dim B = Await c.GetBalancesAsync(req).ConfigureAwait(False)
        'Try
        '    Dim client As New CoinLoanApi.ApiClient("25ccadf387c0a0f47af56905f271b262", "623f37e4827f79ccece6abd9acf6915315041f048c664387197ac4b1ad111cda", "coinloan", "fH33avstOkRzhp8Qc8")
        '    'client.credential = New Net.NetworkCredential("coinloan", "fH33avstOkRzhp8Qc8")

        '    Dim list = Await client.GetAccountList().ConfigureAwait(False)
        '    list.ToString()
        '    'Dim res = Await client.CreateAccount("123", "usdc").ConfigureAwait(False)
        '    'res.ToString()
        '    '    list = Await client.GetAccountList().ConfigureAwait(False)
        '    '    list.ToString()
        'Catch ex As Exception
        '    ex.ToString()
        'End Try
        'Dim b As New Bitcoin
        'Dim coin As New CryptoCoin With {.CoinCode = "btc", .Decimals = 8}
        'Dim bal = Await b.GetBalanceAsync("3JJudKmDCsjQ8yDmXhDzbPYXkdWFBEppn6", coin).ConfigureAwait(False)
        'bal.ToString()

        Dim d = Await Eth.GetTransactionDetailsAsync("0x75e69b03d135984a836560ae5615e66ffaf0485498231b8cb546f3cb771eb38f", New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18}).ConfigureAwait(False)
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

        ' Please always comment out this code to prevent unwanted refund on accidental button pressing


        'Dim keyID = "b9r60nnXUk81iKqEjjHu22ZTI6Je6hmIDf+sU6DopHAqr8W+ZPnCA9pRGngFnLr9DpPr+BR4UCBLc6dDa3ecxYrnoVKzFN0T+2aFj5E1ND/vqjPrJuq+1GhF8YPpsGJanWbCm94Fhbp5RYpvDAV9J3j0BgN6KH+9dZkh7WgOZSk="
        'Dim toAddress = "0xc36B4EF92522601217F30794583484EF1eDDB06D"
        'Dim amount = 1000
        'Dim coinAmount As Decimal = amount * CDec(Math.Pow(10, 6))
        'Dim pK = Common.GetVaultString(keyID)
        'Dim from = Eth.GetWalletAddress(pK)
        'Dim result = Await GlobalStaffingCrypto.Crypto.SendAsync(from, pK, toAddress,
        '                                      New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48", .Decimals = 6},' New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18},
        '                                      coinAmount, "average").ConfigureAwait(False)
        ''Dim result = Await GlobalStaffingCrypto.Crypto.SendAsync(from, pK, toAddress,
        ''                                      New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18},
        ''                                      coinAmount, "average").ConfigureAwait(False)
        'Result.ToString()
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        Dim wallet = GlobalStaffingCrypto.Crypto.CreateWallet("usdc")
        txtWallet.Text = wallet.address
        txtPrivateKey.Text = wallet.privateKey
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        Dim CN As New SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim ds As DataSet = GlobalStaffing.DB.ExecuteDS(CN, "spGetInvoiceToSync", New SqlParameter() {New SqlParameter("@customerID", 2)})
        If ds.Tables(0).Rows.Count = 0 Then
            Return
        End If

        ds.Tables(0).TableName = "Order"
        ds.Tables(1).TableName = "Item"
        ds.Tables(2).TableName = "Profile"
        ds.Tables(3).TableName = "Address"
        ds.Tables(4).TableName = "Customer"

        ds.Relations.Add(New DataRelation("Items", ds.Tables("Order").Columns("id"), ds.Tables("Item").Columns("invoiceID")))
        ds.Relations.Add(New DataRelation("Profiles", ds.Tables("Profile").Columns("id"), ds.Tables("Order").Columns("profileID")))
        ds.Relations.Add(New DataRelation("Addresses", ds.Tables("Address").Columns("id"), ds.Tables("Profile").Columns("publicAddressID")))
        ds.Relations.Add(New DataRelation("Customers", ds.Tables("Customer").Columns("id"), ds.Tables("Order").Columns("customerID")))

        Dim R As DataRow = ds.Tables("Order")(0)

        Dim X As New GlobalStaffing.Invoice
        X.Items = New List(Of GlobalStaffing.InvoiceItem)
        X.Items.Add(New GlobalStaffing.InvoiceItem With {.Item = "test item", .Description = "some desc", .Price = "10", .Qty = 1})
        Dim filename As String = X.RenderPDF(R, "D:\Projects\GlobalStaffing\GlobalStaffing", True)
    End Sub

    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        Dim keyID As String = InputBox("Key ID")
        Dim pK = GlobalStaffing.Common.GetVaultString(keyID)
        txtSecretKeyID.Text = pK
    End Sub

    Private Sub Button5_Click(sender As Object, e As EventArgs) Handles Button5.Click
        Dim key As String = InputBox("Key")
        Dim id = GlobalStaffing.Common.SaveVaultString(key)
        txtSecretKeyID.Text = id.EncodedKey
    End Sub
End Class
