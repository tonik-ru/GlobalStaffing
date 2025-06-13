Public Class GetInvestPositionsResult
    Public Property positions As New List(Of InvestPositionView1)
End Class

Public Class InvestPositionView1
    Public Property id As Integer
    Public Property name As String
    Public Property createDate As DateTime


    Public Property startPrincipalFiat As Decimal
    Public Property yesterdayPrincipalFiat As Decimal
    Public Property todayPrincipalFiat As Decimal

    Public Property yesterdayEarnFiat As Decimal
    Public Property todayEarnFiat As Decimal
End Class