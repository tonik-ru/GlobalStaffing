Option Strict On
Imports System.Data.SqlClient
Imports System.Threading.Tasks
Imports GlobalStaffing.Core.CacheManager
Imports Soss.Client

Namespace Biz.Services.Accounting
    Public Class AccountingPlanService
        Inherits BaseService

        Public Function GetByCode(code As String) As AccountingPlan
            Dim coins = LoadItems()
            Dim r = coins.FirstOrDefault(Function(x) String.Compare(x.Code, code) = 0)
            If r Is Nothing Then
                coins = LoadItems(True)
                r = coins.First(Function(x) String.Compare(x.Code, code) = 0)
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