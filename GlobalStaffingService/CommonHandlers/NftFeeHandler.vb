Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Diagnostics.Eventing.Reader
Imports System.Globalization
Imports System.Xml.Serialization
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports NBitcoin.Scripting.PubKeyProvider
Imports Nethereum.ABI.CompilationMetadata
Imports Org.BouncyCastle.Asn1

<WorkingPeriod(60)>
Public Class NftFeeHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            If Now.Hour < 1 OrElse (Now.Hour = 1 AndAlso Now.Minute < 20) Then
                Return 'don't process between 12am and 1:20am.. viaBTC stats might not be ready yet
            End If

            'Return

            Dim Profile As DestinationProfile = Nothing
            Dim pList As New List(Of SqlParameter)

            Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetNFTforFee", Nothing).ConfigureAwait(False)
            DS.Tables(0).TableName = "customer"
            DS.Tables(1).TableName = "coin"
            DS.Tables(2).TableName = "nft"
            DS.Tables(3).TableName = "tran"
            DS.Tables(4).TableName = "stat"
            DS.Tables(5).TableName = "dist"
            DS.Tables(6).TableName = "asset"
            DS.Tables(7).TableName = "credit"
            DS.Tables(8).TableName = "harvest"
            DS.Tables(9).TableName = "avgHash"
            DS.Relations.Add("coins", DS.Tables("customer").Columns("customerID"), DS.Tables("coin").Columns("customerID"))
            DS.Relations.Add("nfts", DS.Tables("customer").Columns("customerID"), DS.Tables("nft").Columns("ownerCustomerID"))
            DS.Relations.Add("trans", DS.Tables("nft").Columns("id"), DS.Tables("tran").Columns("nftID"))
            DS.Relations.Add("stats", DS.Tables("nft").Columns("id"), DS.Tables("stat").Columns("nftID"))
            DS.Relations.Add("dists", DS.Tables("nft").Columns("id"), DS.Tables("dist").Columns("nftID"))
            DS.Relations.Add("assets", DS.Tables("nft").Columns("id"), DS.Tables("asset").Columns("nftID"))
            DS.Relations.Add("credits", DS.Tables("customer").Columns("customerID"), DS.Tables("credit").Columns("customerID"))
            DS.Relations.Add("harvests", DS.Tables("nft").Columns("id"), DS.Tables("harvest").Columns("nftID"))
            DS.Relations.Add("avgHash", DS.Tables("nft").Columns("id"), DS.Tables("avgHash").Columns("nftID"))

            For Each rC As DataRow In DS.Tables("customer").Rows
                'If rC("customerID") = 41 Then
                '    Continue For
                'End If

                Dim Coins = rC.GetChildRows("coins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals"))), .bbCoinCode = GlobalStaffing.Common.ConvertString(Row("bbCoinCode")), .bbContractAddress = GlobalStaffing.Common.ConvertString(Row("bbContractAddress")), .isBBNetwork = Row("coinCode").ToString().ToLower().StartsWith("bb"), .Network = Row("network"), .isCredit = GlobalStaffing.Common.ConvertBoolean(Row("isCredit")), .creditCustomerID = GlobalStaffing.Common.ConvertInteger(Row("creditCustomerID")), .isColdStorage = GlobalStaffing.Common.ConvertBoolean(Row("coldStorage"))}).ToList()

                For Each rNFT As DataRow In rC.GetChildRows("nfts")
                    Dim assets = rNFT.GetChildRows("assets").Select(Function(x) New asset() With {.MinerName = x("minerName").ToString.ToLower, .MinerPower = x("minerPower"), .SerialNumber = x("SerialNumber"), .OutputTH = Val(x("OutputTH").ToString)}).ToList

                    'If rNFT("id") <> 192 Then
                    '    Continue For
                    'End If
                    Select Case rNFT("id")
                        Case 206, 217
                            Await CreateInvoices(Coins, rNFT).ConfigureAwait(False)
                            Continue For
                    End Select

                    'skip NFT if no assets assigned to it
                    If assets.Count = 0 Then
                        Continue For
                    End If
                    Debug.Print("addd")
                    'skip NFT if recent statistics were not harvested
                    Dim harvestR = rNFT.GetChildRows("harvests").FirstOrDefault
                    If harvestR Is Nothing OrElse CDate(harvestR("stamp")).AddHours(2) < Now Then
                        Logger.Log("NftFeeHandler.RunAsync", $"NFT Fee was aborted. Fresh statistics is missing. nftid: {rNFT("id").ToString}")
                        Continue For
                    End If

                    Dim notEnoughWarning As Boolean = False
                    Dim mayRunOutWarning As Boolean = False
                    Dim tranR = rNFT.GetChildRows("trans")(0)
                    Dim origCoinCode = tranR("toCoinCode").ToString
                    Dim origNetwork = tranR("network").ToString
                    Dim coinCode = If(rNFT("prefFromAccounID").ToString <> "", rNFT("prefFromCoinCode").ToString, tranR("toCoinCode").ToString)
                    Dim network = If(rNFT("prefFromAccounID").ToString <> "", rNFT("prefFromNetwork").ToString, tranR("network").ToString)
                    Dim fromAddress = If(rNFT("prefFromAccounID").ToString <> "", rNFT("prefFromWallet").ToString, tranR("toWallet").ToString)
                    Dim fromAddressBB = If(rNFT("prefFromAccounID").ToString <> "", rNFT("prefFromWalletBB").ToString, tranR("toWallet").ToString)
                    Dim isFromAddressCold = If(rNFT("prefFromAccountColdStorage").ToString <> "", True, If(rNFT("prefFromWallet").ToString = "" AndAlso tranR("coldStorage").ToString <> "", True, False))
                    Dim tID = GlobalStaffing.Common.ConvertInteger(tranR("id"))
                    Dim createDate As DateTime = tranR("createDate")

                    Dim amountCoin As Decimal = rNFT("totalCoin")
                    Dim fiatCode As String = rNFT("fiatCode")
                    Dim customerID As Integer = rNFT("ownerCustomerID")
                    Dim isBBpowered As Boolean = GlobalStaffing.Common.ConvertBoolean(rNFT("bb"))

                    Dim coin = Coins.FindCoin(origCoinCode, origNetwork)
                    Dim serviceTransactionID As Integer
                    Dim vendorTransactionID As Integer
                    Dim lastDistributionID As Integer = rNFT.GetChildRows("dists").Max(Function(x) CInt(x("id")))

                    Dim serviceFee As Decimal = Val(rNFT("serviceFee"))
                    If serviceFee > 0 AndAlso createDate > GlobalStaffing.Common.ConvertDate(rNFT("lastServiceBillDate")) AndAlso GlobalStaffing.Common.ConvertInteger(rNFT("extServiceFeeID")) = 0 Then
                        Dim fromFeeAmount As Decimal
                        Dim toFeeAmount As Decimal = Math.Round(amountCoin * serviceFee / 100, coin.Decimals)
                        Dim feeAmountFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(origCoinCode, fiatCode, toFeeAmount).ConfigureAwait(False)

                        toFeeAmount = Await CoinRates.GetAmountFromFiatAsync(rNFT("serviceCoinCode"), fiatCode, feeAmountFiat).ConfigureAwait(False)

                        If origCoinCode <> coinCode Then 'paying in different coin
                            fromFeeAmount = Await CoinRates.GetAmountFromFiatAsync(coinCode, fiatCode, feeAmountFiat).ConfigureAwait(False)
                            Dim C As CryptoCoin
                            If fromAddressBB <> "" Then
                                C = Coins.FindCoin(Coins.FindCoin(coinCode, network).bbCoinCode, "BB")
                            Else
                                C = Coins.FindCoin(coinCode, network)
                            End If
                            Dim avail = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(If(fromAddressBB <> "", fromAddressBB, fromAddress), C).ConfigureAwait(False)) / CDec(Math.Pow(10, C.Decimals))
                            If avail < fromFeeAmount Then
                                'not enough funds in the preferred wallet.  take funds from original source
                                coinCode = tranR("toCoinCode").ToString
                                network = tranR("network").ToString
                                fromAddress = tranR("toWallet").ToString
                                fromAddressBB = tranR("toWallet").ToString
                            End If
                        End If

                        fromFeeAmount = Await CoinRates.GetAmountFromFiatAsync(coinCode, fiatCode, feeAmountFiat).ConfigureAwait(False)

                        Profile = Await GetProfileAsync(customerID, "Facility Fee", rNFT("serviceCoinCode"), rNFT("serviceNetwork"), "Facility Fee", "", "", "", "", "", "US").ConfigureAwait(False)

                        pList.Clear()
                        pList.Add(New SqlParameter("@id", -1))
                        pList.Add(New SqlParameter("@customerID", customerID))
                        pList.Add(New SqlParameter("@fromWallet", fromAddress))
                        pList.Add(New SqlParameter("@toWallet", rNFT("serviceWallet")))
                        pList.Add(New SqlParameter("@fromCoinCode", coinCode))
                        pList.Add(New SqlParameter("@toCoinCode", rNFT("serviceCoinCode")))
                        pList.Add(New SqlParameter("@fromAmount", fromFeeAmount))
                        pList.Add(New SqlParameter("@toAmount", toFeeAmount))
                        pList.Add(New SqlParameter("@fromAmountFiat", feeAmountFiat))
                        pList.Add(New SqlParameter("@toAmountFiat", feeAmountFiat))
                        pList.Add(New SqlParameter("@type", If(rNFT("serviceCustomerID").ToString <> customerID.ToString, GlobalStaffing.eTransactionType.VendorAutoPay, eTransactionType.Transfer)))
                        pList.Add(New SqlParameter("@confirmStatus", If(isFromAddressCold, eTransactionStatus.mpcSign, eTransactionStatus.Pending)))
                        pList.Add(New SqlParameter("@confirmDate", Now))
                        pList.Add(New SqlParameter("@parentTransactionID", tID))
                        pList.Add(New SqlParameter("@createBy", DBNull.Value))
                        pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Urgent))
                        pList.Add(New SqlParameter("@destinationProfileID", Profile.ID))
                        pList.Add(New SqlParameter("@notes", $"service {rNFT("name").ToString} id: {rNFT("id").ToString}"))
                        pList.Add(New SqlParameter("@fromNetwork", network))
                        pList.Add(New SqlParameter("@network", rNFT("serviceNetwork")))
                        pList.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))
                        pList.Add(New SqlParameter("@fromWalletBB", fromAddressBB))
                        pList.Add(New SqlParameter("@nftIncomeDistributionIdForFee", lastDistributionID))
                        pList.Add(New SqlParameter("@nftIncomeDistributionFeeTypeID", 1))

                        If Not String.IsNullOrEmpty(rNFT("serviceWalletBB").ToString) Then
                            pList.Add(New SqlParameter("@toWalletBB", rNFT("serviceWalletBB")))
                        End If
                        Dim dt As DataTable = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                        serviceTransactionID = dt.Rows(0)("id")

                        If rNFT("serviceCustomerID").ToString <> customerID.ToString Then
                            Dim PrivateInvoice = New GlobalStaffing.Invoice With {.items = New List(Of GlobalStaffing.InvoiceItem)}
                            PrivateInvoice.addressID = Profile.addressID
                            PrivateInvoice.memo = $"{rNFT("name").ToString} id: {rNFT("id").ToString}"
                            Dim newItem As New GlobalStaffing.InvoiceItem
                            newItem.Item = "service fee"
                            newItem.Price = feeAmountFiat
                            newItem.Qty = 1
                            newItem.Description = ""
                            PrivateInvoice.items.Add(newItem)
                            Await PrivateInvoice.SaveAsync(CN, customerID, 1, serviceTransactionID).ConfigureAwait(False)
                        End If
                    End If


                    If Val(rNFT("vendorAppID")) > 0 Then
                        If rNFT("vendorFees").ToString <> "" AndAlso createDate > GlobalStaffing.Common.ConvertDate(rNFT("lastVendorBillDate")) AndAlso GlobalStaffing.Common.ConvertInteger(rNFT("extHostingFeeID")) = 0 Then

                            Dim serializer As New XmlSerializer(GetType(List(Of NFTFeeDetail)))
                            Dim temp = New IO.StringReader(rNFT("vendorFees"))
                            Dim feesDetails As List(Of NFTFeeDetail) = serializer.Deserialize(temp)

                            If feesDetails.Any(Function(x) x.valueF > 0 OrElse x.valueP > 0) Then

                                If rNFT("baseCost") < 0 Then
                                    Throw New Exception("NFT " & rNFT("id") & " - base market cost is not available")
                                End If

                                Dim previousDistribution = GlobalStaffing.Common.ConvertDate(rNFT("lastVendorBillDate"))
                                previousDistribution = New DateTime(previousDistribution.Year, previousDistribution.Month, previousDistribution.Day)
                                Dim units = rNFT.GetChildRows("stats").Select(Function(x) New unit() With {
                                                                                            .dt = x("dt"),
                                                                                            .active = x("active"),
                                                                                            .total = x("total"),
                                                                                            .hr = x("hr"),
                                                                                            .hashrate = x("hashrate"),
                                                                                            .rejectRate = x("rejectRate"),
                                                                                            .inactiveWorkers = If(x("inactive").ToString = "", Nothing, Split(x("inactive").ToString.ToLower, ",").ToList),
                                                                                            .registredWorkers = GlobalStaffing.Common.ConvertInteger(x("registredWorkers"))}).ToList
                                units.Sort()

                                If assets.FirstOrDefault(Function(x) x.OutputTH = 0) IsNot Nothing Then
                                    Throw New Exception("NFT " & rNFT("id") & " - asset output is not defined")
                                End If

                                Dim fees As New List(Of NFTFeeDetail)
                                Dim prevHourActiveUnits As Long
                                Dim prevHourHashrate As Decimal

                                If previousDistribution < Today Then
                                    fees.AddRange(feesDetails.Where(Function(x) x.valueP > 0))

                                    Dim dayMultiplier = DateDiff(DateInterval.Day, previousDistribution, Today)

                                    For countD As Integer = 0 To dayMultiplier - 1
                                        Dim newdt = previousDistribution.AddDays(countD)

                                        For countH As Integer = 0 To 23
                                            Dim hour As Integer = countH

                                            Dim latestUnits As unit

                                            latestUnits = units.FirstOrDefault(Function(x) x.dt = newdt AndAlso x.hr = hour)
                                            If latestUnits?.total > 0 Then
                                                'do nothing . found correct record
                                            Else
                                                'try take something for earlier hour
                                                latestUnits = units.LastOrDefault(Function(x) x.dt = newdt AndAlso x.hr < hour)

                                                If latestUnits?.total > 0 Then
                                                    'do nothing . found correct record
                                                Else
                                                    'try to take something for earlier day
                                                    latestUnits = units.LastOrDefault(Function(x) x.dt < newdt)

                                                    If latestUnits?.total > 0 Then
                                                        'do nothing . found correct record
                                                    Else
                                                        Dim lastDepositDt = GlobalStaffing.Common.ConvertDate(rNFT("lastDepositDt"))
                                                        'try to take first active hour between deposits
                                                        latestUnits = units.FirstOrDefault(Function(x) x.active > 0 AndAlso x.dt >= newdt AndAlso x.hr >= hour AndAlso x.dt < lastDepositDt)
                                                        If latestUnits?.total > 0 Then
                                                            'do nothing . found correct record
                                                        Else
                                                            Dim startDate = GlobalStaffing.Common.ConvertDate(rNFT("startDate"))
                                                            startDate = New DateTime(startDate.Year, startDate.Month, startDate.Day)

                                                            If startDate.AddDays(3) >= newdt Then
                                                                'very first distribution. and units turned on later in a day
                                                                Dim u = units.FirstOrDefault(Function(x) x.dt = newdt)
                                                                Dim liveU = units.Where(Function(x) x.hashrate > 0)
                                                                If u Is Nothing AndAlso (liveU.Count = 0 OrElse liveU.Min(Function(X) X.dt) > newdt) Then
                                                                    'units didn't turned on on this date yet
                                                                    Continue For
                                                                ElseIf u.hr > hour OrElse u.hashrate = -1 Then
                                                                    'units didn't turned on on this hour yet
                                                                    Continue For
                                                                Else
                                                                    Throw New gsException($"Active units are not available for calculation of {newdt.ToShortDateString} hour: {countH} [nft:{rNFT("id")}]")
                                                                End If
                                                            Else
                                                                If units.FirstOrDefault(Function(x) x.dt = newdt) IsNot Nothing AndAlso units.FirstOrDefault(Function(x) x.dt = lastDepositDt) IsNot Nothing Then
                                                                    'data is there . but units were turned off during this day
                                                                    Continue For
                                                                Else
                                                                    Throw New gsException($"Active units are not available for calculation of {newdt.ToShortDateString} hour: {countH} [nft:{rNFT("id")}]")
                                                                End If
                                                            End If
                                                        End If

                                                    End If
                                                End If
                                            End If

                                            If latestUnits.hashrate < 0 Then
                                                'hashrate for the hour wasn't collected yet.  skip, and try it in an hour
                                                Continue For
                                            End If

                                            For Each X In feesDetails.Where(Function(z) z.valueF > 0 AndAlso (latestUnits?.active > 0 OrElse z.flatHarvestDriven = False))
                                                Dim D As NFTFeeDetail
                                                Dim output As New List(Of NFTFeeDetail)

                                                If X.Description = "hosting" Then
                                                    Dim valueF As Decimal = 0
                                                    Dim count As Int16 = 0

                                                    Dim allWatts = assets.Sum(Function(z) z.MinerPower) * 1000
                                                    Dim allTH = assets.Sum(Function(z) z.OutputTH)

                                                    Dim adjustedBase = allWatts / allTH
                                                    Dim cooling = CDec(Val(X.extras.FirstOrDefault(Function(z) z.name = "cooling")?.value))
                                                    Dim power = CDec(Val(X.extras.FirstOrDefault(Function(z) z.name = "power")?.value))

                                                    Dim hashrateTH = (latestUnits.hashrate + 0.001) / 1000 + 'convert GH to TH
                                                                       ((latestUnits.hashrate + 0.001) / 1000 * latestUnits.rejectRate / 100) '(latestUnits.rejectRate / 100 * allTH)

                                                    Dim kwUsed = Math.Ceiling(hashrateTH * adjustedBase / 1000D)
                                                    Dim cost = CDec(rNFT("locationCost") + rNFT("baseCost"))
                                                    If cost <= 0 Then
                                                        Throw New gsException($"Location cost is not defined. [nft:{rNFT("id")}]")
                                                    End If
                                                    D = New NFTFeeDetail With {
                                                       .groupName = $"Hosting {newdt.ToShortDateString}",
                                                       .dt = newdt,
                                                       .hr = hour,
                                                       .Description = $"{CultureInfo.CurrentCulture.TextInfo.ToTitleCase(X.Description)} {kwUsed}kW  @{FormatCurrency(cost, 3)}",
                                                       .flatHarvestDriven = X.flatHarvestDriven,
                                                       .units = 1,
                                                       .valueF = Math.Ceiling(cost * kwUsed * 10000D) / 10000D,
                                                       .indexValue = kwUsed,
                                                       .indexValue2 = Math.Ceiling(hashrateTH * 10000D) / 10000D,
                                                       .indexValue3 = Math.Ceiling(allWatts * 10000D) / 10000D,
                                                       .indexValue4 = Math.Ceiling(allTH * 10000D) / 10000D}
                                                    output.Add(D)

                                                    If prevHourHashrate > 0 Then
                                                        If latestUnits.active > 0 Then
                                                            If prevHourActiveUnits > 0 Then
                                                                If latestUnits.hashrate > prevHourHashrate * 1000 Then
                                                                    'units might of been down prev hour, and ramping up
                                                                    Dim avgR = rNFT.GetChildRows("avgHash").Max(Function(z) CDec(z("stamp")))
                                                                    If avgR = 0 OrElse latestUnits.hashrate > avgR * 3 Then
                                                                        Throw New gsException($"Abnormar hashrate spike detected {newdt.ToShortDateString} hour: {countH} [nft:{rNFT("id")}] avg: {Math.Floor(avgR)} reported: {Math.Floor(latestUnits.hashrate)}")
                                                                    End If
                                                                End If
                                                            End If
                                                        End If
                                                    End If
                                                    prevHourActiveUnits = latestUnits.active
                                                    prevHourHashrate = latestUnits.hashrate

                                                    If cooling > 0 Then
                                                        Dim kwUsed2 = Math.Round(kwUsed * cooling, 3)
                                                        D = New NFTFeeDetail With {
                                                       .groupName = "Hosting " & newdt.ToShortDateString,
                                                       .dt = newdt,
                                                       .hr = hour,
                                                       .Description = "Cooling " & kwUsed2 & "kW",
                                                       .flatHarvestDriven = X.flatHarvestDriven,
                                                       .units = 1,
                                                       .valueF = Math.Ceiling(cost * kwUsed2 * 10000D) / 10000D,
                                                       .indexValue = kwUsed2}
                                                        output.Add(D)
                                                    End If

                                                    If power > 0 Then
                                                        Dim kwUsed2 = Math.Round(kwUsed * power, 3)
                                                        D = New NFTFeeDetail With {
                                                       .groupName = "Hosting " & newdt.ToShortDateString,
                                                       .dt = newdt,
                                                       .hr = hour,
                                                       .Description = "Transformer Loss " & kwUsed2 & "kW",
                                                       .flatHarvestDriven = X.flatHarvestDriven,
                                                       .units = 1,
                                                       .valueF = Math.Ceiling(cost * kwUsed2 * 10000D) / 10000D,
                                                       .indexValue = kwUsed2}
                                                        output.Add(D)
                                                    End If

                                                Else '"service"
                                                    D = New NFTFeeDetail With {
                                                   .groupName = "Management " & newdt.ToShortDateString,
                                                   .dt = newdt,
                                                   .hr = hour,
                                                   .Description = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(X.Description),
                                                   .flatHarvestDriven = X.flatHarvestDriven,
                                                   .units = If(X.flatHarvestDriven, latestUnits.active, latestUnits.total),
                                                   .valueF = Math.Ceiling((X.valueF / 24) * 10000D) / 10000D}
                                                    output.Add(D)
                                                End If

                                                For Each z In output
                                                    z.totalFiat = Math.Ceiling(z.valueF * z.units * 10000D) / 10000D
                                                Next

                                                fees.AddRange(output)
                                            Next

                                        Next
                                    Next
                                End If

                                If fees.Count = 0 Then
                                    Continue For
                                End If

                                For Each f In fees
                                    Await f.PopulateAmount(amountCoin, coin, fiatCode).ConfigureAwait(False)
                                Next

                                Dim totalFiat As Decimal = fees.Sum(Function(x) x.totalFiat)
                                Dim toTotalCoin As Decimal = fees.Sum(Function(x) x.totalCoin)
                                '"Wattum Management Inc.",
                                Profile = Await GetProfileAsync(customerID, $"Hosting Fee - {rNFT("company").ToString}", rNFT("vendorCoinCode"), rNFT("vendorNetwork"), rNFT("company").ToString, rNFT("address1").ToString, rNFT("address2").ToString, rNFT("city").ToString, rNFT("state").ToString, rNFT("zip").ToString, rNFT("country").ToString).ConfigureAwait(False)

                                Dim PrivateInvoice = New GlobalStaffing.Invoice
                                PrivateInvoice.addressID = Profile.addressID
                                PrivateInvoice.memo = $"{rNFT("name").ToString} id: {rNFT("id").ToString}"
                                PrivateInvoice.items = fees.Select(Function(x)
                                                                       Dim price As Decimal
                                                                       If x.valueP > 0 Then
                                                                           price = x.totalFiat
                                                                       Else
                                                                           price = x.valueF
                                                                       End If
                                                                       Return New InvoiceItem With {
                                                                        .Item = x.Description & " " & x.dt.ToShortDateString & " " & x.hr & "hr",
                                                                        .Qty = Math.Max(x.units, 1),
                                                                        .Description = "",
                                                                        .Price = price,
                                                                        .GroupName = x.groupName,
                                                                        .startDate = CDate(x.dt.ToShortDateString).AddHours(x.hr),
                                                                        .endDate = CDate(x.dt.ToShortDateString).AddHours(x.hr + 1).AddSeconds(-1),
                                                                        .indexValue = x.indexValue,
                                                                        .indexValue2 = x.indexValue2,
                                                                        .indexValue3 = x.indexValue3,
                                                                        .indexValue4 = x.indexValue4
                                                                    }
                                                                   End Function).ToList
                                Await PrivateInvoice.SaveAsync(CN, customerID, 1, 0).ConfigureAwait(False)

                                Dim dt As DataTable
                                Dim creditRows = rC.GetChildRows("credits")
                                Dim couponRow = creditRows.FirstOrDefault(Function(x) x("bankName").ToString.ToUpper = "BBWCP" AndAlso
                                                                               GlobalStaffing.Common.ConvertDecimal(x("balance")) > 0)
                                If couponRow IsNot Nothing Then 'allow 15% of the bill to be paid by coupon
                                    Dim total As Decimal = Math.Min(Math.Floor(GlobalStaffing.Common.ConvertDecimal(couponRow("balance")) * 10000) / 10000, totalFiat * 0.15)
                                    total = Math.Ceiling(total * 10000) / 10000

                                    pList.Clear()
                                    pList.Add(New SqlParameter("@id", -1))
                                    pList.Add(New SqlParameter("@customerID", customerID))
                                    pList.Add(New SqlParameter("@fromWallet", couponRow("bankID").ToString))
                                    pList.Add(New SqlParameter("@toWallet", rNFT("vendorWalletCredit")))
                                    pList.Add(New SqlParameter("@fromCoinCode", couponRow("bankName").ToString))
                                    pList.Add(New SqlParameter("@toCoinCode", couponRow("bankName").ToString))
                                    pList.Add(New SqlParameter("@fromAmount", total))
                                    pList.Add(New SqlParameter("@toAmount", total))
                                    pList.Add(New SqlParameter("@fromAmountFiat", total))
                                    pList.Add(New SqlParameter("@toAmountFiat", total))
                                    pList.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.VendorAutoPay))
                                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                                    pList.Add(New SqlParameter("@confirmDate", Now))
                                    pList.Add(New SqlParameter("@parentTransactionID", tID))
                                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                    pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Urgent))
                                    pList.Add(New SqlParameter("@destinationProfileID", Profile.ID))
                                    pList.Add(New SqlParameter("@notes", $"hosting {rNFT("name").ToString} id: {rNFT("id").ToString}"))
                                    pList.Add(New SqlParameter("@fromNetwork", "BB"))
                                    pList.Add(New SqlParameter("@network", "BB"))
                                    pList.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))
                                    pList.Add(New SqlParameter("@fromWalletBB", DBNull.Value))
                                    pList.Add(New SqlParameter("@toWalletBB", DBNull.Value))
                                    pList.Add(New SqlParameter("@externalPrivateInvoiceID", PrivateInvoice.id))
                                    pList.Add(New SqlParameter("@nftIncomeDistributionIdForFee", lastDistributionID))
                                    pList.Add(New SqlParameter("@nftIncomeDistributionFeeTypeID", 2))
                                    dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                                    vendorTransactionID = dt.Rows(0)("id")

                                    totalFiat -= total
                                End If

                                Dim creditRow = creditRows.FirstOrDefault(Function(x) x("bankName").ToString.ToUpper = "BBWCR" AndAlso
                                                                               GlobalStaffing.Common.ConvertDecimal(x("balance")) > 0)
                                If creditRow IsNot Nothing Then 'allow to pay with credit
                                    Dim total As Decimal = Math.Min(Math.Floor(GlobalStaffing.Common.ConvertDecimal(creditRow("balance")) * 10000) / 10000, totalFiat)
                                    total = Math.Ceiling(total * 10000) / 10000

                                    pList.Clear()
                                    pList.Add(New SqlParameter("@id", -1))
                                    pList.Add(New SqlParameter("@customerID", customerID))
                                    pList.Add(New SqlParameter("@fromWallet", creditRow("bankID").ToString))
                                    pList.Add(New SqlParameter("@toWallet", rNFT("vendorWalletCredit")))
                                    pList.Add(New SqlParameter("@fromCoinCode", creditRow("bankName").ToString))
                                    pList.Add(New SqlParameter("@toCoinCode", creditRow("bankName").ToString))
                                    pList.Add(New SqlParameter("@fromAmount", total))
                                    pList.Add(New SqlParameter("@toAmount", total))
                                    pList.Add(New SqlParameter("@fromAmountFiat", total))
                                    pList.Add(New SqlParameter("@toAmountFiat", total))
                                    pList.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.VendorAutoPay))
                                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                                    pList.Add(New SqlParameter("@confirmDate", Now))
                                    pList.Add(New SqlParameter("@parentTransactionID", tID))
                                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                    pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Urgent))
                                    pList.Add(New SqlParameter("@destinationProfileID", Profile.ID))
                                    pList.Add(New SqlParameter("@notes", $"hosting {rNFT("name").ToString} id: {rNFT("id").ToString}"))
                                    pList.Add(New SqlParameter("@fromNetwork", "BB"))
                                    pList.Add(New SqlParameter("@network", "BB"))
                                    pList.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))
                                    pList.Add(New SqlParameter("@fromWalletBB", DBNull.Value))
                                    pList.Add(New SqlParameter("@toWalletBB", DBNull.Value))
                                    pList.Add(New SqlParameter("@externalPrivateInvoiceID", PrivateInvoice.id))
                                    pList.Add(New SqlParameter("@nftIncomeDistributionIdForFee", lastDistributionID))
                                    pList.Add(New SqlParameter("@nftIncomeDistributionFeeTypeID", 2))
                                    dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                                    vendorTransactionID = dt.Rows(0)("id")

                                    If totalFiat - total > 0 Then
                                        notEnoughWarning = True
                                    Else
                                        If totalFiat * 2.1 > GlobalStaffing.Common.ConvertDecimal(creditRow("balance")) Then
                                            mayRunOutWarning = True
                                        End If
                                    End If

                                    totalFiat -= total
                                End If

                                If totalFiat > 0 Then
                                    If couponRow IsNot Nothing OrElse creditRow IsNot Nothing Then
                                        'recalculate coinAmoun since fiat total decreased with use of credits
                                        toTotalCoin = Await CoinRates.GetAmountFromFiatAsync(coinCode, fiatCode, totalFiat).ConfigureAwait(False)
                                    End If

                                    Dim fromTotalCoin As Decimal
                                    If origCoinCode <> coinCode Then 'paying in different coin
                                        fromTotalCoin = Await CoinRates.GetAmountFromFiatAsync(coinCode, fiatCode, totalFiat).ConfigureAwait(False)

                                        Dim C As CryptoCoin
                                        If fromAddressBB <> "" Then
                                            C = Coins.FindCoin(Coins.FindCoin(coinCode, network).bbCoinCode, "BB")
                                        Else
                                            C = Coins.FindCoin(coinCode, network)
                                        End If
                                        Dim avail = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(If(fromAddressBB <> "", fromAddressBB, fromAddress), C).ConfigureAwait(False)) / CDec(Math.Pow(10, C.Decimals))
                                        If avail < fromTotalCoin Then
                                            'not enough funds in the preferred wallet.  take funds from original source if there is at leat $10
                                            If tranR("forwardBalance") = 0 And isBBpowered Then
                                                Dim sourceCoin = Coins.FindCoin(Coins.FindCoin(tranR("toCoinCode").ToString, tranR("network").ToString).bbCoinCode, "BB")
                                                Dim sourceAvail = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(tranR("toWallet").ToString, sourceCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, C.Decimals))
                                                Dim sourceFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(sourceCoin.CoinCode, fiatCode, sourceAvail).ConfigureAwait(False)

                                                If sourceFiat > 10 Then
                                                    coinCode = tranR("toCoinCode").ToString
                                                    network = tranR("network").ToString
                                                    fromAddress = tranR("toWallet").ToString
                                                    fromAddressBB = tranR("toWallet").ToString

                                                    fromTotalCoin = toTotalCoin
                                                End If
                                            End If

                                            notEnoughWarning = True
                                        Else
                                            If fromTotalCoin * 2.1 > avail Then
                                                mayRunOutWarning = True
                                            End If
                                        End If
                                    Else
                                        fromTotalCoin = toTotalCoin
                                    End If

                                    Dim availVendor As Decimal
                                    If coinCode = tranR("toCoinCode").ToString AndAlso fromAddress = tranR("toWallet").ToString AndAlso fromAddressBB = tranR("toWallet").ToString AndAlso network = tranR("network").ToString Then
                                        'if paying with original source make sure there is enough funds to cover it.  take as much as possible if not enough
                                        Dim C As CryptoCoin
                                        If fromAddressBB <> "" Then
                                            C = Coins.FindCoin(Coins.FindCoin(coinCode, network).bbCoinCode, "BB")
                                        Else
                                            C = Coins.FindCoin(coinCode, network)
                                        End If
                                        Dim avail = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(If(fromAddressBB <> "", fromAddressBB, fromAddress), C).ConfigureAwait(False)) / CDec(Math.Pow(10, C.Decimals))
                                        Dim availFiat = Await GlobalStaffing.CoinRates.ConvertAmountAsync(coinCode, fiatCode, avail).ConfigureAwait(False)
                                        If availFiat > 0 AndAlso Math.Floor(availFiat) < Math.Floor(totalFiat) Then
                                            availVendor = Await GlobalStaffing.CoinRates.ConvertAmountAsync(fiatCode, rNFT("vendorCoinCode"), availFiat).ConfigureAwait(False)
                                            'take full balance
                                            pList.Clear()
                                            pList.Add(New SqlParameter("@id", -1))
                                            pList.Add(New SqlParameter("@customerID", customerID))
                                            pList.Add(New SqlParameter("@fromWallet", fromAddress))
                                            pList.Add(New SqlParameter("@toWallet", rNFT("vendorWallet")))
                                            pList.Add(New SqlParameter("@fromCoinCode", coinCode))
                                            pList.Add(New SqlParameter("@toCoinCode", rNFT("vendorCoinCode")))
                                            pList.Add(New SqlParameter("@fromAmount", avail))
                                            pList.Add(New SqlParameter("@toAmount", availVendor))
                                            pList.Add(New SqlParameter("@fromAmountFiat", availFiat))
                                            pList.Add(New SqlParameter("@toAmountFiat", availFiat))
                                            pList.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.VendorAutoPay))
                                            pList.Add(New SqlParameter("@confirmStatus", If(isFromAddressCold, eTransactionStatus.mpcSign, eTransactionStatus.Pending)))
                                            pList.Add(New SqlParameter("@confirmDate", Now))
                                            pList.Add(New SqlParameter("@parentTransactionID", tID))
                                            pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                            pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Urgent))
                                            pList.Add(New SqlParameter("@destinationProfileID", Profile.ID))
                                            pList.Add(New SqlParameter("@notes", $"hosting {rNFT("name").ToString} id: {rNFT("id").ToString}"))
                                            pList.Add(New SqlParameter("@fromNetwork", network))
                                            pList.Add(New SqlParameter("@network", rNFT("vendorNetwork")))
                                            pList.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))

                                            pList.Add(New SqlParameter("@fromWalletBB", fromAddressBB))
                                            If Not String.IsNullOrEmpty(rNFT("vendorWalletBB").ToString) Then
                                                pList.Add(New SqlParameter("@toWalletBB", rNFT("vendorWalletBB")))
                                            End If
                                            pList.Add(New SqlParameter("@externalPrivateInvoiceID", PrivateInvoice.id))
                                            pList.Add(New SqlParameter("@nftIncomeDistributionIdForFee", lastDistributionID))
                                            pList.Add(New SqlParameter("@nftIncomeDistributionFeeTypeID", 2))
                                            dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                                            vendorTransactionID = dt.Rows(0)("id")

                                            fromTotalCoin -= avail
                                            toTotalCoin -= avail
                                            totalFiat -= availFiat
                                        End If
                                    End If

                                    availVendor = Await GlobalStaffing.CoinRates.ConvertAmountAsync(fiatCode, rNFT("vendorCoinCode"), totalFiat).ConfigureAwait(False)
                                    pList.Clear()
                                    pList.Add(New SqlParameter("@id", -1))
                                    pList.Add(New SqlParameter("@customerID", customerID))
                                    pList.Add(New SqlParameter("@fromWallet", fromAddress))
                                    pList.Add(New SqlParameter("@toWallet", rNFT("vendorWallet")))
                                    pList.Add(New SqlParameter("@fromCoinCode", coinCode))
                                    pList.Add(New SqlParameter("@toCoinCode", rNFT("vendorCoinCode")))
                                    pList.Add(New SqlParameter("@fromAmount", fromTotalCoin))
                                    pList.Add(New SqlParameter("@toAmount", availVendor))
                                    pList.Add(New SqlParameter("@fromAmountFiat", totalFiat))
                                    pList.Add(New SqlParameter("@toAmountFiat", totalFiat))
                                    pList.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.VendorAutoPay))
                                    pList.Add(New SqlParameter("@confirmStatus", If(isFromAddressCold, eTransactionStatus.mpcSign, eTransactionStatus.Pending)))
                                    pList.Add(New SqlParameter("@confirmDate", Now))
                                    pList.Add(New SqlParameter("@parentTransactionID", tID))
                                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                    pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Urgent))
                                    pList.Add(New SqlParameter("@destinationProfileID", Profile.ID))
                                    pList.Add(New SqlParameter("@notes", $"hosting {rNFT("name").ToString} id: {rNFT("id").ToString}"))
                                    pList.Add(New SqlParameter("@fromNetwork", network))
                                    pList.Add(New SqlParameter("@network", rNFT("vendorNetwork")))
                                    pList.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))

                                    pList.Add(New SqlParameter("@fromWalletBB", fromAddressBB))
                                    If Not String.IsNullOrEmpty(rNFT("vendorWalletBB").ToString) Then
                                        pList.Add(New SqlParameter("@toWalletBB", rNFT("vendorWalletBB")))
                                    End If
                                    pList.Add(New SqlParameter("@externalPrivateInvoiceID", PrivateInvoice.id))
                                    pList.Add(New SqlParameter("@nftIncomeDistributionIdForFee", lastDistributionID))
                                    pList.Add(New SqlParameter("@nftIncomeDistributionFeeTypeID", 2))
                                    dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                                    vendorTransactionID = dt.Rows(0)("id")
                                End If

                            End If
                        End If

                    End If

                    If (GlobalStaffing.Common.ConvertInteger(rNFT("extServiceFeeID")) > 0 OrElse serviceTransactionID > 0 OrElse serviceFee = 0) AndAlso
                        (GlobalStaffing.Common.ConvertInteger(rNFT("extHostingFeeID")) > 0 OrElse vendorTransactionID > 0 OrElse Val(rNFT("vendorAppID")) = 0) Then
                        'don't mark complete if service or hosting wasn't recorded yet
                        For Each r As DataRow In rNFT.GetChildRows("dists")
                            pList.Clear()
                            pList.Add(New SqlParameter("@id", r("id")))
                            pList.Add(New SqlParameter("@feeIssued", 1))
                            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveNftIncomeDistribution", pList.ToArray()).ConfigureAwait(False)
                        Next
                    End If

                    If mayRunOutWarning OrElse notEnoughWarning Then
                        Dim themeURL = rC("url").ToString
                        Dim theme = Global.GlobalStaffing.SessionBasket.CurrentTheme(themeURL)
                        Dim subject As String = ""
                        Dim body As String = ""

                        If notEnoughWarning Then
                            subject = "You Hosting Account needs attention"
                            body = $"<p>Your Hosting account ran out Of funds And recent invoice was covered by mined coin.  Please replenish your hosting account If you would Like To Continue To pay your hosting bill With different coin.</p><p>We appreciate your business And thank you For being a loyal customer Of {rNFT("company").ToString}</p><p>Sincerely, <br/>{rNFT("company").ToString} Team</p>"
                        ElseIf mayRunOutWarning Then
                            subject = "You Hosting Account may ran out Of funds soon"
                            body = $"<p>Your Hosting account balance Is low And might Not be enough To cover Next hosting invoice.  Please replenish your hosting account If you would Like To Continue To pay your hosting bill With different coin.</p><p>We appreciate your business And thank you For being a loyal customer Of {rNFT("company").ToString}.</p><p>Sincerely, <br/>{rNFT("company").ToString} Team</p>"
                        End If
                        theme.SendEmail(rC("emailAddress").ToString, subject, body, "")
                    End If
                Next

            Next
        Catch ex As Exception
            Logger.Log("NftFeeHandler.RunAsync", ex)
        End Try
    End Function

    Private Async Function GetProfileAsync(CustomerID As Integer, Name As String, coinCode As String, network As String, company As String, address1 As String, address2 As String, city As String, state As String, zip As String, country As String) As Task(Of DestinationProfile)
        Dim DT As DataTable = (Await SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)).Tables(0)
        Dim rows As DataRow() = DT.Select("name = '" & Name & "'")

        If rows.Count > 0 Then
            Return New DestinationProfile(rows(0))
        Else
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim privateAddressID As Integer = 0
            Dim params As List(Of SqlParameter)

            rows = SessionBasket.Addresses(CustomerID).Select("type=1 and name = '" & Name & "'")
            If rows.Count > 0 Then
                privateAddressID = rows(0)("id")
            Else
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", CustomerID))
                params.Add(New SqlParameter("@company", company))
                params.Add(New SqlParameter("@address1", address1))
                params.Add(New SqlParameter("@address2", address2))
                params.Add(New SqlParameter("@city", city))
                params.Add(New SqlParameter("@state", state))
                params.Add(New SqlParameter("@zip", zip))
                params.Add(New SqlParameter("@country", country))
                params.Add(New SqlParameter("@name", Name))
                params.Add(New SqlParameter("@emailAddress", ""))
                params.Add(New SqlParameter("@phone", ""))
                params.Add(New SqlParameter("@type", 1))
                params.Add(New SqlParameter("@accountingVendor", ""))
                params.Add(New SqlParameter("@accountingCategory", ""))
                params.Add(New SqlParameter("@createBy", DBNull.Value))

                DT = Await DB.ExecuteDTAsync(CN, "spSaveAddress", params.ToArray).ConfigureAwait(False)
                privateAddressID = DT.Rows(0).Item("id")

                SessionBasket.Addresses(CustomerID) = Nothing
            End If

            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@customerID", CustomerID))
            params.Add(New SqlParameter("@createBy", DBNull.Value))
            params.Add(New SqlParameter("@name", Name))
            params.Add(New SqlParameter("@description", ""))
            params.Add(New SqlParameter("@AddressID", privateAddressID))
            params.Add(New SqlParameter("@Type", eDestinationProfileType.Wallet))
            params.Add(New SqlParameter("@destinationWallet", ""))
            params.Add(New SqlParameter("@toCoinCode", coinCode))
            params.Add(New SqlParameter("@preferredNetwork", network))
            params.Add(New SqlParameter("@AnonymousType", 0))
            params.Add(New SqlParameter("@versionStamp", DBNull.Value))

            DT = Await DB.ExecuteDTAsync(CN, "spSaveProfile", params.ToArray).ConfigureAwait(False)
            Dim ID As Integer = DT.Rows(0).Item("id")

            SessionBasket.ResetProfilesForCustomer(CustomerID)
            rows = (Await SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)).Tables(0).Select("id=" & ID)
            Return New DestinationProfile(rows(0))
        End If
    End Function

    Private Async Function CreateInvoices(Coins As List(Of CryptoCoin), rNFT As DataRow) As Task(Of Boolean)
        Dim assets = rNFT.GetChildRows("assets").Select(Function(x) New asset() With {.MinerName = x("minerName").ToString.ToLower, .MinerPower = x("minerPower"), .SerialNumber = x("SerialNumber"), .OutputTH = Val(x("OutputTH").ToString)}).ToList
        'If rNFT("id") <> 190 AndAlso rNFT("id") <> 188 Then
        '    Continue For
        'End If

        'skip NFT if no assets assigned to it
        If assets.Count = 0 Then
            Return False
        End If

        Dim harvestR = rNFT.GetChildRows("harvests").FirstOrDefault
        If harvestR Is Nothing OrElse CDate(harvestR("stamp")).AddHours(2) < Now Then
            Logger.Log("NftFeeHandler.RunAsync", $"NFT Fee was aborted. Fresh statistics is missing. nftid: {rNFT("id").ToString}")
            Return False
        End If


        Dim tranR = rNFT.GetChildRows("trans")(0)
        Dim origCoinCode = tranR("toCoinCode").ToString
        Dim origNetwork = tranR("network").ToString
        Dim coinCode = If(rNFT("prefFromAccounID").ToString <> "", rNFT("prefFromCoinCode").ToString, tranR("toCoinCode").ToString)
        Dim network = If(rNFT("prefFromAccounID").ToString <> "", rNFT("prefFromNetwork").ToString, tranR("network").ToString)
        Dim fromAddress = If(rNFT("prefFromAccounID").ToString <> "", rNFT("prefFromWallet").ToString, tranR("toWallet").ToString)
        Dim fromAddressBB = If(rNFT("prefFromAccounID").ToString <> "", rNFT("prefFromWalletBB").ToString, tranR("toWallet").ToString)
        Dim isFromAddressCold = If(rNFT("prefFromAccountColdStorage").ToString <> "", True, If(rNFT("prefFromWallet").ToString = "" AndAlso tranR("coldStorage").ToString <> "", True, False))
        Dim tID = GlobalStaffing.Common.ConvertInteger(tranR("id"))
        Dim createDate As DateTime = tranR("createDate")

        Dim amountCoin As Decimal = rNFT("totalCoin")
        Dim fiatCode As String = rNFT("fiatCode")
        Dim customerID As Integer = rNFT("ownerCustomerID")
        Dim isBBpowered As Boolean = GlobalStaffing.Common.ConvertBoolean(rNFT("bb"))

        Dim coin = Coins.FindCoin(origCoinCode, origNetwork)
        Dim lastDistributionID As Integer = rNFT.GetChildRows("dists").Max(Function(x) CInt(x("id")))

        If Val(rNFT("vendorAppID")) > 0 AndAlso rNFT("vendorFees").ToString <> "" Then
            Dim serializer As New XmlSerializer(GetType(List(Of NFTFeeDetail)))
            Dim temp = New IO.StringReader(rNFT("vendorFees"))
            Dim feesDetails As List(Of NFTFeeDetail) = serializer.Deserialize(temp)

            If feesDetails.Any(Function(x) x.valueF > 0 OrElse x.valueP > 0) Then
                If rNFT("baseCost") < 0 Then
                    Throw New Exception("NFT " & rNFT("id") & " - base market cost is not available")
                End If

                Dim previousDistribution = GlobalStaffing.Common.ConvertDate(rNFT("lastVendorBillDate"))
                previousDistribution = New DateTime(previousDistribution.Year, previousDistribution.Month, previousDistribution.Day)
                Dim units = rNFT.GetChildRows("stats").Select(Function(x) New unit() With {
                                                                                            .dt = x("dt"),
                                                                                            .active = x("active"),
                                                                                            .total = x("total"),
                                                                                            .hr = x("hr"),
                                                                                            .hashrate = x("hashrate"),
                                                                                            .rejectRate = x("rejectRate"),
                                                                                            .inactiveWorkers = If(x("inactive").ToString = "", Nothing, Split(x("inactive").ToString.ToLower, ",").ToList),
                                                                                            .registredWorkers = GlobalStaffing.Common.ConvertInteger(x("registredWorkers"))}).ToList
                units.Sort()

                If assets.FirstOrDefault(Function(x) x.OutputTH = 0) IsNot Nothing Then
                    Throw New Exception("NFT " & rNFT("id") & " - asset output is not defined")
                End If

                Dim prevHourActiveUnits As Long
                Dim prevHourHashrate As Decimal

                Dim fees As New List(Of NFTFeeDetail)

                Dim locationCostBreakdown As Dictionary(Of eNFTInvoiceCostType, Decimal) = New Dictionary(Of eNFTInvoiceCostType, Decimal)
                locationCostBreakdown.Add(eNFTInvoiceCostType.None, rNFT("locationCost"))  'client bill
                If rNFT("locHostingCost") > 0 Then locationCostBreakdown.Add(eNFTInvoiceCostType.Hosting, rNFT("locHostingCost"))
                If rNFT("locOnsiteCost") > 0 Then locationCostBreakdown.Add(eNFTInvoiceCostType.Onsite, rNFT("locOnsiteCost"))
                If rNFT("locRemoteCost") > 0 Then locationCostBreakdown.Add(eNFTInvoiceCostType.Remote, rNFT("locRemoteCost"))
                If rNFT("locAdminCost") > 0 Then locationCostBreakdown.Add(eNFTInvoiceCostType.Admin, rNFT("locAdminCost"))

                If previousDistribution < Today Then
                    Dim extras = feesDetails.Where(Function(x) x.valueP > 0)
                    If extras IsNot Nothing AndAlso extras.Count > 0 Then
                        fees.AddRange(extras) 'bill to client
                    End If

                    Dim dayMultiplier = DateDiff(DateInterval.Day, previousDistribution, Today)

                    For countD As Integer = 0 To dayMultiplier - 1
                        Dim newdt = previousDistribution.AddDays(countD)

                        For countH As Integer = 0 To 23
                            Dim hour As Integer = countH

                            Dim latestUnits As unit

                            latestUnits = units.FirstOrDefault(Function(x) x.dt = newdt AndAlso x.hr = hour)
                            If latestUnits?.total > 0 Then
                                'do nothing . found correct record
                            Else
                                'try take something for earlier hour
                                latestUnits = units.LastOrDefault(Function(x) x.dt = newdt AndAlso x.hr < hour)

                                If latestUnits?.total > 0 Then
                                    'do nothing . found correct record
                                Else
                                    'try to take something for earlier day
                                    latestUnits = units.LastOrDefault(Function(x) x.dt < newdt)

                                    If latestUnits?.total > 0 Then
                                        'do nothing . found correct record
                                    Else
                                        Dim startDate = GlobalStaffing.Common.ConvertDate(rNFT("startDate"))
                                        startDate = New DateTime(startDate.Year, startDate.Month, startDate.Day)

                                        If startDate.AddDays(3) >= newdt Then
                                            'very first distribution. and units turned on later in a day
                                            Dim u = units.FirstOrDefault(Function(x) x.dt = newdt)
                                            Dim liveU = units.Where(Function(x) x.hashrate > 0)
                                            If u Is Nothing AndAlso (liveU.Count = 0 OrElse liveU.Min(Function(X) X.dt) > newdt) Then
                                                'units didn't turned on on this date yet
                                                Continue For
                                            ElseIf u.hr > hour OrElse u.hashrate = -1 Then
                                                'units didn't turned on on this hour yet
                                                Continue For
                                            Else
                                                Throw New gsException($"Active units are not available for calculation of {newdt.ToShortDateString} hour: {countH} [nft:{rNFT("id")}]")
                                            End If
                                        Else
                                            If units.FirstOrDefault(Function(x) x.dt = newdt) IsNot Nothing AndAlso units.FirstOrDefault(Function(x) x.dt = newdt.AddDays(-1)) IsNot Nothing Then
                                                'data is there . but units were turned off during this day
                                                Continue For
                                            Else
                                                Throw New gsException($"Active units are not available for calculation of {newdt.ToShortDateString} hour: {countH} [nft:{rNFT("id")}]")
                                            End If
                                        End If
                                    End If
                                End If
                            End If

                            If latestUnits.hashrate < 0 Then
                                'hashrate for the hour wasn't collected yet.  skip, and try it in an hour
                                Continue For
                            End If

                            For Each X In feesDetails.Where(Function(z) z.valueF > 0 AndAlso (latestUnits?.active > 0 OrElse z.flatHarvestDriven = False))
                                Dim D As NFTFeeDetail
                                Dim output As New List(Of NFTFeeDetail)

                                If X.Description = "hosting" Then
                                    Dim valueF As Decimal = 0
                                    Dim count As Int16 = 0

                                    Dim allWatts = assets.Sum(Function(z) z.MinerPower) * 1000
                                    Dim allTH = assets.Sum(Function(z) z.OutputTH)

                                    Dim adjustedBase = allWatts / allTH
                                    Dim cooling = CDec(Val(X.extras.FirstOrDefault(Function(z) z.name = "cooling")?.value))
                                    Dim power = CDec(Val(X.extras.FirstOrDefault(Function(z) z.name = "power")?.value))

                                    Dim hashrateTH = (latestUnits.hashrate + 0.001) / 1000 + 'convert GH to TH
                                                                       ((latestUnits.hashrate + 0.001) / 1000 * latestUnits.rejectRate / 100) '(latestUnits.rejectRate / 100 * allTH)

                                    Dim kwUsed = Math.Ceiling(hashrateTH * adjustedBase / 1000D)

                                    For Each costKey In locationCostBreakdown.Keys
                                        Dim locCost = locationCostBreakdown.Item(costKey)

                                        Dim cost = CDec(locCost + rNFT("baseCost"))
                                        Dim groupName As String
                                        Dim description As String
                                        If costKey > eNFTInvoiceCostType.None Then
                                            groupName = $"{costKey.ToString} {newdt.ToShortDateString}"
                                            description = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(costKey.ToString)
                                        Else
                                            groupName = $"Hosting {newdt.ToShortDateString}"
                                            description = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(X.Description)
                                        End If

                                        D = New NFTFeeDetail With {
                                               .groupName = groupName,
                                               .dt = newdt,
                                               .hr = hour,
                                               .Description = $"{description} {kwUsed}kW @{FormatCurrency(cost, 3)}",
                                               .flatHarvestDriven = X.flatHarvestDriven,
                                               .units = Math.Ceiling(kwUsed),
                                               .valueF = cost,
                                               .indexValue = kwUsed,
                                               .indexValue2 = Math.Ceiling(hashrateTH * 10000D) / 10000D,
                                               .indexValue3 = Math.Ceiling(allWatts * 10000D) / 10000D,
                                               .indexValue4 = Math.Ceiling(allTH * 10000D) / 10000D,
                                               .typeID = costKey}

                                        output.Add(D)
                                    Next

                                    If prevHourHashrate > 0 Then
                                        If latestUnits.active > 0 Then
                                            If prevHourActiveUnits > 0 Then
                                                If latestUnits.hashrate > prevHourHashrate * 1000 Then
                                                    'units might of been down prev hour, and ramping up
                                                    Dim avgR = rNFT.GetChildRows("avgHash").Max(Function(z) CDec(z("stamp")))
                                                    If avgR = 0 OrElse latestUnits.hashrate > avgR * 3 Then
                                                        Throw New gsException($"Abnormar hashrate spike detected {newdt.ToShortDateString} hour: {countH} [nft:{rNFT("id")}] avg: {Math.Floor(avgR)} reported: {Math.Floor(latestUnits.hashrate)}")
                                                    End If
                                                End If
                                            End If
                                        End If
                                    End If
                                    prevHourActiveUnits = latestUnits.active
                                    prevHourHashrate = latestUnits.hashrate

                                    If cooling > 0 Then
                                        Dim kwUsed2 = Math.Round(kwUsed * cooling, 3)
                                        D = New NFTFeeDetail With {
                                                       .groupName = "Hosting " & newdt.ToShortDateString,
                                                       .dt = newdt,
                                                       .hr = hour,
                                                       .Description = "Cooling " & kwUsed2 & "kW",
                                                       .flatHarvestDriven = X.flatHarvestDriven,
                                                       .units = 1,
                                                       .valueF = Math.Ceiling(locationCostBreakdown(eNFTInvoiceCostType.Hosting) * kwUsed2 * 10000D) / 10000D,
                                                       .indexValue = kwUsed2,
                                                       .typeID = eNFTInvoiceCostType.Hosting}
                                        output.Add(D)
                                    End If

                                    If power > 0 Then
                                        Dim kwUsed2 = Math.Round(kwUsed * power, 3)
                                        D = New NFTFeeDetail With {
                                                       .groupName = "Hosting " & newdt.ToShortDateString,
                                                       .dt = newdt,
                                                       .hr = hour,
                                                       .Description = "Transformer Loss " & kwUsed2 & "kW",
                                                       .flatHarvestDriven = X.flatHarvestDriven,
                                                       .units = 1,
                                                       .valueF = Math.Ceiling(locationCostBreakdown(eNFTInvoiceCostType.Hosting) * kwUsed2 * 10000D) / 10000D,
                                                       .indexValue = kwUsed2,
                                                       .typeID = eNFTInvoiceCostType.Hosting}
                                        output.Add(D)
                                    End If

                                Else '"service"
                                    D = New NFTFeeDetail With {
                                                   .groupName = $"Management {newdt.ToShortDateString} {If(X.flatHarvestDriven, latestUnits.active, latestUnits.total)} units",
                                                   .dt = newdt,
                                                   .hr = hour,
                                                   .Description = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(X.Description),
                                                   .flatHarvestDriven = X.flatHarvestDriven,
                                                   .units = If(X.flatHarvestDriven, latestUnits.active, latestUnits.total),
                                                   .valueF = Math.Ceiling((X.valueF / 24) * 10000D) / 10000D,
                                                   .typeID = eNFTInvoiceCostType.None}
                                    output.Add(D)
                                End If

                                If output.Count > 0 Then
                                    For Each z In output
                                        z.totalFiat = Math.Ceiling(z.valueF * z.units * 10000D) / 10000D
                                    Next
                                    fees.AddRange(output)
                                End If
                            Next

                        Next
                    Next
                End If

                If fees.Count = 0 Then
                    Return False
                End If

                'For Each f In fees
                '    Await f.PopulateAmount(amountCoin, coin, fiatCode).ConfigureAwait(False)
                'Next

                Dim distributionIDs = Join(rNFT.GetChildRows("dists").Select(Function(x) x("id").ToString).ToArray, ",")
                For Each breakdown In locationCostBreakdown.Keys
                    Dim items As List(Of NFTFeeDetail) = fees.Where(Function(x) x.typeID = breakdown).ToList

                    If items.Count = 0 Then
                        Continue For
                    End If

                    Dim minDt = items.First.dt.AddHours(items.First.hr)
                    Dim maxDt = items.Last.dt.AddHours(items.Last.hr + 1).AddSeconds(-1)

                    Dim memo As String = If(breakdown = eNFTInvoiceCostType.None, "Hosting", breakdown.ToString)
                    If minDt.ToShortDateString = maxDt.ToShortDateString Then
                        memo &= $" {minDt.ToShortDateString}"
                    Else
                        memo &= $" {minDt.ToShortDateString}-{maxDt.ToShortDateString }"
                    End If
                    memo &= $" {items.Sum(Function(x) CDec(x.indexValue))}kW @{FormatCurrency(items(0).valueF, 3)}"

                    Dim params As List(Of SqlParameter)
                    Dim DT As DataTable

                    params = New List(Of SqlParameter)
                    params.Add(New SqlParameter("@id", -1))
                    params.Add(New SqlParameter("@clientID", customerID))
                    params.Add(New SqlParameter("@managerID", rNFT("vendorCustomerID")))
                    params.Add(New SqlParameter("@locationID", rNFT("locationID")))
                    params.Add(New SqlParameter("@nftID", rNFT("id")))
                    params.Add(New SqlParameter("@typeID", breakdown))
                    params.Add(New SqlParameter("@memo", memo))
                    params.Add(New SqlParameter("@startDate", minDt))
                    params.Add(New SqlParameter("@endDate", maxDt))
                    params.Add(New SqlParameter("@distributionIDs", distributionIDs))
                    DT = Await DB.ExecuteDTAsync(CN, "spSaveCustomerNftInvoice", params.ToArray).ConfigureAwait(False)
                    Dim invID As Integer = DT.Rows(0).Item("id")

                    For Each item In items
                        params = New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", -1))
                        params.Add(New SqlParameter("@nftInvoiceID", invID))
                        params.Add(New SqlParameter("@description", item.Description & " " & item.dt.ToShortDateString & " " & item.hr & "hr"))
                        params.Add(New SqlParameter("@qty", Math.Max(item.units, 1)))
                        params.Add(New SqlParameter("@note", ""))
                        If item.valueP > 0 Then
                            params.Add(New SqlParameter("@amountFiat", item.totalFiat))
                        Else
                            params.Add(New SqlParameter("@amountFiat", item.valueF))
                        End If
                        params.Add(New SqlParameter("@groupName", item.groupName))
                        params.Add(New SqlParameter("@startDate", CDate(item.dt.ToShortDateString).AddHours(item.hr)))
                        params.Add(New SqlParameter("@endDate", CDate(item.dt.ToShortDateString).AddHours(item.hr + 1).AddSeconds(-1)))
                        params.Add(New SqlParameter("@indexValue", item.indexValue))
                        params.Add(New SqlParameter("@indexValue2", item.indexValue2))
                        params.Add(New SqlParameter("@indexValue3", item.indexValue3))
                        params.Add(New SqlParameter("@indexValue4", item.indexValue4))

                        DT = Await DB.ExecuteDTAsync(CN, "spSaveCustomerNftInvoiceItem", params.ToArray).ConfigureAwait(False)
                    Next
                Next

                For Each r As DataRow In rNFT.GetChildRows("dists")
                    Dim params As New List(Of SqlParameter)
                    params.Clear()
                    params.Add(New SqlParameter("@id", r("id")))
                    params.Add(New SqlParameter("@feeIssued", 1))
                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveNftIncomeDistribution", params.ToArray()).ConfigureAwait(False)
                Next
            End If

        End If

        Return True
    End Function

    Private Class unit
        Implements IComparable(Of unit)

        Public Property dt As DateTime
        Public Property hr As Integer
        Public Property active As Integer
        Public Property total As Integer
        Public Property inactiveWorkers As List(Of String)
        Public Property registredWorkers As Integer
        Public Property hashrate As Decimal
        Public Property rejectRate As Decimal

        Public Function CompareTo(other As unit) As Integer Implements IComparable(Of unit).CompareTo
            If dt < other.dt Then
                Return -1
            ElseIf dt > other.dt Then
                Return 1
            ElseIf hr < other.hr Then
                Return -1
            ElseIf hr > other.hr Then
                Return 1
            Else
                Return 0
            End If
        End Function

        Public Overrides Function ToString() As String
            Return dt.ToShortDateString & " " & hr & "hr " & active & " active - " & hashrate
        End Function
    End Class

    Private Class asset
        Implements IComparable(Of asset)

        Public Property SerialNumber As String
        Public Property Name As String
        Public Property Description As String
        Public Property MinerName As String
        Public Property MinerPower As Decimal
        Public Property OutputTH As Decimal

        Public Function CompareTo(other As asset) As Integer Implements IComparable(Of asset).CompareTo
            Return Decimal.Compare(MinerPower, other.MinerPower)
        End Function

        Public Overrides Function ToString() As String
            Return Name & " " & OutputTH & "th " & MinerPower & "kW"
        End Function
    End Class
End Class

