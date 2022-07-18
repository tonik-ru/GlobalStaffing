Option Strict On
Imports System.Data.SqlClient
Imports System.Threading.Tasks
Imports GlobalStaffing.Core.CacheManager
Imports Soss.Client

Namespace Biz.Services
    Public Class CoinService
        Inherits BaseService

        Public Async Function GetByCodeAsync(code As String) As Task(Of Coin)
            Dim items = Await LoadItems().ConfigureAwait(False)
            Dim r = items.FirstOrDefault(Function(x) String.Compare(x.Code, code, True) = 0)
            If r Is Nothing Then
                ' reload from cache
                items = Await LoadItems(True).ConfigureAwait(False)
                r = items.First(Function(x) String.Compare(x.Code, code, True) = 0)
            End If
            Return r
        End Function

        Public Async Function GetAllItems() As Task(Of List(Of Coin))
            Dim items = Await LoadItems().ConfigureAwait(False)
            Return items
        End Function

        Private Async Function LoadItems(Optional forceReload As Boolean = False) As Task(Of List(Of Coin))
            Return Await cache.GetOrAddWithPollingAsync("AllCoinsList", Function() LoadItemsImp(), 1440, forceReload)
        End Function

        Private Async Function LoadItemsImp() As Task(Of List(Of Coin))
            Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spGetCoins").ConfigureAwait(False)
            Dim res = dt.Select().Select(Function(x) New Coin(x)) _
                .ToList()
            Return res
        End Function
    End Class
End Namespace