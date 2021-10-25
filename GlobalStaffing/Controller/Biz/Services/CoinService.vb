Option Strict On
Imports System.Data.SqlClient
Imports System.Threading.Tasks
Imports GlobalStaffing.Core.CacheManager
Imports Soss.Client

Namespace Biz.Services
    Public Class CoinService
        Inherits BaseService

        Public Async Function GetByCodeAsync(code As String) As Task(Of Coin)
            Dim coins = Await LoadItems()
            Dim r = coins.FirstOrDefault(Function(x) String.Compare(x.Code, code) = 0)
            If r Is Nothing Then
                coins = Await LoadItems(True)
                r = coins.First(Function(x) String.Compare(x.Code, code) = 0)
            End If
            Return r
        End Function

        Private Async Function LoadItems(Optional forceReload As Boolean = False) As Task(Of List(Of Coin))
            Return Await cache.GetOrAddWithPollingAsync("AllCoinsList", Function() LoadItemsImp(), 1440, forceReload)
        End Function

        Private Async Function LoadItemsImp() As Task(Of List(Of Coin))
            Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spGetCoins")
            Dim res = dt.Select().Select(Function(x) New Coin(x)) _
                .ToList()
            Return res
        End Function
    End Class
End Namespace