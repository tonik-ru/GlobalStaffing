Imports System.Xml.Serialization

Public Class AccountNFT
    Public Property assets As List(Of AccountNFTAsset)
    Public Property name As String
    Public Property nftType As Models.eNftContractType
    Public Property owners As List(Of NFTOwner)
    Public Property id As Integer
    Public Property location As String

    Public Property poolMinWithdrawAmount As Decimal
    Public Property pendingBalance As Decimal
    Public Property pendingBalanceFiat As Decimal
    Public Property pendingBalanceCheckDate As DateTime
    Public Property coinCode As String
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public harvestList As List(Of NFTHarvestData)


    Public Sub New(R As DataRow, FiatCode As String)
        id = R("id")
        name = R("name").ToString
        location = R("locationName").ToString
        nftType = Models.eNftContractType.WattumMiningMachine
        coinCode = "BTC"

        assets = R.GetChildRows("details").Select(Function(x)
                                                      Dim upTimeMinutes = Common.ConvertInteger(x("upTimeminutes"))
                                                      Dim upTime = Common.DateTextRange(Now.AddMinutes(Math.Abs(upTimeMinutes) * -1))

                                                      Dim a = New AccountNFTAsset With {.id = x("assetID"),
                                                                            .nftID = x("id"),
                                                                            .name = x("name").ToString,
                                                                            .brand = x("brand").ToString,
                                                                            .serialNumber = x("serialnumber").ToString,
                                                                            .minerName = x("minerName").ToString,
                                                                            .power = Val(x("minerpower").ToString),
                                                                            .description = x("description").ToString,
                                                                            .OutputTH = Val(x("outputTH").ToString),
                                                                            .address = x("address").ToString,
                                                                            .createDate = Common.ConvertDate(x("createDate")),
                                                                            .internalName = x("internalName").ToString,
                                                                            .ipAddress = x("ipAddress").ToString,
                                                                            .macAddress = x("macAddress").ToString,
                                                                            .psuSerialNumber = x("psuSerialNumber").ToString,
                                                                            .tags = x.GetChildRows("tags").Select(Function(z) New AccountNFTAssetTag() With {.id = z("tagid"), .tag = z("tag").ToString, .color = z("color").ToString, .icon = z("icon").ToString, .dueDate = Common.ConvertDate(z("dueDate")), .status = eStatus.Existing}).ToList,
                                                                            .images = IO.Directory.GetFiles(ConfigurationManager.AppSettings.Item("nftAssetPath"), x("serialnumber").ToString & "*.jpg").Select(Function(z) IO.Path.GetFileName(z)).ToList,
                                                                            .currentHashrate = CDec(Math.Round(Common.ConvertLong(x("currentHashrate")) / Math.Pow(10, 12), 1)),
                                                                            .avgHashrate = CDec(Math.Round(Common.ConvertLong(x("avgHashrate")) / Math.Pow(10, 12), 1)),
                                                                            .upTimeMinutes = upTimeMinutes,
                                                                            .upTime = upTime,
                                                                            .activeStatus = Common.ConvertInteger(x("activeStatus")),
                                                                            .history = x.GetChildRows("history").Select(Function(z) New DataItem() With {.ID = z("changeType"), .Value = z("createDate"), .Value2 = z("createBy").ToString, .Value3 = z("notes").ToString}).ToList,
                                                                            .lock = New AccountNFTAssetLock With {.status = eStatus.Existing},
                                                                            .status = eStatus.Existing
                                                      }

                                                      If x("lockBy").ToString <> "" Then
                                                          a.lock.LockBy = New LookupItem() With {.ID = x("lockBy").ToString, .Value = x("lockByName").ToString}
                                                          a.lock.LockDate = Common.ConvertDate(x("lockByDate"))
                                                          a.lock.VersionStamp = Common.ConvertLong(x("versionStamp"))
                                                      End If

                                                      Dim rows = x.GetChildRows("charts")
                                                      If rows.Count > 0 Then
                                                          a.hashrateLabels = rows.Select(Function(z) CDate(z("stamp")).ToString("ddd Htt")).ToList
                                                          a.hashrateValues = rows.Select(Function(z) CDec(Math.Round(CLng(z("hashrate")) / Math.Pow(10, 12), 3))).ToList
                                                      End If

                                                      Return a
                                                  End Function).ToList

        If R("harvestData").ToString = "" Then
            harvestList = New List(Of NFTHarvestData)
        Else
            Dim serializer As New XmlSerializer(GetType(List(Of NFTHarvestData)))
            Using temp = New IO.StringReader(R("harvestData").ToString)
                harvestList = CType(serializer.Deserialize(temp), List(Of NFTHarvestData))
            End Using
        End If

        If harvestList.Count > 0 Then
            poolMinWithdrawAmount = harvestList(0).minimalPaymentAmount
        End If

        pendingBalance = Common.ConvertDecimal(R("pendingBalance"))
        pendingBalanceCheckDate = Common.ConvertDate(R("pendingBalanceCheckDt"))

        If pendingBalance > 0 AndAlso nftType = Models.eNftContractType.WattumMiningMachine Then
            pendingBalanceFiat = CoinRates.ConvertAmountAsync("BTC", FiatCode, pendingBalance).GetAwaiter.GetResult
        End If
    End Sub
    Public Sub New(R As DataRow, Owners As List(Of DataRow))
        Me.New(R, Owners(0)("fiatCode").ToString)
        Me.owners = Owners.Select(Function(x) New NFTOwner With {.customerID = x("customerID"), .ownershipPercent = x("ownership"), .customerName = x("Name"), .userName = x("user").ToString}).ToList
    End Sub
    Public Sub New(R As DataRow, Ownership As Integer, FiatCode As String, CustomerName As String)
        Me.New(R, FiatCode)
        owners = New List(Of NFTOwner)
        owners.Add(New NFTOwner With {.ownershipPercent = Ownership, .customerName = CustomerName})
    End Sub
End Class


