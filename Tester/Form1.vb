Imports System.CodeDom
Imports System.ComponentModel
Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Diagnostics.Eventing
Imports System.Globalization
Imports System.IO
Imports System.Net
Imports System.Net.Http
Imports System.Numerics
Imports System.Runtime.InteropServices.ComTypes
Imports System.Security.Cryptography
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Web.ApplicationServices
Imports FxResources.System
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.BlockchainAccess.Bitcoin
Imports GlobalStaffingCrypto.BlockchainAccess.Ethereum
Imports GlobalStaffingCrypto.BlockchainAccess.Kaspa
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffingCrypto.ExchangeService
Imports GlobalStaffingCrypto.Models
Imports GlobalStaffingCrypto.Services
Imports GlobalStaffingService
Imports Kaspa
Imports KaspaClient
Imports NBitcoin.RPC
Imports Nethereum.Contracts.Standards.ERC1155.ContractDefinition
Imports Nethereum.Hex.HexConvertors.Extensions
Imports Nethereum.Hex.HexTypes
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq
Imports Org.BouncyCastle.Asn1
Imports Soss.Client
Imports VaultClient
Imports VaultClient.Vault
Imports ServiceFactory = GlobalStaffing.Biz.Services.ServiceFactory

Public Class Form1
    Private mainThread As Thread
    Private service As GlobalStaffingService.Service1
    Private _allCoins As List(Of CryptoCoin)
    Private Shared testing As Boolean = True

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
                                                                                 If certificate.GetSerialNumberString() = "7D8C36773FB8D18544D8C0B890DEAF7A" Then Return True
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
        Dim dogeCoin = New CryptoCoin With {.CoinCode = "DOGE", .ContractAddress = "", .Decimals = 8, .isBBNetwork = False, .Network = "DOGE"}
        Dim kdaCoin = New CryptoCoin With {.CoinCode = "KDA", .ContractAddress = "", .Decimals = 12, .isBBNetwork = False, .Network = "KDA"}
        Dim ltcCoin = New CryptoCoin With {.CoinCode = "LTC", .ContractAddress = "", .Decimals = 8, .isBBNetwork = False, .Network = "LTC"}
        Dim belCoin = New CryptoCoin With {.CoinCode = "BEL", .ContractAddress = "", .Decimals = 8, .isBBNetwork = False, .Network = "BEL"}
        HandlerBase.CN = New SqlClient.SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        'Await ReloadKaspaTransactions().ConfigureAwait(False)

        'Dim data = Await Common.SaveVaultStringAsync("This is the first string of the text saved into new client").ConfigureAwait(False)
        'Dim retText = Await Common.GetVaultStringAsync(data.EncodedKey).ConfigureAwait(False)
        ''IRt1aeQps0rCLGduYtsApa4nBreTLjxPBasTU5xSUrZSOxEFxzgRzxqkHfs2ffBTll1pfN8sKbsyHyF6FJPB2cBqFBVlObJAN9nE7e+afOSu5k8s5PwRSfkykEaabvfOtZlZNh5o/sMr56084xAJLQ==
        'retText.ToString()

        'Await MigrateFromBB().ConfigureAwait(False)
        'Dim nf = GasMgr.NetworkFeeV2(usdcCoin, eTransferSpeed.Urgent)
        'CustomerService.logData = New StringBuilder
        'GlobalStaffing.Biz.Services.ServiceFactory.GetCustomerService().GetAll()
        'Dim analyze = CustomerService.logData.ToString()
        'GlobalStaffing.Biz.Services.ServiceFactory.GetCustomerService().ClearCache()
        'CustomerService.logData = New StringBuilder
        'Dim cl = CommonHandlerBase.CachedCustomers
        'Dim analyze2 = CustomerService.logData.ToString()
        'CustomerService.logData = Nothing
        'analyze.ToString()
        'analyze2.ToString()

        'Try
        '    Dim cfg1 = HandlerBase.GetReplenishmentConfig(eReplenishmentType.Regular, C:=Nothing)
        '    Dim cfg2 = HandlerBase.GetReplenishmentConfig(eReplenishmentType.Intermediate, C:=Nothing)
        '    Dim cs = Biz.Services.ServiceFactory.GetCustomerService()
        '    'Dim cList = Await cs.GetAllAsync().ConfigureAwait(False)
        '    'Dim C = cList.FirstOrDefault(Function(x) x.ID = 33)
        '    'Dim cfg3 = HandlerBase.GetReplenishmentConfig(eReplenishmentType.Reserve, C, C.Apps.FirstOrDefault())
        '    Dim ds = Await cs.GetAllDSAsync().ConfigureAwait(False)
        '    Dim h = New PendingTransactionHandler()
        '    h.Init(ds.Tables(0).Select("id=33").First)
        '    Dim cfg3 = h.GetReplenishmentConfig(eReplenishmentType.Regular, h.CheckingWallet)
        '    Await ReplenishmentHandler.ReplenishGasIfNeeded(h.Customer.themeURL, Nothing, 0, 0, 0, cfg3, h.IncomingAddress, h.FiatCode, 0, usdcCoin, h.IncomingAddress, False).ConfigureAwait(False)
        'Catch ex As Exception
        '    ex.ToString()
        'End Try

        'Await ReloadKaspaTransactions().ConfigureAwait(False)

        'Dim h = New IncomingHandler
        'Dim b = New IncomingHandler.BlockchainInfo() With {
        '    .Network = "ETH",
        '    .VariantID = 0
        '    }
        'Await h.GetAddressList().ConfigureAwait(False)
        'Dim n = 24427155
        'Await h.LookupNewTransactions(b, {usdcCoin}.ToList, n).ConfigureAwait(False)
        '        Dim tList = "a4330951118b948c414b695cfce3288e25d9333904946671ad79664a5e2bf02b
        '6f9039cb95ef3a46855e2ea0ae734e012cf9773775a6a9c2a2276c39ec55ab6b
        '88112347b0ba7b0dd66511ea8232e44b96b1c065cc9bbff2263e7b065734b7fe
        '300b2e126360d48f7787f0a271793ee7d7b6ab953b4c15bb4eee7f0ba69d86db
        'c26784b80caee6e5cd211bdddc7598e0c3716ceef4de7eb057db258c427041c0
        'fdd0f24ad8f0d4ac1d0446e1e23a32f14397e35cdf38986d1220657cd1bc17cb".Split({vbLf, vbCrLf}, StringSplitOptions.RemoveEmptyEntries).ToList()


        '        Await LoadKaspaTransactions(tList, kasCoin).ConfigureAwait(False)
        'Await KaspaTest().ConfigureAwait(False)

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

        'Await ReplenishmentTest().ConfigureAwait(False)

        Await ExecuteSteps(90009).ConfigureAwait(False)
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.LogArchivingHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.InvestHandler))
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
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.TransferRuleHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.CustomerClosingHandler))
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.TransactionDurationCheckHandler))
        'Await GlobalStaffingService.HandlerBase.RunAsync(GetType(GlobalStaffingService.BalanceTrackingHandler), 40)
        'Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.IncomingHandler)).ConfigureAwait(False)
        Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.CommonIncomingTransactionHandler)).ConfigureAwait(False)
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

    Private Async Function TransferVaultData() As Task
        Dim pass = Encryptor.DecryptString128Bit("1U72eFBoud393zKj62ZhWQ==", Common.Key)
        Dim vaultFrom = New DataManager("TransferData") With {
                    .AccessKey = "Lp+G0JxxG6TpdBlT4bYxdbXe9Uwt4vyzDEHB3jGD5+u9YEVMnK7Jgn+11wcM6K3Lyw+gCpX6dhk3yQK6+e3kWQ==",
                    .Username = "globalStaffing",
                    .Password = "w8Bt4!2jh"}

        Dim vaultTo = New DataManager("TransferData") With {
                    .AccessKey = "kYfe0i/xVwLfGRN9LbQ6h83VASfjqI+eWu0rE4WsiAnDZd9GM2rmNiI24NKRTSIXixHAIFhtGcAIf5EWd8pDiA==",
                    .Username = "miningcore",
                    .Password = "w6U4YCb~A^"}
        Dim DT = Await GlobalStaffing.DB.ExecuteTextDTAsync(HandlerBase.CN, "select * from users", {}).ConfigureAwait(False)
        Dim users = DT.Select().Select(Function(x) New With {.id = x("id"), .twoFactorKeyID = x("twoFactorKeyID"), .SecretQuestionsID = x("secretQuestionsID")}).ToList()
        For Each U In users
            Dim needToSave = False
            If Not String.IsNullOrEmpty(U.twoFactorKeyID.ToString()) Then
                Dim newID = Await CopyVaultData(U.twoFactorKeyID.ToString, vaultFrom, vaultTo).ConfigureAwait(False)
                U.twoFactorKeyID = newID
                needToSave = True
            End If
            If Not String.IsNullOrEmpty(U.SecretQuestionsID.ToString()) Then
                Dim newID = Await CopyVaultData(U.SecretQuestionsID.ToString, vaultFrom, vaultTo).ConfigureAwait(False)
                U.SecretQuestionsID = newID
                needToSave = True
            End If
            If needToSave Then
                Await GlobalStaffing.DB.ExecuteTextDTAsync(HandlerBase.CN, "update users set twoFactorKeyID=@id1, secretQuestionsID=@id2 where id=@id", {
                                                           New SqlParameter("@id", U.id),
                                                           New SqlParameter("@id1", If(String.IsNullOrEmpty(U.twoFactorKeyID), DBNull.Value, U.twoFactorKeyID)),
                                                           New SqlParameter("@id2", If(String.IsNullOrEmpty(U.SecretQuestionsID), DBNull.Value, U.SecretQuestionsID))}).ConfigureAwait(False)
            End If
        Next
    End Function

    Private Async Function CopyVaultData(keyID As String, vaultFrom As DataManager, vaultTo As DataManager) As Task(Of String)
        Dim sKey = New StorageKey(keyID)
        Dim data = Await vaultFrom.GetStringAsync(sKey).ConfigureAwait(False)
        Dim res = Await vaultTo.AddStringAsync(data, Date.MinValue, eTimeLimitType.NoLimit)
        Return res.EncodedKey
    End Function

    Private Async Function MigrateFromBB() As Task
        Try
            Await GlobalStaffingService.CommonHandlerBase.RunAsync(GetType(GlobalStaffingService.GasPriceHandler)).ConfigureAwait(False)

            Dim customersToMigrate = {346}
            Dim cl = String.Join(",", customersToMigrate)
            Dim pList As New List(Of SqlParameter) From
            {
                New SqlParameter("@ids", cl),
                New SqlParameter("@getall", 0)
            }
            Dim dsCust As DataSet = Await GlobalStaffing.DB.ExecuteDSAsyncV2(HandlerBase.CN, "spGetCustomers", pList.ToArray()).ConfigureAwait(False)
            dsCust.Relations.Add(New DataRelation("CustomerCoins", dsCust.Tables(0).Columns("id"), dsCust.Tables(1).Columns("customerID")))
            dsCust.Relations.Add(New DataRelation("CustomerAccounts", dsCust.Tables(0).Columns("id"), dsCust.Tables(2).Columns("customerID")))
            dsCust.Relations.Add(New DataRelation("LastBlocks", dsCust.Tables(0).Columns("id"), dsCust.Tables(4).Columns("customerID")))
            Dim filter As String = ""
            For Each cRow In dsCust.Tables(0).Select(filter)
                Await MigrateCustomerFromBB(cRow).ConfigureAwait(False)
            Next

        Catch ex As Exception
            ex.ToString()
        End Try
    End Function

    Private Async Function MigrateCustomerFromBB(cRow As DataRow) As Task
        Try
            Dim CustomerID = Common.ConvertInteger(cRow("id"))
            Dim cacheApps As NamedCache = CacheFactory.GetCache(SessionBasket.CacheNameApps)
            cacheApps.Remove("Apps" & CustomerID)
            Dim cachePlaids As NamedCache = CacheFactory.GetCache(SessionBasket.CacheNamePlaids)
            cachePlaids.Remove("Plaids" & CustomerID)

            Dim dsPlaids = GlobalStaffing.SessionBasket.Plaids(CustomerID)
            Dim Plaids = dsPlaids.Tables(1).Select.Select(Function(x) New PlaidAccount(x)).ToList()

            Dim filter As String = "bbWallet is not null and isnull(coldstorageid,'')='' and isnull(bankName,'')<>''"
            Dim Apps = SessionBasket.Apps(CustomerID).Select(filter).Select(Function(x) New CustomerApp(x, "")).ToList()

            Dim Coins = cRow.GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals"))), .Network = Row("network").ToString, .isCredit = GlobalStaffing.Common.ConvertBoolean(Row("isCredit")), .creditCustomerID = GlobalStaffing.Common.ConvertInteger(Row("creditCustomerID"))}).ToList()

            Dim Wallets = cRow.GetChildRows("CustomerAccounts").Select(Function(Row) New CustomerAccount(Row, Apps, Plaids)).ToList()

            Dim Theme = SessionBasket.CurrentTheme(cRow("themeURL"))

            For Each A In Apps
                Await UpdateCustomerApp(A, {New SqlParameter("@apiKey", "Migrating from BB")}).ConfigureAwait(False)
                Dim B As WalletBasket = Nothing
                Dim coin = Coins.FindCoin(A.bankName, A.Network)
                If coin Is Nothing Then Throw New Exception($"Coin {A.bankName}({A.Network}) not found")
                Dim bbCoin = Coins.FindCoin(A.bbCoinCode, "BB")
                If bbCoin Is Nothing Then Throw New Exception($"Coin {A.bbCoinCode}(BB) not found")
                Dim extData = New ExtData With {.ThemeId = Common.ConvertInteger(cRow("themeID"))}
                If A.lockedType = eAppLockType.SubApp Then
                    B = New WalletBasket() With {.CreateDate = Now}
                    B.Wallet = Await GlobalStaffingCrypto.Crypto.CreateWallet(coin, Nothing, extData).ConfigureAwait(False)
                    Dim key1 As VaultClient.IStorageKey = Await Common.SaveVaultStringAsync(B.Wallet.privateKey).ConfigureAwait(False)
                    B.EncodedKey = key1.EncodedKey
                End If
                Dim newApp = A.Clone(B)
                newApp.bbWallet = Nothing
                newApp.bbSecretKeyID = Nothing
                Dim replW = If(coin.isEthBlockchain, Theme.ethReplenishAddress, If(coin.isTronBlockchain, Theme.trxReplenishAddress, Nothing))
                Dim replPK = If(coin.isEthBlockchain, Theme.ethReplenishKey, If(coin.isTronBlockchain, Theme.trxReplenishKey, Nothing))
                Dim bal = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(newApp.bankID, coin, 0, extData).ConfigureAwait(False)
                If bal > 0 Then
                    Dim pool = Await ReservePoolMgr.LoadReservePoolByIdNoCacheAsync(Common.ConvertInteger(cRow("reserveID"))).ConfigureAwait(False)
                    Dim w = pool.Wallets.FirstOrDefault(Function(x) x.network.ToLower = coin.Network.ToLower AndAlso x.coinCode.ToLower = coin.CoinCode.ToLower AndAlso x.Preferred)
                    If w Is Nothing Then Throw New Exception($"Reserve wallet {coin.CoinCode}({coin.Network}) not found")
                    Dim te = Await SendAsync(coin, newApp.bankID, newApp.SecretKey, w.address, bal, replW, replPK, extData).ConfigureAwait(False)
                    Dim status = Await WaitTransaction(te, coin, extData).ConfigureAwait(False)
                    If status <> eTransactionStatus.Complete Then
                        Throw New Exception($"Send transaction failed on clearing {newApp.bankID}")
                    End If
                End If
                bal = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(A.bbWallet, bbCoin, 0, extData).ConfigureAwait(False)
                Dim decBal = CDec(bal / New BigInteger(Math.Pow(10, bbCoin.Decimals)))
                If bal > 0 Then
                    If coin.isEthBlockchain Then
                        replW = Theme.ethReplenishAddressReserve
                        replPK = Theme.ethReplenishKeyReserve
                    End If
                    Dim pool = Await ReservePoolMgr.LoadReservePoolByIdNoCacheAsync(Common.ConvertInteger(cRow("reserveID"))).ConfigureAwait(False)
                    Dim w = pool.Wallets.FirstOrDefault(Function(x) x.network.ToLower = coin.Network.ToLower AndAlso x.coinCode.ToLower = coin.CoinCode.ToLower AndAlso x.Balance >= decBal)
                    If w Is Nothing Then Throw New Exception($"Reserve wallet {coin.CoinCode}({coin.Network}) with balance enough not found")
                    Dim te = Await SendAsync(coin, w.address, w.PrivateKey, newApp.bankID, bal, replW, replPK, extData).ConfigureAwait(False)
                    Dim status = Await WaitTransaction(te, coin, extData).ConfigureAwait(False)
                    If status <> eTransactionStatus.Complete Then
                        Throw New Exception($"Send transaction failed on filling {newApp.bankID}")
                    End If
                End If

                Await SaveCustomerApp(newApp).ConfigureAwait(False)
                Await MarkDeletedCustomerApp(A).ConfigureAwait(False)
            Next

        Catch ex As Exception
            ex.ToString()
        End Try
    End Function

    Private Shared Async Function SendAsync(coin As CryptoCoin, fromAddress As String, privateKey As String, toAddress As String, amount As BigInteger, Optional replenishWallet As String = Nothing, Optional replenishPK As String = Nothing, Optional extData As ExtData = Nothing) As Task(Of TransferEvent)
        If testing Then
            Dim txid As String
            Select Case coin.Network.ToLower
                Case "eth"
                    txid = "0x3fe4f31e761f9f40acc4dfa2b2efb013680d047b087c950e1c139b6c39f759f6"
                Case "btc"
                    txid = "dc4f6103f924b91e79a4c23ddaa5fedcbdafcfd98806c3e72953fb7b31a91fae"
                Case Else
                    txid = Nothing
            End Select
            Return New TransferEvent(coin, TxID:=txid)
        End If
        If Not coin.IsNative() AndAlso Not String.IsNullOrEmpty(replenishWallet) AndAlso Not String.IsNullOrEmpty(replenishPK) Then
            Dim gasCoin = (Await CommonHandlerBase.GetCoinList().ConfigureAwait(False)).First(Function(x) x.IsNative AndAlso x.Network.ToLower = coin.Network.ToLower)
            Dim bal = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(fromAddress, gasCoin).ConfigureAwait(False)
            Dim p = GasMgr.NetworkFeeV2(coin, eTransferSpeed.Fast)
            Dim fiatBal = Await CoinRates.ConvertAmountAsync(gasCoin.CoinCode, "USD", CDec(bal / New BigInteger(Math.Pow(10, gasCoin.Decimals)))).ConfigureAwait(False)
            If fiatBal < 2 * p Then
                Dim replAmount = Await CoinRates.ConvertAmountAsync("USD", gasCoin.CoinCode, p).ConfigureAwait(False)
                Dim teGas = Await SendAsync(gasCoin, replenishWallet, replenishPK, fromAddress, replAmount, extData:=extData).ConfigureAwait(False)
                Dim status As eTransactionStatus = Await WaitTransaction(teGas, gasCoin, extData).ConfigureAwait(False)

                If status <> eTransactionStatus.Complete Then
                    Throw New Exception("Gas replenishment failed")
                End If

            End If
        End If

        Dim te = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(fromAddress, privateKey, Nothing, toAddress, coin, amount, "fast", Nothing, extData:=extData, allowDecreaseAmount:=True).ConfigureAwait(False)
        If te.SignStatus <> eSignTransactionStatus.FullSigned Then
            te = Await GlobalStaffingCrypto.Crypto.SignTransaction(coin, privateKey, te, extData).ConfigureAwait(False)
        End If
        te = Await GlobalStaffingCrypto.Crypto.SendTransaction(coin, privateKey, te, extData).ConfigureAwait(False)
        Return te
    End Function

    Private Shared Async Function WaitTransaction(teGas As TransferEvent, gasCoin As CryptoCoin, extData As ExtData) As Task(Of eTransactionStatus)
        Dim status = eTransactionStatus.Pending
        While Not String.IsNullOrEmpty(teGas.TxID) AndAlso status <> eTransactionStatus.Complete AndAlso status <> eTransactionStatus.Cancelled
            Dim bd = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(teGas.TxID, gasCoin, extData).ConfigureAwait(False)
            If bd.blockNum = 0 Then
                Await Task.Delay(250).ConfigureAwait(False)
                status = bd.ConfirmStatus
            Else
                status = bd.ConfirmStatus
                If status <> eTransactionStatus.Cancelled Then status = eTransactionStatus.Complete
            End If
        End While

        Return status
    End Function

    Private Async Function MarkDeletedCustomerApp(A As CustomerApp) As Task
        Dim pl As New List(Of SqlParameter) From
        {
            New SqlParameter("@id", A.ID),
            New SqlParameter("@apiKey", If(Not String.IsNullOrEmpty(A.apiKey), A.apiKey, DBNull.Value))
        }
        'Dim DT = Await GlobalStaffing.DB.ExecuteTextDTAsync(HandlerBase.CN, "update customerApp set deleteDate=getdate(), apiKey=@apiKey where id=@id and deleteDate is null", pl.ToArray()).ConfigureAwait(False)
    End Function

    Private Async Function UpdateCustomerApp(A As CustomerApp, pList() As SqlParameter) As Task
        Dim pl As New List(Of SqlParameter) From
        {
            New SqlParameter("@id", A.ID),
            New SqlParameter("@customerID", A.customerID),
            New SqlParameter("@groupID", A.groupID)
        }
        pl.AddRange(pList)
        'Dim DT = Await GlobalStaffing.DB.ExecuteDTAsyncV2(HandlerBase.CN, "spSaveCustomerApp", pl.ToArray).ConfigureAwait(False)
    End Function

    Private Shared Async Function LoadLostTransaction(coin As CryptoCoin, txID As String) As Task
        Dim h = New IncomingHandler()
        Dim bd = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(txID, coin).ConfigureAwait(False)
        Dim te = New TransferEvent(coin, bd)
        Dim bi = Await GlobalStaffingCrypto.Crypto.GetBlockInfo(coin.Network, bd.blockNum, "").ConfigureAwait(False)
        te.BlockDate = bi.BlockDate
        te.BlockHash = bi.BlockHash
        Await h.GetAddressList().ConfigureAwait(False)
        Await h.SaveTransferEvent(te).ConfigureAwait(False)
    End Function

    Private Shared Async Function ReloadKaspaTransactions() As Task
        Dim blkNum = 0L
        Try
            Dim CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim dt = Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "spGetAllWallets", {}).ConfigureAwait(False)
            Dim rows = dt.Select("bankName='KAS' and secretKeyID is not null")
            'Dim restUrl = "http://66.216.18.211:3200"
            Dim restUrl = "http://api.kaspa.org/"
            Dim handler As New Net.Http.HttpClientHandler With {
                .AutomaticDecompression = System.Net.DecompressionMethods.GZip Or System.Net.DecompressionMethods.Deflate
            }
            Dim _hc = New Net.Http.HttpClient(handler)

            Dim rc1 = New KaspaClient.CountClient(restUrl, _hc)
            Dim rc2 = New KaspaClient.TransactionsClient(restUrl, _hc)
            Dim rc3 = New KaspaClient.Client(restUrl, _hc)
            Dim output As New List(Of List(Of SqlParameter))
            For Each R As DataRow In rows
                Dim W = R("bankID").ToString()
                If W.StartsWith("kaspa:") = False Then Continue For
                Dim dt1 = Await GlobalStaffing.DB.ExecuteTextDTAsync(CN, $"select txID from transactions where type=1 and toWallet='{W}' and txID is not null", Nothing).ConfigureAwait(False)
                Dim existingTransactions = dt1.Select().Select(Function(x) x("txID").ToString()).ToList()
                Dim r1 = Await rc1.GetAsync(W).ConfigureAwait(False)
                Dim count = r1.Total
                Dim offset = 0
                While count > 0
                    Dim txList = (Await rc2.GetAsync(W, If(count > 500, 500, count), offset, "", PreviousOutpointLookupMode.Light).ConfigureAwait(False)).ToList()
                    offset += txList.Count
                    count -= txList.Count
                    For Each tx In txList
                        If tx.Outputs.FirstOrDefault(Function(x) x.Script_public_key_address = W) Is Nothing Then Continue For
                        If existingTransactions.Contains(tx.Hash) Then Continue For
                        existingTransactions.Add(tx.Hash)
                        Dim B = Await rc3.GetAsync(tx.Block_hash.First, False, False).ConfigureAwait(False)
                        blkNum = Math.Max(blkNum, CLng(B.VerboseData.BlueScore))
                        Dim from = New List(Of String)
                        If tx.Inputs IsNot Nothing Then
                            from.AddRange(tx.Inputs.Where(Function(x) Not String.IsNullOrEmpty(x.Previous_outpoint_address)).Select(Function(x) x.Previous_outpoint_address.ToLower).Distinct)
                        End If
                        Dim fromAddress = String.Join(",", from)
                        For Each O In tx.Outputs
                            If O.Script_public_key_address <> W Then Continue For

                            Dim pList As List(Of SqlParameter) = {
                            New SqlParameter("@amount", O.Amount),
                            New SqlParameter("@blockDate", New DateTime(#1/1/1970#.AddMilliseconds(tx.Block_time).Ticks, DateTimeKind.Utc).ToLocalTime()),
                            New SqlParameter("@blockNum", B.VerboseData.BlueScore),
                            New SqlParameter("@blockHash", tx.Block_hash),
                            New SqlParameter("@coinCode", "KAS"),
                            New SqlParameter("@network", "KAS"),
                            New SqlParameter("@fromAddress", fromAddress),
                            New SqlParameter("@gasLimit", 0L),
                            New SqlParameter("@gasPrice", 0L),
                            New SqlParameter("@nonce", 0L),
                            New SqlParameter("@toAddress", W),
                            New SqlParameter("@txID", tx.Hash),
                            New SqlParameter("@logIndex", O.Index),
                            New SqlParameter("@customerID", R("customerID"))
                            }.ToList()
                            output.Add(pList)
                        Next O
                    Next tx
                End While
            Next R
            For Each pList In output
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransferEvent", pList.ToArray()).ConfigureAwait(False)
            Next
        Catch ex As Exception
            ex.ToString()
        End Try
        blkNum.ToString()

    End Function

    Private Shared Async Function LoadKaspaTransactions(tList As List(Of String), kasCoin As CryptoCoin) As Task
        Dim h As New IncomingHandler()
        Dim b = New IncomingHandler.BlockchainInfo() With {
            .Network = "KAS",
            .VariantID = 0
            }
        Await h.GetAddressList().ConfigureAwait(False)

        Dim hc = New Net.Http.HttpClient()
        Dim reader = New System.Configuration.AppSettingsReader()
        Dim restUrl = reader.GetValue("KaspaRestUrl", "http://66.216.18.211:3200")
        Dim _rc = New KaspaClient.SearchClient(restUrl, hc)
        _rc.ReadResponseAsString = True
        Dim txs = Await _rc.PostAsync(Nothing, PreviousOutpointLookupMode.Light, Nothing, New TxSearch() With {.TransactionIds = tList}).ConfigureAwait(False)
        Dim blockHashes = txs.Select(Function(x) x.Block_hash.FirstOrDefault()).Distinct
        Dim nums As New HashSet(Of ULong)
        Dim _bc = New KaspaClient.Client(restUrl, hc)
        _bc.ReadResponseAsString = True
        For Each hash In blockHashes
            Dim bl = Await _bc.GetAsync(hash, False, False).ConfigureAwait(False)
            Dim ul As ULong
            ULong.TryParse(bl.Header.BlueScore, ul)
            If ul > 0 Then nums.Add(ul)
        Next
        For Each n In nums
            Await h.LookupNewTransactions(b, {kasCoin}.ToList, n).ConfigureAwait(False)
        Next
    End Function

    'Private Async Function ReplenishmentTest() As Task
    '    Try
    '        Dim C = CommonHandlerBase.CachedCustomers.FirstOrDefault(Function(x) x.ID = 59)
    '        If C Is Nothing Then Return
    '        Dim config As New ReplenishmentConfig With {.ReplenishmentType = eReplenishmentType.Regular}
    '        Dim T As New Transaction With {.id = -1}
    '        Dim toA = "0x588DA98d8EF09Fdfd39752B3e7B13990634a1933"
    '        Dim cList = Await CommonHandlerBase.GetCoinList().ConfigureAwait(False)
    '        Dim coin = cList.FindCoin("USDC", "ETH")
    '        Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(C.themeURL, T, 0, 0, 0, config, toA, C.fiatCode, BigInteger.Zero, coin, toA, False).ConfigureAwait(False)
    '        id.ToString()
    '    Catch ex As Exception
    '        ex.ToString()
    '    End Try
    'End Function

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
        Dim cs = Biz.Services.ServiceFactory.GetCustomerService()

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
        Dim cs = Biz.Services.ServiceFactory.GetCustomerService()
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

        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pl1.ToArray).ConfigureAwait(False)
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
        'Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerApp", pl.ToArray).ConfigureAwait(False)
        'A.ID = CInt(DT.Rows(0)("ID"))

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
                While TE?.SignStatus <> eSignTransactionStatus.FullSigned
                    TE = Await GlobalStaffingCrypto.Crypto.SignTransaction(coin, HandlerBase.bbWalletPrivateKey, TE).ConfigureAwait(False)
                End While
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

    Private Sub MoveVaultfor346()
        Dim data = "/TM/u4B+8o7afL3wIOjNjG8RGfzParXtz7vv7BAoYR3HQeQMyEwCIOmDXUbB3bj0gbUEIjtJAp0VJUIXul30ya7MY+tzRDLGq6IURCUNVDV7VFf0wfoEGUG/gckyYOYdYym33Cp3MHD/fXDnpiTfVA==
/v7WJaIb0ry5UgyckkOy9aolwBQ/PfiXvoDepO/7VyiE9GwAyN3yFoF/4e0Z3vLLAt/U7bUnQ4NEeBA5PjKXHSmxu+NJLocO+hcETLQ6C/kyzMZ6FEboxOFFPE339sbn4UBPi+bG95kgD8noT+Q5pg1/C2lTx/g8vitOUKG1lIw=
+fuSIhTDfFhJamNCfAt2fgTnJhHzmg6z39y4TpQdVnosOIpLqud7u6GSn/bX0AvqanPLf/+k1mPLZ/3TCiPiynNB68a6SCcR8w9dkgplAcRepcfxpzWsNzgooyJGmEH6Q7Or3r0ULp/omPeft+QxVQ==
+TI/C5dSIBjQjeQKm3yVe0proeyfVPdmY8T0yfyFVi15Q3cKlbgrxICUkaEaRyGS5qQ9JhDXGlCvH8hKSdBCgPIovInarqUAeWNdeO6qYYB0GMyfDz6syR3BOdqoXC52NcuV6E/ksvs10sEN3RqjKJgbJfy6vTN20sx3F5T/AEJ77B6/w7q0mCuv42ovXym14bokce4fN8CK+5cAgaszjg==
+yiEOtW1Viul45O0Jl1qNkc8eiQKepZO3wFoeqD5gNW5PL2uvAQjwgedlZtwaOIkE293s3At7z/FbHaVT9bY4NDdVISpavth5Ze9/VB0JD/IpvjQn3RXyRSfqPlBqVcSgU79noqohc2jGf8rDzmcVRb2mK4VqcMkr73XTHy50/8HMFDsjD7o2e0YSi98HBXk
02kgsJCiIcDOoWUuvKlR0inZnWhsloPskI7K4rBe0IpmEGm5UrenTiOchG7LH24RM2PHgKiPFGPoTcOwL/J62P5GM36fVhARGoAzHuaf9Uvh2okzPKzKRGBvgQpyrX+HcZZEyqw2+idu845bMU91Nw==
0gm1a+rbhOkbEwNKRLHD3CwAfyx8AdwUv8vD/5fyamPw+qdaZmiM45ZDtrZ4Vo2pF0xslVaj/xryDlOKVGwpNlcD4H20N7vuC4H6u3kE2WljRE/weyG/9e4ulo3kyA43lLZMo6Gr3HBCG/jzLpbu/QYxraqX3rxUqtq+vwigYhI=
1+mqKkf9OtPZznYe8EnlnPf2Nb2lZMC8AZqlvmpHl1Gg/XoVMMgo57HeNJHrSoOOxnpqhaWQPZNuM1PlxHwfmTRuubh2uZGsAmuicb4ndShfrVvH/YPMcS+5qkO9wpczu19tQsD4IRSfBGR8bzrReKuG5YU2xINGhGZ2sHb76y8=
18AiawDlPzzbhGpNjZ2yG5jsbKwsP8Vsn3fkvFIB6y6k2ppbZJb8PpnesLTVKH3fvc1Zn36nr6uIaZhmGXtwaD+4INC/UJl1O5v+5jP5weWIp6EhPD7hPHY+ucLnbmbKftmP9xZH8JF6pyudg+js/w==
1E1YnrENIiZp8v48QKn5jGgOIMMur2zJEUwtr05DLQiB8Oee7ImtisSlAMXTJriSXjJkZwIhKbpgU1FXfPlxkxNzYqEQnEze3rgvwPD7xQVS5l7+JnniWvpUuqsMhU5G+0w1YoSztbikfYU7yUTA0Q==
1VXnubTX1RWGSVA0s9gASWNK50Njx7w93E5c1n4oATQ7k1yPOXVsrsezBZC/Al9Tn/5pjfUJcqw5c//5ti2c5kVpRV+HAnkg89vCU6O3JuUfxyZynsH/5kc4oWLzppA//7mWLBxGZveoQsW9G2MRq+r9Kp9f+dj8t79yYoG7CHsASfQwqC4IH+oWWxLEYKIZ
2eEThmGW6BjaVfU3z0DIAsR5rRJ917q0EKWSLDxYCjjiQ9svFKdgUn6UVEq2dssirPIP42RKlR3q+Og9mAMq1WDlJhI425df/KfUlpTRqsHx9nt7rgnhNGUeafy3YxZz5X41biih24vpmnADxGCxu6v57UUZ82fIjaRBKee+0PU=
2K2heqTCdqJsAQenz4ab8uyn1wtwWYrnW63Apv1/lXHmETiTrYHbcubCwSROkjC0WA2ohvh9zT/boNn0++ZluzlXXLD9zreeYCWHXwcoALBBjQcVK3EsDGFly5y5GDNUKRcO3qKhQVnvcQdAAlGePg==
39+QK7UXoOxpRWhwoinhe58800DDum7I6X6uI/XdWtscIFOtZKNqYu3gjS/fvNF0wdjxQN2TMhKtyQ0O5ZvF2SJUSn+i1rys/Zp0u56YlZNw+WVOXF1KySWO1hl2gYPw3tjjGBsejE7v8Wv72MLVPFAzQ3J8R2fcVHfK1g90kk4=
3el3t0FQu+Z1YuhrSy+GRuJVVA+Okz/6vkvX6HbXkryFLB3BVeFwKCw8ew4f4Z6LYqXM5NPrEGKYw4Vz+n0Rk/J3jMM8ERlENguiK8RXKF098+unXJPCSTvnMWk6vVobIJjkEjqcbt0D41aoeiEj4gFg7HRVivzzPiAXnyM7AQtXKUhE9JnvSHQdL5IoNiUP
3KzwRSl0AjUPgosn3+Tbl9W9KaNLPdU0L3ePKRTXMp31mD9xhapx40Uh/BQU6Te9GzTHhQTr5EUnrZxoP2Itb+sO17jiEf1rLiTtP15eh7iGfl/fkzG07Q2GsDrekw1b/tfbfWyE+QxeTChcurhfAnvGRsHIVkjppQ2EkzsQO6i89sMq3Rw1PBSu2tsbyIYDYcXfI4Vm1EFebvStWRVCzw==
3z0CicBUTQImq/JIHsktWwpcwpajQ+T8DbBy1xu9v5lvEBVe8mYFBBFOkrTGuP2WZRisxFPUtOIUIv3NCYvoOHXxE+Ucp38J49tts137blp3EHXNMHz5s9tK0q6iIQy5ZG/W5F1F/NHay9ucxpZ8PtiNcKScLfUmuxcx9yRyAIHgbgh0/f6HLYe66TcayLE8
4yeJbFqdE5kXbpHtgmgh7TgnvYEakz8YbmkG99Np/z3QIu8oTKlwPq0F7dRE97osFmEyDAHDy7RRwfbfhh68+WvQdP+ajo8qknrcGIa14KmHXrPhtjR6zKUxhjcBT/C4HryYbSqHtGmhw9LIGUjNHf4+ofvD/rHERRGaJKcnd7o=
77OndX4s1bAu8Pa7xl+cPtjAC8G+2mCWFevmWMADfOIXi28IiXNqORfWjcD4tUj29noo8AHifpjSg+dWi32Xhm7sF6MVd7wbPbCmIUK3s7s7EsW8WwzcThTd4jx7nnn0C/+ce0uP3oE+kUB2iQ05iQ==
7e3gD8espJJxkRgDgcNp/9XipKTEdVLCCKo92UDMptRSAk4XUEDh2dYKtqZ/2bA6IZ5746Owc2rkSoTMPbc4NLtxnXtsEiDdPb9ZoHb6RYux1yIQdY7yN+2KKx4KzwOb2OD3or3ggoASOqr1agaOGg==
7nR7ieMKA9S97EWRT7FTxP8Y10TRtZMKGJOZa6R3Enu1+0ZiwA0+CT3YCA6sOUUdfDeVcMtIrRGr02sh79bKYzBcBC6J44YqV6E0CI/XZJHHZAAs+CmmoFT03CyB2tpPvZ0gm5WQNg+qSt302ES4ZA==
7sfKErDonjPo4nAIVf1gfWeIIctnBaF7R17pXViXtUcF5uwz6cjNn3/h0DqXdnYb27A1M0HdK7X4HuHpHtSbq89hXyxqhU5knQ35JcXsc3BSilQGZilt5mHYNLgsVja9VncGSkm7M/BNd1FTX77uRw==
7VQrYSRZhVhwGv1hpaO72ZUXVXOEzzXvF+EiCweAz0mvopZQSKfkHTCG4da04ADfe9ESPfvbsBR51Tq2J0WjUtdDSAA5NAn/g0h3cZAGB1ixFdw4UXe1uUP6dq9yTK6tf7CXPjVBLW9K7JdI+LIrC1FBM7ARvN0fQ8g4LeOgNFHMGxjYJJoWxi4ZsWgMSmXgtqxDS5HBPMbsgJabaqv/Pw==
7zGciHA7Z6dbdLMVzir1djeTvyOzqAdqfm+daVTql9giLP4WUSNWEr3CqxI9Gk6S5Gx8VNHpgwh+HX0lJJAXrSOBwt7hfDwO+hzSwUO9ksceFl3cw3SGaqowbNAJFX3PVxIwNZ0Z9Zuo8P0/uQ//32WRac9ZSr5990x7mXY6euM=
a/5aIf5gYmJBU0d4asD12X7jQS599Ap0jyYCYHzuoLLyT8OCXumm+v1kkH17VhV7rKZ5hLu5CPUciy2vhFSuovdirBf2un3QJ/p6jyvaPtQLZjGYNsfVVlKfVruEl9fESDlHSJbcvJ4Mvd5RC0AQrKmM1BVpmyEo9SqfZ5SdwUs=
A2v+BrU5qKMqCEy6UZj/aBCc4Qf1RvUi3PLM5k6K0W5p0Ks9ITslA2yZCGEFdhPnQbUh2Zb5F7O4uW3c7ocgfmyvFYfhb3c1denysDR5rXkbOX7rmXh9h8OnLCEvhqZhx86z7M6/2qu2fdtm/HXxN/cbhFqsq3HTT2Ax6RfBTKA1rjERBGRURo2fUZHC8+GG
a3TyLOh6YOpvXhMIK2u0H2gLPR+snxXiqj0xb2opUlZP8Ovj6wRF6Jk5K8oFjyIEaRATomqZ7aycjExgbXg0UEynsLvct/s7gdwdgW4mEBc92BHtycbI2VmpXWXZXPGGxGF2o1LJh6zyk2+wn9M8dQ==
AL6/lCfveei8+qd7aTJxogIMGAXJsDkzwljkFakteqdbHLgKigIYqnGwPzaw/8ZkGHNN80yjiIeKb74G+B2I/o/iMP64d4zbDQAAx7YVW4hVGyfAN8/3A2SDxajV3LDC8SFCWnYDYU/xpnObgbgXUi4aSvpTg23m/NhCsq4p3tk=
ARCKY68jDCQXrUXETCGfoEvDhkBtaBAkIYMcvaU4ZuXex22VDVSifPVwdCbpqn0V/KW6JjWTBZSwlq7G2Fq8aGUBoTr+pV+4larFQ81VEjwRq08l1malusVJEvDHTBo/cjVot93U9d52xBkg8NrnvOoVNckd1jQzoJv8AAz8XEw4GDlVrLykCtVhaYYJ7y+YN++88krMme5FJBQIg8+Qaw==
at4Lv8Mjd/ym4XjHxj9Ek2rsB+DieWQKEyPfu/FETmNbPZaCSbgDVIzSAjUF16jz3RZcMN8TYgysYdozr9wBF0y8viEkNz2tDvLOhwNnWqZJUcEYj/3wF5JL2x2ak76qBSa6wHcZWc32t+biE8vnEQ==
AVJSDYv/N7vtJpI44kzCmQzjFg99vEuX11AItA/NPUhcEb/QNIzbXO4bTxspgrctneOXmbMaWxpYlFwu9L3ktp/7aDRxR860vGw4Grfa7DflIrPt6iF2v34ql8DN6Kf482LYmnu9Vxypzz3qijPRLw==
AXsO1eyBtZajRnwWHVYQcnVbwqGDsmZ3YKeS2+C3CJH2nDtpcqD5K4LtFFrxCnb/32b0X5Kx0vN6Ab33ifvtrzSUOzBuduMqJB9NB3oRYFVQWhf4WFBodikREoBdTQPSEg0DFmDryUuum+OeNbclJSkOuoJ4frOzrSzYVhStRcxbxvltIJMga/bPUYerVWid
Bbn7TukXgTDoCxeLUg2c3bZOPzRk0I9iJvZf7tFNJ6d+u6JR6/3WTBaQ7XvEOzvLWf3y2qurXWmIjH8QLBppLcz5mdzihYAIaAnYt5yE2BMVy8ZnpeVNF3x44vz84wL1F6nH8QxLj6jmFpFP0KCXJZYGnYEH13CfNPPEXorfl04=
Bpo8DdgD4jeGatyistJYnpRejTkxFWslg46SJ6+wsFccVgoJc6j1RuLRC7y6RKdmoNSmgGnScLvd8UOCMKu3L5akBty/1I0xYJ/tRarj3jdxEcMpU+lzgkxanbUd0X87NHuMTFW9+kZbKxV3sfEIbsd04mGO75m91nU8P5m1W0QL1hA9vs1dtmiJ/a+9qBLM
BVnj0cEZig9UHx67/GYeFO1NfB1SrEuv3HD1/yT99KPKrA7ajFxh5HvPMLmpS9sfWuqa7II60AOdcLOwOmKbncaipV6PSaVlX+0zIgTJiewWwDrvDlw19Cnyz/QXdpy8enE/Vcz7MOxUIotkmJUoLvHbJR0zjcfiC7A+o7K8ms7TENd8+aWKx5R7ZKgE/Gyk
BwoSe5Mt2Q3b47Dsfxg5miji33bahZFL0dPBmybntHez+auCkHkUxRGiZ1LOhy8hqwPlWRobyKZD8Z9uP5aJoalmGPJW26vI8t6AweT9Py2palvShcHwuzQNI/ho9X0SscEm1DKWE+Ul4ULAwOIrd4frUUaeF3jD1FpSZz2qP2JW9r/u5GWUV/6OYsK9p6q7qdt3AfesnGqTTWMnoBXGRw==
BysMWtAh+oN3F4B+QhjPHCpA4AVwCrPd8VBA52XPNdRk6aQFyXXozkDHVW4RVGaEYLEXbCysBM+ZPzGUbXxG3Tu0DHzKIRkRnHe0jqZbfGbwql6Ds33QJHcsEwGWaG6m3y+pXaVent9/Er2tRwfEtuAODL605Og1ir6L1Wawsrg8oGqosVBX97bUjI6H8V5U
c7XUmTUsg2rCWxQblVw3X8L/JP7KnGrwBWd3kXkn9744ENIkacCVMIoWFGjpNBwRu0yMHdieiJm4G24bUfHa5p09VPs+RvxmlEVwdrSRoRTVIiEymZEMd6SubMrni/pK6hYbFSAlBWJB5HYDz7iTLQ==
CAWiPSovNdSE1gE/mxSocP8MdG3jBuHn258m1lYlWQFZFFfO8E9DxSBVUjNLayIZdLyKN35xFFv0bSBzD28a0gsLqbxmyc6VLf6cb0JR23xrqQygbsysYDL+ogb2SY98si65ZP9Wj5QP8PRC/jlQkimMOc4h8KMvnIHObUHbX3IHpNuMCMyP7byUWFEkdUUO
cok+ya4wRb0uX/fR6aqrgZfvJNXVsCVopNKTWl6ptHKpf6co6BQudOZXcKWZ59CXnJYPvQrwkJ2kWFEHRgeTOdtlzZ+SoA1kR7xs0IYDU2LVExDF77jJCw9SMRBPJezyI/WpYbg8YZNw4+BlhOvE2IHkroedVXd7CNYECwjqZcM=
D6XvMGp8H6mfimu2aG4Q3WUzqlszDZk9M6v4mOpxIv+cYfSSlqKcP1d6OtVfGoLtlIf3AIB8zQsgBgSEDF3wQgZBeaSCJ7LWmIFy/24GGOYaGR4qx+KS2HqxCNBcwQbybLmgso1efzu7yEGeWyRZc8XaD2nL7N3/D2c/cxt+UaXeudbrCjXDNEaR/Y5egWzg
dCsTr+80WJ0/Yy9FEQNTqMpSnYCqAPHXhbUyhpIeB8b+XAu+7JQ7g1p2xjozPxYij7+VPLAF+DpUIx/nVU18CxAHC8cMFTV2yUdJ5+CMpVeedEG6QgA4s6LNxaNQZHwECrMYHx0Kb6xHbvUc5KrfYWkj/2yk7tH05qCv/DSWjNw=
dJaB2BLEh8Khl4JPAtsSmI8BBnt0FZzEuM+tSRgO9umECVLsGt249qMdtsJ9NeM9O6oaJRu6RI9opV1bnn+RhGHlEx5Ocapp6NxdGkZgJGDznSL3CsawBYoXdSNaGji8ERSDTcQrU8ritv4+kRO6dQ==
DpxslV72pWLGmOEoNFWCAQBlHyLTFJkao0Qf5saZiC0g7PbMTP8eqZq8/lI46WfaaJs4XCSnNm48MT71lp2G1DGBhtwyWvQj5G3KIssuKj8T0PcmmSjBTWTuzQeEeBCORHBSVmykD9+2xFL/V48tYDAq7G/u9Elr0mWiQLOqLM6YEKOXCu+fqqcAxTVWfbs5
dxggjZIkVRXMHdqUZDNRVN1Jx1qrDrnYhgqqh8XUvkJCn8R27D5Ae+w5MbkuUfTPRU2Y0lkoZnof8TVH+NQtWk2actuV5rsNmBeLZXnhQ2s9X25u23XxyRAJDjgQI9dhnIhLUPUci4RjS5pHj6BunYShamKaK4sSeH01xToNNPTOdVbk8r0NmWWsk6evdei6ZSQtiuGP9fz0fnTzR61hwg==
DXXCMMYHiDId8KCsNqbP9MMmO2kccfyMMvcVFqFguJ4TuXtsCqhFGp+hJgc1jToZtvoKYNAh5P/7yYkKjUXcGp5QJWlEKgKgZguLu+kJESp7c3kg152oyXSOBv7oCuaV1+Yu6j9da1zwDDe0HTbfyVkx7AmPQdyOvx3C12MvLJvskv7VFdAvv8W0ImoYOaMpKXRKGPnyftcjdSOhZ41Iag==
EyvC99vGANhyWL805h7RjmdM9Tqx1Q+aEkaoQ6OqaRAyvcQWRlTe3dF+jZKQH6ra04kZWz+x59IAKymxFzcZYjtUxlUybjql/uKUgIARNb3bATChrQUGzjE2mn1osFMq54Wc2y0DP84o0c+T9/7Lk6gNA18mLUOWJGF5Kas1BhY=
FtcN4jlx/de3DXPYp53UP1ZQLtjk/rFG5nQs+fh7qGSsoVuy+2Iaqm8pCE2bOwT2oDwm7cY9XldYcfSOwq+MLS3xao3jKc6DuGqX8ENK66MVlFdN81M41rBAQZl8ELZ89vavWYZGwoXK9K6geIJWPw==
ghtUEa3S0HxP2mEdtIfZosMIGUY7oSGNlKwbtMhN7Sbpv+FyPUnobENZ5e3FO2jk3kWKivjD7CSHr8CG7kBwcQ2W5qpj+79l8LtLQX0ZT827mRLZjv3tjlb8BJm5VetJ+N+W2WkHX0b0LKcLmyFcag==
GSfFcISIBMF4pGnQ2Kl3V8e9+J3Q3v8+p3RTEmsd3RfcFuI2rchPefyw132s2LHgC7UsuyWfAA6LkQewvpar8wgtZ/YE/MnEnql7VBeUEwoUfNO9rtQ+zNl2Ii6YdQ61F/UoLZ0ISwc5kX5TkFDMvlvggv5AvNo/XDnAjWwTQ3wD11RgMPInhyfPlaJWRtJPbJU3d6x0X+bMTeXwTNKXgg==
H99ID7gfd/ikbMLqPJYXNy3EjAWjohs1emPPnBWeO/cuKJvpSdM287NMnG1I9VbF8UIham7u+8pGj/67pzoVwDAch9juTFPpZoX0qUIVB7X0LOx7dXc4mwOEPT3Xk+QQIkeqc5bbph0L0gaU4cdnIg==
HeOckuZmI15hk1rdFx9Mxu6p/ExIf7xMt+SHQyP7svzeVsZA0SzB/cdQU+N7DASl5zoB3OLvGC52EHFkDK1eX3LacoFp7+xq6pActKPyQVygYDRfyE+U/xolxWAY8jD6wn4cxpKfmHSbBqS39QlOVw==
HGx05CeYF+6onm1jfk+ap28qBvBo/i+j4HF/fFsNsdSLDaIjNRHXZuqFUwtz7ybrfe1dSb2HoVYE6g6p4Wa91UJPL3s5WDweOz1QHuigjUGuqDgQlsNNduzBJGsplaG+9TDxBibSFvS6iwKO+/nxczJlhfYc/4Cll4eo9ZbTSBredmbrQcG0KUY39QEPLYpN
hH7eVEyLNwTf1XvTy2V5kyM6gNw/Pc+inJoJnn0SetkkrqIlESwn57xWvojvANv7CnMuX8lPTqLQuB/9P0AlsEF10QkAJituNcTbzXk1PKzrnvGrCsAbhjV4CBtZdpRwYP4HKUjKL2o/XRJWn02gi+VygSByFIyo9wGKHGIvQyY=
hr26d+4WhltFyMvPoDFkEkqp1WUSeZ0doqpirMEN5JWCge7nVKgfQMt60b9dqMK3TcnfYMrSmSkVYLk0+YRP3Pper3YYVgokcPz3wwTeydRXuW9FqcHc2zOA6DKJijYuRmlgMkS6EECKKe0DOuehFzXEJmKfW2iCRWtvVlM+A0qXylCuuRVgccfIajiJSyol
i0vCJbnsFxyXINOJ8fvUkb3LUZ0lwSzaCjRo8KPfX+pmTq1CW074vZM1pjht65EymJey0qwx/w7BDRd8drLp9TsjvYAkZLUsuPHbyS3pVga+BOOSQlICedCbI3ANppaiOecV/AT3e4H2M5Dm3tDKTw==
IHi0rcf2d+OvkMbjcHZS2S/VUpwO/X1H7BIrLSZWoqfy+JWo45zcr9t7vopa1j6l+Y5ZNsx/s1HyKmAH2w/MbI2reMifrSijquHsbzio/FTk8E/Tt3Ry63+jqsgnGTUJRVUdUfjI8PXxfmKHjfU/9A==
iKB9t5F7pEKKoDNswP58b6qxGa/8YXqg9xa5WfXW8YPae/DeZkHJxonlE0qIKNdkiUoD4ExY0rJrDHuPNN3dLa3y4A0MN6rg29++w6qOuxFJxKyXDZmDFET8ROzgk6v/hTNF8iobUNQWpeLMQ/cknqpmONk1bdkVvwELiVwWxQIMp0icilrEm/Bq9RPtkmgPv08TKc4utNMbfTMeB5oJ5w==
iMyfRyxq3Z5PoZeZUpXzUtARbiYvpEnB+aUt5fXSMlyY+XsWkcRVBjUugQeRre0OTvvnmrwkgr6cJQwbxETD3BMONovfC20iuXMQc/g4JyRl3TcqvmwD4xm6sU5CSydHvmUrflj+D00FboCs/67rtB8zlqzbO/xd4J7A6Mxf6QE=
irdBHqpTqB2zOtWbkKv4AAxUSsk4CeoD/7b3VVx+9tteZQNb5Oney915NFA31KOAhaiHytPBr1NDHirnPlFI6kWFCiMSkcyPIiSAaSv/6QI2dPbFfeAXIWFHrtQGPCqyLNtR4X9tQ/Mr/33O+2vG/A==
IwwtBuzyzVUjxSHhy8M5IRhwJkoBLFsG4w7zn9FtVaCDhk/aFS0QrKa5N+pZJ6+XDHryyueZg7JOsa02T7GOAfFBvKkfB3yr/NbA/1ngtVbWe7SKqyEOdSzcC+ExqHZi2sEw7qBx6WTq4EbWqxfYoQ==
iZnNTmyGUt6CzjiXbFDgvKKW8UpIugJ2q3TLf4uAoaujCOTf+escP4sz3fzMmj41OJtvTpoYjNYYQKFA3QYX+W00w4UiyypOVwn5juJaXC6tux3odO61SFNxYPm2YNrNS9ja3nD5CyrYWle8W6vG/aEF2lW2wp/o+RcetC2jiMA5/lktDJ+z0k31Q/Oi7QaK
J/mFPKQgPxVpFkN8HryffChs+MbkrZx1YTV87lumBfaXWYT6/FBskfUdlm6hny3CMJv+luB32MGnvtgDBy/i349mc/zIGGo0RRv9FU6Qek8vDIpLjPWUZbyvxO8B2YfwSbKrd3/q660zl8weAtL9OIuXiQ0SWbQbIN/NNv0Au1vqUsFkVXrP3CyEDjShNK7+Kdk/+OHrobJybKN+hlr7zg==
Jc53J7nRdNS6qxf9cJId+x1C6lAFknfKx2TbAeCrJAz7LZji8wo1jjkOx3TkhFkY3PnL3gXtzgQXm9liCvcv3WFFRSAAha4M2RELsGE4VUfrgDRUnFEWTdNGFRh+fz3kUqTl5sEkXRPkeYQmmF+hWUpXvqN52WG5oHaJc0O9NRz7qkBgdX3omFGHc0tk+gin
JDLnLQPfy3bpDyu33/zb7jrc3NVCRwB26hjk5jNb32FwkIfr7tQoHUiLKO4GMH8DVehymv+WCMvTmlflyi2ejs55O1FZS4FcNaIRrZeQ+6Qh5J+aRHYsnyRluad+JhCWLG1SXlElpO8YIq3XsKg/7SpGHaO53GoIeqeqfCmU8OY6DLt9fmzW0UYbQQblra3g
JH4PjCA2kTCIerKI+020T6ohdDGpWqc9Gje20s2kMBBx97OiWv7Pw0XIw8TFckONSxtirIxBHqj4kRii8PVWuXq+iDAbMbRB0mY61lgbGrDkPHhaisyL1f83BhARE+zyVcM5GAZmBdnOapna9sb2PZ9BpS1pxfr+3TB9p8VXZi0=
JK4lqw0/ef4dxOLo31gvLEb9ALvUSeSoRkbL4I8QdOLGGdNAlUGCK6u83aRKvOMzcHQ6PD40PTgmg2DV3oq+VmNk2WCSOaG+uV9pJM3J1uouyoBXO6fiHY8RNdOqbJCAY/0jHVAYDxMNBYyWcYhqqaKOrxHcHKyQsdW+9AT7RTAK8GOQGU8Q9jT689GkIoMcxq0gSpkoLm2S4Vpzvj7hlw==
jMDsieIqKzNHtCixTJyvmvQ8jZZwGmmIrPNYLeigqgVzHbYDOf4U2FC4P4RDoKB1qgIlV0VZ0TCvswQF47+G17F+QdKo1SWzeBX2ath0rtvC3J5R6VvBfdhfzznb1RhJdW5IRgCjyllml+TvlOs9bMUyVJ3mVNj13VrPdUTTzp80oRtX8whA7h/mIHDb3Iga
JPYcrMLCXQfRCc0vWsTcXSs8VmKo1HSm3WTZWvJb9rDplKNHCruHp8TXiGtRVeZMIorsxaDfoj4+qVQ2EHVg8MdnKxXYNVI6Gqlz+OEugHNdElakTI9WeKikGiU8XAa+XuigH9aigwQbsR/Mz46uTQ==
JqyLNWWF/1hfin/5R+WikaeILGjScLy1qDNITU60QS6huoSc5I+COANeqnQeOF1KObiQ1UWg0OjhnC3R9zT6xT8rtGBa9cVAPK62ellC0Gr2wntPFjGNkgtgxPwFvCeCrUh42h0mcU4gRNmPQO4TwuTungAtWhKR38OgMH89rT0=
jSuws2H4ftg/C3d/+65iiXldDa+dU2WWGpINFL8MBm8BtmeW4w0I81KCT3vBD8hbhldPhAXp+93/8NHrInK36Qx1pVKrHaDYvH+g1upwUOpqWE9Evf52ks1XSUv0zCXI3j6EPCRKgOAGY1ZqwrU0tqSNulrbvnYGeD9tuB6AtaTbD0C/lKgqOnePQfQM14QNQWZwSnTJdlr8uUHe7ySgEQ==
jUT8fk1/P5YJbvEu+JxXerRKCoaBr1/LO0+yZam53c00MElKkYRxolH1Ioa4exvu/s6WrHNaOAhib7iWCWmLUSeW/D8cCI13kZsxm4ywW6FNPvBdTqSvQ9NIdOw9xaSaSBOkLRx0/tWqkjjhGqbCYalPV05ZfK/5k/kYyMVw8d/jyusXI8Wp6bZmHYJyG2edDM1CV1iaXV+mxra7+7Yp6w==
k+WqWR39qtACTwSOs5rFrjkSDK1T91RMJTOYMw96QBWhBpQaXn++NNq4b9fWiCAfKx55UOrTbkXSBNDIVt47Oi0VZpkda30Hc+Ps5oalPqfUJ9hoZmdJ05QPzubKQn/QfxCSFhE5nWTzC/Ya47m3ULKzI9jRafyNQSG80iM8qNo=
K5SHM2Z83xaIhmzm3zc4BkXJRP4CSiaQaSd75f8lcx2QkGvezqD2nUadPbo32D3bGBveRcNL04iEdI5fpMgrRLnhVZUxoPLhi+a+/Ja2QiB2m2zeia1Er+VSr4+AFCnScfS/BYqjOKeRbbJIMcNDYQ==
KhnndnYABejHhxs1vfwhVpwjpbLIQSuhgneF360TspCwG/SFU1dy4JaV2PEGfM+WxPZCBWsJM3E8VPmwKTnO+jdvc278ogV1SDgCSq/dDjAtyIMIpIKbYOqpf4T1hSgGFxOyaUBsyeQyFywUvY+/gbT886tMuAX7rMn4c4KLRECV2SHB1pgSPQSsHkKupiYw
kNTC/9eNlDZKf8k+IYVeW7NeVBFg/z8PCnVtZpA76+qETccs6dRhenZyFd+WaWPTIx8C8Qg0+5OqxqVYsIdBc9DoYted2FKWVRaPoSLwJgs7bOgoc6vfDijM7xVpC6GqfEgrueu7eW29klvNSTpEmPOnvMM7/dRAH6QZAZSqgQo=
kyzEMyjZSfNnC6L5//NSldmC2VDRflYQqse+4WVQA7n3eiB2U7H5uNQkB39Dht5z6JqIXmG7U+bY1uZgDJ/cRoVbHAbDUIkXI6TbKer4gV4WA97dPfC9jK6PJW6RXvA4RjBG4hckiMwPrdE8HiXUGR+XDVIgunN87MHelanUDsEnp9hB1NANciEmMe/mCG2y/zkl41qYEThiiT8rox25GA==
l9oJy63MWOI6sw+2NRwl9ehWyMWQnUFl9keEHd4zakPbNPsHjvfx5Yvxl+y9v4zYfA5l/9rJCHe3lwnTdnboO/b0X1gc1GV7isTGuQRewFlL1zWntkqcDbFZ8M7T9nhjS7vyOTEBBFl7ruv1c5Pmyj37K40zQ2OWr4CtJyo2DkpcY6O4OYEmTTs6QrdmlaD9
LFmWShX8dsknnWdnO5y4yKbv2LJr7KoZYy5MgPgpMcT7f3qriXBJ7RRoX/Q7F8ws9UaVwCX9t8sUANokZTi+1H28AvAjlsImnsCYQrw2YPUdbRQ4gvjY2TdA7bSBj18dkoXtyCouynlwr5AtPHgjSkf2rRqOUXk7fani5JZXF/6BFG4CwcAwjmUmD1NfuvrXtlBkKMf8fc6DZFV6+zskQA==
lIW8YKP1ckoUkS9/vLb7ox0Ky7fBySIYFPkht6sd3PIp8Qu3Bur5QS3mq7CvUVe3kZOfOAWvBPlYSmiye1jjeihXTs1KkmrRtmyv2f1jBE4V+daHNFLZOX0U64ERW0sF+RyG4/IGbpDPXMYKf6vMAg==
LnzSwWivP521iYZOGS5zM2hPHNyEs1qnBfX1aeCY8I0AWjBOEgG8ElwrGWQYn3jzV6nR+pQISBr5NCXIoJHaDP6058OLE0cV0TdQb8q41log3DZY48RCxqIPyUQQTAV7T2L+oZD4uHQtQeRHMCJNy6QTrj+S7JEQ+6LwgLLCGv0=
LY95SEL+8qY3VDBhIWHbDdDN/WEQWJ7YWWzYO0/MgUeZXbKCM9/G9Flz5SATDV50poGqLAzUQlA4EozU7X1ZSG1fGiQPmTxdhjFJqIDvIOJic3UsidhvPPnvDlBpXmx2je7yYLkfbq7QxGKtFlNhro0oXCu3Sco3a6VImbkJEnc=
m8r6fX+fazECN4EwiCcP+cz3mpzumomUW/qiBbzVeGlUfjabQ+rc7TCoQZpM0hDTlEFNKUG/FHhGBq7aBsWALDNJiTMdO0zI3kTXOh+als8WuTUniGbLC1/MhJFa3t3mldyZyJhiKWt1YGv1XSi9KKzEnq/Qp2wzs0FcFoCnua5fSVozTputzRq01vD1xS0V
Md4C22BLWzDn8zp0QG4H5+wSPlskdTD5BFKrq9r5UKxK/D0Emjoxf1aG1bL9CFhwjYJkEbAkwKnsZLHmxNJtuzFO1QVQUQAvSKoikD3kCBHDCGtGlytZaa/D1Dyp7Sul7LrlJUt8eR/rqYcuME1bQpU5TiQIwkaWnsqnuOwEapo=
mGCSlGgqoFsvy2T+Qp6ZkIOUU63wO+o78S3osei5lK/GGYjGfmbeBEkBpHa/1Os7iNlRGb6Np+TfnTzzuPEfHDwgPws2m8gmIbouTG8RIInL57Pyr39cVL0iBNNhW0naRAtbK20benZdMJ101HB1xxepu0Ka9CHxb2jaY/2Z5ws=
mtJXEpcnqvcQYmJKTpS1BMxbA9Kae6mPv1Yn3kz4LsfuDsnEmfI5lEU9Xi6bSWSZgPLw2BgT+GScn2Adbc726bPW6dPoou2ZM8N688xDug12FkjZ6K1zr88zBS2/isr5Ad5Uj3CaCLre3OizgyyS6g==
Ncd9YXcWeIv3YicVDDBKnys/06JV+lBu4yBOXsPExST4VGS50egDUI8AzD9FwAHMUgj1YagLYpBatXPmfEKtK+M5BRaE2pE/mzeW4Jfat4d4ARdljX3FLvcqvAHbmZCJnIfGMQrJHop4kGDqVowaxBe+jDK/Rfbha01V+8emDBgnmaM5uideDZLBqUnG3W/EcosCqaxitS5jjmJCnQWfWg==
NFEfUaMT4uqjJ/8a8dm6YCGX+TXIm2eTM83SjfmvwHki+yVdWH6ttL+uHti12OkYlYq0PMGg0zMg8/4CYx9BNi77wwQztOmhnADpzXnAcHte5Uyc5TWXYAyIXcywD0Ts1mmOkOS+xv2jgMKEKiMWaA==
nfZloUkpSjGj9YnrUB7nMMR6TDrwacZTZPr/lsKmmi/+JgIo60bjOwS9+RloEDMFMPS72DIyQI61/DnhPW+Xu5ULfsvaffiWCK9thBT99/CFn5/jGgsCpKYN5wYm9Bux4UEZz0g4YJFIvKG/5Rc8MytFnGvHctv6ebRqhhYI9s8NDcHslBEXJ2l7rwMsjEUU
NiLsAkyYKBEJvSS8M4wkRO4TuTui9qHOoCIcOw0TFmRfN1BFZvuoBWbdtyQsvyXrEklhlc4jaSpdgoTQC/V1mtaPpNGnpvh21+PDgAUvGsqiEpRuOn082u4aAJnAoTEuLrqhz2jIuMA5WDmuQRzD8BQ9zg3ryeu2ZgJGXmt5BSLABXyMndTMvWmzBQPPlT3+kmQ5zL9+XVMDn2otFVQP2Q==
NwtESzt15V/KF/aDxXLJi4bnvXlWFH5GRiMetiUu87e0aSpE9NLyw3oG0FJuTDGzRoEE9aJVbtVgJsoC9zMCpYM/uJLmGQdMPZvWlp8HfDjaJ9x3s1/TDSjuw7AQDTxX+kNsB1EGHNMkbCD3r6GhQqGohhRy1P8yO6mJ4yDK7yE=
nyeZXTPxz+CS8iKWDlYpSZVv94uhoosbzaT152JFRnmk6x+HR7UsdrPzqU+6V0dPm/I5RFZdrb3tr9Rcxs3SmbEGlctE5JRtun2S+kB6Z8aH0CCJXifRyeUWp0z+gq8lhwiz6hDWLt+9AoiYy5CsBDr34hyxTwT4An+bueRcwNrAiMWdHpkTMSH6RA9m/QlH
o0zveniBmkJDJA+Vp9mPy0rchDt/RXXOp6lkmAxBsygvYuf8vvnhvU9PCsBtVB43CjlL1mjX8yl2FQWe4NlspX04e7rfMX2Exvcx7QZkQ5P4NL4oIxM7siSWItOK7eRhcTdCjnCaAKar23r4tRcRvaP1NNLwLgHPtpgdvmqdQJyFpJavUaeOO4E+SoijdI9JSpIHx0ptaJcYTSqmvlrykw==
o16neT7W1F5WkOu28yWL5zcylTZUtkV/DxRsYvwrFddPcpAYgTRuBYzURmKqk1c/f8lunqrqrHW5P2G4Jmh+egCd3pRZ9OsQ9DRaEYj0I9XvBRLiJdN1K2o74qKJDo3N5hfHJbGqY+c039Vycw6Uj0Jt6grThBrB52h3NoGskTc=
oJpCUO2VU0pkAPxqu8ljwaX/8gcYHQCdFg4OEx0JRuvJ5+gs8qcTQX5hVwuWSMCZatXUO2LtpZU8LnVIemmCb8IXFfJj+/KNvaqpVdqXDI80wl0Fhz30r6mYxR0E8nA/w8Ja24BwVfVPe6j4DaJJ3AYWuNYhu+nvRM5ZeR+4UpqphsHEeVNR8Zij3MeYeh35
oUica89FGyo/nq10Zhk9A5+FLZZUjWW+vDcsLVNMuGP6zhX2f383Xx1Ngq3lH+Vx9CZLD+kWFM4kfLJE5SM4x79iUjf8H0RTWF23hhv7EnpMbRgMHY+nmZvaeT9rmbBVO0Fh5pspih5sT8WDbLZpza7zh4tUjinHpn9eJMGunHRzGcwdjMV7G02DTVRww3Hj
pdrvwlmYu+pPH8vb1uQx0zJvidFWFKI3wlD0aiwr0EN8v48HwXtgXe2E1LLwkdi8lLYeV7awE2/Ejj1ojUZIrh4eKxjA8pvA7aEVwY+KjlJ+CenrOeFwVoCSw3E3vPP5cbHEZx+2tdhBoDzKuNwGD/o9JyZKNZFSqg/sHMsakxu1oalTBg4j2XSr14tbSv6OwhAlJ2eNdrh8h7xeMl/tzQ==
PFzZMeeZb+zSldoD30wkxaopnM00KjoiSrl7dE9tNyf5yy9mOYKZVz0Ewg63dspyNIAR+bLr75F/Yi02mj3UZKkrdXD1BmHfsTbrdygeQf9HfzxgkxaD46o2OmxanaK+ROjh2snuRUXoFbbJH5BVkAmgftoM9bDYsc1eqv15kOo=
piw/aulnbg3r45WIIxvfdmpkMAadpgSWK542CQANUp8HlKhwNcH2rxBMcXC22CKJ+eUtWwbY9cZrKMpPNWMe8FvTMdchEgiHsRrIF1GEivc428x/h81TNq7Sm6hgMk6tXZDc2YrQkVBGCggM6NQn1JDdERtIestIwUDi3+Xl6q+6QDvAMR0x6bHpxQVnr2VghZLJ/gvBiJ4JkTaCjJo4WA==
PNCFCoMgMSHS4+cBWoLNsSkwh6TYe+uCw9+kj5PiuqNDtJMJp66zlTO2m/PRJAkHvyVZ6YNbnQ17BmiXJsRbreEbbvbkN9DIkcfvjUtXl9gluov+NZoNSz+pe3HuC65Wi249Tixfs6SlzK9UhaHXq8GwNNxmrcy4l8cMqTHGmd/+t7Cbc0FUJ6Q/O54i/z5x
ptADX4NIh7hvWTZWDGU7x72fxUI/MVXtF2/fkMtEIE75rNOYmvXNCqGGaEQWu5EkUt+mHW5eHngOXr3Y5COnGPHuWIKExvvb87sv5hNcO0LNp+6jHTioErA0+7yZtIhHZFFfTHr42yhCOkpAOZ4KJw==
PTe2/nef0G6kH9G+Ok5zBw9nmMlfnYce8zXQBL+w7h6FkbmULgljbnfkJ4+VJJ22sTQsgp2QKVxZioqqzKfWGRoDy+UYG6Df3DfVyGDIlqvMBPgbhArFG5DYRcLAcjanag3Nq9EOwmyrZ5YcZMcrv+g6QDyHrWV/VRnzUy1S7RnAahvAAjCufNoBgOzUszGdAN8h+GGY/oygb2Gc2QgaiA==
q0VUD7uWGSEVEDvXxUB0A51wLwhdOV1XPE7WX7ULEsjk09RyHpcWoLnNhlWUf2wJkYrTC975i0b5DEtSBZyB7omm/64m2cdci+/0BJpJlp7vjeg+LkMnsjeIKPJSQLqcwh3lQClO0oQ3oJr+cG+Frrifx5n1ZIpq4ZMjND6lN/O7gzLdD/oT6uhYbRpJuPFY
Q4kQgAa+/O//UZI+E1kZM1UCqb0PjVY5OmtWvLpqhGzGOGPMZpStTZgrZ1QICo9XfM6MIqa8hblcuwgUa57hb4b76BA1T/MhZF8KTm5zZL/1583+EiOSCGaj3ji9wUhQkFNfnqyQibDlPDIABeWlwQ==
QBbg8pY8JdXm7+jixPEPkxsxAfj7FdQ6Hhrc1nfsAQqa9aFoNEPekSKAJkcUYG9YZh56DKpfDUs9BVEs6YHnRmhS2aCSxzki8E9rFn0l6w/jyq99/PmA/MTuSqqbeVHw/FoW8U8Q7tkDN+PhTbHC6Gw7KDRV5+1nbvCeB2nQ7W4=
QRDtRWqw0iAOWcV3rdASEcwrSZR+Bt51vIZUzhwCjAPYLqCRIP2wnIbNtNQAJfJaMf5FIdkzzMro0KGEgfJm1gtURgwWWnpwXdfPwa96La6v+PVMcvWb5rQgc+2qvLpDh2/A4wm41J55x4A5PkMJ7LzAfyPtkik0d/QM2K6IMyY=
qUsIT5XBbn8dyF/91TjBjevMMEh67rrzoqfClMNi32XkU5OrTvUoP8BuIPqOSplEFv/icD/mWFsRd++LBqT/YhsT+Erpp1QVWIP8t1SsU33CnVtXe8gsaVMHEBkazqaqYyBV4pV/CPaejoZIZa6V4aF5uCvOhSqCRB4x/1NY8wxDRDxx8CanWprmhrb6clbk
RKymLJgtezs5Ce9Nzd8n7yVT52GBUfRUx0Wn/9Vn1E5GezEgakINK1tsckyx26Sm4LulHGoFWrBPDvHvopKZXKukUwFkeeqkkIKS98z3D1iR9ecGwc1t6hRNQ+rArWUYg/XJe+U3qH1f31Sxc3Bu3yzXjGqCGMa0wdTFcq7s+bY=
s9z0Q7EmnAob81gRazsPkrqUv6j6nzSqLLovzvN/mZkA3AfQQwtrTZmbEi3wo9dyddyEWC2fcptJidy6fzxtrIUmshV3H/XnDcrdboyM7ALvfk3Hg6KdUfaTJLxbMrZFvwGea9jTGlcOpw8VO/Y1LHmOiXakXkudVv6qRlIQR3nJL42PBzwTfpMTuK1ttcIXSoaS47w1Pd7hswxT9K5o+g==
SetJsmcr3k+mB8vuk7NxYTWM1rlu9tDkHFv4sEAyDQmFP21M+dfFrUZNRdWi0M7XpkWyNZ6waO0uozBkCoulnX1iELjPMQAkhiVyjAjE5awWqxx4DXQf6POEM8ZCygjZAP23bJ09AUHThoCM3tc7aw==
SGtmHXbdJcD+jdJ7k0dTDqTWYrtQwJUDer7tO63AKQIeKjFkG1JBi353UONEBTerxMIQ/wpnAu2A74yry7GvfG4i1bJ617gX5pmU0DkCqh9b6MJRolEY7XlsnLy8PuTOsYpCQB8GyTdlSORatstDR8Gu0ouXe719NUE/M1zkwhHwD3jpBENij2499F3gxItpJcDyaP4EB4KgGsJVVwQISA==
sl4Ql41D639fwCKZqZBcsNlmL2uwlytl763wnZthDNl2r3ddONBr1bvvD8GQ5lJ6YgoqoKf3RsB3b9RsLlVklaQAuO42hA1FsdRW2Hblfqkhx+29IGkAE9TTumKHKQGf2scAbGtToQfmMNz2FyvY3A==
t+XOyd9tAZWHd5EjnokPHcR8FS1DlmpkO1kKTPuOdIC3h307KNCBWxpS4fIo93NspU0nU0GlCGE06pxtPYMbhuTGtFT53QCxkstViAI3RkAfXt7DJEf6IynsxvT7+CPBxzy/S2sPiSwV7Oqlo/DLbkxSRG6d+ekdYlGHOeg31VUIQGIcJZzcp6XdLxen1lf7w3F4B3GXzhbqESsL0HlkxA==
TmIDcWPTVgeVUYpJPZJbMDy3sb/+BmW0jAoruMNZ3RqIejMrvSfCOD8oDvNdKUE/4mFslLa47/g9mv5/exXufq7014yNUuWoZgy54iWlzgXN0GhcWXjIAA1/XSVQ7gjGwds10UUcrSPL+t4ypX56xQ==
tpH5o0N6Eyj6+B1vCcpcQm4iv6m7Zo2GtJZfNHkXWJKpaN0MZHbtWPchsYXyB3puB4wQvgOj4W+qX1jrnIAw2cCL6mMB3xbCM6G5i78zhBsJOUyTg5MfR4gMD1bMoXBxMZnWMQfZhLv2FId2xZEomw==
Uc73VSDqejGbpzhYXUOAKipVbmc6AOwLL4tJMJy/OcMlAnOPgLe0pYRnEdJqZ5RduIl1juSBaNV3w37H5X+bJj1FCR/xynG2cFaVG685ZPjK8r4vJ3ShDMt4eEb2RsOo+kgeVu+f0kdkL+4GfCFU3g==
US2779CuEXVUg74hSyxOdc4DLdRQNmy23F1sGH+CyiVa9OkyJ0CPSjw8lQcRDoKsndZrIzo0+X64d90BB2U1a66Wkz709bA5dqi9/4OOc0EWj6uygOrzb+oakhMX6l8Uu1uDWvy5rlrHgfKWMbjKnmDk01iEsKw8ClOgUL8pSY4=
V55sOufcGlKtP/OsO128W23I2gHYqkeWYoaUpLsZ5z6wKdLrdgjFy9L8wr3NZTJVSAFnsr2WNOO8X398m4cQoCBWg6mBSBBswV7MwWPvRd6JL6vroIVQ2DlZj/gIxfU7ivOBqoorwPgbNDPx5QcHHg==
vl4+WONypSQbVJOtog/dOtH8GBIvM7TczyN6pT/+BpVi7jFgplzZ/4/6Cs+rM/7TiiNjwC0Znek251jefGjUCyyh/wKiEJhoMMPkq/Rpa+yyAgUv9eaEs88ysQ+LCD7JEpvD1n79qfxvLN94O0mOjg==
VN3hwai71EU9vsce/WoFygdD7vmveuC5NO4buwopq9h/ScrGSvU8emsI6WRElewdVhFVbepXsNHYBwnRbKbb9EXnWrdjOx1Q41kF1HH8+sYWkkzGy1q0nQbvxG/XW662ZSKVmhcneclaj7CgBtP/Hf+de/DnpTKsBbxxWLEcAwP+1CFWdjPIkdC5jkUiqOW6
VXHcF02AKX7XF7aRE/+d/VdTP4YFwTJvauyMjdjPgGEMOVDMDC14li5BjK8DOfNX41al43WctLflfqAAYkIgf7PgBcu3NJjhNyTwsmUTTDOJPfyxaWFnlk4XwJcOFZgVvZQkwAs6boJI3oVxcNOU9ipH/w6emmuwlPIX7+OZGZKwkRP6uV8kMNBYrBxBSwiI
WIKIr5gBKf7nnCRs4G/qc2lDlPQTvTUpo8U3wz3pDSmGbLcnABI4vaWBe0cfJ8vNEr+I01AavvM0TqL2eH62gRzQoUx7ZosgSo2gUR98P0ihvW6wK+u5nzQEao26flaPxiQhhBSY1pMNd1jqfI6V0CnmwhhSxtVehWTuLojceyuq9/PplJhPDZYbhP/oC5wq
WQAaSL/0d68R9xU8XO8oCWz60uwvrbZpL8QJve/GVCgMXNKwhRbOpj/rLRA/MZh83Q9rZqjZU+kBFx4Mns/WhrxBaAmT5vm0t2HHvgHARw9J0vXjATsRh8i8FmHY2mrY+YMafBQDNPdLUVKbhDHPIjxSGf7wJsx+kSwlf6BUzARRNYGd7n97kqTiEIw0TDya
WuHO6jszUx34NRNXwKPh32t+tpGUWH0epKhcYQAS8N9PSodh+ihLeEtRr11ALWFQn/PjbODYUWCShjz6NN50wtQn0VoBNGiUdHJHlXOUM49g+y3362aI67YCO9pHK1nOoHlPpM0paXTTamBFF084tQ==
x1G/f12MyxyTyF7D7Eab7mYrmdXjomEc2fbdnSANlPQXYaV0/GW4hgFel+hLIvpyGWM0kowop4BMMX9LDD3C5zwPQCYXDo9EsE0YouXs0bSkKKx+TgbbFef+cWLIZSbnpIORr8yQWbbYJ+gQr0BuR6Oa7jVJW6sbqSV7hW13evQ=
xbtW6R+YzUNBz95MLe1F5NS12ifJALsravPyg/jpz3iJXMv5JdO1cXqfj4Dl7y9lvSPoxhWwpsr/4zNZmOTot9urE8UYqS0lV+3fz05hvXsjLUbiiaGQyZUe+eJnV3Fk/eoycMC3FcP2a+g4njAX4XymrjPbrgdhMS7KpYY9DKMgh9SmL2hcV5f8LQeO5lvF9LBnXVzjEjovCSvGzZEplw==
xHDPu+AvonRtcFnuAXzBbevuFQJNyiK34WyixgPPeTHu8lDSOoFCx+emjGKtucKrBBihCPug7BhrJLgjNmfTKP13HUFSZW4uPX+sp55czmSsDz6jSPpmnCuIGciITDyxImKgmsJ0enlsFWUIlR0ag3nsw+5R6KJon6BwVtT5hn/vgwrEk+V55jHyW55PrZ7xYPKsl6suLUGBAEeh4V2xDQ==
XMjcr+2JUkO8T5cINHqZSH0743vwBFlCh1lroYcNE8kHSo8vMFCcJQIOu67/A3zFUhOPuBF2DoA0OjU1aVGjjqOMdfYvMvzRFqjdod2/1d2xb0ewVsuZDP9dJpSKKtCHePUou4yCnUVeL+b2cXzXrwVpPmFEIeWVEN3zLh0TVr+PjDWVV0+N79rkrsQkJWN9xO4bhm6+aKO41rtSx7dseA==
XoAwfr/8P2pA3Q8pSomqeSy4NbzWuzq/ipuUIoPULVeee08/pp27wg4t+iWkgHpcyOIzhnuY3HQNTjocQjVvXmXSd0DQ5HARJerNwckrDIcYC+wfDsEZt1uG2pE3hOh98aALSHX1BO+7kCFb0FaI+MYLYUWj4bFugyFtT6di0F5KJ8D+H5moTZrBkwFsO2A66uDycGTHy0x54eW0UZwYtw==
XscNl+kccWazIKrLh47WAuTOUkvGNTh5K6TRbu2IZMtO8hDVYLDDnL+Vs9Ni2Wl5kihfqrGjkDz7j7jklghg1Cnq31KktA5tSmCaAYAdXYg2VVZsw00qgVCC71nAwwpkYRSypRehPdRAJs+61igzRoQ7/PFTM6yzxX86DZL1Jrg=
xuwSuLd0i7dqMhSGFFSQllZ7MhoK4SomWnas6Oa+fcWVdPKul5XziXDnmdPD20Ft9NMywuTZPEhzsIg3Z/FgtYViW/HC9cr+YYsxKZ2iruek34CFta1AZm9fkDy28WPw0oAF/UFAMEtdn+SAiJJwPA==
y8ijaS8re41IUxHN6P75GUoifE60KzOMjqPQWlB8Vuiapc7yeOpcOyAsNDsHQjcVBpwyuT9d3d2H6wlTAHOs3zGcdrPkpnvb5qBhsh2IPMnd4KFGwJRuJplPY0BevgIllIA2gL8YEU3hLitGKxizuFwGPLBMYBjnFW9e6BGsGVxwhXVAinX4GZjkbd/iXaqMLJnm4Umz1agEgnmEd3n3hw==
YFGcvMuF+KAyA9qk8X0LazRNrRog3Kk1Xtsr6lwTTSf6e5XS6zm/hv6gsz/vHwghcsMrpktLuWp8C5kfjIMVcpBIBeq4LLoWC/emnFwGl2bCFFnnpsSyEHYD/lJcoHsz3YgJfyH57WINI3Mxe/o5V4H2RkkyjtPDPD1k/hgiutQLe3Qo9ffvwdLIfCS8JOF4x2If4mHdgx3h/Zry6JfXKQ==
yGHhSIJ1mvKLIgKG/yyOxagw4t28OiLqxeQRyN7lb2v3/3fbOserVnnKg1BCevvtwcxyBKRQupgQy5XxZ7cIwfco0cNyzvfy9qwH86z8+typ33lZ6g/24ZseJQLSqu/4YFlYntPYalRnWu9F2Abl79uKga8tC1tOhjnzTpNeEqI=
Z+05Q5CGEi3GtDGLNQXw6SwPWuDfpMkAXERwF3GKVqwFspvMkClHQVWTReW4rP2BNfBdudvx+BEDP7Zczhs5Pulps8ylkDHBB+/TEVzyP+F4+dPz6H4V36xqDQPB2GMsrPRDoG+r3clfGsyh+p4N2w==
Z6Ea1yEAV/0gh+7w+THTW0jvgxtvT32Ddpbp/c6IAJtcQxlY03b2Wuwu5CtQmplyZFkF2zWZnjeGsT9RerpAyb4/yw1Q2MSaX7CtvYzocl5kU8MMXIVo6kDBn8tnyiVzzmUNEFIdfunJSVM9AUx9q+KJgyKQ1g5H4MfJ0dxSdSnd65wYYqs+OUqQWOTogD7tsSeVroCfULWGU6tyrDibDQ==
ZL9RKUN/qbsViP/6IbvvdU7rPa8rBqOFNsY24l5UHWftxIWxRqqI+7VB1eSPbcsrhR68d2gTOTIM0BIL0ffQL/B7/Mvd+CuoCmY/nd+nSAfFKXxj+6h5YJrNNCtm0rms0Zx5lVqJv9AvSJ1ZA2G29pLSHGMSubqt97QrJK98aHBG3+PKQ+80IGrYMFUIrKVY
zLb2bFUwP7PV42LCtBO91E/8wsaMMHNBo/7CjGXr2ZzPa+qrvs5hUJgd2GUuKy6V8j+50AmU10xrqRZBTlYlSXdyRkpKk24jTXa2TaLMIEGj3+qBxgH6ZS4YCvhx9XLPp6SjxAY4xayQ7ZLgYHrsBA==
zqzrMNK2xWmN86tao8a4ZmBSGd1v0Hv/N6zPAGeRVIUDsKiOHUFoHzPB9J/iqQGyjinRgvCwyqfu8v3k6u9fVq5f/LSj2ezIaFljG6UBPIHjbkFzNauMLGimP8mHBIcgEuWVwToftO+lqJeGwZ8fct7W+x74gaW7dGoaz6Axo8t50+NOINLX/Teatcn+5ld+0mQvfIZoWoRRoYKXTF/nRA==
zW+rHlb8EUMLNiiZi9vNVS7Va0fdAHnqR0DEnSXGQtv0E8dZOfFl4v6wrFPRJHHh3JzkegKyxhX1CX2BOzuiGTVl46NWEdnxOINbHRTq+jo6mDEn21Rauml7RnZDEwbnMuRr2fZmm97aihJznnTWnw==
/3Xl3j9wPxjy4wx5aOixtA6h4fqgmBCaReXlbQSxu0UceltgT3jumGFRWBd42kPPbrE9T1I3H13HMND9/36X9lN2WPSmlh7tP9li958QsvGltkLJFkn5smUcPMtVoFROTDYqzR5k1zfnyfecht5hHg==
+KWaqQthlA7PfFJDDghDHRCa+6dllTHme4T2jSL4wj29X1jSQ7yL5rgJgSGvGNEYvfRyVwmNjwBrSZ9+lNGYMQkDHf1z/53OenwmDOyWY0ABF39hLPgUNTNrbhbPA1AWKeZOcPgWTvtZXIQasW4K3rXUC35cG191yUuZCx8vEiel12Q6U4zkJPivmEH81wg/WT03KDQ4GPNWkkDKPSKTSA==
+lLHpMqj4sghz15SFnmo3F1Mt8BnqmZHnXBZ+pcwWvyaMZ/clzucmh2Xq9ohz54VrBT6+cVEfdvumFfNyhC0XGmFmLrFHEjwQrgP9zPNbnhuIHYuyto3St5P2oaVq68D5aZeLVCGfxX2DNbImb4fmHKiiD3kbKwlGP+sv3OkyT4=
2DlEVGHHkDd8ocb9ivsJ+nEcZtaU0SpFz6NSq085sNnqO8UDvjgDoJI819XMqUULQ3P9p3mO6W/WNSIxLKrs52FqbBFnD6HzCRGN0eLZyaVaAH87PzOeM6ZcqrRPw19XJA2Ha5xfW6DUSY76iBI7pA==
3R6DuW8Pb8Xl9lGogh1PQW2PVFgOTz1YW5fFnq0ymVoLcbVIHnc3Usr46QGdQUd3P3yeCHkBY6ERvTz8aBiBoAEe3kUNRWhevYpBdho9BNaOvmgQBwglyIQWhVJ/fZvKdhkGr54LR3WaJKDhUvF0vMAtxCPOGtUhkJt1c8C0ef6pFoUjLVulbUBU4wmS85SyaI3uV3yDu0xGmtlIwefcow==
5L8gR39Q/UcQCnns8DBGj9/lmTDBtuCsrhu0VDsian4uLHrOOG7sHllwFpnwu3j2+LXsjB9Vc/QrmxeVa+DWnENgHJeEEKl33MQJgTiyu0c8333gxk8hSJuripoio3o7SIuZb0p4tn/qbBrhLJsC2oDPZ1Of+Z6MQZvzViptJPFI5Ik3rCLUbdlWgBq4MXTFOkAGS0azu4xk+HZ8/04ADQ==
bQvYrwSDERZUrB1s727eHx7wdv1NZqRiN+TeJ9aR+kGazGgXen4vYsh00cj1wUrseoYYnRuBiiW9nAu+mNC6rvcYKN2YyM5YmJn9FXJOb1vytNv7bVsgERHNAADXtLrMirvS8C3XfLhfp9wyxDWTdA==
CXu1Rc72+NSEtY304cCzSCQc8NbdxCUg+cBs6csL6F52edYDMTlg3eC59w4Ma3FQWITvQebgcMcmOu33KUBa/dDbsXS3wl6ht/3QntrKyMpf9Ed8KMn3/DiSJLyJUqkTY5v6oIlH9McxXPnh25Q28gJFzTwc7uzUYcske5D+C8s=
He/VMtZY1MT6w5pYTp76f2q0zThbfKUxqj5jO62kmrB/W0I0/YCsW0xJ2acPjL4p8nP7e2JUM5UQ+JYWp3WUqwbWn4sP/KQ7RG0qh/yk8hPaJ0GkqaR3wE7eaCcaG67lIHf0n3Lqn1UzZiTARjsvXq0DMJAhbRKk7I8kfg/ksft2BzzZlZRYkpcN9/thklSRldzeNBajlt42Cw849Gf6+A==
j/dVr3KyQLzgrEUxwqvRZCj9zfEQRvgsiCHqvK+WvAxu6iF4Bn0TdWk2nbo8JR/qN8hxXuKwr9Ual3b5NS/rxQzrJCwCtj+aE07dxZwnPHgmibscHFSoKs8qFyJqiM7lJzSMLIcL5kAv7j2Hq/oP9g==
KPNhdI/HLNeKOr8Efqy9yM9QfjT9yj5QAywAHmF3W8AXoFMMU3NXoLyJTaQzhT4Obu14qorEVHa5Hm/mGGQCXSpL8+hbvGIzLnKL/MrUcAvMBav6Iy+GyvgyHoXoSgbyCUT4Erxn8wGRKyKpQc+f4haLUY//C70X1rniiD4qhKy99PFjn3o+qaVc6URwEYYGsSFPgnnWB+7OvjtN95XzyQ==
krUzWm7pOuR1lQDwNOymqafWssj6CyajWxrZfTxCR+WaoAAgW+Pqwo6D/dCzIFWX+CBSABseCK6ACgZd7ZlhHicXDYFvWVEEmtyGkMEaxKIqZwonMcCRVa+s/jnzNlqbXtaIPFXRqV36THbWkkISVg==
LFmWShX8dsknnWdnO5y4yKbv2LJr7KoZYy5MgPgpMcT7f3qriXBJ7RRoX/Q7F8ws9UaVwCX9t8sUANokZTi+1H28AvAjlsImnsCYQrw2YPUdbRQ4gvjY2TdA7bSBj18dkoXtyCouynlwr5AtPHgjSkf2rRqOUXk7fani5JZXF/6BFG4CwcAwjmUmD1NfuvrXtlBkKMf8fc6DZFV6+zskQA==
li5Rg1jZ8kUuviBu0qdVWSWa/KcCKXx+teGHTdnOwwh/a1UF3VN4QXBbv4OfBAfYse+93qBxuvtzWLD8+T38+d3j43I5i1R4QgbzaUTIeRSR31wAMd1pmb5/cImyg34clGu7UzRpe2asrkWOHpyyjAT6YHtdFrziS2SUmQPiz5ujnF5vk8qi3Ag7InC5/wWfK7uiZ91xknCdiswk6GS3Og==
lrmog7g6Ef45pmTan7ciIM2+56q4oxSEOzVPgSZXn9sD8DL42gugYcclxx1Rm22WIP0pGweN9hWGIB4zqTLj1mznz6hLtKHDdBbL7LCp9Fb6nLSYGOiFvMZ4GX0/Pts/iS2UDP6Delj67va8tFzmlwdlrNV+jZwSR1xg1N87FAk=
LxRx7HSZWmy5pc8fFpBbDZedH0sFCuNQsq67h+rJAQ8jwJcCX3Z4iYCROGqMAaJVid1xwes3xjfEVV1vMJSNcq6F4Oo2cG8YVNKn9NO9VlaerZSsxVBH6owfTFTFxtDLZXqxVUk+ZTSQeZoUchZr7GI9wheoF6M7iC/ax3q67RZ4ldt4FFoSzivIkRzf9TFSd2n0T98jmsN8DRC7Fz2ddg==
MOeHoLqdFjfg7M5PooPLv1QXieYe4cYXH0z+hw8XkcjmMeQrcM5+MN1ADQQamfft1YMZFMIXho/gqTkd5aXPxR15UKT286Nb/JguNFBnHgYedn+okKrqSvJpFZVcUcTYw1fWZkf4l/+V6xzlGvg71wM8vv6LhhJ9xcNnQOF3jCId/lTHvJabuhw8kwpHN2GFYIlnKCgwDm3qFO5Rvy7rGA==
MoPoHsuiJPUbN9KEvIVfDfPZmbjSscEhjAjoj7zIcw+l2qu1vxQL9i6cwwcUP4UC4bwdU/jua0d3gPvwkCPyJ8laH9BDyJbMI0zWrv2+ioEXEndlRhuNm1CzLwCxCm0SOQxmRglHf5iYvaxC3W5AqcthfUBeZTMd7UPREmtQ291L/WOuQ2Q2DumNvXK6nxWnGygXC6BsM4dgevnE+mpoSQ==
oM+GwFuqTXbZc0BC9wHjZuIFBA2KKwKQamFkslDBCILR5KJqAP3RkLiLQgN7X18GKzppER+7NOEN/vLH5rVFtD1py6tZa20H4RbCQy9ebQkaUVlbIlyhidrckuj1TqQZDMtyAWhYsxR8fnEB/poebUwgE+5zTXtT6/69SDjZ7VZE9TUvaxdIFA/2aTpBcrN6
oY2d/mo/1Cixj6l01ISGxlkpKvTsmVb2blkYxal6znIfio4Soe0Nzh0Q3VX6IjxlR9al1PfOnHDxdTpaZ7BOT5w31khpmEtkJBSolmf3bhavkqnE/xXpb5aFiPi/122qTWLA3t0g0IAxGEytS/UbfT0+vZXmVty8CHG5GoBVG8ukCYrzt0HJdXuAIu5rUfpJ
psDoJrlu1XYBWmVJvESEzyl4LmEGd4klsGsK7i9vTbcJpJh/pHYIfLbBLBBEc4uUawxPhME5NAo06wl1krWhcu65TOjQj9QeF3xP5YYHGhwCRhDGsHx9fgvCZ3CZg3tlRKIg+JRaxwNAvT+ZRFLFUudUigr8PLhoX4y3HuXjMhNQcD6hSRnJ0pUikp2Rmr+UTnEkrqn3SNnNMibuhZpgpA==
R2NUARLO4OKHX/lUdd4iXSFnGeL/+wuSrkSxSjzzqiPj7Dfs/vjrTdRM+maqcoULwh4ujO0ugHMXcQmOJKV3/h/9+qkAWTlzOyFZqyDjROo5X8rCx0TqBTiP7t6dQZkORy258vjatjDS37DD/LOGiU4Ol931Ysnjtdo1HuTRNR0=
TttVLbpuJFOHFGd5XhER5h0A1F1OUuhIm4vsu7E/SvP83SW6iwEAxZz0t1AeB8rYt63JtjXRC43dqiX8aNf5cdZ+etiiwsrxk3hFCKIGCrYPTMF9CArsd8BhF7UBQzUA1qOQQFn1MAGIsQLuXuHqtcv0NYY0bzPufMA8N0CGJIA=
VI7ioRMjrUBLOupLwndYouR+UlyxK3UOec1UCWsQMa7TD5isO59rrPnvenf+hhNCacNicX9krLjaGIXO/ULilIBZa8Up9cBnLpTVoiuH5VSwtMg991MpByP0743ZokkCw96c4CldSF/RoVtyXA5E0QYdBlsLOG8MWQhkpthCfaSuuBZC2fNmp/zAiv2qtaaHrzeBSlESNoN8js7r8ag9ug==
vzFEAQhDmoL7aj/TsEPPc7ukih2K/eBVFA4m8wODe3I6fs/qlwvwwasTWdXKhXVSVMe2D5uTIGvXN2Aq24OsGN+2YMVdqOXvo3vUNeKsHCrMjhxIAMYqiEPh1J28OZkphPMEIaucjdjlKTdPd2rfYlg8JkjYqefgij8bU24z+eQT4rw5YNWOGaXEKPCDYSdd
YZHOFbyTxdbcw6oLO4tM0OZfebKiQxz9ADvS87WaEtbSNPPhFqmfWO7QQYPpgmaqzKti3uvwqUgRvTpWJRghCbPJGycoWYRbPBeOAS6Gt0f3ouojSLIPR4XTqMih6DfYrlgvFQOXOv0MjLD7u4jO/5G9gdBbeTpLAySYt0/XDn5yTW25ZS4QxjYUU/ABrqcAjvW0J5TkVDCts9GdpKqGIg==
ZKl7zDN0oelO0V2HkK5TtNgJmAiVlG0neoJVYfXXjMn9//ndezksMRFL8vGQJJg1K1pxIJQtOZXOw/TekXdk/BPA36Qt+TmVY6DbjKLL6xiZHkaqHv92Oa6gu4/o5mD2J1fbOfYq0YE7AWa9GWpgNwTlGzHVs1Oc9eH5kRk8CgxKTQliqRxIyN9h80NmkC7l"
        Dim lines = Split(data, vbCrLf).ToList
        Dim Keys = lines.Select(Function(x)
                                    Dim key = New VaultClient.StorageKey(x)
                                    Return key.Key
                                End Function).ToList
        Dim retVal = String.Join(",", Keys)
        retVal.ToString()
    End Sub

    Private Async Function KaspaTest() As Task
        Dim L = Await CommonHandlerBase.GetCoinList().ConfigureAwait(False)
        Dim kasCoin = L.FindCoin("KAS", "KAS")
        Dim lb = Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(kasCoin, CryptoExtDataHelper.CreateExtData(0)).ConfigureAwait(False)
        lb.ToString()
        'Dim Lst As New List(Of TransferEvent)
        'Dim start = System.Diagnostics.Stopwatch.GetTimestamp()
        'For n As Long = 117121594 To 117131594
        '    Try
        '        Dim trans = Await GlobalStaffingCrypto.Crypto.GetBlockTransactionsAsync({kasCoin}.ToList, n, n, True, True, CryptoExtDataHelper.CreateExtData(0)).ConfigureAwait(False)
        '        Lst.AddRange(trans)
        '    Catch ex As Exception
        '        ex.ToString()
        '    End Try

        'Next
        'Dim tm = New TimeSpan(Stopwatch.GetTimestamp() - start)
        'MsgBox($"Execution time: {tm}" + vbCrLf + $"Transaction count: {Lst.Count}")
        'tm.ToString()
    End Function

    Private Async Sub btnLostTransaction_Click(sender As Object, e As EventArgs) Handles btnLostTransaction.Click
        Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12
        System.Net.ServicePointManager.ServerCertificateValidationCallback = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors)
                                                                                 If certificate.Issuer = "CN=TokensExchange.Service" Then Return True
                                                                                 If sslPolicyErrors = Net.Security.SslPolicyErrors.None Then Return True
                                                                                 Return False

                                                                             End Function
        If HandlerBase.CN Is Nothing Then HandlerBase.CN = New SqlClient.SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Using frm As New frmLost
            Dim coins = Await CommonHandlerBase.GetCoinList().ConfigureAwait(False)
            frm.cboCoin.Items.AddRange(coins.OrderBy(Function(x) x.Network).ThenBy(Function(x) x.CoinCode).Select(Function(y) $"{y.CoinCode} ({y.Network})").ToArray)
            If frm.ShowDialog() <> DialogResult.OK Then Return
            Dim coin As CryptoCoin = coins.FirstOrDefault(Function(x) frm.cboCoin.SelectedItem.ToString = $"{x.CoinCode} ({x.Network})")
            If coin Is Nothing Then
                MsgBox("Coin not found!", MsgBoxStyle.Exclamation)
                Return
            End If
            Dim txID = frm.txID.Text
            Await LoadLostTransaction(coin, txID).ConfigureAwait(False)
        End Using

    End Sub
End Class