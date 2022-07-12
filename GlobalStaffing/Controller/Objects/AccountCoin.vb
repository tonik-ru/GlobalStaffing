<Serializable>
Public Class AccountCoin
    Public Property coinCode As String
    Public Property network As String
    Public Property bbCoinCode As String
    Public Property isCredit As Boolean
    Public Property coinCodeDisplayName As String
    Public Property displayName As String

    Public Sub New()
    End Sub

    Public Sub New(C As CryptoCoin)
        coinCode = C.CoinCode.ToUpper
        network = C.Network.ToUpper
        bbCoinCode = C.bbCoinCode.ToUpper
        isCredit = C.isCredit
        displayName = C.displayName
        coinCodeDisplayName = C.coinCodeDisplayName
    End Sub
End Class
