Imports System.Web
Imports GlobalStaffing

Public Class JsonConverter
    Private Sub butSaveInvoice_Click(sender As Object, e As EventArgs) Handles butSaveInvoice.Click
        Dim item As InvoiceV2Item

        Dim invoice As New InvoiceV2
        invoice.id = -1
        invoice.status = eStatus.NewAdded
        invoice.ExchangeFee = 0
        invoice.NetworkFee = 0
        invoice.Discount = 0
        invoice.Shipping = 0
        invoice.Tax = 0
        invoice.Memo = "invoice notes"
        invoice.Items = New List(Of InvoiceV2Item)

        item = New InvoiceV2Item
        item.ID = -1
        invoice.status = eStatus.NewAdded
        item.item = "item 1"
        item.Qty = 2
        item.Description = "notes 1"
        item.Price = 100
        invoice.Items.Add(item)

        item = New InvoiceV2Item
        item.ID = -1
        invoice.status = eStatus.NewAdded
        item.item = "item 2"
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


        'invoice.PaymentMethods = New List(Of InvoicePaymentMethod)
        'invoice.paymentMethods.Add(New InvoicePaymentMethod() With {.coinCode = "USDC",
        '                                                        .network = "ETH",
        '                                                        .walletAddress = "",
        '                                                        .secretKeyID = "",
        '                                                        .id = -1,
        '                                                        .status = eStatus.NewAdded})
        'invoice.paymentMethods.Add(New InvoicePaymentMethod() With {.coinCode = "BTC",
        '                                                        .network = "BTC",
        '                                                        .walletAddress = "",
        '                                                        .secretKeyID = "",
        '                                                        .id = -1,
        '                                                        .status = eStatus.NewAdded})
        invoice.Payments = New List(Of InvoiceTransaction)
        invoice.Payments.Add(New InvoiceTransaction() With {.ID = 1,
                                                    .AmountCoin = "100",
                                                    .AmountFiat = "100"})


        Clipboard.SetText(Newtonsoft.Json.JsonConvert.SerializeObject(invoice))
        Debug.Print(Newtonsoft.Json.JsonConvert.SerializeObject(invoice))

        Dim paymentRequest As New RequestInvoicePaymentInput With {.publicID = "yBQr5swGp3VF6nwm5D3hWsNJq/Q1CBmlUtNg9FOYCuadiSCW03ghf1qigPwoZSto", .amountFiat = 1000}
        Debug.Print(Newtonsoft.Json.JsonConvert.SerializeObject(paymentRequest))
    End Sub
End Class