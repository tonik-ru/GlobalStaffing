Option Strict On
Imports GlobalStaffing.Biz.Services.Accounting
Imports GlobalStaffing.Core.CacheManager
Imports Soss.Client

Namespace Biz.Services
    Public Class ServiceFactory
        'actually we don't need singleton, but let it be singletons
        Private Shared coinService As Lazy(Of CoinService) = New Lazy(Of CoinService)()
        Private Shared accountingPlanService As Lazy(Of AccountingPlanService) = New Lazy(Of AccountingPlanService)()
        Private Shared accountingRegisterService As Lazy(Of AccountingRegisterService) = New Lazy(Of AccountingRegisterService)()
        Private Shared consolidationTransactionService As Lazy(Of ConsolidationTransactionService) = New Lazy(Of ConsolidationTransactionService)()
        Private Shared etherTokenService As Lazy(Of EtherTokenService) = New Lazy(Of EtherTokenService)()

        Public Shared Function GetCache() As NamedCache
            Return CacheFactory.GetCache(SessionBasket.CacheName)
        End Function

        Public Shared Function GetCoinService() As CoinService
            Return coinService.Value
        End Function

        Public Shared Function GetAccountingPlanService() As AccountingPlanService
            Return accountingPlanService.Value
        End Function

        Public Shared Function GetAccountingRegisterService() As AccountingRegisterService
            Return accountingRegisterService.Value
        End Function

        Public Shared Function GetConsolidationTransactionService() As ConsolidationTransactionService
            Return consolidationTransactionService.Value
        End Function

        Public Shared Function GetEtherTokenService() As EtherTokenService
            Return etherTokenService.Value
        End Function
    End Class
End Namespace