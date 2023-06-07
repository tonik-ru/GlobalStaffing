Imports System.Xml.Serialization

Public Class AccountNFT
    Public Property assets As List(Of AccountNFTAsset)
    Public Property name As String
    Public Property nftType As Models.eNftContractType
    Public Property owners As List(Of NFTOwner)
    Public Property id As Integer
    Public Property location As AccountNFTLocation.AccountNFTLocationView1
    Public Property attachments As List(Of AccountNFTAttachment)

    Public Property poolURL As String
    Public Property poolMinWithdrawAmount As Decimal
    Public Property pendingBalance As Decimal
    Public Property pendingBalanceFiat As Decimal
    Public Property pendingBalanceCheckDate As DateTime
    Public Property pendingBalances As List(Of NFTBalance)
    Public Property coinCode As String
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public harvestList As List(Of NFTHarvestData)

    Public Property HashratePresentation As String
    Public Property HashrateDividePower As Integer

    Public Sub New(R As DataRow, FiatCode As String)
        id = R("id")
        name = R("name").ToString
        location = New AccountNFTLocation.AccountNFTLocationView1 With {.id = R("locationID"), .name = R("locationName").ToString}
        nftType = Models.eNftContractType.MiningMachine
        coinCode = "BTC"

        assets = R.GetChildRows("details").Select(Function(x)
                                                      Dim a = New AccountNFTAsset(x)

                                                      If x("lockBy").ToString <> "" Then
                                                          a.lock.LockBy = New LookupItem() With {.ID = x("lockBy").ToString, .Value = x("lockByName").ToString}
                                                          a.lock.LockDate = Common.ConvertDate(x("lockByDate"))
                                                      End If

                                                      Dim rows = x.GetChildRows("charts")
                                                      If rows.Count > 0 Then
                                                          a.hashrateLabels = rows.Select(Function(z) CDate(z("stamp")).ToString("ddd Htt")).ToList
                                                          a.hashrateValues = rows.Select(Function(z) Math.Round(CLng(z("hashrate")) / CDec(Math.Pow(10, 12)), 3)).ToList
                                                      End If

                                                      Return a
                                                  End Function).ToList

        attachments = R.GetChildRows("attachmentN").Select(Function(x) New AccountNFTAttachment(x)).ToList

        If R("harvestData").ToString = "" Then
            harvestList = New List(Of NFTHarvestData)
            HashrateDividePower = 12
            HashratePresentation = "T"
        Else
            Dim serializer As New XmlSerializer(GetType(List(Of NFTHarvestData)))
            Using temp = New IO.StringReader(R("harvestData").ToString)
                harvestList = CType(serializer.Deserialize(temp), List(Of NFTHarvestData))
            End Using
            'poolURL = "https://www.viabtc.net/observer/worker?access_key=" & harvestList(0).accessKey & "&user_id=" & harvestList(0).userID & "&coin=BTC&type=all"

            Dim coin = "BTC"
            Dim LTCs = assets.Where(Function(x) x.name = "L7").Count
            Dim BTCs = assets.Count - LTCs
            If BTCs > LTCs Then
                coin = "BTC"

                HashrateDividePower = 12
                HashratePresentation = "T"
            Else
                coin = "LTC"

                HashrateDividePower = 9
                HashratePresentation = "G"
            End If
            poolURL = $"https://www.viabtc.net/observer/worker?access_key={harvestList(0).accessKey}&coin={coin}"
        End If

        If harvestList.Count > 0 Then
            poolMinWithdrawAmount = harvestList(0).minimalPaymentAmount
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
        pendingBalance = Common.ConvertDecimal(R("pendingBalance"))
        pendingBalanceCheckDate = Common.ConvertDate(R("pendingBalanceCheckDt"))

        If pendingBalance > 0 AndAlso nftType = Models.eNftContractType.MiningMachine Then
            pendingBalanceFiat = CoinRates.ConvertAmountAsync("BTC", FiatCode, pendingBalance).GetAwaiter.GetResult
        End If

    End Sub
    Public Sub New(R As DataRow, Owners As List(Of DataRow))
        Me.New(R, Owners(0)("fiatCode").ToString)
        Me.owners = Owners.Select(Function(x) New NFTOwner With {.customerID = x("customerID"), .ownershipPercent = x("ownership"), .customerName = x("Name"), .userName = x("user").ToString, .nftName = R("Name").ToString, .nftDate = Common.ConvertDate(x("createDate"))}).ToList
    End Sub
    Public Sub New(R As DataRow, Ownership As Integer, FiatCode As String, CustomerName As String, MappingID As Integer, paymentAccountID As Integer)
        Me.New(R, FiatCode)
        owners = New List(Of NFTOwner)
        owners.Add(New NFTOwner With {.mappingID = MappingID, .ownershipPercent = Ownership, .customerName = CustomerName, .paymentAccountID = paymentAccountID, .nftName = R("Name").ToString, .nftDate = Common.ConvertDate(R("createDate"))})
    End Sub
End Class


