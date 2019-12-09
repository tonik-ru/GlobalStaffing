<Serializable>
Public Class NewTransfer
    Public Property ProfileID As Integer
    Public Property FromCoinCode As String
    Public Property TypeID As Integer
    Public Property Amount As Decimal
    Public Property FrequencyID As Integer
    Public Property InvoiceNumber As String
    Public Property InvoceDate As DateTime
    Public Property PO As String
    Public Property Speed As eTransferSpeed
    Public Property ExecuteDate As DateTime
    Public Property WithdrawInvoiceID As String

    Public Property PrivateInvoice As Invoice
    Public Property PublicInvoice As Invoice
    Public Property SaleInvoice As Invoice
    Public Property InternalInvoice As Invoice  'not used yet

    Public Property ReplenishAmount As Decimal 'used as flag for binance to replanish destination wallet
    Public Property DestinationWallet As String

    Public Sub New()
    End Sub
    Public Sub New(SetDefaults As Boolean)
        If SetDefaults Then
            SaleInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}
            PublicInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}
            PrivateInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}

            If SessionBasket.CurrentVisitor?.ActiveCustomer?.HasPublicInvoice Then
                SaleInvoice.Items.Add(New InvoiceItem)
                PublicInvoice.Items.Add(New InvoiceItem)
            End If
            PrivateInvoice.Items.Add(New InvoiceItem)
        End If
    End Sub

    Public Enum eTransferSpeed
        Normal = 0
        Fast = 1
        VeryFast = 2
        Urgent = 3
    End Enum
End Class
