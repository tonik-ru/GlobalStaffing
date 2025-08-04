Imports Nethereum.RPC.Eth.DTOs

Public Class SendTxLogRecord
    Public Property tx As TransactionInput
    Public Property txID As String
    Public Property err As String
    Public Property nonceDetails As String
    Public Property gasDetails As String
    Public Property maxFeePerGas As String
    Public Property maxPriorityFeePerGas As String
    Public Property rawTx As String
End Class
