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
            Dim pl = ParametersList.Create("confirmStatus", eTransactionStatus.Pending)
            Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spFindConsolidationTransactions", pl.ToArray())
            Dim txs = dt.Select().Select(Function(x) New ConsolidationTransaction(x)).ToList()
            Return txs
        End Function

        Public Function ConfirmConsolidationTransaction(id As Integer, feeAmountFiat As Decimal) As Task
            Dim pl = ParametersList.Create("id", id) _
                .Add("feeAmountFiat", feeAmountFiat)
            Return DB.ExecuteDTAsyncV2(CN, "spConfirmConsolidationTransaction", pl.ToArray())
        End Function

    End Class
End Namespace