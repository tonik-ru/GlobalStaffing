Public Class CryptoCoinView1
    Public Property coinCode As String
    Public Property decimals As Integer
    Public Property network As String
    Public Property isCredit As Boolean

    Public Sub New()
    End Sub

    Public Sub New(C As CryptoCoin)
        CoinCode = C.CoinCode
        decimals = Math.Max(8, C.Decimals)
        network = C.Network
        isCredit = C.isCredit
    End Sub
End Class
