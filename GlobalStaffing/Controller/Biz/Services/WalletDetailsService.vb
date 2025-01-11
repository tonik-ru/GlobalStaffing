Option Strict On

Imports System.Threading.Tasks
Imports System.Web.Helpers
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.Core.CacheManager

Public Class WalletDetailsService
    Inherits BaseService
    Public Async Function GetWalletDetails(walletAddress As String, coin As CryptoCoin) As Task(Of WalletDetails)
        Dim allCoins = Await SessionBasket.AllCoins.ConfigureAwait(False)
        Dim networkCoins = allCoins.Where(Function(x) x.Network = coin.Network).ToList()
        Dim res = Await cache.GetOrAddWithPollingAsync($"GetWalletDetails-{walletAddress}", Function() GlobalStaffingCrypto.Crypto.GetWalletDetails(walletAddress, networkCoins), 10).ConfigureAwait(False)
        If Not res.IsSuccess Then
            cache.Remove($"GetWalletDetails-{walletAddress}")
        End If
        Return res
    End Function
End Class
