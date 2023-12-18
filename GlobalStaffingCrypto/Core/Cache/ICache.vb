Option Strict On
Imports System.Runtime.Caching
Imports Microsoft.Extensions.Caching.Memory

Namespace Core.Cache
    Public Interface ICache
        Inherits IMemoryCache

        Function GetOrCreate(Of TItem)(key As String, factory As Func(Of ICacheEntry, TItem)) As TItem
        Function GetOrCreate(Of TItem)(key As String, factory As Func(Of TItem), absoluteExpiration As TimeSpan) As TItem
        Function GetOrCreate(Of TItem)(key As String, factory As Func(Of TItem), absoluteExpiration As TimeSpan, forceRefresh As Boolean) As TItem
        Function GetOrCreateAsync(Of TItem)(key As String, factory As Func(Of Task(Of TItem)), absoluteExpiration As TimeSpan, Optional forceRefresh As Boolean = False) As Task(Of TItem)
    End Interface

End Namespace