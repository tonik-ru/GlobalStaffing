Option Strict On

Public Class FinalizationTransaction
    Public Property Id As Integer
    Public Property ParentTransactionId As Integer
    Public Property Status As eFinalizationTrasactionStatus
    Public Property TxId As String
    Public Property CoinCode As String
    Public Property Network As String
    Public Property FinalizationTxId As String
    Public Property FinalizationRawTx As String
    Public Property CreateDate As DateTime
    Public Property UpdateDate As DateTime?
    Public Property TransactionConfirmStatus As eTransactionStatus

    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        Id = r.Field(Of Integer)("id")
        ParentTransactionId = r.Field(Of Integer)("ParentTransactionId")
        Status = r.Field(Of eFinalizationTrasactionStatus)("Status")
        TxId = r.Field(Of String)("TxId")
        CoinCode = r.Field(Of String)("CoinCode")
        Network = r.Field(Of String)("Network")
        FinalizationTxId = r.Field(Of String)("FinalizationTxId")
        FinalizationRawTx = r.Field(Of String)("FinalizationRawTx")
        CreateDate = r.Field(Of DateTime)("CreateDate")
        UpdateDate = r.Field(Of DateTime?)("UpdateDate")
        TransactionConfirmStatus = r.Field(Of eTransactionStatus)("TransactionConfirmStatus")
    End Sub

End Class

Public Enum eFinalizationTrasactionStatus As Byte
    Pending = 1
    Confirmed = 2
    TxSent = 3
    Failed = 4
    Cancelled = 5
End Enum
