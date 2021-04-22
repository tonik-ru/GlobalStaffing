Imports System.Data.SqlClient
Imports System.Threading
Imports GlobalStaffingCrypto
Imports GlobalStaffing
Imports Nethereum.Hex.HexConvertors.Extensions
Imports System.Security.Cryptography
Imports System.Net
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq
Imports Nethereum.Hex.HexTypes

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

    Private Async Function tstVault() As Task
        Try

            Dim dm As New VaultClient.DataManager("Tester") With {
                .AccessKey = "p/g4oqlgFsD1gbE4TAIUYuC7fOI3733p4Bszsg0KpJeJt6+YavbzU1X3EJAPpXzuHxEQqwXm06M4E+hSAUzFOdcAILIJ7TQqQhYVuza5t6g=",
                .Password = "scepass753word~!~",
                .Username = "sce"
                }
            Dim key As New VaultClient.StorageKey("Cd7dy6FEhNc8KXtmUXq3sYfANEyrmBULVdsgQViLwRswdSIFUyM5rxUUTrrSGtmSMEGUF1ElRoSgA0vzBDT3e+mE4O3SAOw/5nAfvsi33moAo1/w7uMjWtrHgL6R4u8cM1RIU9E2rbukAWsCQYGXJw==")
            Dim data = Await dm.GetStringAsync(key).ConfigureAwait(False)
        Catch ex As Exception
            ex.ToString()
        End Try
    End Function

    Private Async Sub btnTest2_Click(sender As Object, e As EventArgs) Handles btnTest2.Click
        Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12
        System.Net.ServicePointManager.ServerCertificateValidationCallback = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors)
                                                                                 If certificate.Issuer = "CN=TokensExchange.Service" Then Return True
                                                                                 If sslPolicyErrors = Net.Security.SslPolicyErrors.None Then Return True
                                                                                 Return False
                                                                             End Function


        'Dim lb = Await Bitcoin.GetLastBlockAsync().ConfigureAwait(False)
        'lb.ToString()
        'Dim trans = Await GlobalStaffingCrypto.Crypto.GetAllTransactionsAsync({"31qofbwUFXxuwzS3KsgeUjxW6s7dzdcabK", "1MDUoxL1bGvMxhuoDYx6i11ePytECAk9QK"}, {New CryptoCoin With {.CoinCode = "BTC", .Decimals = 8, .ContractAddress = ""}}.ToList, #1/1/2020#.ToUniversalTime).ConfigureAwait(False)
        'Debug.Write(trans.ToString)
        'Await tstVault().ConfigureAwait(False)

        'Dim bbEth = New GlobalStaffingCrypto.bbEth()
        'Dim blk = Await bbEth.LoadBlock(33).ConfigureAwait(False)
        'Dim tx = Await bbEth.GetTransactionByHash("0x7558f22791ee717ef9761e7a1bd577e1d3c6fd8c87413873187dd2bfcb1f9b62").ConfigureAwait(False)
        'tx.ToString()

        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.GasPriceHandler))
        'Dim fee = Await Bitcoin.EstimateFeeAsync("L2BAU5pFL1u6n3nwzM8GfPPrK1BUenqkHas1N3uyvGvUG77XkLsf", "31qofbwUFXxuwzS3KsgeUjxW6s7dzdcabK", 0.1, "fast")
        'Dim gasPrice = GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fast")

        'Dim wyre = New WyreApi
        'Dim accountResponse As HttpWebResponse = wyre.Get("/v2/account")
        'Dim resp1 = GetResponseBody(accountResponse)

        'Dim json = IO.File.ReadAllText("C:\Projects\GlobalStaffing\SendWyreApi\json3.json")
        'Dim o1 = Newtonsoft.Json.JsonConvert.DeserializeObject(Of SendWyreApi.Models.WalletList)(json)
        'o1.ToString()

        'Dim task = Await GlobalStaffingCrypto.Crypto.MintCoin(2, New CryptoCoin With {.CoinCode = "BBUSDC", .ContractAddress = "0x80550395B8bD32D1B34dc1Bdf3429D28Fe8c645d", .Decimals = 6},
        '                                     "0x300A055E6a8e75893FE67de339fD4160e49696De", 200).ConfigureAwait(False)

        'Dim MintResult = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResult(task).ConfigureAwait(False)

        'While Not MintResult.IsFinished
        '    task.ToString()
        '    Thread.Sleep(500)
        '    MintResult = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResult(task).ConfigureAwait(False)
        'End While

        'If MintResult.IsSuccessful Then
        '    MsgBox("Minted")
        'Else
        '    MsgBox("Cancelled")
        'End If

        'Dim pk As String = Await Common.GetVaultStringAsync("idW0jgiZltBrGhPiOeaqmr5RZfuOQIfDpZbj6cjFmR8AUxX42/wsXR4edSOZRkmMqAU22JyHJXvjY9Uc+0+Sxq+jKq/KxnkTvb7hjApt50FnR+BypwQA12gpx+BnsWnqmQv75R5WL9cYk4rrmzCiVecSUlu/9JfzGv4iERt2x+vEvdB37sDI66IMXAAQvBKM").ConfigureAwait(False)
        'Dim api = New WyreApi.ApiClient("AK-UAGJFRRT-LGTRT4UM-T2DNRJ3U-3AZ6HHZ4", pk)
        'Dim resp = Await api.GetMasterAccount().ConfigureAwait(False)
        'resp.ToString()
        'Dim resp0 = Await api.GetSubAccounts().ConfigureAwait(False)
        'resp0.ToString()
        'Dim resp1 = Await api.GetWalletsRaw().ConfigureAwait(False)
        'resp1.ToString()
        'Dim resp3 = Await api.GetSubAccount("WA_44QEBAP7QZW").ConfigureAwait(False)
        'resp3.ToString()
        'Dim resp4 = Await api.GetExchangeRates().ConfigureAwait(False)
        'resp4.ToString()
        ''Dim resp5 = Await api.CreateTransfer("account:AC_XDR7MHLWWFW", 0D, "USDC", "wallet:WA_44QEBAP7QZW", 100D, "USDC", True, "TestDeposit001", False, False)
        ''resp5.ToString()
        'Dim resp6 = Await api.GetTransfer("TF_68EEMBEYR7C")
        'resp6.ToString()
        'Dim resp7 = Await api.GetTransfers("WA_JJXBJTBZV88").ConfigureAwait(False)
        'resp7.ToString()
        'Dim resp2 = Await api.CreateSavingsWallet("testUSDC", "", "test wallet for usdc").ConfigureAwait(False)
        'resp2.ToString()

        'Dim pk As String = Await Common.GetVaultStringAsync("oQwXDPqMz4qj6oNkBETXtZOFzhSDBSgaqDjp0f5OEnxm/GHK5E6Xb+RJwT8V6OOV3AJ07iXmOAXKqsTVn3de4Nm3UD8VF5znpO4jzVT1IvfVJViJ1zE2L/XWeO3Hpye/HO485Np+fSAAPxCjxe0MHCGyV6fHsFTrVpa/XUSpf7lkPyZUAw45CEzgdTB6jEEaxY7wOyLKdD6yL3Bg82ka+A==").ConfigureAwait(False)
        'Bitcoin.RecommendedFeeRate("special") = 55
        'Dim te = Await Bitcoin.PrepareSendAsync("15ZL4eZGrrYM6WtEEuj8kztTBy2R8eVs8m", pk, "1NRBsoH5iFku5B9Ku6xEYnQxBe5CAPygJu", New CryptoCoin() With {.CoinCode = "BTC", .Decimals = 8}, 0.00000001D, "special")

        'Dim pk As String = Await Common.GetVaultStringAsync("oQwXDPqMz4qj6oNkBETXtZOFzhSDBSgaqDjp0f5OEnxm/GHK5E6Xb+RJwT8V6OOV3AJ07iXmOAXKqsTVn3de4Nm3UD8VF5znpO4jzVT1IvfVJViJ1zE2L/XWeO3Hpye/HO485Np+fSAAPxCjxe0MHCGyV6fHsFTrVpa/XUSpf7lkPyZUAw45CEzgdTB6jEEaxY7wOyLKdD6yL3Bg82ka+A==").ConfigureAwait(False)
        'Bitcoin.RecommendedFeeRate("special") = 260
        'Dim te = Await Bitcoin.PrepareSendAsync("1NRBsoH5iFku5B9Ku6xEYnQxBe5CAPygJu", pk, "1CJDcm8MRfDvUoNbwqf3jiS4qVR8qRpwYt", New CryptoCoin() With {.CoinCode = "BTC", .Decimals = 8}, 131500000, "special").ConfigureAwait(False)
        'Dim te1 = Await Bitcoin.SendTransaction(te).ConfigureAwait(False)

        'Await Bitcoin.GetBalanceAsync("3E7iGSrHuEd7Vsk1YLqp6r9LWA8b22bXgr", New CryptoCoin With {.CoinCode = "BTC"}).ConfigureAwait(False)

        'Dim s1 = Await Common.SaveVaultStringAsync("52F5FA0A45A4FDF5AB45D0E26D70E97C517371002B6DDBED16D97A71CDBFC14E").ConfigureAwait(False)
        'Dim s2 = Await Common.SaveVaultStringAsync("48EF64896F3515BF844990F87933EECFFBBC1B4F63F7A407A00B159E300928CE").ConfigureAwait(False)
        'Dim s3 = Await Common.SaveVaultStringAsync("52F5FA0A45A4FDF5AB45D0E26D70E97C517371002B6DDBED16D97A71CDBFC14E").ConfigureAwait(False)
        's1.ToString()
        'Dim response = Await Bitcoin.GetFeeRates().ConfigureAwait(False)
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
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.GasPriceHandler))
        'Dim amount As Decimal = 0D
        'Dim nonce As New HexBigInteger(145)
        'Dim pK = Await Common.GetVaultStringAsync("en+zcor9W+aJzxJnE3o+ulHkFZJukHPvx4xOszRI/9sR9EcF4Cv1rUwPKeYRkXw+eSOoWQ3TmEaJY+RZqdWQA2KKOOmYRvgNgMP5P/H5QPB5pfNFxINW9mb84W41bkLUBebF+5fAa64JBAGzr+9WE4HLVZBQJe+jPtf5j0E7CtgFLA/YY7EnkFR2XtycgPj4").ConfigureAwait(False)
        'Dim coin = New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48", .Decimals = 6}
        ''Dim coin = New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18}

        ''Dim pK = "52F5FA0A45A4FDF5AB45D0E26D70E97C517371002B6DDBED16D97A71CDBFC14E"

        'Dim from = GlobalStaffingCrypto.Crypto.GetWalletAddress(pK, coin)
        'Dim te = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(from, pK, Nothing, from,
        '                                      coin,
        '                                      amount * Math.Pow(10, coin.Decimals), "fast", "", nonce).ConfigureAwait(False)
        'Dim result = Await GlobalStaffingCrypto.Crypto.SendTransaction(coin, pK, te).ConfigureAwait(False)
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


        Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.GasPriceHandler))
        GlobalStaffing.WalletPoolMgr.Load()
        Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.ReserveHandler))
        'Await GlobalStaffingService.FloatingWalletHandler.RunAsync()

        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.CommissionHandler))
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.InterestWalletHandler), 156)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.BalanceTrackingHandler), 22)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.ReplenishmentHandler), 33)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.TempWalletHandler), 55)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.RefundWalletHandler), 104)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.ArchiveAppHandler), 60)
        Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.PendingTransactionHandler), 9)
        Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.IncomingTransactionHandler), 23)

        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.IntermediateBalanceHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.StorageWalletBalanceHandler))
        Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.AdjustTransactionHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.DailyProxyHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.DailyAgreementHandler))
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.IncomingTransactionHandler), 8)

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
        Try

            Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.GasPriceHandler))

            Dim keyID = "Kzhqww7SWL8QHr/t3foGicpX1xqlK3iRDebd/vBY0hpC4VqYjDyS5DbI49FELipVWLNHN1KoaYBZ/wyhMWkTwTANjNP6lqc4ZbB/Ek8+tQPNjtzJ5jtOiJpkNbeH0jVk0iMtenk3Qez+Ucc5ufu8Fp046eC8rsRMHof9iH5LfSjcH/TpXku/GmEB1lXeh+si"
            ''Dim signerKeyID = "FUl4EuKP1vUu1B5ZSyj1foftSXKaJLIxd2d6H2KdiwGRlvKRWCmxfihfbdcBJ5kIbPqpLrL3qPX3EKtl8OTqCxnzk+rDjeXAJQJhsbE3QfX75RbbqD/mfzDIYsTRZCf4CMEQggO5R8e2q1OrKbSOML9BKbr1M/1hB38ss2IapjxO8gGAuQj8AcZTwwptIFIr"
            Dim toAddress = "0xCE32e61507Dfa4a44fe9Ac42A112450256B8e4e5"
            Dim amount = 0.117839056391418
            Dim coinAmount As Decimal = amount * CDec(Math.Pow(10, 18))
            Dim pK = Await Common.GetVaultStringAsync(keyID).ConfigureAwait(False)
            ''Dim sK = Await Common.GetVaultStringAsync(signerKeyID).ConfigureAwait(False)
            'Dim pK = ""
            Dim sK As String = Nothing
            Dim from = EthBase.GetWalletAddress(pK)
            ''Dim from = "0x8Da7E4397c10715e6DcbF702832Bfc615d2606D7"
            ''Dim result = Await GlobalStaffingCrypto.Crypto.SendAsync(from, pK, toAddress,
            ''                                      New CryptoCoin With {.CoinCode = "USDT", .ContractAddress = "0xdac17f958d2ee523a2206206994597c13d831ec7", .Decimals = 6},' New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18},
            ''                                      coinAmount, "average",nothing).ConfigureAwait(False)
            'Dim te = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(from, pK, sK, toAddress,
            '                                  New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48", .Decimals = 6},' New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18},
            '                                  coinAmount, "fast", Nothing, New HexBigInteger(New Numerics.BigInteger(49))).ConfigureAwait(False)
            Dim te = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(from, pK, sK, toAddress,
                                                  New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18},
                                                  coinAmount, "fast", Nothing).ConfigureAwait(False)
            Dim result = Await GlobalStaffingCrypto.Crypto.SendTransaction(New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18}, pK, te).ConfigureAwait(False)
            result.ToString()
        Catch ex As Exception
            ex.ToString()
        End Try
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

    Private Async Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        Dim keyID As String = InputBox("Key ID")
        Dim pK = Await GlobalStaffing.Common.GetVaultStringAsync(keyID) '.ConfigureAwait(False)
        txtSecretKeyID.Text = pK
    End Sub

    Private Async Sub Button5_Click(sender As Object, e As EventArgs) Handles Button5.Click
        Dim key As String = InputBox("Key")
        Dim id = Await GlobalStaffing.Common.SaveVaultStringAsync(key) '.ConfigureAwait(False)
        txtSecretKeyID.Text = id.EncodedKey
    End Sub

    Private Async Sub ButtonCreateApplicant_Click(sender As Object, e As EventArgs) Handles ButtonCreateApplicant.Click

        Try
            Dim appToken = "tst:EwEG5o0UU0KJCIbmxFpCv6vI.HQaZBEYCiPyybOYm0WDdyVW2CxLZpkD1"
            Dim appSecret = "M2czq7Z48FU5B5YYoWIt6u0GVXWMhUf2"

            Dim sumSubClient As SumSub.SumSubClient = New SumSub.SumSubClient(appToken, appSecret, sandboxEnv:=True)

            Dim applicant As SumSub.Models.CreateApplicantModel = New SumSub.Models.CreateApplicantModel()

            applicant.Email = "Bob@gmail.com"
            applicant.ExternalUserId = $"USER_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}" ' USER_1607957319
            applicant.Info = New SumSub.Models.Info() With {
                                .FirstName = "Bob",
                                .LastName = "Marley",
                                .Dob = "2000-09-25",
                                .Addresses = New List(Of SumSub.Models.Addresses)
                }


            applicant.Info.Addresses.Add(New SumSub.Models.Addresses() With {
                                                 .State = "NY",
                                                 .Country = "USA",
                                                 .FlatNumber = "56"
                                                 })

            applicant.Metadata = New List(Of SumSub.Models.Metadata)
            applicant.Metadata.Add(New SumSub.Models.Metadata With {.Key = "SomeMeta1", .Value = "SomeValue1"})
            applicant.Metadata.Add(New SumSub.Models.Metadata With {.Key = "SomeMeta2", .Value = "SomeValue2"})
            Dim result = sumSubClient.CreateApplicant(applicant)
            'Dim id = result.Id ' 5fd77b53824e5b0009661262
            Dim id = "5fd77b53824e5b0009661262"
            Dim token = Await sumSubClient.GetAccessTokenAsync(id)

            Dim getRequiredIdDocsResp = Await sumSubClient.GetRequiredIdDocsAsync(id)
            Dim changingRequiredDocumentSetLevel = Await sumSubClient.ChangingRequiredDocumentSetLevelAsync(id, "basic-kyc-level")

            Dim documentMetadata = New SumSub.Models.DocumentMetadata With {.IdDocType = SumSub.Enums.DocumentTypes.PASSPORT, .Country = "GBR", .FirstName = "Bob", .LastName = "Marley"}
            Dim imageData = "D:\1.jpg"

            Dim addingIdDocument = Await sumSubClient.AddingIdDocumentAsync(id, documentMetadata, imageData)

            Dim getApplicantData = Await sumSubClient.GetApplicantDataAsync(id)

            Dim externalUserId = "USER_1607957319"
            Dim getApplicantDataByUser = Await sumSubClient.GetApplicantDataByUserAsync(externalUserId)

            applicant.Info.FirstName = "Bobbiiee"
            Dim changingApplicantDataAsync = Await sumSubClient.ChangingApplicantDataAsync(applicant.Info, id, "lastName,dob")

            Dim requestingAnApplicantReCheck = Await sumSubClient.RequestingAnApplicantReCheckAsync(id, "strange")
            Dim requestingAnApplicantReCheckWithDifferentVerificationType = Await sumSubClient.RequestingAnApplicantReCheckWithDifferentVerificationTypeAsync(id, "123")
            'Dim gettingDocumentImages = Await sumSubClient.GettingDocumentImagesAsync()

            Dim addingAnApplicantToBlacklist = Await sumSubClient.AddingAnApplicantToBlacklistAsync(id, "strangeForBL")
            Dim resettingAnApplicant = Await sumSubClient.ResettingAnApplicantAsync(id)
            Dim changingTopLevelInfoAsync = Await sumSubClient.ChangingTopLevelInfoAsync(id, email:="booobie1@gmail.com")

            Dim applicantsForAdd = New List(Of SumSub.Models.CreateApplicantModel)
            applicantsForAdd.Add(applicant)
            Dim importApplicants = Await sumSubClient.ImportApplicantsAsync(applicantsForAdd)
            'status
            Dim status = sumSubClient.GetApplicantStatus(id)
        Catch ex As Exception
            Dim msg = ex.Message
        End Try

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

    Private Async Sub btnBtcRefund_Click(sender As Object, e As EventArgs) Handles btnBtcRefund.Click
        Dim pk = Await Common.GetVaultStringAsync("cx/PsVJI4d47yToKjvdZEnMQH8AcJwxhhcsstO5DZLTiERaM+F0WlPIlqlRK4vERNYwGoXaKa/tHXW0dCMLdR83u6/P4jqxEpx8XXwghmpYB/kZvoKac/ra+UBza/CSTEhYs8txtF9u+zT3Km1YFC+9itVEvlFqu46D7sYcdLL8=")

        Await Bitcoin.FeeAdjustTest(pk, "2355cc597ac8b2f5084b02980a7e7dec6e54bfa4309da5a770b68ceaeb00e5e1", 315).ConfigureAwait(False)
    End Sub

    Private Function GetResponseBody(response As HttpWebResponse)
        Return JObject.Parse(New IO.StreamReader(response.GetResponseStream()).ReadToEnd()).ToString(Formatting.Indented)
    End Function

    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load

    End Sub
End Class

