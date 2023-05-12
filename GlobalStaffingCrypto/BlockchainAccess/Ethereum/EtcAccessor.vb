Option Strict On
Imports System.Numerics
Imports Nethereum.Hex.HexTypes
Imports Nethereum.RPC.Eth.DTOs

Namespace BlockchainAccess.Ethereum
    Public Class EtcAccessor
        Inherits EthAccessor
        Implements IBlockchainAccess

        Shared Sub New()
            _nativeCoin = New CryptoCoin With {.CoinCode = "ETC", .Decimals = 18, .Network = "ETC"}
        End Sub

        Public Sub New(etc As EtcEth)
            _eth = etc
        End Sub

        Public Overrides Function IsValidCoin(coin As CryptoCoin) As Boolean
            Return coin.isEtcBlockchain()
        End Function

        'override and use GetGasPrice instead, because feeHistory returns 0
        Public Overrides Async Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger))
            Dim tmp = Await _eth.GetGasPrice().ConfigureAwait(False)

            Dim ret = New Dictionary(Of String, BigInteger)
            Dim baseFee = CDec(tmp)

            ret.Add("safeLow", New BigInteger(Math.Max(CDec(Math.Round(baseFee / 100000000.0) * 90000000.0), 1D)))
            ret.Add("average", New BigInteger(baseFee))
            ret.Add("fast", New BigInteger(Math.Max(CDec(Math.Round(baseFee / 100000000.0) * 110000000.0), 1D)))
            ret.Add("fastest", New BigInteger(Math.Max(CDec(Math.Round(baseFee / 100000000.0) * 120000000.0), 1D)))
            Return ret
        End Function

    End Class
End Namespace