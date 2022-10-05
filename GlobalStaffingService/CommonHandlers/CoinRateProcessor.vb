Option Strict On
Imports GlobalStaffing.Ticker
Imports GlobalStaffing.DbAccess
Imports GlobalStaffing
Imports GlobalStaffingService.PriceTickerProviders
Imports GlobalStaffingService.CoinRateProviders
Imports GlobalStaffing.Biz.Services

<WorkingPeriod(60, 20)>
Public Class CoinRateProcessor
    Inherits CommonHandlerBase

    Protected Overrides Function RunAsync() As Task
        Return ProcessRates()
    End Function

    Private Async Function ProcessRates() As Task
        Dim rateService = ServiceFactory.GetBinanceRateService()

        Dim rates = Await rateService.LoadRatesAndCacheResult().ConfigureAwait(False)

        Dim res = rates.Rates.Select(Function(x) New CoinRateDto With
            {
                .BaseAsset = x.BaseAsset,
                .QuoteAsset = x.QuoteAsset,
                .Rate = x.Rate
            }).ToList()

        Dim dataStr = Newtonsoft.Json.JsonConvert.SerializeObject(res)
        Dim pl = ParametersList.Create("date", DateTime.Now).Add("json", dataStr)

        Await DB.ExecuteNonQueryAsync(CN, "spSaveCoinRates", pl).ConfigureAwait(False)

    End Function
End Class
