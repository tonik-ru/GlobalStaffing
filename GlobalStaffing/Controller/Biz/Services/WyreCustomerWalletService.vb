Option Strict On
Imports System.Threading.Tasks
Imports GlobalStaffingCrypto.BlockchainAccess.Model
Imports GlobalStaffingCrypto.BlockchainAccess.Wyre.Model
Imports GlobalStaffingCrypto.Services
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.DbAccess
Imports Soss.Client

Namespace Biz.Services
    Public Class WyreCustomerWalletService
        Inherits BaseService
        Implements IWyreWalletService

        Public Property Log As ILogger

        Public Sub New()
            cache = ServiceFactory.GetJsonCache()
        End Sub

        Private Function BuildCacheKey(address As String, coinCode As String) As String
            If String.IsNullOrEmpty(coinCode) Then
                Return $"WyreWallet-{address.ToLower()}"
            Else
                Return $"WyreWallet-{address.ToLower()}-{coinCode.ToLower()}"
            End If
        End Function

        Private Async Function FindWalletByAddressImp(address As String, coinCode As String) As Task(Of CustomerCryptoWalletInfo)
            Dim key = BuildCacheKey(address, coinCode)
            Dim w = cache.Get(Of CustomerCryptoWalletInfo)(key)
            If w IsNot Nothing Then Return w

            Dim poolKey = $"WyreWalletsLoaded"
            Dim poolLoaded = cache.Contains(poolKey)
            'if pool is loaded, do not load it once more
            'this is done to avoid "empty" runs. we may request values for non-existing (in db) keys
            'If poolLoaded Then Return w
            Log?.Info("WyreCustomerWalletService.FindWalletByAddressImp", $"Key: {key} not found in cache. poolLoaded: {poolLoaded}")

            Using Await cache.UseLockAsync("lock-load_wallets", 50, 100).ConfigureAwait(False)
                w = cache.Get(Of CustomerCryptoWalletInfo)(key)
                If w IsNot Nothing Then Return w

                poolLoaded = cache.Contains(poolKey)
                'If poolLoaded Then Return w
                Log?.Info("WyreCustomerWalletService.FindWalletByAddressImp", $"Key: {key} not found in cache, step 2. poolLoaded: {poolLoaded}, Will populate cache")

                Await PopulateCache().ConfigureAwait(False)
                w = cache.Get(Of CustomerCryptoWalletInfo)(key)
            End Using
            If w Is Nothing Then
                Log?.Info("WyreCustomerWalletService.FindWalletByAddressImp", $"Key: {key} not found in cache, step 3")
            Else
                Log?.Info("WyreCustomerWalletService.FindWalletByAddressImp", $"Key: {key} found in cache, step 3")
            End If
            Return w
        End Function

        Private Async Function PopulateCache() As Task
            Dim wallets = Await LoadItems().ConfigureAwait(False)
            Dim policy = New Soss.Client.CreatePolicy(TimeSpan.FromMinutes(1440), True)

            For Each w In wallets.Where(Function(x) Not String.IsNullOrEmpty(x.CoinCode))
                InsertItemInCache(w.Address, Nothing, w, policy)
                InsertItemInCache(w.Address, w.CoinCode, w, policy)
            Next

            Dim poolKey = $"WyreWalletsLoaded"
            cache.Insert(poolKey, True, New Soss.Client.CreatePolicy(1439, True), True, False)

            'Dim d = wallets.GroupBy(Function(w) w.Address, StringComparer.OrdinalIgnoreCase) _
            '    .ToDictionary(Function(x) $"WyreWallet-{x.Key.ToLower()}", Function(x) New Soss.Client.SossObjDescriptor(x.First(), policy, Nothing))
            'cache.Add(d)

            'Dim bySrn = wallets.Where(Function(x) x.WalletData IsNot Nothing) _
            '    .GroupBy(Function(w) w.WalletData.Srn, StringComparer.OrdinalIgnoreCase) _
            '    .ToDictionary(Function(x) $"WyreWallet-{x.Key.ToLower()}", Function(x) New Soss.Client.SossObjDescriptor(x.First(), policy, Nothing))
            'cache.Add(bySrn)
        End Function

        Private Sub InsertItemInCache(address As String, coinCode As String, w As CustomerCryptoWalletInfo, policy As CreatePolicy)
            Dim key = BuildCacheKey(address, coinCode)
            cache.Insert(key, w, policy, True, False)
            Log?.Info("WyreCustomerWalletService.InsertItemInCache", $"Key: {key} inserted")
        End Sub

        Private Async Function LoadItems() As Task(Of List(Of CustomerCryptoWalletInfo))
            Dim dt = Await DB.ExecuteListAsync(Of WyreAppData)(CN, "spGetCustomerApps", ParametersList.Create("customerID", 0).Add("wyreLookup", True)).ConfigureAwait(False)
            Dim allWallets = dt.Select(Function(x) New CustomerCryptoWalletInfo With
            {
                .CustomerId = x.CustomerId,
                .Address = x.Address,
                .CoinCode = x.CoinCode,
                .Network = x.Network,
                .WalletData = Models.ObjectMapper.RestoreFromString(Of WalletInfo)(x.ProviderData)
            }).ToList()
            Return allWallets
        End Function

        Public Function FindWalletByAddress(address As String, coinCode As String) As Task(Of CustomerCryptoWalletInfo) Implements IWyreWalletService.FindWalletByAddress
            Return FindWalletByAddressImp(address, coinCode)
        End Function
        Public Function FindWalletByAddress(address As String) As Task(Of CustomerCryptoWalletInfo) Implements IWyreWalletService.FindWalletByAddress
            Return FindWalletByAddressImp(address, Nothing)
        End Function

        Public Sub ResetCache()
            cache.Remove("WyreWalletsLoaded")
            cache.Remove("WyreIdsByAddress")
            cache.Remove("AllWyreAddresses")
            cache.Remove("AllWyreBySrn")
        End Sub

        Public Function GetAll() As Task(Of List(Of CustomerCryptoWalletInfo))
            Return cache.GetOrAddWithPollingAsync("AllWyreAddresses", Function() LoadItems(), 1440)
        End Function

        Public Async Function GetAllSrnsByAddress() As Task(Of Dictionary(Of String, String)) Implements IWyreWalletService.GetAllSrnsByAddress
            Return Await cache.GetOrAddWithPollingAsync("WyreIdsByAddress", Function() GetAllSrnsByAddressImp(), 1440).ConfigureAwait(False)
        End Function

        Private Async Function GetAllSrnsByAddressImp() As Task(Of Dictionary(Of String, String))
            Dim allWallets = Await LoadItems().ConfigureAwait(False)
            Dim byAddress = allWallets.Where(Function(x) x.WalletData IsNot Nothing AndAlso Not String.IsNullOrEmpty(x.Network)) _
                .GroupBy(Function(x) x.Address.ToLower()) _
                .ToDictionary(Function(x) x.Key, Function(x) x.First().WalletData.Srn)
            Return byAddress
        End Function

        Public Function GetAllBySrn() As Task(Of Dictionary(Of String, CustomerCryptoWalletInfo)) Implements IWyreWalletService.GetAllBySrn
            Return cache.GetOrAddWithPollingAsync("AllWyreBySrn", Function() GetAllBySrnImp(), 1440)
        End Function

        Private Async Function GetAllBySrnImp() As Task(Of Dictionary(Of String, CustomerCryptoWalletInfo))
            Dim allWallets = Await GetAll().ConfigureAwait(False)
            Dim bySrnAndCoin = allWallets.Where(Function(x) x.WalletData IsNot Nothing AndAlso Not String.IsNullOrEmpty(x.Network)) _
               .GroupBy(Function(x) $"{x.WalletData.Srn.ToLower}-{x.CoinCode.ToLower()}") _
               .ToDictionary(Function(x) x.Key, Function(x) x.First())
            Return bySrnAndCoin
        End Function
    End Class
End Namespace