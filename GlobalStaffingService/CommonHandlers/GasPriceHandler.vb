
Imports System.Configuration
Imports System.Net

<WorkingPeriod(60)>
Public Class GasPriceHandler
    Inherits CommonHandlerBase

    Shared Sub New()
        GasPriceReady = False
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim _ratesService = GlobalStaffing.Biz.Services.ServiceFactory.GetRatesService()
            Await _ratesService.RefreshRates().ConfigureAwait(False)

            'Await GlobalStaffing.CoinRates.RefreshRatesAsync.ConfigureAwait(False)

            Await GlobalStaffing.GasMgr.RefreshGasPriceAsync().ConfigureAwait(False)

            GasPriceReady = True
        Catch ex As Exception
            Logger.Log("GasPriceHandler.RunAsync", ex)
        End Try
    End Function

    Public Shared Property GasPriceReady As Boolean
End Class
