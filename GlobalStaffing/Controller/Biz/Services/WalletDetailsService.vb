Option Strict On

Imports System.Data.SqlClient
Imports System.Threading.Tasks
Imports System.Web.Helpers
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.Core.CacheManager

Public Class WalletDetailsService
    Inherits BaseService

    Public Delegate Function FindCustomerName(walletAddress As String, coinCode As String, userId As Integer) As String
    Public Async Function GetWalletDetails(walletAddress As String, coin As CryptoCoin, userId As Integer, func As FindCustomerName) As Task(Of WalletDetails)
        Dim allCoins = Await SessionBasket.AllCoins.ConfigureAwait(False)
        Dim networkCoins = allCoins.Where(Function(x) x.Network = coin.Network).ToList()
        Dim res = Await cache.GetOrAddWithPollingAsync($"GetWalletDetails-{walletAddress}", Async Function()
                                                                                                Dim c = func.Invoke(walletAddress, coin.CoinCode, userId)
                                                                                                Dim det = Await GlobalStaffingCrypto.Crypto.GetWalletDetails(walletAddress, networkCoins).ConfigureAwait(False)
                                                                                                det.KnownAccountName = c
                                                                                                Return det
                                                                                            End Function, 10).ConfigureAwait(False)
        If Not res.IsSuccess Then
            cache.Remove($"GetWalletDetails-{walletAddress}")
        End If
        Return res
    End Function
End Class
