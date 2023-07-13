Option Strict On

Public Class ConsolidationTransaction
    Public Property Id As Integer
    Public Property TransactionId As Integer
    Public Property ReserveId As Integer
    Public Property Txid As String
    Public Property FromCoinCode As String
    Public Property FromWallet As String
    Public Property FromWalletId As Integer
    Public Property ToCoinCode As String
    Public Property ToWallet As String
    Public Property ToWalletId As Integer?
    Public Property Network As String
    Public Property Amount As Decimal
    Public Property CreateDate As DateTime
    Public Property FinishDate As DateTime?
    Public Property ConfirmStatus As eTransactionStatus
    Public Property CustomerReserveRuleId As Integer?
    Public Property CustomerId As Integer
    Public Property FeeAmountFiat As Decimal
    Public Property ConfirmDate As DateTime?
    Public Property TransferReason As Integer
    Public Property DestinationProfileId As Integer?
    Public Sub New(r As DataRow)
        Id = r.Field(Of Integer)("id")
        TransactionId = r.Field(Of Integer)("transactionId")
        ReserveId = r.Field(Of Integer)("reserveId")
        Txid = r.Field(Of String)("txid")
        FromCoinCode = r.Field(Of String)("fromCoinCode")
        FromWallet = r.Field(Of String)("fromWallet")
        FromWalletId = r.Field(Of Integer)("fromWalletId")
        ToCoinCode = r.Field(Of String)("toCoinCode")
        ToWallet = r.Field(Of String)("toWallet")
        ToWalletId = r.Field(Of Integer?)("toWalletId")
        Network = r.Field(Of String)("network")
        Amount = r.Field(Of Decimal)("amount")
        CreateDate = r.Field(Of DateTime)("createDate")
        FinishDate = r.Field(Of DateTime?)("finishDate")
        ConfirmStatus = r.Field(Of eTransactionStatus)("ConfirmStatus")
        CustomerReserveRuleId = r.Field(Of Integer?)("customerReserveRuleId")
        CustomerId = r.Field(Of Integer)("customerId")
        FeeAmountFiat = r.Field(Of Decimal)("feeAmountFiat")
        ConfirmDate = r.Field(Of DateTime?)("confirmDate")
        TransferReason = r.Field(Of Integer)("TransferReason")
        DestinationProfileId = r.Field(Of Integer?)("destinationProfileId")
    End Sub
End Class