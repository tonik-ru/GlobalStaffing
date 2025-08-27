Imports System.Numerics
Imports System.Runtime.CompilerServices
Imports GlobalStaffingCrypto

<Serializable>
Public Class CryptoCoin
    Implements IComparable
    Implements IComparable(Of CryptoCoin)

    Public Const NetworkEth As String = "ETH"
    Public Const NetworkBtc As String = "BTC"
    Public Const NetworkTron As String = "TRX"
    Public Const NetworkStellar As String = "XLM"
    Public Const NetworkWyre As String = "WYRE"
    Public Const NetworkLtc As String = "LTC"
    Public Const NetworkBB As String = "BB"
    Public Const NetworkZil As String = "ZIL"
    Public Const NetworkEtc As String = "ETC"
    Public Const NetworkDoge As String = "DOGE"
    Public Const NetworkKda As String = "KDA"
    Public Const NetworkKas As String = "KAS"
    Public Const NetworkBel As String = "BEL"
    Public Const NetworkLky As String = "LKY"
    Public Const NetworkJkc As String = "JKC"
    Public Const NetworkPep As String = "PEP"
    Public Const NetworkArbitrum As String = "ARBEVM"
    Public Const NetworkShiba As String = "SHIC"

    Private _CoinCode As String
    Public Property ContractAddress As String
    Public Property Decimals As Integer
    Public Property bbCoinCode As String
    Public Property bbContractAddress As String
    Public Property isBBNetwork As Boolean
    Public Property Network As String
    Public Property isCredit As Boolean
    Public Property coinCodeDisplayName As String
    Public Property displayName As String
    Public Property creditCustomerID As Integer
    Public Property preserveWallet As String
    Public Property walletSupport As Boolean
    Public Property isColdStorage As Boolean

    Public Property CoinCode As String
        Get
            Return _CoinCode
        End Get
        Set(value As String)
            _CoinCode = value

            Select Case CoinCode.ToUpper
                Case "BBWCR"
                    displayName = "Credit"
                    coinCodeDisplayName = "WCR"
                Case "BBWCP"
                    displayName = "Coupon"
                    coinCodeDisplayName = "WCP"
                Case Else
                    displayName = _CoinCode
                    coinCodeDisplayName = _CoinCode
            End Select
        End Set
    End Property
    Public Overrides Function ToString() As String
        Return CoinCode & " (" & Network & " blockchain)"
    End Function

    Public Function isEthBlockchain() As Boolean
        Return String.Compare(Network, "eth", True) = 0
    End Function

    Public Function isbbEthBlockchain() As Boolean
        Return String.Compare(Network, "bb", True) = 0
    End Function

    Public Function isBtcBlockchain() As Boolean
        Return String.Compare(Network, "btc", True) = 0
    End Function

    Public Function isMoneroBlockchain() As Boolean
        Return String.Compare(Network, "xmr", True) = 0
    End Function

    Public Function isTronBlockchain() As Boolean
        Return String.Compare(Network, "trx", True) = 0
    End Function

    Public Function isStellarBlockchain() As Boolean
        Return String.Compare(Network, "xlm", True) = 0
    End Function

    Public Function isBinanceBlockchain() As Boolean
        Return String.Compare(Network, "bnb", True) = 0
    End Function
    Public Function isWyreBlockchain() As Boolean
        Return String.Compare(Network, NetworkWyre, True) = 0
    End Function

    Public Function isLtcBlockchain() As Boolean
        Return String.Compare(Network, NetworkLtc, True) = 0
    End Function

    Public Function isZilBlockchain() As Boolean
        Return String.Compare(Network, NetworkZil, True) = 0
    End Function

    Public Function isEtcBlockchain() As Boolean
        Return String.Compare(Network, NetworkEtc, True) = 0
    End Function

    Public Function isDogeBlockchain() As Boolean
        Return String.Compare(Network, NetworkDoge, True) = 0
    End Function

    Public Function isKdaBlockchain() As Boolean
        Return String.Compare(Network, NetworkKda, True) = 0
    End Function

    Public Function isKasBlockchain() As Boolean
        Return String.Compare(Network, NetworkKas, True) = 0
    End Function

    Public Function isBelBlockchain() As Boolean
        Return String.Compare(Network, NetworkBel, True) = 0
    End Function

    Public Function isLkyBlockchain() As Boolean
        Return String.Compare(Network, NetworkLky, True) = 0
    End Function

    Public Function isArbitrumBlockchain() As Boolean
        Return String.Compare(Network, NetworkArbitrum, True) = 0
    End Function

    Public Function isStableCoin() As Boolean
        Select Case CoinCode.ToLower
            Case "usdc", "usdt", "tusd", "pax", "dai", "eurs", "usdk", "busd", "paxg", "bitcny", "gusd", "usds", "bbusdc", "bbusdt", "pyusd", "bbpyusd"
                Return True
            Case Else
                Return False
        End Select

    End Function
    Public Function isUSDCoin() As Boolean
        Select Case CoinCode.ToLower
            Case "usdc", "busd", "gusd", "usds", "bbusdc"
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
            Case "btc", "wbtc"
                Return 8
            Case "eth", "ltc", "paxg"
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

    Public ReadOnly Property IsNative As Boolean
        Get
            Return (CoinCode = NativeCoinCode) AndAlso
                (Not isWyreBlockchain()) AndAlso
                (Not isbbEthBlockchain())
        End Get
    End Property

    Public ReadOnly Property NativeCoinCode As String
        Get
            If isEthBlockchain() Then Return "ETH"
            If isBtcBlockchain() Then Return "BTC"
            If isTronBlockchain() Then Return "TRX"
            If isLtcBlockchain() Then Return "LTC"
            If isZilBlockchain() Then Return "ZIL"
            If isEtcBlockchain() Then Return "ETC"
            If isDogeBlockchain() Then Return "DOGE"
            If isKdaBlockchain() Then Return "KDA"
            If isKasBlockchain() Then Return "KAS"
            If isbbEthBlockchain() Then Return "BB"
            If isBelBlockchain() Then Return "BEL"
            If isArbitrumBlockchain() Then Return "ETH"
            Return Network
            Return Nothing
        End Get
    End Property

    Public Function Clone() As CryptoCoin
        Dim r = New CryptoCoin With
        {
            .bbCoinCode = bbCoinCode,
            .bbContractAddress = bbContractAddress,
            .CoinCode = CoinCode,
            .ContractAddress = ContractAddress,
            .Decimals = Decimals,
            .isBBNetwork = isBBNetwork,
            .Network = Network,
            .isCredit = isCredit,
            .creditCustomerID = creditCustomerID,
            .isColdStorage = isColdStorage
        }
        Return r
    End Function

    Public Function AmountToDecimal(biAmount As BigInteger) As Decimal
        If CoinCode.ToUpper = "PEPE" AndAlso Network.ToUpper = "ETH" Then
            Return biAmount / New BigInteger(1000000000000000000D) ' /1e18
        Else
            Return CDec(biAmount)
        End If
    End Function

    Public Function AmountToBigInteger(decAmount As Decimal) As BigInteger
        If CoinCode.ToUpper = "PEPE" AndAlso Network.ToUpper = "ETH" Then
            Return New BigInteger(decAmount) * New BigInteger(1000000000000000000D) ' /1e18
        Else
            Return New BigInteger(decAmount)
        End If

    End Function
End Class

Public Module extListOfCryptoCoin

    <Extension()>
    Public Function FindCoin(L As List(Of CryptoCoin), coinCode As String, network As String) As CryptoCoin
        Return L.FirstOrDefault(Function(x) x.CoinCode.ToLower = coinCode.ToLower AndAlso (String.IsNullOrEmpty(network) OrElse x.Network.ToLower = network.ToLower))
    End Function

    <Extension()>
    Public Function FindCoin(L As List(Of CryptoCoin), coinCode As String) As CryptoCoin
        Return L.FirstOrDefault(Function(x) x.CoinCode.ToLower = coinCode.ToLower)
    End Function
End Module