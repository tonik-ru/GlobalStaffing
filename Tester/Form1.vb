Imports System.Data.SqlClient
Imports System.Threading
Imports System.Threading.Tasks
Imports GlobalStaffingCrypto
Imports GlobalStaffing
Imports Nethereum.Hex.HexConvertors.Extensions
Imports System.Security.Cryptography
Imports System.Net
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq
Imports Nethereum.Hex.HexTypes
Imports GlobalStaffingService
Imports System.Configuration
Imports System.Net.Http
Imports System.Text
Imports System.Globalization
Imports VaultClient
Imports System.ComponentModel
Imports GlobalStaffing.Biz.Services
Imports FxResources.System
Imports GlobalStaffing.DbAccess
Imports System.CodeDom
Imports GlobalStaffingCrypto.Models
Imports GlobalStaffingCrypto.Core
Imports Org.BouncyCastle.Asn1
Imports Nethereum.Contracts.Standards.ERC1155.ContractDefinition
Imports GlobalStaffingCrypto.BlockchainAccess.Kaspa
Imports GlobalStaffingCrypto.BlockchainAccess.Bitcoin
Imports GlobalStaffingCrypto.BlockchainAccess.Ethereum
Imports System.Numerics

Public Class Form1
    Private mainThread As Thread
    Private service As GlobalStaffingService.Service1
    Private _allCoins As List(Of CryptoCoin)

    Private Async Sub btnTest_Click(sender As Object, e As EventArgs) Handles btnTest.Click
        Try
            'txtRate.Text = Await Global.GlobalStaffing.CoinRates.GetRateCoinMarketCapAsync(txtFrom.Text, txtTo.Text)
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

    Private Shared runLimit As New SemaphoreSlim(1, 1)

    Private Async Sub btnTest2_Click(sender As Object, e As EventArgs) Handles btnTest2.Click
        Dim ass = System.Reflection.Assembly.GetExecutingAssembly()
        ServicePointManager.DefaultConnectionLimit = 16
        Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12
        System.Net.ServicePointManager.ServerCertificateValidationCallback = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors)
                                                                                 If certificate.Issuer = "CN=TokensExchange.Service" Then Return True
                                                                                 If sslPolicyErrors = Net.Security.SslPolicyErrors.None Then Return True
                                                                                 Return False

                                                                             End Function
        Dim usdcCoin = New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xA0b86991c6218b36c1d19D4a2e9Eb0cE3606eB48", .Decimals = 6, .isBBNetwork = False, .Network = "ETH"}
        Dim usdtCoin = New CryptoCoin With {.CoinCode = "USDT", .ContractAddress = "0xdAC17F958D2ee523a2206206994597C13D831ec7", .Decimals = 6, .isBBNetwork = False, .Network = "ETH"}
        Dim btcCoin = New CryptoCoin With {.CoinCode = "BTC", .ContractAddress = "", .Decimals = 8, .isBBNetwork = False, .Network = "BTC"}
        Dim bbUsdcCoin = New CryptoCoin With {.CoinCode = "BBUSDC", .ContractAddress = "0x80550395B8bD32D1B34dc1Bdf3429D28Fe8c645d", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        Dim bbBtcCoin = New CryptoCoin With {.CoinCode = "BBBTC", .ContractAddress = "0x53ffddb1b319A90e14b791d18f4CFfFB3AAdCd39", .Decimals = 8, .isBBNetwork = True, .Network = "BB"}
        Dim usdcRopsten = New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0x4a78b6cd5723b4e1ce885d2041896cd6a95796e4", .Decimals = 6, .isBBNetwork = False, .Network = "ETH"}
        Dim trxCoin = New CryptoCoin With {.CoinCode = "TRX", .ContractAddress = "", .Decimals = 6, .isBBNetwork = False, .Network = "TRX"}
        Dim kasCoin = New CryptoCoin With {.CoinCode = "KAS", .ContractAddress = "", .Decimals = 8, .isBBNetwork = False, .Network = "KAS"}
        Dim kdaCoin = New CryptoCoin With {.CoinCode = "KDA", .ContractAddress = "", .Decimals = 12, .isBBNetwork = False, .Network = "KDA"}
        Dim ltcCoin = New CryptoCoin With {.CoinCode = "LTC", .ContractAddress = "", .Decimals = 8, .isBBNetwork = False, .Network = "LTC"}
        Dim belCoin = New CryptoCoin With {.CoinCode = "BEL", .ContractAddress = "", .Decimals = 8, .isBBNetwork = False, .Network = "BEL"}
        HandlerBase.CN = New SqlClient.SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)


        'Dim te = New TransferEvent() With {.TxID = "5fbfc09d0570ce2d1571dd73b20646ac90ddf9cbc560fea029694c468ee9f56b", .RawTx = "010000000243a02c70c993e28ec6df8aab74f0a1b36e97e2b6712567b14c436f9624df2d2e010000006a47304402204858b5937214cfaf4dcff09bb10ba0df550498c15c00ef1b390cd22bff2607c8022071c3641b0e4777ffc1550c77e7e0ae5bceecb1f30e92d1e736ddf03d98216109012102b9a66107f119b467cb166333d1a5c6b7291d653996856ed73c7fba5091c423fafdffffff585fad1daf5a70d544964001d7b4869145d687000b7d6782f3ffa4b19227fef5000000006a473044022027923b19cc6a8b3f82106141e12d940ed1ed5b184887d84f7438a28416befd830220452e71177fc2366ef30c4ae3c1ec61aaea46d5101ae08f4e1569aca66cb78472012102b9a66107f119b467cb166333d1a5c6b7291d653996856ed73c7fba5091c423fafdffffff0230f79600000000001976a91443cc2003352ae09bdbfa0ca1f59a4d4a21209ee088ace48a3000000000001976a9146937bf4cbbc600f8e210d226cd116a5e7651b1c388ac00000000"}
        'Dim pk = Await GlobalStaffing.Common.GetVaultStringAsync("/pWW2Swvsn83+TY7VjJF/gNd8TU+ZZuSgI8K5LyZ0dbM6HleqAofPt5QKVSucXB66po2RLUWcl4bypIcJjeDibMDlHCfmXsKLo/wkc+L84pivrk0TL0kEJj4r0WG0G1UWs9QXxH2+ao9kCDOp3gaK0MVga5or9ab7flnVoyA3bA=").ConfigureAwait(False)
        'Dim status = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(te, pk, btcCoin).ConfigureAwait(False)
        'status.ToString()

        'Dim pk = Await GlobalStaffing.Common.GetVaultStringAsync("POYMuIg3c4geLP5BDpCdYoYGhKIAt9Y8BQMdFd01P6fQUkjB+W3cD52fj+JhqdO4fUnQn54+wVFXOc2ST1OrlSLAaXN1yTYy8m75xnyvfiH20W7M/PrzKR0I29mxJ8BoScpP7nqEVosIzxEaOHAA1g==").ConfigureAwait(False)
        'Dim te = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync("Le2vtcbUKP9HdP1Gu65w3pv6Nnhn5j7FKW", pk, Nothing, "LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS", ltcCoin, 166480000, "fastest", Nothing).ConfigureAwait(False)

        'Dim t = GetType(IncomingTransactionHandler)
        'Dim hi = HandlerInfoFactory.CreateHandlerInfo(t)
        'hi.InstanceStarter = Function(x) HandlerBase.RunAsync(x)
        'hi.ReadyToRun = Function(x) HandlerBase.ReadyToRun(x)
        'Await Task.Run(Function() hi.InstanceStarter(hi)).ConfigureAwait(False)
        'Dim h = New IncomingHandler()
        'Dim binfo = New IncomingHandler.BlockchainInfo With {.Network = "KDA", .VariantID = 0}
        'Dim coins = {kdaCoin}.ToList
        'Dim nBlock = 4836838
        'Await h.GetAddressList().ConfigureAwait(False)
        'Await h.LookupNewTransactions(binfo, coins, nBlock).ConfigureAwait(False)
        'Dim acc = New GlobalStaffingCrypto.BlockchainAccess.Kaspa.KaspaAccessor("http://66.216.18.210:16110", "https://api.kaspa.org/", "66.216.18.211:8182")
        'Dim bal = Await acc.GetBalanceAsync(Nothing, kasCoin).ConfigureAwait(False)
        'Dim startBlock As ULong = 75329071UL
        'Dim list As New List(Of TransferEvent)
        'Await acc.GetBlockTransactionsAsync({kasCoin}.ToList, startBlock, startBlock).ConfigureAwait(False)
        'Try
        '    For i As Integer = 0 To 600 Step 10
        '        Dim tasks(9) As Task(Of List(Of TransferEvent))
        '        For j As Integer = 0 To 9
        '            tasks(j) = acc.GetBlockTransactionsAsync({kasCoin}.ToList, startBlock, startBlock)
        '            startBlock += 1
        '        Next
        '        Dim res = Await Task.WhenAll(tasks).ConfigureAwait(False)
        '        res.ToList.ForEach(Sub(x) list.AddRange(x))
        '    Next
        '    list.ToString()
        'Catch ex As Exception
        '    ex.ToString()
        'End Try

        'Dim t = Await Bitcoin.GetTransactionDetailsAsync("6d605e6509c360dcb5f66606bd8f1a12ffb2f3817768c87d233aaaebb4fb4c48", btcCoin).ConfigureAwait(False)
        't.ToString()
        'Dim r1 = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResult(8419).ConfigureAwait(False)
        'Dim r2 = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResult(8421).ConfigureAwait(False)
        'r1.ToString()
        'r2.ToString()

        'Dim testText = "This is test text to encode and store it forever in Vault. The we can get it's IDs and check they are stored without deactivation date."
        'Dim sk = Await Common.SaveVaultStringAsync(testText).ConfigureAwait(False)

        'Dim restoredText = Await Common.GetVaultStringAsync("EuiZc8sA5JBcrV6DGTGB/6/gIm5ohP3vReukRe+/qUdu3ke2iLpocdD0k12zBdOqt0pnS2DvYkiiE5RPCh/i40UutgyfQMmZ3za8c2pHNceiKBLKaKfVs4Ayk6c0Ce84kE8lIQuTvQL9XLCKS45N9P0LtPCpKm0WmX4pfeTTYNvN0oKem/iN0W1E2vKlQrR6lvGqSUNt/cYG1UFSiM/02A==").ConfigureAwait(False)
        'restoredText.ToString()
        'Await GlobalStaffingCrypto.EthBase.Research().ConfigureAwait(False)
        'Await GlobalStaffingCrypto.Crypto.Eth.GetGasPrices1559().ConfigureAwait(False)
        'Await GlobalStaffingCrypto.EthBase.TestNew().ConfigureAwait(False)
        'Dim teList = Await GlobalStaffingCrypto.Crypto.GetBlockTransactionsAsync({usdcCoin}.ToList, 16495954, 16495954).ConfigureAwait(False)
        'teList.ToString()
        'Await EthBase.TestNew().ConfigureAwait(False)
        'Dim pkKeyId = "/pWW2Swvsn83+TY7VjJF/gNd8TU+ZZuSgI8K5LyZ0dbM6HleqAofPt5QKVSucXB66po2RLUWcl4bypIcJjeDibMDlHCfmXsKLo/wkc+L84pivrk0TL0kEJj4r0WG0G1UWs9QXxH2+ao9kCDOp3gaK0MVga5or9ab7flnVoyA3bA="
        'Dim pkBtc = Await Common.GetVaultStringAsync(pkKeyId).ConfigureAwait(False)
        'Dim addr = GlobalStaffingCrypto.Crypto.GetWalletAddress(pkBtc, btcCoin)
        'Dim tr1 = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(addr, pkBtc, Nothing, "1TpVtFXcsvQ9F2Lxp6mWCLSCk3Ui9XyHg", btcCoin, 0.000001, Nothing, Nothing).ConfigureAwait(False)

        'Dim cl = New CoinChangeApi.ApiClient()
        'Dim resp = Await cl.GetClientWithdrawalAddressAsync("C60A368").ConfigureAwait(False)
        'resp.ToString()
        'Dim txl = Await cl.GetClientTransactionsAsync("C60A368").ConfigureAwait(False)
        'Dim mtx = txl.FirstOrDefault(Function(x) x.id = "WR7C9B7LX344CE")
        'mtx.ToString()
        'Dim am = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("BTC", "USD", 1).ConfigureAwait(False)
        'Try
        '    Dim endblock = Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(btcCoin).ConfigureAwait(False)
        '    Dim trList = Await GlobalStaffingCrypto.Crypto.GetAllTransactionsAsync({"14Ru2Pnd6VTPHXEUoKcF7iEJqAKXB4tiUB"}, New List(Of CryptoCoin)({btcCoin}), #1/1/2000#, 0, endblock).ConfigureAwait(False)
        '    '    Dim trans = Await GlobalStaffingCrypto.Crypto.GetNewTransactionsAsync("0x0F1F7858D296E54675B138e8613d210e0B03fa81", New List(Of CryptoCoin)({usdcCoin}), #1/1/2000#, 13812167).ConfigureAwait(False)
        '    trList.ToString()
        '    '    trans.ToString()
        'Catch ex As Exception
        '    ex.ToString()
        'End Try
        'Await Bitcoin.FindStartBlock(#2021-12-10 19:30#).ConfigureAwait(False)
        'Dim result = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(10260).ConfigureAwait(False)
        'result.ToString()
        'Dim det = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync("0x4acf2d4f23e6ca34d23933be7f87ce1514e34455be618f03e0f1522d0911ace5", usdcRopsten)
        'Await EthBase.TestNew().ConfigureAwait(False)
        'Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync("0x6b519f5bb39df71185367ef082450a3ad934fce8c2547ebeb84ffa566f9e9081", usdcCoin).ConfigureAwait(False)

        'Dim txList = Await GlobalStaffingCrypto.Crypto.GetAllTransactionsAsync({"0x4764edc03e8067f864e216cfa22c9abe4219b130"}, {usdcCoin}.ToList, #1/1/2021#, 12499540).ConfigureAwait(False)

        'Dim keyID = "RuvO3hEt0az/LDFhQsE9/aq0lario+sp6JCWYWQqk8IL6734hZCYeYZHRBHWt+fheM3o0FuQ094qAJFnrxxxFVUejyhCfInyKa4mEv6T4P9M1D8z9N/miKeaYe9GfQxY4PJc2qS0T/Hw13chUXxGJQZEzvWu99uXwR0rZSroBhI="
        'Dim key = Await Common.GetVaultStringAsync(keyID).ConfigureAwait(False)
        'Dim key = HandlerBase.bbWalletPrivateKey
        'Dim addr = GlobalStaffingCrypto.Crypto.GetWalletAddress(key, bbBtcCoin)
        'Dim bal = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(addr, usdcCoin).ConfigureAwait(False)
        'Dim te = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(addr, key, Nothing, "0xd72a375105Bb008a1469dA79EAd49D9553F2858f", bbBtcCoin, 3184857, Nothing, Nothing).ConfigureAwait(False)
        'Dim te2 = Await GlobalStaffingCrypto.Crypto.SendTransaction(bbBtcCoin, key, te).ConfigureAwait(False)
        'Dim status = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(te2, Nothing, bbBtcCoin).ConfigureAwait(False)
        'Dim bal = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync("0x29b952002737432D34C44a1630e5b45E37dccAC2", usdcCoin).ConfigureAwait(False)
        'Dim bal2 = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync("0x29b952002737432D34C44a1630e5b45E37dccAC2", bbUsdcCoin).ConfigureAwait(False)
        'If bal2 < bal Then
        'Dim ticket1 = Await GlobalStaffingCrypto.Crypto.MintCoin(bbBtcCoin, "0x29b952002737432D34C44a1630e5b45E37dccAC2", 0.04, False).ConfigureAwait(False)
        'Dim res1 = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResult(ticket1).ConfigureAwait(False)
        'res1.ToString()
        'Dim ticket = Await GlobalStaffingCrypto.Crypto.MintCoin(bbUsdcCoin, "0x29b952002737432D34C44a1630e5b45E37dccAC2", CDec(bal - bal2) / CDec(Math.Pow(10, usdcCoin.Decimals)), False).ConfigureAwait(False)
        'Dim res = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResult(ticket).ConfigureAwait(False)
        'res.ToString()
        'ElseIf bal2 > bal Then
        'Dim ticket2 = Await GlobalStaffingCrypto.Crypto.BurnCoin(bbUsdcCoin, "0x77532EcB53cBe6e0d0C4380DcdF03C4B3Dc5CfC6", 3000, False).ConfigureAwait(False)
        'Dim res2 = Await GlobalStaffingCrypto.Crypto.GetBurnTokensTaskResult(ticket2).ConfigureAwait(False)
        'res2.ToString()
        '    Dim ticket = Await GlobalStaffingCrypto.Crypto.BurnCoin(bbUsdcCoin, "0x29b952002737432D34C44a1630e5b45E37dccAC2", CDec(bal2 - bal) / CDec(Math.Pow(10, usdcCoin.Decimals)), False).ConfigureAwait(False)
        '    Dim res = Await GlobalStaffingCrypto.Crypto.GetBurnTokensTaskResult(ticket).ConfigureAwait(False)
        '    res.ToString()
        'End If

        'Dim lblock = Await Bitcoin.GetBitcoreLastBlockAsync().ConfigureAwait(False)
        'Try
        '    Dim list = Await Bitcoin.GetBitcoreBtcTransactions({"31qofbwUFXxuwzS3KsgeUjxW6s7dzdcabK", "1MDUoxL1bGvMxhuoDYx6i11ePytECAk9QK"}, {New CryptoCoin With {.CoinCode = "BTC", .Decimals = 8, .ContractAddress = ""}}.ToList, #1/1/2020#.ToUniversalTime, 676190, lblock).ConfigureAwait(False)
        '    list.ToString()
        'Catch ex As WebException
        '    Dim sr = New IO.StreamReader(ex.Response.GetResponseStream())
        '    Dim resp = sr.ReadToEnd()
        '    resp.ToString()

        'End Try
        'Dim wyre = New WyreApi
        'Dim accountResponse As HttpWebResponse = wyre.Get("/v2/account")
        'Dim resp1 = GetResponseBody(accountResponse)
        'Dim swkey = Await Common.GetVaultStringAsync("EoFkrn8A1Hx8geOX4nQp1Bpz7vC+GbVj0KKguAaEsw65ybUW8Hn6GWrYOQkXxJrNevDfTT+TEWOIhGRXal6V5lrh0ut/oYZZ1zcPo40/lAJq4YohU59ViNtGCQZTvvVzAvf+VZW0k+xBVEmjFvb6pvXP0lAxSjmgKgN1a59WUJU=").ConfigureAwait(False)
        'Dim api = New WyreApi.ApiClient("AK-H6UCRGY4-JFQM8CLZ-CADMY2GX-CBVQET7N", swkey)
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
        'Dim resp6 = Await api.GetTransfer("TF_3GZW6EC4BWH").ConfigureAwait(False)
        'resp6.ToString()
        'Dim resp7 = Await api.GetTransfers().ConfigureAwait(False)
        'resp7.ToString()
        'Dim resp2 = Await api.CreateSavingsWallet("testUSDC", "", "test wallet for usdc").ConfigureAwait(False)
        'resp2.ToString()

        ' Debug wallets Vault keys:
        ' -------------------------
        ' 0xD628 - JAZlJ7dQ47MQnCJlLnNZHkORGdn6x33lm0EU8Kg0CgX2W4lOMQoSbZxAOgbydWUSw0wKvrnbxerOdwuv/kI7T0CqoHnzI4EM+zd53ciepEDR9j6ePNLJcH7dWENHUdpJeNdLertJLx3ARQYT0pzh8+CB68JWyJ4DuZCF6YxKcqK/sHgOWZJM/w4W4DhkMi7B6ShC2VkauDhyQ4Q/Lx3+0Q==
        ' 0x8844 - 2L9DFRkri0KkQcV8N6Ez9ucqfzct8xQIL28gsxeqhtpqgsHiUk3xs8abA8MS+xG+nxdrdYyPLJ638+/WG7YQMiUniQnVRT9OQ5S5t3XeUN3dIaij783klQW1X7FxJyxGaqUEIzLuGsTbZY36V2FKn4DtALDJf7gP4zZKPafi92lzXUdJyBSbu/3LloD7ezXW66Gq/Wq50CIlCbpzuf3EDw==
        ' 0x780a - FUl4EuKP1vUu1B5ZSyj1foftSXKaJLIxd2d6H2KdiwGRlvKRWCmxfihfbdcBJ5kIbPqpLrL3qPX3EKtl8OTqCxnzk+rDjeXAJQJhsbE3QfX75RbbqD/mfzDIYsTRZCf4CMEQggO5R8e2q1OrKbSOML9BKbr1M/1hB38ss2IapjxO8gGAuQj8AcZTwwptIFIr
        ' 0x300A - d7a/J8/RUQdEyKbsewGNuqkQuW6R9IA3PvnjVejf+pgZkfH+ERT+U7StG3DOXamLRh3ru58cR4kGUmyIeMtFt/SNAtgTnqTPfv3GkWhyQbSQW11xufBp77bQj8ZOtFNG3dmXiQK5FvcU0FuLL2yZ6Fuzzts32r1pmfA/Dc5s3hecTLLm++zUIlrY/xCwrwve
        ' -------------------------

        Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.GasPriceHandler)).ConfigureAwait(False)
        'GasPriceHandler.GasPriceReady = True
        'GlobalStaffing.WalletPoolMgr.Load()

        '**** replace transaction
        'GlobalStaffingCrypto.Crypto.RecommendedGasPrice("specialT") = 31000000000
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.GasPriceHandler))
        'Dim amount As Decimal = 0.012146757119518016D
        'Dim nonce As New HexBigInteger(1762)
        ''Dim pK = Await Common.GetVaultStringAsync("RuvO3hEt0az/LDFhQsE9/aq0lario+sp6JCWYWQqk8IL6734hZCYeYZHRBHWt+fheM3o0FuQ094qAJFnrxxxFVUejyhCfInyKa4mEv6T4P9M1D8z9N/miKeaYe9GfQxY4PJc2qS0T/Hw13chUXxGJQZEzvWu99uXwR0rZSroBhI=").ConfigureAwait(False)
        ''Dim coin = New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48", .Decimals = 6}
        'Dim coin = New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18, .Network = "ETH"}

        'Dim pK = "0x33603138b1217b4e91f74e8dd04831d98eb40c39c88ac5a5701927bef543f0b3"

        'Dim from = GlobalStaffingCrypto.Crypto.GetWalletAddress(pK, coin)
        'Dim te = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(from, pK, Nothing, from,
        '                                      coin,
        '                                      amount * Math.Pow(10, coin.Decimals), "specialT", "", nonce).ConfigureAwait(False)
        'Dim result = Await GlobalStaffingCrypto.Crypto.SendTransaction(coin, pK, te).ConfigureAwait(False)
        'result.ToString()


        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.ReserveHandler))
        'Await GlobalStaffingService.FloatingWalletHandler.RunAsync()


        ' IZKBbf5FjMtBSmrXvLffT7ozRXO/DYjyUa/PLRJuMLFjbLsoyqyco8GZPjPk5Qfw5wlma/LWaISDqgDqxihIr3EYyUf2PKISuKG5YpRzNx1QjwJwcKxBnwJa0esHacunWPWcjmtRH7sJHBL0fj9LdxD+YG3kU3glg1yUtPf3xOOtyH0tg/FHKCLwudE8JX/qOgPzLRtAU2pwKNB3A0etXw==

        'Task.Run(Async Sub() Await TransactionProcessor.RunAsync().ConfigureAwait(False))
        'TransactionProcessor.ExitRequested = True

<<<<<<< .mine
        Await ExecuteSteps(206457).ConfigureAwait(False)
||||||| .r9105
        'Await ExecuteSteps(168169).ConfigureAwait(False)
=======
        Await ReplenishmentTest().ConfigureAwait(False)

        'Await ExecuteSteps(247096).ConfigureAwait(False)
>>>>>>> .r9469
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.CommonAgreementHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.CommonPendingTransactionHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.CommissionHandler))
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.InterestWalletHandler), 60)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.BalanceTrackingHandler), 364)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.ReplenishmentHandler), 374)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.TempWalletHandler), 15)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.RefundWalletHandler), 2)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.ArchiveAppHandler), 40)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.ScheduleHandler), 9)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.RefundWalletHandler), 55)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.PendingTransactionHandler), 344)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.IncomingTransactionHandler), 377)
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.QbTransactionHandler), 163)
        'Await RunStress(TimeSpan.FromMinutes(60)).ConfigureAwait(False)
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.NetworkRollbackHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.WalletConsolidationConfirmationHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.CommonBalanceTrackingHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.SpreadBookHandler))
        Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.TransferRuleHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.CustomerClosingHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.TransactionDurationCheckHandler))
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.BalanceTrackingHandler), 40)
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.IncomingHandler)).ConfigureAwait(False)
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.CommonIncomingTransactionHandler)).ConfigureAwait(False)
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.CustomerClosingHandler)).ConfigureAwait(False)
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.NftIncomeHandler)).ConfigureAwait(False)
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.NftFeeHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.NftHarvestStatsHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.IntermediateBalanceHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.StorageWalletBalanceHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.CommonBalanceTrackingHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.AdjustTransactionHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.DailyProxyHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.DailyAgreementHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.InvoicePaymentMapper))
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.IncomingTransactionHandler), 346)
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.CommonConsistencyChekingHandler))
        'Await FloatingWalletHandler.RunAsync().ConfigureAwait(False)
        'Await Bitcoin.GetLastBlockAsync().ConfigureAwait(False)
        'Await CheckFees().ConfigureAwait(False)
        'Await CheckFeesIntermediate().ConfigureAwait(False)
        'Await CheckSendwyre().ConfigureAwait(False)
        'Await CheckTx().ConfigureAwait(False)
        'Await CheckCoinChange().ConfigureAwait(False)
        'MsgBox("Done")
        'Await CreateWallets().ConfigureAwait(False)
        'Await CloseCustomers().ConfigureAwait(False)
        'Await MoveCustomersFromBBToPureBlockchain().ConfigureAwait(False)
        'Await MoveCustomersToReservePool().ConfigureAwait(False)
        'Await CreateOKXWallets().ConfigureAwait(False)
    End Sub

    Private Async Function ReplenishmentTest() As Task
        Try

            Dim C = CommonHandlerBase.CachedCustomers.FirstOrDefault(Function(x) x.ID = 59)
            If C Is Nothing Then Return
            Dim config As New ReplenishmentConfig With {.ReplenishmentType = eReplenishmentType.Regular}
            Dim T As New Transaction With {.id = -1}
            Dim toA = "0x588DA98d8EF09Fdfd39752B3e7B13990634a1933"
            Dim cList = Await CommonHandlerBase.GetCoinList().ConfigureAwait(False)
            Dim coin = cList.FindCoin("USDC", "ETH")
            Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(C.themeURL, T, 0, 0, 0, config, toA, C.fiatCode, BigInteger.Zero, coin, toA, False, C.Apps).ConfigureAwait(False)
            id.ToString()
        Catch ex As Exception
            ex.ToString()
        End Try
    End Function

    Private Async Function RunStress(tm As TimeSpan) As Task
        Dim t = GetType(GlobalStaffingService.NetworkRollbackHandler)
        Dim hb = GetType(HandlerBase)
        Dim chb = GetType(CommonHandlerBase)

        Dim hi = HandlerInfoFactory.CreateHandlerInfo(t)
        If t.IsSubclassOf(hb) Then
            hi.InstanceStarter = Function(x) HandlerBase.RunAsync(x)
            hi.ReadyToRun = Function(x) HandlerBase.ReadyToRun(x)
        ElseIf t.IsSubclassOf(chb) Then
            hi.InstanceStarter = Function(x) CommonHandlerBase.RunAsync(x)
            hi.ReadyToRun = Function(x) CommonHandlerBase.ReadyToRun(x)
        End If
        Dim endTime = Now + tm
        Dim serv As New Service1()
        While Now < endTime
            Dim t1 = hi.StarterTask
            If (t1 Is Nothing OrElse t1.IsCompleted OrElse t1.IsFaulted OrElse t1.IsCanceled) Then
                If serv.IsHandlerReadyToRun(hi) Then
                    hi.StarterTask = Task.Run(Function() hi.InstanceStarter(hi))
                End If
            End If

            Await Task.Delay(100).ConfigureAwait(False)
        End While
    End Function

    Private Async Function ExecuteSteps(id As Integer) As Task
        Dim ds = Await GlobalStaffing.DB.ExecuteDSAsyncV2(HandlerBase.CN, "spGetTransactions", {New SqlParameter("@customerID", -1), New SqlParameter("@type", -1), New SqlParameter("@id", id)}).ConfigureAwait(False)
        ds.Relations.Add(New DataRelation("Details", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("transactionID")))
        If ds.Tables(0).Rows.Count = 0 Then Return
        Dim T = New GlobalStaffing.Transaction(HandlerBase.CN, ds.Tables(0).Rows(0))
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@getAll", 0))
        pList.Add(New SqlParameter("@ids", T.CustomerID.ToString))
        Dim dsCust = Await GlobalStaffing.DB.ExecuteDSAsync(HandlerBase.CN, "spGetCustomers", pList.ToArray).ConfigureAwait(False)
        dsCust.Relations.Add(New DataRelation("CustomerCoins", dsCust.Tables(0).Columns("id"), dsCust.Tables(1).Columns("customerID")))
        dsCust.Relations.Add(New DataRelation("CustomerAccounts", dsCust.Tables(0).Columns("id"), dsCust.Tables(2).Columns("customerID")))
        dsCust.Relations.Add(New DataRelation("LastBlocks", dsCust.Tables(0).Columns("id"), dsCust.Tables(4).Columns("customerID")))

        Dim instance As PendingTransactionHandler = Nothing
        Dim lastError As Exception = Nothing
        Dim cRow = dsCust.Tables(0).Select($"id={T.CustomerID}").FirstOrDefault()
        If cRow Is Nothing Then
            'Logger.Log("CommonPendingTransactionHandler.RunAsync", $"The customer not loaded for transaction {T.id}")
            Return
        End If
        Try
            instance = Activator.CreateInstance(Of PendingTransactionHandler)()
            instance.TaskName = $"PendingTransactionHandler customerid: {T.CustomerID} tID: {T.id}"
            instance.Init(cRow)

            If instance.Customer.ActiveStatus = Customer.eActiveStatus.Active Then
                instance.CoinList = New List(Of CryptoCoin)(instance.Coins)
            End If

            Dim it = instance.RunTransactionAsync(T)
            Await it.ConfigureAwait(False)
        Catch e As Exception
            lastError = New Exception($"unexpected error, customer:{T.CustomerID} - {e}")
        End Try
        If instance IsNot Nothing Then
            instance.EndTime = Now
        End If
    End Function

    Private Async Function CreateOKXWallets() As Task
        Dim DT = Await GlobalStaffing.DB.ExecuteTextDTAsync(HandlerBase.CN, "select * from etherToken where network<>'BB'", {}).ConfigureAwait(False)
        Dim Coins = Await CommonHandlerBase.GetCoinList().ConfigureAwait(False)
        Dim Wallets = New Dictionary(Of String, NewWallet)
        Dim poolID = ReservePoolMgr.GetOKXPoolID()
        Dim p = Await ReservePoolMgr.LoadReservePoolByIdAsync(poolID).ConfigureAwait(False)
        p.Wallets.Select(Function(x) New KeyValuePair(Of String, String)())
        For Each R As DataRow In DT.Select()
            Dim coinCode = GlobalStaffing.Common.ConvertString(R("coinCode"))
            Dim network = GlobalStaffing.Common.ConvertString(R("network"))
            If p.Wallets.FirstOrDefault(Function(x) x.coinCode.ToLower = coinCode.ToLower AndAlso x.network.ToLower = network.ToLower AndAlso x.Preferred > 0) Is Nothing Then
                Dim w = p.Wallets.FirstOrDefault(Function(x) x.network.ToLower = network.ToLower)
                If w Is Nothing Then
                    If Not Wallets.ContainsKey(network) Then
                        Dim coin = Coins.FindCoin(coinCode, GlobalStaffing.Common.ConvertString(R("network")))
                        If coin Is Nothing Then Continue For
                        Try
                            Wallets(network) = Await GlobalStaffingCrypto.Crypto.CreateWallet(coin).ConfigureAwait(False)
                        Catch ex As Exception
                            If ex.Message.IndexOf("Not supported") >= 0 Then Continue For
                            Throw
                        End Try
                        Dim key = Await GlobalStaffing.Common.SaveVaultStringAsync(Wallets(network).privateKey).ConfigureAwait(False)
                        Wallets(network).privateKey = key.EncodedKey
                    End If
                    w = New ReserveWallet()
                    w.address = Wallets(network).address
                    w.privateKeyID = Wallets(network).privateKey
                End If
                Dim pl As New List(Of SqlParameter)
                pl.AddRange({
                    New SqlParameter("@id", -1),
                    New SqlParameter("@reserveID", poolID),
                    New SqlParameter("@address", w.address),
                    New SqlParameter("@privateKeyID", w.privateKeyID),
                    New SqlParameter("@coinCode", coinCode),
                    New SqlParameter("@network", network),
                    New SqlParameter("@preferred", 1)
                    })
                Dim DTRW = Await GlobalStaffing.DB.ExecuteDTAsync(HandlerBase.CN, "spSaveCustomerReserveWallet", pl.ToArray()).ConfigureAwait(False)
                p.Wallets.Add(New ReserveWallet() With {
                    .address = w.address,
                    .coinCode = coinCode,
                    .ID = CInt(DTRW(0)("id")),
                    .network = network,
                    .Preferred = 1,
                    .privateKeyID = w.privateKeyID,
                    .reserveID = poolID})
            End If

        Next
    End Function

    Private Async Function MoveCustomersToReservePool() As Task
        Dim customersToMove = {45, 49, 60, 67, 73, 74, 85, 177, 205, 206, 217, 227, 242, 264, 269, 349}.ToList()
        Dim poolIDToMove = 6
        Dim poolList = Await ReservePoolMgr.LoadReservePoolAsync(0).ConfigureAwait(False)
        Dim dstPool = poolList.FirstOrDefault(Function(x) x.ID = poolIDToMove)

        Dim coins = Await CommonHandlerBase.GetCoinList().ConfigureAwait(False)
        Dim cs = ServiceFactory.GetCustomerService()

        Dim tasks As New List(Of KeyValuePair(Of ReserveWallet, Decimal))
        Dim walletsToMove As New List(Of ReserveWallet)
        Dim CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        For Each id In customersToMove

            Dim C = Await cs.GetById(id).ConfigureAwait(False)
            If C.ReserveID = poolIDToMove Then Continue For
            Dim extData = CryptoExtDataHelper.CreateExtData(C)
            Dim srcPool = poolList.FirstOrDefault(Function(x) x.ID = C.ReserveID)
            For Each A In SessionBasket.Apps(id) _
                .Select("exchangeID is null and apiKey is null and bankName is not null and investTypeID is null and bbWallet is not null and bbSecretKeyID is not null") _
                .Select(Function(R) New CustomerApp(R, ""))
                If A.lockedType = eAppLockType.NftStorage Then Continue For

                Dim bbCoin = coins.FindCoin(A.bbCoinCode, "BB")
                Dim coin = coins.FindCoin(A.bankName, A.Network)

                Dim rw = srcPool.Wallets.FirstOrDefault(Function(x) x.address.ToLower = A.bankID.ToLower AndAlso x.coinCode.ToLower = coin.CoinCode.ToLower AndAlso x.network.ToLower = coin.Network.ToLower)
                If rw Is Nothing AndAlso A.lockedType <> eAppLockType.SubApp Then
                    MsgBox($"CustomerID: {C.ID}, appID: {A.ID} Reserve wallet not found")
                    Return
                End If
                walletsToMove.Add(rw)

                Dim bbBalance As Decimal = 0
                Dim Balance As Decimal = 0
                bbBalance = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(A.bbWallet, bbCoin, 0, extData).ConfigureAwait(False)
                If rw IsNot Nothing Then
                    Balance = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(A.bankID, coin, 0, extData).ConfigureAwait(False)
                End If
                bbBalance -= Balance
                For Each Arch In A.Archives
                    Dim archRW = srcPool.Wallets.FirstOrDefault(Function(x) x.address.ToLower = Arch.bankID.ToLower AndAlso x.coinCode.ToLower = coin.CoinCode.ToLower AndAlso x.network.ToLower = coin.Network.ToLower)
                    If archRW IsNot Nothing Then
                        walletsToMove.Add(archRW)
                        Dim archBalance As Decimal = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(Arch.bankID, coin, 0, extData).ConfigureAwait(False)
                        bbBalance -= archBalance
                    End If
                Next
                If bbBalance <> 0 Then
                    Dim rwPreferred = srcPool.Wallets.FirstOrDefault(Function(x) x.Preferred = 1 AndAlso x.coinCode.ToLower = coin.CoinCode.ToLower AndAlso x.network.ToLower = coin.Network.ToLower)
                    tasks.Add(New KeyValuePair(Of ReserveWallet, Decimal)(rwPreferred, bbBalance))
                End If
            Next
        Next

        For Each rw In walletsToMove
            rw.reserveID = poolIDToMove
            Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "spSaveCustomerReserveWallet", {New SqlParameter("@id", rw.ID), New SqlParameter("@reserveID", poolIDToMove)}).ConfigureAwait(False)
            ReservePoolMgr.CacheWallet(rw)
        Next

        For Each g In tasks.GroupBy(Function(x) x.Key)
            Dim rw = g.Key
            Dim coin = coins.FindCoin(rw.coinCode, rw.network)
            Dim amount = g.Sum(Function(x) x.Value) / CDec(Math.Pow(10, coin.Decimals))
            Dim dst = dstPool.Wallets.FirstOrDefault(Function(x) x.Preferred = 1 AndAlso x.coinCode.ToLower = coin.CoinCode.ToLower AndAlso x.network.ToLower = coin.Network.ToLower)
            If amount > 0 Then
                Await CreateConsolidationTransfer(CN, rw, dst.address, amount).ConfigureAwait(False)
            ElseIf amount < 0 Then
                Await CreateConsolidationTransfer(CN, dst, rw.address, -amount).ConfigureAwait(False)
            End If
        Next

        Dim dt = Await GlobalStaffing.DB.ExecuteTextDTAsync(CN, $"update customer set reserveID={poolIDToMove} where id in ({String.Join(",", customersToMove)})", {}).ConfigureAwait(False)

    End Function

    Private Async Function CreateConsolidationTransfer(CN As SqlConnection, RW As ReserveWallet, toWallet As String, amount As Decimal) As Task

        Dim customerId = ReservePoolMgr.GetConsolidationCustomerId(RW.reserveID)
        Dim dstProfileId = ReservePoolMgr.GetConsolidationDestinationProfileID(RW.reserveID)
        Dim amountFiat = Await CoinRates.GetAmountFromCoinAsync(RW.coinCode, "USD", amount).ConfigureAwait(False)

        Dim pl1 = ParametersList.Create("id", 0) _
            .Add("customerID", customerId) _
            .Add("type", eTransactionType.Consolidation) _
            .Add("destinationProfileID", dstProfileId) _
            .Add("fromWallet", RW.address) _
            .Add("toWallet", toWallet) _
            .Add("fromCoinCode", RW.coinCode) _
            .Add("toCoinCode", RW.coinCode) _
            .Add("fromNetwork", RW.network) _
            .Add("network", RW.network) _
            .Add("transactionSpeeed", eTransferSpeed.Immediate) _
            .Add("fromAmount", amount) _
            .Add("fromAmountFixed", True) _ 'now we always use fromAmountFixed=true, even for -100
            .Add("createBy", DBNull.Value) _
            .Add("confirmStatus", eTransactionStatus.Pending) _
            .Add("notes", $"move reserve with customers")

        Dim dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pl1.ToArray).ConfigureAwait(False)
        Dim txId = dt.Rows(0).Field(Of Integer)("id")

        Dim pl2 = ParametersList.Create("transactionId", txId) _
            .Add("FromCoinCode", RW.coinCode) _
            .Add("fromWalletId", RW.ID) _
            .Add("FromWallet", RW.address) _
            .Add("ToCoinCode", RW.coinCode) _
            .Add("ToWallet", toWallet) _
            .Add("ToWalletId", Nothing) _
            .Add("Network", RW.network) _
            .Add("Amount", amount) _
            .Add("ReserveId", RW.reserveID) _
            .Add("CustomerId", customerId) _
            .Add("TransferReason", eTransferReason.SwitchCustomerReserve) _
            .Add("ConfirmStatus", eTransactionStatus.Pending) _
            .Add("toAmountCoin", amount) _
            .Add("destinationProfileId", dstProfileId)

        dt = Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "spSaveConsolidationTransaction", pl2.ToArray()).ConfigureAwait(False)
    End Function

    Private Async Function MoveCustomersFromBBToPureBlockchain() As Task
        'Dim customersToMove = {5, 6, 7, 41, 49, 67, 73, 74, 139, 189, 212, 361}.ToList()
        Dim customersToMove = {7, 41, 49, 67, 73, 74, 139, 189, 212, 361}.ToList()
        Dim cs = ServiceFactory.GetCustomerService()
        For Each id In customersToMove

            Dim C = Await cs.GetById(id).ConfigureAwait(False)
            For Each A In SessionBasket.Apps(id) _
                .Select("exchangeID is null and apiKey is null and secretKeyID is not null and bankID is not null and bankName is not null and investTypeID is null and bbWallet is not null and bbSecretKeyID is not null") _
                .Select(Function(R) New CustomerApp(R, ""))

                Await MoveWalletFromBBToPureBlockchain(A, C).ConfigureAwait(False)
            Next
        Next

    End Function

    Private Async Function MoveWalletFromBBToPureBlockchain(A As CustomerApp, C As Customer) As Task
        Dim coins = Await CommonHandlerBase.GetCoinList().ConfigureAwait(False)
        Dim Acc = C.Accounts.FirstOrDefault(Function(x) x.GroupID = A.groupID)
        If Acc Is Nothing Then Return
        Dim coin = coins.FindCoin(A.bankName, A.Network)
        Dim bbcoin = coins.FindCoin(A.bbCoinCode, "BB")
        If coin Is Nothing OrElse bbcoin Is Nothing Then Return
        Dim B = New WalletBasket() With {.CreateDate = Now}
        Dim vault As New VaultClient.DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}
        B.Wallet = Await GlobalStaffingCrypto.Crypto.CreateWallet(coin, Nothing, CryptoExtDataHelper.CreateExtData(C)).ConfigureAwait(False)
        Dim key1 As VaultClient.IStorageKey = vault.AddString(B.Wallet.privateKey)
        B.EncodedKey = key1.EncodedKey
        Dim app = A.Clone(B)
        app.bbWallet = ""
        app.bbSecretKeyID = ""
        app.bbCoinCode = ""
        Await SaveCustomerApp(app).ConfigureAwait(False)
        A.archiveDate = Now
        Await SaveCustomerApp(A).ConfigureAwait(False)

        Dim bal = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(A.bbWallet, bbcoin).ConfigureAwait(False)
        If bal = 0 Then Return
        Dim dstProfile = (Await SessionBasket.ProfilesForCustomerAsync(app.customerID).ConfigureAwait(False)).Tables(0).Select("incomingtransfer=1").Select(Function(x) New DestinationProfile(x)).First()
        Dim pl1 = ParametersList.Create("id", 0) _
            .Add("customerID", C.ID) _
            .Add("type", eTransactionType.Transfer) _
            .Add("destinationProfileID", dstProfile.ID) _
            .Add("fromWallet", A.bankID) _
            .Add("toWallet", app.bankID) _
            .Add("fromCoinCode", A.bankName) _
            .Add("toCoinCode", app.bankName) _
            .Add("fromNetwork", A.Network) _
            .Add("network", app.Network) _
            .Add("transactionSpeeed", eTransferSpeed.Immediate) _
            .Add("fromAmount", -100) _
            .Add("fromAmountFixed", True) _
            .Add("createBy", DBNull.Value) _
            .Add("confirmStatus", eTransactionStatus.Pending) _
            .Add("notes", "Move to new wallet")
        If String.IsNullOrEmpty(A.bbWallet) = False Then
            pl1.Add("fromWalletBB", A.bbWallet)
        End If

        Await ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pl1.ToArray).ConfigureAwait(False)
    End Function

    Private Async Function SaveCustomerApp(A As CustomerApp) As Task
        Dim pl As New List(Of SqlParameter)
        pl.Add(New SqlParameter("@id", A.ID))
        pl.Add(New SqlParameter("@customerID", A.customerID))
        pl.Add(New SqlParameter("@name", A.name))
        pl.Add(New SqlParameter("@updateBy", DBNull.Value))
        pl.Add(New SqlParameter("@groupID", A.groupID))
        pl.Add(New SqlParameter("@recreateInterval", A.recreateInterval))
        pl.Add(New SqlParameter("@secretKeyID", A.secretKeyID))
        If Not String.IsNullOrEmpty(A.signerKeyID) Then pl.Add(New SqlParameter("@signerKeyID", A.signerKeyID))
        pl.Add(New SqlParameter("@bankID", A.bankID))
        pl.Add(New SqlParameter("@bankName", A.bankName))
        pl.Add(New SqlParameter("@autoreplenish", A.autoReplinish))
        pl.Add(New SqlParameter("@locked", A.locked))
        pl.Add(New SqlParameter("@lockedType", A.lockedType))
        pl.Add(New SqlParameter("@network", A.Network))
        pl.Add(New SqlParameter("@useIntermediate", A.useIntermediate))
        pl.Add(New SqlParameter("@clearGas", A.clearGas))
        If A.archiveDate > #1/1/2000# Then pl.Add(New SqlParameter("@archiveDate", A.archiveDate))
        If A.bbWallet <> "" Then pl.Add(New SqlParameter("@BBwallet", A.bbWallet))
        If A.bbSecretKeyID <> "" Then pl.Add(New SqlParameter("@bbSecretKeyID", A.bbSecretKeyID))
        'If A.forwardToGroupID > 0 Then pl.Add(New SqlParameter("@forwardToGroupID", A.forwardToGroupID))
        pl.Add(New SqlParameter("@providerId", A.Provider))
        pl.Add(New SqlParameter("@providerData", A.ProviderData))
        Dim CN = New SqlClient.SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerApp", pl.ToArray).ConfigureAwait(False)
        A.ID = CInt(DT.Rows(0)("ID"))

    End Function

    Private Async Function CloseCustomers() As Task
        Dim CustomersToClose = {163, 260, 253, 248, 255, 244, 257, 246, 256, 249, 265}.ToList()
        'Dim CustomersToClose = {2, 8, 9, 11, 12, 13, 14, 17, 18, 19, 20, 21, 22, 23, 24, 28, 36, 37, 39, 48,
        '    50, 51, 54, 56, 65, 69, 70, 71, 83, 84, 87, 91, 93, 95, 96, 97, 100, 102, 109, 110, 111, 114, 118,
        '    121, 126, 128, 129, 130, 133, 135, 140, 147, 152, 156, 158, 162, 167, 170, 171, 172, 174, 176,
        '    182, 188, 190, 195, 199, 202, 203, 204, 207, 209, 211, 214, 216, 219, 224, 229, 230, 267, 270, 271,
        '    285, 291, 295, 331, 356}.ToList()
        'Dim CustomersToClose = {30, 164}.ToList()
        Dim handler = New CustomerClosingHandler()
        handler.CoinList = Await CommonHandlerBase.GetCoinList().ConfigureAwait(False)
        Dim eth = handler.CoinList.FindCoin("ETH", "ETH")
        Dim btc = handler.CoinList.FindCoin("BTC", "BTC")
        Dim usdt = handler.CoinList.FindCoin("USDT", "ETH")
        Dim usdc = handler.CoinList.FindCoin("USDC", "ETH")
        eth.preserveWallet = "0x2Fd8a0c8AA42A9b3C110AaD1eaeB232b24D36F4D"
        usdt.preserveWallet = "0xd50Fd160958d21d00A887144d45B873602A1F194"
        usdc.preserveWallet = "0xd50Fd160958d21d00A887144d45B873602A1F194"
        btc.preserveWallet = "1Mo8CidfWdCaFGijq4MfQ3pBSUpYSfwzTa"
        CustomersToClose.ForEach(Async Sub(x) Await handler.AssignCustomerClosing(x, False).ConfigureAwait(False))
    End Function

    Private Async Function CreateWallets() As Task
        Dim list = Await CommonHandlerBase.GetCoinList().ConfigureAwait(False)
        Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        For Each C In list
            If C.CoinCode.ToLower <> "zil" Then Continue For
            If C.isWyreBlockchain Then Continue For
            If C.isbbEthBlockchain Then Continue For
            If C.Network.ToLower = "xrp" Then Continue For
            Dim basket = New WalletBasket With {.CreateDate = Now}
            basket.Wallet = Await GlobalStaffingCrypto.Crypto.CreateWallet(C).ConfigureAwait(False)
            Dim key1 As IStorageKey = Await vault.AddStringAsync(basket.Wallet.privateKey).ConfigureAwait(False)
            basket.EncodedKey = key1.EncodedKey

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@reserveID", ReservePoolMgr.GetCustomerClosingPoolId()))
            pList.Add(New SqlParameter("@address", basket.Address))
            pList.Add(New SqlParameter("@privateKeyID", basket.EncodedKey))
            pList.Add(New SqlParameter("@coinCode", C.CoinCode))
            pList.Add(New SqlParameter("@network", C.Network))
            pList.Add(New SqlParameter("@preferred", 1))
            Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerReserveWallet", pList.ToArray).ConfigureAwait(False)

        Next

    End Function

    Private Async Function CheckCoinChange() As Task
        Dim c As New CoinChangeApi.ApiClient
        Try
            Dim assets = Await c.GetAssetsAsync().ConfigureAwait(False)
            'Dim products = Await c.GetProducts().ConfigureAwait(False)
            'products.ToString()
            Await c.GetBalancesAsync().ConfigureAwait(False)
            'For Each asset In assets
            '    'Dim da = Await c.GetDepositAddress(asset.id).ConfigureAwait(False)
            '    Dim da = Await c.GetWithdrawalAddress(asset.id).ConfigureAwait(False)
            '    da.ToString()
            'Next

        Catch ex As Exception
            ex.ToString()
        End Try
    End Function

    Private Async Function CheckTx() As Task
        Dim bbUsdcCoin = New CryptoCoin With {.CoinCode = "BBUSDC", .ContractAddress = "0x80550395B8bD32D1B34dc1Bdf3429D28Fe8c645d", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim dtBook = Await GlobalStaffing.DB.ExecuteTextDTAsync(CN, "select * from bbCoinBook  where customerid=33 And address = '0xE0a4C097a3c82baB66e90aad29559245F84FD36E' and opcode=1 and opTxId is not null", Nothing, False).ConfigureAwait(False)
        Dim dtTx = Await GlobalStaffing.DB.ExecuteTextDTAsync(CN, "select * from transactions where customerID=33 and (fromWallet = '0xE0a4C097a3c82baB66e90aad29559245F84FD36E' or toWallet ='0xE0a4C097a3c82baB66e90aad29559245F84FD36E') and txIDBB is not null", Nothing, False).ConfigureAwait(False)
        Dim teList = Await GlobalStaffingCrypto.Crypto.GetAllTransactionsAsync({"0xE0a4C097a3c82baB66e90aad29559245F84FD36E"}, New List(Of CryptoCoin)({bbUsdcCoin}), #1/1/2000#).ConfigureAwait(False)
        Dim txIDs = teList.Select(Function(x) x.TxID).ToList
        txIDs.RemoveAll(Function(x) dtBook.Select().Select(Function(y) y("opTxID").tolower).Contains(x.ToLower))
        txIDs.RemoveAll(Function(x) dtTx.Select().Select(Function(y) y("TxIDBB").tolower).Contains(x.ToLower))
        txIDs.ToString()

    End Function


    Private Async Function CheckFeesIntermediate() As Task
        Dim CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DT = Await GlobalStaffing.DB.ExecuteTextDTAsync(CN, "select t.customerID,d.* from transactiondetails d inner join transactions t on d.transactionID =t.id where gasFiat is not null and isgas=1 and status=2 and transactionID in (select parentTransactionID from intermediateTransaction where parentTransactionID is not null) order by id desc", New SqlParameter() {}, False).ConfigureAwait(False)
        Dim rows = DT.Select()
        For Each R In rows
            Await PendingTransactionHandler.InsertTransactionFeeAsync(CInt(R("customerID")), CInt(R("transactionID")), 0, -CDec(R("gasFiat")), -CDec(R("gasFiat")), eTransactrionFeeType.Gas, R("txID").ToString(), 0, 0).ConfigureAwait(False)
        Next


    End Function

    Private Async Function CheckFees() As Task
        Dim CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US")

        Dim ds As DataSet
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@getAll", 0))

        ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", params.ToArray).ConfigureAwait(False)

        ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
        ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))
        ds.Relations.Add(New DataRelation("LastBlocks", ds.Tables(0).Columns("id"), ds.Tables(4).Columns("customerID")))
        Dim output As New Text.StringBuilder
        Try

            For Each R As DataRow In ds.Tables(0).Select
                Dim Customer = New Customer(R, R.GetChildRows("CustomerCoins"), R.GetChildRows("CustomerAccounts"))
                If Customer.ID <> 3 AndAlso Customer.ID <> 55 Then Continue For
                Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(Customer.ID).ConfigureAwait(False)
                Dim Profiles = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).ToList
                Dim DST = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", {
                                                                New SqlParameter("@customerID", Customer.ID),
                                                                New SqlParameter("@type", -1),
                                                                New SqlParameter("@status", eTransactionStatus.Complete),
                                                                New SqlParameter("@fromDt", Now.AddMonths(-6))}).ConfigureAwait(False)
                Dim trlist = DST.Tables(0).Select("exchangeTicketID is not null").Select(Function(x) New Transaction(CN, x)).ToList
                Dim Total As New Dictionary(Of Integer, Decimal)
                For Each T In trlist
                    Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
                    Dim es = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(T.exchangeTicketID, True).ConfigureAwait(False)
                    Dim Direction As eTransferDirection = IIf(T.toAmountFixed, eTransferDirection.Receiving, eTransferDirection.Sending)
                    Dim isDebitCard As Boolean = T.toAddress.StartsWith("DebitCard:") OrElse T.toAddress.StartsWith("card:")
                    Dim filedFee = SessionBasket.GetTransferFeeWithProfit(Customer, es.Fees, T.fromAmountFiat, 0, P.Anonymous, isDebitCard, T.id, P.withdrawExchangeID, T.toCoinCode, Direction, False).Amount
                    Dim feeT = Await GlobalStaffing.DB.ExecuteTextDTAsync(CN, "select * from transactionFees where typeID=2 and transactionID =" & T.id, New SqlParameter() {}, False)
                    Dim oldFee = feeT.Select.Sum(Function(x) CDec(x("amount")))
                    Dim diff = filedFee + oldFee
                    Total(T.id) = diff
                    If diff <> 0 AndAlso feeT.Rows.Count > 0 Then
                        Dim feeID = CInt(feeT.Rows(0)("id"))
                        Await GlobalStaffing.DB.ExecuteNonQueryAsync(CN, "update transactionFees set amount=@a where id=@id", New SqlParameter() {New SqlParameter("@id", feeID), New SqlParameter("@a", -filedFee)}, True).ConfigureAwait(False)
                    End If
                Next
                output.AppendLine("CID: " & Customer.ID & ", total: " & Total.Values.Sum.ToString("C"))
                output.AppendLine(String.Join(vbCrLf, Total.Select(Function(x) vbTab & x.Key.ToString & ": " & x.Value.ToString("C"))))
            Next
        Catch ex As Exception
            ex.ToString()
        End Try
        output.ToString()

    End Function

    Private Sub btnRun_Click(sender As Object, e As EventArgs) Handles btnRun.Click
        'TransactionProcessor.ExitRequested = False
        'Task.Run(Async Sub() Await TransactionProcessor.RunAsync().ConfigureAwait(False))
        Dim p = System.Diagnostics.Process.GetCurrentProcess()
        p.ProcessorAffinity() = (p.ProcessorAffinity().ToInt64() And (-4))

        Dim f = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors) As Boolean
                    Return True
                End Function

        Net.ServicePointManager.ServerCertificateValidationCallback = f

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
            'Dim coin As New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48", .Decimals = 6, .Network = "ETH"}
            'Dim coin As New CryptoCoin With {.CoinCode = "USDT", .ContractAddress = "0xdac17f958d2ee523a2206206994597c13d831ec7", .Decimals = 6, .Network = "ETH"}
            'Dim coin as New CryptoCoin With {.CoinCode = "BTC", .ContractAddress = "", .Decimals = 8, .isBBNetwork = False, .Network = "BTC"}
            Dim coin As New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18, .Network = "ETH"}

            Dim keyID = "fieOek8W2L24HL4JOoNevFAxoLTsn4RdptmhsJSgAKnNmMfhltudo6dhN+q9tZxwnylF6hPx3tOggvEuSJ6ucBf+BctOVjOs67CdDiT2YWJe8KY8Xl95SLrUQpOTMPKUUTHRMPKvlxjOGwTOCdB3C1LjgDMj4PDS4dKGEwy7YiA="
            ''Dim signerKeyID = "FUl4EuKP1vUu1B5ZSyj1foftSXKaJLIxd2d6H2KdiwGRlvKRWCmxfihfbdcBJ5kIbPqpLrL3qPX3EKtl8OTqCxnzk+rDjeXAJQJhsbE3QfX75RbbqD/mfzDIYsTRZCf4CMEQggO5R8e2q1OrKbSOML9BKbr1M/1hB38ss2IapjxO8gGAuQj8AcZTwwptIFIr"

            Dim toAddress = "0x2Fd8a0c8AA42A9b3C110AaD1eaeB232b24D36F4D"
            Dim amount As Decimal = 0.055506852791032769
            Dim rates = GlobalStaffingCrypto.Crypto.GetRecommendedFeeRates(coin)

            Dim coinAmount As Decimal = amount * CDec(Math.Pow(10, coin.Decimals))
            coinAmount -= rates("fastest") * 21000
            Dim pK = Await Common.GetVaultStringAsync(keyID).ConfigureAwait(False)
            ''Dim sK = Await Common.GetVaultStringAsync(signerKeyID).ConfigureAwait(False)
            'Dim pK = ""
            Dim sK As String = Nothing
            Dim from = EthBase.GetWalletAddress(pK)
            'Dim te = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(from, pK, sK, toAddress,
            '                                  coin, coinAmount, "fastest", Nothing).ConfigureAwait(False)
            'Dim result = Await GlobalStaffingCrypto.Crypto.SendTransaction(coin, pK, te).ConfigureAwait(False)
            'result.ToString()
        Catch ex As Exception
            ex.ToString()
        End Try
    End Sub

    Private Async Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        Dim wallet = Await GlobalStaffingCrypto.Crypto.CreateWallet(New CryptoCoin() With {.Network = CryptoCoin.NetworkEth})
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
        X.items = New List(Of GlobalStaffing.InvoiceItem)
        X.items.Add(New GlobalStaffing.InvoiceItem With {.Item = "test item", .Description = "some desc", .Price = "10", .Qty = 1})
        Dim filename As String = X.RenderPDF(R, "D:\Projects\GlobalStaffing\GlobalStaffing", Invoice.eRender.File, False)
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
            Dim result = sumSubClient.CreateApplicant(applicant, "")
            'Dim id = result.Id ' 5fd77b53824e5b0009661262
            Dim id = "5fd77b53824e5b0009661262"
            Dim token = Await sumSubClient.GetAccessTokenAsync(id, "")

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
        Dim pk = Await Common.GetVaultStringAsync("rivP3pGBKxOfY23j78R9iAT8zuwWtJnNeMVubwzaohlX98RJVR9H/pKiM//4G834CL0lQJIAmuHy8bi2UGsQ0eKM1nJ6ATdQZmVUz+x1eqeMUU5ldrU1gEkIchWxcdzClMYHzbhWG+rHajDm/p9iCYPn+cjmO83ezp7nPh1Di80=")

        Await Bitcoin.FeeAdjustTest(pk, "ee78fa3c52d8185dde5cf3453114e6243565c2d14ff6b6d6112fbb9c70102c42", 111).ConfigureAwait(False)
    End Sub

    Private Function GetResponseBody(response As HttpWebResponse)
        Return JObject.Parse(New IO.StreamReader(response.GetResponseStream()).ReadToEnd()).ToString(Formatting.Indented)
    End Function

    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        System.Globalization.CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US")
        System.Globalization.CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US")
        GlobalStaffingCrypto.Services.ServiceFactory.RegisterSingletonService(Of GlobalStaffingCrypto.Services.IWyreWalletService)(Function() GlobalStaffing.Biz.Services.ServiceFactory.GetWyreCustomerWalletService())
        GlobalStaffingCrypto.Services.ServiceFactory.RegisterSingletonService(Of GlobalStaffingCrypto.Services.IWyreApiKeyService)(Function() GlobalStaffing.Biz.Services.ServiceFactory.GetWyreApiKeyService())
        GlobalStaffing.Biz.Services.ServiceFactory.RegisterSingletonService(Of GlobalStaffing.ILogger)(Function() New Logger())
    End Sub

    Private Async Sub btnMintBB_Click(sender As Object, e As EventArgs) Handles btnMintBB.Click
        Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12
        System.Net.ServicePointManager.ServerCertificateValidationCallback = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors)
                                                                                 If certificate.Issuer = "CN=TokensExchange.Service" Then Return True
                                                                                 If sslPolicyErrors = Net.Security.SslPolicyErrors.None Then Return True
                                                                                 Return False

                                                                             End Function
        'Dim usdcCoin = New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xA0b86991c6218b36c1d19D4a2e9Eb0cE3606eB48", .Decimals = 6, .isBBNetwork = False, .Network = "ETH"}
        'Dim bbUsdcCoin = New CryptoCoin With {.CoinCode = "BBUSDC", .ContractAddress = "0x80550395B8bD32D1B34dc1Bdf3429D28Fe8c645d", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        'Dim bbUsdtCoin = New CryptoCoin With {.CoinCode = "BBUSDT", .ContractAddress = "0x5B1871cF72b58495425316EaD58Dce5eb769b15F", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        'Dim bbBtcCoin = New CryptoCoin With {.CoinCode = "BBBTC", .ContractAddress = "0x53ffddb1b319A90e14b791d18f4CFfFB3AAdCd39", .Decimals = 8, .isBBNetwork = True, .Network = "BB"}
        'Dim bbEthCoin = New CryptoCoin With {.CoinCode = "BBETH", .ContractAddress = "0x25C48a1ebB90eA1817E4494f9E29640cB7444973", .Decimals = 18, .isBBNetwork = True, .Network = "BB"}
        'Dim bbWattCoin = New CryptoCoin With {.CoinCode = "BBWATT", .ContractAddress = "0x2b254dCc310F56871D44ABB976a4fA1725Eb4920", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        'Dim bbWCRCoin = New CryptoCoin With {.CoinCode = "BBWCR", .ContractAddress = "0x0787E22BE9Dece0E6E128FE5be6455A1D526573f", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        'Dim bbDogeCoin = New CryptoCoin With {.CoinCode = "BBDOGE", .ContractAddress = "0x32D3D41e690F73BeF386ebE5bb706755A39A80b8", .Decimals = 8, .isBBNetwork = True, .Network = "BB"}
        'Dim bbWBtcCoin = New CryptoCoin With {.CoinCode = "BBWBTC", .ContractAddress = "0x9cc52d4D3BEb154d6B012F2a7f0561346FF91a58", .Decimals = 8, .isBBNetwork = True, .Network = "BB"}
        'Dim bbEtcCoin = New CryptoCoin With {.CoinCode = "BBETC", .ContractAddress = "0x8f0a5edc05ae3fBDAdE53dA64C54E3d0DC1b994a", .Decimals = 8, .isBBNetwork = True, .Network = "BB"}
        'Dim bbLtcCoin = New CryptoCoin With {.CoinCode = "BBLTC", .ContractAddress = "0x5ABef7a5507667100bb11770988D9A1c5254607B", .Decimals = 8, .isBBNetwork = True, .Network = "BB"}
        'Dim bbWCPCoin = New CryptoCoin With {.CoinCode = "BBWCP", .ContractAddress = "0xc993608479e9c3ea6ff9d907685f55f97483bd6c", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        'Dim bbZilCoin = New CryptoCoin With {.CoinCode = "BBZIL", .ContractAddress = "0xCA91544B01A8Df27aaF460b96A6F15E0Af26dd9E", .Decimals = 12, .isBBNetwork = True, .Network = "BB"}
        Dim coins = Await CommonHandlerBase.GetCoinList()
        Dim frm As New BurnMintForm
        frm.cboCoin.Items.AddRange(coins.Where(Function(x) x.isbbEthBlockchain).Select(Function(y) y.CoinCode).ToArray)
        frm.btnAction.Text = "Mint BB"
        If frm.ShowDialog() = DialogResult.OK Then
            Dim coin As CryptoCoin
            coin = coins.FindCoin(frm.Coin, "BB")
            Dim ready As Boolean = False
            Dim ticket = Await GlobalStaffingCrypto.Crypto.MintCoin(coin, frm.Address, frm.Amount, Guid.NewGuid.ToString)
            While Not ready
                Await Task.Delay(5000)
                Dim res = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResult(ticket)
                If res.IsFinished Then
                    ready = True
                    If res.IsSuccessful Then
                        Clipboard.SetText(res.TxId)
                        MsgBox("Success: " & res.TxId, MsgBoxStyle.Information)
                    Else
                        MsgBox("Mint BB failed", MsgBoxStyle.Critical)
                    End If
                End If
            End While
        End If
    End Sub

    Private Async Sub btnBurnBB_Click(sender As Object, e As EventArgs) Handles btnBurnBB.Click
        Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12
        System.Net.ServicePointManager.ServerCertificateValidationCallback = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors)
                                                                                 If certificate.Issuer = "CN=TokensExchange.Service" Then Return True
                                                                                 If sslPolicyErrors = Net.Security.SslPolicyErrors.None Then Return True
                                                                                 Return False

                                                                             End Function
        'Dim usdcCoin = New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xA0b86991c6218b36c1d19D4a2e9Eb0cE3606eB48", .Decimals = 6, .isBBNetwork = False, .Network = "ETH"}
        'Dim bbUsdcCoin = New CryptoCoin With {.CoinCode = "BBUSDC", .ContractAddress = "0x80550395B8bD32D1B34dc1Bdf3429D28Fe8c645d", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        'Dim bbUsdtCoin = New CryptoCoin With {.CoinCode = "BBUSDT", .ContractAddress = "0x5B1871cF72b58495425316EaD58Dce5eb769b15F", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        'Dim bbBtcCoin = New CryptoCoin With {.CoinCode = "BBBTC", .ContractAddress = "0x53ffddb1b319A90e14b791d18f4CFfFB3AAdCd39", .Decimals = 8, .isBBNetwork = True, .Network = "BB"}
        'Dim bbEthCoin = New CryptoCoin With {.CoinCode = "BBETH", .ContractAddress = "0x25C48a1ebB90eA1817E4494f9E29640cB7444973", .Decimals = 18, .isBBNetwork = True, .Network = "BB"}
        'Dim bbWattCoin = New CryptoCoin With {.CoinCode = "BBWATT", .ContractAddress = "0x2b254dCc310F56871D44ABB976a4fA1725Eb4920", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        'Dim bbWCRCoin = New CryptoCoin With {.CoinCode = "BBWCR", .ContractAddress = "0x0787E22BE9Dece0E6E128FE5be6455A1D526573f", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        'Dim bbDogeCoin = New CryptoCoin With {.CoinCode = "BBDOGE", .ContractAddress = "0x32D3D41e690F73BeF386ebE5bb706755A39A80b8", .Decimals = 8, .isBBNetwork = True, .Network = "BB"}
        'Dim bbWBtcCoin = New CryptoCoin With {.CoinCode = "BBWBTC", .ContractAddress = "0x9cc52d4D3BEb154d6B012F2a7f0561346FF91a58", .Decimals = 8, .isBBNetwork = True, .Network = "BB"}
        'Dim bbEtcCoin = New CryptoCoin With {.CoinCode = "BBETC", .ContractAddress = "0x8f0a5edc05ae3fBDAdE53dA64C54E3d0DC1b994a", .Decimals = 8, .isBBNetwork = True, .Network = "BB"}
        'Dim bbLtcCoin = New CryptoCoin With {.CoinCode = "BBLTC", .ContractAddress = "0x5ABef7a5507667100bb11770988D9A1c5254607B", .Decimals = 8, .isBBNetwork = True, .Network = "BB"}
        'Dim bbWCPCoin = New CryptoCoin With {.CoinCode = "BBWCP", .ContractAddress = "0xc993608479e9c3ea6ff9d907685f55f97483bd6c", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        'Dim bbZilCoin = New CryptoCoin With {.CoinCode = "BBZIL", .ContractAddress = "0xCA91544B01A8Df27aaF460b96A6F15E0Af26dd9E", .Decimals = 12, .isBBNetwork = True, .Network = "BB"}
        Dim coins = Await CommonHandlerBase.GetCoinList()
        Dim frm As New BurnMintForm
        frm.cboCoin.Items.AddRange(coins.Where(Function(x) x.isbbEthBlockchain).Select(Function(y) y.CoinCode).ToArray)
        frm.btnAction.Text = "Burn BB"
        If frm.ShowDialog() = DialogResult.OK Then
            Dim coin As CryptoCoin
            coin = coins.FindCoin(frm.Coin, "BB")
            Dim ready As Boolean = False
            Dim ticket = Await GlobalStaffingCrypto.Crypto.BurnCoin(coin, frm.Address, frm.Amount, Guid.NewGuid.ToString)
            While Not ready
                Await Task.Delay(5000)
                Dim res = Await GlobalStaffingCrypto.Crypto.GetBurnTokensTaskResult(ticket)
                If res.IsFinished Then
                    ready = True
                    If res.IsSuccessful Then
                        Clipboard.SetText(res.TxId)
                        MsgBox("Success: " & res.TxId, MsgBoxStyle.Information)
                    Else
                        MsgBox("Burn BB failed", MsgBoxStyle.Critical)
                    End If
                End If
            End While
        End If
    End Sub

    Private Async Sub btnAnalyze_Click(sender As Object, e As EventArgs) Handles btnAnalyze.Click
        Dim CN As New SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "select * from transactions where customerid=@cID and (fromWallet =@adr or toWallet = @adr) and id>@afterID order by id; select * from bbCoinBook where customerid=@cID and parentTransactionID>@afterID order by id; select * from reserveTransactions where customerid=@cID and parentTransactionID>@afterID order by id;", New SqlParameter() {New SqlParameter("@cID", 165), New SqlParameter("@adr", "0x6038A4767B440f56D2A553cCa7A3853ceA426348"), New SqlParameter("@afterID", 38491)}).ConfigureAwait(False)
        For Each R As DataRow In DS.Tables(0).Rows
            Dim Ttype = CInt(R("type"))
            Dim confirmStatus = CInt(R("confirmStatus"))
            Dim txID = R("txID").ToString()
            Dim toAmount = CDec(R("toAmount"))
            Dim fromAmount = CDec(R("fromAmount"))
            Dim fromWallet = R("fromWallet").ToString
            Dim toWallet = R("toWallet").ToString
            Dim parentTransactionID = CInt(R("parentTransactionID"))
            Dim ID = CInt(R("id"))
            Dim fromCoinCode = R("fromCoinCode").ToString
            Dim toCoinCode = R("toCoinCode").ToString
            Dim network = R("network").ToString
            Dim fromWalletBB = R("fromWalletBB").ToString
            Dim toWalletBB = R("toWalletBB").ToString
            Dim txIDBB = R("txIDBB").ToString
            Dim confirmStatusBB = CInt(R("confirmStatusBB"))

        Next
    End Sub

    Private Async Sub Button9_Click(sender As Object, e As EventArgs) Handles Button9.Click
        'Dim CN As New SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings("db").ConnectionString)
        'Dim DT = Await DB.ExecuteDTAsyncV2(CN, "select * from customerNft", Nothing).ConfigureAwait(False)

        'For Each filename In IO.Directory.GetFiles("c:\nftContract")
        '    Dim parts = Split(IO.Path.GetFileNameWithoutExtension(filename), ".")
        '    Dim id = parts(parts.Count - 1)
        '    Dim name = IO.Path.GetFileNameWithoutExtension(filename).Substring(0, IO.Path.GetFileNameWithoutExtension(filename).Length - id.Length - 1)
        '    Dim rows = DT.Select($"id = {id}")
        '    If rows.Count > 0 Then
        '        Dim sql = $"insert into customerNftAttachment (type, nftID, name, filename, createBy, createDate)
        '                    select 1,{rows(0)("id")},'{name}','{IO.Path.GetFileName(filename)}',14,getdate()"

        '        Await DB.ExecuteDTAsyncV2(CN, sql, Nothing).ConfigureAwait(False)
        '    End If
        'Next

        Dim F As New JsonConverter
        F.Show()
    End Sub

    Private Async Sub btnInitReserves_Click(sender As Object, e As EventArgs)
        Dim cn = New SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim coinList = Await GlobalStaffingService.CommonHandlerBase.GetCoinList()

        Dim sql = "SELECT DISTINCT a.bbWallet, a.customerID FROM dbo.customerApp a WHERE a.bbWallet IS NOT NULL"
        Dim dt = Await GlobalStaffing.DB.ExecuteDTAsyncV2(cn, sql)
        Dim wallets = dt.Select().Select(Function(x) New WalletBalanceInfo With {.CustomerId = x.Field(Of Integer)("customerID"), .Address = x.Field(Of String)("bbWallet")}) _
            .Where(Function(x) x.Address.StartsWith("0x") AndAlso x.Address <> "0x77532EcB53cBe6e0d0C4380DcdF03C4B3Dc5CfC6") _
            .ToList()
        Dim rests = New List(Of WalletBalanceInfo)

        Dim sbResSql = ""

        For Each c In coinList.Where(Function(x) x.isBBNetwork)
            For i = 0 To wallets.Count - 1
                Dim w = wallets(i)
                Dim balance = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(w.Address, c)
                If balance > 0 Then
                    w.Balance = CDec(balance) * Math.Pow(10, -c.Decimals)
                    w.Coin = c.CoinCode
                    rests.Add(w)
                End If
            Next
        Next

        Dim rByC = rests.GroupBy(Function(x) New With {
            Key x.CustomerId,
            Key x.Coin
        }) _
        .Select(Function(x) New WalletBalanceInfo With {.CustomerId = x.Key.CustomerId, .Coin = x.Key.Coin, .Balance = x.Sum(Function(y) y.Balance)}) _
        .ToList()

        sql = "SELECT bs.coinCode, SUM(bs.amount * CASE WHEN bs.opCode = 1 THEN 1.0 ELSE -1.0 END) AS BalanceRest, bs.customerID
    FROM dbo.bbCoinBook bs
	GROUP BY bs.coinCode, bs.customerID"
        Dim dtRests = Await GlobalStaffing.DB.ExecuteDTAsyncV2(cn, sql)
        Dim dbRests = dtRests.Select().Select(Function(x) New WalletBalanceInfo With {
            .CustomerId = x.Field(Of Integer)("customerId"),
            .Coin = x.Field(Of String)("coinCode"),
            .Balance = x.Field(Of Decimal)("BalanceRest")
            }).ToList()


        sql = "INSERT INTO dbo.bbCoinBook (customerID, createDate, opCode, coinCode, address, amount, taskID, txID, updateDate, confirmStatus, parentTransactionID)
    values (@customerID, GETDATE(), 1, @coinCode, null, @balanceDiff, 0, null, GETDATE(), 2, -1)"
        For Each r In rByC
            Dim balanceDiff = r.Balance
            Dim dbRest = dbRests.Where(Function(x) x.Coin = r.Coin AndAlso x.CustomerId = r.CustomerId).FirstOrDefault()
            If dbRest IsNot Nothing Then
                balanceDiff = r.Balance - dbRest.Balance
            End If

            If balanceDiff = 0 Then Continue For

            Dim pl = DbAccess.ParametersList.Create("customerId", r.CustomerId) _
                .Add("coinCode", r.Coin) _
                .Add("balanceDiff", balanceDiff)

            Await GlobalStaffing.DB.ExecuteNonQueryAsync(cn, sql, pl.ToArray())
        Next

        'remove any rests that do not exist on blockchain
        Dim rToRemove = dbRests.Where(Function(x) Not rByC.Any(Function(y) y.Coin = x.Coin AndAlso y.CustomerId = x.CustomerId)).ToList()
        For Each r In rToRemove

            Dim pl = DbAccess.ParametersList.Create("customerId", r.CustomerId) _
                .Add("coinCode", r.Coin) _
                .Add("balanceDiff", -r.Balance)

            Await GlobalStaffing.DB.ExecuteNonQueryAsync(cn, sql, pl.ToArray())
        Next

        Await RefreshBalances()
    End Sub

    Private Async Function RefreshBalances() As Task
        Dim pools = Await ReservePoolMgr.LoadAsync()
        Dim coinList = Await GlobalStaffingService.CommonHandlerBase.GetCoinList()

        For Each p In pools
            For Each w In p.Wallets
                Dim c = coinList.FindCoin(w.coinCode, w.network)
                Try
                    Await ReservePoolMgr.RefreshWalletBalance(w, c)
                Catch ex As Exception

                End Try
            Next
        Next
    End Function

    Private Async Sub btnRefundBB_Click(sender As Object, e As EventArgs) Handles btnRefundBB.Click
        Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12
        Dim CN As New SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings("db").ConnectionString)
        System.Net.ServicePointManager.ServerCertificateValidationCallback = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors)
                                                                                 If certificate.Issuer = "CN=TokensExchange.Service" Then Return True
                                                                                 If sslPolicyErrors = Net.Security.SslPolicyErrors.None Then Return True
                                                                                 Return False

                                                                             End Function
        'Dim usdcCoin = New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xA0b86991c6218b36c1d19D4a2e9Eb0cE3606eB48", .Decimals = 6, .isBBNetwork = False, .Network = "ETH"}
        'Dim bbUsdcCoin = New CryptoCoin With {.CoinCode = "BBUSDC", .ContractAddress = "0x80550395B8bD32D1B34dc1Bdf3429D28Fe8c645d", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        'Dim bbUsdtCoin = New CryptoCoin With {.CoinCode = "BBUSDT", .ContractAddress = "0x5B1871cF72b58495425316EaD58Dce5eb769b15F", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        'Dim bbBtcCoin = New CryptoCoin With {.CoinCode = "BBBTC", .ContractAddress = "0x53ffddb1b319A90e14b791d18f4CFfFB3AAdCd39", .Decimals = 8, .isBBNetwork = True, .Network = "BB"}
        'Dim bbEthCoin = New CryptoCoin With {.CoinCode = "BBETH", .ContractAddress = "0x25C48a1ebB90eA1817E4494f9E29640cB7444973", .Decimals = 18, .isBBNetwork = True, .Network = "BB"}
        'Dim bbWattCoin = New CryptoCoin With {.CoinCode = "BBWATT", .ContractAddress = "0x2b254dCc310F56871D44ABB976a4fA1725Eb4920", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        'Dim bbWCRCoin = New CryptoCoin With {.CoinCode = "BBWCR", .ContractAddress = "0x0787E22BE9Dece0E6E128FE5be6455A1D526573f", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        'Dim bbDogeCoin = New CryptoCoin With {.CoinCode = "BBDOGE", .ContractAddress = "0x32D3D41e690F73BeF386ebE5bb706755A39A80b8", .Decimals = 8, .isBBNetwork = True, .Network = "BB"}
        'Dim bbWBtcCoin = New CryptoCoin With {.CoinCode = "BBWBTC", .ContractAddress = "0x9cc52d4D3BEb154d6B012F2a7f0561346FF91a58", .Decimals = 8, .isBBNetwork = True, .Network = "BB"}
        'Dim bbEtcCoin = New CryptoCoin With {.CoinCode = "BBETC", .ContractAddress = "0x8f0a5edc05ae3fBDAdE53dA64C54E3d0DC1b994a", .Decimals = 8, .isBBNetwork = True, .Network = "BB"}
        'Dim bbLtcCoin = New CryptoCoin With {.CoinCode = "BBLTC", .ContractAddress = "0x5ABef7a5507667100bb11770988D9A1c5254607B", .Decimals = 8, .isBBNetwork = True, .Network = "BB"}
        'Dim bbWCPCoin = New CryptoCoin With {.CoinCode = "BBWCP", .ContractAddress = "0xc993608479e9c3ea6ff9d907685f55f97483bd6c", .Decimals = 6, .isBBNetwork = True, .Network = "BB"}
        'Dim bbZilCoin = New CryptoCoin With {.CoinCode = "BBZIL", .ContractAddress = "0xCA91544B01A8Df27aaF460b96A6F15E0Af26dd9E", .Decimals = 12, .isBBNetwork = True, .Network = "BB"}

        Dim coins = Await CommonHandlerBase.GetCoinList()
        Dim frm As New frmRefund
        frm.cboCoin.Items.AddRange(coins.Where(Function(x) x.isbbEthBlockchain).Select(Function(y) y.CoinCode).ToArray)
        If frm.ShowDialog() = DialogResult.OK Then
            Dim coin As CryptoCoin
            Dim address As String
            Dim amount As Decimal
            If String.IsNullOrEmpty(frm.TxID) Then
                coin = coins.FindCoin(frm.Coin, "BB")
                address = frm.Address
                amount = frm.Amount
            Else
                Dim acc As BBAccessor = GlobalStaffingCrypto.Crypto.ResolveChainAccessor(New CryptoCoin() With {.Network = CryptoCoin.NetworkBB})
                Dim tx = Await acc.GetEth.GetTransactionWithLogs(frm.TxID)
                If tx Is Nothing Then
                    MsgBox("Failed to find requested transaction with hash " & frm.TxID, MsgBoxStyle.Critical)
                    Return
                End If
                coin = coins.FirstOrDefault(Function(x) x.ContractAddress.ToLower = tx._to.ToLower AndAlso x.isBBNetwork)
                Dim ev = tx.transferEvents.First().Event
                If ev.To.ToLower <> HandlerBase.bbWalletAddress.ToLower Then
                    MsgBox("Requested transaction was sending coins to wrong address. Cannot to refund.", MsgBoxStyle.Critical)
                    Return
                End If
                address = ev.From
                amount = CDec(ev.Value) / CDec(Math.Pow(10, coin.Decimals))
            End If
            Dim bal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(HandlerBase.bbWalletAddress, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
            If bal >= frm.Amount Then
                Dim TE = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(HandlerBase.bbWalletAddress, HandlerBase.bbWalletPrivateKey, Nothing, address, coin, amount * CDec(Math.Pow(10, coin.Decimals)), "fast", Nothing).ConfigureAwait(False)
<<<<<<< .mine
                While TE?.SignStatus <> eSignTransactionStatus.FullSigned
                    TE = Await GlobalStaffingCrypto.Crypto.SignTransaction(coin, HandlerBase.bbWalletPrivateKey, TE).ConfigureAwait(False)
                End While
||||||| .r9105
=======
                If TE.SignStatus <> eSignTransactionStatus.FullSigned Then
                    TE = Await GlobalStaffingCrypto.Crypto.SignTransaction(coin, HandlerBase.bbWalletPrivateKey, TE).ConfigureAwait(False)
                End If
>>>>>>> .r9469
                If Not String.IsNullOrEmpty(TE?.TxID) Then
                    TE = Await GlobalStaffingCrypto.Crypto.SendTransaction(coin, HandlerBase.bbWalletPrivateKey, TE).ConfigureAwait(False)
                    Dim status = (Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(TE, HandlerBase.bbWalletPrivateKey, coin).ConfigureAwait(False)).Status
                    While status = eTransactionStatus.Processing
                        Await Task.Delay(2000).ConfigureAwait(False)
                        status = (Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(TE, HandlerBase.bbWalletPrivateKey, coin).ConfigureAwait(False)).Status
                    End While
                    If status = eTransactionStatus.Complete Then
                        MsgBox("Success: " & TE.TxID, MsgBoxStyle.Information)
                    Else
                        MsgBox("Refund BB failed", MsgBoxStyle.Critical)
                    End If
                End If
            Else
                MsgBox("Refund BB failed. Not enough balance on bb burn wallet", MsgBoxStyle.Critical)
            End If
        End If
    End Sub

    Private Async Sub btnReplenishGas_Click(sender As Object, e As EventArgs) Handles btnReplenishGas.Click
        Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12
        Dim CN As New SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings("db").ConnectionString)
        System.Net.ServicePointManager.ServerCertificateValidationCallback = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors)
                                                                                 If certificate.Issuer = "CN=TokensExchange.Service" Then Return True
                                                                                 If sslPolicyErrors = Net.Security.SslPolicyErrors.None Then Return True
                                                                                 Return False

                                                                             End Function
        Try
            Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.GasPriceHandler))

            Dim coin As New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18, .Network = "ETH"}
            Dim frm As New BurnMintForm
            frm.Text = "Replenish Gas"
            frm.btnAction.Text = "Replenish"
            frm.cboCoin.Items.Clear()
            frm.cboCoin.Items.Add("ETH")
            frm.cboCoin.SelectedIndex = 0
            frm.cboCoin.Enabled = False
            If frm.ShowDialog() = DialogResult.OK Then
                Dim keyID = "ySgbFu4yoOOYSKN+IwmHUsbDUljH8IVeYpIxC0MFzV+PYzn+rGQ2/iwiEow3nDmPtySY/diQ862mtDGwoLN03iv+2CxX3aDxNerhovjE2tahjTjNkUM7EEaztuHtelB1yVlFQ/JH8TsjwxdQQ9WE7xbd9D8vhjoApAw0dtbAHOY="

                Dim toAddress = frm.txtAddress.Text
                Dim amount As Decimal = Decimal.Parse(frm.txtAmount.Text)
                Dim coinAmount As Decimal = amount * CDec(Math.Pow(10, coin.Decimals))
                Dim pK = Await Common.GetVaultStringAsync(keyID).ConfigureAwait(False)
                Dim sK As String = Nothing
                Dim from = EthBase.GetWalletAddress(pK)
                Dim te = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(from, pK, sK, toAddress,
                                              coin, coinAmount, "fastest", Nothing).ConfigureAwait(False)
                Dim result = Await GlobalStaffingCrypto.Crypto.SendTransaction(coin, pK, te).ConfigureAwait(False)
                result.ToString()
            End If
        Catch ex As Exception
            ex.ToString()
        End Try

    End Sub

    Private Sub Button8_Click(sender As Object, e As EventArgs) Handles Button8.Click
        Dim email As String = "alex@cochainou.com"
        Dim api As String = "23043d3a42e51f17d315ff2faf75f98e6f8d6"
        Dim accountID As String = ""

        Dim ser As Web.Script.Serialization.JavaScriptSerializer = New Web.Script.Serialization.JavaScriptSerializer()
        Dim wc As Net.WebClient

        If accountID = "" Then
            wc = New Net.WebClient
            wc.Headers(Net.HttpRequestHeader.ContentType) = "application/json"
            wc.Headers.Add("X-Auth-Key", api)
            wc.Headers.Add("X-Auth-Email", email)
            wc.Headers.Add(Net.HttpRequestHeader.UserAgent, "BBA")

            Dim wresult As String = wc.DownloadString("https://api.cloudflare.com/client/v4/accounts")
            Dim o As Object = ser.DeserializeObject(wresult)
            If TypeOf o Is Generic.Dictionary(Of String, Object) Then
                If CType(o, Generic.Dictionary(Of String, Object))("success") = "true" Then
                    Dim result As Object() = CType(o, Generic.Dictionary(Of String, Object))("result")
                    If result.Count > 0 Then
                        accountID = result(0)("id")
                    End If
                End If
            End If
        End If
    End Sub

    Private Async Function MigrateFromWyre() As Task
        Dim CN = Biz.DbConnectionFactory.CreateConnection()
        Dim log = Biz.Services.ServiceFactory.GetService(Of ILogger)()
        Dim cs = Biz.Services.ServiceFactory.GetCustomerService()
        Dim allCustomers = cs.GetAll()
        _allCoins = Await SessionBasket.AllCoins().ConfigureAwait(False)
        Dim sbMigrations = New StringBuilder()

        For Each c In allCustomers
            SessionBasket.Apps(c.ID) = Nothing
            Dim apps = SessionBasket.Apps(c.ID).Select().Select(Function(x) New CustomerApp(x, "")).ToList()
            For Each app In apps
                If app.Provider <> eNetworkProvider.Wyre OrElse String.IsNullOrEmpty(app.ProviderData) Then Continue For

                If app.Network <> "BTC" AndAlso app.Network <> "ETH" Then Continue For

                Dim pl = DbAccess.ParametersList.Create("cid", app.customerID) _
                    .Add("a", app.bankID) _
                    .Add("c", app.bankName) _
                    .Add("p", 1)
                Dim dt = Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "SELECT * FROM ftAvailableBalanace (@cid, @a, 0, @c, @p)", pl).ConfigureAwait(False)
                Dim dbAmountBefore = Common.ConvertDecimal(dt.Rows(0)("amountCoin"))

                If String.IsNullOrEmpty(app.bbWallet) AndAlso dbAmountBefore <> 0 Then
                    log.Info("", $"Not a bb wallet with balance. {app.ID}")
                End If

                Dim wallets = Await WalletPoolMgr.GetWalletsV2Async(New CryptoCoin With {.CoinCode = app.bankName, .Network = app.Network}, Nothing).ConfigureAwait(False)
                Dim w = wallets.First()
                'Dim w = New WalletBasket With {.Wallet = New NewWallet With {.address = $"TEST-{app.ID}", .network = app.Network}, .EncodedKey = "TEST"}

                Await CloneCustomerApp(app, w.Address, w.EncodedKey)
                log.Info("MigrateFromWyre", $"{app.bankID} -> {w.Address}")
                sbMigrations.AppendLine($"{app.bankID} -> {w.Address}")

                pl = DbAccess.ParametersList.Create("cid", app.customerID) _
                    .Add("a", w.Address) _
                    .Add("c", app.bankName) _
                    .Add("p", 1)
                dt = Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "SELECT * FROM ftAvailableBalanace (@cid, @a, 0, @c, @p)", pl).ConfigureAwait(False)
                Dim dbAmountAfter = Common.ConvertDecimal(dt.Rows(0)("amountCoin"))

                If dbAmountBefore <> dbAmountAfter Then
                    log.Info("", "error")
                End If

                'Await CreateArchiveTx(app, w.Address, dbAmount).ConfigureAwait(False)
            Next
        Next
        log.Info($"CreatedMigrations{Environment.NewLine}", sbMigrations.ToString())
    End Function

    Private Async Function CloneCustomerApp(app As CustomerApp, newAddress As String, secretKeyId As String) As Task
        Dim CN = Biz.DbConnectionFactory.CreateConnection()

        Dim dsProfiles = Await SessionBasket.ProfilesForCustomerAsync(app.customerID).ConfigureAwait(False)
        Dim p = dsProfiles.Tables(0).Select("incomingTransfer=1", "id").Select(Function(x) New DestinationProfile(x)).First()
        Dim coin = _allCoins.FindCoin(app.bankName, app.Network)


        Dim sql = "
DECLARE @newId INT
    ,@balance decimal(38,18)
    ,@fromAmount decimal(38,18)
    ,@toAmount decimal(38,18)
    ,@id INT = -1;

BEGIN TRANSACTION

BEGIN TRY

--update FromWallet for pending transactions
UPDATE dbo.transactions SET fromWallet=@newAddress WHERE fromWallet=@oldWallet AND customerID=@custId AND (confirmStatus=1 OR (confirmStatus=6 AND exchangeTicketID IS NULL));

--don't use v2 here
SELECT @balance = b.amountCoin FROM ftAvailableBalanace (@custId, @oldWallet, 0, @coinCode, 1) b;

--create App
INSERT INTO dbo.customerApp
(
    customerID,
    name,
    exchangeID,
    apiKey,
    secretKeyID,
    signerKeyID,
    bankID,
    bankName,
    plaidID,
    cardExternalID,
    wyreUserID,
    autoReplinish,
    createDate,
    deleteDate,
    updateDate,
    updateBy,
    locked,
    lockedType,
    investTypeID,
    investAccountID,
    investAccessKey,
    investSecretKeyID,
    investUsername,
    investPassword,
    proxyID,
    groupID,
    archiveDate,
    archiveScanDate,
    archiveLastTransferDate,
    recreateInterval,
    recreateCheckDate,
    lastBlock,
    autoReplinishMinTrigger,
    autoReplinishAmount,
    multisig,
    useIntermediate,
    clearGas,
    tag,
    network,
    bbWallet,
    bbSecretKeyID,
    secretKeyExposedDate,
    secretKeyExposedBy,
    forwardToGroupID,
    providerId,
    providerData
)
SELECT a.customerID,
       a.name,
       a.exchangeID,
       a.apiKey,
       @secretKeyId,
       a.signerKeyID,
       @newAddress,
       a.bankName,
       a.plaidID,
       a.cardExternalID,
       a.wyreUserID,
       a.autoReplinish,
       GETDATE(),
       a.deleteDate,
       null,
       null,
       a.locked,
       a.lockedType,
       a.investTypeID,
       a.investAccountID,
       a.investAccessKey,
       a.investSecretKeyID,
       a.investUsername,
       a.investPassword,
       a.proxyID,
       a.groupID,
       a.archiveDate,
       a.archiveScanDate,
       a.archiveLastTransferDate,
       a.recreateInterval,
       a.recreateCheckDate,
       a.lastBlock,
       a.autoReplinishMinTrigger,
       a.autoReplinishAmount,
       a.multisig,
       a.useIntermediate,
       a.clearGas,
       a.tag,
       a.network,
       a.bbWallet,
       a.bbSecretKeyID,
       a.secretKeyExposedDate,
       a.secretKeyExposedBy,
       a.forwardToGroupID,
       0,
       null FROM dbo.customerApp a
WHERE a.id = @appId;

SELECT @newId = SCOPE_IDENTITY();

--redirect Nft to a new app
UPDATE dbo.customerNft SET depositAppID=@newId WHERE depositAppID=@appId;

if @balance <> 0
BEGIN
    select @fromAmount = @balance, @toAmount = @balance
    EXEC dbo.spSaveTransaction @id=@id, @customerID=@customerID, @createBy=@createBy, @confirmStatus=@confirmStatus, @confirmDate=@confirmDate, @fromWallet=@fromWallet, @toWallet=@toWallet, @fromCoinCode=@fromCoinCode, @toCoinCode=@toCoinCode, @fromAmount=@fromAmount, @toAmount=@toAmount, @txID=@txID, @type=@type, @destinationProfileID=@destinationProfileID, @fromAmountFiat=@fromAmountFiat, @toAmountFiat=@toAmountFiat, @transactionSpeeed=@transactionSpeeed, @fromWalletBB=@fromWalletBB, @toWalletBB=@toWalletBB
END

--mark app archived
UPDATE dbo.customerApp SET archiveDate = GETDATE() WHERE id = @appId;

COMMIT
END TRY
BEGIN CATCH
    ROLLBACK
    RAISERROR (15600, -1, -1, 'SAVE ERROR');
END CATCH
"

        Dim pl = DbAccess.ParametersList.Create("appId", app.ID) _
            .Add("newAddress", newAddress) _
            .Add("secretKeyId", secretKeyId) _
            .Add("oldWallet", app.bankID) _
            .Add("custId", app.customerID) _
            .Add("coinCode", app.bankName) _
            .Add("@customerID", app.customerID) _
            .Add("@createBy", DBNull.Value) _
            .Add("@confirmStatus", eTransactionStatus.Complete) _
            .Add("@confirmDate", Now) _
            .Add("@fromWallet", app.bankID) _
            .Add("@toWallet", newAddress) _
            .Add("@fromCoinCode", coin.CoinCode) _
            .Add("@toCoinCode", coin.CoinCode) _
            .Add("@txID", "archive transfer") _
            .Add("@type", eTransactionType.Transfer) _
            .Add("@destinationProfileID", p.ID) _
            .Add("@fromAmountFiat", 0) _
            .Add("@toAmountFiat", 0) _
            .Add("@transactionSpeeed", eTransferSpeed.Fast) _
            .Add("@fromWalletBB", app.bbWallet) _
            .Add("@toWalletBB", app.bbWallet)
        '.Add("@fromAmount", amount) _

        Await GlobalStaffing.DB.ExecuteNonQueryAsync(CN, sql, pl).ConfigureAwait(False)
    End Function

    Private Async Sub btnMoveReserves_Click(sender As Object, e As EventArgs) Handles btnMoveReserves.Click
        Dim frm = New MigrateCustomerFromWyre()
        frm.ShowDialog()
        'Await MigrateFromWyre()
    End Sub

    Private Sub btnMassiveMove_Click(sender As Object, e As EventArgs) Handles btnMassiveMove.Click
        Dim frm = New frmMassiveMove()
        frm.ShowDialog()
    End Sub

    Private Sub Form1_Closing(sender As Object, e As CancelEventArgs) Handles Me.Closing
        'TransactionProcessor.ExitRequested = True
    End Sub

    Private Sub btnSetExchangeTaskState_Click(sender As Object, e As EventArgs) Handles btnSetExchangeTaskState.Click
        Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12
        System.Net.ServicePointManager.ServerCertificateValidationCallback = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors)
                                                                                 If certificate.Issuer = "CN=TokensExchange.Service" Then Return True
                                                                                 If sslPolicyErrors = Net.Security.SslPolicyErrors.None Then Return True
                                                                                 Return False

                                                                             End Function
        Dim frm = New frmSetExchangeTaskState()
        If frm.ShowDialog() = DialogResult.OK Then
            Dim client As New ExchangeService.TokensExchangeServiceClient()
            Dim req As New ExchangeService.SetExchangeTaskStatusRequest
            req.ExchangeTaskId = frm.TaskID
            req.Status = frm.NewState
            Try
                client.SetExchangeTaskStatus(req)
            Catch ex As Exception
                ex.ToString()
            End Try
        End If

    End Sub

    Private Async Sub btnSendTransaction_Click(sender As Object, e As EventArgs) Handles btnSendTransaction.Click
        Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12
        System.Net.ServicePointManager.ServerCertificateValidationCallback = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors)
                                                                                 If certificate.Issuer = "CN=TokensExchange.Service" Then Return True
                                                                                 If sslPolicyErrors = Net.Security.SslPolicyErrors.None Then Return True
                                                                                 Return False

                                                                             End Function
        Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.GasPriceHandler)).ConfigureAwait(False)
        Using frm As New frmSend
            Dim coins = Await CommonHandlerBase.GetCoinList().ConfigureAwait(False)
            frm.cboCoin.Items.AddRange(coins.OrderBy(Function(x) x.Network).ThenBy(Function(x) x.CoinCode).Select(Function(y) $"{y.CoinCode} ({y.Network})").ToArray)
            If frm.ShowDialog() <> DialogResult.OK Then Return
            Dim coin As CryptoCoin = coins.FirstOrDefault(Function(x) frm.cboCoin.SelectedItem.ToString = $"{x.CoinCode} ({x.Network})")
            If coin Is Nothing Then
                MsgBox("Coin not found!", MsgBoxStyle.Exclamation)
                Return
            End If
            Dim keyID = frm.txtKeyID.Text
            Dim Address = frm.txtAddress.Text
            Dim Amount = Decimal.Parse(frm.txtAmount.Text) * CDec(Math.Pow(10, coin.Decimals))
            Try
                Dim pk = Await Common.GetVaultStringAsync(keyID).ConfigureAwait(False)
                Dim fa = GlobalStaffingCrypto.Crypto.GetWalletAddress(pk, coin)
                Dim te = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(fa, pk, Nothing, Address, coin, Amount, Nothing, Nothing).ConfigureAwait(False)
                If te.SignStatus <> eSignTransactionStatus.FullSigned Then te = Await GlobalStaffingCrypto.Crypto.SignTransaction(coin, pk, te).ConfigureAwait(False)
                te = Await GlobalStaffingCrypto.Crypto.SendTransaction(coin, pk, te).ConfigureAwait(False)
                If te.LastError IsNot Nothing Then Throw te.LastError
                MsgBox("Success: " & te.TxID, MsgBoxStyle.Information)
            Catch ex As Exception
                MsgBox(ex.ToString(), MsgBoxStyle.Exclamation)
            End Try

        End Using
    End Sub
End Class