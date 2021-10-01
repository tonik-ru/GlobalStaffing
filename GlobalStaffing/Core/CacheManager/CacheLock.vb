Option Strict On
Imports Soss.Client

Namespace Core.CacheManager
    Public Class CacheLock
        Implements IDisposable

        Private _cache As NamedCache
        Private _key As String

        Public Sub New(cache As NamedCache, key As String)
            _cache = cache
            _key = key
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            _cache.Remove(_key)
        End Sub
    End Class

End Namespace