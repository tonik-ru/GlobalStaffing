Option Infer On

Public Class BBCoinBook
    Public Property Id As Integer
    Public Property CustomerID As Integer
    Public Property CreateDate As DateTime
    Public Property OpCode As eBBOpCode
    Public Property CoinCode As String
    Public Property Address As String
    Public Property Amount As Decimal?
    Public Property TaskID As Integer?
    Public Property TxID As String
    Public Property opTxID As String
    Public Property UpdateDate As DateTime?
    Public Property ConfirmStatus As eTransactionStatus
    Public Property ParentTransactionID As Integer?
    Public Property RequestID As String


    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        Id = r.Field(Of Int64)("id")
        CustomerID = r.Field(Of Integer)("customerID")
        CreateDate = r.Field(Of DateTime)("createDate")
        OpCode = r.Field(Of Byte)("opCode")
        CoinCode = r.Field(Of String)("coinCode")
        Address = r.Field(Of String)("address")
        Amount = r.Field(Of Decimal?)("amount")
        TaskID = r.Field(Of Integer?)("taskID")
        TxID = r.Field(Of String)("txID")
        UpdateDate = r.Field(Of DateTime?)("updateDate")
        ConfirmStatus = DirectCast(CInt(r.Field(Of Byte)("confirmStatus")), eTransactionStatus)
        ParentTransactionID = r.Field(Of Integer?)("parentTransactionID")
        opTxID = r.Field(Of String)("opTxId")
        RequestID = r.Field(Of String)("requestID")
    End Sub
End Class