Public Class TransactionViewDash
    Inherits TransactionViewBase

    Public Property displayName As String
    Public Property displayAmountFiat As Decimal
    Public Property displayAmountCoin As String
    Public Property cancelling As Boolean
    Public Property completting As Boolean

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        MyBase.New(R)

        If description <> name AndAlso outgoing Then
            displayName = $"{name} {description}"
        Else
            displayName = name
        End If

        If outgoing Then
            displayAmountFiat = fromAmountFiat * -1
        Else
            displayAmountFiat = toAmountFiat
        End If

        If outgoing AndAlso fromAmount = -100 Then
            displayAmountCoin = $"DUST {fromCoinCode}"
        ElseIf outgoing Then
            displayAmountCoin = $"-{fromAmount} {fromCoinCode}"
        Else
            displayAmountCoin = $"{toAmount} {toCoinCode}"
        End If

        Dim finished As Boolean = (confirmStatus = eTransactionStatus.Complete OrElse confirmStatus = eTransactionStatus.Cancelled)
        cancelling = (Common.ConvertInteger(R("cancelBy")) > 0 AndAlso Not finished)
        completting = (confirmStatus = eTransactionStatus.Processing OrElse confirmStatus = eTransactionStatus.SentToDestination)
    End Sub
End Class
