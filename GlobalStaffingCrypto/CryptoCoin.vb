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

    Public ReadOnly Property Blockchain As ExchangeService.Blockchain
        Get
            If isBtcBlockchain() Then Return ExchangeService.Blockchain.BTC
            If isbbEthBlockchain() Then Return ExchangeService.Blockchain.BBMainNet
            If isEthBlockchain() Then Return ExchangeService.Blockchain.EthereumMainnet
            If isMoneroBlockchain() Then Return ExchangeService.Blockchain.Monero
            If isTronBlockchain() Then Return ExchangeService.Blockchain.Tron
            'If isStellarBlockchain() Then Return ExchangeService.Blockchain.Stellar 
            Return ExchangeService.Blockchain.None
        End Get
    End Property

    Public ReadOnly Property IsNative As Boolean
        Get
            Return ((CoinCode = "ETH" AndAlso isEthBlockchain()) OrElse
                (CoinCode = "BTC" AndAlso isBtcBlockchain()) OrElse
                (CoinCode = "TRX" AndAlso isTronBlockchain()) OrElse
                (CoinCode = "LTC" AndAlso isLtcBlockchain()) OrElse
                (CoinCode = "ZIL" AndAlso isZilBlockchain()) OrElse
                (CoinCode = "ETC" AndAlso isEtcBlockchain())) AndAlso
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
            'If isbbEthBlockchain() Then Return "???"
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
            .creditCustomerID = creditCustomerID
        }
        Return r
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