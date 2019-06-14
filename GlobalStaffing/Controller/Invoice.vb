<Serializable>
Public Class Invoice
    Public Property Memo As String

    Public Property Items As List(Of InvoiceItem)
    Public Property Discount As Decimal
    Public Property Shipping As Decimal
    Public Property Tax As Decimal

    Public Property ExchangeFee As Decimal
    Public Property NetworkFee As Decimal

    Public Function SubTotal() As Decimal
        Return Items.Sum(Function(x) x.Price * x.Qty)
    End Function
    Public Function Total() As Decimal
        Dim x As Decimal = SubTotal() + Tax + Shipping + Tax - Discount
        x += (ExchangeFee / 100 * x) + (NetworkFee / 100 * x)
        Return x
    End Function
    Public Function TotalNoFees() As Decimal
        Return SubTotal() + Tax + Shipping + Tax - Discount
    End Function
    Public Function TotalFees() As Decimal
        Dim x As Decimal = SubTotal() + Tax + Shipping + Tax - Discount
        Return (ExchangeFee / 100 * x) + (NetworkFee / 100 * x)
    End Function
End Class
