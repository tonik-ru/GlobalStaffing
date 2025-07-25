Public Class InvestRawTransactions
    Public Property ExpectedTransactionsCount As Integer
    Public Property InvestId As String
    Public Property Transactions As IList(Of GlobalStaffingCrypto.ExchangeTaskResult.TransactionInfo)
    Public Property Status As GlobalStaffingCrypto.ExchangeService.ExchangeTaskState
    Public Property lastError As String
    Public Property FromAmount As Decimal
    Public Property ToAmount As Decimal
End Class
