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

        assets = R.GetChildRows("details").Select(Function(x) New AccountNFTAsset With {.name = x("name").ToString, .serialNumber = x("serialnumber").ToString, .minerName = x("minerName").ToString, .power = Val(x("minerpower").ToString), .description = x("description").ToString, .outputTH = Val(x("outputTH").ToString)}).ToList

        If R("harvestData").ToString <> "" Then
            Dim serializer As New XmlSerializer(GetType(List(Of NFTHarvestData)))
            Using temp = New IO.StringReader(R("harvestData").ToString)
                harvestList = CType(serializer.Deserialize(temp), List(Of NFTHarvestData))
            End Using
            If harvestList.Count > 0 Then
                poolMinWithdrawAmount = harvestList(0).minimalPaymentAmount
            End If
        End If
        pendingBalance = Common.ConvertDecimal(R("pendingBalance"))
        pendingBalanceCheckDate = Common.ConvertDate(R("pendingBalanceCheckDt"))

        If pendingBalance > 0 AndAlso nftType = Models.eNftContractType.WattumMiningMachine Then
            pendingBalanceFiat = CoinRates.ConvertAmountAsync("BTC", FiatCode, pendingBalance).GetAwaiter.GetResult
        End If
    End Sub
End Class

Public Class AccountNFTAsset
    Public Property serialNumber As String
    Public Property minerName As String
    Public Property power As Decimal
    Public Property name As String
    Public Property description As String
    Public Property OutputTH As Decimal
End Class
