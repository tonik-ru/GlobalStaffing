Imports GlobalStaffingCrypto

Public Class InvestRawTransactions
    Public Property ExpectedTransactionsCount As Integer
    Public Property InvestId As String
    Public Property Transactions As IList(Of GlobalStaffingCrypto.ExchangeTaskResult.TransactionInfo)
    Public Property Status As GlobalStaffingCrypto.ExchangeService.ExchangeTaskState
    Public Property lastError As String
    Public Property FromAmount As Decimal
    Public Property ToAmount As Decimal
    Public Property ExpectedActions As List(Of TxKeyDataInfo)
    Public Property Fees As List(Of ExchangeService.Fee)
End Class


Public Class TxKeyDataInfo
    Public Property TxKey As String
    Public Property InfoDataStr As String
End Class