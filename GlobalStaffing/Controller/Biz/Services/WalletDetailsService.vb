Option Strict On

Imports System.Threading.Tasks
Imports System.Web.Helpers
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.Core.CacheManager

Public Class WalletDetailsService
    Inherits BaseService
    Public Async Function GetWalletDetails(walletAddress As String, coin As CryptoCoin) As Task(Of WalletDetails)
        Dim allCoins = Await GetCoinList()
        Dim networkCoins = allCoins.Where(Function(x) x.Network = coin.Network).ToList()
        Dim res = Await cache.GetOrAddWithPollingAsync($"GetWalletDetails-{walletAddress}", Function() GlobalStaffingCrypto.Crypto.GetWalletDetails(walletAddress, networkCoins), 10)
        If Not String.IsNullOrWhiteSpace(res.ErrorMessage) Then
            cache.Remove($"GetWalletDetails-{walletAddress}")
        End If
        Return res
    End Function

    Private Shared Coins As List(Of GlobalStaffingCrypto.CryptoCoin) = Nothing
    Private Shared coinLock As New Threading.SemaphoreSlim(1, 1)
    Public Shared Async Function GetCoinList() As Task(Of List(Of GlobalStaffingCrypto.CryptoCoin))
        Await coinLock.WaitAsync().ConfigureAwait(False)

        Try
            If Coins Is Nothing Then
                Coins = Await SessionBasket.AllCoins.ConfigureAwait(False)
            End If
        Finally
            coinLock.Release()
        End Try

        Return Coins
    End Function
End Class
