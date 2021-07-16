Imports GlobalStaffingCrypto

<Serializable>
Public Class CryptoCoin
    Implements IComparable
    Implements IComparable(Of CryptoCoin)

    Public Property CoinCode As String
    Public Property ContractAddress As String
    Public Property Decimals As Integer
    Public Property bbCoinCode As String
    Public Property bbContractAddress As String
    Public Property isBBNetwork As Boolean

    Public Overrides Function ToString() As String
        Return CoinCode & " (" & If(isBBNetwork, "BB blockchain", If(isBtcBlockchain(), "BTC blockchain", "ETH blockchain")) & ")"
    End Function

    Public Function isEthBlockchain() As Boolean
        If CoinCode.ToLower() = "btc" Then Return False
        If isBBNetwork Then Return False
        Return True
    End Function

    Public Function isbbEthBlockchain() As Boolean
        Return isBBNetwork
    End Function

    Public Function isBtcBlockchain() As Boolean
        If isBBNetwork Then Return False
        Select Case CoinCode.ToLower
            Case "btc"
                Return True
            Case Else
                Return False
        End Select
    End Function

    Public Function isStableCoin() As Boolean
        Select Case CoinCode.ToLower
            Case "usdc", "usdt", "tusd", "pax", "dai", "eurs", "usdk", "busd", "paxg", "bitcny", "gusd", "usds", "bbusdc", "bbusdt"
                Return True
            Case Else
                Return False
        End Select

    End Function
    Public Function isUSDCoin() As Boolean
        Select Case CoinCode.ToLower
            Case "usdc", "eurs", "busd", "gusd", "usds", "bbusdc"
                Return True
            Case Else
                Return False
        End Select

    End Function

    Public Function isFiat() As Boolean
        Select Case CoinCode.ToLower
            Case "usd", "eur", "gbp"
                Return True
            Case Else
                Return False
        End Select
    End Function

    Public Shared Function RoundingDigits(CoinCode As String) As Integer
        Select Case CoinCode.ToLower
            Case "btc"
                Return 8
            Case "eth"
                Return 6
            Case Else
                Return 2
        End Select
    End Function

    Public Function RoundingDigits() As Integer
        Return RoundingDigits(Me.CoinCode)
    End Function

    Public Function CompareTo(obj As Object) As Integer Implements IComparable.CompareTo
        Return String.Compare(CoinCode, CType(obj, CryptoCoin).CoinCode)
    End Function

    Public Function CompareTo(other As CryptoCoin) As Integer Implements IComparable(Of CryptoCoin).CompareTo
        Return String.Compare(CoinCode, other.CoinCode)
    End Function
End Class
