Option Strict On
Imports System.Threading.Tasks
Imports GlobalStaffing.Biz.Model
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.DbAccess
Imports Soss.Client

Namespace Biz.Services
    Public Class ReserveWalletService
        Inherits BaseService

        Private Const _dataLoadedKey As String = "CRW_Loaded"

        Public Sub New()
            cache = ServiceFactory.GetJsonCache()
        End Sub

        Private Function BuildKey(address As String, coinCode As String, network As String) As String
            Return $"CRW_{address.ToLower()}_{coinCode.ToLower()}_{network.ToLower()}"
        End Function


        Public Async Function Find(address As String, coinCode As String, network As String) As Task(Of ReserveWalletInfo)
            Dim wKey = BuildKey(address, coinCode, network)
            Dim r = cache.Get(Of ReserveWalletInfo)(wKey)
            If r IsNot Nothing Then Return r

            If cache.Contains(_dataLoadedKey) Then
                Return Nothing
            End If

            Using Await cache.UseLockAsync("lock-rws", 50, 100).ConfigureAwait(False)
                If Not cache.Contains(_dataLoadedKey) Then
                    Await LoadAllWallets().ConfigureAwait(False)
                End If
            End Using

            Return cache.Get(Of ReserveWalletInfo)(wKey)
        End Function

        Private Async Function LoadAllWallets() As Task
            Dim policy = New CreatePolicy(TimeSpan.FromMinutes(1440), True)
            Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetReservePool").ConfigureAwait(False)
            Dim res = ds.Tables(1).Select().Select(Function(x) New ReserveWalletInfo(x)).ToList()
            For Each w In res
                If String.IsNullOrEmpty(w.Address) Then Continue For

                Dim key = BuildKey(w.Address, w.CoinCode, w.Network)
                cache.Remove(key)
                cache.Insert(key, w, policy, True, False)
            Next

            cache.Remove(_dataLoadedKey)
            cache.Insert(_dataLoadedKey, True, policy, True, False)
        End Function

        Public Async Function CreateWallet(rw As ReserveWalletInfo) As Task(Of ReserveWalletInfo)
            Dim pl = ParametersList.Create("id", -1) _
                .Add("reserveID", rw.ReserveId) _
                .Add("address", rw.Address) _
                .Add("privateKeyID", rw.PrivateKeyId) _
                .Add("coinCode", rw.CoinCode) _
                .Add("network", rw.Network)

            Dim dt = Await DB.ExecuteDTAsync(CN, "spSaveCustomerReserveWallet", pl).ConfigureAwait(False)
            Dim w2 = dt.Select().Select(Function(x) New ReserveWalletInfo(x)).FirstOrDefault()

            Dim policy = New CreatePolicy(TimeSpan.FromMinutes(1440), True)
            Dim key = BuildKey(w2.Address, w2.CoinCode, w2.Network)
            cache.Insert(key, w2, policy, True, False)

            Return w2
        End Function

    End Class
End Namespace