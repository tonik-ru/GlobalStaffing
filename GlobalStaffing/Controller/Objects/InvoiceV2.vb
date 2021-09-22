Imports System.Data.SqlClient

Public Class InvoiceV2
    Inherits InvoiceBase

    Public Property status As eStatus
    Public Property fromCustomerID As Integer
    Public Property toCustomerID As Integer
    Public Property toAccountID As Integer
    Public Property paymentMethods As List(Of InvoicePaymentMethod)
    Public Property payments As List(Of InvoiceTransaction)
    Public Overloads Property items As List(Of InvoiceV2Item)
    Public Property publicInvoiceID As String

    Public Sub New()
    End Sub
    Public Sub New(FillDefault As Boolean)
        If FillDefault Then
            Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
            Me.createDate = Now
            Me.dueDate = Now
            Me.invoiceDate = Now
            Me.expirationDate = Now.AddDays(7)

            toCustomerID = ActiveCustomer.ID
            toAccountID = ActiveCustomer.EntryWallet.ID

            Dim key As Byte()
            ReDim key(25)
            Dim generator = System.Security.Cryptography.RandomNumberGenerator.Create()
            generator.GetBytes(key)

            publicInvoiceID = Convert.ToBase64String(key)


            paymentMethods = ActiveCustomer.AllCoins.Select(Function(x) New InvoicePaymentMethod With {.coinCode = x.Value.CoinCode, .network = x.Value.Network, .id = 0, .status = eStatus.Invalid}).ToList

            payments = New List(Of InvoiceTransaction)
            items = New List(Of InvoiceV2Item)

            items.Add(New InvoiceV2Item() With {.id = -1,
                                                .status = eStatus.NewAdded,
                                                .qty = 1})
            id = -1
            status = eStatus.NewAdded
        End If
    End Sub
    Public Sub New(R As DataRow, ActiveCustomer As Customer)
        Me.ID = R("id")
        Status = eStatus.Existing
        Me.CreateDate = R("createDate")
        Me.ExchangeFee = R("exchangeFee")
        Me.NetworkFee = R("networkFee")
        Me.Discount = R("discount")
        Me.Shipping = R("shipping")
        Me.Tax = R("tax")
        Me.Memo = R("memo").ToString
        Me.Items = New List(Of InvoiceV2Item)

        For Each RI As DataRow In R.GetChildRows("Items")
            Dim item As New InvoiceV2Item
            item.ID = RI("id")
            item.Item = RI("description")
            item.Qty = RI("qty")
            item.Description = RI("note")
            item.price = (RI("amountFiat") / RI("qty")).ToString
            item.Status = eStatus.Existing

            Me.Items.Add(item)
        Next

        Me.DueDate = R("dueDate")
        Me.InvoiceDate = R("invoiceDate")
        Me.ExpirationDate = R("expirationDate")
        Me.ToAccountID = R("toAccountID")
        Me.ToCustomerID = R("customerID")
        Me.FromCustomerID = R("fromCustomerID")

        PaymentMethods = New List(Of InvoicePaymentMethod)
        For Each rP As DataRow In R.GetChildRows("Methods")
            PaymentMethods.Add(New InvoicePaymentMethod() With {.ID = rP("id"),
                                                        .CoinCode = rP("coinCode").ToString,
                                                        .Network = rP("network").ToString,
                                                        .WalletAddress = rP("walletAddress").ToString,
                                                        .SecretKeyID = rP("secretKeyID").ToString,
                                                        .Status = eStatus.Existing})
        Next

        Payments = New List(Of InvoiceTransaction)
        For Each rP As DataRow In R.GetChildRows("Payments")
            Payments.Add(New InvoiceTransaction() With {.ID = rP("id"),
                                                    .AmountCoin = rP("amount"),
                                                    .AmountFiat = rP("amountFiat")})
        Next

    End Sub
End Class
