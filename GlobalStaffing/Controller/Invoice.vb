Imports System.Data.SqlClient

<Serializable>
Public Class Invoice
    Public Property ID As Integer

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
        x += (ExchangeFee / 100 * x) + NetworkFee
        Return x
    End Function
    Public Function TotalNoFees() As Decimal
        Return SubTotal() + Tax + Shipping + Tax - Discount
    End Function
    Public Function TotalFees() As Decimal
        Dim x As Decimal = SubTotal() + Tax + Shipping + Tax - Discount
        Return (ExchangeFee / 100 * x) + NetworkFee
    End Function

    Public Function Save(CN As SqlConnection, TransactionID As Integer) As Boolean
        Dim params As List(Of SqlParameter)
        Dim DT As DataTable

        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", Me.ID))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
        params.Add(New SqlParameter("@transactionID", TransactionID))
        params.Add(New SqlParameter("@exchangeFee", Me.ExchangeFee))
        params.Add(New SqlParameter("@networkFee", Me.NetworkFee))
        params.Add(New SqlParameter("@discount", Me.Discount))
        params.Add(New SqlParameter("@shipping", Me.Shipping))
        params.Add(New SqlParameter("@tax", Me.Tax))
        params.Add(New SqlParameter("@memo", Me.Memo))

        DT = DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)
        Me.ID = DT.Rows(0).Item("id")

        For Each item As InvoiceItem In Items
            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", item.ID))
            params.Add(New SqlParameter("@invoiceID", Me.ID))
            params.Add(New SqlParameter("@description", item.Item))
            params.Add(New SqlParameter("@qty", item.Qty))
            params.Add(New SqlParameter("@note", item.Description))
            params.Add(New SqlParameter("@amountFiat", item.Price * item.Qty))

            DT = DB.ExecuteDT(CN, "spSaveInvoiceLine", params.ToArray)
            item.ID = DT.Rows(0).Item("id")
        Next

        Return True
    End Function
End Class
