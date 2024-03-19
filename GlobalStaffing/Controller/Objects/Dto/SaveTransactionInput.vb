Public Class SaveTransactionInput
    Public Property ID As Integer
    Public Property Speed As eTransferSpeed
    Public Property Cancel As Boolean

    Public Property ChangeNote As Boolean
    Public Property Note As String

    Public Property ChangeInvoice As Boolean
    Public Property ChangeInvoiceID As String

    Public Property ChangeSource As Boolean
    Public Property NewSourceAccountID As Integer

    Public Property ChangeSlippage As Boolean
    Public Property NewSlippage As Decimal
    Public Property NewSlippageMinAmount As Decimal
End Class
