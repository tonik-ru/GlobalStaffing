Option Strict On
Imports System.Runtime.CompilerServices
Imports System.Threading
Imports System.Threading.Tasks
Imports Soss.Client

Namespace Core.CacheManager
    Public Module CacheExtensions

        Private sharedLock As Object = New Object()


        '''<summary>
        ''' Creates Disposable lock. will throw exception if failed to acquire lock within specified timeout
        '''</summary>
        <Extension()>
        Public Async Function UseLockAsync(cache As NamedCache, lockKey As String, Optional maxRetries As Integer = 1, Optional millisecondsDelay As Integer = 1000) As Task(Of IDisposable)

            For i = 0 To maxRetries
                Try
                    cache.Insert(lockKey, sharedLock, New CreatePolicy(1), False, False)

                    Return New CacheLock(cache, lockKey)
                Catch ex As ObjectExistsException

                Catch ex As Exception
                    Throw
                End Try

                Await Task.Delay(millisecondsDelay)
            Next
            Throw New ApplicationException("Failed to acquire lock")
        End Function

        <Extension()>
        Public Function UseLock(cache As NamedCache, lockKey As String, Optional maxRetries As Integer = 1, Optional millisecondsDelay As Integer = 1000) As IDisposable

            For i = 0 To maxRetries
                Try
                    cache.Insert(lockKey, sharedLock, New CreatePolicy(1), False, False)

                    Return New CacheLock(cache, lockKey)
                Catch ex As ObjectExistsException

                Catch ex As Exception
                    Throw
                End Try

                Thread.Sleep(millisecondsDelay)
            Next
            Throw New ApplicationException("Failed to acquire lock")
        End Function

        <Extension()>
        Public Async Function ExecuteLockedAsync(Of T)(cache As NamedCache, lockKey As String, func As Func(Of Task(Of T)), Optional maxRetries As Integer = 1, Optional millisecondsDelay As Integer = 1000) As Threading.Tasks.Task(Of T)
            Dim retryPull = False
            For i = 0 To maxRetries
                Try
                    cache.Insert(lockKey, sharedLock, New CreatePolicy(1), False, False)

                    Dim res = Await func()
                    Return res
                Catch ex As Soss.Client.ObjectExistsException
                    retryPull = True
                Catch ex As Exception
                    Throw
                Finally
                    If Not retryPull Then cache.Remove(lockKey)
                End Try

                Await Task.Delay(millisecondsDelay)
            Next

            Throw New ApplicationException("Failed to acquire lock")
        End Function

        <Extension()>
        Public Async Function GetOrAddWithPollingAsync(Of T)(cache As NamedCache, key As String, factory As Func(Of Task(Of T)), timeoutMinutes As Integer, Optional forceReload As Boolean = False) As Task(Of T)
            Dim res As T = Nothing
            If Not forceReload Then
                Dim obj = cache.Retrieve(key, False)
                If obj IsNot Nothing Then
                    Return ConvertCacheValue(Of T)(obj)
                End If
            End If

            Dim lockAcquired = False
            Try
                cache.Insert($"lock-{key}", sharedLock, New CreatePolicy(5), False, False)
                lockAcquired = True

                res = Await factory().ConfigureAwait(False)
                If forceReload Then
                    cache.Remove(key)
                End If
                cache.Insert(key, res, New CreatePolicy(timeoutMinutes, True), True, False)
            Catch ex As Soss.Client.ObjectExistsException
                res = cache.PollForCachedObj(Of T)(key)
            Catch ex As Exception
                Throw New ApplicationException("Populate Cache Error [" & key & "]", ex)
            Finally
                If lockAcquired Then cache.Remove($"lock-{key}")
            End Try

            Return res
        End Function

        <Extension()>
        Public Function GetOrAddWithPolling(Of T)(cache As NamedCache, key As String, factory As Func(Of T), timeoutMinutes As Integer, Optional forceReload As Boolean = False) As T
            Dim res As T = Nothing
            If Not forceReload Then
                Dim obj = cache.Retrieve(key, False)
                If obj IsNot Nothing Then
                    Return ConvertCacheValue(Of T)(obj)
                End If
            End If

            Dim lockAcquired = False
            Try
                cache.Insert($"lock-{key}", sharedLock, New CreatePolicy(5), False, False)
                lockAcquired = True

                res = factory()
                If forceReload Then
                    cache.Remove(key)
                End If
                cache.Insert(key, res, New CreatePolicy(timeoutMinutes, True), True, False)
            Catch ex As Soss.Client.ObjectExistsException
                res = cache.PollForCachedObj(Of T)(key)
            Catch ex As Exception
                Throw New ApplicationException($"Populate Cache Error [{key}] - {ex.Message}", ex)
            Finally
                If lockAcquired Then cache.Remove($"lock-{key}")
            End Try

            Return res
        End Function

        <Extension()>
        Public Function GetOrAddUsingDS(Of T)(cache As NamedCache, key As String, factory As Func(Of DataSet), timeoutMinutes As Integer, useHttpContext As Boolean) As List(Of T)
            If useHttpContext AndAlso Web.HttpContext.Current IsNot Nothing Then
                Dim res = CType(Web.HttpContext.Current.Items($"_{key}"), List(Of T))
                If res IsNot Nothing Then
                    Return res
                End If
            End If

            Dim ds = GetOrAddWithPolling(cache, key, factory, timeoutMinutes, False)
            Dim res2 = ds.Tables(0).Select().Select(Function(x) CType(Activator.CreateInstance(GetType(T), x), T)).ToList()

            If useHttpContext AndAlso Web.HttpContext.Current IsNot Nothing Then
                Web.HttpContext.Current.Items($"_{key}") = res2
            End If
            Return res2
        End Function

        <Extension()>
        Public Function PollForCachedObj(Of T)(cache As NamedCache, key As String) As T
            Const POLLING_ATTEMPTS As Integer = 300
            Const SLEEP_INTERVAL_MS As Integer = 100

            For i As Integer = 0 To POLLING_ATTEMPTS
                System.Threading.Thread.Sleep(SLEEP_INTERVAL_MS)
                Dim obj = cache.Retrieve(key, False)
                If obj IsNot Nothing Then
                    Return ConvertCacheValue(Of T)(obj)
                End If
            Next

            'Log(Store, "Object Poll Failed. Key:   " & key)
            Throw New ApplicationException($"Failed to poll from cache [{key}]")
            Return Nothing
        End Function

        <Extension()>
        Public Function [Get](Of T)(cache As NamedCache, key As String) As T
            Dim x = cache.Get(key)
            Return ConvertCacheValue(Of T)(x)
        End Function

        <Extension()>
        Public Function [Get](Of T)(cache As NamedCache, key As CachedObjectId) As T
            Dim x = cache.Get(key)
            Return ConvertCacheValue(Of T)(x)
        End Function

        Private Function ConvertCacheValue(Of T)(value As Object) As T
            If TypeOf value Is Newtonsoft.Json.Linq.JObject Then
                Dim jo = DirectCast(value, Newtonsoft.Json.Linq.JObject)
                Dim r = jo.ToObject(Of T)
                Return r
            ElseIf TypeOf value Is Newtonsoft.Json.Linq.JArray Then
                Dim jo = DirectCast(value, Newtonsoft.Json.Linq.JArray)
                Dim r = jo.ToObject(Of T)
                Return r
            End If
            Try
                Return CType(value, T)
            Catch ex As Exception
                Throw New ApplicationException($"Failed to restore cached value: {value}", ex)
            End Try
        End Function
    End Module
End Namespace
