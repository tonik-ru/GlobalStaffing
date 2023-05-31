Option Strict On
Imports System.Data.SqlClient
Imports System.Threading
Imports System.Threading.Tasks
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffingCrypto.Core
Imports Soss.Client

Namespace Biz.Services
    Public Class EtherTokenService
        Inherits BaseService

        Private _data As List(Of EtherToken)
        Private _loadDate As DateTime
        Private _cacheTimeout As TimeSpan = TimeSpan.FromDays(1)
        Private _waiter As SemaphoreSlim = New SemaphoreSlim(1, 1)

        Public Async Function ResolveEtherTokenAsync(coinCode As String, network As String) As Task(Of EtherToken)
            Dim items = Await LoadItems()
            Dim r = items.FirstOrDefault(Function(x) String.Compare(x.CoinCode, coinCode, True) = 0 AndAlso String.Compare(x.Network, network, True) = 0)
            If r Is Nothing Then
                ' reload from cache
                items = Await LoadItems(True)
                r = items.FirstOrDefault(Function(x) String.Compare(x.CoinCode, coinCode, True) = 0 AndAlso String.Compare(x.Network, network, True) = 0)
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
            If (_loadDate + _cacheTimeout > DateTime.Now AndAlso Not forceReload) OrElse _loadDate.AddMinutes(10) > DateTime.Now Then
                Return _data
            End If

            Using Await _waiter.UseWaitAsync().ConfigureAwait(False)
                If _loadDate + _cacheTimeout > DateTime.Now AndAlso Not forceReload Then
                    Return _data
                End If
                _data = Await LoadItemsImp().ConfigureAwait(False)
                _loadDate = DateTime.Now
            End Using
            Return _data
        End Function

        Private Async Function LoadItemsImp() As Task(Of List(Of EtherToken))
            Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spGetEtherTokens")
            Dim res = dt.Select().Select(Function(x) New EtherToken(x)) _
                .ToList()
            Return res
        End Function
    End Class
End Namespace

