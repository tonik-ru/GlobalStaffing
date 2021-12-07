Option Strict On
Imports System.Data.SqlClient
Imports System.Threading.Tasks
Imports GlobalStaffing.Core.CacheManager
Imports Soss.Client

Namespace Biz.Services
    Public Class EtherTokenService
        Inherits BaseService

        Public Async Function ResolveEtherTokenAsync(coinCode As String, network As String) As Task(Of EtherToken)
            Dim items = Await LoadItems()
            Dim r = items.FirstOrDefault(Function(x) String.Compare(x.CoinCode, coinCode, True) = 0 AndAlso String.Compare(x.Network, network, True) = 0)
            If r Is Nothing Then
                ' reload from cache
                items = Await LoadItems(True)
                r = items.First(Function(x) String.Compare(x.CoinCode, coinCode, True) = 0 AndAlso String.Compare(x.Network, network, True) = 0)
            End If
            Return r
        End Function

        Public Function ResolveEtherToken(coinCode As String, network As String) As EtherToken
            Dim r = Task.Run(Async Function() Await ResolveEtherTokenAsync(coinCode, network)).GetAwaiter().GetResult()
            Return r
        End Function

        Public Async Function GetById(id As Integer) As Task(Of EtherToken)
            Dim items = Await LoadItems()
            Return items.First(Function(x) x.Id = id)
        End Function

        Private Async Function LoadItems(Optional forceReload As Boolean = False) As Task(Of List(Of EtherToken))
            Return Await cache.GetOrAddWithPollingAsync("AllEtherTokens", Function() LoadItemsImp(), 1440, forceReload)
        End Function

        Private Async Function LoadItemsImp() As Task(Of List(Of EtherToken))
            Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spGetEtherTokens")
            Dim res = dt.Select().Select(Function(x) New EtherToken(x)) _
                .ToList()
            Return res
        End Function
    End Class
End Namespace

