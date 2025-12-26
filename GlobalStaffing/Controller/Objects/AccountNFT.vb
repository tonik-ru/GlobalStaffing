Imports System.Xml.Serialization

Public Class AccountNFT
    Public Property assets As List(Of AccountNFTAsset)
    Public Property assetsCount As Integer
    Public Property name As String
    Public Property nftType As Models.eNftContractType
    Public Property owners As List(Of NFTOwner)
    Public Property id As Integer
    Public Property location As AccountNFTLocation.AccountNFTLocationView1
    Public Property attachments As List(Of AccountNFTAttachment)

    Public Property poolURLs As List(Of DataItem)
    Public Property poolMinWithdrawAmount As Decimal
    Public Property pendingBalances As List(Of NFTBalance)
    'Public Property coinCode As String
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public harvestList As List(Of NFTHarvestData)

    Public Property HashratePresentation As String
    Public Property HashrateDividePower As Integer

    Public Sub New(R As DataRow, FiatCode As String, includeAssets As Boolean, FullLoad As Boolean)
        id = R("id")
        name = R("name").ToString
        If FullLoad Then
            location = New AccountNFTLocation.AccountNFTLocationView1 With {.id = R("locationID"), .name = R("locationName").ToString}
        End If
        'coinCode = "BTC"

        Dim DS = R.Table.DataSet

        If includeAssets Then
            assets = R.GetChildRows("details").Select(Function(x)
                                                          Dim a = New AccountNFTAsset(x, FullLoad)

                                                          If x("lockBy").ToString <> "" Then
                                                              a.lock.LockBy = New LookupItem() With {.ID = x("lockBy").ToString, .Value = x("lockByName").ToString}
                                                              a.lock.LockDate = Common.ConvertDate(x("lockByDate"))
                                                          End If

                                                          Dim rows = x.GetChildRows("charts")
                                                          If rows.Count > 0 Then
                                                              a.hashrateLabels = rows.Select(Function(z) CDate(z("stamp")).ToString("ddd Htt")).ToList
                                                              a.hashrateValues = rows.Select(Function(z) Math.Round(CLng(z("hashrate")) / CDec(Math.Pow(10, 12)), 3)).ToList
                                                          End If

                                                          If FullLoad Then
                                                              a.locationName = location.name
                                                          End If

                                                          Return a
                                                      End Function).ToList
            assetsCount = assets.Count
        Else
            assets = New List(Of AccountNFTAsset)
            assetsCount = R.GetChildRows("details").Count
        End If

        If FullLoad Then
            attachments = R.GetChildRows("attachmentN").Select(Function(x) New AccountNFTAttachment(x)).ToList
        End If

        If R("harvestData").ToString = "" Then
            harvestList = New List(Of NFTHarvestData)
            nftType = Models.eNftContractType.viaBTC
            HashrateDividePower = 12
            HashratePresentation = "T"
        Else
            Dim serializer As New XmlSerializer(GetType(List(Of NFTHarvestData)))
            Using temp = New IO.StringReader(R("harvestData").ToString)
                harvestList = CType(serializer.Deserialize(temp), List(Of NFTHarvestData))
            End Using
            nftType = harvestList(0).type
            'poolURL = "https://www.viabtc.net/observer/worker?access_key=" & harvestList(0).accessKey & "&user_id=" & harvestList(0).userID & "&coin=BTC&type=all"

            HashrateDividePower = harvestList(0).hashrateDividePower
            HashratePresentation = harvestList(0).hashratePresentation

            If FullLoad Then
                poolURLs = harvestList.Select(Function(x) New DataItem With {.ID = x.type, .Value = x.poolURL}).ToList
            End If
        End If

        If harvestList.Count > 0 Then
            poolMinWithdrawAmount = harvestList(0).minimalPaymentAmount
        End If

        If includeAssets Then
            assets.ForEach(Sub(a)
                               a.currentHashrate = Math.Round(a.currentHashrate / Math.Pow(10, HashrateDividePower), If(HashrateDividePower < 9, 4, 2))
                               a.avgHashrate = Math.Round(a.avgHashrate / Math.Pow(10, HashrateDividePower), If(HashrateDividePower < 9, 4, 2))

                               a.hashratePresentation = HashratePresentation
                               a.hashrateDividePower = HashrateDividePower
                           End Sub)
        End If


        pendingBalances = R.GetChildRows("balances").Select(Function(x)
                                                                Dim out = New NFTBalance With {
                                                                .balance = x("balance"),
                                                                .coinCode = x("coinCode"),
                                                                .updateDate = x("updateDate")}

                                                                If out.balance > 0 Then
                                                                    out.balanceFiat = CoinRates.ConvertAmountAsync(out.coinCode, FiatCode, out.balance).GetAwaiter.GetResult
                                                                End If
                                                                Return out
                                                            End Function).ToList

    End Sub
    Public Sub New(R As DataRow, Owners As List(Of DataRow), includeAssets As Boolean, FullLoad As Boolean)
        Me.New(R, Owners(0)("fiatCode").ToString, includeAssets, FullLoad)

        If FullLoad Then
            Me.owners = Owners.Select(Function(x) New NFTOwner With {.customerID = x("customerID"), .ownershipPercent = x("ownership"), .customerName = x("Name"), .userName = x("user").ToString, .nftName = R("Name").ToString, .nftDate = Common.ConvertDate(x("createDate"))}).ToList

            assets.ForEach(Sub(a)
                               a.clientName = Me.owners(0).customerName
                           End Sub)
        End If
    End Sub
    Public Sub New(R As DataRow, Ownership As Integer, FiatCode As String, CustomerName As String, MappingID As Integer, paymentAccountID As Integer, includeAssets As Boolean, FullLoad As Boolean)
        Me.New(R, FiatCode, includeAssets, FullLoad)

        If FullLoad Then
            owners = New List(Of NFTOwner)
            owners.Add(New NFTOwner With {.mappingID = MappingID, .ownershipPercent = Ownership, .customerName = CustomerName, .paymentAccountID = paymentAccountID, .nftName = R("Name").ToString, .nftDate = Common.ConvertDate(R("createDate"))})

            assets.ForEach(Sub(a)
                               a.clientName = Me.owners(0).customerName
                           End Sub)
        End If
    End Sub
End Class


