Imports System.Data.SqlClient
Imports System.Threading
Imports GlobalStaffingCrypto
Imports GlobalStaffing
Imports Nethereum.Hex.HexConvertors.Extensions
Imports System.Security.Cryptography
Imports System.Net
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq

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


        'Dim btcCoin As New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = "BTC", .Decimals = 8}
        'Dim det = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync("5b975b7bc4256597520acdb0abd64a913b34b62afa0982455fbcb579124c58da", btcCoin).ConfigureAwait(False)
        'det.ToString()

        'Dim wallet = Eth.CreateWallet()
        'Dim adr = wallet.address.ToString()
        'Dim pk = wallet.privateKey.ToString()
        ''0x6fde697f981e391715d636db1c1f4e23080cfbde4f626afc38c7342877475384
        ''0x1b67Aa79E69D63723be53475bB3B366d84A5ad54
        'Dim adr2 = Eth.GetWalletAddress(pk)
        'pk.ToString()


        'Dim key = Await Common.SaveVaultStringAsync("TestTestTest 1234567").ConfigureAwait(False)
        'Dim pk = Await Common.GetVaultStringAsync("d7a/J8/RUQdEyKbsewGNuqkQuW6R9IA3PvnjVejf+pgZkfH+ERT+U7StG3DOXamLRh3ru58cR4kGUmyIeMtFt/SNAtgTnqTPfv3GkWhyQbSQW11xufBp77bQj8ZOtFNG3dmXiQK5FvcU0FuLL2yZ6Fuzzts32r1pmfA/Dc5s3hecTLLm++zUIlrY/xCwrwve").ConfigureAwait(False)

        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.ArchiveAppHandler), 1)

        'Dim chkSumAddress = Nethereum.Util.AddressUtil.Current.ConvertToChecksumAddress("0xE458D9FfEb2B57718cB7526B3585441535Be5241")
        'Dim wc As New WebClient
        'Dim ContractAddress As String = Nethereum.Util.AddressUtil.Current.ConvertToChecksumAddress("0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48")

        'Dim url As String = "http://144.168.49.233:3000/api/ETH/mainnet/address/" + chkSumAddress + "/transactions?type=erc20&normContractAddress=" + ContractAddress + "&fromBlock=8000000"
        'Dim result1 = Await wc.DownloadStringTaskAsync(url).ConfigureAwait(False)
        'url = "http://144.168.49.233:3000/api/ETH/mainnet/address/" + chkSumAddress + "/transactions?type=eth&fromBlock=8000000"
        'Dim result2 = Await wc.DownloadStringTaskAsync(url).ConfigureAwait(False)
        'Dim ser As New JsonSerializer

        'Dim result = JToken.Parse(result1).ToObject(Of IEnumerable(Of TransactionX))()
        'result.ToString()
        'Dim ff = Await Eth.GetTransactionDetailsAsync("0xbec0d34e5d4a4640aecea87cfe6091d270a5d5646e2641f511e1bedf52878b61", New CryptoCoin() With {.CoinCode = "USDC", .ContractAddress = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48", .Decimals = 6})
        'Dim re = Await Eth.GetTransactionDetailsAsync("0x38d5cf7c7b6eb01680e98a69024c650f7efe300e13891dd5af5d50816868f113", New CryptoCoin() With {.CoinCode = "USDC", .ContractAddress = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48", .Decimals = 6})
        'result2.ToString()
        'Dim blk = Await Eth.LoadBlock(9920001).ConfigureAwait(False)
        ''Dim re = Await Eth.GetTransactionDetailsAsync("0x945a0ebd477e302c241483641e0ed3cef0b5cf7d5b3591c7fc72f6dd06b488e1", New CryptoCoin() With {.CoinCode = "Unknown", .ContractAddress = "0x5acc84a3e955bdd76467d3348077d003f00ffb97", .Decimals = 6})
        'Dim re = Await Eth.GetTransactionDetailsAsync("0xe2baa6f3f038c11b1affed934cba23eac1e8952dcf6d0cefd6d50949b0143731", New CryptoCoin() With {.CoinCode = "Unknown", .ContractAddress = "0x5acc84a3e955bdd76467d3348077d003f00ffb97", .Decimals = 6})

        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.EthIncomingHandler)).ConfigureAwait(False)

        'Dim coin = New CryptoCoin() With {.CoinCode = "USDC", .ContractAddress = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48", .Decimals = 6}
        'Dim data = "+Pq7MZ4QTx7yiq1VKnBA9LEoJUaNKWYOTKs5U51ibxyxf82X2b1nMMVxOwWMnI1bQk0Ir9wxqmkvONXHiqp/SHgbc7Aq3tvh0HEvtEhLHMc="

        'Dim crpt As Rijndael = Rijndael.Create()
        'Dim ms As New IO.MemoryStream(Convert.FromBase64String(data))
        'Dim cs As New CryptoStream(ms, crpt.CreateDecryptor(New Byte() {237, 8, 153, 96, 96, 62, 209, 35, 85, 206, 174, 189, 253, 221, 53, 180, 99, 76, 229, 154, 155, 58, 213, 104, 236, 69, 81, 77, 94, 156, 157, 68}, New Byte() {139, 228, 17, 144, 110, 85, 202, 138, 8, 212, 217, 176, 144, 121, 152, 49}), CryptoStreamMode.Read)
        'Dim ms2 As New IO.MemoryStream()
        'cs.CopyTo(ms2)
        'cs.Flush()
        'cs.Clear()
        'ms2.Seek(0, IO.SeekOrigin.Begin)
        'Dim ret As Byte() = New Byte(ms2.Length - 1) {}
        'ms2.Read(ret, 0, ms2.Length)
        'cs.Clear()
        'Dim key = Common.SaveVaultString("This is a test")
        'Dim test = Common.GetVaultString(key.EncodedKey)

        'Dim pK As String = Common.GetVaultString("RILTQBT3k5j2oqwcr4VK19/JZcslvTYiOZjBz003ES4GhJreZNiXVAx2E+FedPv7ScLWDEZNiQGc7mzbHv8bM/4XlRgn9ScmXIC/Tu/KwKRmrDwVMJ5DTjEKp0trAjaKsWepzjkeASLaLtriiAiQVA==")
        'Dim addr = Eth.GetWalletAddress(pK)
        'addr.ToString()

        'Dim details = Await Eth.GetTransactionDetailsAsync("0xba40b3a2991c87f89bc01ac43952a77b9be0b880db3e90c47b405c37981f12a3", coin).ConfigureAwait(False)

        'Dim result = "0xa9059cbb000000000000000000000000ad9952058e1596517803be5817e508e40237f8ef0000000000000000000000000000000000000000000000000000000001a10e9f".HexToByteArray().Skip(36).ToArray.ToHex(False).HexToBigInteger(False)

        'Await GlobalStaffingService.FloatingWalletHandler.RunAsync().ConfigureAwait(False)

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
        'Dim amount As Decimal = 0.01
        'Dim nonce As Numerics.BigInteger = 6
        'Dim pK = Await Common.GetVaultStringAsync("d7a/J8/RUQdEyKbsewGNuqkQuW6R9IA3PvnjVejf+pgZkfH+ERT+U7StG3DOXamLRh3ru58cR4kGUmyIeMtFt/SNAtgTnqTPfv3GkWhyQbSQW11xufBp77bQj8ZOtFNG3dmXiQK5FvcU0FuLL2yZ6Fuzzts32r1pmfA/Dc5s3hecTLLm++zUIlrY/xCwrwve").ConfigureAwait(False)
        'Dim from = Eth.GetWalletAddress(pK)
        'Dim result = Await GlobalStaffingCrypto.Eth.SendAsync(from, pK, from,
        '                                      New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48", .Decimals = 6},
        '                                      amount * Math.Pow(10, 6), "fastest", 3, nonce).ConfigureAwait(False)
        'result.ToString()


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


        Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.GasPriceHandler))
        GlobalStaffing.WalletPoolMgr.Load()
        Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.ReserveHandler))
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.InterestWalletHandler), 1)

        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.CommissionHandler))
        Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.BalanceTrackingHandler), 35)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.TempWalletHandler), 54)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.RefundWalletHandler), 61)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.ArchiveAppHandler), 60)
        Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.PendingTransactionHandler), 30)

        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.IntermediateBalanceHandler))
        Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.StorageWalletBalanceHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.DailyProxyHandler))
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

        'Dim d = Await Eth.GetTransactionDetailsAsync("0x75e69b03d135984a836560ae5615e66ffaf0485498231b8cb546f3cb771eb38f", New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18}).ConfigureAwait(False)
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

        Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.GasPriceHandler))

        Dim keyID = "xIA0xqPjttFkSzxEIBJKe0mgylH3anrDifckFuPetKluZygV43PoiWdMfDPHDMxY2qKmby1i+1jFHUrrnVEbDQjgoL+5CLxtL0NoJXV6SY/9j4Sv/d9fn6SgXb0dQGOy+VyjqNkbl6v28PbrUNb7umzSBICRH89RrfPHInVQrhfM5Ag0GYEyiQyD0Mvcj+G5StLBs4HN7XqHa8hUGASUVQ=="
        Dim toAddress = "0xc833b2f063BF3AD695acE5831f8977e78C01b923"
        Dim amount = 375D
        Dim coinAmount As Decimal = amount * CDec(Math.Pow(10, 6))
        Dim pK = Await Common.GetVaultStringAsync(keyID).ConfigureAwait(False)
        'Dim pK = "0x5aa064115f7a57f84aafa642b4e13df0cda7cc1971c46fae55f453e19227e883"
        Dim from = Eth.GetWalletAddress(pK)
        Dim result = Nothing
        'result = Await GlobalStaffingCrypto.Crypto.SendAsync(from, pK, toAddress,
        '                                      New CryptoCoin With {.CoinCode = "USDT", .ContractAddress = "0xdac17f958d2ee523a2206206994597c13d831ec7", .Decimals = 6},' New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18},
        '                                      coinAmount, "average").ConfigureAwait(False)
        'result = Await GlobalStaffingCrypto.Crypto.SendAsync(from, pK, toAddress,
        '                                      New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48", .Decimals = 6},' New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18},
        '                                      coinAmount, "fast").ConfigureAwait(False)
        'result = Await GlobalStaffingCrypto.Crypto.SendAsync(from, pK, toAddress,
        '                                      New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18},
        '                                      coinAmount, "fast").ConfigureAwait(False)
        result.ToString()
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
        Dim pK = GlobalStaffing.Common.GetVaultStringAsync(keyID).GetAwaiter().GetResult()
        txtSecretKeyID.Text = pK
    End Sub

    Private Sub Button5_Click(sender As Object, e As EventArgs) Handles Button5.Click
        Dim key As String = InputBox("Key")
        Dim id = GlobalStaffing.Common.SaveVaultStringAsync(key).GetAwaiter().GetResult()
        txtSecretKeyID.Text = id.EncodedKey
    End Sub

    Private Sub Button4_Click(sender As Object, e As EventArgs) Handles Button4.Click
        Dim url As String = "https://www.ipqualityscore.com/api/json/ip/dsLXoz19ndhZUtu5LXX2L3K1gt6zoU8h/151.205.188.123?" &
                    "strictness=0" &
                    "&allow_public_access_points=false" &
                    "&fast=true" &
                    "&lighter_penalties=false" &
                    "&mobile=false" &
                    "&user_agent=Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/83.0.4103.97 Safari/537.36" &
                    "&user_language=en-US,en;q=0.9"
        Dim json As String
        Using wc As New WebClient
            json = wc.DownloadString(url)
        End Using

        Dim ser = New System.Web.Script.Serialization.JavaScriptSerializer
        Dim obj = ser.DeserializeObject(json)
        If TypeOf obj Is Dictionary(Of String, Object) Then
            Dim d = CType(obj, Dictionary(Of String, Object))

            Debug.Print(d("connection_type"))
            Debug.Print(d("proxy"))
            Debug.Print(d("vpn"))
            Debug.Print(d("tor"))
            Debug.Print(d("active_vpn"))
            Debug.Print(d("active_tor"))
            Debug.Print(d("recent_abuse"))
            Debug.Print(d("bot_status"))
            Debug.Print(d("abuse_velocity"))
            Debug.Print(d("fraud_score"))
        End If

        Debug.Print(json)
    End Sub

    Private Sub Button6_Click(sender As Object, e As EventArgs) Handles Button6.Click
        Using client = New Http.HttpClient
            Dim req As New List(Of KeyValuePair(Of String, String))
            req.Add(New KeyValuePair(Of String, String)("user-id", "dss021"))
            req.Add(New KeyValuePair(Of String, String)("api-key", "r7yxuw1DGbVc827PZLdiUBiYhYebdSlCpoGs6vftGw4OuzrN"))
            req.Add(New KeyValuePair(Of String, String)("email", "xishnik19@yahoo.com"))

            Dim content = New Http.FormUrlEncodedContent(req)
            Dim res = client.PostAsync("https://neutrinoapi.net/email-verify", content).GetAwaiter.GetResult 'email-validate
            Dim response = res.Content.ReadAsStringAsync.GetAwaiter.GetResult

            Dim ser = New System.Web.Script.Serialization.JavaScriptSerializer
            Dim obj = ser.DeserializeObject(response)
            If TypeOf obj Is Dictionary(Of String, Object) Then
                Dim d = CType(obj, Dictionary(Of String, Object))

                Debug.Print(d("valid"))
                Debug.Print(d("syntax-error"))
                Debug.Print(d("domain-error"))
                Debug.Print(d("is-freemail"))
                Debug.Print(d("is-disposable"))
                Debug.Print(d("is-personal"))

                Debug.Print(d("is-deferred"))
                Debug.Print(d("verified"))
                Debug.Print(d("is-catch-all"))
            End If

        End Using

        'https://lookups.twilio.com/v1/PhoneNumbers/+15108675310?Type=carrier' \
        '-u AC26431c44c6c02bace82a6967727fc9f6:your_auth_token

    End Sub

    Private Sub Button7_Click(sender As Object, e As EventArgs) Handles Button7.Click
        Dim SignerName = "Nick"
        Dim SignerEmail = "xishnik19@yahoo.com"
        Dim apiKey = "pv_0c8409230ab3487ba22408a42d5d4444"

        Dim usd As Decimal = 10.34
        Dim CoinAmount As Decimal = 0.0103
        Dim dtUA = "1/7/2020"
        Dim dtUS = "7/1/2020"
        Dim counter = 15


        Dim client = New RightSignatureApi.ApiClient(Convert.ToBase64String(System.Text.Encoding.Default.GetBytes(apiKey)))

        Dim r3 = client.GetReusableTemplates().GetAwaiter.GetResult
        Dim tempTemplate = r3.ReusableTemplates.Where(Function(x) x.Name = "Act of crypto acceptance Poly").First()
        Dim r4 = client.GetReusableTemplate(tempTemplate.Id).GetAwaiter.GetResult
        Dim Template = r4.ReusableTemplate

        Dim doc = New RightSignatureApi.Model.SendDocumentRequest With {
                .Name = "Coin Acceptance",
                .ExpiresIn = 3,
                .Message = "Signature required",
                .CallbackUrl = "https://3f344c766650.ngrok.io/api/RightSignature/ProcessNotification" '"https://portal.globalstaffing.io/rightSignature.aspx" '"http://ca01dc9fad09.ngrok.io/api/Rightsignature/ProcessNotification"
        }

        Dim docBuilder = New RightSignatureApi.SendDocumentBuilder(doc, Template)
        docBuilder.AddRole("Signer", SignerName, SignerEmail)


        docBuilder.AddFieldByName("usd", usd)
        docBuilder.AddFieldByName("usdc", CoinAmount)
        docBuilder.AddFieldByName("number", counter)
        docBuilder.AddFieldByName("dt1", dtUA)
        docBuilder.AddFieldByName("dt2", dtUS)


        Try
            Dim r5 = client.SendDocument(Template.Id, docBuilder.Build()).GetAwaiter.GetResult
            Dim id = r5.Document.Id

            Dim retD = client.GetDocument(id).GetAwaiter.GetResult
            Debug.Print(r5.ToString)
        Catch ex As Exception
            Debug.Print(ex.ToString)
        End Try

    End Sub

    Private Sub Button8_Click(sender As Object, e As EventArgs) Handles Button8.Click
        Dim email As String = "r0cket.null@gmail.com"
        Dim api As String = "23043d3a42e51f17d315ff2faf75f98e6f8d6"

        Dim ser As Web.Script.Serialization.JavaScriptSerializer = New Web.Script.Serialization.JavaScriptSerializer()
        Dim wc As New Net.WebClient
        wc.Headers(Net.HttpRequestHeader.ContentType) = "application/json"
        wc.Headers.Add("X-Auth-Key", api)
        wc.Headers.Add("X-Auth-Email", email)
        wc.Headers.Add(Net.HttpRequestHeader.UserAgent, "BBA")

        Dim wresult As String = wc.DownloadString("https://api.cloudflare.com/client/v4/accounts")
        Dim o As Object = ser.DeserializeObject(wresult)
        Dim accountID As String
        If TypeOf o Is Generic.Dictionary(Of String, Object) Then
            If CType(o, Generic.Dictionary(Of String, Object))("success") = "true" Then
                Dim result As Object() = CType(o, Generic.Dictionary(Of String, Object))("result")
                If Result.Count > 0 Then
                    accountID = result(0)("id")

                    wresult = wc.DownloadString("https://api.cloudflare.com/client/v4/accounts/" & accountID & "/firewall/access_rules/rules")

                    Dim params As New Dictionary(Of String, Object)
                    Dim target As New Dictionary(Of String, Object)
                    target.Add("target", "ip")
                    target.Add("value", "151.205.188.123")

                    params.Add("mode", "challenge")
                    params.Add("configuration", target)
                    params.Add("notes", "system login block")
                    Dim json As String = (New Web.Script.Serialization.JavaScriptSerializer).Serialize(params)

                    Try
                        wc = New Net.WebClient
                        wc.Headers(Net.HttpRequestHeader.ContentType) = "application/json"
                        wc.Headers.Add("X-Auth-Key", api)
                        wc.Headers.Add("X-Auth-Email", email)
                        wc.Headers.Add(Net.HttpRequestHeader.UserAgent, "BBA")
                        wresult = wc.UploadString("https://api.cloudflare.com/client/v4/accounts/" & accountID & "/firewall/access_rules/rules", "POST", json)
                    Catch ex As WebException
                        Dim sr As New IO.StreamReader(ex.Response.GetResponseStream())
                        MsgBox(sr.ReadToEnd)
                    End Try
                    o = ser.DeserializeObject(wresult)
                Else
                    'Return False
                End If
            Else
                'return false
            End If
        Else
            'Return false
        End If

        wc = New Net.WebClient
        wc.Headers(Net.HttpRequestHeader.ContentType) = "application/json"
        wc.Headers.Add("X-Auth-Key", api)
        wc.Headers.Add("X-Auth-Email", email)
        wc.Headers.Add(Net.HttpRequestHeader.UserAgent, "BBA")
        wresult = wc.DownloadString("https://api.cloudflare.com/client/v4/accounts/" & accountID & "/firewall/access_rules/rules")
        Dim rules = CType(ser.DeserializeObject(wresult), Generic.Dictionary(Of String, Object))("result")

    End Sub
End Class
