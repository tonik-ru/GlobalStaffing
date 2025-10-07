Public Class GetInvestOffersResult
    Public Property offers As New List(Of InvestOfferView)
    Public Property filters As New List(Of ReportCriteria)
End Class

Public Class InvestOfferView
    Public Property id As Integer
    Public Property provider As eOfferProviderType
    Public Property name As String
    Public Property coin1 As String
    Public Property coin2 As String
    Public Property protocol As String
    Public Property feeTier As Decimal
    Public Property network As String
    Public Property tvl As Decimal
    Public Property tvl3 As Decimal
    Public Property tvl30 As Decimal
    Public Property apy As Decimal
    Public Property rewardAPY As Decimal
    Public Property vol1 As Decimal
    Public Property vol30 As Decimal
    Public Property createDate As Date
    Public Property risk As eOfferRisk
    Public Property type As eOfferType
    Public Property poolKey As String

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        id = GlobalStaffing.Common.ConvertInteger(R("id"))
        provider = GlobalStaffing.Common.ConvertInteger(R("providerID"))
        name = GlobalStaffing.Common.ConvertString(R("name"))
        coin1 = GlobalStaffing.Common.ConvertString(R("coinCode1"))
        coin2 = GlobalStaffing.Common.ConvertString(R("coinCode2"))
        network = GlobalStaffing.Common.ConvertString(R("network"))
        protocol = GlobalStaffing.Common.ConvertString(R("protocol"))
        feeTier = GlobalStaffing.Common.ConvertDecimal(R("feeTier"))
        tvl = GlobalStaffing.Common.ConvertDecimal(R("tvl"))
        tvl3 = GlobalStaffing.Common.ConvertDecimal(R("tvl3"))
        tvl30 = GlobalStaffing.Common.ConvertDecimal(R("tvl30"))
        apy = GlobalStaffing.Common.ConvertDecimal(R("apy"))
        rewardAPY = GlobalStaffing.Common.ConvertDecimal(R("rewardAPY"))
        vol1 = GlobalStaffing.Common.ConvertDecimal(R("vol1"))
        vol30 = GlobalStaffing.Common.ConvertDecimal(R("vol30"))
        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        PoolKey = GlobalStaffing.Common.ConvertString(R("poolKey"))
    End Sub

End Class


Public Enum eOfferProviderType
    None = 0
    Uniswap = 1
    Aave = 2
    Morpho = 3
End Enum

Public Enum eOfferRisk
    None = 0
    Any = 1
    Stable = 2
End Enum

Public Enum eOfferType
    None = 0
    Staking = 1
    Lending = 2
End Enum
