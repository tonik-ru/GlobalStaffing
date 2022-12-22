Option Strict On

Namespace CustClosing
    Public Class CustomerClosingDetails
        Public Property Id As Integer
        Public Property CustomerClosingId As Integer
        Public Property AmountCoin As Decimal
        Public Property AmountFiat As Decimal
        Public Property WithdrawalAddress As String
        Public Property TransactionId As Integer?
        Public Property BalanceAmountCoin As Decimal
        Public Property BalanceAmountFiat As Decimal
        Public Property CustomerAppId As Integer

        Public Sub New()

        End Sub

        Public Sub New(r As DataRow)
            Id = r.Field(Of Integer)("Id")
            CustomerClosingId = r.Field(Of Integer)("CustomerClosingId")
            AmountCoin = r.Field(Of Decimal)("AmountCoin")
            AmountFiat = r.Field(Of Decimal)("AmountFiat")
            WithdrawalAddress = r.Field(Of String)("WithdrawalAddress")
            TransactionId = r.Field(Of Integer?)("TransactionId")
            BalanceAmountCoin = r.Field(Of Decimal)("BalanceAmountCoin")
            BalanceAmountFiat = r.Field(Of Decimal)("BalanceAmountFiat")
            CustomerAppId = r.Field(Of Integer)("CustomerAppId")
        End Sub
    End Class
End Namespace