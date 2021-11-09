Option Strict On
Imports System.Data.SqlClient
Imports System.Threading.Tasks
Imports GlobalStaffing.Core.CacheManager
Imports Soss.Client

Namespace Biz.Services.Accounting
    Public Class AccountingPlanService
        Inherits BaseService

        Public Function GetByCode(code As String) As AccountingPlan
            Dim items = LoadItems()
            Dim r = items.FirstOrDefault(Function(x) String.Compare(x.Code, code, True) = 0)
            If r Is Nothing Then
                ' reload from cache
                items = LoadItems(True)
                r = items.First(Function(x) String.Compare(x.Code, code, True) = 0)
            End If
            Return r
        End Function

        Private Function LoadItems(Optional forceReload As Boolean = False) As List(Of AccountingPlan)
            Return cache.GetOrAddWithPolling("AccountingPlan", Function() LoadItemsImp(), 1440, forceReload)
        End Function

        Private Function LoadItemsImp() As List(Of AccountingPlan)
            Dim dt = DB.ExecuteDTV2(CN, "spGetAccountingPlan")
            Dim res = dt.Select().Select(Function(x) New AccountingPlan(x)) _
                .ToList()
            Return res
        End Function
    End Class
End Namespace