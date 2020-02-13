Public Class CryptoCoin
    Public Property CoinCode As String
    Public Property ContractAddress As String
    Public Property Decimals As Integer

    Public Overrides Function ToString() As String
        Return CoinCode
    End Function

    Public Function isEthBlockchain() As Boolean
        Select Case CoinCode.ToLower
            Case "btc"
                Return False
            Case Else
                Return True
        End Select
    End Function

    Public Function isBtcBlockchain() As Boolean
        Select Case CoinCode.ToLower
            Case "btc"
                Return True
            Case Else
                Return False
        End Select
    End Function

    Public Function isStableCoin() As Boolean
        Select Case CoinCode.ToLower
            Case "usdc", "usdt", "tusd", "pax", "dai", "eurs", "usdk", "busd", "paxg", "bitcny", "gusd", "usds"
                Return True
            Case Else
                Return False
        End Select

    End Function
End Class
