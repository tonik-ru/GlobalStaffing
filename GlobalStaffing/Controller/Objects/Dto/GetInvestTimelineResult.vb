Imports System.Web.Mvc

Public Class GetInvestTimelineResult
    Public Property type As GetInvestTimelineInput.eInvestChartType
    Public Property positions As New List(Of position)


    Public Class position
        Public Property id As Integer
        Public Property name As String
        Public Property candles As New List(Of candle)
    End Class

    Public Class candle
        Public Property dt As DateTime
        Public Property label As String
        Public Property principalFiat As Decimal
        Public Property earnFiat As Decimal
        Public Property totalFiat As Decimal
    End Class
End Class
