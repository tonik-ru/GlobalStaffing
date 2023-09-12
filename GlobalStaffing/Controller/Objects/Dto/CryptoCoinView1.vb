Public Class CryptoCoinView1
    Public Property coinCode As String
    Public Property bbCoinCode As String
    Public Property coinCodeDisplay As String
    Public Property decimals As Integer
    Public Property network As String
    Public Property isCredit As Boolean
    Public Property displayName As String
    Public Property walletSupported As Boolean

    Public Sub New()
    End Sub

    Public Sub New(C As CryptoCoin)
        coinCode = C.CoinCode
        bbCoinCode = C.bbCoinCode
        coinCodeDisplay = C.CoinCode
        decimals = Math.Max(8, C.Decimals)
        network = C.Network
        isCredit = C.isCredit
        walletSupported = C.walletSupport

        displayName = C.displayName
        coinCodeDisplay = C.coinCodeDisplayName
    End Sub
End Class
