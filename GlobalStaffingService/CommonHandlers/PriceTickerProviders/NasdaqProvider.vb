Option Strict On
Imports System.Net
Imports System.Net.Http
Imports GlobalStaffing.Core
Imports GlobalStaffing.Ticker
Imports GlobalStaffingService.PriceTickerProviders.Nasdaq

Namespace PriceTickerProviders
    Public Class NasdaqProvider
        Implements ITickerProvider
        Public Async Function LoadPriceTickers(symbol As String) As Task(Of List(Of CandleDto)) Implements ITickerProvider.LoadPriceTickers
            Dim handler = New HttpClientHandler With
            {
                .AutomaticDecompression = DecompressionMethods.GZip Or DecompressionMethods.Deflate
            }
            Dim hc = New HttpClient(handler)
            Dim strStartDate = DateTime.UtcNow.Date.AddMonths(-1).ToString("yyyy-MM-dd")
            Dim encSymbol = Web.HttpUtility.UrlEncode(symbol)
            Dim url = $"https://api.nasdaq.com/api/quote/{encSymbol}/historical?assetclass=commodities&fromdate={strStartDate}&limit=9999"

            Dim strJson = Await hc.GetStringAsync(url).TimeoutAfter(60 * 1000).ConfigureAwait(False)
            Dim data = Newtonsoft.Json.JsonConvert.DeserializeObject(Of RootResponse)(strJson)
            If If(data?.status?.rCode, 0) <> 200 Then Throw New Exception($"Failed to load tickers")

            If data.data?.tradesTable?.rows Is Nothing Then Throw New Exception($"Failed to load tickers. Data is empty")

            Dim res = New List(Of CandleDto)
            For Each r In data.data.tradesTable.rows
                res.Add(New CandleDto With
                {
                    .Dt = r.date,
                    .Close = r.close,
                    .High = r.high,
                    .Low = r.low,
                    .Open = r.open
                })
            Next

            Return res
        End Function

    End Class
End Namespace