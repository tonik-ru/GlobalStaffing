<Serializable>
Public Class WalletBalance
    Public Property availableFiat As Decimal
    Public Property availableCoin As Decimal
    Public Property waitingTransaction As Decimal
    Public Property interestFiatPending As Decimal
    Public Property Earned As Decimal

    Public Property WalletAddress As String
    Public Property CoinCode As String

    Public Property Dt As DateTime

    Public Property Total As Decimal 'for saving investment
End Class
