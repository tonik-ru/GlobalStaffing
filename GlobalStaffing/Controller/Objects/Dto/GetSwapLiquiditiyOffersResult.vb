Public Class GetSwapLiquiditiyOffersResult
    Public Property offers As New List(Of SwapLiquiditiyOffer)
    Public Property filters As New List(Of ReportCriteria)
End Class

Public Class SwapLiquiditiyOffer
    Public Property id As Integer
    Public Property providerID As Integer
    Public Property coin1 As String
    Public Property coin2 As String
    Public Property protocol As String
    Public Property feeTier As Decimal
    Public Property network As String
    Public Property tvl As Decimal
    Public Property apy As Decimal
    Public Property rewardAPY As Decimal
    Public Property vol1 As Decimal
    Public Property vol30 As Decimal
    Public Property createDate As Date

End Class

