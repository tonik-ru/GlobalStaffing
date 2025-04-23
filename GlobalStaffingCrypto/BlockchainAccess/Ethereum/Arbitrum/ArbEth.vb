Option Strict On
Imports GlobalStaffingCrypto.Core
Imports Nethereum.Contracts.MessageEncodingServices
Imports Nethereum.Hex.HexConvertors.Extensions
Imports Nethereum.Hex.HexTypes
Imports Nethereum.RPC.Eth.DTOs
Imports Nethereum.Web3
Imports Nethereum.Web3.Accounts
Imports Org.BouncyCastle.Asn1
Imports System.Net
Imports System.Numerics
Imports Tron.Api.Model

Public Class ArbEth
    Inherits EthBase

    Sub New()
        _nativeCoin = New CryptoCoin() With {.CoinCode = "ETH", .Decimals = 18, .Network = "ARBEVM"}

        Dim reader = New System.Configuration.AppSettingsReader()

        Url = reader.GetValue("ArbUrl", "http://66.216.18.211:8547")

        blockRemoveDates = New Dictionary(Of BigInteger, Date)
        blockDates = New Dictionary(Of BigInteger, Date)
        _RecommendedGasPrice("safeLow") = 100000000
        defaultGasSpeed = "safeLow"

        web3 = New Web3(Url, Nothing, AuthenticationHeader)
        network = "ARBEVM"
        _supportsEIP1559 = True
    End Sub

    Protected Overrides Function GetExplorerURL(walletAddress As String) As String
        Return $"https://arbiscan.io/address/{walletAddress}"
    End Function

    Public Overrides Async Function GetNodeLastBlockAsync() As Task(Of ULong)
        If lastBlockDate.AddSeconds(5) > Now Then
            Return lastBlockValue
        End If

        Using Await lastBlockLock.UseWaitAsync().ConfigureAwait(False)
            If lastBlockDate.AddSeconds(5) > Now Then
                Return lastBlockValue
            End If

            Dim lb = Await web3.Eth.Blocks.GetBlockNumber.SendRequestAsync().ConfigureAwait(False)
            lastBlockValue = CULng(lb.Value)
            lastBlockDate = Now
        End Using

        Return lastBlockValue
    End Function

    'for Arbitrum we do not need MaxPriorityFeePerGas
    Public Overrides Async Function GetGasPrices1559() As Task(Of FeeSuggestion1559)
        Dim res = Await MyBase.GetGasPrices1559().ConfigureAwait(False)
        For Each k In res.MaxPriorityFeePerGas.Keys.ToList()
            res.MaxPriorityFeePerGas(k) = 0
        Next
        Return res
    End Function

    Public Overrides Async Function GetGasPrices() As Task(Of Dictionary(Of String, BigInteger))
        Dim ret = New Dictionary(Of String, BigInteger)
        Try
            Dim lb = Await web3.Eth.Blocks.GetBlockNumber().SendRequestAsync().ConfigureAwait(False)
            Dim hist = Await web3.Eth.FeeHistory.SendRequestAsync(New HexBigInteger(1), New BlockParameter(lb)).ConfigureAwait(False)

            ret.Add("safeLow", New BigInteger(Math.Max(CDec(hist.BaseFeePerGas(1).Value), 1D)))
            ret.Add("average", New BigInteger(Math.Max(CDec(hist.BaseFeePerGas(1).Value), 1D)))
            ret.Add("fast", New BigInteger(Math.Max(CDec(hist.BaseFeePerGas(1).Value), 1D)))
            ret.Add("fastest", New BigInteger(Math.Max(CDec(hist.BaseFeePerGas(1).Value), 1D)))
        Catch ex As Exception
            Throw New Exception("Error on getting fee per gas", ex)
        End Try

        Return ret
    End Function

    Friend Overrides Async Function GetBlockInfo(blockNum As BigInteger, blockHash As String) As Task(Of BlockInfo)
        Dim b As BlockWithTransactions
        If Not String.IsNullOrEmpty(blockHash) Then
            b = Await web3.Eth.Blocks.GetBlockWithTransactionsByHash.SendRequestAsync(blockHash).ConfigureAwait(False)
        Else
            b = Await GetBlockWithTransactions(blockNum).ConfigureAwait(False)
        End If
        If b Is Nothing Then Return Nothing
        Dim ret = New BlockInfo With {
                .BlockDate = TimeZoneInfo.ConvertTime(#1/1/1970#.AddSeconds(CDbl(b.Timestamp.Value)), TimeZoneInfo.Utc, TimeZoneInfo.Local),
                .BlockHash = b.BlockHash,
                .ParentBlockHashes = {b.ParentHash}.ToList,
                .BlockNum = b.Number.Value
                }
        Return ret
    End Function
End Class
