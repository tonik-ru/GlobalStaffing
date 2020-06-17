
Imports System.Configuration
Imports System.Net

<WorkingPeriod(60)>
Public Class GasPriceHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim t1 = GlobalStaffing.SessionBasket.RecommendedGasPriceAsync(False)
            Dim gasPrice = Await GlobalStaffing.SessionBasket.RecommendedGasPriceAsync(False).ConfigureAwait(False)
            For Each pair In gasPrice
                GlobalStaffingCrypto.Eth.RecommendedGasPrice(pair.Key) = pair.Value
            Next
            Dim feeRate = Await GlobalStaffing.SessionBasket.RecommendedFeeRateAsync(False).ConfigureAwait(False)
            For Each pair In feeRate
                GlobalStaffingCrypto.Bitcoin.RecommendedFeeRate(pair.Key) = pair.Value
            Next

        Catch ex As Exception
            Logger.Log("GasPriceHandler.RunAsync", ex)
        End Try
    End Function
End Class
