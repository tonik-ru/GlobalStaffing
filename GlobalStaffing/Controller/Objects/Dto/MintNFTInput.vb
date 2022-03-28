Public Class MintNFTInput
    Public Property owners As List(Of NFTOwner)
    Public Property assets As List(Of NFTAsset)
    Public Property legalAgreementPDF As Byte()
    Public Property name As String
    Public Property nftType As Models.eNftContractType
    Public Property vendorFee As List(Of NFTFeeDetail)
    Public Property startDate As DateTime
    Public Property locationName As String
    Public Property locationCost As Decimal
End Class

Public Class NFTOwner
    Public Property emailAddress As String
    Public Property customerID As Integer
    Public Property ownershipPercent As Integer
End Class
Public Class NFTAsset
    Public Property SerialNumber As String
    Public Property Name As String
    Public Property Description As String
    Public Property MinerName As String
    Public Property MinerPower As Decimal
    Public Property OutputTH As Decimal

    Public Overrides Function ToString() As String
        Return Name & " " & MinerPower & "kW " & OutputTH & "TH"
    End Function
End Class

Public Class NFTFeeDetail
    Public Property Description As String
    Public Property valueP As Decimal
    Public Property valueF As Decimal
    Public Property flatHarvestDriven As Boolean

    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property totalCoin As Decimal 'incomingTransactionHandler
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property totalFiat As Decimal 'incomingTransactionHandler
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property dt As DateTime 'incomingTransactionHandler
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property hr As Integer  'incomingTransactionHandler
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property units As Integer 'incomingTransactionHandler

    Public Overrides Function ToString() As String
        Return Description & " " & totalFiat
    End Function

    Public Async Function PopulateAmount(amountCoin As Decimal, Coin As CryptoCoin, FiatCode As String) As Threading.Tasks.Task
        If valueP > 0 Then
            totalCoin = (amountCoin * valueP / 100)
            totalFiat = Await GlobalStaffing.CoinRates.ConvertAmountAsync(Coin.CoinCode, FiatCode, totalCoin).ConfigureAwait(False)
        ElseIf valueF > 0 Then
            totalCoin = Await GlobalStaffing.CoinRates.ConvertAmountAsync(FiatCode, Coin.CoinCode, totalFiat).ConfigureAwait(False)
            Description &= " (units: " & units & ") " & dt.ToShortDateString & " " & hr & "hr"
        End If

        totalCoin = Math.Round(totalCoin, Coin.Decimals)
    End Function
End Class
