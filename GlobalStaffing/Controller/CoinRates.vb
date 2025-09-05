Imports System.Data.SqlClient
Imports System.Net
Imports System.Threading.Tasks
Imports GlobalStaffing.Biz.Services.Rates
Imports Soss.Client

<Serializable>
Public Class CoinRates
    Private Shared _ratesService As IRatesService

    Public Property Key As String
    Public Property Rate As Decimal
    Public Property ExpirationTime As DateTime

    Shared Sub New()
        _ratesService = Biz.Services.ServiceFactory.GetRatesService()
    End Sub

    Public Sub New()

    End Sub

    Public Overrides Function ToString() As String
        Return Key & "-" & Rate
    End Function

    Public Shared Async Function GetAmountFromFiatAsync(coinCode As String, fiatCode As String, fiatAmount As Decimal) As Task(Of Decimal)
        Return Await _ratesService.GetAmountFromFiatAsync(coinCode, fiatCode, fiatAmount).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetAmountFromCoinAsync(coinCode As String, fiatCode As String, Amount As Decimal) As Task(Of Decimal)
        Return Await _ratesService.GetAmountFromCoinAsync(coinCode, fiatCode, Amount).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetAmountFromCoinAsync(coinCode As String, fiatCode As String, Amount As Decimal, dt As Date) As Task(Of Decimal)
        Return Await _ratesService.GetAmountFromCoinAsync(coinCode, fiatCode, Amount, dt).ConfigureAwait(False)
    End Function

    Public Shared Async Function ConvertAmountAsync(fromCoinCode As String, toCoinCode As String, fromAmount As Decimal) As Task(Of Decimal)
        Return Await _ratesService.ConvertAmountAsync(fromCoinCode, toCoinCode, fromAmount).ConfigureAwait(False)
    End Function

    Public Shared Async Function CanConvert(fromCoinCode As String, toCoinCode As String) As Task(Of Boolean)
        Return Await _ratesService.CanConvert(fromCoinCode, toCoinCode).ConfigureAwait(False)
    End Function
End Class
