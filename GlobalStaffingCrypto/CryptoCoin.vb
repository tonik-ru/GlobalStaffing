Public Class CryptoCoin
    Public Property CoinCode As String
    Public Property ContractAddress As String
    Public Property Decimals As Integer

    Public Overrides Function ToString() As String
        Return CoinCode
    End Function
End Class
