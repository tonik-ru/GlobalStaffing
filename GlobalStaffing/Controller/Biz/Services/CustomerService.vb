Option Strict On
Imports System.Data.SqlClient
Imports System.Threading.Tasks
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.DbAccess
Imports Soss.Client

Namespace Biz.Services
    Public Class CustomerService
        Inherits BaseService

        Private Const cacheTimeoutMinutes As Integer = 60

        Public Async Function GetById(id As Integer) As Task(Of Customer)
            If id <= 0 Then Return Nothing
            Dim key = $"Cust_{id}"
            Return Await cache.GetOrAddWithPollingAsync(key, Function() GetCustomerImp(id), cacheTimeoutMinutes).ConfigureAwait(False)
        End Function

        Private Async Function GetCustomerImp(id As Integer) As Task(Of Customer)
            Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetCustomers", ParametersList.Create("getAll", 1).Add("id", id)).ConfigureAwait(False)
            AddRelations(ds)

            If ds.Tables(0).Rows.Count = 0 Then
                Throw New Exception($"Customer Id: {id} not found")
            End If

            Dim r = ds.Tables(0).Rows(0)
            Dim customer = CreateCustomer(r)
            Return customer
        End Function

        Public Function GetAll() As List(Of Customer)
            Dim key = "AllCustomers"
            Return cache.GetOrAddWithPolling(key, Function() GetAllImp(), cacheTimeoutMinutes)
        End Function

        Private Async Function GetAllImpAsync() As Task(Of List(Of Customer))
            Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetCustomers", ParametersList.Create("getAll", 1)).ConfigureAwait(False)
            AddRelations(ds)

            Dim customers = ds.Tables(0).Select().Select(Function(r) CreateCustomer(r)) _
                .ToList()
            Return customers
        End Function

        Private Function GetAllImp() As List(Of Customer)
            Dim ds = DB.ExecuteDS(CN, "spGetCustomers", ParametersList.Create("getAll", 1))
            AddRelations(ds)

            Dim customers = ds.Tables(0).Select().Select(Function(r) CreateCustomer(r)) _
                .ToList()
            Return customers
        End Function

        Private Function CreateCustomer(r As DataRow) As Customer
            Return New Customer(r, r.GetChildRows("CustomerCoins"), r.GetChildRows("CustomerAccounts"))
        End Function

        Private Sub AddRelations(ds As DataSet)
            ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
            ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))
            ds.Relations.Add(New DataRelation("LastBlocks", ds.Tables(0).Columns("id"), ds.Tables(4).Columns("customerID")))
        End Sub

        Public Async Function GetAvailableBalanceAsync(customerId As Integer, walletAddress As String, coinCode As String, includePending As Boolean) As Task(Of CustomerBalance)
            Dim pl = ParametersList.Create("customerId", customerId) _
                .Add("walletAddress", walletAddress) _
                .Add("coinCode", coinCode) _
                .Add("includePending", includePending)
            Dim r = Await DB.ExecuteListAsync(Of CustomerBalance)(CN, "SELECT * FROM dbo.ftAvailableBalanaceV2(@customerId, @walletAddress, @coinCode, @includePending)", pl).ConfigureAwait(False)
            Return r.First()
        End Function
    End Class
End Namespace
