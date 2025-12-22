Public Class BlockchainStatsResult
    'Public Property difficultyMeassure As String
    'Public Property profitMeasure As String
    Public Property candles As New List(Of candle)
    Public Class candle
        Public Property coinCode As String
        Public Property label As String
        Public Property difficulty As Decimal
        Public Property profit As Decimal
        Public Property rate As Decimal

        Public Property dm As Decimal  'diffMeasure
        Public Property pm As Decimal 'profitMeasure
    End Class
End Class
