Imports Newtonsoft.Json

Namespace Model.Bitrefill
    Public Class Descriptions
        Inherits Dictionary(Of String, String)
    End Class

    Public Class Instructions
        Inherits Dictionary(Of String, String)
    End Class

    Public Class Package
        Public Property value As String
        Public Property amount As Double?
        Public Property eurPrice As Double
        Public Property usdPrice As Double
    End Class

    Public Class Stats
        Public Property popularity As Double
        Public Property packageSize As Double
    End Class

    Public Class Range
        Public Property min As Double
        Public Property max As Double
        Public Property [step] As Double
        Public Property customerEurPriceRate As Double
        Public Property customerUsdPriceRate As Double
        Public Property purchaseFeeEur As Double?
        Public Property purchaseFeeUsd As Double?
    End Class

    Public Class Subtitles
        Inherits Dictionary(Of String, String)
    End Class

    Public Class Related
        Inherits Dictionary(Of String, Double)
    End Class

    Public Class Product
        Public Property categories As List(Of String)
        Public Property countries As List(Of String)
        Public Property recipientType As String
        Public Property descriptions As Descriptions
        Public Property instructions As Instructions
        Public Property logoVersion As Integer
        Public Property iconVersion As Integer
        Public Property packages As List(Of Package)
        Public Property slug As String
        Public Property name As String
        Public Property type As String
        Public Property countryCode As String
        Public Property isPinBased As Boolean
        Public Property isRanged As Boolean
        Public Property currency As String
        Public Property logoImage As String
        Public Property iconImage As String
        Public Property terms As String
        Public Property stats As Stats
        Public Property extraInfo As String
        Public Property range As Range
        Public Property outOfStock As Boolean
        Public Property noIndex As Boolean
        Public Property baseName As String
        Public Property keywords As List(Of String)
        Public Property redemptionMethods As List(Of String)
        Public Property subtitles As Subtitles
        Public Property logoNoMargin As Boolean?
        Public Property isLogoSvgPreferred As Boolean?
        Public Property logoBackground As String
        Public Property iconBackground As String
        Public Property termsLink As String
        Public Property related As Related
    End Class

    Public Class Categories
        <JsonProperty("top-products")>
        Public Property TopProducts As Boolean
        Public Property giftcards As List(Of String)
        Public Property refills As List(Of String)
        Public Property bills As List(Of String)
        <JsonProperty("lightning-utils")>
        Public Property LightningUtils As List(Of String)
    End Class

    Public Class CardsDirectory
        Public Property products As List(Of Product)
        Public Property categories As Categories
        Public Property totalCount As Integer
    End Class
End Namespace