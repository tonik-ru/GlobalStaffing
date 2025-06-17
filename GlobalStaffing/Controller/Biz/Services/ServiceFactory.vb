Option Strict On
Imports GlobalStaffing.Biz.Services.Accounting
Imports GlobalStaffing.Biz.Services.Auth
Imports GlobalStaffing.Biz.Services.Rates
Imports GlobalStaffing.Core.CacheManager
Imports Soss.Client

Namespace Biz.Services
    Public Class ServiceFactory
        'actually we don't need singleton, but let it be singletons
        Private Shared services As Dictionary(Of Type, Object)
        Private Shared jsonCache As NamedCache

        Shared Sub New()
            services = New Dictionary(Of Type, Object)()
            RegisterSingletonService(Of ConfigService)()
            RegisterSingletonService(Of CoinService)()
            RegisterSingletonService(Of AccountingPlanService)()
            RegisterSingletonService(Of AccountingRegisterService)()
            RegisterSingletonService(Of ConsolidationTransactionService)()
            RegisterSingletonService(Of EtherTokenService)()
            RegisterSingletonService(Of Nft.NftTokenService)()
            'RegisterSingletonService(Of WyreCustomerWalletService)()
            RegisterSingletonService(Of WyreCustomerWalletService)(Function()
                                                                       Dim wcws = New WyreCustomerWalletService()
                                                                       wcws.Log = TryGetService(Of ILogger)()
                                                                       Return wcws
                                                                   End Function)
            RegisterSingletonService(Of CustomerService)()
            RegisterSingletonService(Of BinanceRateService)()
            RegisterSingletonService(Of UniversalRateService)()
            RegisterSingletonService(Of IRatesService)(Function() GetService(Of UniversalRateService)())
            RegisterSingletonService(Of MessagesService)()
            RegisterSingletonService(Of StateDurationRulesService)()
            RegisterSingletonService(Of WyreApiKeyService)()
            RegisterSingletonService(Of CryptoCoinService)(Function() CryptoCoinService.Instance)
            RegisterSingletonService(Of CustomerAppService)()
            RegisterSingletonService(Of TransactionsService)()
            RegisterSingletonService(Of CustomerClosingService)()
            RegisterSingletonService(Of ReserveWalletService)()
            RegisterSingletonService(Of FinalizationTransactionService)()
            RegisterSingletonService(Of SpreadBookService)()
            RegisterSingletonService(Of SignerDealerService)()
            RegisterSingletonService(Of MpcRequestsService)()

            RegisterSingletonService(Of AuthnService)()
            RegisterSingletonService(Of WalletDetailsService)()

            RegisterSingletonService(Of InvestService)()

            jsonCache = CacheFactory.GetCache($"{SessionBasket.CacheName}_js")
            jsonCache.SetCustomSerialization(AddressOf JsonCacheSerializer.Serialize, AddressOf JsonCacheSerializer.Deserialize)
        End Sub

        Public Shared Sub RegisterSingletonService(Of T)()
            services.Add(GetType(T), New Lazy(Of T))
        End Sub

        Public Shared Sub RegisterSingletonService(Of T)(value As T)
            services.Add(GetType(T), New Lazy(Of T)(Function() value))
        End Sub

        Public Shared Sub RegisterSingletonService(Of T)(serviceFactory As Func(Of T))
            services.Add(GetType(T), New Lazy(Of T)(serviceFactory))
        End Sub

        Public Shared Function GetService(Of T)() As T
            Dim l = DirectCast(services(GetType(T)), Lazy(Of T))
            Return l.Value
        End Function

        Public Shared Function TryGetService(Of T)() As T
            Dim l As Object
            If Not services.TryGetValue(GetType(T), l) Then
                Return Nothing
            End If
            Dim lb = DirectCast(l, Lazy(Of T))
            Return lb.Value
        End Function

        Public Shared Function GetCache() As NamedCache
            Return CacheFactory.GetCache(SessionBasket.CacheName)
        End Function

        Public Shared Function GetJsonCache() As NamedCache
            Return jsonCache
        End Function

        Public Shared Function GetConfigService() As ConfigService
            Return GetService(Of ConfigService)()
        End Function

        Public Shared Function GetCoinService() As CoinService
            Return GetService(Of CoinService)()
        End Function

        Public Shared Function GetAccountingPlanService() As AccountingPlanService
            Return GetService(Of AccountingPlanService)()
        End Function

        Public Shared Function GetAccountingRegisterService() As AccountingRegisterService
            Return GetService(Of AccountingRegisterService)()
        End Function

        Public Shared Function GetConsolidationTransactionService() As ConsolidationTransactionService
            Return GetService(Of ConsolidationTransactionService)()
        End Function

        Public Shared Function GetEtherTokenService() As EtherTokenService
            Return GetService(Of EtherTokenService)()
        End Function

        Public Shared Function GetNftTokenService() As Nft.NftTokenService
            Return GetService(Of Nft.NftTokenService)()
        End Function

        Public Shared Function GetTokensExchangeService() As ExchangeService.TokensExchangeServiceClient
            Return New ExchangeService.TokensExchangeServiceClient
        End Function

        Public Shared Function GetWyreCustomerWalletService() As WyreCustomerWalletService
            Return GetService(Of WyreCustomerWalletService)()
        End Function

        Public Shared Function GetCustomerService() As CustomerService
            Return GetService(Of CustomerService)()
        End Function

        Public Shared Function GetRatesService() As IRatesService
            Return GetService(Of IRatesService)()
        End Function

        Public Shared Function GetBinanceRateService() As BinanceRateService
            Return GetService(Of BinanceRateService)()
        End Function

        Public Shared Function GetMessagesService() As MessagesService
            Return GetService(Of MessagesService)()
        End Function

        Public Shared Function GetStateDurationRulesService() As StateDurationRulesService
            Return GetService(Of StateDurationRulesService)()
        End Function

        Public Shared Function GetWyreApiKeyService() As WyreApiKeyService
            Return GetService(Of WyreApiKeyService)()
        End Function

        Public Shared Function GetCryptoCoinService() As CryptoCoinService
            Return GetService(Of CryptoCoinService)()
        End Function

        Public Shared Function GetCustomerAppService() As CustomerAppService
            Return GetService(Of CustomerAppService)()
        End Function

        Public Shared Function GetTransactionsService() As TransactionsService
            Return GetService(Of TransactionsService)()
        End Function

        Public Shared Function GetCustomerClosingService() As CustomerClosingService
            Return GetService(Of CustomerClosingService)()
        End Function

        Public Shared Function GetReserveWalletService() As ReserveWalletService
            Return GetService(Of ReserveWalletService)()
        End Function

        Public Shared Function GetAuthnService() As AuthnService
            Return GetService(Of AuthnService)()
        End Function

        Public Shared Function GetFinalizationTransactionService() As FinalizationTransactionService
            Return GetService(Of FinalizationTransactionService)()
        End Function

        Public Shared Function GetSpreadBookService() As SpreadBookService
            Return GetService(Of SpreadBookService)()
        End Function

        Public Shared Function GetSignerDealerService() As SignerDealerService
            Return GetService(Of SignerDealerService)()
        End Function

        Public Shared Function GetMpcRequestsService() As MpcRequestsService
            Return GetService(Of MpcRequestsService)()
        End Function

        Public Shared Function GetLogger() As ILogger
            Return TryGetService(Of ILogger)()
        End Function

        Public Shared Function GetWalletDetailsService() As WalletDetailsService
            Return GetService(Of WalletDetailsService)()
        End Function

        Public Shared Function GetInvestService() As InvestService
            Return GetService(Of InvestService)()
        End Function
    End Class
End Namespace