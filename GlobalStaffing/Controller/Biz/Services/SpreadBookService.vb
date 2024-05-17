Option Strict On
Imports System.Data.SqlClient
Imports System.Threading.Tasks
Imports GlobalStaffing.Core.CacheManager
Imports Soss.Client

Namespace Biz.Services
    Public Class SpreadBookService
        Inherits BaseService

        Public Async Function GetSpreadBook() As Task(Of SpreadBookPack)
            Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetSpreadBook", Nothing).ConfigureAwait(False)
            Dim totals = ds.Tables(0).Select().Select(Function(x) SpreadBookItem.FromTotals(x)).ToList()
            Dim inProgress = ds.Tables(1).Select().Select(Function(x) New SpreadBookItem(x)).ToList()
            'we need this for reserves, but do not need for liability handler
            Dim notProcessedItems = ds.Tables(2).Select().Select(Function(x) SpreadBookItem.FromTotals(x)).ToList()
            Return New SpreadBookPack With {.Pending = totals, .InProgress = inProgress, .NotProcessed = notProcessedItems}
        End Function
    End Class
End Namespace