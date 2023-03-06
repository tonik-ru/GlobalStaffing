<Serializable>
Public Class ReserveConversionAmount
    Public Property PoolId As Integer
    Public Property AmountCoin As Decimal
    Public Property TokenId As Integer
    Public Property RequestTransactionId As Integer
    Public Property IsFinished As Boolean
    Public Property WalletId As Integer
    Public Property CreateDate As DateTime
    Public Property UsedMasterWallet As Boolean
End Class
