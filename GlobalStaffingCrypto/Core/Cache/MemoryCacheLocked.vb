Option Strict On

Imports System.Collections.Concurrent
Imports System.Threading
Imports Microsoft.Extensions.Caching.Memory

Namespace Core.Cache
    Public Class MemoryCacheLocked
        Inherits MemoryCache
        Implements ICache

        Private locksDic As ConcurrentDictionary(Of String, SemaphoreSlim) = New ConcurrentDictionary(Of String, SemaphoreSlim)()

        Public Sub New()
            MyBase.New(New MemoryCacheOptions())
        End Sub

        Public Sub New(options As MemoryCacheOptions)
            MyBase.New(options)
        End Sub

        Public Function GetOrCreate(Of T)(key As String, factory As Func(Of ICacheEntry, T)) As T Implements ICache.GetOrCreate
            Return GetOrCreateImp(key, factory, False)
        End Function

        Public Function GetOrCreate(Of T)(key As String, factory As Func(Of T), absoluteExpiration As TimeSpan) As T Implements ICache.GetOrCreate
            Return GetOrCreate(key, factory, absoluteExpiration, False)
        End Function

        Public Function GetOrCreate(Of T)(key As String, factory As Func(Of T), absoluteExpiration As TimeSpan, forceRefresh As Boolean) As T Implements ICache.GetOrCreate
            Return GetOrCreateImp(key, Function(item)
                                           item.AbsoluteExpirationRelativeToNow = absoluteExpiration
                                           Return factory()
                                       End Function, forceRefresh)
        End Function

        Public Function GetOrCreateAsync(Of T)(key As String, factory As Func(Of Task(Of T)), absoluteExpiration As TimeSpan, Optional forceRefresh As Boolean = False) As Task(Of T) Implements ICache.GetOrCreateAsync
            Return GetOrCreateAsyncImp(key, Function(item)
                                                item.AbsoluteExpirationRelativeToNow = absoluteExpiration
                                                Return factory()
                                            End Function, forceRefresh)
        End Function

        Private Function GetOrCreateImp(Of T)(key As String, factory As Func(Of ICacheEntry, T), forceRefresh As Boolean) As T
            Dim r As T = Nothing
            If Not forceRefresh AndAlso TryGetValue(key, r) Then Return r
            Dim lockO = locksDic.GetOrAdd(key, Function(x) New SemaphoreSlim(1, 1))
            Try
                lockO.Wait()
                If Not forceRefresh AndAlso TryGetValue(key, r) Then Return r
                Dim entry As ICacheEntry = Me.CreateEntry(key)
                Dim res = factory(entry)
                entry.SetValue(res)
                entry.Dispose()
                Return res
            Finally
                Dim o As SemaphoreSlim = Nothing
                locksDic.TryRemove(key, o)
                lockO.Release()
            End Try
        End Function

        Private Async Function GetOrCreateAsyncImp(Of T)(key As String, factory As Func(Of ICacheEntry, Task(Of T)), forceRefresh As Boolean) As Task(Of T)
            Dim r As T = Nothing
            If Not forceRefresh AndAlso TryGetValue(key, r) Then Return r
            Dim lockO = locksDic.GetOrAdd(key, Function(x) New SemaphoreSlim(1, 1))

            Try
                Await lockO.WaitAsync().ConfigureAwait(False)
                If Not forceRefresh AndAlso TryGetValue(key, r) Then Return r
                Dim entry As ICacheEntry = Me.CreateEntry(key)
                Dim res = Await factory(entry).ConfigureAwait(False)
                entry.SetValue(res)
                entry.Dispose()
                Return res
            Finally
                Dim o As SemaphoreSlim = Nothing
                locksDic.TryRemove(key, o)
                lockO.Release()
            End Try
        End Function
    End Class

End Namespace
