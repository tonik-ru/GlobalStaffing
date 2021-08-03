Option Strict On
Imports System.Collections.Concurrent
Imports System.Numerics
Imports System.Threading
Imports GlobalStaffingCrypto.Core
Imports Tron.Api.Model

Namespace BlockchainAccess
    Public Class TronTxLoader
        Private wallet As Tron.Api.Wallet
        Private bsm As BlockStateManager

        Private knownBlocks As SortedList(Of Integer, BlockTransactions) = New SortedList(Of Integer, BlockTransactions)()
        Private knownBlocksLock As SemaphoreSlim = New SemaphoreSlim(1, 1)
        Private loaderLock As SemaphoreSlim = New SemaphoreSlim(1, 1)
        Private blockLocks As ConcurrentDictionary(Of Integer, SemaphoreSlim) = New ConcurrentDictionary(Of Integer, SemaphoreSlim)()

        Public Sub New(wallet As Tron.Api.Wallet, bsm As BlockStateManager)
            Me.wallet = wallet
            Me.bsm = bsm
        End Sub

        Public Async Function GetTransactions(addresses As String(), contractAddresses As String(), startBlock As Integer, endBlock As Integer) As Task(Of IEnumerable(Of TxLogInfo))
            Dim hsAddresses = If(addresses IsNot Nothing, New HashSet(Of String)(addresses), New HashSet(Of String)())
            Dim hsContracts = If(contractAddresses IsNot Nothing, New HashSet(Of String)(contractAddresses), New HashSet(Of String)())
            'If startBlock < 2 Then
            '    Dim sb = Await bsm.FindStartBlock(startDate).ConfigureAwait(False)
            '    startBlock = CInt(sb)
            'End If

            Dim res = New List(Of TxLogInfo)()

            Dim curBlock = startBlock
            While curBlock <= endBlock
                Dim bti = Await GetFullBlock(curBlock).ConfigureAwait(False)
                res.AddRange(FilterTransactions(hsAddresses, hsContracts, bti))
                curBlock += 1
            End While
            Return res
        End Function

        Private Function FilterTransactions(addresses As HashSet(Of String), contractAddresses As HashSet(Of String), bti As BlockTransactions) As List(Of TxLogInfo)
            Dim res = bti.Transactions _
                .Where(Function(x) addresses.Contains(x.FromAddress) OrElse addresses.Contains(x.ToAddress)) _
                .Where(Function(x) x.ContractAddress Is Nothing OrElse contractAddresses.Contains(x.ContractAddress)) _
                .ToList()
            Return res
        End Function

        Private Async Function GetFullBlock(curBlock As Integer) As Task(Of BlockTransactions)
            Dim bti As BlockTransactions = Nothing
            Using Await knownBlocksLock.UseWaitAsync().ConfigureAwait(False)
                If knownBlocks.TryGetValue(curBlock, bti) Then Return bti
            End Using

            Dim blockLock = blockLocks.GetOrAdd(curBlock, Function(x) New SemaphoreSlim(1, 1))
            Using Await blockLock.UseWaitAsync().ConfigureAwait(False)
                Using Await knownBlocksLock.UseWaitAsync().ConfigureAwait(False)
                    If knownBlocks.TryGetValue(curBlock, bti) Then Return bti
                End Using

                Dim txs = Await LoadTransactionsInBlock(curBlock).ConfigureAwait(False)
                Using Await knownBlocksLock.UseWaitAsync().ConfigureAwait(False)
                    knownBlocks.Add(curBlock, txs)
                End Using

                Return txs
            End Using
        End Function

        Private Async Function LoadTransactionsInBlock(curBlock As Integer) As Task(Of BlockTransactions)
            Dim res = New BlockTransactions With
            {
                .Transactions = New List(Of TxLogInfo)(),
                .BlockHeight = curBlock
            }

            Dim txs = Await wallet.GetTRC20Transactions(Nothing, Nothing, curBlock).ConfigureAwait(False)
            res.Transactions.AddRange(txs)

            txs = Await wallet.GetNativeTransactions(Nothing, curBlock).ConfigureAwait(False)
            res.Transactions.AddRange(txs)

            res.Timestamp = Await bsm.GetBlockDateAsync(curBlock).ConfigureAwait(False)
            Return res
        End Function
    End Class
End Namespace