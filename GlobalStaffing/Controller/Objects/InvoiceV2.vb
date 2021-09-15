Imports System.Data.SqlClient

Public Class InvoiceV2
    Inherits InvoiceBase

    Public Property Status As eStatus
    Public Property FromCustomerID As Integer
    Public Property ToCustomerID As Integer
    Public Property ToAccountID As Integer
    Public Property PaymentMethods As List(Of InvoicePaymentMethod)
    Public Property Payments As List(Of InvoiceTransaction)
    Public Overloads Property Items As List(Of InvoiceV2Item)

    Public Sub New()
    End Sub
    Public Sub New(FillDefault As Boolean)
        If FillDefault Then
            Me.CreateDate = Now
            Me.DueDate = Now
            Me.ExpirationDate = Now.AddDays(7)

            ToCustomerID = SessionBasket.CurrentVisitor.ActiveCustomer.ID
            ToAccountID = SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.ID

            PaymentMethods = New List(Of InvoicePaymentMethod)
            Payments = New List(Of InvoiceTransaction)
            Items = New List(Of InvoiceV2Item)

            ID = -1
            Status = eStatus.NewAdded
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
            item.Price = RI("amountFiat") / RI("qty")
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
