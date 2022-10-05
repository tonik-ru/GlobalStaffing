Option Strict On
Imports GlobalStaffing.Ticker
Imports GlobalStaffing.DbAccess
Imports GlobalStaffing
Imports GlobalStaffingService.PriceTickerProviders
Imports GlobalStaffingService.CoinRateProviders
Imports GlobalStaffing.Biz.Services

<WorkingPeriod(60, 20)>
Public Class CoinRateHandler
    Inherits CommonHandlerBase

    Protected Overrides Function RunAsync() As Task
        Return ProcessRates()
    End Function

    Private Async Function ProcessRates() As Task
        Dim rateService = ServiceFactory.GetBinanceRateService()

        Dim rates = Await rateService.LoadRatesAndCacheResult().ConfigureAwait(False)

        Dim res = rates.Rates.Where(Function(x) x.Rate > 0) _
            .Select(Function(x) New CoinRateDto With
            {
                .BaseAsset = x.BaseAsset,
                .QuoteAsset = x.QuoteAsset,
                .Rate = x.Rate
            }).ToList()

        'if we dont have any USDC rates, take all BUSD rates and clone them to USDC
        If Not res.Any(Function(x) x.QuoteAsset = "USDC" OrElse x.BaseAsset = "USDC") Then
            Dim busdRates = res.Where(Function(x) x.QuoteAsset = "BUSD" OrElse x.BaseAsset = "BUSD").ToList()
            For Each r In busdRates
                res.Add(New CoinRateDto With
                        {
                            .BaseAsset = If(r.BaseAsset = "BUSD", "USDC", r.BaseAsset),
                            .QuoteAsset = If(r.QuoteAsset = "BUSD", "USDC", r.QuoteAsset),
                            .Rate = r.Rate
                        })
            Next
        End If

        Dim dataStr = Newtonsoft.Json.JsonConvert.SerializeObject(res)
        Dim pl = ParametersList.Create("date", DateTime.Now).Add("json", dataStr)

        Await DB.ExecuteNonQueryAsync(CN, "spSaveCoinRates", pl).ConfigureAwait(False)

    End Function
End Class
