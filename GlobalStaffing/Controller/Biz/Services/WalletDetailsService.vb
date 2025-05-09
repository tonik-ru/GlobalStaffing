Option Strict On

Imports System.Collections.Concurrent
Imports System.Data.SqlClient
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Web.Helpers
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.Core.CacheManager
Imports Soss.Client

Public Class WalletDetailsService
    Inherits BaseService

    Private ReadOnly locksDic As New ConcurrentDictionary(Of String, SemaphoreSlim)()

    Public Async Function GetWalletDetails(walletAddress As String, coin As CryptoCoin, userId As Integer) As Task(Of WalletDetails)
        If walletAddress.Contains("/"c) OrElse walletAddress.Contains("\"c) Then
            Return New WalletDetails("Wrong address")
        End If
        If coin Is Nothing Then
            Return New WalletDetails("Coin not provided")
        End If
        Dim wKey = GetWalletKey(walletAddress, coin.Network)
        Dim wd = DirectCast(cache.Retrieve(wKey, False), WalletDetails)
        If wd IsNot Nothing AndAlso wd.isSuccess Then
            Return wd
        End If

        Dim lockO = locksDic.GetOrAdd(wKey, Function(x) New SemaphoreSlim(1, 1))
        Try
            Await lockO.WaitAsync().ConfigureAwait(False)

            wd = DirectCast(cache.Retrieve(wKey, False), WalletDetails)
            If wd IsNot Nothing AndAlso wd.isSuccess Then
                Return wd
            End If

            Dim allCoins = Await SessionBasket.AllCoins.ConfigureAwait(False)
            Dim networkCoins = allCoins.Where(Function(x) x.Network = coin.Network).ToList()

            Dim c = Await FindCustomerName(walletAddress, coin.CoinCode, userId).ConfigureAwait(False)
            Dim det = Await GlobalStaffingCrypto.Crypto.GetWalletDetails(walletAddress, networkCoins).ConfigureAwait(False)
            det.knownAccountName = c
            cache.Insert(wKey, det, New CreatePolicy(10, True), True, False)

            Return det
        Finally
            Dim o As SemaphoreSlim = Nothing
            locksDic.TryRemove(wKey, o)
            lockO.Release()
        End Try
    End Function

    Private Shared Function GetWalletKey(walletAddress As String, network As String) As String
        Return $"GetWalletDetails-{walletAddress}-{network}"
    End Function

    Friend Shared Async Function FindCustomerName(walletAddress As String, coinCode As String, userID As Integer) As Task(Of String)
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As List(Of SqlParameter)
        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@userID", userID))
        params.Add(New SqlParameter("@bankId", walletAddress))
        params.Add(New SqlParameter("@bankName", coinCode))
        Dim DT = Await DB.ExecuteDTAsync(CN, "spFindCustomerByApp", params.ToArray).ConfigureAwait(False)
        If DT.Rows.Count > 0 Then
            Return DT.Rows(0).Item("name").ToString
        Else
            Return ""
        End If
    End Function
End Class
