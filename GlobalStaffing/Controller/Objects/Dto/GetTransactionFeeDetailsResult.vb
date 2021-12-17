Public Class GetTransactionFeeDetailsResult
    Public Property fromAmount As Decimal
    Public Property toAmount As Decimal
    Public Property fee As Decimal
    Public Property withdrawLoss As Decimal

    Public Property fees As List(Of TransactionFeeDetail)
    Public Property transactions As List(Of TransactionFeeDetail)
End Class
