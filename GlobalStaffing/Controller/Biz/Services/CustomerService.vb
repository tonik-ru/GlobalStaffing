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
            Dim ds = Await cache.GetOrAddWithPollingAsync(key, Function() GetCustomerImp(id), cacheTimeoutMinutes).ConfigureAwait(False)
            AddRelations(ds)

            If ds.Tables(0).Rows.Count = 0 Then
                Throw New Exception($"Customer Id: {id} not found")
            End If

            Dim r = ds.Tables(0).Rows(0)
            Dim customer = CreateCustomer(r)
            Return customer
        End Function

        Private Async Function GetCustomerImp(id As Integer) As Task(Of DataSet)
            Return Await DB.ExecuteDSAsyncV2(CN, "spGetCustomers", ParametersList.Create("getAll", 1).Add("id", id)).ConfigureAwait(False)
        End Function

        Public Sub ClearCache()
            Dim key = "AllCustomers"
            cache.Remove(key)
        End Sub

        Public Async Function GetAllAsync() As Task(Of List(Of Customer))
            Dim key = "AllCustomers"
            Dim ds = Await cache.GetOrAddWithPollingAsync(key, Async Function() Await GetAllImpAsync().ConfigureAwait(False), cacheTimeoutMinutes).ConfigureAwait(False)
            AddRelations(ds)

            Dim tasks = ds.Tables(0).Select().Select(Function(r) CreateCustomerAsync(r))
            Dim customers = (Await Task.WhenAll(tasks).ConfigureAwait(False)).ToList()
            Return customers
        End Function

        Public Async Function GetAllDSAsync() As Task(Of DataSet)
            Dim key = "AllCustomers"
            Dim ds = Await cache.GetOrAddWithPollingAsync(key, Async Function() Await GetAllImpAsync().ConfigureAwait(False), cacheTimeoutMinutes).ConfigureAwait(False)
            AddRelations(ds)
            Return ds
        End Function

        Public Function GetAll() As List(Of Customer)
            Dim key = "AllCustomers"
            Dim ds = cache.GetOrAddWithPolling(key, Function() GetAllImp(), cacheTimeoutMinutes)
            AddRelations(ds)
            Dim filter As String = ""
            Dim customers = ds.Tables(0).Select(filter).Select(Function(r) CreateCustomer(r)) _
                .ToList()
            Return customers
        End Function

        Private Async Function GetAllImpAsync() As Task(Of DataSet)
            Return Await DB.ExecuteDSAsyncV2(CN, "spGetCustomers", ParametersList.Create("getAll", 1)).ConfigureAwait(False)
        End Function

        Private Function GetAllImp() As DataSet
            Return DB.ExecuteDS(CN, "spGetCustomers", ParametersList.Create("getAll", 1))
        End Function

        Private Function CreateCustomer(r As DataRow) As Customer
            Dim C = New Customer(r, r.GetChildRows("CustomerCoins"), r.GetChildRows("CustomerAccounts"))
            C.FeeServiceWallet = Common.ConvertString(r("feeServiceWallet"))
            Dim ds = GlobalStaffing.SessionBasket.Plaids(C.ID)
            C.Plaids = ds.Tables(1).Select.Select(Function(x) New PlaidAccount(x)).ToList()
            C.PlaidTokens = ds.Tables(0).Select.Select(Function(x) New PlaidToken(x, C.Plaids)).ToList()
            C.Apps = SessionBasket.Apps(C.ID).Select().Select(Function(x) New CustomerApp(x, "")).ToList()
            Dim dsProfiles = GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(C.ID).ConfigureAwait(False).GetAwaiter().GetResult()
            C.Profiles = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).ToList
            C.Wallets = r.GetChildRows("CustomerAccounts").Select(Function(x) New CustomerAccount(x, C.Apps, C.Plaids)).ToList()
            Return C
        End Function

        Private Async Function CreateCustomerAsync(r As DataRow) As Task(Of Customer)
            Dim C = New Customer(r, r.GetChildRows("CustomerCoins"), r.GetChildRows("CustomerAccounts"))
            Dim ds = GlobalStaffing.SessionBasket.Plaids(C.ID)
            C.Plaids = ds.Tables(1).Select.Select(Function(x) New PlaidAccount(x)).ToList()
            C.PlaidTokens = ds.Tables(0).Select.Select(Function(x) New PlaidToken(x, C.Plaids)).ToList()
            C.Apps = SessionBasket.Apps(C.ID).Select().Select(Function(x) New CustomerApp(x, "")).ToList()
            Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(C.ID).ConfigureAwait(False)
            C.Profiles = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).ToList
            C.Wallets = r.GetChildRows("CustomerAccounts").Select(Function(x) New CustomerAccount(x, C.Apps, C.Plaids)).ToList()
            Return C
        End Function

        Private Sub AddRelations(ds As DataSet)
            If ds.Relations.Contains("CustomerCoins") = False Then ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
            If ds.Relations.Contains("CustomerAccounts") = False Then ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))
            If ds.Relations.Contains("LastBlocks") = False Then ds.Relations.Add(New DataRelation("LastBlocks", ds.Tables(0).Columns("id"), ds.Tables(4).Columns("customerID")))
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
