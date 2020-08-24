Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Threading.Tasks

Public Class siteReserves
    Public Shared Function SendFunds(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim walletID As Integer = ReqParams("id")
        Dim amount As Decimal = CDec(ReqParams("amount"))
        Dim coinCode As String = ReqParams("coinCode")

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim DS = GlobalStaffing.DB.ExecuteDS(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0), New SqlParameter("@masterOnly", 1)})
        DS.Relations.Add(New DataRelation("CustomerCoins", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("customerID")))
        DS.Relations.Add(New DataRelation("CustomerAccounts", DS.Tables(0).Columns("id"), DS.Tables(2).Columns("customerID")))
        Dim R As DataRow = DS.Tables(0).Rows(0)
        Dim MasterCustomer = New GlobalStaffing.Customer(R, R.GetChildRows("CustomerCoins"), R.GetChildRows("CustomerAccounts"))
        Dim toAddress As String = MasterCustomer.EntryWallet.Address

        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetReservePool", New SqlParameter() {New SqlParameter("@walletID", walletID)})

        Task.Run(Async Function() Await GasMgr.RefreshGasPriceAsync().ConfigureAwait(False)).GetAwaiter().GetResult()



        Dim keyID = DT.Rows(0).Item("privateKeyId").ToString
        Dim coinAmount As Decimal
        Dim coin As CryptoCoin = Nothing
        Dim pK = Common.GetVaultStringAsync(keyID).GetAwaiter().GetResult()
        Dim from = Eth.GetWalletAddress(pK)
        Dim result As TransferEvent = Nothing
        Select Case coinCode
            Case "USDT"
                coinAmount = amount * CDec(Math.Pow(10, 6))
                coin = New CryptoCoin With {.CoinCode = "USDT", .ContractAddress = "0xdac17f958d2ee523a2206206994597c13d831ec7", .Decimals = 6}
                result = Crypto.PrepareSendAsync(from, pK, Nothing, toAddress,
                                                     coin,' New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18},
                                                      coinAmount, "average", Nothing).GetAwaiter.GetResult
            Case "USDC"
                coinAmount = amount * CDec(Math.Pow(10, 6))
                coin = New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48", .Decimals = 6}
                result = Crypto.PrepareSendAsync(from, pK, Nothing, toAddress,
                                            coin,' New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18},
                                              coinAmount, "average", Nothing).GetAwaiter.GetResult
            Case "ETH"
                coinAmount = amount * CDec(Math.Pow(10, 18))
                coin = New CryptoCoin With {.CoinCode = "ETH", .ContractAddress = "", .Decimals = 18}
                result = Crypto.PrepareSendAsync(from, pK, Nothing, toAddress,
                                                      coin,
                                                      coinAmount, "average", Nothing).GetAwaiter.GetResult
            Case "BTC"
                coinAmount = amount * CDec(Math.Pow(10, 8))
                coin = New CryptoCoin With {.CoinCode = "BTC", .ContractAddress = "", .Decimals = 8}
                result = Crypto.PrepareSendAsync(from, pK, Nothing, toAddress,
                                                       coin,
                                                      coinAmount, "average", Nothing).GetAwaiter.GetResult
        End Select

        If result IsNot Nothing Then
            Crypto.SendTransaction(coin, pK, result).GetAwaiter.GetResult()
        End If

        If result IsNot Nothing AndAlso result.TxID <> "" Then
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            res.Content = New StringContent(result.TxID)
            Return res
        Else
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim errors As New List(Of DataItem)
            errors.Add(New DataItem With {.ID = "critical", .Value = result.LastError.Message})

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If
    End Function
End Class
