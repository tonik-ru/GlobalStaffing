Option Strict On
Imports System.Data.SqlClient
Imports System.Threading.Tasks
Imports GlobalStaffing.CustClosing
Imports GlobalStaffing.DbAccess

Namespace Biz.Services
    Public Class FinalizationTransactionService
        Inherits BaseService

        Public Async Function SaveTransaction(ft As FinalizationTransaction) As Task(Of FinalizationTransaction)
            Dim pl = ParametersList.Create("@id", ft.Id) _
                .Add("@ParentTransactionId", ft.ParentTransactionId) _
                .Add("@FinalizationTxId", ft.FinalizationTxId) _
                .Add("@FinalizationRawTx", ft.FinalizationRawTx) _
                .Add("@TxId", ft.TxId) _
                .Add("@CoinCode", ft.CoinCode) _
                .Add("@Network", ft.Network) _
                .Add("@Status", ft.Status)

            Dim r = Await DB.ExecuteDTAsyncV2(CN, "spSaveFinalizationTransaction", pl).ConfigureAwait(False)
            ft.Id = r.Rows(0).Field(Of Integer)("id")
            Return ft
        End Function

        Public Function FindPendingTransactions() As Task(Of List(Of FinalizationTransaction))
            Dim pl = ParametersList.Create("@pendingOnly", True)
            Return FindImp(pl)
        End Function

        Public Function FindByParentTransactionId(parentTransactionId As Integer) As Task(Of List(Of FinalizationTransaction))
            Dim pl = ParametersList.Create("@parentTransactionId", parentTransactionId)
            Return FindImp(pl)
        End Function

        Private Async Function FindImp(pl() As SqlParameter) As Task(Of List(Of FinalizationTransaction))
            Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spFindFinalizationTransactions", pl).ConfigureAwait(False)

            Return ds.Tables(0).Select().Select(Function(x) New FinalizationTransaction(x)).ToList()
        End Function

    End Class
End Namespace