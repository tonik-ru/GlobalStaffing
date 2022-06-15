Option Strict On
Imports System.Threading.Tasks
Imports GlobalStaffingCrypto.BlockchainAccess.Model
Imports GlobalStaffingCrypto.BlockchainAccess.Wyre.Model
Imports GlobalStaffingCrypto.Services
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.DbAccess

Namespace Biz.Services
    Public Class WyreCustomerWalletService
        Inherits BaseService
        Implements IWyreWalletService

        Public Sub New()
            cache = ServiceFactory.GetJsonCache()
        End Sub

        Private Async Function FindWalletByAddressImp(address As String) As Task(Of CustomerCryptoWalletInfo)
            Dim key = $"WyreWallet-{address.ToLower()}"
            Dim w = cache.Get(Of CustomerCryptoWalletInfo)(key)
            If w IsNot Nothing Then Return w

            Using Await cache.UseLockAsync("lock-load_wallets", 50, 100).ConfigureAwait(False)
                w = cache.Get(Of CustomerCryptoWalletInfo)(key)
                If w IsNot Nothing Then Return w

                Await PopulateCache().ConfigureAwait(False)
                w = cache.Get(Of CustomerCryptoWalletInfo)(key)
            End Using
            Return w
        End Function

        Private Async Function PopulateCache() As Task
            Dim wallets = Await LoadItems().ConfigureAwait(False)
            Dim policy = New Soss.Client.CreatePolicy(TimeSpan.FromMinutes(1440), True)

            Dim d = wallets.GroupBy(Function(w) w.Address, StringComparer.OrdinalIgnoreCase) _
                .ToDictionary(Function(x) $"WyreWallet-{x.Key.ToLower()}", Function(x) New Soss.Client.SossObjDescriptor(x.First(), policy, Nothing))
            cache.Add(d)

            Dim bySrn = wallets.Where(Function(x) x.WalletData IsNot Nothing) _
                .GroupBy(Function(w) w.WalletData.Srn, StringComparer.OrdinalIgnoreCase) _
                .ToDictionary(Function(x) $"WyreWallet-{x.Key.ToLower()}", Function(x) New Soss.Client.SossObjDescriptor(x.First(), policy, Nothing))
            cache.Add(bySrn)
        End Function

        Private Async Function LoadItems() As Task(Of List(Of CustomerCryptoWalletInfo))
            Dim dt = Await DB.ExecuteListAsync(Of WyreAppData)(CN, "spGetCustomerApps", ParametersList.Create("customerID", 0).Add("wyreLookup", True)).ConfigureAwait(False)
            Dim allWallets = dt.Select(Function(x) New CustomerCryptoWalletInfo With
            {
                .Address = x.Address,
                .CoinCode = x.CoinCode,
                .Network = x.Network,
                .WalletData = Models.ObjectMapper.RestoreFromString(Of WalletInfo)(x.ProviderData)
            }).ToList()
            Return allWallets
        End Function

        Public Function FindWalletByAddress(address As String) As Task(Of CustomerCryptoWalletInfo) Implements IWyreWalletService.FindWalletByAddress
            Return FindWalletByAddressImp(address)
        End Function
    End Class
End Namespace