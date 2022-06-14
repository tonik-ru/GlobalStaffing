Option Strict On
Imports System.Data.SqlClient
Imports System.Threading.Tasks
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.DbAccess
Imports Soss.Client

Namespace Biz.Services
    Public Class CustomerService
        Inherits BaseService

        Public Async Function GetCustomer(id As Integer) As Task(Of Customer)
            Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetCustomers", ParametersList.Create("getAll", 0).Add("id", id)).ConfigureAwait(False)
            ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
            ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))

            Dim r = ds.Tables(0).Rows(0)
            Dim customer = New Customer(r, r.GetChildRows("CustomerCoins"), r.GetChildRows("CustomerAccounts"))
            Return customer
        End Function
    End Class
End Namespace
