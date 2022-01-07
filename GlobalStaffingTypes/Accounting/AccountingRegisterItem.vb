Option Strict On

<Serializable>
Public Class AccountingRegisterItem
    Public Property Id As Integer
    Public Property Period As DateTime
    Public Property RecorderType As eDocumentType
    Public Property RecorderId As Integer
    Public Property AccountIdDt As Integer
    Public Property AccountIdCt As Integer
    Public Property CustomerIdDt As Integer?
    Public Property CustomerIdCt As Integer?
    Public Property AmountFiat As Double
    Public Property CoinIdDt As Integer?
    Public Property CoinIdCt As Integer?
    Public Property AmountCoinDt As Decimal
    Public Property AmountCoinCt As Decimal
    Public Property Comment As String
    Public Property WalletTypeDt As eWalletType?
    Public Property WalletIdDt As Integer?
    Public Property WalletAddressDt As String
    Public Property WalletTypeCt As eWalletType?
    Public Property WalletIdCt As Integer?
    Public Property WalletAddressCt As String
    Public Property TransferReason As eTransferReason
    Public Property RecorderStep As Integer?

    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        Id = r.Field(Of Integer)("id")
        Period = r.Field(Of DateTime)("period")
        RecorderType = r.Field(Of eDocumentType)("recorderType")
        RecorderId = r.Field(Of Integer)("recorderId")
        AccountIdDt = r.Field(Of Integer)("accountIdDt")
        AccountIdCt = r.Field(Of Integer)("accountIdCt")
        CustomerIdDt = r.Field(Of Integer?)("customerIdDt")
        CustomerIdCt = r.Field(Of Integer?)("customerIdCt")
        AmountFiat = r.Field(Of Decimal)("amountFiat")
        CoinIdDt = r.Field(Of Integer?)("coinIdDt")
        CoinIdCt = r.Field(Of Integer?)("coinIdCt")
        AmountCoinDt = r.Field(Of Decimal)("amountCoinDt")
        AmountCoinCt = r.Field(Of Decimal)("amountCoinCt")
        Comment = r.Field(Of String)("comment")
        WalletTypeDt = r.Field(Of eWalletType?)("walletTypeDt")
        WalletIdDt = r.Field(Of Integer?)("walletIdDt")
        WalletAddressDt = r.Field(Of String)("walletAddressDt")
        WalletTypeCt = r.Field(Of eWalletType?)("walletTypeCt")
        WalletIdCt = r.Field(Of Integer?)("walletIdCt")
        WalletAddressCt = r.Field(Of String)("walletAddressCt")
        TransferReason = r.Field(Of eTransferReason)("transferReason")
        RecorderStep = r.Field(Of Integer?)("recorderStep")
    End Sub
End Class