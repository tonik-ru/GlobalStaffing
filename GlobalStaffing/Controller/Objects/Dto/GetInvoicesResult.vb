Public Class GetInvoicesResult
    Public Property invoices As List(Of InvoiceV2)
    Public Property accounts As List(Of Account.AccountView2)
    Public Property recipient As List(Of Address.AddressView1)
    Public Property paymentMapping As List(Of InvoicePaymentMapping)
End Class
