Imports System.Threading.Tasks
Imports GlobalStaffing.Core.CacheManager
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

        Public Async Function GetConfigAsync(item As String) As Task(Of Object)
            Dim conf = Await Me.cache.GetOrAddWithPollingAsync("Config", Function() LoadConfig(), 1).ConfigureAwait(False)
            Return If(conf.ContainsKey(item), conf(item), "")
        End Function

        Public Async Function GetSystemExchangeID() As Task(Of Integer)
            Return Await GetConfigAsync("systemExchangeID").ConfigureAwait(False)
        End Function
        Public Async Function GetSpreadCollectAmount(coinCode As String) As Task(Of Decimal)
            Dim strVal = (Await GetConfigAsync($"spreadCollectAmount{coinCode}").ConfigureAwait(False)).ToString()
            If String.IsNullOrEmpty(strVal) Then
                strVal = Await GetConfigAsync($"spreadCollectAmount").ConfigureAwait(False)
            End If
            Return If(String.IsNullOrEmpty(strVal), 0, CDec(strVal))
        End Function
    End Class
End Namespace
