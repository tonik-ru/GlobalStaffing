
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
            Dim t1 = GlobalStaffing.SessionBasket.RecommendedGasPriceAsync(False)
            Dim t2 = GlobalStaffing.SessionBasket.RecommendedFeeRateAsync(False)
            Await Task.WhenAll(t1, t2).ConfigureAwait(False)
            Dim gasPrice = t1.Result
            For Each pair In gasPrice
                GlobalStaffingCrypto.Eth.RecommendedGasPrice(pair.Key) = pair.Value
            Next
            Dim feeRate = t2.Result
            For Each pair In feeRate
                GlobalStaffingCrypto.Bitcoin.RecommendedFeeRate(pair.Key) = pair.Value
            Next
            GasPriceReady = True
        Catch ex As Exception
            Logger.Log("GasPriceHandler.RunAsync", ex)
        End Try
    End Function

    Public Shared Property GasPriceReady As Boolean
End Class
