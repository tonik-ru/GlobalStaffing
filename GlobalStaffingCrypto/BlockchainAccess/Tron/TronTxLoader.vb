Option Strict On
Imports System.Collections.Concurrent
Imports System.Numerics
Imports System.Threading
Imports GlobalStaffingCrypto.Core
Imports Nethereum
Imports Tron.Api.Model

Namespace BlockchainAccess
    Public Class TronTxLoader
        Private _wallet As Tron.Api.Wallet

        Private _knownBlocks As SortedDictionary(Of ULong, CachedItem(Of BlockTransactions)) = New SortedDictionary(Of ULong, CachedItem(Of BlockTransactions))()
        Private _knownBlocksLock As SemaphoreSlim = New SemaphoreSlim(1, 1)
        Private _blockLocks As ConcurrentDictionary(Of ULong, SemaphoreSlim) = New ConcurrentDictionary(Of ULong, SemaphoreSlim)()
        Private _maxBlockCacheAge As TimeSpan = TimeSpan.FromMinutes(15)
        Private _lastCleanupDate As DateTime
        Private _maxBlocksInCache As Integer = 2000
        Private _hsKnownContracts As HashSet(Of String) = New HashSet(Of String)()
        Private _hsKnownAddresses As HashSet(Of String) = New HashSet(Of String)()
        Private _cacheVersion As Integer = 0

        Public Sub New(wallet As Tron.Api.Wallet)
            Me._wallet = wallet
        End Sub

        Public Async Function GetTransactionsByWallet(address As String, Optional limit As Integer = 100, Optional orderAsc As Boolean = False) As Task(Of IEnumerable(Of TxLogInfo))
            Return Await _wallet.GetNativeTransactionsByWallet(address, limit, orderAsc).ConfigureAwait(False)
        End Function

        Public Async Function GetContractTransactionsByWallet(address As String, contractAddress As String, Optional limit As Integer = 100, Optional orderAsc As Boolean = False) As Task(Of IEnumerable(Of TxLogInfo))
            Return Await _wallet.GetTRC20TransactionsByWallet(address, contractAddress, limit, orderAsc).ConfigureAwait(False)
        End Function

        Public Async Function GetTransactions(addresses As String(), contractAddresses As String(), startBlock As ULong, endBlock As ULong) As Task(Of IEnumerable(Of TxLogInfo))
            Dim hsAddresses = If(addresses IsNot Nothing, New HashSet(Of String)(addresses), New HashSet(Of String)())
            Dim hsContracts = If(contractAddresses IsNot Nothing, New HashSet(Of String)(contractAddresses), New HashSet(Of String)())
            'If startBlock < 2 Then
            '    Dim sb = Await bsm.FindStartBlock(startDate).ConfigureAwait(False)
            '    startBlock = CInt(sb)
            'End If

            'if we got some new contractAddresses, purge cache
            Using Await _knownBlocksLock.UseWaitAsync().ConfigureAwait(False)
                Dim needReset = False
                If Not _hsKnownContracts.IsSupersetOf(hsContracts) Then
                    _hsKnownContracts.UnionWith(hsContracts)
                    needReset = True
                End If
                If Not _hsKnownAddresses.IsSupersetOf(hsAddresses) Then
                    _hsKnownAddresses.UnionWith(hsAddresses)
                    needReset = True
                End If

                'if we added addresses or contracts, we clear cache and increment _cacheVersion
                'this is needed to skip adding of blocks that are in the flight right now
                'we can ignore this at all and load full block. not sure what will consume less resources.
                'in second scenario more ram is required
                If needReset Then
                    _knownBlocks.Clear()
                    _cacheVersion += 1
                End If
            End Using

            Dim res = New List(Of TxLogInfo)()

            Dim curBlock = startBlock
            While curBlock <= endBlock
                Dim bti = Await GetFullBlock(curBlock).ConfigureAwait(False)
                res.AddRange(FilterTransactions(hsAddresses, hsContracts, bti))
                curBlock += 1UL
            End While

            CleanupBlocksCache()

            Return res
        End Function

        Public Async Function GetTransactionsWithoutCache(contractAddresses As String(), startBlock As ULong, endBlock As ULong) As Task(Of IEnumerable(Of TxLogInfo))
            Dim hsAddresses = New HashSet(Of String)()
            Dim hsContracts = If(contractAddresses IsNot Nothing, New HashSet(Of String)(contractAddresses), New HashSet(Of String)())

            Dim res = New List(Of TxLogInfo)()
            Dim curBlock = startBlock
            While curBlock <= endBlock
                Dim bti = Await LoadTransactionsInBlock(curBlock).ConfigureAwait(False)
                res.AddRange(FilterTransactions(hsAddresses, hsContracts, bti))
                curBlock += 1UL
            End While

            Return res
        End Function


        Private Function FilterTransactions(addresses As HashSet(Of String), contractAddresses As HashSet(Of String), bti As BlockTransactions) As List(Of TxLogInfo)
            Dim res = bti.Transactions _
                .Where(Function(x) addresses.Count = 0 OrElse addresses.Contains(x.FromAddress) OrElse addresses.Contains(x.ToAddress)) _
                .Where(Function(x) x.ContractAddress Is Nothing OrElse contractAddresses.Contains(x.ContractAddress)) _
                .ToList()
            Return res
        End Function

        Private Async Function GetFullBlock(curBlock As ULong) As Task(Of BlockTransactions)
            Dim locCacheVersion = _cacheVersion
            Dim cbti As CachedItem(Of BlockTransactions) = Nothing
            Using Await _knownBlocksLock.UseWaitAsync().ConfigureAwait(False)
                If _knownBlocks.TryGetValue(curBlock, cbti) Then Return cbti.Value
            End Using

            Dim blockLock = _blockLocks.GetOrAdd(curBlock, Function(x) New SemaphoreSlim(1, 1))
            Using Await blockLock.UseWaitAsync().ConfigureAwait(False)
                Using Await _knownBlocksLock.UseWaitAsync().ConfigureAwait(False)
                    If _knownBlocks.TryGetValue(curBlock, cbti) Then Return cbti.Value
                End Using

                Dim txs = Await LoadTransactionsInBlock(curBlock).ConfigureAwait(False)
                Using Await _knownBlocksLock.UseWaitAsync().ConfigureAwait(False)
                    If locCacheVersion = _cacheVersion Then
                        _knownBlocks.Add(curBlock, New CachedItem(Of BlockTransactions) With {.Value = txs, .InsertDate = DateTime.Now})
                    End If
                End Using

                _blockLocks.TryRemove(curBlock, blockLock)
                Return txs
            End Using
        End Function

        Private Async Function LoadTransactionsInBlock(curBlock As ULong) As Task(Of BlockTransactions)
            Dim res = New BlockTransactions With
            {
                .Transactions = New List(Of TxLogInfo)(),
                .BlockHeight = curBlock
            }

            Dim txs = Await _wallet.GetTRC20Transactions(_hsKnownAddresses, _hsKnownContracts, curBlock).ConfigureAwait(False)
            res.Transactions.AddRange(txs)

            Dim nativeBlockTxs = Await _wallet.GetNativeTransactions(_hsKnownAddresses, curBlock).ConfigureAwait(False)
            res.Transactions.AddRange(nativeBlockTxs.TxLogs)

            res.Timestamp = nativeBlockTxs.BlockDate
            Return res
        End Function

        Private Sub CleanupBlocksCache()
            If _lastCleanupDate.AddMinutes(5) > DateTime.Now Then Return
            Dim blocksToDelete = New List(Of ULong)
            Using _knownBlocksLock.UseWait()
                For Each kvp In _knownBlocks
                    If kvp.Value.InsertDate + _maxBlockCacheAge < DateTime.Now Then blocksToDelete.Add(kvp.Key)
                Next
                For Each k In blocksToDelete
                    _knownBlocks.Remove(k)
                Next

                Dim blocksCountToRemove = Math.Max(0, _knownBlocks.Count - _maxBlocksInCache)
                Dim keys = _knownBlocks.Keys
                For i = 0 To blocksCountToRemove - 1
                    _knownBlocks.Remove(keys(i))
                Next
                _lastCleanupDate = DateTime.Now
            End Using
        End Sub
    End Class
End Namespace