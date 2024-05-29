Option Strict On
Imports GlobalStaffing.Biz.Model
Imports System.Threading.Tasks

Namespace Biz.Services.Rates
    Public Interface IRateDataProvider
        Function GetAllPairs() As Task(Of SymbolsList)
        Function GetRates() As Task(Of RatesList)
        Function GetHistorySymbolRate(symbol As String, dt As Date) As Task(Of Decimal)
    End Interface
End Namespace