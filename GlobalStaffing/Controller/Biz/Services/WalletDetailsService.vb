Option Strict On

Imports System.Data.SqlClient
Imports System.Threading.Tasks
Imports System.Web.Helpers
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.Core.CacheManager

Public Class WalletDetailsService
    Inherits BaseService

    Public Async Function GetWalletDetails(walletAddress As String, coin As CryptoCoin, userId As Integer) As Task(Of WalletDetails)
        Dim allCoins = Await SessionBasket.AllCoins.ConfigureAwait(False)
        Dim networkCoins = allCoins.Where(Function(x) x.Network = coin.Network).ToList()
        Dim res = Await cache.GetOrAddWithPollingAsync($"GetWalletDetails-{walletAddress}", Async Function()
                                                                                                Dim c = FindCustomerName(walletAddress, coin.CoinCode, userId)
                                                                                                Dim det = Await GlobalStaffingCrypto.Crypto.GetWalletDetails(walletAddress, networkCoins).ConfigureAwait(False)
                                                                                                det.KnownAccountName = c
                                                                                                Return det
                                                                                            End Function, 10).ConfigureAwait(False)
        If Not res.IsSuccess Then
            cache.Remove($"GetWalletDetails-{walletAddress}")
        End If
        Return res
    End Function

    Friend Shared Function FindCustomerName(walletAddress As String, coinCode As String, userID As Integer) As String
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As List(Of SqlParameter)
        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@userID", userID))
        params.Add(New SqlParameter("@bankId", walletAddress))
        params.Add(New SqlParameter("@bankName", coinCode))
        Dim DT = DB.ExecuteDT(CN, "spFindCustomerByApp", params.ToArray)
        If DT.Rows.Count > 0 Then
            Return DT.Rows(0).Item("name").ToString
        Else
            Return ""
        End If
    End Function
End Class
