Option Strict On
Imports System.Numerics
Imports Nethereum.Hex.HexTypes
Imports Nethereum.RPC.Eth.DTOs

Namespace BlockchainAccess.Ethereum.Arbitrum
    Public Class ArbAccessor
        Inherits EthAccessor
        Implements IBlockchainAccess

        Public Sub New(eth As ArbEth)
            _nativeCoin = New CryptoCoin With {.CoinCode = "ETH", .Decimals = 18, .Network = "ARBEVM"}
            _eth = eth
        End Sub

        Public Overrides Function IsValidCoin(coin As CryptoCoin) As Boolean
            Return coin.Network = _nativeCoin.Network
        End Function

        ''override and use GetGasPrice instead, because feeHistory returns 0
        'Public Overrides Async Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger))
        '    Dim tmp = Await _eth.GetGasPrice().ConfigureAwait(False)

        '    Dim ret = New Dictionary(Of String, BigInteger)
        '    Dim baseFee = CDec(tmp)

        '    ret.Add("safeLow", New BigInteger(Math.Max(CDec(Math.Round(baseFee / 100000000.0) * 90000000.0), 1D)))
        '    ret.Add("average", New BigInteger(baseFee))
        '    ret.Add("fast", New BigInteger(Math.Max(CDec(Math.Round(baseFee / 100000000.0) * 110000000.0), 1D)))
        '    ret.Add("fastest", New BigInteger(Math.Max(CDec(Math.Round(baseFee / 100000000.0) * 120000000.0), 1D)))
        '    Return ret
        'End Function

        Public Overrides Function GetBlockTransactionsAsync(coins As List(Of CryptoCoin), startBlock As ULong, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent))
            Return _eth.GetBlockTransactionsFromNodeAsync(coins, startBlock, endBlock, getIncoming, getOutgoing)
        End Function
    End Class
End Namespace