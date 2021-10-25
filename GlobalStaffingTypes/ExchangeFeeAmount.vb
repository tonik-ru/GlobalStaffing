Option Strict On

Public Class ExchangeFeeAmount
    Public Property TypeId As eExchangeFeeType
    Public Property Amount As Decimal

    Public Sub New(r As DataRow)
        TypeId = r.Field(Of eExchangeFeeType)("TypeId")
        Amount = r.Field(Of Decimal)("Amount")
    End Sub
End Class


Public Enum eExchangeFeeType
    Network = 1
    Conversion = 2
    Withdrawal = 3
    ReplenishmentWithdrawal = 4
    Change = 5
End Enum