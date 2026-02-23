Imports System.CodeDom
Imports System.ComponentModel.DataAnnotations
Imports System.Data.SqlClient
Imports System.Globalization
Imports System.Net.Http
Imports System.Threading.Tasks
Imports System.Xml
Imports System.Xml.Serialization
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto.ExchangeService
Imports Microsoft.Ajax.Utilities
Imports MiningcoreClient
Imports OfficeOpenXml.LoadFunctions
Imports Org.BouncyCastle.Asn1.Cms
Imports Org.BouncyCastle.Crypto.Tls
Imports Org.BouncyCastle.Math.EC
Imports Org.BouncyCastle.Ocsp
Imports Twilio.Rest.Preview.TrustedComms.Business

Public Class restNFT
    Public Shared Function SaveNFT(req As SaveNFTInput) As SaveNFTResult
        If req.id <= 0 Then
            Throw New gsException("ID required")
        End If
        If req.harvestData Is Nothing AndAlso String.IsNullOrEmpty(req.name) Then
            Throw New gsException("harvest data required")
        ElseIf req.harvestData.FirstOrDefault(Function(x) x.accessKey = "" OrElse x.userID = "" OrElse x.type = eNFTHarvestDataType.None) IsNot Nothing Then
            Throw New gsException("invalid harvest data")
        End If

        Dim xmlserializer = New XmlSerializer(GetType(List(Of NFTHarvestData)))
        Dim xml = ""
        If req.harvestData IsNot Nothing AndAlso req.harvestData.Count > 0 Then
            req.harvestData.ForEach(Sub(x) x.SetPoolAttributes())

            Dim emptyNamespaces = New XmlSerializerNamespaces({XmlQualifiedName.Empty})
            Using strignWriter = New IO.StringWriter
                Dim writerSettings = New XmlWriterSettings() With {.Indent = False, .OmitXmlDeclaration = True}
                Using writer = XmlWriter.Create(strignWriter, writerSettings)
                    xmlserializer.Serialize(writer, req.harvestData, emptyNamespaces)
                    xml = strignWriter.ToString()
                End Using
            End Using
        End If

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", req.id))
        If xml <> "" Then params.Add(New SqlParameter("@harvestData", xml))
        If req.name <> "" Then params.Add(New SqlParameter("@name", req.name))

        Dim output As New SaveNFTResult
        Dim DT = DB.ExecuteDT(CN, "spSaveNFT", params.ToArray, True)
        output.id = DT.Rows(0).Item("id")

        Return output
    End Function
    Public Shared Function SaveNFTPoolPackage(Request As HttpRequestMessage, req As PoolPackagesResult.package) As HttpResponseMessage
        If req.id <= 0 Then
            Throw New gsException("ID required")
        End If
        If req.clientID <= 0 Then
            Throw New gsException("Client ID required")
        End If

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", req.id))
        params.Add(New SqlParameter("@locHostingCost", req.locationCostHost))
        params.Add(New SqlParameter("@locRemoteCost", req.locationCostRemote))
        params.Add(New SqlParameter("@locOnsiteCost", req.locationCostOnsite))
        params.Add(New SqlParameter("@locAdminCost", req.locationCostAdmin))
        params.Add(New SqlParameter("@name", req.name))
        params.Add(New SqlParameter("@locationID", req.locationID))

        Dim DT = DB.ExecuteDT(CN, "spSaveNFT", params.ToArray, True)

        SessionBasket.PoolPackages(SessionBasket.CurrentVisitor.ActiveCustomer.ID, req.clientID) = Nothing

        Return Nothing
    End Function

    Public Shared Function SaveNFTDocument(Request As HttpRequestMessage, req As SaveNFTDocumentInput) As HttpResponseMessage
        Dim NFT As AccountNFT
        Dim activeCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DS = SessionBasket.LoadNFTs(0, activeCustomer.ID, 0, False, False, False, GetNFTAssetInput.eSearchType.Any, "", Nothing, GetNFTAssetInput.eLogicalOperator.None, Nothing, Nothing, Nothing, Nothing, Nothing, Nothing, GetNFTAssetInput.eLock.None, AccountNFTAsset.eTaskState.None, req.nftID)
        NFT = DS.Tables("nft").Select().Select(Function(x) New AccountNFT(x, x.GetChildRows("customers").ToList, False, True)).ToList.FirstOrDefault

        If req.attachment.status = eStatus.NewAdded Then
            Dim attachmentPath As String = ConfigurationManager.AppSettings.Item("nftContractPath")
            If Not IO.Directory.Exists(attachmentPath) Then
                IO.Directory.CreateDirectory(attachmentPath)
            End If
            Dim filename As String = $"{req.attachment.name}.{NFT.attachments.Count}.{NFT.id}.pdf"

            Dim attachment = New AccountNFTAttachment With {
                            .id = -1,
                            .filename = attachmentPath & filename,
                            .name = req.attachment.name,
                            .type = req.attachment.type,
                            .bytes = req.attachment.bytes
                        }
            attachment.Save(NFT.id, 0)
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function
    Public Shared Function GetNFTDocument(Request As HttpRequestMessage, req As GetNFTDocumentInput) As HttpResponseMessage
        Dim NFT As AccountNFT
        If req.anotherOwner = False Then
            NFT = SessionBasket.NFTs(False, req.id).FirstOrDefault
        Else
            Dim activeCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim DS = SessionBasket.LoadNFTs(0, activeCustomer.ID, 0, False, False, False, GetNFTAssetInput.eSearchType.Any, "", Nothing, GetNFTAssetInput.eLogicalOperator.None, Nothing, Nothing, Nothing, Nothing, Nothing, Nothing, GetNFTAssetInput.eLock.None, AccountNFTAsset.eTaskState.None, req.id)
            NFT = DS.Tables("nft").Select().Select(Function(x) New AccountNFT(x, x.GetChildRows("customers").ToList, False, True)).ToList.FirstOrDefault
        End If

        If req.type = AccountNFTAttachment.eType.NftAgreement OrElse req.type = AccountNFTAttachment.eType.NFtAgreementAmendment Then
            Dim output As New List(Of AccountNFTAttachment)

            NFT.attachments.ForEach(Sub(x)
                                        Dim filename As String = ConfigurationManager.AppSettings.Item("nftContractPath") & x.filename
                                        Dim a = x.Clone
                                        a.data = Convert.ToBase64String(IO.File.ReadAllBytes(filename))
                                        output.Add(a)
                                    End Sub)

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
            Return res
        Else
            Throw New gsException("invalid request")
        End If
    End Function

    Public Shared Function GetNFTLocations(Request As HttpRequestMessage, req As GetNFTLocationsInput) As HttpResponseMessage
        Dim output As List(Of AccountNFTLocation)

        Dim list = GetNFTLocations(SessionBasket.CurrentVisitor.ActiveCustomer.ID)
        output = list.Where(Function(x)
                                If req.Country = "" OrElse req.Country = x.country Then
                                    If req.State = "" OrElse req.State = x.state Then
                                        If req.powerType = AccountNFTLocation.ePowerType.None OrElse req.powerType = x.powerType Then
                                            Return True
                                        End If
                                    End If
                                End If
                                Return False
                            End Function).OrderBy(Function(x) x.name).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetNFTLocations(CustomerID As Integer) As List(Of AccountNFTLocation)
        Dim DS As DataSet = SessionBasket.NFTLocations(CustomerID)

        Dim output = DS.Tables("location").Select.Select(Function(x) New AccountNFTLocation(x)).ToList

        Return output
    End Function

    Public Shared Function SaveNFTLocations(Request As HttpRequestMessage, req As List(Of AccountNFTLocation)) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim output As New SaveNFTLocationsResult With {.errors = New List(Of DataItem), .locations = New List(Of AccountNFTLocation)}
        For Each L In req
            If L.status <> eStatus.Existing Then
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", L.id))
                params.Add(New SqlParameter("@name", L.name))
                params.Add(New SqlParameter("@contactName", L.name))
                params.Add(New SqlParameter("@hostingSpaces", L.hostingSpaces))
                params.Add(New SqlParameter("@phone", L.phone))
                params.Add(New SqlParameter("@company", L.company))
                params.Add(New SqlParameter("@address1", L.address1))
                params.Add(New SqlParameter("@address2", L.address2))
                params.Add(New SqlParameter("@city", L.city))
                params.Add(New SqlParameter("@state", L.state))
                params.Add(New SqlParameter("@zip", L.zip))
                params.Add(New SqlParameter("@country", L.country))
                params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@versionStamp", L.versionStamp))

                Try
                    Dim DT = DB.ExecuteDT(CN, "spSaveCustomerNftLocation", params.ToArray)
                    L.versionStamp = DT.Rows(0)("versionStamp")
                    L.id = DT.Rows(0)("id")

                    output.locations.Add(L)
                Catch ex As Exception
                    output.errors.Add(New DataItem With {.ID = "critical", .Value = "Location cannot be saved. id:  " & L.id & vbCrLf & ex.Message})
                End Try
            End If
        Next

        If output.locations.Count > 0 Then
            SessionBasket.NFTLocations(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function



    Public Shared Function GetNFTLocationHeatmap(Request As HttpRequestMessage, req As GetNFTLocationHeatmapInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@locationID", req.locationID))
        params.Add(New SqlParameter("@reportType", req.reportID))
        params.Add(New SqlParameter("@fromDt", req.fromDt))
        params.Add(New SqlParameter("@toDt", req.toDt))
        Dim DT = DB.ExecuteDT(CN, "spGetNFTLocationHeatmap", params.ToArray)
        Dim data = DT.Select.Select(Function(x) New AccountNFTLocation.HeatMapItem(x("address").ToString, Common.ConvertDecimal(x("value")), Common.ConvertInteger(x("level")))).ToList
        data.Sort()

        Dim output As New List(Of AccountNFTLocation.heatmapPod)
        For Each podName In data.Where(Function(x) x.Bin > 0).Select(Function(x) x.Pod).Distinct
            Dim pod = New AccountNFTLocation.heatmapPod With {.name = podName.ToString, .data = New List(Of AccountNFTLocation.heatmapAisle)}
            output.Add(pod)

            For Each aisleName In data.Where(Function(x) x.Pod = podName AndAlso x.Bin > 0).Select(Function(x) x.Aisle).Distinct
                Dim aisle = New AccountNFTLocation.heatmapAisle With {.name = aisleName.ToString, .data = New List(Of AccountNFTLocation.heatmapShelf)}
                Select Case req.reportID
                    Case 3, 4
                        aisle.lowerBetter = True
                End Select

                pod.data.Add(aisle)

                Dim allUnits = data.Where(Function(x) x.Pod = podName AndAlso x.Aisle = aisleName AndAlso x.Bin > 0).ToList
                Dim shelves = allUnits.Select(Function(x) x.Shelf).Distinct.OrderBy(Function(x) x).ToList
                For shelfCount = 1 To shelves.Count
                    Dim shelf = New AccountNFTLocation.heatmapShelf With {.name = shelves(shelfCount - 1).ToString, .data = New List(Of AccountNFTLocation.heatmapBin)}
                    aisle.data.Add(shelf)

                    Dim bins = allUnits.Select(Function(x) x.Bin).Distinct.OrderBy(Function(x) x).ToList
                    For binCount = 1 To bins.Count
                        Dim bin = New AccountNFTLocation.heatmapBin With {.name = bins(binCount - 1).ToString, .address = $"{podName}-{aisleName}-{shelf.name}-{bins(binCount - 1).ToString}"}
                        shelf.data.Add(bin)

                        Dim s = shelfCount - 1
                        Dim b = binCount - 1
                        Dim part = allUnits.Where(Function(x) x.Shelf = shelves(s) AndAlso x.Bin = bins(b)).FirstOrDefault
                        If part IsNot Nothing Then
                            bin.value = part.Value
                            bin.level = part.level
                        Else
                            bin.empty = True
                        End If
                    Next

                    shelf.binStart = shelf.data.Min(Function(x) Val(x.name))
                    shelf.binEnd = shelf.data.Max(Function(x) Val(x.name))
                Next
                If aisle.lowerBetter Then
                    aisle.binMinValue = allUnits.Min(Function(x) x.Value)
                Else
                    Dim temp = allUnits.Where(Function(x) x.Value > 0)
                    If temp.Count > 0 Then
                        aisle.binMinValue = temp.Min(Function(x) x.Value)
                    End If
                End If
                aisle.binMaxValue = allUnits.Max(Function(x) x.Value)
                aisle.shelfCount = aisle.data.Count
                aisle.binPerShelfCount = aisle.data.Max(Function(x) x.data.Count)
                aisle.shelfStart = aisle.data.Min(Function(x) Val(x.name))
                aisle.shelfEnd = aisle.data.Max(Function(x) Val(x.name))
                aisle.binStart = aisle.data.Min(Function(x) x.binStart)
                aisle.binEnd = aisle.data.Max(Function(x) x.binEnd)
            Next
        Next

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetNFTClients(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output = SessionBasket.GetNFTClients(SessionBasket.CurrentVisitor.ActiveCustomer.ID)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function SaveNFTClient(Request As HttpRequestMessage, req As SaveNFTClientInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@assetIDs", String.Join(",", req.assetIDs.ToArray)))
        params.Add(New SqlParameter("@newNftID", req.nftID))
        params.Add(New SqlParameter("@newCustomerID", req.customerID))
        params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
        DB.ExecuteDT(CN, "spSaveNFTClient", params.ToArray)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function SaveNFTPaymentAccount(Request As HttpRequestMessage, req As SaveNFTPaymentAccountInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        If req.mappingID <= 0 Then
            Throw New gsException("Mapping ID is missing")
        End If
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", req.mappingID))
        params.Add(New SqlParameter("@preferredFeeAccountID", req.paymentAccountID))
        DB.ExecuteDT(CN, "spSaveNFTmapping", params.ToArray)

        SessionBasket.NFTs(False, 0) = Nothing
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Private Shared Async Function ValidateNftOwners(req As MintNFTInput, coin As CryptoCoin) As Threading.Tasks.Task
        Dim someOwner = req.owners.First()
        Dim reserveProvider As String = Nothing
        Dim cs = Biz.Services.ServiceFactory.GetCustomerService()
        For Each o In req.owners
            Dim c = Await cs.GetById(o.customerID)
            Dim curReserveProvider = ReservePoolMgr.GetReserveProviderNetwork(coin, c)
            If reserveProvider Is Nothing Then reserveProvider = curReserveProvider

            If reserveProvider <> curReserveProvider Then
                Throw New ApplicationException($"Different reserve providers for owners")
            End If
        Next
    End Function

    Public Shared Function GetNFTDepositAddresses(req As GetNFTDepositAddressesInput) As GetNFTDepositAddressesResult
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim output As New GetNFTDepositAddressesResult

        For Each id In req.nftIDs
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", id))
            Dim dsNFT = DB.ExecuteDS(CN, "spGetNFT", params.ToArray)
            dsNFT.Tables(0).TableName = "nft"
            dsNFT.Tables(1).TableName = "deposits"
            dsNFT.Tables(2).TableName = "details"
            dsNFT.Tables(3).TableName = "customer"

            Dim list = dsNFT.Tables("deposits").Select.Select(Function(x) New DataItem() With {.ID = x("bankName").ToString, .Value = x("bankID").ToString}).ToList
            output.deposits.Add(id, list)
        Next

        Return output
    End Function

    Private Shared Function GetReserveCustomerFromCustomerApp(CN As SqlConnection, id As Integer) As Integer
        Dim pl1 = ParametersList.Create("id", id)
        Dim dt = DB.ExecuteDTAsyncV2(CN, "select top 1 CustomerID from customerApp where id=@id;", pl1).ConfigureAwait(False).GetAwaiter().GetResult()
        Return Common.ConvertInteger(dt.Rows(0)("CustomerID"))
    End Function

    Public Shared Function AddNFTCoins(req As AddNFTCoinsInput) As AddNFTCoinsResult
        Try
            If req?.coins Is Nothing OrElse req.coins.Count = 0 Then
                Throw New gsException("Coins list is required")
            End If

            If req.nfts Is Nothing OrElse req.nfts.Count = 0 Then
                Throw New gsException("NFT IDs are required")
            End If

            Dim output As New AddNFTCoinsResult With {.nfts = New List(Of AddNftCoinsItem)}

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim cs = Biz.Services.ServiceFactory.GetCustomerService()

            Dim params As New List(Of SqlParameter)

            For Each id In req.nfts
                Dim totalCoins As New List(Of MiningCoin)
                Dim addedCoins As New List(Of MiningCoin)

                Dim nftCoinsItem = New AddNftCoinsItem With {.nftId = id, .coins = New List(Of MiningCoin)}
                output.nfts.Add(nftCoinsItem)
                params.Clear()
                params.Add(New SqlParameter("@id", id))
                Dim dsNFT = DB.ExecuteDS(CN, "spGetNFT", params.ToArray)
                dsNFT.Tables(0).TableName = "nft"
                dsNFT.Tables(1).TableName = "deposits"
                dsNFT.Tables(2).TableName = "details"
                dsNFT.Tables(3).TableName = "customer"

                'Dim CreatorCustomerID = dsNFT.Tables("nft")(0)("vendorCustomerID") ' need to test
                Dim ReserveCustomerID = GetReserveCustomerFromCustomerApp(CN, Common.ConvertInteger(dsNFT.Tables("deposits")(0)("depositAppID")))

                Dim ids = dsNFT.Tables("customer").Rows.Cast(Of DataRow).Select(Function(x) x("customerID").ToString).Distinct.ToArray
                Dim names As String() = dsNFT.Tables("customer").Rows.Cast(Of DataRow).Select(Function(x) x("name").ToString).Distinct.ToArray

                For Each rCustomer In dsNFT.Tables("customer").Rows
                    Dim customerID = rCustomer("customerID") ' 346
                    Dim cust = cs.GetById(customerID).GetAwaiter().GetResult()
                    Dim reserveProvider = ReservePoolMgr.GetReserveProvider(cust)
                    Dim nftStorageApp = SessionBasket.Apps(customerID).Select("id = " & rCustomer("appID"))(0)

                    Dim list = dsNFT.Tables("deposits").Select.Select(Function(x) New MiningCoin() With {.coinCode = x("bankName").ToString, .depositAddress = x("bankID").ToString, .depositAppId = x("depositAppID")}).ToList
                    totalCoins.AddRange(list)
                    For Each coin In req.coins
                        Dim existCoin = list.FirstOrDefault(Function(x) coin.coinCode.Equals(x.coinCode, StringComparison.OrdinalIgnoreCase))
                        If existCoin IsNot Nothing Then
                            nftCoinsItem.coins.Add(existCoin)
                            Continue For
                        End If

                        Dim miningCoin = New MiningCoin With {.coinCode = coin.coinCode, .network = coin.network}
                        AddCoinToNFT(ReserveCustomerID, cust, CN, ids, names, miningCoin)

                        nftCoinsItem.coins.Add(miningCoin)
                        totalCoins.Add(miningCoin)
                        addedCoins.Add(miningCoin)

                        AddStorageCoinToNFT(CN, id, dsNFT, customerID, reserveProvider, nftStorageApp, miningCoin)
                    Next
                Next

                If addedCoins.Count > 0 Then
                    SessionBasket.Apps(ReserveCustomerID) = Nothing

                    Dim bbwallets = Join(addedCoins.Select(Function(x) $"{x.bbWallet.Address}^{x.coinCode}").ToArray, ",")
                    For Each miningCoin In nftCoinsItem.coins
                        miningCoin.network = Nothing ' For idempotence with existing coins
                        miningCoin.bbWallet = Nothing ' For idempotence with existing coins
                    Next

                    params.Clear()
                    params.Add(New SqlParameter("@id", id))
                    params.Add(New SqlParameter("@depostAppIDs", String.Join(",", totalCoins.Select(Function(x) x.depositAppId))))
                    params.Add(New SqlParameter("@bbWallets", bbwallets))

                    DB.ExecuteDT(CN, "spSaveNFT", params.ToArray, True)
                End If
            Next

            Return output
        Catch ex As gsException
            Throw
        Catch ex As Exception
            Throw New Exception(ex.ToString & vbCrLf & Newtonsoft.Json.JsonConvert.SerializeObject(req))
        End Try
    End Function

    Public Shared Function MintNFTnoBB(req As MintNFTInput, CreatorCustomerID As Integer) As MintNFTResult
        Try
            If req.owners.Count > 1 Then
                Throw New gsException("nonBB only support single owner")
            End If

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)
            Dim dtOwners As DataTable
            Dim output As New MintNFTResult With {.owners = New List(Of NFTOwner2)}
            Dim miningCoins As New List(Of MiningCoin)
            Dim predefinedDepositAddresses As Boolean = False

            If req.coins?.Count > 0 Then
                If req.coins.FirstOrDefault(Function(x) x.depositAddress = "") IsNot Nothing Then
                    Throw New gsException("deposit addresses required for predefined coins")
                Else
                    predefinedDepositAddresses = True
                End If

                miningCoins.AddRange(req.coins)
                If miningCoins.FirstOrDefault(Function(x) x.coinCode = "LTC") IsNot Nothing Then
                    req.name = "LTC-DOGE"
                ElseIf miningCoins.FirstOrDefault(Function(x) x.coinCode = "KAS") IsNot Nothing Then
                    req.name = "KAS"
                ElseIf miningCoins.FirstOrDefault(Function(x) x.coinCode = "KDA") IsNot Nothing Then
                    req.name = "KDA"
                Else
                    req.name = "BTC"
                End If
            Else
                If req.assets.FirstOrDefault(Function(x) x.Name.ToUpper = "L7") IsNot Nothing _
                    OrElse req.assets.FirstOrDefault(Function(x) x.Name.ToUpper = "L9") IsNot Nothing _
                    OrElse req.assets.FirstOrDefault(Function(x) x.Name.ToUpper = "DG1") IsNot Nothing Then

                    miningCoins.Add(New MiningCoin With {.coinCode = "LTC", .network = "LTC"})
                    miningCoins.Add(New MiningCoin With {.coinCode = "DOGE", .network = "DOGE"})

                    miningCoins.Add(New MiningCoin With {.coinCode = "LKY", .network = "LKY"})
                    miningCoins.Add(New MiningCoin With {.coinCode = "JKC", .network = "JKC"})
                    miningCoins.Add(New MiningCoin With {.coinCode = "PEP", .network = "PEP"})

                    req.name = "LTC-DOGE"
                ElseIf req.nftType = Models.eNftContractType.eZil Then
                    miningCoins.Add(New MiningCoin With {.coinCode = "ETC", .network = "ETC"})
                    miningCoins.Add(New MiningCoin With {.coinCode = "ZIL", .network = "ZIL"})
                    req.name = "ETC-ZIL"
                ElseIf req.assets.FirstOrDefault(Function(x) x.Name.ToUpper = "KA3") IsNot Nothing Then
                    miningCoins.Add(New MiningCoin With {.coinCode = "KDA", .network = "KDA"})
                    req.name = "KDA"
                ElseIf req.assets.FirstOrDefault(Function(x) x.Name.ToUpper = "KS5") IsNot Nothing Then
                    miningCoins.Add(New MiningCoin With {.coinCode = "KAS", .network = "KAS"})
                    req.name = "KAS"
                Else
                    miningCoins.Add(New MiningCoin With {.coinCode = "BTC", .network = "BTC"})
                    req.name = "BTC"
                End If
            End If


            'If req.nftType = Models.eNftContractType.viaBTC Then
            '    miningCoins.Add(New MiningCoin With {.coinCode = "BTC", .network = "BTC"})
            '    If req.assets.FirstOrDefault(Function(x) x.Name = "L7") IsNot Nothing Then
            '        miningCoins.Add(New MiningCoin With {.coinCode = "LTC", .network = "LTC"})
            '        miningCoins.Add(New MiningCoin With {.coinCode = "DOGE", .network = "DOGE"})
            '    End If
            'ElseIf req.nftType = Models.eNftContractType.eZil Then
            '    miningCoins.Add(New MiningCoin With {.coinCode = "ETC", .network = "ETC"})
            '    miningCoins.Add(New MiningCoin With {.coinCode = "ZIL", .network = "ZIL"})
            'ElseIf req.nftType = Models.eNftContractType.Antpool Then
            '    miningCoins.Add(New MiningCoin With {.coinCode = "KDA", .network = "KDA"})
            'End If

            Dim cs = Biz.Services.ServiceFactory.GetCustomerService()

            Dim DT As DataTable
            'validation
            If req.assets.Count = 0 OrElse req.assets.FirstOrDefault(Function(x) x.SerialNumber = "" OrElse x.MinerPower = 0 OrElse x.MinerName = "" OrElse x.Name = "") IsNot Nothing Then
                Throw New gsException("One or more assets is not valid")
            End If
            If String.IsNullOrWhiteSpace(req.name) OrElse req.name = "" Then
                Throw New gsException("Name is not valid")
            ElseIf req.name.ToLower.Contains("wattumone") OrElse req.name.ToLower.Contains("empty") Then
                Throw New gsException("Name is not proper")
            End If
            If req.legalAgreementPDF Is Nothing OrElse req.legalAgreementPDF.Length = 0 Then
                Throw New gsException("Agreement is required")
            End If
            If req.nftType = 0 Then
                Throw New gsException("NFT Type is required")
            End If
            If req.startDate = DateTime.MinValue Then
                Throw New gsException("Start Date is required")
            End If
            If CreatorCustomerID <= 0 Then
                Throw New gsException("CreatorCustomerID is required")
            End If
            'If req.vendorFee Is Nothing OrElse req.vendorFee.Count = 0 Then
            '    Throw New gsException("Management Fees are missing")
            'End If

            'Dim ReserveCustomerID As Integer = 33 'should come from customerReserveTable

            params.Add(New SqlParameter("@serialNumbers", Join(req.assets.Select(Function(x) x.SerialNumber).ToArray, ",")))
            Dim dsNFT = DB.ExecuteDS(CN, "spGetNFT", params.ToArray)
            dsNFT.Tables(0).TableName = "nft"
            dsNFT.Tables(1).TableName = "deposits"
            dsNFT.Tables(2).TableName = "details"
            dsNFT.Tables(3).TableName = "customer"
            dsNFT.Tables(8).TableName = "attachment"
            dsNFT.Relations.Add(New DataRelation("deposits", dsNFT.Tables("nft").Columns("id"), dsNFT.Tables("deposits").Columns("nftid")))
            If dsNFT.Tables("details").Rows.Count > 0 AndAlso dsNFT.Tables("nft")(0)("tokenID").ToString <> "" Then
                For Each owner In req.owners
                    If dsNFT.Tables("customer").Select("customerID = " & owner.customerID).Count = 0 Then
                        Throw New gsException("One or more serial numbers already belong to another NFT")
                    End If
                Next
            End If



            'find existing customers
            params.Clear()
            params.Add(New SqlParameter("@emailList", Join(req.owners.Select(Function(x) x.emailAddress).ToArray, ",")))
            params.Add(New SqlParameter("@customerIDs", Join(req.owners.Select(Function(x) x.customerID.ToString).ToArray, ",")))
            dtOwners = DB.ExecuteDT(CN, "spGetCustomerByEmail", params.ToArray)
            If dtOwners.Select("customerID is null").Count > 0 Then
                Throw New gsException("One or more email cannot be mapped")
            ElseIf dtOwners.Rows.Count <> req.owners.Count Then
                Throw New gsException("One or more email cannot be mapped")
            ElseIf dtOwners.Rows.Count = 0 Then
                Throw New gsException("No email to map")
            End If
            For Each O In req.owners
                Dim rows = dtOwners.Select("customerID=" & O.customerID & " and email='" & O.emailAddress & "'")
                If rows.Count <> 1 Then
                    Throw New gsException("One or more email cannot be mapped due to conflict")
                End If
            Next

            Dim ids As String() = dtOwners.Rows.Cast(Of DataRow).Select(Function(x) x("customerID").ToString).Distinct.ToArray
            Dim names As String() = dtOwners.Rows.Cast(Of DataRow).Select(Function(x) x("name").ToString).Distinct.ToArray
            'Dim depositAppId As Integer

            'create Cochain deposit wallet
            If dsNFT.Tables("nft").Rows.Count = 0 OrElse dsNFT.Tables("deposits").Rows.Count = 0 OrElse dsNFT.Tables("deposits")(0)("bankID").ToString = "" Then
                Dim attachments As New List(Of AccountNFTAttachment)
                For Each A In req.assets.Where(Function(x) x.MinerName <> "" AndAlso x.MinerName.IndexOf(".") > 0)
                    A.MinerName = Split(A.MinerName, ".")(1) 'remove Username

                    'If A.Images IsNot Nothing AndAlso A.Images.Count > 0 Then
                    '    Dim counter = IO.Directory.GetFiles(ConfigurationManager.AppSettings.Item("nftAssetPath"), A.SerialNumber & "*.jpg").Count + 1
                    '    For Each d In A.Images
                    '        Dim att = New AccountNFTAttachment With {
                    '            .id = -1,
                    '            .filename = ConfigurationManager.AppSettings.Item("nftAssetPath") & A.SerialNumber & "-" & counter & ".jpg",
                    '            .name = A.SerialNumber & "-" & counter,
                    '            .type = AccountNFTAttachment.eType.General,
                    '            .bytes = d
                    '        }
                    '        att.Save(0, 0)
                    '        attachments.Add(att)

                    '        counter += 1
                    '    Next
                    'End If
                Next

                Dim xmlserializerA = New XmlSerializer(GetType(List(Of NFTAsset)))
                Dim xmlDetails = ""
                Dim xmlFees = ""
                Dim emptyNamespaces = New XmlSerializerNamespaces({XmlQualifiedName.Empty})
                Using strignWriter = New IO.StringWriter
                    Dim writerSettings = New XmlWriterSettings() With {.Indent = False, .OmitXmlDeclaration = True}
                    Using writer = XmlWriter.Create(strignWriter, writerSettings)
                        xmlserializerA.Serialize(writer, req.assets.Where(Function(x) x.SerialNumber.ToLower <> "dummyserial").ToList, emptyNamespaces)
                        xmlDetails = strignWriter.ToString()
                    End Using
                End Using
                If req.vendorFee IsNot Nothing Then
                    Dim xmlserializerF = New XmlSerializer(GetType(List(Of NFTFeeDetail)))
                    Using strignWriter = New IO.StringWriter
                        Dim writerSettings = New XmlWriterSettings() With {.Indent = False, .OmitXmlDeclaration = True}
                        Using writer = XmlWriter.Create(strignWriter, writerSettings)
                            xmlserializerF.Serialize(writer, req.vendorFee, emptyNamespaces)
                            xmlFees = strignWriter.ToString()
                        End Using
                    End Using
                End If

                Dim harvestXml = ""
                If req.nftType = Models.eNftContractType.eZil Then
                    Dim harvestData = New NFTHarvestData(eNFTHarvestDataType.eZil, "ZIL") With {.type = eNFTHarvestDataType.eZil,
                                                        .accountName = "Zil",
                                                        .minimalPaymentAmount = 0.01,
                                                        .accessKey = $"{miningCoins(0).depositAddress}.{miningCoins(1).depositAddress}"}
                    Dim harvestList As New List(Of NFTHarvestData)
                    harvestList.Add(harvestData)

                    Dim xmlserializerH = New XmlSerializer(GetType(List(Of NFTHarvestData)))
                    Using strignWriter = New IO.StringWriter
                        Dim writerSettings = New XmlWriterSettings() With {.Indent = False, .OmitXmlDeclaration = True}
                        Using writer = XmlWriter.Create(strignWriter, writerSettings)
                            xmlserializerH.Serialize(writer, harvestList, emptyNamespaces)
                            harvestXml = strignWriter.ToString()
                        End Using
                    End Using
                End If
                Dim appIds = Join(miningCoins.Where(Function(x) x.depositAppId > 0).Select(Function(x) x.depositAppId.ToString).ToArray, ",")
                'Dim bbwallets = Join(miningCoins.Select(Function(x) $"{x.bbWallet.Address}^{x.coinCode}").ToArray, ",")
                params.Clear()
                params.Add(New SqlParameter("@id", -1))
                If appIds <> "" Then params.Add(New SqlParameter("@depostAppIDs", appIds))
                params.Add(New SqlParameter("@type", req.nftType))
                params.Add(New SqlParameter("@name", req.name))
                params.Add(New SqlParameter("@details", xmlDetails))
                params.Add(New SqlParameter("@vendorFees", xmlFees))
                'params.Add(New SqlParameter("@bbWallets", bbwallets))
                params.Add(New SqlParameter("@startDate", req.startDate))
                params.Add(New SqlParameter("@locationName", req.locationName))
                params.Add(New SqlParameter("@locHostingCost", req.locHostingCost))
                params.Add(New SqlParameter("@locRemoteCost", req.locRemoteCost))
                params.Add(New SqlParameter("@locOnsiteCost", req.locOnsiteCost))
                params.Add(New SqlParameter("@locAdminCost", req.locAdminCost))
                params.Add(New SqlParameter("@customerID", CreatorCustomerID))
                If harvestXml <> "" Then params.Add(New SqlParameter("@harvestData", harvestXml))

                Try
                    DT = DB.ExecuteDT(CN, "spSaveNFT", params.ToArray, True)
                Catch ex As Exception
                    If ex.InnerException IsNot Nothing Then
                        Throw New gsException(ex.InnerException.Message)
                    Else
                        Throw New gsException(ex.Message)
                    End If
                End Try

                output.nftID = DT.Rows(0)("id")
                If req.nftType = Models.eNftContractType.eZil Then
                    output.watcherLink = $"https://ezil.me/personal_stats?wallet={miningCoins(0).depositAddress}.{miningCoins(1).depositAddress}&coin=etc&selectedPool=etc_zil&path=workers"
                End If

                params.Clear()
                params.Add(New SqlParameter("@id", output.nftID))
                dsNFT = DB.ExecuteDS(CN, "spGetNFT", params.ToArray)
                dsNFT.Tables(0).TableName = "nft"
                dsNFT.Tables(1).TableName = "deposits"
                dsNFT.Tables(2).TableName = "details"
                dsNFT.Tables(3).TableName = "customer"
                dsNFT.Tables(8).TableName = "attachment"

                output.depositAddresses = New List(Of DataItem)

                If predefinedDepositAddresses = False Then
                    For Each miningCoin In miningCoins
                        Dim coin = New CryptoCoin() With {.CoinCode = miningCoin.coinCode, .Network = miningCoin.network}

                        Dim da = AddCoinToNFTnonBB(req.owners(0).customerID, output.nftID, CN, ids, names, miningCoin)
                        output.depositAddresses.Add(da)
                    Next
                    SessionBasket.Apps(req.owners(0).customerID) = Nothing
                Else
                    For Each miningCoin In miningCoins
                        Dim R = SessionBasket.Apps(req.owners(0).customerID).Select($"bankID='{miningCoin.depositAddress}'")?.FirstOrDefault()
                        If R IsNot Nothing Then
                            params.Clear()
                            params.Add(New SqlParameter("@nftid", output.nftID))
                            params.Add(New SqlParameter("@appid", Common.ConvertInteger(R("id"))))
                            DT = DB.ExecuteDT(CN, "spSaveCustomerAppNftDeposit", params.ToArray)

                            miningCoin.depositAppId = Common.ConvertInteger(R("id"))
                            output.depositAddresses.Add(New DataItem With {.ID = R("bankName"), .Value = R("bankID")})
                        End If
                    Next
                    SessionBasket.Apps(req.owners(0).customerID) = Nothing
                End If

                'attach images to assets
                'For Each R As DataRow In dsNFT.Tables("details").Rows
                '    Dim att = attachments.FirstOrDefault(Function(x) x.name.StartsWith(R("serialNumber") & "-"))
                '    att.Save(0, R("assetID"))
                'Next
            Else
                Dim nft = New AccountNFT(dsNFT.Tables("nft")(0), "USD", True, True)
                output.depositAddresses = dsNFT.Tables("nft")(0).GetChildRows("deposits").Select(Function(x) New DataItem() With {.ID = x("bankName").ToString, .Value = x("bankID").ToString}).ToList
                output.nftID = dsNFT.Tables("nft")(0)("id")
                If nft.harvestList.Count > 0 Then
                    output.watcherLink = nft.harvestList(0).poolURL
                End If
                'depositAppId = dsNFT.Tables("nft")(0).GetChildRows("deposits")(0)("depositAppID")
            End If

            output.miningCoinCodes = miningCoins.Select(Function(x) x.coinCode).ToList


            'create nft holder wallet for each customer
            For Each O In req.owners
                Dim owner As New NFTOwner2 With {.customerID = O.customerID, .emailAddress = O.emailAddress}
                Dim R = dtOwners.Select("customerID=" & O.customerID & " and email='" & O.emailAddress & "'")(0)

                Dim cust = cs.GetById(O.customerID).GetAwaiter().GetResult()
                Dim reserveProvider = ReservePoolMgr.GetReserveProvider(cust)

                Dim nftStorageApp
                Dim appID As Integer
                If Common.ConvertInteger(R("nftID")) = 0 Then
                    Dim Coin = New CryptoCoin() With {.CoinCode = "ETH", .Network = "ETH"}
                    Dim newWallet As WalletBasket = WalletPoolMgr.GetWalletsAsync(Coin).GetAwaiter.GetResult

                    params.Clear()
                    params.Add(New SqlParameter("@id", -1))
                    params.Add(New SqlParameter("@customerID", R("CustomerID")))
                    params.Add(New SqlParameter("@groupID", DBNull.Value))
                    params.Add(New SqlParameter("@name", "Mining Assets"))
                    params.Add(New SqlParameter("@SecretKeyID", DBNull.Value))
                    params.Add(New SqlParameter("@BankID", newWallet.Address))
                    params.Add(New SqlParameter("@bbwallet", newWallet.Address))
                    params.Add(New SqlParameter("@bbSecretKeyID", newWallet.EncodedKey))
                    params.Add(New SqlParameter("@BankName", ""))
                    params.Add(New SqlParameter("@network", ""))
                    params.Add(New SqlParameter("@ClearGas", eChoice.No))
                    params.Add(New SqlParameter("@UseIntermediate", eChoice.No))
                    params.Add(New SqlParameter("@locked", 1))
                    params.Add(New SqlParameter("@lockedType", eAppLockType.NftStorage))
                    params.Add(New SqlParameter("@tag", "asset"))
                    If reserveProvider <> eNetworkProvider.Blockchain Then params.Add(New SqlParameter("@providerId", reserveProvider))
                    Try
                        DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
                    Catch ex As Exception
                        If ex.InnerException IsNot Nothing Then
                            Throw New gsException(ex.InnerException.Message)
                        Else
                            Throw New gsException(ex.Message)
                        End If
                    End Try

                    appID = DT.Rows(0)("id")

                    params.Clear()
                    params.Add(New SqlParameter("@id", -1))
                    params.Add(New SqlParameter("@customerID", R("CustomerID")))
                    params.Add(New SqlParameter("@typeID", eAccountType.StorageWallet))
                    params.Add(New SqlParameter("@name", "Mining Assets"))
                    params.Add(New SqlParameter("@appID", appID))
                    params.Add(New SqlParameter("@favorite ", 1))
                    DT = DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)

                    SessionBasket.Apps(R("CustomerID")) = Nothing

                    nftStorageApp = SessionBasket.Apps(R("CustomerID")).Select("id = " & appID)(0)
                Else
                    nftStorageApp = SessionBasket.Apps(R("CustomerID")).Select("id = " & R("nftID"))(0)
                End If
                owner.storageAddress = nftStorageApp("bbWallet").ToString
                owner.ownership = O.ownershipPercent

                output.owners.Add(owner)

                'save nft mapping
                If dsNFT.Tables("customer").Select("customerID = " & R("CustomerID")).Count = 0 Then
                    params.Clear()
                    params.Add(New SqlParameter("@id", -1))
                    params.Add(New SqlParameter("@customerID", R("CustomerID")))
                    params.Add(New SqlParameter("@appID", nftStorageApp("id")))
                    params.Add(New SqlParameter("@nftID", output.nftID))
                    params.Add(New SqlParameter("@ownership", O.ownershipPercent))
                    DT = DB.ExecuteDT(CN, "spSaveNFTmapping", params.ToArray)
                End If

                ''create nftStorage by Coin
                'For Each miningCoin In miningCoins
                '    AddStorageCoinToNFT(CN, output.nftID, dsNFT, R("CustomerID"), reserveProvider, nftStorageApp, miningCoin)
                '    output.depositAddresses.Add()
                'Next
            Next


            'mint NFT
            If dsNFT.Tables("nft")(0)("tokenID").ToString = "" Then
                Dim nft As New Models.MintNftRequestData
                nft.ContractDate = Now
                nft.ExternalId = output.nftID
                nft.NftContract = 1 ' req.nftType
                nft.SerialNumbers = req.assets.Where(Function(x) x.SerialNumber.ToLower <> "dummyserial").Select(Function(x) New Models.MintTaskSerialNumber With {.SerialNumber = x.SerialNumber}).ToList
                nft.TokenDistributions = output.owners.Select(Function(x) New Models.MintTaskTokenDistribution With {.Address = x.storageAddress, .Shares = x.ownership}).ToList
                nft.WaitForResult = True

                Dim nftRes = System.Threading.Tasks.Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.MintNft(nft)).GetAwaiter.GetResult()
                Dim nftRes2 = System.Threading.Tasks.Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.GetMintNftTaskStatus(nftRes.TaskId)).GetAwaiter.GetResult()

                output.nftName = $"{req.name} {output.nftID}"
                params.Clear()
                params.Add(New SqlParameter("@id", output.nftID))
                params.Add(New SqlParameter("@mintTaskID", nftRes.TaskId))
                params.Add(New SqlParameter("@tokenID", nftRes2.MintedToken.TokenId))
                params.Add(New SqlParameter("@contractTokenID", nftRes2.MintedToken.ContractTokenId))
                params.Add(New SqlParameter("@contractAddress", nftRes2.MintedToken.ContractAddress))
                params.Add(New SqlParameter("@name", output.nftName))
                DT = DB.ExecuteDT(CN, "spSaveNFT", params.ToArray)
                SessionBasket.NFTLookup = Nothing
                SessionBasket.AppBB("", "") = Nothing
                SessionBasket.GetNFTClients(DT.Rows(0)("customerID")) = Nothing
            End If


            'save legal document
            'Dim attachmentPath As String = ConfigurationManager.AppSettings.Item("nftContractPath")
            'If Not IO.Directory.Exists(attachmentPath) Then
            '    IO.Directory.CreateDirectory(attachmentPath)
            'End If
            'Dim filename As String = req.name & "." & output.nftID & ".pdf"

            'Dim attachmentFound As Boolean = False
            'Try
            '    attachmentFound = dsNFT.Tables("attachment").Select($"filename = '{filename}'").Count > 0
            'Catch ex As Exception
            'End Try
            'If attachmentFound = False Then
            '    Dim attachment = New AccountNFTAttachment With {
            '                    .id = -1,
            '                    .filename = attachmentPath & filename,
            '                    .name = req.name,
            '                    .type = AccountNFTAttachment.eType.NftAgreement,
            '                    .bytes = req.legalAgreementPDF
            '                }
            '    attachment.Save(output.nftID, 0)
            'End If


            Return output
        Catch ex As gsException
            Throw
        Catch ex As Exception
            Throw New Exception(ex.ToString & vbCrLf & Newtonsoft.Json.JsonConvert.SerializeObject(req))
        End Try
    End Function

    Public Shared Function MintNFT(req As MintNFTInput, CreatorCustomerID As Integer) As MintNFTResult
        Try
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)
            Dim dtOwners As DataTable
            Dim output As New MintNFTResult With {.owners = New List(Of NFTOwner2)}
            Dim miningCoins As New List(Of MiningCoin)

            If req.assets.FirstOrDefault(Function(x) x.Name.ToUpper = "L7") IsNot Nothing _
                    OrElse req.assets.FirstOrDefault(Function(x) x.Name.ToUpper = "L9") IsNot Nothing _
                    OrElse req.assets.FirstOrDefault(Function(x) x.Name.ToUpper = "DG1") IsNot Nothing Then

                miningCoins.Add(New MiningCoin With {.coinCode = "LTC", .network = "LTC"})
                miningCoins.Add(New MiningCoin With {.coinCode = "DOGE", .network = "DOGE"})

                miningCoins.Add(New MiningCoin With {.coinCode = "LKY", .network = "LKY"})
                miningCoins.Add(New MiningCoin With {.coinCode = "JKC", .network = "JKC"})
                miningCoins.Add(New MiningCoin With {.coinCode = "PEP", .network = "PEP"})

                req.name = "LTC-DOGE"
            ElseIf req.nftType = Models.eNftContractType.eZil Then
                miningCoins.Add(New MiningCoin With {.coinCode = "ETC", .network = "ETC"})
                miningCoins.Add(New MiningCoin With {.coinCode = "ZIL", .network = "ZIL"})
                req.name = "ETC-ZIL"
            ElseIf req.assets.FirstOrDefault(Function(x) x.Name.ToUpper = "KA3") IsNot Nothing Then
                miningCoins.Add(New MiningCoin With {.coinCode = "KDA", .network = "KDA"})
                req.name = "KDA"
            ElseIf req.assets.FirstOrDefault(Function(x) x.Name.ToUpper = "KS5") IsNot Nothing Then
                miningCoins.Add(New MiningCoin With {.coinCode = "KAS", .network = "KAS"})
                req.name = "KAS"
            Else
                miningCoins.Add(New MiningCoin With {.coinCode = "BTC", .network = "BTC"})
                req.name = "BTC"
            End If


            'If req.nftType = Models.eNftContractType.viaBTC Then
            '    miningCoins.Add(New MiningCoin With {.coinCode = "BTC", .network = "BTC"})
            '    If req.assets.FirstOrDefault(Function(x) x.Name = "L7") IsNot Nothing Then
            '        miningCoins.Add(New MiningCoin With {.coinCode = "LTC", .network = "LTC"})
            '        miningCoins.Add(New MiningCoin With {.coinCode = "DOGE", .network = "DOGE"})
            '    End If
            'ElseIf req.nftType = Models.eNftContractType.eZil Then
            '    miningCoins.Add(New MiningCoin With {.coinCode = "ETC", .network = "ETC"})
            '    miningCoins.Add(New MiningCoin With {.coinCode = "ZIL", .network = "ZIL"})
            'ElseIf req.nftType = Models.eNftContractType.Antpool Then
            '    miningCoins.Add(New MiningCoin With {.coinCode = "KDA", .network = "KDA"})
            'End If

            Dim cs = Biz.Services.ServiceFactory.GetCustomerService()

            Dim DT As DataTable
            'validation
            If req.assets.Count = 0 OrElse req.assets.FirstOrDefault(Function(x) x.SerialNumber = "" OrElse x.MinerPower = 0 OrElse x.MinerName = "" OrElse x.Name = "") IsNot Nothing Then
                Throw New gsException("One or more assets is not valid")
            End If
            If String.IsNullOrWhiteSpace(req.name) OrElse req.name = "" Then
                Throw New gsException("Name is not valid")
            ElseIf req.name.ToLower.Contains("wattumone") OrElse req.name.ToLower.Contains("empty") Then
                Throw New gsException("Name is not proper")
            End If
            If req.legalAgreementPDF Is Nothing OrElse req.legalAgreementPDF.Length = 0 Then
                Throw New gsException("Agreement is required")
            End If
            If req.nftType = 0 Then
                Throw New gsException("NFT Type is required")
            End If
            If req.startDate = DateTime.MinValue Then
                Throw New gsException("Start Date is required")
            End If
            If CreatorCustomerID <= 0 Then
                Throw New gsException("CreatorCustomerID is required")
            End If
            'If req.vendorFee Is Nothing OrElse req.vendorFee.Count = 0 Then
            '    Throw New gsException("Management Fees are missing")
            'End If

            Dim ReserveCustomerID As Integer = 33 'should come from customerReserveTable

            params.Add(New SqlParameter("@serialNumbers", Join(req.assets.Select(Function(x) x.SerialNumber).ToArray, ",")))
            Dim dsNFT = DB.ExecuteDS(CN, "spGetNFT", params.ToArray)
            dsNFT.Tables(0).TableName = "nft"
            dsNFT.Tables(1).TableName = "deposits"
            dsNFT.Tables(2).TableName = "details"
            dsNFT.Tables(3).TableName = "customer"
            dsNFT.Tables(8).TableName = "attachment"
            dsNFT.Relations.Add(New DataRelation("deposits", dsNFT.Tables("nft").Columns("id"), dsNFT.Tables("deposits").Columns("nftid")))
            If dsNFT.Tables("details").Rows.Count > 0 AndAlso dsNFT.Tables("nft")(0)("tokenID").ToString <> "" Then
                For Each owner In req.owners
                    If dsNFT.Tables("customer").Select("customerID = " & owner.customerID).Count = 0 Then
                        Throw New gsException("One or more serial numbers already belong to another NFT")
                    End If
                Next
            End If



            'find existing customers
            params.Clear()
            params.Add(New SqlParameter("@emailList", Join(req.owners.Select(Function(x) x.emailAddress).ToArray, ",")))
            params.Add(New SqlParameter("@customerIDs", Join(req.owners.Select(Function(x) x.customerID.ToString).ToArray, ",")))
            dtOwners = DB.ExecuteDT(CN, "spGetCustomerByEmail", params.ToArray)
            If dtOwners.Select("customerID is null").Count > 0 Then
                Throw New gsException("One or more email cannot be mapped")
            ElseIf dtOwners.Rows.Count <> req.owners.Count Then
                Throw New gsException("One or more email cannot be mapped")
            ElseIf dtOwners.Rows.Count = 0 Then
                Throw New gsException("No email to map")
            End If
            For Each O In req.owners
                Dim rows = dtOwners.Select("customerID=" & O.customerID & " and email='" & O.emailAddress & "'")
                If rows.Count <> 1 Then
                    Throw New gsException("One or more email cannot be mapped due to conflict")
                End If
            Next

            Dim ids As String() = dtOwners.Rows.Cast(Of DataRow).Select(Function(x) x("customerID").ToString).Distinct.ToArray
            Dim names As String() = dtOwners.Rows.Cast(Of DataRow).Select(Function(x) x("name").ToString).Distinct.ToArray
            'Dim depositAppId As Integer

            'create Cochain deposit wallet
            If dsNFT.Tables("nft").Rows.Count = 0 OrElse dsNFT.Tables("deposits").Rows.Count = 0 OrElse dsNFT.Tables("deposits")(0)("bankID").ToString = "" Then
                Dim attachments As New List(Of AccountNFTAttachment)
                For Each A In req.assets.Where(Function(x) x.MinerName <> "" AndAlso x.MinerName.IndexOf(".") > 0)
                    A.MinerName = Split(A.MinerName, ".")(1) 'remove Username

                    If A.Images IsNot Nothing AndAlso A.Images.Count > 0 Then
                        Dim counter = IO.Directory.GetFiles(ConfigurationManager.AppSettings.Item("nftAssetPath"), A.SerialNumber & "*.jpg").Count + 1
                        For Each d In A.Images
                            Dim att = New AccountNFTAttachment With {
                                .id = -1,
                                .filename = ConfigurationManager.AppSettings.Item("nftAssetPath") & A.SerialNumber & "-" & counter & ".jpg",
                                .name = A.SerialNumber & "-" & counter,
                                .type = AccountNFTAttachment.eType.General,
                                .bytes = d
                            }
                            att.Save(0, 0)
                            attachments.Add(att)

                            counter += 1
                        Next
                    End If
                Next

                Dim xmlserializerA = New XmlSerializer(GetType(List(Of NFTAsset)))
                Dim xmlDetails = ""
                Dim xmlFees = ""
                Dim emptyNamespaces = New XmlSerializerNamespaces({XmlQualifiedName.Empty})
                Using strignWriter = New IO.StringWriter
                    Dim writerSettings = New XmlWriterSettings() With {.Indent = False, .OmitXmlDeclaration = True}
                    Using writer = XmlWriter.Create(strignWriter, writerSettings)
                        xmlserializerA.Serialize(writer, req.assets.Where(Function(x) x.SerialNumber.ToLower <> "dummyserial").ToList, emptyNamespaces)
                        xmlDetails = strignWriter.ToString()
                    End Using
                End Using
                If req.vendorFee IsNot Nothing Then
                    Dim xmlserializerF = New XmlSerializer(GetType(List(Of NFTFeeDetail)))
                    Using strignWriter = New IO.StringWriter
                        Dim writerSettings = New XmlWriterSettings() With {.Indent = False, .OmitXmlDeclaration = True}
                        Using writer = XmlWriter.Create(strignWriter, writerSettings)
                            xmlserializerF.Serialize(writer, req.vendorFee, emptyNamespaces)
                            xmlFees = strignWriter.ToString()
                        End Using
                    End Using
                End If
                output.depositAddresses = New List(Of DataItem)

                For Each miningCoin In miningCoins
                    Dim coin = New CryptoCoin() With {.CoinCode = miningCoin.coinCode, .Network = miningCoin.network}
                    'we take some owner. and create deposit address
                    'if we have owners in different reserves, this will be solved on distribution stage
                    'its not implemented yet, so for now just throw
                    ValidateNftOwners(req, coin).GetAwaiter().GetResult()
                    Dim someOwner = req.owners.First()
                    Dim cust = cs.GetById(someOwner.customerID).GetAwaiter().GetResult()
                    Dim da = AddCoinToNFT(ReserveCustomerID, cust, CN, ids, names, miningCoin)
                    output.depositAddresses.Add(da)
                Next

                SessionBasket.Apps(ReserveCustomerID) = Nothing

                Dim harvestXml = ""
                If req.nftType = Models.eNftContractType.eZil Then
                    Dim harvestData = New NFTHarvestData(eNFTHarvestDataType.eZil, "ZIL") With {.type = eNFTHarvestDataType.eZil,
                                                        .accountName = "Zil",
                                                        .minimalPaymentAmount = 0.01,
                                                        .accessKey = $"{miningCoins(0).depositAddress}.{miningCoins(1).depositAddress}"}
                    Dim harvestList As New List(Of NFTHarvestData)
                    harvestList.Add(harvestData)

                    Dim xmlserializerH = New XmlSerializer(GetType(List(Of NFTHarvestData)))
                    Using strignWriter = New IO.StringWriter
                        Dim writerSettings = New XmlWriterSettings() With {.Indent = False, .OmitXmlDeclaration = True}
                        Using writer = XmlWriter.Create(strignWriter, writerSettings)
                            xmlserializerH.Serialize(writer, harvestList, emptyNamespaces)
                            harvestXml = strignWriter.ToString()
                        End Using
                    End Using
                End If
                Dim appIds = Join(miningCoins.Select(Function(x) x.depositAppId.ToString).ToArray, ",")
                Dim bbwallets = Join(miningCoins.Select(Function(x) $"{x.bbWallet.Address}^{x.coinCode}").ToArray, ",")
                params.Clear()
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@depostAppIDs", appIds))
                params.Add(New SqlParameter("@type", req.nftType))
                params.Add(New SqlParameter("@name", req.name))
                params.Add(New SqlParameter("@details", xmlDetails))
                params.Add(New SqlParameter("@vendorFees", xmlFees))
                params.Add(New SqlParameter("@bbWallets", bbwallets))
                params.Add(New SqlParameter("@startDate", req.startDate))
                params.Add(New SqlParameter("@locationName", req.locationName))
                params.Add(New SqlParameter("@locHostingCost", req.locHostingCost))
                params.Add(New SqlParameter("@locRemoteCost", req.locRemoteCost))
                params.Add(New SqlParameter("@locOnsiteCost", req.locOnsiteCost))
                params.Add(New SqlParameter("@locAdminCost", req.locAdminCost))
                params.Add(New SqlParameter("@customerID", CreatorCustomerID))
                If harvestXml <> "" Then params.Add(New SqlParameter("@harvestData", harvestXml))

                Try
                    DT = DB.ExecuteDT(CN, "spSaveNFT", params.ToArray, True)
                Catch ex As Exception
                    If ex.InnerException IsNot Nothing Then
                        Throw New gsException(ex.InnerException.Message)
                    Else
                        Throw New gsException(ex.Message)
                    End If
                End Try

                output.nftID = DT.Rows(0)("id")
                If req.nftType = Models.eNftContractType.eZil Then
                    output.watcherLink = $"https://ezil.me/personal_stats?wallet={miningCoins(0).depositAddress}.{miningCoins(1).depositAddress}&coin=etc&selectedPool=etc_zil&path=workers"
                End If

                params.Clear()
                params.Add(New SqlParameter("@id", output.nftID))
                dsNFT = DB.ExecuteDS(CN, "spGetNFT", params.ToArray)
                dsNFT.Tables(0).TableName = "nft"
                dsNFT.Tables(1).TableName = "deposits"
                dsNFT.Tables(2).TableName = "details"
                dsNFT.Tables(3).TableName = "customer"
                dsNFT.Tables(8).TableName = "attachment"

                'attach images to assets
                For Each R As DataRow In dsNFT.Tables("details").Rows
                    Dim att = attachments.FirstOrDefault(Function(x) x.name.StartsWith(R("serialNumber") & "-"))
                    att.Save(0, R("assetID"))
                Next
            Else
                Dim nft = New AccountNFT(dsNFT.Tables("nft")(0), "USD", True, True)
                output.depositAddresses = dsNFT.Tables("nft")(0).GetChildRows("deposits").Select(Function(x) New DataItem() With {.ID = x("bankName").ToString, .Value = x("bankID").ToString}).ToList
                output.nftID = dsNFT.Tables("nft")(0)("id")
                If nft.harvestList.Count > 0 Then
                    output.watcherLink = nft.harvestList(0).poolURL
                End If
                'depositAppId = dsNFT.Tables("nft")(0).GetChildRows("deposits")(0)("depositAppID")
            End If

            output.miningCoinCodes = miningCoins.Select(Function(x) x.coinCode).ToList


            'create nft holder wallet for each customer
            For Each O In req.owners
                Dim owner As New NFTOwner2 With {.customerID = O.customerID, .emailAddress = O.emailAddress}
                Dim R = dtOwners.Select("customerID=" & O.customerID & " and email='" & O.emailAddress & "'")(0)

                Dim cust = cs.GetById(O.customerID).GetAwaiter().GetResult()
                Dim reserveProvider = ReservePoolMgr.GetReserveProvider(cust)

                Dim nftStorageApp
                Dim appID As Integer
                If Common.ConvertInteger(R("nftID")) = 0 Then
                    Dim Coin = New CryptoCoin() With {.CoinCode = "ETH", .Network = "ETH"}
                    Dim newWallet As WalletBasket = WalletPoolMgr.GetWalletsAsync(Coin).GetAwaiter.GetResult

                    params.Clear()
                    params.Add(New SqlParameter("@id", -1))
                    params.Add(New SqlParameter("@customerID", R("CustomerID")))
                    params.Add(New SqlParameter("@groupID", DBNull.Value))
                    params.Add(New SqlParameter("@name", "Mining Assets"))
                    params.Add(New SqlParameter("@SecretKeyID", DBNull.Value))
                    params.Add(New SqlParameter("@BankID", newWallet.Address))
                    params.Add(New SqlParameter("@bbwallet", newWallet.Address))
                    params.Add(New SqlParameter("@bbSecretKeyID", newWallet.EncodedKey))
                    params.Add(New SqlParameter("@BankName", ""))
                    params.Add(New SqlParameter("@network", ""))
                    params.Add(New SqlParameter("@ClearGas", eChoice.No))
                    params.Add(New SqlParameter("@UseIntermediate", eChoice.No))
                    params.Add(New SqlParameter("@locked", 1))
                    params.Add(New SqlParameter("@lockedType", eAppLockType.NftStorage))
                    params.Add(New SqlParameter("@tag", "asset"))
                    If reserveProvider <> eNetworkProvider.Blockchain Then params.Add(New SqlParameter("@providerId", reserveProvider))
                    Try
                        DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
                    Catch ex As Exception
                        If ex.InnerException IsNot Nothing Then
                            Throw New gsException(ex.InnerException.Message)
                        Else
                            Throw New gsException(ex.Message)
                        End If
                    End Try

                    appID = DT.Rows(0)("id")

                    params.Clear()
                    params.Add(New SqlParameter("@id", -1))
                    params.Add(New SqlParameter("@customerID", R("CustomerID")))
                    params.Add(New SqlParameter("@typeID", eAccountType.StorageWallet))
                    params.Add(New SqlParameter("@name", "Mining Assets"))
                    params.Add(New SqlParameter("@appID", appID))
                    params.Add(New SqlParameter("@favorite ", 1))
                    DT = DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)

                    SessionBasket.Apps(R("CustomerID")) = Nothing

                    nftStorageApp = SessionBasket.Apps(R("CustomerID")).Select("id = " & appID)(0)
                Else
                    nftStorageApp = SessionBasket.Apps(R("CustomerID")).Select("id = " & R("nftID"))(0)
                End If
                owner.storageAddress = nftStorageApp("bbWallet").ToString
                owner.ownership = O.ownershipPercent

                output.owners.Add(owner)

                'save nft mapping
                If dsNFT.Tables("customer").Select("customerID = " & R("CustomerID")).Count = 0 Then
                    params.Clear()
                    params.Add(New SqlParameter("@id", -1))
                    params.Add(New SqlParameter("@customerID", R("CustomerID")))
                    params.Add(New SqlParameter("@appID", nftStorageApp("id")))
                    params.Add(New SqlParameter("@nftID", output.nftID))
                    params.Add(New SqlParameter("@ownership", O.ownershipPercent))
                    DT = DB.ExecuteDT(CN, "spSaveNFTmapping", params.ToArray)
                End If

                'create nftStorage by Coin
                For Each miningCoin In miningCoins
                    AddStorageCoinToNFT(CN, output.nftID, dsNFT, R("CustomerID"), reserveProvider, nftStorageApp, miningCoin)
                Next
            Next


            'mint NFT
            If dsNFT.Tables("nft")(0)("tokenID").ToString = "" Then
                Dim nft As New Models.MintNftRequestData
                nft.ContractDate = Now
                nft.ExternalId = output.nftID
                nft.NftContract = 1 ' req.nftType
                nft.SerialNumbers = req.assets.Where(Function(x) x.SerialNumber.ToLower <> "dummyserial").Select(Function(x) New Models.MintTaskSerialNumber With {.SerialNumber = x.SerialNumber}).ToList
                nft.TokenDistributions = output.owners.Select(Function(x) New Models.MintTaskTokenDistribution With {.Address = x.storageAddress, .Shares = x.ownership}).ToList
                nft.WaitForResult = True

                Dim nftRes = System.Threading.Tasks.Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.MintNft(nft)).GetAwaiter.GetResult()
                Dim nftRes2 = System.Threading.Tasks.Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.GetMintNftTaskStatus(nftRes.TaskId)).GetAwaiter.GetResult()

                output.nftName = $"{req.name} {output.nftID}"
                params.Clear()
                params.Add(New SqlParameter("@id", output.nftID))
                params.Add(New SqlParameter("@mintTaskID", nftRes.TaskId))
                params.Add(New SqlParameter("@tokenID", nftRes2.MintedToken.TokenId))
                params.Add(New SqlParameter("@contractTokenID", nftRes2.MintedToken.ContractTokenId))
                params.Add(New SqlParameter("@contractAddress", nftRes2.MintedToken.ContractAddress))
                params.Add(New SqlParameter("@name", output.nftName))
                DT = DB.ExecuteDT(CN, "spSaveNFT", params.ToArray)
                SessionBasket.NFTLookup = Nothing
                SessionBasket.AppBB("", "") = Nothing
                SessionBasket.GetNFTClients(DT.Rows(0)("customerID")) = Nothing
            End If


            'save legal document
            Dim attachmentPath As String = ConfigurationManager.AppSettings.Item("nftContractPath")
            If Not IO.Directory.Exists(attachmentPath) Then
                IO.Directory.CreateDirectory(attachmentPath)
            End If
            Dim filename As String = req.name & "." & output.nftID & ".pdf"

            Dim attachmentFound As Boolean = False
            Try
                attachmentFound = dsNFT.Tables("attachment").Select($"filename = '{filename}'").Count > 0
            Catch ex As Exception
            End Try
            If attachmentFound = False Then
                Dim attachment = New AccountNFTAttachment With {
                                .id = -1,
                                .filename = attachmentPath & filename,
                                .name = req.name,
                                .type = AccountNFTAttachment.eType.NftAgreement,
                                .bytes = req.legalAgreementPDF
                            }
                attachment.Save(output.nftID, 0)
            End If


            Return output
        Catch ex As gsException
            Throw
        Catch ex As Exception
            Throw New Exception(ex.ToString & vbCrLf & Newtonsoft.Json.JsonConvert.SerializeObject(req))
        End Try
    End Function

    Private Shared Function AddCoinToNFT(ReserveCustomerID As Integer, cust As Customer, CN As SqlConnection, ids() As String, names() As String, ByRef miningCoin As MiningCoin) As DataItem
        Dim depositWallet As WalletBasket
        Dim coin = New CryptoCoin() With {.CoinCode = miningCoin.coinCode, .Network = miningCoin.network}

        depositWallet = WalletPoolMgr.GetWalletsV2Async(coin, cust).GetAwaiter().GetResult().First()

        coin = New CryptoCoin() With {.CoinCode = "ETH", .Network = "ETH"}
        miningCoin.bbWallet = WalletPoolMgr.GetWalletsAsync(coin).GetAwaiter.GetResult

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", -1))
        params.Add(New SqlParameter("@customerID", ReserveCustomerID))
        params.Add(New SqlParameter("@groupID", DBNull.Value))
        params.Add(New SqlParameter("@name", "nft " & Left(Join(names, ","), 100)))
        params.Add(New SqlParameter("@SecretKeyID", depositWallet.EncodedKey))
        params.Add(New SqlParameter("@BankID", depositWallet.Address))
        params.Add(New SqlParameter("@BankName", miningCoin.coinCode))
        params.Add(New SqlParameter("@network", miningCoin.network))
        params.Add(New SqlParameter("@ClearGas", eChoice.No))
        params.Add(New SqlParameter("@UseIntermediate", eChoice.No))
        params.Add(New SqlParameter("@locked", 1))
        params.Add(New SqlParameter("@lockedType", eAppLockType.NftDeposit))
        params.Add(New SqlParameter("@tag", "nft-" & Join(ids, ",")))
        params.Add(New SqlParameter("@bbwallet", miningCoin.bbWallet.Address))
        params.Add(New SqlParameter("@bbSecretKeyID", miningCoin.bbWallet.EncodedKey))
        'If Not String.IsNullOrEmpty(depositWallet.Network) Then params.Add(New SqlParameter("@reserveWalletNetwork", depositWallet.Network))
        params.Add(New SqlParameter("@providerData", depositWallet.Wallet.walletData))
        params.Add(New SqlParameter("@providerId", depositWallet.Provider))

        Dim DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
        miningCoin.depositAppId = DT.Rows(0).Item("id")
        miningCoin.depositAddress = depositWallet.Address

        If depositWallet.Provider = eNetworkProvider.Wyre Then
            Dim wcwSvc = Biz.Services.ServiceFactory.GetWyreCustomerWalletService()
            wcwSvc.ResetCache()
        End If
        params.Clear()
        params.Add(New SqlParameter("@id", -1))
        params.Add(New SqlParameter("@customerID", ReserveCustomerID))
        params.Add(New SqlParameter("@typeID", eAccountType.InternalUse))
        params.Add(New SqlParameter("@name", "nft payout - " & Left(Join(names, ","), 100)))
        params.Add(New SqlParameter("@appID", miningCoin.depositAppId))
        params.Add(New SqlParameter("@favorite ", 0))
        DT = DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)

        Return New DataItem With {.ID = miningCoin.coinCode, .Value = depositWallet.Address}
    End Function
    Private Shared Function AddCoinToNFTnonBB(clientCustomerID As Integer, nftID As Integer, CN As SqlConnection, ids() As String, names() As String, ByRef miningCoin As MiningCoin) As DataItem
        Dim depositWallet As WalletBasket
        Dim coin = New CryptoCoin() With {.CoinCode = miningCoin.coinCode, .Network = miningCoin.network}

        depositWallet = WalletPoolMgr.GetWalletsAsync(coin).GetAwaiter().GetResult()

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", -1))
        params.Add(New SqlParameter("@customerID", clientCustomerID))
        params.Add(New SqlParameter("@groupID", DBNull.Value))
        params.Add(New SqlParameter("@name", $"Mining {miningCoin.coinCode} {nftID}"))
        params.Add(New SqlParameter("@SecretKeyID", depositWallet.EncodedKey))
        params.Add(New SqlParameter("@BankID", depositWallet.Address))
        params.Add(New SqlParameter("@BankName", miningCoin.coinCode))
        params.Add(New SqlParameter("@network", miningCoin.network))
        params.Add(New SqlParameter("@ClearGas", eChoice.No))
        params.Add(New SqlParameter("@UseIntermediate", eChoice.No))
        params.Add(New SqlParameter("@locked", 1))
        params.Add(New SqlParameter("@lockedType", eAppLockType.NftDeposit))
        params.Add(New SqlParameter("@tag", "nft-" & Join(ids, ",")))
        'params.Add(New SqlParameter("@bbwallet", miningCoin.bbWallet.Address))
        'params.Add(New SqlParameter("@bbSecretKeyID", miningCoin.bbWallet.EncodedKey))
        'If Not String.IsNullOrEmpty(depositWallet.Network) Then params.Add(New SqlParameter("@reserveWalletNetwork", depositWallet.Network))
        params.Add(New SqlParameter("@providerData", depositWallet.Wallet.walletData))
        params.Add(New SqlParameter("@providerId", depositWallet.Provider))

        Dim DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
        miningCoin.depositAppId = DT.Rows(0).Item("id")
        miningCoin.depositAddress = depositWallet.Address

        If depositWallet.Provider = eNetworkProvider.Wyre Then
            Dim wcwSvc = Biz.Services.ServiceFactory.GetWyreCustomerWalletService()
            wcwSvc.ResetCache()
        End If
        params.Clear()
        params.Add(New SqlParameter("@id", -1))
        params.Add(New SqlParameter("@customerID", clientCustomerID))
        params.Add(New SqlParameter("@typeID", eAccountType.StorageWallet))
        params.Add(New SqlParameter("@name", $"Mining {miningCoin.coinCode} {nftID}"))
        params.Add(New SqlParameter("@appID", miningCoin.depositAppId))
        params.Add(New SqlParameter("@favorite ", 1))
        DT = DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)

        Return New DataItem With {.ID = miningCoin.coinCode, .Value = depositWallet.Address}
    End Function

    Private Shared Sub AddStorageCoinToNFT(CN As SqlConnection, nftID As Integer, dsNFT As DataSet, customerId As Integer, reserveProvider As eNetworkProvider, nftStorageApp As Object, miningCoin As MiningCoin)
        If SessionBasket.Apps(customerId).Select("bankName = '" & miningCoin.coinCode & "' and network = '" & miningCoin.network & "' and bbwallet = '" & nftStorageApp("bbwallet") & "'").Count = 0 Then
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@customerID", customerId)) ' 346
            params.Add(New SqlParameter("@groupID", DBNull.Value))
            params.Add(New SqlParameter("@name", "Mining Assets " & miningCoin.coinCode))
            params.Add(New SqlParameter("@SecretKeyID", DBNull.Value))
            params.Add(New SqlParameter("@BankID", nftStorageApp("BankID")))
            params.Add(New SqlParameter("@bbwallet", nftStorageApp("bbwallet")))
            params.Add(New SqlParameter("@bbSecretKeyID", nftStorageApp("bbSecretKeyID")))
            params.Add(New SqlParameter("@BankName", miningCoin.coinCode))
            params.Add(New SqlParameter("@network", miningCoin.network))
            params.Add(New SqlParameter("@ClearGas", eChoice.No))
            params.Add(New SqlParameter("@UseIntermediate", eChoice.No))
            params.Add(New SqlParameter("@locked", 1))
            params.Add(New SqlParameter("@lockedType", eAppLockType.SubApp))
            params.Add(New SqlParameter("@tag", "asset"))
            params.Add(New SqlParameter("@createLinkCustomerID", dsNFT.Tables("nft")(0)("vendorCustomerID")))
            params.Add(New SqlParameter("@createLinkNftID", nftID))
            If reserveProvider <> eNetworkProvider.Blockchain Then params.Add(New SqlParameter("@providerId", reserveProvider))

            Dim DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
            Dim appID = DT.Rows(0)("id")

            params.Clear()
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@customerID", customerId))
            params.Add(New SqlParameter("@typeID", eAccountType.StorageWallet))
            params.Add(New SqlParameter("@name", "Mining Assets " & miningCoin.coinCode))
            params.Add(New SqlParameter("@appID", appID))
            params.Add(New SqlParameter("@favorite ", 1))
            DT = DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)

            SessionBasket.Apps(customerId) = Nothing
        End If
    End Sub

    Public Shared Function GetNFTs(req As GetNFTsInput) As GetNFTsResult
        Dim output As New GetNFTsResult
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DS = SessionBasket.LoadNFTs(0, 0, 0, False, False, False, GetNFTAssetInput.eSearchType.Any, "", Nothing, GetNFTAssetInput.eLogicalOperator.None, Nothing, Nothing, Nothing, (New Integer() {req.customerID}).ToList, Nothing, Nothing, GetNFTAssetInput.eLock.None, AccountNFTAsset.eTaskState.None, req.id)
        output.nfts = DS.Tables("nft").Select().Select(Function(x) New AccountNFT(x, x.GetChildRows("customers").ToList, req.includeAssset, True)).ToList
        Return output
    End Function
    Public Shared Function AddNFTAssets(Request As HttpRequestMessage, req As AddNFTAssetsInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As List(Of SqlParameter)

        For Each A In req.assets
            If A.MinerName.IndexOf(".") > 0 Then
                A.MinerName = Split(A.MinerName, ".")(1) 'remove Username
            End If

            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@nftID", req.nftId))
            If A.Name <> "" Then params.Add(New SqlParameter("@name", A.Name))
            If A.SerialNumber <> "" Then params.Add(New SqlParameter("@serialNumber", A.SerialNumber))
            If A.MinerName <> "" Then params.Add(New SqlParameter("@internalName", A.MinerName))
            If A.Description <> "" Then params.Add(New SqlParameter("@description", A.Description))
            If A.MinerPower > 0 Then params.Add(New SqlParameter("@power", A.MinerPower))
            If A.OutputTH > 0 Then params.Add(New SqlParameter("@output", A.OutputTH))
            If A.Brand <> "" Then params.Add(New SqlParameter("@brand", A.Brand))
            If A.IP <> "" Then params.Add(New SqlParameter("@ipAddress", A.IP))
            If A.Mac <> "" Then params.Add(New SqlParameter("@macAddress", A.Mac))
            If A.Address <> "" Then params.Add(New SqlParameter("@address", A.Address))
            If A.ErrorID > 0 Then params.Add(New SqlParameter("@errorID", A.ErrorID))
            If A.StageID > 0 Then params.Add(New SqlParameter("@stageID", A.StageID))

            Dim DT = DB.ExecuteDT(CN, "spSaveCustomerNftAssset", params.ToArray)
            Dim id As Integer = DT.Rows(0).Item("id")

            If A.Images IsNot Nothing AndAlso A.Images.Count > 0 Then
                Dim counter = IO.Directory.GetFiles(ConfigurationManager.AppSettings.Item("nftAssetPath"), A.SerialNumber & "*.jpg").Count + 1
                For Each d In A.Images
                    Dim att = New AccountNFTAttachment With {
                                .id = -1,
                                .filename = ConfigurationManager.AppSettings.Item("nftAssetPath") & A.SerialNumber & "-" & counter & ".jpg",
                                .name = A.SerialNumber & "-" & counter,
                                .type = AccountNFTAttachment.eType.General,
                                .bytes = d
                            }
                    att.Save(0, id)

                    counter += 1
                Next
            End If
        Next

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function SaveNFTWithdrawAmount(Request As HttpRequestMessage, req As SaveNFTWithdrawAmountInput) As HttpResponseMessage
        Dim NFT = SessionBasket.NFTs(False, req.nftID).FirstOrDefault
        NFT.harvestList(0).minimalPaymentAmount = req.amount
        Using client = New HttpClient
            Dim url = $"{GetViaBtcServiceUrl()}/ViaBtcService/rest/UpdateMinimalPayment"
            Dim payload = "{""request"": {""ApiKey"": """ & NFT.harvestList(0).apiKey & """,""SubAccountId"": " & NFT.harvestList(0).userID & ",""MinimalPaymentAmount"": """ & req.amount & """}}"

            Dim reqH = New HttpRequestMessage(HttpMethod.Post, url) With {
                                        .Content = New StringContent(payload, Text.Encoding.UTF8, "application/json")
                                    }

            Try
                Dim resH = System.Threading.Tasks.Task.Run(Async Function() Await client.SendAsync(reqH).ConfigureAwait(False)).GetAwaiter.GetResult
            Catch ex As Net.WebException
                Dim sr As New IO.StreamReader(ex.Response.GetResponseStream())
                Throw New Exception(sr.ReadToEnd)
            End Try
        End Using


        Dim xmlserializer = New XmlSerializer(GetType(List(Of NFTHarvestData)))
        Dim xml = ""
        Dim emptyNamespaces = New XmlSerializerNamespaces({XmlQualifiedName.Empty})
        Using strignWriter = New IO.StringWriter
            Dim writerSettings = New XmlWriterSettings() With {.Indent = False, .OmitXmlDeclaration = True}
            Using writer = XmlWriter.Create(strignWriter, writerSettings)
                xmlserializer.Serialize(writer, NFT.harvestList, emptyNamespaces)
                xml = strignWriter.ToString()
            End Using
        End Using

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", req.nftID))
        params.Add(New SqlParameter("@harvestData", xml))

        Dim output As New SaveNFTResult
        Dim DT = DB.ExecuteDT(CN, "spSaveNFT", params.ToArray, True)
        output.id = DT.Rows(0).Item("id")

        SessionBasket.NFTs(False, 0) = Nothing

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function GetViaBtcServiceUrl() As String
        Dim url As String = Nothing
        Try
            url = ConfigurationManager.AppSettings.Item("viaBtcUrl")
        Catch ex As Exception
        End Try
        Return If(url, "http://10.50.100.81:8002").TrimEnd("/")
    End Function

    Public Shared Function GetNFTStatsByGroup(Request As HttpRequestMessage, req As GetNFTStatsByGroupInput) As HttpResponseMessage
        Dim watcher As watcherData = Nothing
        If SessionBasket.CurrentVisitor.ActiveCustomer Is Nothing Then
            watcher = ValidWatcherLink(req.watcherInfo)
            If watcher Is Nothing OrElse watcher.nftID <> req.nftID Then
                Throw New gsException("Not allowed")
            End If
        End If

        Dim output As New GetNFTStatsResult With {.categories = New List(Of String), .activeMinerData = New List(Of Decimal), .hashrateData = New List(Of Decimal)}
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim pList = New List(Of SqlParameter)
        Dim DT As DataTable

        pList.Add(New SqlParameter("@type", req.type))
        If req.assetIDs IsNot Nothing AndAlso req.assetIDs.Count > 0 Then
            pList.Add(New SqlParameter("@assetIDs", String.Join(",", req.assetIDs)))
            DT = DB.ExecuteDT(CN, "spGetNFTMiningStatsByGroup", pList.ToArray)
        Else
            pList.Add(New SqlParameter("@nftid", req.nftID))
            Dim DS As DataSet = DB.ExecuteDS(CN, "spGetNFTMiningStats", pList.ToArray)
            DT = DS.Tables(1)
        End If

        Dim chartRows = DT.Select.ToList
        Dim multiplier As Decimal
        If chartRows.FirstOrDefault(Function(x) Common.ConvertDecimal(x("hashrate")) > 0 AndAlso x("hashrate") < 1000) IsNot Nothing Then
            'present as Gigahash
            multiplier = 1
            output.hashratePresentation = "G"
        ElseIf chartRows.FirstOrDefault(Function(x) Common.ConvertDecimal(x("hashrate")) > 0 AndAlso x("hashrate") < 1000000) IsNot Nothing Then
            'present as Terahash
            multiplier = 0.001D
            output.hashratePresentation = "T"
        Else
            'present as Petahash
            multiplier = 0.000001D
            output.hashratePresentation = "P"
        End If

        For Each R As DataRow In chartRows
            If req.type = eGetNFTStatsType.Daily Then
                output.categories.Add(CDate(R("stamp")).ToString("ddd MMM dd"))
            Else
                output.categories.Add(CDate(R("stamp")).ToString("ddd HH tt"))
            End If

            output.hashrateData.Add(Math.Round(Common.ConvertDecimal(R("hashrate")) * multiplier, 2))
            output.activeMinerData.Add(Common.ConvertDecimal(R("activeMiners")))
            output.rejectRateData.Add(Common.ConvertDecimal(R("rejectRate")))
            output.kWUsed.Add(Common.ConvertInteger(R("kWused")))
        Next

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetNFTPerfornace(Request As HttpRequestMessage, req As GetNFTPerfornaceInput) As HttpResponseMessage
        Dim output As New getNFTPerfornaceResult With {.coins = New Dictionary(Of String, List(Of getNFTPerfornaceItem))}

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim pList = New List(Of SqlParameter)

        pList.Add(New SqlParameter("@ownerCustomerId", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        pList.Add(New SqlParameter("@fromDt", req.fromDate))
        pList.Add(New SqlParameter("@toDt", req.toDate))
        If req.coinCode <> "" Then
            pList.Add(New SqlParameter("@coinCode", req.coinCode))
        End If

        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetMiningPerformance", pList.ToArray)

        For Each R In DT.Select
            Dim lst As List(Of getNFTPerfornaceItem) = Nothing
            If output.coins.TryGetValue(R("coinCode"), lst) = False Then
                lst = New List(Of getNFTPerfornaceItem)
                output.coins.Add(R("coinCode"), lst)
            End If
            lst.Add(New getNFTPerfornaceItem With {.dt = Common.ConvertDate(R("dt")),
                                                   .units = Common.ConvertInteger(R("activeUnits")),
                                                   .profit = Common.ConvertDecimal(R("profit")),
                                                   .rate = Common.ConvertDecimal(R("coinPrice"))})
        Next

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetNFTStats(Request As HttpRequestMessage, req As GetNFTStatsInput) As HttpResponseMessage
        Dim output As New GetNFTStatsResult With {.categories = New List(Of String), .activeMinerData = New List(Of Decimal), .hashrateData = New List(Of Decimal)}

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim pList = New List(Of SqlParameter)
        If req.nftID > 0 Then
            pList.Add(New SqlParameter("@nftid", req.nftID))
        Else
            pList.Add(New SqlParameter("@appID", req.appID))
            pList.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        End If
        If req.includeAssets Then pList.Add(New SqlParameter("@includeAssets", 1))
        pList.Add(New SqlParameter("@type", req.type))
        Dim DS As DataSet = DB.ExecuteDS(CN, "spGetNFTMiningStats", pList.ToArray)
        DS.Tables(0).TableName = "Stats"
        DS.Tables(1).TableName = "Chart"
        DS.Tables(2).TableName = "Hashrate"
        DS.Tables(3).TableName = "Workers"
        Dim NFT As AccountNFT = Nothing

        If DS.Tables("Stats").Rows.Count > 0 Then
            DS.Tables("Hashrate").PrimaryKey = New DataColumn() {DS.Tables("Hashrate").Columns("id")}

            NFT = SessionBasket.NFTs(req.includeAssets, DS.Tables("Stats").Rows(0)("nftID")).First
            'Dim inactiveMiners = Split(DS.Tables("Stats").Rows(0)("inactiveWorkers").ToString, ",").ToList

            output.poolURLs = NFT.harvestList.Select(Function(x) New DataItem With {.ID = x.type, .Value = x.poolURL}).ToList

            output.LatestActiveMiners = DS.Tables("Stats").Rows(0)("activeMiners")
            output.LatestHashrate = DS.Tables("Stats").Rows(0)("hashrate")
            output.LatestTimestamp = DS.Tables("Stats").Rows(0)("stamp")
            output.assetsCount = NFT.assetsCount
            'If DS.Tables("Stats").Rows(0)("inactiveWorkers").ToString <> "" Then
            '    inactiveMiners = Split(DS.Tables("Stats").Rows(0)("inactiveWorkers").ToString, ",").ToList
            'End If

            output.workers = NFT.assets.Select(Function(x)
                                                   Dim out = New GetNFTStatsResult.worker With {
                                                       .activeStatus = x.activeStatus,
                                                       .avgHashrate = x.avgHashrate,
                                                       .currentHashrate = x.currentHashrate,
                                                       .images = x.images,
                                                       .name = x.name,
                                                       .power = x.power,
                                                       .serialNumber = x.serialNumber,
                                                       .tasksCount = x.tasksCount
                                                   }

                                                   'Dim row = DS.Tables("Hashrate").Rows.Find(x.id) '.Select("workerName = '" & x.minerName & "'")
                                                   'If row IsNot Nothing Then
                                                   '    out.hourHashrate = Math.Round(Common.ConvertLong(row("hourHashrate")) / Math.Pow(10, NFT.HashrateDividePower), 3)
                                                   '    out.minHashrate = Math.Round(Common.ConvertLong(row("minHashrate")) / Math.Pow(10, NFT.HashrateDividePower), 3)
                                                   '    out.active = x.activeStatus
                                                   'End If

                                                   Dim rows = DS.Tables("Workers").Select("workerName = '" & x.minerName & "'")
                                                   out.hashrateLabels = rows.Select(Function(z) CDate(z("stamp")).ToString("ddd Htt")).ToList
                                                   out.hashrateValues = rows.Select(Function(z) CDec(Math.Round(Common.ConvertLong(z("hashrate")) / Math.Pow(10, NFT.HashrateDividePower), 3))).ToList

                                                   ' inactiveMiners.FirstOrDefault(Function(z) String.Compare(z, x.minerName, True) = 0) Is Nothing
                                                   Return out
                                               End Function).ToList
        ElseIf req.nftID > 0 Then
            NFT = SessionBasket.NFTs(True, req.nftID).First
            output.poolURLs = NFT.harvestList.Select(Function(x) New DataItem With {.ID = x.type, .Value = x.poolURL}).ToList
        End If

        output.workerHashratePresentation = NFT.HashratePresentation

        Dim chartRows = DS.Tables("Chart").Select.ToList
        Dim multiplier As Decimal
        If NFT IsNot Nothing AndAlso NFT.HashratePresentation = "T" Then
            If chartRows.FirstOrDefault(Function(x) x("hashrate") > 0 AndAlso x("hashrate") < 1000) IsNot Nothing Then
                'present as Terahash
                multiplier = 0.001D
                output.hashratePresentation = "T"
            Else
                'present as Petahash
                multiplier = 0.000001D
                output.hashratePresentation = "P"
            End If
        Else
            If chartRows.FirstOrDefault(Function(x) x("hashrate") > 0 AndAlso x("hashrate") < 1000) IsNot Nothing Then
                'present as Gigahash
                multiplier = 1
                output.hashratePresentation = "G"
            Else
                'present as Terahash
                multiplier = 0.001D
                output.hashratePresentation = "T"
            End If
        End If

        For Each R As DataRow In chartRows
            If req.type = eGetNFTStatsType.Daily Then
                output.categories.Add(CDate(R("stamp")).ToString("MMM dd"))
            Else
                output.categories.Add(CDate(R("stamp")).ToString("ddd hh tt"))
            End If

            output.hashrateData.Add(R("hashrate") * multiplier)
            output.activeMinerData.Add(R("activeMiners"))
        Next


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveNFTAsset(Request As HttpRequestMessage, req As SaveNFTAssetInput) As HttpResponseMessage
        Dim output = SaveNFTAsset(req)
        Dim res As HttpResponseMessage = Request.CreateResponse(If(output.errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function SaveNFTAsset(req As SaveNFTAssetInput) As SaveNFTAssetResult
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim resetCache As Boolean = False
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer

        For Each A In req.assets.Where(Function(x) x.status <> eStatus.Existing AndAlso x.status <> eStatus.Invalid)
            Dim params As List(Of SqlParameter)
            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", A.id))
            params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
            If A.nftID > 0 Then params.Add(New SqlParameter("@nftID", A.nftID))
            If A.name <> "" AndAlso A.name <> "null" Then params.Add(New SqlParameter("@name", A.name))
            If A.serialNumber <> "" AndAlso A.serialNumber <> "null" Then params.Add(New SqlParameter("@serialNumber", A.serialNumber))
            If A.internalName <> "" Then params.Add(New SqlParameter("@internalName", If(A.internalName = "null", DBNull.Value, A.internalName)))
            If A.description <> "" Then params.Add(New SqlParameter("@description", If(A.description = "null", DBNull.Value, A.description)))
            If A.power > 0 Then params.Add(New SqlParameter("@power", A.power))
            If A.OutputTH > 0 Then params.Add(New SqlParameter("@output", A.OutputTH))
            If A.psuSerialNumber <> "" Then params.Add(New SqlParameter("@psuSerialNumber", If(A.psuSerialNumber = "null", DBNull.Value, A.psuSerialNumber)))
            If A.ipAddress <> "" Then params.Add(New SqlParameter("@ipAddress", If(A.ipAddress = "null", DBNull.Value, A.ipAddress)))
            If A.macAddress <> "" Then params.Add(New SqlParameter("@macAddress", If(A.macAddress = "null", DBNull.Value, A.macAddress)))
            If A.address <> "" Then params.Add(New SqlParameter("@address", If(A.address = "null", DBNull.Value, A.address)))
            If A.brand <> "" Then params.Add(New SqlParameter("@brand", A.brand))
            If A.hostingType > 0 Then params.Add(New SqlParameter("@hostingType", A.hostingType))
            If A.sellerWarrantyDate > #1/1/2000# Then
                params.Add(New SqlParameter("@sellerWarrantyDate", A.sellerWarrantyDate))
            ElseIf A.sellerWarrantyDate = #1/1/2000# Then
                params.Add(New SqlParameter("@sellerWarrantyDate", DBNull.Value))
            End If
            If A.manufWarrantyDate > #1/1/2000# Then
                params.Add(New SqlParameter("@manufWarrantyDate", A.manufWarrantyDate))
            ElseIf A.manufWarrantyDate = #1/1/2000# Then
                params.Add(New SqlParameter("@manufWarrantyDate", DBNull.Value))
            End If
            params.Add(New SqlParameter("@errorID", A.errorID))
            params.Add(New SqlParameter("@stageID", A.stageID))
            If A.managementID <> "" Then params.Add(New SqlParameter("@managementID", A.managementID))
            If A.unitCost <> 0 Then params.Add(New SqlParameter("@unitCost", A.unitCost))
            params.Add(New SqlParameter("@unitCostFinal", A.unitCostFinal))
            If A.purchaseDate > #1/1/2000# Then
                params.Add(New SqlParameter("@purchaseDate", A.purchaseDate))
            ElseIf A.purchaseDate = #1/1/2000# Then
                params.Add(New SqlParameter("@purchaseDate", DBNull.Value))
            End If
            If A.shipDate > #1/1/2000# Then
                params.Add(New SqlParameter("@shipDate", A.shipDate))
            ElseIf A.shipDate = #1/1/2000# Then
                params.Add(New SqlParameter("@shipDate", DBNull.Value))
            End If
            If A.orderDate > #1/1/2000# Then
                params.Add(New SqlParameter("@orderDate", A.orderDate))
            ElseIf A.orderDate = #1/1/2000# Then
                params.Add(New SqlParameter("@orderDate", DBNull.Value))
            End If
            If A.deliveryDate > #1/1/2000# Then
                params.Add(New SqlParameter("@deliveryDate", A.deliveryDate))
            ElseIf A.deliveryDate = #1/1/2000# Then
                params.Add(New SqlParameter("@deliveryDate", DBNull.Value))
            End If
            If A.purchasePO <> "" Then params.Add(New SqlParameter("@purchasePO", If(A.purchasePO = "null", DBNull.Value, A.purchasePO)))
            If A.poID <> "" Then params.Add(New SqlParameter("@poID", If(A.poID = "null", DBNull.Value, A.poID)))
            If A.soID <> "" Then params.Add(New SqlParameter("@soID", If(A.soID = "null", DBNull.Value, A.soID)))
            If A.soIDqty <> "" Then params.Add(New SqlParameter("@soIDqty", If(A.soIDqty = "null", DBNull.Value, A.soIDqty)))

            Dim DT = DB.ExecuteDT(CN, "spSaveCustomerNftAssset", params.ToArray)

            If A.imagesData IsNot Nothing Then
                Dim counter = IO.Directory.GetFiles(ConfigurationManager.AppSettings.Item("nftAssetPath"), A.serialNumber & "*.jpg").Count + 1
                For Each d In A.imagesData
                    Dim att = New AccountNFTAttachment With {
                                .id = -1,
                                .filename = ConfigurationManager.AppSettings.Item("nftAssetPath") & A.serialNumber & "-" & counter & ".jpg",
                                .name = A.serialNumber & "-" & counter,
                                .type = AccountNFTAttachment.eType.General,
                                .bytes = Convert.FromBase64String(HttpUtility.UrlDecode(d)).ToArray
                            }
                    att.Save(0, A.id)

                    counter += 1
                Next
            End If

            'resetCache = True
        Next

        Dim tagChanged As Boolean = False
        For Each A In req.assets.Where(Function(x) x.forceSaveTags OrElse x.tags?.Exists(Function(z) z.status <> eStatus.Existing AndAlso z.status <> eStatus.Invalid))
            Dim params As List(Of SqlParameter)
            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@assetID", A.id))
            If A.tags IsNot Nothing Then params.Add(New SqlParameter("@tagIDs", Join(A.tags.Where(Function(x) x.status <> eStatus.Deleted).Select(Function(x) x.id.ToString).ToArray, ",")))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            Dim DT = DB.ExecuteDT(CN, "spSaveCustomerNftAsssetTag", params.ToArray)

            tagChanged = True
        Next

        For Each A In req.assets.Where(Function(x) x.history IsNot Nothing AndAlso x.history.Exists(Function(z) z.status <> eStatus.Existing AndAlso z.status <> eStatus.Invalid))
            For Each H In A.history.Where(Function(x) x.status <> eStatus.Existing AndAlso x.status <> eStatus.Invalid)
                Dim params As List(Of SqlParameter)
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@assetID", A.id))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@notes", H.notes))
                Dim DT = DB.ExecuteDT(CN, "spSaveCustomerNftAssetHistory", params.ToArray)
            Next
        Next

        For Each A In req.assets.Where(Function(x) x.images IsNot Nothing AndAlso x.images.Exists(Function(z) z.status = eStatus.Deleted))
            For Each Att In A.images.Where(Function(x) x.status = eStatus.Deleted)
                Dim params As List(Of SqlParameter)
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", Att.id))
                params.Add(New SqlParameter("@type", 0))
                params.Add(New SqlParameter("@deleteBy", SessionBasket.CurrentVisitor.User.ID))
                Dim DT = DB.ExecuteDT(CN, "spSaveNftAttachment", params.ToArray)

                Dim filename = ConfigurationManager.AppSettings.Item("nftAssetPath") & Att.filename
                If IO.File.Exists(filename) Then
                    Try
                        IO.File.Delete(filename)
                    Catch
                    End Try
                End If
            Next
        Next


        Dim output As New SaveNFTAssetResult With {.errors = New List(Of DataItem), .assets = New List(Of AccountNFTAsset)}
        For Each A In req.assets.Where(Function(x) x.lock.status <> eStatus.Existing AndAlso x.status <> eStatus.Invalid)
            Dim params As List(Of SqlParameter)
            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@assetID", A.id))
            params.Add(New SqlParameter("@versionStamp", A.lock.VersionStamp))
            params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
            If Common.ConvertInteger(A.lock?.LockBy?.ID) > 0 Then params.Add(New SqlParameter("@lockBy", A.lock.LockBy.ID))
            If A.lock.systemLock Then params.Add(New SqlParameter("@systemLock", 1))

            Try
                Dim DT = DB.ExecuteDT(CN, "spSaveNftAssetLock", params.ToArray)
                A.lock.VersionStamp = DT.Rows(0)("timeStamp")
                output.assets.Add(A)
            Catch ex As Exception When ex.ToString.Contains("is outdated")
                output.errors.Add(New DataItem With {.ID = "critical", .Value = "Lock cannot be obtained for asset id:  " & A.id, .Value2 = A.id, .Value3 = "lock"})
            Catch ex As Exception When ex.ToString.Contains("locked by")
                output.errors.Add(New DataItem With {.ID = "critical", .Value = "Lock cannot be obtained for asset id:  " & A.id, .Value2 = A.id, .Value3 = "lock"})
            End Try

            resetCache = True
        Next

        If resetCache AndAlso req.searchID <> "" Then
            SessionBasket.SessionData(req.searchID) = Nothing
        End If
        If tagChanged Then
            SessionBasket.NFTTagsRaw(req.mode) = Nothing
        End If

        Return output
    End Function

    Public Shared Function SaveNFTAssetBulk(Request As HttpRequestMessage, req As SaveNFTAssetBulkInput) As HttpResponseMessage
        Dim output As New SaveNFTAssetBulkResult With {.errors = New List(Of DataItem)}
        Dim colSerial As Integer = -1
        Dim colInternal As Integer = -1
        Dim colIP As Integer = -1
        Dim colAddress As Integer = -1
        Dim colMac As Integer = -1
        Dim colPSU As Integer = -1
        Dim colDescription As Integer = -1
        Dim colHostingType As Integer = -1
        Dim colSellerWarrantyDate As Integer = -1
        Dim colManufWarrantyDate As Integer = -1
        Dim colErrorID As Integer = -1
        Dim colStageID As Integer = -1
        Dim colunitCost As Integer = -1
        Dim colunitCostFinal As Integer = -1
        Dim colpurchaseDate As Integer = -1
        Dim colpurchasePO As Integer = -1
        Dim colpoID As Integer = -1
        Dim colsoID As Integer = -1
        Dim colshipDate As Integer = -1
        Dim colOrderDate As Integer = -1
        Dim colDeliveryDate As Integer = -1
        Dim colsoIDqty As Integer = -1
        Dim colManagementID As Integer = -1

        For i = 0 To req.columns.Count - 1
            Select Case req.columns(i).ToLower.Replace(" ", "")
                Case "serial", "serialnumber"
                    colSerial = i
                Case "internal", "internalname"
                    colInternal = i
                Case "ipaddress", "ip"
                    colIP = i
                Case "address"
                    colAddress = i
                Case "mac", "macaddress"
                    colMac = i
                Case "psu", "psuserial", "psuserialnumber"
                    colPSU = i
                Case "description"
                    colDescription = i
                Case "hostingtype", "hosting"
                    colHostingType = i  'MUST BE ENUM number
                Case "sellerwarrantydate"
                    colSellerWarrantyDate = i
                Case "manufwarrantywate", "manufaturerwarrantydate"
                    colManufWarrantyDate = i
                Case "errorid"
                    colErrorID = i
                Case "stageid"
                    colStageID = i
                Case "unitcost"
                    colunitCost = i
                Case "unitcostfinal"
                    colunitCostFinal = i
                Case "purchasedate"
                    colpurchaseDate = i
                Case "shipdate"
                    colshipDate = i
                Case "orderdate"
                    colOrderDate = i
                Case "deliverydate"
                    colDeliveryDate = i
                Case "soidqty"
                    colsoIDqty = i
                Case "purchasepo"
                    colpurchasePO = i
                Case "poid"
                    colpoID = i
                Case "soid"
                    colsoID = i
                Case "managementid"
                    colManagementID = i
                Case "id", "location", "brand", "name", "outputth", "algorithm", "createdate", "power"
                    Continue For
                Case Else
                    output.errors.Add(New DataItem With {.ID = "critical", .Value = "Unexpected Column: " & req.columns(i)})
            End Select
        Next
        If colSerial < 0 Then output.errors.Add(New DataItem With {.ID = "critical", .Value = "Serial Number column is required"})
        If colAddress < 0 AndAlso colDescription < 0 AndAlso colInternal < 0 AndAlso colIP < 0 AndAlso colMac < 9 AndAlso colPSU < 0 Then
            output.errors.Add(New DataItem With {.ID = "critical", .Value = "At least one data column is required"})
        End If

        If output.errors.Count = 0 Then
            Dim subjects As New List(Of AccountNFTAsset)

            Dim rowIndex As Integer = 0
            For Each row In req.rows
                rowIndex += 1
                If row.Count = 1 AndAlso row(0) = "" Then
                    Continue For
                ElseIf row.Count = 1 OrElse row(colSerial).Trim = "" Then
                    output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Row {rowIndex} missing serial # and wasn't processed"})
                    Continue For
                End If
                subjects.Add(New AccountNFTAsset With {.serialNumber = row(colSerial).Trim})
            Next

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim resetCache As Boolean = False
            Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@serialNumbers", Join(subjects.Select(Function(x) x.serialNumber).ToArray, ",")))
            Dim dsNFT = DB.ExecuteDS(CN, "spGetNFT", params.ToArray)
            dsNFT.Tables(0).TableName = "nft"
            dsNFT.Tables(1).TableName = "deposits"
            dsNFT.Tables(2).TableName = "details"
            dsNFT.Tables(3).TableName = "customer"

            Dim t = GetType(AccountNFTAsset)
            For Each row In dsNFT.Tables("details").Rows
                Dim asset = subjects.FirstOrDefault(Function(x) String.Compare(x.serialNumber, row("serialNumber").ToString, True) = 0)
                If asset IsNot Nothing Then
                    subjects.Remove(asset)
                    asset = New AccountNFTAsset(row, True)
                    subjects.Add(asset)

                    Dim data = req.rows.FirstOrDefault(Function(x) String.Compare(x(colSerial), asset.serialNumber, True) = 0)
                    Dim err As Boolean = False

                    Try
                        asset.address = ParseInput(data, asset.address, colAddress, t.GetProperty("address"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.description = ParseInput(data, asset.description, colDescription, t.GetProperty("description"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try

                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.internalName = ParseInput(data, asset.internalName, colInternal, t.GetProperty("internalName"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.ipAddress = ParseInput(data, asset.ipAddress, colIP, t.GetProperty("ipAddress"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.macAddress = ParseInput(data, asset.macAddress, colMac, t.GetProperty("macAddress"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.psuSerialNumber = ParseInput(data, asset.psuSerialNumber, colPSU, t.GetProperty("psuSerialNumber"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.hostingType = ParseInput(data, asset.hostingType, colHostingType, t.GetProperty("hostingType"), True)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.sellerWarrantyDate = ParseInput(data, asset.sellerWarrantyDate, colSellerWarrantyDate, t.GetProperty("sellerWarrantyDate"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.manufWarrantyDate = ParseInput(data, asset.manufWarrantyDate, colManufWarrantyDate, t.GetProperty("manufWarrantyDate"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.errorID = ParseInput(data, asset.errorID, colErrorID, t.GetProperty("errorID"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.stageID = ParseInput(data, asset.stageID, colStageID, t.GetProperty("stageID"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.unitCost = ParseInput(data, asset.unitCost, colunitCost, t.GetProperty("unitCost"), True)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.unitCostFinal = ParseInput(data, asset.unitCostFinal, colunitCostFinal, t.GetProperty("unitCostFinal"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.purchaseDate = ParseInput(data, asset.purchaseDate, colpurchaseDate, t.GetProperty("purchaseDate"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.purchasePO = ParseInput(data, asset.purchasePO, colpurchasePO, t.GetProperty("purchasePO"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.poID = ParseInput(data, asset.poID, colpoID, t.GetProperty("poID"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.soID = ParseInput(data, asset.soID, colsoID, t.GetProperty("soID"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.shipDate = ParseInput(data, asset.shipDate, colshipDate, t.GetProperty("shipDate"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.orderDate = ParseInput(data, asset.orderDate, colOrderDate, t.GetProperty("orderDate"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.deliveryDate = ParseInput(data, asset.deliveryDate, colDeliveryDate, t.GetProperty("deliveryDate"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.soIDqty = ParseInput(data, asset.soIDqty, colsoIDqty, t.GetProperty("soIDqty"), False)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try
                    Try
                        asset.managementID = ParseInput(data, asset.managementID, colManagementID, t.GetProperty("managementID"), True)
                    Catch ex As Exception
                        err = True
                        output.errors.Add(New DataItem() With {.ID = "critical", .Value = $"Serial: {asset.serialNumber} - {ex.Message}"})
                    End Try

                    If err = False Then
                        asset.id = row("assetID")
                        asset.status = eStatus.Updated

                        asset.lock.status = eStatus.Updated
                        asset.lock.systemLock = True
                    Else
                        output.skipped += 1
                    End If
                End If
            Next

            Dim saveRes = SaveNFTAsset(New SaveNFTAssetInput With {.assets = subjects.Where(Function(x) x.id > 0).ToList})
            If saveRes.errors.Count > 0 Then
                output.errors.AddRange(saveRes.errors)
            End If

            output.matchNotFound = subjects.Where(Function(x) x.id = 0).Select(Function(x) x.serialNumber).ToList
            output.matchFound = subjects.Where(Function(x) x.id > 0).Select(Function(x) x.serialNumber).ToList
            output.totalEntries = subjects.Count
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(output.errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Private Shared Function ParseInput(Source As List(Of String), OriginalValue As Object, index As Integer, prop As Reflection.PropertyInfo, required As Boolean) As Object
        Dim dataType As Type = prop.PropertyType
        If index <= 0 Then
            Return OriginalValue
        ElseIf Source(index).Trim = "" Then
            Return OriginalValue
        ElseIf Source(index).Trim.ToLower = "empty" OrElse Source(index).Trim.ToLower = "null" Then
            If required Then
                Throw New gsException($"{prop.Name} - Data cannot be blank")
            End If
            Select Case dataType.Name
                Case "String"
                    Return "null"
                Case "DateTime"
                    Return #1/1/2000#
                Case Else
                    Return 0
            End Select
        End If

        Try
            Select Case dataType.Name
                Case "String"
                    Return Source(index)
                Case "DateTime"
                    Return CDate(Source(index))
                Case Else
                    Return CDec(Source(index))
            End Select
        Catch ex As Exception
            Throw New gsException($"{prop.Name} - Data {Source(index)} cannot be converted to {dataType.Name}")
        End Try
    End Function
    Public Shared Function GetNFTAssetDetails(Request As HttpRequestMessage, req As GetNFTAssetDetailsInput) As HttpResponseMessage
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim DS = SessionBasket.LoadNFTs(0, 0, 0, req.includeStats, req.includeFiters, req.includeHistory, GetNFTAssetInput.eSearchType.Any, "", Nothing, GetNFTAssetInput.eLogicalOperator.None, Nothing, Nothing, Nothing, Nothing, (New Integer() {req.assetID}).ToList, Nothing, GetNFTAssetInput.eLock.None, AccountNFTAsset.eTaskState.None, 0)

        Dim nfts = DS.Tables("nft").Select().Select(Function(x) New AccountNFT(x, x.GetChildRows("customers").ToList, True, True)).ToList
        Dim assets = nfts.SelectMany(Function(x) x.assets).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(assets(0)), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function GetNFTAsset(Request As HttpRequestMessage, req As GetNFTAssetInput) As HttpResponseMessage
        Dim watcher As watcherData = Nothing
        If SessionBasket.CurrentVisitor.ActiveCustomer Is Nothing Then
            watcher = ValidWatcherLink(req.watcherInfo)
            If watcher Is Nothing OrElse watcher.nftID <> req.nftId Then
                Throw New gsException("Not allowed")
            End If
            req.clientID = watcher.clientID
            req.workerStats = False
        End If

        Dim customerID As Integer = req.clientID
        If customerID = 0 Then
            customerID = SessionBasket.Visitor.ActiveCustomer.ID
        End If
        'Threading.Thread.Sleep(3000)
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(GetNFtAsset(req, customerID, (watcher Is Nothing))), Encoding.UTF8, "application/json")

        Return res
    End Function
    Public Shared Function GetNFtAsset(req As GetNFTAssetInput, activeCustomerID As Integer, FullLoad As Boolean) As GetNFTAssetResult
        Dim DS As DataSet
        Dim basket As AccountNFTBasket = Nothing
        Dim output As New GetNFTAssetResult With {.searchID = If(req.searchID <> "", req.searchID, Guid.NewGuid.ToString)}

        If req.itemPerPage = 0 Then
            req.itemPerPage = 1000
        End If
        If req.pageNumber = 0 Then
            req.pageNumber = 1
        End If
        If req.tagIDs?.Count > 0 AndAlso req.logicalOperator = GetNFTAssetInput.eLogicalOperator.None Then
            req.logicalOperator = GetNFTAssetInput.eLogicalOperator.Or
        End If

        If req.searchID <> "" Then
            If req.refresh = False Then
                basket = SessionBasket.SessionData(req.searchID)
                If basket IsNot Nothing AndAlso basket.reqCode <> req.CompareCode Then
                    basket = Nothing
                End If
            End If
        End If
        If basket Is Nothing Then
            If req.mode = GetNFTAssetInput.eMode.Manager Then
                DS = SessionBasket.LoadNFTs(0, activeCustomerID, 0, req.includeStats, True, False, req.searchType, req.searchPhrase, req.tagIDs, req.logicalOperator, req.locations, req.brands, req.models, req.clients, req.assets, req.activeStatus, req.lockState, req.taskState, req.nftId)
            Else
                DS = SessionBasket.LoadNFTs(activeCustomerID, 0, 0, req.includeStats, True, False, req.searchType, req.searchPhrase, req.tagIDs, req.logicalOperator, req.locations, req.brands, req.models, req.clients, req.assets, req.activeStatus, req.lockState, req.taskState, req.nftId)
            End If

            basket = New AccountNFTBasket With {.reqCode = req.CompareCode,
                                                .DS = DS,
                                                .sortColumn = req.sortColumn}
            If req.noCache = False Then
                SessionBasket.SessionData(output.searchID) = basket
            End If
        Else
            DS = basket.DS
            If req.sortColumn <> basket.sortColumn Then
                req.pageNumber = 1
            End If
        End If

        Dim allNfts = DS.Tables("nft").Select().Select(Function(x) New AccountNFT(x, x.GetChildRows("customers").ToList, True, FullLoad)).ToList
        Dim assets = allNfts.SelectMany(Function(x) x.assets).ToList
        Dim nftIDs = assets.Select(Function(x) x.nftID).Distinct.ToList
        Dim nfts = allNfts.Where(Function(x) nftIDs.Contains(x.id)).ToList
        'Dim owners = nfts.SelectMany(Function(x) x.owners).Distinct(New NFTOwner.compareByName).ToList

        If req.workerStats Then
            Dim client = New MiningcoreClient.Client()
            For Each N In nfts
                Dim h As NFTHarvestData = N.harvestList.FirstOrDefault(Function(x) x.type = eNFTHarvestDataType.Miningcore)
                If h Is Nothing Then
                    Continue For
                End If

                Dim workers = SessionBasket.GetTeaPoolStats(N)

                workers.ForEach(Sub(w)
                                    Dim a = assets.FirstOrDefault(Function(x) x.nftID = N.id AndAlso String.Compare(x.internalName, w.Worker, True) = 0)
                                    If a Is Nothing Then
                                        Exit Sub
                                    End If

                                    a.SetRealtimeStats(w)
                                End Sub)
            Next
        End If

        If req.sortDecending = False Then
            output.assets = assets.OrderBy(Function(x) x.CompareValue(req.sortColumn)).Skip(req.itemPerPage * (req.pageNumber - 1)).Take(req.itemPerPage).ToList
        Else
            output.assets = assets.OrderByDescending(Function(x) x.CompareValue(req.sortColumn)).Skip(req.itemPerPage * (req.pageNumber - 1)).Take(req.itemPerPage).ToList
        End If


        output.nfts = nfts
        output.nfts.ForEach(Function(x)
                                x.assets.Clear()
                                Return Nothing
                            End Function)

        Dim dtFitlers = DS.Tables("filters")

        output.searchTags = New List(Of AccountNFTAssetTagCategory)

        Dim nftRows As DataRow()
        If req.mode = GetNFTAssetInput.eMode.Manager Then
            nftRows = SessionBasket.NFTLookup.Tables("nft").Select($"hostCustomerID={activeCustomerID}", "name")
        Else
            Dim ids = SessionBasket.NFTLookup.Tables("holder").Select($"customerCustomerID={activeCustomerID}").AsEnumerable.Select(Function(x) x("nftID").ToString).ToArray
            If ids IsNot Nothing AndAlso ids.Count > 0 Then
                nftRows = SessionBasket.NFTLookup.Tables("nft").Select($"id in ({Join(ids, ",")})", "name")
            Else
                nftRows = New DataRow() {}
            End If
        End If
        output.searchTags.Add(New AccountNFTAssetTagCategory With {.Name = "Packages", .MultiSelect = False,
                                              .Tags = nftRows.Select(Function(x) New AccountNFTAssetTag() With {.id = x("id").ToString,
                                                                                                                                   .tag = x("name").ToString,
                                                                                                                                   .tag2 = "",
                                                                                                                                   .parent = ""}).ToList})

        output.searchTags.Add(New AccountNFTAssetTagCategory With {.Name = "Brands", .MultiSelect = True,
                                              .Tags = dtFitlers.Select("type=1", "value asc").Select(Function(x) New AccountNFTAssetTag() With {.id = x("id").ToString,
                                                                                                                                   .tag = x("value").ToString,
                                                                                                                                   .tag2 = x("tag2").ToString,
                                                                                                                                   .parent = x("parent").ToString}).ToList})
        output.searchTags.Add(New AccountNFTAssetTagCategory With {.Name = "Models", .MultiSelect = True,
                                              .Tags = dtFitlers.Select("type=2", "value asc").Select(Function(x) New AccountNFTAssetTag() With {.id = x("id").ToString,
                                                                                                                                   .tag = x("value").ToString,
                                                                                                                                   .tag2 = x("tag2").ToString,
                                                                                                                                   .parent = x("parent").ToString}).ToList})
        output.searchTags.Add(New AccountNFTAssetTagCategory With {.Name = "Locations", .MultiSelect = True,
                                              .Tags = dtFitlers.Select("type=3", "value asc").Select(Function(x) New AccountNFTAssetTag() With {.id = x("id").ToString,
                                                                                                                                   .tag = x("value").ToString,
                                                                                                                                   .tag2 = x("tag2").ToString,
                                                                                                                                   .parent = x("parent").ToString}).ToList})
        If req.mode = GetNFTAssetInput.eMode.Manager Then
            output.searchTags.Add(New AccountNFTAssetTagCategory With {.Name = "Clients", .MultiSelect = True,
                                                .Tags = dtFitlers.Select("type=4", "value asc").Select(Function(x) New AccountNFTAssetTag() With {.id = x("id").ToString,
                                                                                                                                    .tag = x("value").ToString,
                                                                                                                                    .tag2 = x("tag2").ToString,
                                                                                                                                    .parent = x("parent").ToString}).ToList})
        End If

        output.totalItems = assets.Count
        output.totalPages = Math.Ceiling(CDec(output.totalItems) / CDec(req.itemPerPage))
        output.currentPage = req.pageNumber

        Return output
    End Function

    Public Shared Function GetNFTAssetTags(Request As HttpRequestMessage, req As getNFTAssetTagsInput) As HttpResponseMessage
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(SessionBasket.NFTTags(req.mode, Nothing, Nothing, Nothing, Nothing)), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveNFTAssetTag(Request As HttpRequestMessage, req As AccountNFTAssetTag) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As List(Of SqlParameter)
        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", req.id))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@tag", Common.ConvertString(req.tag)))
        'params.Add(New SqlParameter("@displayOrder", req.displayOrder))
        params.Add(New SqlParameter("@color", req.color))
        params.Add(New SqlParameter("@icon", req.icon))
        If req.dueDate > DateTime.MinValue Then params.Add(New SqlParameter("@dueDate", req.dueDate))

        DB.ExecuteDT(CN, "spSaveNFTTag", params.ToArray)

        SessionBasket.NFTTagsRaw(req.mode) = Nothing

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function SaveNFTAssetTagOrder(Request As HttpRequestMessage, req As SaveNFTAssetTagOrderInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim changed As Boolean = False
        Dim prevOrder As Integer = 0

        Dim list = SessionBasket.NFTTags(req.mode, Nothing, Nothing, Nothing, Nothing).Item(0).Tags
        For counter As Integer = 0 To req.IDs.Count - 1
            Dim T As AccountNFTAssetTag = list(counter)
            If T.id <> req.IDs(counter) Then
                Dim z As Integer = counter
                T = list.FirstOrDefault(Function(x) x.id = req.IDs(z))
                T.displayOrder = prevOrder + 1
                changed = True

                Dim params As List(Of SqlParameter)
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", T.id))
                params.Add(New SqlParameter("@displayOrder", T.displayOrder))
                DB.ExecuteDT(CN, "spSaveNFTTag", params.ToArray)
            End If
            prevOrder = T.displayOrder
        Next

        If changed Then
            SessionBasket.NFTTagsRaw(req.mode) = Nothing
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function ExportNFTAssets(Request As HttpRequestMessage, req As ExportNFTAssetsInput) As HttpResponseMessage
        If req.assetIDs.Count = 0 Then
            Throw New gsException("List of assets required")
        End If

        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim DS = SessionBasket.LoadNFTs(0, 0, 0, False, False, False, GetNFTAssetInput.eSearchType.Any, "", Nothing, GetNFTAssetInput.eLogicalOperator.None, Nothing, Nothing, Nothing, Nothing, req.assetIDs, Nothing, GetNFTAssetInput.eLock.None, AccountNFTAsset.eTaskState.None, 0)

        Dim DT As New DataTable
        DT.Columns.Add(New DataColumn("ID", GetType(Integer)))
        DT.Columns.Add(New DataColumn("Serial Number", GetType(String)))
        DT.Columns.Add(New DataColumn("Internal Name", GetType(String)))
        DT.Columns.Add(New DataColumn("IP Address", GetType(String)))
        DT.Columns.Add(New DataColumn("Address", GetType(String)))
        DT.Columns.Add(New DataColumn("MAC Address", GetType(String)))
        DT.Columns.Add(New DataColumn("PSU Serial Number", GetType(String)))
        DT.Columns.Add(New DataColumn("Description", GetType(String)))
        DT.Columns.Add(New DataColumn("Hosting Type", GetType(Integer)))
        DT.Columns.Add(New DataColumn("Seller Warranty Date", GetType(DateTime)))
        DT.Columns.Add(New DataColumn("Manufaturer Warranty Date", GetType(DateTime)))
        DT.Columns.Add(New DataColumn("Error ID", GetType(Integer)))
        DT.Columns.Add(New DataColumn("Stage ID", GetType(Integer)))
        DT.Columns.Add(New DataColumn("Unit Cost", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("Unit Cost Final", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("Purchase Date", GetType(DateTime)))
        DT.Columns.Add(New DataColumn("Ship Date", GetType(DateTime)))
        DT.Columns.Add(New DataColumn("Order Date", GetType(DateTime)))
        DT.Columns.Add(New DataColumn("Delivery Date", GetType(DateTime)))
        DT.Columns.Add(New DataColumn("Purchase PO", GetType(String)))
        DT.Columns.Add(New DataColumn("PO ID", GetType(String)))
        DT.Columns.Add(New DataColumn("SO ID", GetType(String)))
        DT.Columns.Add(New DataColumn("SO ID qty", GetType(String)))
        DT.Columns.Add(New DataColumn("managementID", GetType(String)))

        DT.Columns.Add(New DataColumn("Location", GetType(String)))
        DT.Columns.Add(New DataColumn("Brand", GetType(String)))
        DT.Columns.Add(New DataColumn("Name", GetType(String)))
        DT.Columns.Add(New DataColumn("Power", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("outputTH", GetType(String)))
        DT.Columns.Add(New DataColumn("algorithm", GetType(String)))
        DT.Columns.Add(New DataColumn("createDate", GetType(String)))

        For Each sourceR As DataRow In DS.Tables("details").Rows
            Dim R = DT.NewRow
            R("id") = sourceR("assetID")
            R("Serial Number") = sourceR("serialnumber").ToString
            R("Address") = sourceR("address").ToString
            R("Internal Name") = sourceR("internalName").ToString
            R("IP Address") = sourceR("ipAddress").ToString
            R("MAC Address") = sourceR("macAddress").ToString
            R("PSU Serial Number") = sourceR("psuSerialNumber").ToString
            If Common.ConvertInteger(sourceR("hostingType")) > 0 Then R("Hosting Type") = Common.ConvertInteger(sourceR("hostingType"))
            If Common.ConvertDate(sourceR("sellerWarrantyDate")) > #1/1/2000# Then R("Seller Warranty Date") = Common.ConvertDate(sourceR("sellerWarrantyDate"))
            If Common.ConvertDate(sourceR("manufWarrantyDate")) > #1/1/2000# Then R("Manufaturer Warranty Date") = Common.ConvertDate(sourceR("manufWarrantyDate"))
            If Common.ConvertInteger(sourceR("errorID")) > 0 Then R("Error ID") = Val(sourceR("errorID").ToString)
            If Common.ConvertInteger(sourceR("stageID")) > 0 Then R("Stage ID") = Val(sourceR("stageID").ToString)
            If Common.ConvertInteger(sourceR("unitCost")) > 0 Then R("Unit Cost") = Val(sourceR("unitCost").ToString)
            If Common.ConvertInteger(sourceR("unitCostFinal")) > 0 Then R("Unit Cost Final") = Val(sourceR("unitCostFinal").ToString)
            If Common.ConvertDate(sourceR("purchaseDate")) > #1/1/2000# Then R("Purchase Date") = Common.ConvertDate(sourceR("purchaseDate"))
            If Common.ConvertDate(sourceR("shipDate")) > #1/1/2000# Then R("Ship Date") = Common.ConvertDate(sourceR("shipDate"))
            If Common.ConvertDate(sourceR("orderDate")) > #1/1/2000# Then R("Order Date") = Common.ConvertDate(sourceR("orderDate"))
            If Common.ConvertDate(sourceR("deliveryDate")) > #1/1/2000# Then R("Delivery Date") = Common.ConvertDate(sourceR("deliveryDate"))
            R("Purchase PO") = sourceR("purchasePO").ToString
            R("PO ID") = sourceR("poID").ToString
            R("SO ID") = sourceR("soID").ToString
            R("SO ID qty") = sourceR("soIDqty").ToString
            R("managementID") = sourceR("managementID").ToString
            R("description") = sourceR("description").ToString

            R("Power") = sourceR("minerPower").ToString
            R("Brand") = sourceR("Brand").ToString
            R("name") = sourceR("name").ToString
            R("outputTH") = sourceR("outputTH").ToString
            R("Location") = sourceR.GetParentRow("details")("LocationName").ToString
            R("createDate") = sourceR("createDate").ToString
            R("algorithm") = sourceR("algorithm").ToString
            DT.Rows.Add(R)
        Next


        Dim breakdown As New List(Of DataRow())
        breakdown.Add(DT.Select.ToArray)
        Dim output As String = ""
        Select Case req.responseType
            Case RunReportInput.eResponseType.CSV
                output = restReports.BuildDelimited(breakdown, ",")
            Case RunReportInput.eResponseType.Pdf
                output = restReports.BuildPDF(breakdown, Nothing, Nothing, Nothing)
            Case RunReportInput.eResponseType.RawData
                output = restReports.ConvertDataset(breakdown, Nothing, Nothing, Nothing)
            Case RunReportInput.eResponseType.Tab
                output = restReports.BuildDelimited(breakdown, vbTab)
            Case RunReportInput.eResponseType.Excel
                output = restReports.BuildExcel(breakdown, Nothing, Nothing, Nothing, Nothing)
        End Select


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetCustomViews(Request As HttpRequestMessage, req As GetCustomViewsInput) As HttpResponseMessage
        Dim DT = SessionBasket.CustomViews

        Dim output As New GetCustomViewsResult
        output.views = DT.Select($"viewType={CInt(req.type)} and (customerID is null or customerID={req.customerID})").Select(Function(x) New CustomView(x)).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveCustomView(Request As HttpRequestMessage, req As CustomView) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim xmlData As String = ""
        Dim emptyNamespaces = New XmlSerializerNamespaces({XmlQualifiedName.Empty})
        Dim xmlserializer = New XmlSerializer(GetType(List(Of CustomViewDetail)))
        Using strignWriter = New IO.StringWriter
            Dim writerSettings = New XmlWriterSettings() With {.Indent = False, .OmitXmlDeclaration = True}
            Using writer = XmlWriter.Create(strignWriter, writerSettings)
                xmlserializer.Serialize(writer, req.data, emptyNamespaces)
                xmlData = strignWriter.ToString()
            End Using
        End Using

        Dim params As List(Of SqlParameter)
        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", req.id))
        params.Add(New SqlParameter("@name", req.name))
        params.Add(New SqlParameter("@userid", SessionBasket.CurrentVisitor.User.ID))
        If req.customerID > 0 Then params.Add(New SqlParameter("@customerID", req.customerID))
        params.Add(New SqlParameter("@viewType", req.viewType))
        params.Add(New SqlParameter("@viewData", xmlData))

        Dim DT = DB.ExecuteDT(CN, "spSaveCustomView", params.ToArray, True)

        SessionBasket.CustomViews = Nothing

        Dim output As New SaveCustomViewResult
        output.id = DT.Rows(0)("id")


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetTableColumns(Request As HttpRequestMessage, req As GetTableColumnsInput) As HttpResponseMessage
        Dim output As New List(Of TableColumn)

        output.Add(New TableColumn With {.displayName = "ID", .group = "", .bindName = "id", .format = "", .visible = False, .dataType = "number", .frozen = True, .allowEdit = False, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Name", .group = "", .bindName = "name", .format = "", .visible = True, .dataType = "string", .frozen = True, .allowEdit = False, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Output", .group = "Unit", .bindName = "OutputTH", .format = "~x~ ~hashratePresentation~", .visible = True, .dataType = "number", .allowEdit = False, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Address", .group = "Location", .bindName = "address", .format = "", .visible = True, .dataType = "string", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Description", .group = "Unit", .bindName = "description", .format = "", .visible = False, .dataType = "string", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Internal", .group = "Unit", .bindName = "internalName", .format = "", .visible = True, .dataType = "string", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Current", .group = "Location", .bindName = "currentHashrate", .format = "~x~ ~hashratePresentation~", .visible = True, .dataType = "number", .allowEdit = False, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Average", .group = "Location", .bindName = "avgHashrate", .format = "~x~ ~hashratePresentation~", .visible = True, .dataType = "number", .allowEdit = False, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Uptime", .group = "Location", .bindName = "upTime", .format = "", .visible = True, .dataType = "number", .allowEdit = False, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "PSU", .group = "Unit", .bindName = "psuSerialNumber", .format = "", .visible = True, .dataType = "number", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Power", .group = "Unit", .bindName = "power", .format = "", .visible = True, .dataType = "number", .allowEdit = False, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Serial", .group = "Unit", .bindName = "serialNumber", .format = "", .visible = True, .dataType = "string", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "IP", .group = "Location", .bindName = "ipAddress", .format = "", .visible = True, .dataType = "string", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Mac Address", .group = "Unit", .bindName = "macAddress", .format = "", .visible = True, .dataType = "string", .allowEdit = True, .allowSort = False})
        output.Add(New TableColumn With {.displayName = "Added", .group = "Unit", .bindName = "createDate", .format = "date", .visible = True, .dataType = "datetime", .allowEdit = False, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Location", .group = "Location", .bindName = "locationName", .format = "", .visible = True, .dataType = "string", .allowEdit = False, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Client", .group = "Organization", .bindName = "clientName", .format = "", .visible = True, .dataType = "string", .allowEdit = False, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Status", .group = "", .bindName = "activeStatus", .format = "~icon~", .visible = True, .dataType = "number", .allowEdit = False, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Cost", .group = "Organization", .bindName = "unitCost", .format = "currency", .visible = False, .dataType = "number", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Final Cost", .group = "Organization", .bindName = "unitCostFinal", .format = "currency", .visible = False, .dataType = "number", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Purchased", .group = "Organization", .bindName = "purchaseDate", .format = "date", .visible = False, .dataType = "", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Purchase PO", .group = "Organization", .bindName = "purchasePO", .format = "", .visible = False, .dataType = "string", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "PO id", .group = "Organization", .bindName = "poID", .format = "", .visible = False, .dataType = "string", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "SO id", .group = "Organization", .bindName = "soID", .format = "", .visible = False, .dataType = "string", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Shipped", .group = "Organization", .bindName = "shipDate", .format = "date", .visible = False, .dataType = "", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Ordered", .group = "Organization", .bindName = "orderDate", .format = "date", .visible = False, .dataType = "", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Delivered", .group = "Organization", .bindName = "deliveryDate", .format = "date", .visible = False, .dataType = "", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "SO id qty", .group = "Organization", .bindName = "soIDqty", .format = "", .visible = False, .dataType = "string", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Seller Warranty", .group = "Warranty", .bindName = "sellerWarrantyDate", .format = "date", .visible = False, .dataType = "", .allowEdit = True, .allowSort = True})
        output.Add(New TableColumn With {.displayName = "Manufaturer Warranty", .group = "Warranty", .bindName = "manufWarrantyDate", .format = "date", .visible = False, .dataType = "", .allowEdit = True, .allowSort = True})

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function AvailableNftView(Request As HttpRequestMessage, req As AvailableNftViewInput) As HttpResponseMessage
        Dim DT = SessionBasket.GetNftAvailView
        Dim output As New AvailableNftViewResult

        If req.customerID = 0 Then req.customerID = SessionBasket.CurrentVisitor.ActiveCustomer.ID

        Dim r = DT.Select($"id={req.customerID }").FirstOrDefault
        If r IsNot Nothing Then
            output.managerView = (r("manager").ToString = "1")
            output.ownerView = (r("owner").ToString = "1")
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Private Shared Function ValidWatcherLink(info As watcherData) As watcherData
        If info Is Nothing OrElse String.IsNullOrEmpty(info.userID) Then
            Return Nothing
        End If

        Dim nftID As Integer = Val(String.Concat(info.userID.Where(Function(x) Char.IsDigit(x))))
        Dim R As DataRow = SessionBasket.NFTLookup.Tables("nft").Select($"id={nftID}").FirstOrDefault
        If R Is Nothing Then
            Return Nothing
        End If

        Dim harvestList As List(Of NFTHarvestData)
        Dim serializer As New XmlSerializer(GetType(List(Of NFTHarvestData)))
        Using temp = New IO.StringReader(R("harvestData").ToString)
            harvestList = CType(serializer.Deserialize(temp), List(Of NFTHarvestData))
        End Using

        Dim teaPool = harvestList.Where(Function(x) x.type = eNFTHarvestDataType.Miningcore).FirstOrDefault
        If teaPool Is Nothing Then
            Return Nothing
        End If

        If teaPool.accessKey <> info.viewKey Then
            Return Nothing
        End If

        info.nftID = nftID
        info.managerID = R("hostCustomerID")
        info.clientID = R.GetChildRows("holder").Where(Function(x) x("nftID") = nftID).Select(Function(x) CInt(x("customerCustomerID").ToString)).First

        Return info
    End Function
    Public Shared Function PoolPackages(Request As HttpRequestMessage, req As PoolPackagesInput) As HttpResponseMessage
        Dim watcher As watcherData = Nothing
        If SessionBasket.CurrentVisitor.ActiveCustomer Is Nothing Then
            watcher = ValidWatcherLink(req.watcherInfo)
            If watcher Is Nothing Then
                Throw New gsException("Not allowed")
            End If
        End If

        Dim output As New PoolPackagesResult

        Dim DS As DataSet
        If watcher Is Nothing Then
            DS = SessionBasket.PoolPackages(SessionBasket.CurrentVisitor.ActiveCustomer.ID, req.clientID)
            output.packages = DS.Tables("nft").Select.Select(Function(x) New PoolPackagesResult.package(x, True)).ToList
        Else
            DS = SessionBasket.PoolPackages(watcher.clientID, watcher.clientID)
            output.packages = DS.Tables("nft").Select($"id={watcher.nftID}").Select(Function(x) New PoolPackagesResult.package(x, False)).ToList
            output.watcher = True
        End If

        If output.packages.Count > 2 Then
            If req.fromDt = DateTime.MinValue Then req.fromDt = Today.AddMonths(-3)
            If req.toDt = DateTime.MinValue Then req.toDt = Today

            If req.toDt.Subtract(req.fromDt).TotalDays > 365 Then
                req.fromDt = req.toDt.AddMonths(-12)
            End If

            DS = SessionBasket.GetPoolPayouts(0, req.fromDt, req.toDt, SessionBasket.CurrentVisitor.ActiveCustomer.ID)
            If DS.Tables("dashCoin").Rows.Count > 0 Then
                Dim DT = SessionBasket.GetBlockchainStats("", req.fromDt, req.toDt)
                output.dashboard = New PoolPackagesResult.overview(DS, DT)
            End If
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function PoolPayout(req As PoolPayoutInput) As PoolPayoutResult
        Dim output As New PoolPayoutResult

        If req.fromDt = DateTime.MinValue Then req.fromDt = Today.AddMonths(-3)
        If req.toDt = DateTime.MinValue Then req.toDt = Today

        Dim customerID As Integer = 0
        If req.nftID = 0 AndAlso SessionBasket.CurrentVisitor.ActiveCustomer IsNot Nothing Then
            customerID = SessionBasket.CurrentVisitor.ActiveCustomer.ID
        End If
        Dim DS = SessionBasket.GetPoolPayouts(req.nftID, req.fromDt, req.toDt, customerID)
        Dim where As String = ""
        If req.coinCode <> "" Then
            where = $"coinCode='{req.coinCode}'"
        End If
        output.payouts = DS.Tables("payout").Select(where).Select(Function(x) New PoolPayoutResult.poolPayout(x)).ToList

        If req.coinCode <> "" Then
            output.candles = DS.Tables("chart").Select(where).Select(Function(x) New PoolPayoutResult.candle(x)).ToList
        Else
            Dim candles = DS.Tables("chart").Select(where).Select(Function(x) New PoolPayoutResult.candle(x)).ToList
            Dim list As New List(Of PoolPayoutResult.candle)
            For Each grp In candles.GroupBy(Function(x) x.label)
                Dim c = grp.First
                c.fiatPerU = grp.Sum(Function(x) x.fiatPerU)
                c.costPerU = grp.First.costPerU
                c.netPerU = c.fiatPerU - c.costPerU

                c.totalFiatGross = grp.Sum(Function(x) x.totalFiatGross)
                c.totalFiatCost = grp.First.totalFiatCost
                c.totalFiatNET = c.totalFiatGross - c.totalFiatCost

                c.coinPerU = 0
                c.coinCode = ""
                list.Add(c)
            Next
            output.candles = list
        End If

        If output.candles.Count > 0 Then
            Dim avgHash = output.candles.Average(Function(x) x.avghashrate)
            Dim hashratePresentation = ""
            Dim multiplier As Decimal
            If avgHash > 0 Then
                If avgHash < 1000 Then
                    'present as Gigahash
                    multiplier = 1
                    output.unit = "G"
                ElseIf avgHash < 1000000 Then
                    'present as Terahash
                    multiplier = 0.001D
                    output.unit = "T"
                Else
                    'present as Petahash
                    multiplier = 0.000001D
                    output.unit = "P"
                End If

                output.candles.ForEach(Sub(x)
                                           x.avghashrate *= multiplier
                                           x.fiatPerU /= multiplier
                                           x.costPerU /= multiplier
                                           x.netPerU /= multiplier
                                           x.coinPerU /= multiplier
                                       End Sub)
            End If
        End If


        Return output
    End Function
    Public Shared Function PoolPayout(Request As HttpRequestMessage, req As PoolPayoutInput) As HttpResponseMessage
        Dim watcher As watcherData = Nothing
        If SessionBasket.CurrentVisitor.ActiveCustomer Is Nothing Then
            watcher = ValidWatcherLink(req.watcherInfo)
            If watcher Is Nothing OrElse watcher.nftID <> req.nftID Then
                Throw New gsException("Not allowed")
            End If
        End If

        Dim output = PoolPayout(req)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function ExportPoolPayoutChart(Request As HttpRequestMessage, req As PoolPayoutInput) As HttpResponseMessage
        Dim payout = PoolPayout(req)

        Dim DT As New DataTable
        DT.Columns.Add(New DataColumn("Label", GetType(String)))
        DT.Columns.Add(New DataColumn("Coin", GetType(String)))
        DT.Columns.Add(New DataColumn("CoinPerUnit", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("FiatPerUnit", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("CostPerUnit", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("AvgHashrate", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("kW used", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("NetPerUnit", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("TotalFiatGross", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("TotalFiatCost", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("TotalFiatNet", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("Unit", GetType(String)))

        For Each C In payout.candles
            Dim R = DT.NewRow
            R("Label") = C.label
            R("Coin") = C.coinCode
            R("CoinPerUnit") = C.coinPerU
            R("FiatPerUnit") = C.fiatPerU
            R("CostPerUnit") = C.costPerU
            R("AvgHashrate") = C.avghashrate
            R("kW used") = C.kwUsed
            R("NetPerUnit") = C.netPerU
            R("TotalFiatGross") = C.totalFiatGross
            R("TotalFiatCost") = C.totalFiatCost
            R("TotalFiatNet") = C.totalFiatNET
            R("unit") = payout.unit

            DT.Rows.Add(R)
        Next

        Dim breakdown As New List(Of DataRow())
        breakdown.Add(DT.Select.ToArray)
        Dim output As String = ""
        Select Case req.responseType
            Case RunReportInput.eResponseType.CSV
                output = restReports.BuildDelimited(breakdown, ",")
            Case RunReportInput.eResponseType.Pdf
                output = restReports.BuildPDF(breakdown, Nothing, Nothing, Nothing)
            Case RunReportInput.eResponseType.RawData
                output = restReports.ConvertDataset(breakdown, Nothing, Nothing, Nothing)
            Case RunReportInput.eResponseType.Tab
                output = restReports.BuildDelimited(breakdown, vbTab)
            Case RunReportInput.eResponseType.Excel
                output = restReports.BuildExcel(breakdown, Nothing, Nothing, Nothing, Nothing)
        End Select

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function ExportPoolPayout(Request As HttpRequestMessage, req As ExportPoolPackageInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim dtSource = DB.ExecuteDT(CN, "spGetPoolDepoits", New SqlParameter() {New SqlParameter("@nftID", req.nftID), New SqlParameter("@fromdt", req.fromDt), New SqlParameter("@todt", req.toDt), New SqlParameter("@includeDeposit", 1)})

        Dim DT As New DataTable
        DT.Columns.Add(New DataColumn("payout_id", GetType(Integer)))
        DT.Columns.Add(New DataColumn("pool_name", GetType(String)))
        DT.Columns.Add(New DataColumn("Create Date", GetType(DateTime)))
        DT.Columns.Add(New DataColumn("payout_datetime", GetType(DateTime)))
        DT.Columns.Add(New DataColumn("coin_symbol", GetType(String)))
        DT.Columns.Add(New DataColumn("net_doge_delivered_qty", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("pool_net_usd_value_supplemental", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("from_wallet", GetType(String)))
        DT.Columns.Add(New DataColumn("receiving_wallet", GetType(String)))
        DT.Columns.Add(New DataColumn("transaction_hash", GetType(String)))
        DT.Columns.Add(New DataColumn("confirmations_count", GetType(Integer)))

        For Each sourceR As DataRow In dtSource.Rows
            Dim R = DT.NewRow
            R("payout_id") = sourceR("id")
            R("pool_name") = [Enum].GetName(GetType(Models.eNftContractType), Common.ConvertInteger((sourceR("poolTypeID"))))
            R("Create Date") = Common.ConvertDate(sourceR("createDate"))
            R("payout_datetime") = Common.ConvertDate(sourceR("transactionDate"))
            R("coin_symbol") = sourceR("coinCode").ToString
            R("net_doge_delivered_qty") = Common.ConvertDecimal(sourceR("coinAmount"))
            R("pool_net_usd_value_supplemental") = Common.ConvertDecimal(sourceR("fiatAmount"))
            R("from_wallet") = sourceR("fromAddress").ToString
            R("receiving_wallet") = sourceR("toAddress")
            R("transaction_hash") = sourceR("txID").ToString
            R("confirmations_count") = Common.ConvertInteger(sourceR("confirmations"))

            DT.Rows.Add(R)
        Next


        Dim breakdown As New List(Of DataRow())
        breakdown.Add(DT.Select.ToArray)
        Dim output As String = ""
        Select Case req.responseType
            Case RunReportInput.eResponseType.CSV
                output = restReports.BuildDelimited(breakdown, ",")
            Case RunReportInput.eResponseType.Pdf
                output = restReports.BuildPDF(breakdown, Nothing, Nothing, Nothing)
            Case RunReportInput.eResponseType.RawData
                output = restReports.ConvertDataset(breakdown, Nothing, Nothing, Nothing)
            Case RunReportInput.eResponseType.Tab
                output = restReports.BuildDelimited(breakdown, vbTab)
            Case RunReportInput.eResponseType.Excel
                output = restReports.BuildExcel(breakdown, Nothing, Nothing, Nothing, Nothing)
        End Select

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function PoolEarnings(Request As HttpRequestMessage, req As PoolEarningsInput) As HttpResponseMessage
        Dim watcher As watcherData = Nothing
        If SessionBasket.CurrentVisitor.ActiveCustomer Is Nothing Then
            watcher = ValidWatcherLink(req.watcherInfo)
            If watcher Is Nothing OrElse watcher.nftID <> req.nftID Then
                Throw New gsException("Not allowed")
            End If
        End If

        Dim output As New PoolEarningsResult

        If req.fromDt = DateTime.MinValue Then req.fromDt = Today.AddMonths(-3)
        If req.toDt = DateTime.MinValue Then req.toDt = Today

        Dim DT = SessionBasket.GetPoolEarnings(req.nftID, req.fromDt, req.toDt)
        Dim where As String = ""
        If req.coinCode <> "" Then
            where = $"coinCode='{req.coinCode}'"
        End If
        output.earnings = DT.Select(where).Select(Function(x) New PoolEarningsResult.earning(x)).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function ExportPoolEarnings(Request As HttpRequestMessage, req As ExportPoolPackageInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim dtSource = DB.ExecuteDT(CN, "spGetPoolEarnings", New SqlParameter() {New SqlParameter("@nftID", req.nftID), New SqlParameter("@fromdt", req.fromDt), New SqlParameter("@todt", req.toDt)})

        Dim DT As New DataTable
        DT.Columns.Add(New DataColumn("ID", GetType(Integer)))
        DT.Columns.Add(New DataColumn("Pool Type", GetType(String)))
        DT.Columns.Add(New DataColumn("Date", GetType(DateTime)))
        DT.Columns.Add(New DataColumn("Coin", GetType(String)))
        DT.Columns.Add(New DataColumn("Amount", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("txID", GetType(String)))
        DT.Columns.Add(New DataColumn("Fiat Value", GetType(Decimal)))

        For Each sourceR As DataRow In dtSource.Rows
            Dim R = DT.NewRow
            R("id") = sourceR("id")
            R("Pool Type") = [Enum].GetName(GetType(Models.eNftContractType), Common.ConvertInteger((sourceR("poolTypeID"))))
            R("Date") = sourceR("createdate")
            R("Coin") = sourceR("coinCode")
            R("Amount") = sourceR("coinAmount")
            R("txID") = sourceR("blockTxId").ToString
            R("Fiat Value") = Common.ConvertDecimal(sourceR("coinRate")) * sourceR("coinAmount")

            DT.Rows.Add(R)
        Next

        Dim breakdown As New List(Of DataRow())
        breakdown.Add(DT.Select.ToArray)
        Dim output As String = ""
        Select Case req.responseType
            Case RunReportInput.eResponseType.CSV
                output = restReports.BuildDelimited(breakdown, ",")
            Case RunReportInput.eResponseType.Pdf
                output = restReports.BuildPDF(breakdown, Nothing, Nothing, Nothing)
            Case RunReportInput.eResponseType.RawData
                output = restReports.ConvertDataset(breakdown, Nothing, Nothing, Nothing)
            Case RunReportInput.eResponseType.Tab
                output = restReports.BuildDelimited(breakdown, vbTab)
            Case RunReportInput.eResponseType.Excel
                output = restReports.BuildExcel(breakdown, Nothing, Nothing, Nothing, Nothing)
        End Select

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Friend Shared Function BlockchainStats(req As BlockchainStatsInput) As BlockchainStatsResult
        Dim output As New BlockchainStatsResult

        If req.fromDt = DateTime.MinValue Then req.fromDt = Today.AddMonths(-3)
        If req.toDt = DateTime.MinValue Then req.toDt = Today

        Dim DT = SessionBasket.GetBlockchainStats("", req.fromDt, req.toDt)
        Dim rows As List(Of DataRow)
        If req.coinCodes?.Count > 0 Then
            rows = DT.Select($"code in ('{Join(req.coinCodes.ToArray, "','")}')").ToList
        Else
            rows = DT.Select.ToList
        End If

        output.candles = rows.Select(Function(x)
                                         Return New BlockchainStatsResult.candle With {.coinCode = x("code").ToString,
                                                                                        .label = x("label").ToString,
                                                                                        .difficulty = Common.ConvertDecimal(x("diff")),
                                                                                        .profit = Common.ConvertDecimal(x("profit")),
                                                                                        .rate = Common.ConvertDecimal(x("rate")),
                                                                                        .dm = x("diffMeasure").ToString,
                                                                                        .pm = x("profitMeasure").ToString}
                                     End Function).ToList
        'If rows.Count > 0 Then
        '    output.profitMeasure = rows(0)("profitMeasure").ToString
        '    output.difficultyMeassure = rows(0)("diffMeasure").ToString
        'End If

        Return output
    End Function
    Public Shared Function BlockchainStats(Request As HttpRequestMessage, req As BlockchainStatsInput) As HttpResponseMessage
        Dim output = BlockchainStats(req)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function ExportBlockchainStats(Request As HttpRequestMessage, req As BlockchainStatsInput) As HttpResponseMessage
        Dim stats = BlockchainStats(req)

        Dim DT As New DataTable
        DT.Columns.Add(New DataColumn("coinCode", GetType(String)))
        DT.Columns.Add(New DataColumn("Label", GetType(String)))
        DT.Columns.Add(New DataColumn("Difficulty", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("Daily Profit", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("Coin Price", GetType(Decimal)))

        For Each c In stats.candles
            Dim R = DT.NewRow

            R("coinCode") = c.coinCode
            R("Label") = c.label
            R("Difficulty") = c.difficulty
            R("Daily Profit") = c.profit
            R("Coin Price") = c.rate

            DT.Rows.Add(R)
        Next

        Dim breakdown As New List(Of DataRow())
        breakdown.Add(DT.Select.ToArray)
        Dim output As String = ""
        Select Case req.responseType
            Case RunReportInput.eResponseType.CSV
                output = restReports.BuildDelimited(breakdown, ",")
            Case RunReportInput.eResponseType.Pdf
                output = restReports.BuildPDF(breakdown, Nothing, Nothing, Nothing)
            Case RunReportInput.eResponseType.RawData
                output = restReports.ConvertDataset(breakdown, Nothing, Nothing, Nothing)
            Case RunReportInput.eResponseType.Tab
                output = restReports.BuildDelimited(breakdown, vbTab)
            Case RunReportInput.eResponseType.Excel
                output = restReports.BuildExcel(breakdown, Nothing, Nothing, Nothing, Nothing)
        End Select

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function ExportPoolPackage(Request As HttpRequestMessage, req As ExportPoolPackageInput) As HttpResponseMessage
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim DS = SessionBasket.LoadNFTs(0, 0, 0, False, False, False, GetNFTAssetInput.eSearchType.Any, "", Nothing, GetNFTAssetInput.eLogicalOperator.None, Nothing, Nothing, Nothing, Nothing, Nothing, Nothing, GetNFTAssetInput.eLock.None, AccountNFTAsset.eTaskState.None, req.nftID)

        Dim DT As New DataTable
        DT.Columns.Add(New DataColumn("ID", GetType(Integer)))
        DT.Columns.Add(New DataColumn("Serial Number", GetType(String)))
        DT.Columns.Add(New DataColumn("Internal Name", GetType(String)))
        DT.Columns.Add(New DataColumn("IP Address", GetType(String)))
        DT.Columns.Add(New DataColumn("Address", GetType(String)))
        DT.Columns.Add(New DataColumn("Current Hashrate", GetType(Long)))
        DT.Columns.Add(New DataColumn("Avg Hashrate", GetType(Long)))
        DT.Columns.Add(New DataColumn("Uptime", GetType(Integer)))
        DT.Columns.Add(New DataColumn("Reject Rate", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("Last Share", GetType(DateTime)))
        DT.Columns.Add(New DataColumn("Reconnects", GetType(Integer)))

        DT.Columns.Add(New DataColumn("Location", GetType(String)))
        DT.Columns.Add(New DataColumn("Brand", GetType(String)))
        DT.Columns.Add(New DataColumn("Name", GetType(String)))
        DT.Columns.Add(New DataColumn("Power", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("outputTH", GetType(String)))
        DT.Columns.Add(New DataColumn("algorithm", GetType(String)))
        DT.Columns.Add(New DataColumn("createDate", GetType(String)))

        For Each sourceR As DataRow In DS.Tables("details").Rows
            Dim R = DT.NewRow
            R("id") = sourceR("assetID")
            R("Serial Number") = sourceR("serialnumber").ToString
            R("Address") = sourceR("address").ToString
            R("Internal Name") = sourceR("internalName").ToString
            R("IP Address") = sourceR("ipAddress").ToString
            R("Current Hashrate") = Common.ConvertNumeric(sourceR("currentHashrate"))
            R("Avg Hashrate") = Common.ConvertNumeric(sourceR("avgHashrate"))
            R("Uptime") = Common.ConvertInteger(sourceR("Uptimeminutes"))
            R("Reject Rate") = Common.ConvertDecimal(sourceR("rejectRate"))
            R("Last Share") = Common.ConvertDate(sourceR("lastShare"))
            R("Reconnects") = Common.ConvertInteger(sourceR("reconnects"))

            R("Power") = sourceR("minerPower").ToString
            R("Brand") = sourceR("Brand").ToString
            R("name") = sourceR("name").ToString
            R("outputTH") = sourceR("outputTH").ToString
            R("Location") = sourceR.GetParentRow("details")("LocationName").ToString
            R("createDate") = sourceR("createDate").ToString
            R("algorithm") = sourceR("algorithm").ToString
            DT.Rows.Add(R)
        Next


        Dim breakdown As New List(Of DataRow())
        breakdown.Add(DT.Select.ToArray)
        Dim output As String = ""
        Select Case req.responseType
            Case RunReportInput.eResponseType.CSV
                output = restReports.BuildDelimited(breakdown, ",")
            Case RunReportInput.eResponseType.Pdf
                output = restReports.BuildPDF(breakdown, Nothing, Nothing, Nothing)
            Case RunReportInput.eResponseType.RawData
                output = restReports.ConvertDataset(breakdown, Nothing, Nothing, Nothing)
            Case RunReportInput.eResponseType.Tab
                output = restReports.BuildDelimited(breakdown, vbTab)
            Case RunReportInput.eResponseType.Excel
                output = restReports.BuildExcel(breakdown, Nothing, Nothing, Nothing, Nothing)
        End Select


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function NftInvoiceFilters(Request As HttpRequestMessage, req As NftInvoiceFiltersInput) As HttpResponseMessage
        Dim output As New InvoiceFiltersResult
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim DT = SessionBasket.NftInvoiceFilters(ActiveCustomer.ID, req.refresh)


        output.filters.Add(New AccountNFTAssetTagCategory With {.Name = "Client", .MultiSelect = False, .Required = False,
                                              .Tags = DT.Select("type=2", "value asc").Select(Function(x) New AccountNFTAssetTag() With {.id = x("id").ToString,
                                                                                                                                   .tag = x("value").ToString,
                                                                                                                                   .tag2 = x("tag2").ToString,
                                                                                                                                   .parent = x("parent").ToString}).ToList})

        output.filters.Add(New AccountNFTAssetTagCategory With {.Name = "Facility", .MultiSelect = False, .Required = False,
                                              .Tags = DT.Select("type=1", "value asc").Select(Function(x) New AccountNFTAssetTag() With {.id = x("id").ToString,
                                                                                                                                   .tag = x("value").ToString,
                                                                                                                                   .tag2 = x("tag2").ToString,
                                                                                                                                   .parent = x("parent").ToString}).ToList})
        output.filters.Add(New AccountNFTAssetTagCategory With {.Name = "Package", .MultiSelect = False, .Required = False,
                                              .Tags = DT.Select("type=3", "value asc").Select(Function(x) New AccountNFTAssetTag() With {.id = x("id").ToString,
                                                                                                                                   .tag = x("value").ToString,
                                                                                                                                   .tag2 = x("tag2").ToString,
                                                                                                                                   .parent = x("parent").ToString}).ToList})

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function NftInvoices(Request As HttpRequestMessage, req As NftInvoicesInput) As HttpResponseMessage
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim output As New NftInvoicesResult

        Dim params As List(Of SqlParameter)
        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@managerID", ActiveCustomer.ID))
        params.Add(New SqlParameter("@typeID", req.typeID))
        If req.locationID > 0 Then params.Add(New SqlParameter("@locationID", req.locationID))
        If req.clientID > 0 Then params.Add(New SqlParameter("@clientID", req.clientID))
        If req.nftID > 0 Then params.Add(New SqlParameter("@nftID", req.nftID))
        If req.fromDt > #1/1/2020# Then params.Add(New SqlParameter("@fromDt", req.fromDt))
        If req.toDt > #1/1/2020# Then params.Add(New SqlParameter("@toDt", req.toDt))
        If req.processed = eChoice.Yes Then
            params.Add(New SqlParameter("@processed", 1))
        ElseIf req.processed = eChoice.No Then
            params.Add(New SqlParameter("@processed", 0))

            If req.approved = eChoice.Yes Then
                params.Add(New SqlParameter("@approved", 1))
            ElseIf req.approved = eChoice.No Then
                params.Add(New SqlParameter("@approved", 0))
            End If
        End If

        Dim DS = DB.ExecuteDS(CN, "spGetCustomerNftInvoice", params.ToArray, True)
        DS.Tables(0).TableName = "Invoice"
        DS.Tables(1).TableName = "Item"
        DS.Relations.Add(New DataRelation("Items", DS.Tables("Invoice").Columns("id"), DS.Tables("Item").Columns("nftInvoiceID")))

        output.invoices = DS.Tables("Invoice").Select.Select(Function(x) New NftInvoice(x)).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetNftInvoiceRules(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As New NftInvoiceRulesResult
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim Dt = SessionBasket.GetNftInvoiceRules(ActiveCustomer.ID)

        output.rules = Dt.Select.Select(Function(x) New NftInvoiceRule(x)).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveNftInvoiceRules(Request As HttpRequestMessage, req As SaveNftInvoiceRuleInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer

        For Each R In req.rules

            Dim params As List(Of SqlParameter)
            params = New List(Of SqlParameter)
            If R.status = eStatus.NewAdded Then
                params.Add(New SqlParameter("@id", -1))
            Else
                params.Add(New SqlParameter("@id", R.id))
            End If
            If R.status = eStatus.Deleted Then
                params.Add(New SqlParameter("@customerID", 0))
            Else
                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            End If
            params.Add(New SqlParameter("@typeID", R.typeID))
            If R.locationID > 0 Then params.Add(New SqlParameter("@locationID", R.locationID))
            params.Add(New SqlParameter("@sourceAccountID", R.sourceAccountID))
            params.Add(New SqlParameter("@destinationAccountID", R.destinationAccountID))


            Dim DT = DB.ExecuteDT(CN, "spSaveCustomerNftInvoiceRule", params.ToArray, True)
            R.id = DT.Rows(0)("id")
        Next
        SessionBasket.GetNftInvoiceRules(ActiveCustomer.ID) = Nothing

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(req), Encoding.UTF8, "application/json")
        Return res
    End Function


    Public Shared Function GetPoolPayoutOrigin(Request As HttpRequestMessage, req As GetPoolPayoutOriginInput) As HttpResponseMessage
        Dim DS = SessionBasket.PoolPackages(SessionBasket.CurrentVisitor.ActiveCustomer.ID, 0)
        Dim package = DS.Tables("nft").Select($"id={req.nftID}").Select(Function(x) New PoolPackagesResult.package(x, True))(0)

        Dim minincoreClient As New MiningcoreClient.Client()
        Dim output As MiningcoreClient.GetEarnDiagramByPayoutResponse
        Try
            Dim accessKey = package.harvestList.FirstOrDefault(Function(x) x.type = Models.eNftContractType.TeaPool).accessKey
            output = System.Threading.Tasks.Task.Run(Async Function() Await minincoreClient.GetEarnDiagramByPayoutAsync(accessKey, req.txID).ConfigureAwait(False)).GetAwaiter.GetResult
        Catch ex As Net.WebException
            Dim sr As New IO.StreamReader(ex.Response.GetResponseStream())
            Throw New Exception(sr.ReadToEnd)
        End Try

        If output.MinerPayouts?.Any() = True Then
            Dim payoutDt = output.MinerPayouts.First.Created.UtcDateTime.ToLocalTime
            Dim coinCode = output.MinerPayouts.First.Coin

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@coinCode", coinCode))
            params.Add(New SqlParameter("@dt", payoutDt))

            Dim DT = DB.ExecuteDT(CN, "spGetCoinRateHistory", params.ToArray)
            Dim rate = DT.Rows(0)("rate")

            output.MinerPayouts.ForEach(Sub(x)
                                            x.AmountFiat = x.Amount * rate
                                        End Sub)
            output.EarningInfos.ForEach(Sub(x)
                                            x.AmountFiat = x.Amount * rate
                                        End Sub)
            output.PayoutInfo.AmountFiat *= rate
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetPoolStats(Request As HttpRequestMessage) As HttpResponseMessage
        Dim minincoreClient As New MiningcoreClient.Client()
        Dim poolRes As GetPoolEarningsResponse
        Try
            Dim poolreq = New GetPoolEarningsRequest With {
                .ApiKey = "AK_ff96a7e7-7be0-4ff7-9015-c487c1450e00",
                .PageSize = 1000,
                .PeriodStart = Today.AddMonths(-1),
                .PeriodEnd = Today
                }
            poolRes = System.Threading.Tasks.Task.Run(Async Function() Await minincoreClient.PoolEarningsAsync(poolreq).ConfigureAwait(False)).GetAwaiter.GetResult
        Catch ex As Net.WebException
            Dim sr As New IO.StreamReader(ex.Response.GetResponseStream())
            Throw New Exception(sr.ReadToEnd)
        End Try

        Dim DT As New DataTable
        DT.Columns.Add(New DataColumn("pool_credit_timestamp", GetType(DateTime)))
        DT.Columns.Add(New DataColumn("pool_payment_method", GetType(String)))
        DT.Columns.Add(New DataColumn("gross_doge_mined_qty", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("pool_fee_doge_qty", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("pool_fee_rate_pct", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("credit_id", GetType(String)))
        DT.Columns.Add(New DataColumn("price_usd_at_credit", GetType(Decimal)))
        DT.Columns.Add(New DataColumn("price_source", GetType(String)))
        DT.Columns.Add(New DataColumn("price_capture_timestamp", GetType(DateTime)))





        Dim breakdown As New List(Of DataRow())
        breakdown.Add(DT.Select.ToArray)
        Dim output As String = ""
        output = restReports.BuildDelimited(breakdown, ",")

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
End Class
