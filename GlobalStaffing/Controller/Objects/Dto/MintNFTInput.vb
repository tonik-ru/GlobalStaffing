Public Class MintNFTInput
    Public Property owners As List(Of NFTOwner)
    Public Property assets As List(Of NFTAsset)
    Public Property legalAgreementPDF As Byte()
    Public Property name As String
    Public Property nftType As Models.eNftContractType
    Public Property vendorFee As List(Of NFTFeeDetail)
    Public Property startDate As DateTime

    Public Property locationName As String
    Public Property locHostingCost As Decimal
    Public Property locRemoteCost As Decimal
    Public Property locOnsiteCost As Decimal
    Public Property locAdminCost As Decimal

    Public Property coins As List(Of MiningCoin)
End Class

Public Class AddNFTAssetsInput
    Public Property nftId As Integer
    Public Property assets As List(Of NFTAsset)
End Class

Public Class NFTOwner
    Public Property mappingID As Integer
    Public Property emailAddress As String
    Public Property customerID As Integer
    Public Property ownershipPercent As Integer
    Public Property customerName As String
    Public Property userName As String
    Public Property paymentAccountID As Integer
    Public Property nftName As String
    Public Property nftDate As DateTime

    Public Class compareByName
        Implements IEqualityComparer(Of NFTOwner)

        Public Function Equals(x As NFTOwner, y As NFTOwner) As Boolean Implements IEqualityComparer(Of NFTOwner).Equals
            Return String.Compare(x.customerID & x.userName, x.customerID & y.userName, True) = 0
        End Function

        Public Function GetHashCode(obj As NFTOwner) As Integer Implements IEqualityComparer(Of NFTOwner).GetHashCode
            Return (obj.customerID & obj.userName).ToLower.GetHashCode
        End Function
    End Class
End Class
Public Class NFTAsset
    Public Property SerialNumber As String
    Public Property Brand As String
    Public Property Name As String
    Public Property Description As String
    Public Property MinerName As String
    Public Property MinerPower As Decimal
    Public Property OutputTH As Decimal
    Public Property Address As String
    Public Property IP As String
    Public Property Mac As String
    Public Property ErrorID As Integer
    Public Property StageID As Integer
    Public Property Images As List(Of Byte())

    Public Overrides Function ToString() As String
        Return (Brand & " " & Name & " " & MinerPower & "kW " & OutputTH & "TH").Trim
    End Function
End Class

Public Class NFTFeeDetail
    Public Property Description As String
    Public Property valueP As Decimal
    Public Property valueF As Decimal
    Public Property flatHarvestDriven As Boolean

    Public Property extras As List(Of NFTFeeDetailExtra)

    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property totalCoin As Decimal 'nftFeeHandler
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property totalFiat As Decimal 'nftFeeHandler
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property dt As DateTime 'nftFeeHandler
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property hr As Integer  'nftFeeHandler
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property units As Integer 'nftFeeHandler
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property groupName As String  'nftFeeHandler
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property indexValue As String  'nftFeeHandler
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property indexValue2 As String  'nftFeeHandler
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property indexValue3 As String  'nftFeeHandler
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property indexValue4 As String  'nftFeeHandler
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property typeID As Integer   'nftFeeHandler


    Public Overrides Function ToString() As String
        Return Description & " " & totalFiat
    End Function

    Public Async Function PopulateAmount(amountCoin As Decimal, Coin As CryptoCoin, FiatCode As String) As Threading.Tasks.Task
        If valueP > 0 Then
            totalCoin = (amountCoin * valueP / 100)
            totalFiat = Await GlobalStaffing.CoinRates.ConvertAmountAsync(Coin.CoinCode, FiatCode, totalCoin).ConfigureAwait(False)
        ElseIf valueF > 0 Then
            totalCoin = Await GlobalStaffing.CoinRates.ConvertAmountAsync(FiatCode, Coin.CoinCode, totalFiat).ConfigureAwait(False)
        End If

        totalCoin = Math.Round(totalCoin, Coin.Decimals)
    End Function
End Class

Public Class NFTFeeDetailExtra
    Public Property name As String
    Public Property value As Decimal
End Class

Public Class NFTBalance
    Public Property coinCode As String
    Public Property balance As Decimal
    Public Property balanceFiat As Decimal
    Public Property updateDate As DateTime
End Class

Public Enum eNFTInvoiceCostType
    None = 0
    Hosting = 1
    Onsite = 2
    Remote = 3
    Admin = 4
    Any = 5
End Enum