Option Strict On
Imports System.Data.SqlClient
Imports System.Threading.Tasks
Imports GlobalStaffing.Core.CacheManager
Imports Soss.Client

Namespace Biz.Services
    Public Class SpreadBookService
        Inherits BaseService

        Public Async Function GetSpreadBook() As Task(Of Tuple(Of List(Of SpreadBookItem), List(Of SpreadBookItem)))
            Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetSpreadBook", Nothing).ConfigureAwait(False)
            Dim totals = ds.Tables(0).Select().Select(Function(x) SpreadBookItem.FromTotals(x)).ToList()
            Dim items = ds.Tables(1).Select().Select(Function(x) New SpreadBookItem(x)).ToList()
            Return New Tuple(Of List(Of SpreadBookItem), List(Of SpreadBookItem))(totals, items)
        End Function
    End Class
End Namespace