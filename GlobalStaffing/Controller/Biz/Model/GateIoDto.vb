Namespace Biz.Model.GateIo

    Public Class GetPairsReponse
        Inherits List(Of PairInfoDto)

    End Class

    Public Class PairInfoDto
        Public Property id As String
        Public Property base As String
        Public Property quote As String
        Public Property fee As String
        Public Property min_base_amount As String
        Public Property min_quote_amount As String
        Public Property max_quote_amount As String
        Public Property amount_precision As Integer
        Public Property precision As Integer
        Public Property trade_status As String
        Public Property sell_start As Integer
        Public Property buy_start As Integer
        Public Property max_base_amount As String
    End Class

    Public Class RateTick
        Public Property currency_pair As String
        Public Property last As String
        Public Property lowest_ask As Decimal?
        Public Property highest_bid As Decimal?
        Public Property change_percentage As String
        Public Property base_volume As String
        Public Property quote_volume As String
        Public Property high_24h As String
        Public Property low_24h As String
    End Class
End Namespace