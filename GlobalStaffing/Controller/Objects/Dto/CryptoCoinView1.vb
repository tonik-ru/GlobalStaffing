Public Class CryptoCoinView1
    Public Property coinCode As String
    Public Property decimals As Integer
    Public Property network As String

    Public Sub New()
    End Sub

    Public Sub New(C As CryptoCoin)
        CoinCode = C.CoinCode
        Decimals = C.Decimals
        Network = C.Network
    End Sub
End Class
