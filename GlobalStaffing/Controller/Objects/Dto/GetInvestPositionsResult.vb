Public Class GetInvestPositionsResult
    Public Property positions As New List(Of InvestPositionView1)
    Public Property activeOffers As New List(Of InvestActiveOffersView)
    Public Property todayBalanceFiat As Decimal
    Public Property yesterdayBalanceFiat As Decimal
    Public Property monthBalanceFiat As Decimal


End Class

Public Class InvestPositionView1
    Public Property id As Integer
    Public Property name As String
    Public Property createDate As DateTime
    Public Property type As eInvestType
    Public Property startPrincipalFiat As Decimal
    Public Property yesterdayPrincipalFiat As Decimal
    Public Property todayPrincipalFiat As Decimal
    Public Property yesterdayEarnFiat As Decimal
    Public Property todayEarnFiat As Decimal
End Class

Public Class InvestActiveOffersView
    Public Property id As Integer
    Public Property name As String
    Public Property coin1 As String
    Public Property coin2 As String
    Public Property createDate As DateTime
    Public Property type As eInvestType
    Public Property apy As Decimal
    Public Property startPrincipalFiat As Decimal
    Public Property yesterdayPrincipalFiat As Decimal
    Public Property todayPrincipalFiat As Decimal
    Public Property yesterdayEarnFiat As Decimal
    Public Property todayEarnFiat As Decimal
    Public Property monthPrincipalFiat As Decimal
    Public Property monthEarnFiat As Decimal
End Class

Public Enum eInvestType
    None = 0
    LP = 1
    Stake = 2
End Enum