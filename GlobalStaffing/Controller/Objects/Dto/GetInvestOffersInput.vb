Public Class GetInvestOffersInput

    Public Property typeID As eOfferType
    Public Property providerID As eOfferProviderType
    Public Property riskID As eOfferRisk
    Public Property coinCodes As List(Of String)
    Public Property networks As List(Of String)
    Public Property tvlId As Integer
End Class
