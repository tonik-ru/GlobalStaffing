Option Strict On
Imports System.Collections.Concurrent
Imports System.Numerics
Imports System.Threading
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffingCrypto.Utils
Imports stellar_dotnet_sdk.responses
Imports WyreApi

Namespace BlockchainAccess.Wyre
    Public Class WyreTxLoader
        Private _apiClient As ApiClient
        Private _knownTransactions As SortedDictionary(Of String, CachedItem(Of WyreApi.Model.TransferResponse)) = New SortedDictionary(Of String, CachedItem(Of WyreApi.Model.TransferResponse))()
        Private _maxCacheAge As TimeSpan = TimeSpan.FromDays(30)
        Private _lastLoadDate As DateTime
        Private _txSync As SemaphoreSlim = New SemaphoreSlim(1, 1)
        Private _txLoadSync As SemaphoreSlim = New SemaphoreSlim(1, 1)
        Private _reloadInterval As TimeSpan = TimeSpan.FromMinutes(1)
        Private _minDate As DateTime = New DateTime(2022, 3, 1)
        Private _minLoadedBlock As ULong = ULong.MaxValue
        Private _minRequiredBlock As ULong = ULong.MaxValue

        Public Sub New(apiClient As ApiClient)
            _apiClient = apiClient
        End Sub

        Private Sub Log(text As String)
            Try
                IO.File.AppendAllText($"c:\log\WyreAccessor-{DateTime.Now:yyyy-MM-dd}.txt", Now & vbTab & text & vbCrLf)
            Catch

            End Try
        End Sub

        Public Async Function GetTransactions(startBlock As ULong, endBlock As ULong) As Task(Of List(Of WyreApi.Model.TransferResponse))
            _minRequiredBlock = Math.Min(_minRequiredBlock, startBlock)
            Await LoadTransactions(startBlock).ConfigureAwait(False)

            Using Await _txSync.UseWaitAsync().ConfigureAwait(False)
                If _minLoadedBlock > startBlock Then Return New List(Of WyreApi.Model.TransferResponse)()
                Dim validTxs = _knownTransactions.Values.Where(Function(x) TimeHelper.ConvertToUnixTime(If(x.Value.ClosedAt, x.Value.CreatedAt)) >= startBlock) _
                    .Select(Function(x) x.Value) _
                    .ToList()
                Return validTxs
            End Using
        End Function

        Private Async Function LoadTransactions(startBlock As ULong) As Task
            If DateTime.Now < _lastLoadDate.Add(_reloadInterval) AndAlso _minLoadedBlock <= startBlock Then Return
            If Await _txLoadSync.WaitAsync(200).ConfigureAwait(False) Then
                Try
                    If DateTime.Now < _lastLoadDate.Add(_reloadInterval) AndAlso _minLoadedBlock <= startBlock Then Return

                    Await LoadTransactionsImp().ConfigureAwait(False)
                Finally
                    _txLoadSync.Release()
                End Try
            End If
            'Using Await _txSync.UseWaitAsync().ConfigureAwait(False)
            '    If DateTime.Now < _lastLoadDate.Add(_reloadInterval) AndAlso _minLoadedBlock <= startBlock Then Return

            '    Await LoadTransactionsImp(startBlock).ConfigureAwait(False)
            'End Using
        End Function

        Private Async Function LoadTransactionsImp() As Task
            Dim pageSize = 20
            Dim oldTxsCount = 0
            Dim newTxs = New List(Of WyreApi.Model.TransferResponse)
            Dim loadedAllPages = False

            Dim offset = 0
            While True
                Dim response = Await _apiClient.ListTransfers(pageSize, offset).ConfigureAwait(False)
                If response.Data.Count = 0 Then Exit While

                Dim loadMore = True

                For Each tx In response.Data
                    If tx.CreatedAt < _minDate Then
                        loadedAllPages = True
                        loadMore = False
                        Exit For
                    End If

                    Dim dbTx As CachedItem(Of WyreApi.Model.TransferResponse) = Nothing
                    _knownTransactions.TryGetValue(tx.Id, dbTx)

                    If dbTx Is Nothing Then
                        '_knownTransactions.Add(tx.Id, New CachedItem(Of WyreApi.Model.TransferResponse) With {.Value = tx, .InsertDate = DateTime.Now, .LastAccessDate = DateTime.Now})
                        newTxs.Add(tx)
                    ElseIf dbTx.Value.UpdatedAt <> tx.UpdatedAt OrElse dbTx.Value.ClosedAt <> tx.ClosedAt OrElse dbTx.Value.Status <> tx.Status Then
                        'dbTx.Value = tx
                        'dbTx.LastAccessDate = DateTime.Now
                        newTxs.Add(tx)
                    ElseIf tx.ClosedAt.HasValue Then 'if nothing changed, do not check other transactions as they are not changed also
                        oldTxsCount += 1
                    End If
                Next

                Dim curMinLoadedBlock = response.Data.Select(Function(x) CULng(TimeHelper.ConvertToUnixTime(If(x.ClosedAt, DateTime.Now)))).Min()

                If oldTxsCount >= pageSize OrElse curMinLoadedBlock <= _minRequiredBlock Then loadMore = False
                If Not loadMore Then Exit While

                offset += response.Data.Count
                If offset >= response.RecordsTotal Then Exit While

                If offset >= 40 Then pageSize = 200
            End While

            'add all new txs to dictionary ALL AT ONCE after load
            'otherwise we may get gaps
            Using _txSync.UseWait()
                For Each tx In newTxs
                    _knownTransactions(tx.Id) = New CachedItem(Of WyreApi.Model.TransferResponse) With {.Value = tx, .InsertDate = DateTime.Now, .LastAccessDate = DateTime.Now}
                    Log($"Tx Loaded: {Newtonsoft.Json.JsonConvert.SerializeObject(tx)}")
                Next

                If loadedAllPages Then _minLoadedBlock = 0

                If newTxs.Any() Then
                    Dim curMinLoadedBlock = newTxs.Select(Function(x) CULng(TimeHelper.ConvertToUnixTime(If(x.ClosedAt, DateTime.Now)))).Min()
                    If curMinLoadedBlock <= _minLoadedBlock Then _minLoadedBlock = curMinLoadedBlock
                End If
            End Using

            _lastLoadDate = DateTime.Now
        End Function
    End Class
End Namespace