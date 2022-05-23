Option Strict On
Imports System.Threading.Tasks
Imports GlobalStaffingCrypto.BlockchainAccess.Model
Imports GlobalStaffingCrypto.BlockchainAccess.Wyre.Model
Imports GlobalStaffingCrypto.Services
Imports GlobalStaffing.Core.CacheManager


Namespace Biz.Services
    Public Class WyreCustomerWalletService
        Inherits BaseService
        Implements IWyreWalletService

        Public Sub New()
            cache = ServiceFactory.GetJsonCache()
        End Sub

        Private Async Function FindWalletByAddressImp(address As String) As Task(Of CustomerCryptoWalletInfo)
            Dim key = $"WyreReserveWallet-{address.ToLower()}"
            Dim w = cache.Get(Of CustomerCryptoWalletInfo)(key)
            If w IsNot Nothing Then Return w

            Using Await cache.UseLockAsync("lock-load_wallets", 50, 100)
                w = cache.Get(Of CustomerCryptoWalletInfo)(key)
                If w IsNot Nothing Then Return w

                Await PopulateCache()
                w = cache.Get(Of CustomerCryptoWalletInfo)(key)
            End Using
            Return w
        End Function

        Private Async Function PopulateCache() As Task
            Dim wallets = Await LoadItems()
            Dim policy = New Soss.Client.CreatePolicy(TimeSpan.FromMinutes(1440), True)

            Dim d = wallets.GroupBy(Function(w) w.Address, StringComparer.OrdinalIgnoreCase) _
                .ToDictionary(Function(x) $"WyreReserveWallet-{x.Key.ToLower()}", Function(x) New Soss.Client.SossObjDescriptor(x.First(), policy, Nothing))
            cache.Add(d)

            Dim bySrn = wallets.GroupBy(Function(w) w.WalletData.Srn, StringComparer.OrdinalIgnoreCase) _
                .ToDictionary(Function(x) $"WyreReserveWallet-{x.Key.ToLower()}", Function(x) New Soss.Client.SossObjDescriptor(x.First(), policy, Nothing))
            cache.Add(bySrn)
        End Function

        Private Async Function LoadItems() As Task(Of List(Of CustomerCryptoWalletInfo))
            Dim pools = Await ReservePoolMgr.LoadAsync().ConfigureAwait(False)
            Dim allWallets = pools.SelectMany(Function(x) x.Wallets) _
                .Where(Function(x) Not String.IsNullOrEmpty(x.address)) _
                .Where(Function(x) String.Compare(x.network, CryptoCoin.NetworkWyre, True) = 0) _
                .Select(Function(x) New CustomerCryptoWalletInfo With
                {
                    .Address = x.address,
                    .CoinCode = x.coinCode,
                    .WalletData = Models.ObjectMapper.RestoreFromString(Of WalletInfo)(x.WalletData)
                }).ToList()
            Return allWallets
        End Function

        Public Function FindWalletByAddress(address As String) As Task(Of CustomerCryptoWalletInfo) Implements IWyreWalletService.FindWalletByAddress
            Return FindWalletByAddressImp(address)
        End Function
    End Class
End Namespace