Public Class MintNFTInput
    Public Property owners As List(Of NFTOwner)
    Public Property assets As List(Of NFTAsset)
    Public Property legalAgreementPDF As Byte()
    Public Property name As String
    Public Property nftType As Models.eNftContractType
    Public Property vendorFee As List(Of NFTFeeDetail)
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
End Class

Public Class NFTFeeDetail
    Public Property Description As String
    Public Property valueP As Decimal
    Public Property valueF As Decimal
    Public Property flatHarvestDriven As Boolean

    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore>
    Public Property totalCoin As Decimal 'incomingTransactionHandler

    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore>
    Public Property totalFiat As Decimal 'incomingTransactionHandler

    Public Async Function PopulateAmount(amountCoin As Decimal, Coin As CryptoCoin, FiatCode As String, dayMultiplier As Integer, unitMultiplier As Integer) As Threading.Tasks.Task
        totalCoin = Math.Round((amountCoin * valueP / 100) +
             Await GlobalStaffing.CoinRates.ConvertAmountAsync(FiatCode, Coin.CoinCode, valueF * unitMultiplier * dayMultiplier).ConfigureAwait(False), Coin.Decimals)

        totalFiat = Await GlobalStaffing.CoinRates.ConvertAmountAsync(Coin.CoinCode, FiatCode, totalCoin).ConfigureAwait(False)
    End Function
End Class
