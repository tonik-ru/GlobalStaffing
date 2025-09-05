
Imports System.Threading.Tasks
Imports GlobalStaffing.Biz.Model

Namespace Biz.Services.Rates
    Public Interface IRatesService
        Function GetAmountFromFiatAsync(coinCode As String, fiatCode As String, fiatAmount As Decimal) As Task(Of Decimal)
        Function GetAmountFromCoinAsync(coinCode As String, fiatCode As String, amount As Decimal) As Task(Of Decimal)
        Function GetAmountFromCoinAsync(coinCode As String, fiatCode As String, amount As Decimal, dt As DateTime) As Task(Of Decimal)
        Function ConvertAmountAsync(fromCoinCode As String, toCoinCode As String, amount As Decimal) As Task(Of Decimal)
        Function RefreshRates() As Task
        Function GetExistingRates(Optional prov As RateProviderType? = Nothing) As Task(Of RatesList)
        Function CanConvert(fromCoinCode As String, toCoinCode As String) As Task(Of Boolean)
    End Interface
End Namespace