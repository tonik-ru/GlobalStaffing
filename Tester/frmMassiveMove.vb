Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports GlobalStaffingService
Imports NBitcoin.Protocol
Imports Org.BouncyCastle.Math

Public Class frmMassiveMove

    Structure MoveTask
        Public name As String
        Public fromCoin As String
        Public toCoin As String
        Public toWallet As String
        Public provider As String
    End Structure

    Private Async Sub btnOk_Click(sender As Object, e As EventArgs) Handles btnOk.Click
        Dim sr = New IO.StringReader(txtTable.Text)
        Dim hdr = New Dictionary(Of String, Integer)
        While sr.Peek >= 0 AndAlso hdr.Count = 0
            Dim line = sr.ReadLine()
            Dim parts = line.Split({vbTab}, StringSplitOptions.None)
            For i As Integer = 0 To parts.Length - 1
                Dim name = parts(i).Trim
                Select Case name.ToLower
                    Case "name"
                        hdr("name") = i
                    Case "fromcoin"
                        hdr("fromcoin") = i
                    Case "tocoin"
                        hdr("tocoin") = i
                    Case "towallet"
                        hdr("towallet") = i
                    Case "provider"
                        hdr("provider") = i
                End Select
            Next
        End While
        If Not hdr.Keys.Contains("name") OrElse
                Not hdr.Keys.Contains("fromcoin") OrElse
                Not hdr.Keys.Contains("tocoin") OrElse
                Not hdr.Keys.Contains("towallet") OrElse
                Not hdr.Keys.Contains("provider") Then
            MsgBox("The table must contain such a columns: name, fromCoin, toCoin, toWallet, provider", MsgBoxStyle.Critical)
            Return
        End If
        Dim tasks As New List(Of MoveTask)
        While sr.Peek() >= 0
            Dim line = sr.ReadLine()
            Dim parts = line.Split({vbTab}, StringSplitOptions.None)
            If parts.Length > hdr.Values.Max Then
                tasks.Add(New MoveTask() With {.name = parts(hdr("name")),
                          .fromCoin = parts(hdr("fromcoin")),
                          .toCoin = parts(hdr("tocoin")),
                          .toWallet = parts(hdr("towallet")),
                          .provider = parts(hdr("provider"))})
            End If
        End While
        If tasks.Count = 0 Then Return
        Dim CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim ds = GlobalStaffing.DB.ExecuteDS(CN, "spGetCustomers", {New SqlParameter("@getAll", 0)})
        ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
        ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))
        ds.Relations.Add(New DataRelation("LastBlocks", ds.Tables(0).Columns("id"), ds.Tables(4).Columns("customerID")))

        Dim needGas = GlobalStaffingCrypto.Crypto.Eth.RecommendedGasPrice("fast") * 201000
        Dim gasCost = Math.Ceiling(Await CoinRates.GetAmountFromCoinAsync("ETH", "USDC", needGas).ConfigureAwait(False) * 100D) / 100D
        For Each T In tasks
            Dim R = ds.Tables(0).Select($"name='{T.name}'").FirstOrDefault()
            If R Is Nothing Then Continue For
            Dim Apps = GlobalStaffing.SessionBasket.Apps(CInt(R("id"))).Select($"bankname='{T.fromCoin}' and secretKeyID is not null and deleteDate is null and archiveDate is null and isnull(investTypeID,0)=0")
            Dim coins = R.GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals"))), .bbCoinCode = GlobalStaffing.Common.ConvertString(Row("bbCoinCode")), .bbContractAddress = GlobalStaffing.Common.ConvertString(Row("bbContractAddress")), .isBBNetwork = Row("coinCode").ToString().ToLower().StartsWith("bb"), .Network = Row("network"), .isCredit = GlobalStaffing.Common.ConvertBoolean(Row("isCredit")), .creditCustomerID = GlobalStaffing.Common.ConvertInteger(Row("creditCustomerID"))}).ToList()
            Dim toCoin = coins.FirstOrDefault(Function(x) x.CoinCode = T.toCoin And (x.Network = "BTC" Or x.Network = "ETH" Or (T.toCoin = "TRX" And x.Network = "TRX")))
            Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(CInt(R("id"))).ConfigureAwait(False)
            Dim Profiles = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).ToList
            Dim P = dsProfiles.Tables(0).Select("incomingTransfer=1").FirstOrDefault
            For Each Row In Apps
                Dim coin = coins.FindCoin(Row("bankname").ToString(), Row("network").ToString())
                Dim bal As Decimal
                If (Not String.IsNullOrEmpty(Row("bbWallet").ToString)) Then
                    Dim bbCoin = coins.FindCoin(Row("bbCoinCode").ToString(), "BB")
                    If bbCoin Is Nothing Then Continue For
                    bal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(Row("bbWallet").ToString(), bbCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, bbCoin.Decimals))
                Else
                    bal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(Row("bankID").ToString(), coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                End If
                Dim cost = Math.Floor(Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(coin.CoinCode, R("fiatCode"), bal).ConfigureAwait(False) * 100D) / 100D
                If cost >= gasCost * 3 Then
                    'Dim toAmount = If(T.fromCoin <> T.toCoin, Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(toCoin.CoinCode, R("fiatCode"), cost).ConfigureAwait(False), bal)
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("id", -1))
                    pList.Add(New SqlParameter("@customerID", R("id")))
                    pList.Add(New SqlParameter("@fromWallet", Row("bankID").ToString()))
                    pList.Add(New SqlParameter("@toWallet", T.toWallet))
                    pList.Add(New SqlParameter("@fromCoinCode", coin.CoinCode))
                    pList.Add(New SqlParameter("@toCoinCode", toCoin.CoinCode))
                    pList.Add(New SqlParameter("@fromAmount", -100D))
                    'pList.Add(New SqlParameter("@toAmount", toAmount))
                    pList.Add(New SqlParameter("@fromAmountFixed", 1))
                    pList.Add(New SqlParameter("@fromAmountFiat", cost))
                    pList.Add(New SqlParameter("@toAmountFiat", cost))
                    pList.Add(New SqlParameter("@network", toCoin.Network))
                    pList.Add(New SqlParameter("@fromNetwork", coin.Network))
                    pList.Add(New SqlParameter("@type", eTransactionType.VendorAutoPay))
                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    pList.Add(New SqlParameter("@destinationProfileID", P("id")))
                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                    pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Auto))
                    Dim bbW = Await WalletPoolMgr.bbWallet(Row("bankID").ToString(), coin.CoinCode).ConfigureAwait(False)
                    If bbW IsNot Nothing Then
                        pList.Add(New SqlParameter("@fromWalletBB", bbW.BBaddress))
                    End If
                    bbW = Await WalletPoolMgr.bbWallet(T.toWallet, coin.CoinCode).ConfigureAwait(False)
                    If bbW IsNot Nothing Then
                        pList.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
                    End If
                    If String.Compare(T.provider, "uniswap", True) = 0 Then
                        pList.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.Defi))
                    End If
                    Dim dsSave As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)

                End If
            Next
        Next
    End Sub

    Private Sub frmMassiveMove_Load(sender As Object, e As EventArgs) Handles Me.Load
        HandlerBase.CN = New SqlClient.SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

    End Sub
End Class