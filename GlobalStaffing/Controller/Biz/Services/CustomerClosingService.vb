Option Strict On
Imports System.Data.SqlClient
Imports System.Threading.Tasks
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.CustClosing
Imports GlobalStaffing.DbAccess

Namespace Biz.Services
    Public Class CustomerClosingService
        Inherits BaseService

        Public Async Function SaveAsync(cc As CustomerClosing) As Task(Of CustomerClosing)
            Dim pl = ParametersList.Create("id", cc.Id) _
                .Add("createdByUserId", cc.CreatedByUserId) _
                .Add("customerId", cc.CustomerId) _
                .Add("gasStationBalanceFiat", cc.GasStationBalanceFiat) _
                .Add("gasStationTransactionId", cc.GasStationTransactionId) _
                .Add("closingFinishDt", cc.ClosingFinishDt) _
                .Add("estimatedWithdrawalFeeFiat", cc.EstimatedWithdrawalFeeFiat) _
                .Add("confirmstatus", cc.ConfirmStatus)
            If Not String.IsNullOrEmpty(cc.LastError) Then pl.Add("LastError", cc.LastError)
            If cc.Dt > #1/1/2000# Then pl.Add("dt", cc.Dt)

            Dim r = Await SaveAsync(pl).ConfigureAwait(False)
            cc.Id = r.Rows(0).Field(Of Integer)("id")
            If cc.Details IsNot Nothing Then
                cc.Details.ForEach(Function(x) x.CustomerClosingId = cc.Id)
            End If
            Return cc
        End Function
        Public Async Function SaveAsync(pl As ParametersList) As Task(Of DataTable)
            Return Await DB.ExecuteDTAsyncV2(CN, "spSaveCustomerClosing", pl).ConfigureAwait(False)
        End Function

        Public Async Function SaveDetailsAsync(d As CustomerClosingDetails) As Task(Of CustomerClosingDetails)
            Dim pl = ParametersList.Create("id", d.Id) _
                .Add("customerClosingId", d.CustomerClosingId) _
                .Add("amountCoin", d.AmountCoin) _
                .Add("amountFiat", d.AmountFiat) _
                .Add("withdrawalAddress", d.WithdrawalAddress) _
                .Add("transactionId", d.TransactionId) _
                .Add("balanceAmountCoin", d.BalanceAmountCoin) _
                .Add("balanceAmountFiat", d.BalanceAmountFiat) _
                .Add("customerAppId", d.CustomerAppId)

            Dim r = Await DB.ExecuteDTAsyncV2(CN, "spSaveCustomerClosingDetails", pl).ConfigureAwait(False)
            d.Id = r.Rows(0).Field(Of Integer)("id")
            Return d
        End Function

        Public Async Function GetPendingClosings() As Task(Of List(Of CustomerClosing))
            Dim pl = ParametersList.Create("confirmStatus", -1)
            Return Await FindImp(pl).ConfigureAwait(False)
        End Function

        Private Async Function FindImp(pl As ParametersList) As Task(Of List(Of CustomerClosing))
            Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetCustomerClosings", pl).ConfigureAwait(False)
            ds.Relations.Add("Details", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerClosingId"))

            Return ds.Tables(0).Select().Select(Function(x) New CustomerClosing(x)).ToList()
        End Function

        Public Async Function FindClosingsByCustomer(customerId As Integer) As Task(Of List(Of CustomerClosing))
            Dim pl = ParametersList.Create("customerId", customerId)
            Return Await FindImp(pl).ConfigureAwait(False)
        End Function

        Public Async Function SaveStatus(cc As CustomerClosing) As Task(Of DataTable)
            Dim pl = ParametersList.Create("id", cc.Id) _
                .Add("ConfirmStatus", cc.ConfirmStatus)

            Return Await SaveAsync(pl).ConfigureAwait(False)
        End Function
    End Class
End Namespace