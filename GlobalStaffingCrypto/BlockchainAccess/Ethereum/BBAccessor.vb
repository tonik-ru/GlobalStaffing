Option Strict On
Imports System.Numerics

Namespace BlockchainAccess.Ethereum
    Public Class BBAccessor
        Inherits EthAccessor
        Implements IBlockchainAccess

        Shared Sub New()
            _nativeCoin = New CryptoCoin() With {.CoinCode = "ETH", .Decimals = 18, .isBBNetwork = True, .Network = "BB", .isCredit = False}
        End Sub

        Public Sub New(bb As bbEth)
            _eth = bb
        End Sub

        Public Overrides Function IsValidCoin(coin As CryptoCoin) As Boolean
            Return coin.isbbEthBlockchain()
        End Function

        Public Overrides Async Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger))
            Dim ret = New Dictionary(Of String, BigInteger) From {
                {"safeLow", New BigInteger(1)},
                {"average", New BigInteger(1)},
                {"fast", New BigInteger(1)},
                {"fastest", New BigInteger(1)}
            }
            Return ret
        End Function


    End Class
End Namespace
