Option Strict On
Imports System.Data.SqlClient
Imports System.Threading.Tasks
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.DbAccess
Imports Soss.Client

Namespace Biz.Services
    Public Class ConsolidationTransactionService
        Inherits BaseService

        Public Async Function GetConsolidationTransaction(id As Integer) As Task(Of ConsolidationTransaction)
            Dim pl = ParametersList.Create("id", id)
            Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spFindConsolidationTransactions", pl.ToArray())
            Dim txs = dt.Select().Select(Function(x) New ConsolidationTransaction(x)).ToList()
            Return txs.FirstOrDefault()
        End Function

        Public Async Function GetConsolidationTransactionByTransactionId(id As Integer) As Task(Of ConsolidationTransaction)
            Dim pl = ParametersList.Create("transactionId", id)
            Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spFindConsolidationTransactions", pl.ToArray())
            Dim txs = dt.Select().Select(Function(x) New ConsolidationTransaction(x)).ToList()
            Return txs.FirstOrDefault()
        End Function

        Public Async Function GetPendingConsolidationTransactions() As Task(Of List(Of ConsolidationTransaction))
            Dim pl = ParametersList.Create("isDone", False)
            Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spFindConsolidationTransactions", pl.ToArray())
            Dim txs = dt.Select().Select(Function(x) New ConsolidationTransaction(x)).ToList()
            Return txs
        End Function

    End Class
End Namespace