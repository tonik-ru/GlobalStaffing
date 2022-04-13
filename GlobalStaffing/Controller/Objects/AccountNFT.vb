Imports System.Xml.Serialization

Public Class AccountNFT
    Public Property assets As List(Of AccountNFTAsset)
    Public Property name As String
    Public Property nftType As Models.eNftContractType
    Public Property ownershipPercent As Integer
    Public Property id As Integer
    Public Property location As String

    Public Property poolMinWithdrawAmount As Decimal
    Public Property pendingBalance As Decimal
    Public Property pendingBalanceFiat As Decimal
    Public Property pendingBalanceCheckDate As DateTime
    Public Property coinCode As String
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public harvestList As List(Of NFTHarvestData)


    Public Sub New(R As DataRow, Ownership As Integer, FiatCode As String)
        id = R("id")
        name = R("name").ToString
        location = R("locationName").ToString
        nftType = Models.eNftContractType.WattumMiningMachine
        ownershipPercent = Ownership
        coinCode = "BTC"

        assets = R.GetChildRows("details").Select(Function(x)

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
                                                                            .tags = x.GetChildRows("tags").Select(Function(z) New LookupItem() With {.ID = z("tagid"), .Value = z("tag").ToString}).ToList,
                                                                            .images = IO.Directory.GetFiles(ConfigurationManager.AppSettings.Item("nftAssetPath"), x("serialnumber").ToString & "*.png").Select(Function(z) IO.Path.GetFileName(z)).ToList,
                                                                            .status = eStatus.Existing
                                                      }

                                                      Dim rows = x.GetChildRows("charts")
                                                      If rows.Count > 0 Then
                                                          a.hashrateLabels = rows.Select(Function(z) CDate(z("stamp")).ToString("ddd Htt")).ToList
                                                          a.hashrateValues = rows.Select(Function(z) CDec(Math.Round(CLng(z("hashrate")) / Math.Pow(10, 12), 3))).ToList

                                                          If a.hashrateValues.Last = 0 Then
                                                              a.activeStatus = AccountNFTAsset.eActiveStatus.Inactive
                                                          Else
                                                              If Common.ConvertDecimal(rows.Last.Item("minHashrate")) = 0 Then
                                                                  a.activeStatus = AccountNFTAsset.eActiveStatus.PartialActive
                                                              Else
                                                                  a.activeStatus = AccountNFTAsset.eActiveStatus.Active
                                                              End If
                                                          End If
                                                      Else
                                                          a.activeStatus = AccountNFTAsset.eActiveStatus.None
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
End Class


