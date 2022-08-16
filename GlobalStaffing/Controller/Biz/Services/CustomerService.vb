Option Strict On
Imports System.Data.SqlClient
Imports System.Threading.Tasks
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.DbAccess
Imports Soss.Client

Namespace Biz.Services
    Public Class CustomerService
        Inherits BaseService

        Public Async Function GetById(id As Integer) As Task(Of Customer)
            If id <= 0 Then Return Nothing
            Dim key = $"Cust_{id}"
            Return Await cache.GetOrAddWithPollingAsync(key, Function() GetCustomerImp(id), 60).ConfigureAwait(False)
        End Function

        Private Async Function GetCustomerImp(id As Integer) As Task(Of Customer)
            Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetCustomers", ParametersList.Create("getAll", 1).Add("id", id)).ConfigureAwait(False)
            ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
            ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))

            If ds.Tables(0).Rows.Count = 0 Then
                Throw New Exception($"Customer Id: {id} not found")
            End If

            Dim r = ds.Tables(0).Rows(0)
            Dim customer = New Customer(r, r.GetChildRows("CustomerCoins"), r.GetChildRows("CustomerAccounts"))
            Return customer
        End Function

        Public Async Function GetAll() As Task(Of List(Of Customer))
            Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetCustomers", ParametersList.Create("getAll", 1)).ConfigureAwait(False)
            ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
            ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))

            Dim customers = ds.Tables(0).Select().Select(Function(r) New Customer(r, r.GetChildRows("CustomerCoins"), r.GetChildRows("CustomerAccounts"))) _
                .ToList()
            Return customers
        End Function
    End Class
End Namespace
