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
End Namespace