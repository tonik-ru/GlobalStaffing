Imports System.Web
Imports GlobalStaffing

Public Class JsonConverter
    Private Sub butSaveInvoice_Click(sender As Object, e As EventArgs) Handles butSaveInvoice.Click
        Dim item As InvoiceV2Item

        Dim invoice As New InvoiceV2
        invoice.ID = -1
        invoice.ExchangeFee = 0
        invoice.NetworkFee = 0
        invoice.Discount = 0
        invoice.Shipping = 0
        invoice.Tax = 0
        invoice.Memo = "invoice notes"
        invoice.Items = New List(Of InvoiceV2Item)

        item = New InvoiceV2Item
        item.ID = -1
        item.Item = "item 1"
        item.Qty = 2
        item.Description = "notes 1"
        item.Price = 100
        invoice.Items.Add(item)

        item = New InvoiceV2Item
        item.ID = -1
        item.Item = "item 2"
        item.Qty = 4
        item.Description = "notes 2"
        item.Price = 100
        invoice.Items.Add(item)

        invoice.DueDate = Today.AddDays(+1)
        invoice.InvoiceDate = Today
        invoice.ExpirationDate = Today.AddDays(+3)
        invoice.ToAccountID = 1
        invoice.ToCustomerID = 1
        invoice.FromCustomerID = 1


        invoice.PaymentMethods = New List(Of InvoicePaymentMethod)
        invoice.PaymentMethods.Add(New InvoicePaymentMethod() With {.CoinCode = "USDC",
                                                                .Network = "ETH",
                                                                .WalletAddress = "",
                                                                .SecretKeyID = ""})
        invoice.PaymentMethods.Add(New InvoicePaymentMethod() With {.CoinCode = "BTC",
                                                                .Network = "BTC",
                                                                .WalletAddress = "",
                                                                .SecretKeyID = ""})
        invoice.Payments = New List(Of InvoiceTransaction)
        invoice.Payments.Add(New InvoiceTransaction() With {.ID = 1,
                                                    .AmountCoin = "100",
                                                    .AmountFiat = "100"})


        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Clipboard.SetText(js.Serialize(invoice))
        Debug.Print(js.Serialize(invoice))
    End Sub
End Class