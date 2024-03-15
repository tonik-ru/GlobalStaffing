Imports System.Threading.Tasks
Imports Soss.Client

Namespace Biz.Services
    Public Class ConfigService
        Inherits BaseService

        Protected Async Function LoadConfig() As Task(Of Dictionary(Of String, Object))
            Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spGetConfig", Nothing).ConfigureAwait(False)
            Dim retDict = New Dictionary(Of String, Object)
            Dim R = dt.Select().FirstOrDefault()
            If R IsNot Nothing Then
                For Each c As DataColumn In dt.Columns
                    retDict(c.ColumnName) = R(c)
                Next
            End If
            Return retDict
        End Function

        Private Shared sharedLock As New Object
        Public Async Function GetConfigAsync(item As String) As Task(Of Object)
            Dim Config As Dictionary(Of String, Object)

            Dim key As String = "Config"
            Dim cache As NamedCache = CacheFactory.GetCache(SessionBasket.CacheName)
            Config = TryCast(cache.Retrieve(key, False), Dictionary(Of String, Object))

            If Config Is Nothing Then
                Dim doPoll As Boolean = False
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Config = Await LoadConfig().ConfigureAwait(False)
                        cache.Insert(key, Config, New CreatePolicy(TimeSpan.FromMinutes(1), True), True, False)
                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    doPoll = True
                Catch ex As Exception
                    Throw New Exception("Error getting Config", ex)
                End Try
                If doPoll Then Config = TryCast(Await SessionBasket.PollForCachedObjAsync(key), Dictionary(Of String, Object))
            End If

            Return Config(item)
        End Function

        Public Async Function GetSystemExchangeID() As Task(Of Integer)
            Return Await GetConfigAsync("systemExchangeID").ConfigureAwait(False)
        End Function
        Public Async Function GetDeFiSpreadCollectAmount() As Task(Of Decimal)
            Return Await GetConfigAsync("defiSpreadCollectAmount").ConfigureAwait(False)
        End Function
    End Class
End Namespace
