Option Strict On
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffingCrypto.Core.Cache
Imports GlobalStaffingCrypto.Services
Imports Nethereum.Contracts.MessageEncodingServices
Imports Nethereum.Hex.HexConvertors.Extensions
Imports Nethereum.Hex.HexTypes
Imports Nethereum.JsonRpc.Client
Imports Nethereum.RPC.Eth.Blocks
Imports Nethereum.RPC.Eth.DTOs
Imports Nethereum.RPC.Eth.Filters
Imports Nethereum.Web3
Imports Nethereum.Web3.Accounts
Imports Org.BouncyCastle.Asn1
Imports System.Net
Imports System.Numerics
Imports System.Threading
Imports Tron.Api.Model

Public Class ArbEth
    Inherits EthBase

    Protected Shared _cache As ICache
    Protected ReadOnly _blockCachePeriod As TimeSpan = TimeSpan.FromMinutes(1)
    Protected ReadOnly _batchSize As Integer = 100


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

        _cache = ServiceFactory.GetMemoryCache()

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

    Protected Async Function FetchTokenBlocksBatchFromNodeAsync(blockNumbers As List(Of BigInteger)) As Task(Of IDictionary(Of BigInteger, FilterLog()))
        Dim client = web3.Client

        Dim batch = New RpcRequestResponseBatch()

        For i As Integer = 0 To blockNumbers.Count - 1
            Dim blockParam = New BlockParameter(blockNumbers(i).ToHexBigInteger())
            Dim filter As New NewFilterInput With {
                .FromBlock = blockParam,
                .ToBlock = blockParam,
                .Topics = New String() {"0xddf252ad1be2c89b69c2b068fc378daa952ba7f163c4a11628f55a4df523b3ef"}
            }

            Dim rpcRequest = web3.Eth.Filters.GetLogs.BuildRequest(filter, blockNumbers(i))
            Dim batchItem As New RpcRequestResponseBatchItem(Of EthGetLogs, FilterLog())(TryCast(web3.Eth.Filters.GetLogs, EthGetLogs), rpcRequest)
            batch.BatchItems.Add(batchItem)
        Next

        Await client.SendBatchRequestAsync(batch).ConfigureAwait(False)

        Return batch.BatchItems.ToDictionary(Function(x) CType(x.RpcRequestMessage.Id, BigInteger), Function(x) TryCast(x, RpcRequestResponseBatchItem(Of EthGetLogs, FilterLog())).Response)
    End Function


    Protected Async Function FetchCoinBlocksBatchFromNodeAsync(blockNumbers As List(Of BigInteger)) As Task(Of IDictionary(Of BigInteger, BlockWithTransactions))
        Dim client = web3.Client

        Dim batch = New RpcRequestResponseBatch()

        For i As Integer = 0 To blockNumbers.Count - 1
            Dim blockParam = New BlockParameter(blockNumbers(i).ToHexBigInteger())

            Dim rpcRequest = web3.Eth.Blocks.GetBlockWithTransactionsByNumber.BuildRequest(blockParam, blockNumbers(i))
            Dim batchItem As New RpcRequestResponseBatchItem(Of EthGetBlockWithTransactionsByNumber, BlockWithTransactions)(TryCast(web3.Eth.Blocks.GetBlockWithTransactionsByNumber, EthGetBlockWithTransactionsByNumber), rpcRequest)
            batch.BatchItems.Add(batchItem)
        Next

        Await client.SendBatchRequestAsync(batch).ConfigureAwait(False)

        Return batch.BatchItems.ToDictionary(Function(x) CType(x.RpcRequestMessage.Id, BigInteger), Function(x) TryCast(x, RpcRequestResponseBatchItem(Of EthGetBlockWithTransactionsByNumber, BlockWithTransactions)).Response)
    End Function

    Private Function GetBatchBlockNums(blockNum As BigInteger) As List(Of BigInteger)
        Dim blockNumbers As New List(Of BigInteger)
        For i As BigInteger = blockNum To CULng(blockNum + _batchSize - 1)
            blockNumbers.Add(i)
        Next

        Return blockNumbers
    End Function

    Private Function GetCacheKey(blockNum As BigInteger, prefix As String) As String
        Return $"{prefix}-{blockNum}"
    End Function

    Private Shared ReadOnly _processingCoinLock As New SemaphoreSlim(1, 1)
    Private Shared ReadOnly _processingTokenLock As New SemaphoreSlim(1, 1)
    Protected Async Function GetCachedDataFromNodeAsync(Of T)(blockNum As BigInteger, fetchFunc As Func(Of List(Of BigInteger), Task(Of IDictionary(Of BigInteger, T))), processingsLock As SemaphoreSlim, keyPrefix As String) As Task(Of T)
        Dim res As T = Nothing
        Dim blockKey = GetCacheKey(blockNum, keyPrefix)
        Dim cachedValue As Object = Nothing
        If _cache.TryGetValue(blockKey, cachedValue) Then
            Dim blockTask = TryCast(cachedValue, Task(Of T))
            res = Await blockTask.ConfigureAwait(False)
            If res IsNot Nothing Then
                Return res
            Else
                _cache.Remove(blockKey)
            End If
        End If

        Dim resultTask As Task(Of T) = Nothing
        Dim blocksRange = GetBatchBlockNums(blockNum)
        Await processingsLock.WaitAsync().ConfigureAwait(False)
        Try
            For i As Integer = blocksRange.Count - 1 To 0 Step -1
                If _cache.TryGetValue(GetCacheKey(blocksRange(i), keyPrefix), cachedValue) Then
                    If (blocksRange(i) = blockNum) Then
                        resultTask = TryCast(cachedValue, Task(Of T))
                        Exit For
                    End If
                    blocksRange.RemoveAt(i)
                End If
            Next

            If resultTask Is Nothing Then
                Dim batchTask = fetchFunc(blocksRange)

                For Each block In blocksRange
                    Dim task = _cache.GetOrCreate(GetCacheKey(block, keyPrefix),
                    Function()
                        Return batchTask.ContinueWith(
                            Function(tsk)
                                If tsk.IsFaulted OrElse tsk.IsCanceled OrElse Not tsk.Result.ContainsKey(block) Then
                                    Return Nothing
                                End If
                                Return tsk.Result(block)

                            End Function,
                            TaskContinuationOptions.ExecuteSynchronously)
                    End Function,
                    _blockCachePeriod)
                    If block = blockNum Then resultTask = task
                Next
            End If
        Finally
            processingsLock.Release()
        End Try

        res = Await resultTask.ConfigureAwait(False)
        If res Is Nothing Then
            _cache.Remove(blockKey)
        End If
        Return res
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

    Private Function GetBlockWithTransactions(blockNum As BigInteger) As Task(Of BlockWithTransactions)
        Return GetCachedDataFromNodeAsync(blockNum, Function(x) FetchCoinBlocksBatchFromNodeAsync(x), _processingCoinLock, "arbCoinBlock")
    End Function

    Private Function GetBlockWithLogs(blockNum As BigInteger) As Task(Of FilterLog())
        Return GetCachedDataFromNodeAsync(blockNum, Function(x) FetchTokenBlocksBatchFromNodeAsync(x), _processingTokenLock, "arbTokenBlock")
    End Function

    Public Overrides Async Function GetBlockTransactionsFromNodeAsync(coins As List(Of CryptoCoin), startBlock As ULong, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent))
        If startBlock <> endBlock Then Throw New ArgumentException($"StartBlock != EndBlock")

        Dim res = New List(Of TransferEvent)()
        Dim r1 = Await GetBlockWithTransactions(startBlock).ConfigureAwait(False)
        If r1 Is Nothing Then Throw New NodeNotReadyException()

        Dim nativeCoin = coins.FirstOrDefault(Function(x) x.IsNative)

        If nativeCoin IsNot Nothing Then
            For Each T In r1.Transactions
                If T.Value.Value.IsZero Then Continue For

                Dim amount As Decimal
                Try
                    amount = CDec(T.Value.Value)
                Catch ex As OverflowException
                    amount = Decimal.MaxValue
                End Try

                Dim ev As New TransferEvent With {
                    .Amount = amount,
                    .BlockDate = Utils.TimeHelper.ConvertFromUnixSeconds(CLng(r1.Timestamp.Value)).ToLocalTime(),
                    .BlockNumber = r1.Number,
                    .BlockHash = T.BlockHash,
                    .Coin = nativeCoin,
                    .From = T.From,
                    .[To] = T.To,
                    .TxID = T.TransactionHash,
                    .GasLimit = T.Gas,
                    .GasPrice = T.GasPrice,
                    .Nonce = T.Nonce,
                    .LogIndex = 0
                    }
                res.Add(ev)
            Next
        End If

        Dim logs = Await GetBlockWithLogs(startBlock).ConfigureAwait(False)
        For Each L In logs
            Dim coin = coins.FirstOrDefault(Function(x) String.Compare(x.ContractAddress, L.Address, True) = 0)
            If coin Is Nothing Then Continue For

            Dim tx = r1.Transactions.FirstOrDefault(Function(x) x.TransactionHash = L.TransactionHash)
            If tx Is Nothing Then Continue For 'this should not happen

            Dim ev As New TransferEvent With {
                        .Amount = coin.AmountToDecimal(L.Data.HexToBigInteger(False)),
                        .BlockDate = Utils.TimeHelper.ConvertFromUnixSeconds(CLng(r1.Timestamp.Value)).ToLocalTime(),
                        .BlockNumber = r1.Number,
                        .BlockHash = r1.BlockHash,
                        .Coin = coin,
                        .From = NormalizeAddress($"{L.Topics(1)}"),
                        .[To] = NormalizeAddress($"{L.Topics(2)}"),
                        .TxID = L.TransactionHash,
                        .GasLimit = tx.Gas,
                        .GasPrice = tx.GasPrice,
                        .Nonce = tx.Nonce,
                        .LogIndex = CInt(L.LogIndex.Value)
                        }
            res.Add(ev)
        Next

        Return res
    End Function
End Class