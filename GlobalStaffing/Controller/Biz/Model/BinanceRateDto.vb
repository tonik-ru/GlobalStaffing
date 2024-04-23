Namespace Biz.Model
    Public Class BinanceRateDto
        Public Property symbol As String
        Public Property bidPrice As Decimal
        Public Property bidQty As Decimal
        Public Property askPrice As Decimal
        Public Property askQty As Decimal
    End Class

    Public Class KLineDto
        Inherits List(Of Object())
    End Class

    Public Class KLineGateIoDto
        Inherits List(Of KLineResponseItem)
    End Class

    Public Class KLineResponseItem
        Public Property currency_pair As String
        Public Property last As String
        Public Property lowest_ask As String
        Public Property highest_bid As String
        Public Property change_percentage As String
        Public Property base_volume As String
        Public Property quote_volume As String
        Public Property high_24h As String
        Public Property low_24h As String
    End Class
End Namespace