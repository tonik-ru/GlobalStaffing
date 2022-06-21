Option Strict On
Imports GlobalStaffing.Ticker
Imports GlobalStaffing.DbAccess
Imports GlobalStaffing
Imports GlobalStaffingService.PriceTickerProviders

<WorkingPeriod(3600, 60)>
Public Class PriceTickerHandler
    Inherits CommonHandlerBase

    Dim symbols As String() = {"NG:NMX"}

    Public Sub New()

    End Sub

    Protected Overrides Async Function RunAsync() As Task
        Dim curCandleDates = Await GetCurrentCandleTimes().ConfigureAwait(False)
        curCandleDates = curCandleDates.Where(Function(x) symbols.Contains(x.Symbol)).ToList()

        For Each cd In curCandleDates
            Await ProcessSymbol(cd).ConfigureAwait(False)
        Next

    End Function

    Private Async Function ProcessSymbol(lcd As CandleInfo) As Task
        Logger.Info("PriceTickerHandler.ProcessSymbol", $"Processing symbol: {lcd.Symbol}, LCD: {lcd.MaxDate}")
        Dim provider = ResolveProvider(lcd)
        Dim candles = Await provider.LoadPriceTickers(lcd.Symbol).ConfigureAwait(False)

        Dim minDate = If(lcd.MaxDate, DateTime.UtcNow.Date.AddMonths(-1))
        Dim candlesToAdd = candles.Where(Function(x) x.Dt > minDate).ToList()
        If Not candlesToAdd.Any() Then Return

        candlesToAdd.ForEach(Sub(x) x.PairId = lcd.PairId)
        Dim jsStr = Newtonsoft.Json.JsonConvert.SerializeObject(candlesToAdd)
        Await DB.ExecuteNonQueryAsync(CN, "spSaveCandles", ParametersList.Create("jsonData", jsStr)).ConfigureAwait(False)
    End Function

    Private Function ResolveProvider(lcd As CandleInfo) As ITickerProvider
        If lcd.Symbol.EndsWith(":NMX") Then
            Return New NasdaqProvider()
        Else
            Throw New Exception($"Ticker Provider not found for {lcd.Symbol}")
        End If
    End Function

    Private Async Function GetCurrentCandleTimes() As Task(Of List(Of CandleInfo))
        Dim res = Await DB.ExecuteListAsync(Of CandleInfo)(CN, "spGetCandlesLastDate").ConfigureAwait(False)
        Return res
    End Function
End Class
