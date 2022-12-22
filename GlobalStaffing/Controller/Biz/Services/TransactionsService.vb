Imports GlobalStaffing.DbAccess
Imports System.Threading.Tasks


Namespace Biz.Services
    Public Class TransactionsService
        Inherits BaseService

        Public Async Function GetTransactionById(id As Integer, customerId As Integer) As Task(Of Transaction)
            Dim pl = ParametersList.Create("id", id).Add("customerID", customerId).Add("type", -1)
            Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetTransactions", pl).ConfigureAwait(False)
            Dim tx = ds.Tables(0).Select().Select(Function(x) New Transaction(CN, x)).FirstOrDefault()
            Return tx
        End Function

    End Class
End Namespace
