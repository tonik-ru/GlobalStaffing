Option Strict On

Public Class StateDurationCheckRule
    Public Property Id As Integer
    Public Property ConfirmStatus As eTransactionStatus
    Public Property MinExchangeState As Integer
    Public Property MaxExchangeState As Integer
    Public Property TokenId As Integer?
    Public Property MaxStateDurationSeconds As Integer
    Public Property IsActive As Boolean
    Public Property ExchangeId As Integer?

    Public Sub New(r As DataRow)
        Id = r.Field(Of Integer)("id")
        ConfirmStatus = CType(r.Field(Of Integer)("confirmStatus"), eTransactionStatus)
        MinExchangeState = r.Field(Of Integer)("minExchangeState")
        MaxExchangeState = r.Field(Of Integer)("maxExchangeState")
        TokenId = r.Field(Of Integer?)("tokenId")
        MaxStateDurationSeconds = r.Field(Of Integer)("maxStateDurationSeconds")
        IsActive = r.Field(Of Boolean)("isActive")
        ExchangeId = r.Field(Of Integer?)("ExchangeId")
    End Sub

End Class
