Option Strict On
Imports System.Collections.Concurrent
Imports System.Numerics
Imports System.Threading
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffingCrypto.Utils
Imports WyreApi

Namespace BlockchainAccess.Wyre
    Public Class WyreTxLoader
        Private _apiClient As ApiClient
        Private _knownTransactions As SortedDictionary(Of String, CachedItem(Of WyreApi.Model.TransferResponse)) = New SortedDictionary(Of String, CachedItem(Of WyreApi.Model.TransferResponse))()
        Private _maxCacheAge As TimeSpan = TimeSpan.FromDays(30)
        Private _lastLoadDate As DateTime
        Private _txSync As SemaphoreSlim = New SemaphoreSlim(1, 1)
        Private _reloadInterval As TimeSpan = TimeSpan.FromMinutes(1)
        Private _minDate As DateTime = New DateTime(2022, 3, 1)
        Private _minLoadedBlock As ULong = ULong.MaxValue

        Public Sub New(apiClient As ApiClient)
            _apiClient = apiClient
        End Sub

        Public Async Function GetTransactions(startBlock As ULong, endBlock As ULong) As Task(Of List(Of WyreApi.Model.TransferResponse))
            Await LoadTransactions(startBlock).ConfigureAwait(False)

            Using Await _txSync.UseWaitAsync().ConfigureAwait(False)
                Dim validTxs = _knownTransactions.Values.Where(Function(x) TimeHelper.ConvertToUnixTime(If(x.Value.ClosedAt, x.Value.CreatedAt)) >= startBlock) _
                    .Select(Function(x) x.Value) _
                    .ToList()
                Return validTxs
            End Using
        End Function

        Private Async Function LoadTransactions(startBlock As ULong) As Task
            If DateTime.Now < _lastLoadDate.Add(_reloadInterval) AndAlso _minLoadedBlock <= startBlock Then Return
            Using Await _txSync.UseWaitAsync().ConfigureAwait(False)
                If DateTime.Now < _lastLoadDate.Add(_reloadInterval) AndAlso _minLoadedBlock <= startBlock Then Return

                Await LoadTransactionsImp(startBlock).ConfigureAwait(False)
            End Using
        End Function

        Private Async Function LoadTransactionsImp(startBlock As ULong) As Task
            Dim pageSize = 20
            Dim oldTxsCount = 0

            Dim offset = 0
            While True
                Dim response = Await _apiClient.ListTransfers(pageSize, offset).ConfigureAwait(False)
                If response.Data.Count = 0 Then Exit While

                Dim loadMore = True
                For Each tx In response.Data
                    If tx.CreatedAt < _minDate Then Exit For

                    Dim dbTx As CachedItem(Of WyreApi.Model.TransferResponse) = Nothing
                    _knownTransactions.TryGetValue(tx.Id, dbTx)

                    If dbTx Is Nothing Then
                        _knownTransactions.Add(tx.Id, New CachedItem(Of WyreApi.Model.TransferResponse) With {.Value = tx, .InsertDate = DateTime.Now, .LastAccessDate = DateTime.Now})
                    ElseIf dbTx.Value.UpdatedAt <> tx.UpdatedAt OrElse dbTx.Value.ClosedAt <> tx.ClosedAt OrElse dbTx.Value.Status <> tx.Status Then
                        dbTx.Value = tx
                        dbTx.LastAccessDate = DateTime.Now
                    ElseIf tx.ClosedAt.HasValue Then 'if nothing changed, do not check other transactions as they are not changed also
                        oldTxsCount += 1
                    End If
                Next

                Dim curMinLoadedBlock = response.Data.Select(Function(x) CULng(TimeHelper.ConvertToUnixTime(If(x.ClosedAt, DateTime.Now)))).Min()
                If curMinLoadedBlock <= _minLoadedBlock Then _minLoadedBlock = curMinLoadedBlock

                If oldTxsCount > pageSize * 2 OrElse curMinLoadedBlock <= startBlock Then loadMore = False
                If Not loadMore Then Exit While

                offset += response.Data.Count
                If offset >= response.RecordsTotal Then Exit While

                If _knownTransactions.Count >= 40 Then pageSize = 200
            End While

            _lastLoadDate = DateTime.Now
        End Function
    End Class
End Namespace