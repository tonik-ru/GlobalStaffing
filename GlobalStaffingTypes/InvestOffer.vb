Imports System.Runtime.CompilerServices
Imports System.Threading.Tasks

Public Class InvestOffer

    Public Property ID As Integer

    Public Property ProviderID As Integer

    Public Property PoolKey As String

    Public Property Name As String

    Public Property Network As String

    Public Property Protocol As String

    Public Property FeeTier As Decimal

    Public Property TVL As Decimal

    Public Property APY As Decimal

    Public Property RewardAPY As Decimal

    Public Property Vol1 As Decimal

    Public Property Vol30 As Decimal

    Public Property CreateDate As Date
    Public Property CoinCode1 As String
    Public Property CoinCode2 As String

    Public Sub New()

    End Sub

    Public Sub New(R As DataRow)
        Init(R)
    End Sub

    Public Sub Init(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        ProviderID = GlobalStaffing.Common.ConvertInteger(R("providerID"))
        PoolKey = GlobalStaffing.Common.ConvertString(R("poolKey"))
        Name = GlobalStaffing.Common.ConvertString(R("name"))
        Network = GlobalStaffing.Common.ConvertString(R("network"))
        Protocol = GlobalStaffing.Common.ConvertString(R("protocol"))
        FeeTier = GlobalStaffing.Common.ConvertDecimal(R("feeTier"))
        TVL = GlobalStaffing.Common.ConvertDecimal(R("tvl"))
        APY = GlobalStaffing.Common.ConvertDecimal(R("apy"))
        RewardAPY = GlobalStaffing.Common.ConvertDecimal(R("rewardAPY"))
        Vol1 = GlobalStaffing.Common.ConvertDecimal(R("vol1"))
        Vol30 = GlobalStaffing.Common.ConvertDecimal(R("vol30"))
        CreateDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        CoinCode1 = GlobalStaffing.Common.ConvertString(R("coinCode1"))
        CoinCode1 = GlobalStaffing.Common.ConvertString(R("coinCode2"))
    End Sub

End Class
