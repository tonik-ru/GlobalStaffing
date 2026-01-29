Option Strict On
Imports System.Data.SqlClient
Imports System.ServiceModel.Configuration
Imports System.Threading.Tasks
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.DbAccess
Imports Soss.Client
Imports System.Runtime.CompilerServices

Namespace Biz.Services
    Public Class CustomerService
        Inherits BaseService

        Private Const cacheTimeoutMinutes As Integer = 60

        Public Shared logData As StringBuilder = Nothing

        Private Shared Sub Log(text As String, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "")
            If logData Is Nothing Then Return
            logData.AppendLine($"{Now:yyyy-MM-dd HH:mm:ss.fff} {text}  in {CallerName} at {CallerFilename}:{CallerLineNum}")
        End Sub

        Public Async Function GetById(id As Integer) As Task(Of Customer)
            Log($"GetById({id}) started")
            Try
                If id <= 0 Then Return Nothing
                Dim key = $"Cust_{id}"
                Dim ds = Await cache.GetOrAddWithPollingAsync(key, Function() GetCustomerImp(id), cacheTimeoutMinutes).ConfigureAwait(False)
                AddRelations(ds)
                Log($"GetById({id}) got data")
                If ds.Tables(0).Rows.Count = 0 Then
                    Throw New Exception($"Customer Id: {id} not found")
                End If

                Dim r = ds.Tables(0).Rows(0)
                Dim customer = CreateCustomer(r)
                Log($"GetById({id}) customer created")
                Return customer
            Catch ex As Exception
                Log($"GetById({id}) error: {ex.ToString()}")
                Throw
            Finally
                Log($"GetById({id}) finished")
            End Try
        End Function

        Private Async Function GetCustomerImp(id As Integer) As Task(Of DataSet)
            Log($"GetCustomerImp({id}) started")
            Try
                Return Await DB.ExecuteDSAsyncV2(CN, "spGetCustomers", ParametersList.Create("getAll", 1).Add("id", id)).ConfigureAwait(False)
            Catch ex As Exception
                Log($"GetCustomerImp({id}) error: {ex.ToString()}")
                Throw
            Finally
                Log($"GetCustomerImp({id}) finished")
            End Try
        End Function

        Public Sub ClearCache()
            Dim key = "AllCustomers"
            cache.Remove(key)
        End Sub

        Public Async Function GetAllAsync() As Task(Of List(Of Customer))
            Log("GetAllAsync started")
            Try
                Dim key = "AllCustomers"
                Dim ds = Await cache.GetOrAddWithPollingAsync(key, Async Function() Await GetAllImpAsync().ConfigureAwait(False), cacheTimeoutMinutes).ConfigureAwait(False)
                AddRelations(ds)
                Log("GetAllAsync got data")
                Dim tasks = ds.Tables(0).Select().Select(Function(r) CreateCustomerAsync(r))
                Log("GetAllAsync tasks created")
                Dim customers = (Await Task.WhenAll(tasks).ConfigureAwait(False)).ToList()
                Log("GetAllAsync tasks finished")
                Return customers
            Catch ex As Exception
                Log($"GetAllAsync error: {ex.ToString()}")
                Throw
            Finally
                Log("GetAllAsync finished")
            End Try
        End Function

        Public Async Function GetAllDSAsync() As Task(Of DataSet)
            Log("GetAllDSAsync started")
            Try
                Dim key = "AllCustomers"
                Dim ds = Await cache.GetOrAddWithPollingAsync(key, Async Function() Await GetAllImpAsync().ConfigureAwait(False), cacheTimeoutMinutes).ConfigureAwait(False)
                AddRelations(ds)
                Return ds
            Catch ex As Exception
                Log($"GetAllDSAsync error: {ex.ToString()}")
                Throw
            Finally
                Log("GetAllDSAsync finished")
            End Try
        End Function

        Public Function GetAll() As List(Of Customer)
            Log("GetAll started")
            Try
                Dim key = "AllCustomers"
                Dim ds = cache.GetOrAddWithPolling(key, Function() GetAllImp(), cacheTimeoutMinutes)
                AddRelations(ds)
                Log("GetAll got data")
                Dim filter As String = ""
                Dim customers = ds.Tables(0).Select(filter).Select(Function(r) CreateCustomer(r)) _
                .ToList()
                Return customers
            Catch ex As Exception
                Log($"GetAll error: {ex.ToString()}")
                Throw
            Finally
                Log("GetAll finished")
            End Try
        End Function

        Private Async Function GetAllImpAsync() As Task(Of DataSet)
            Return Await DB.ExecuteDSAsyncV2(CN, "spGetCustomers", ParametersList.Create("getAll", 1)).ConfigureAwait(False)
        End Function

        Private Function GetAllImp() As DataSet
            Return DB.ExecuteDS(CN, "spGetCustomers", ParametersList.Create("getAll", 1))
        End Function

        Private Function CreateCustomer(r As DataRow) As Customer
            Log($"CreateCustomer({r("id")}) started")
            Try
                Dim C = New Customer(r, r.GetChildRows("CustomerCoins"), r.GetChildRows("CustomerAccounts"))
                Log($"CreateCustomer({C.ID}) customer created")
                C.FeeServiceWallet = Common.ConvertString(r("feeServiceWallet"))
                Dim ds = GlobalStaffing.SessionBasket.Plaids(C.ID)
                Log($"CreateCustomer({C.ID}) got Plaids data")
                C.Plaids = ds.Tables(1).Select.Select(Function(x) New PlaidAccount(x)).ToList()
                C.PlaidTokens = ds.Tables(0).Select.Select(Function(x) New PlaidToken(x, C.Plaids)).ToList()
                Log($"CreateCustomer({C.ID}) Plaids populated")
                C.Apps = SessionBasket.Apps(C.ID).Select().Select(Function(x) New CustomerApp(x, "")).ToList()
                Log($"CreateCustomer({C.ID}) Apps populated")
                Dim dsProfiles = GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(C.ID).ConfigureAwait(False).GetAwaiter().GetResult()
                Log($"CreateCustomer({C.ID}) got Profiles")
                C.Profiles = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).ToList
                Log($"CreateCustomer({C.ID}) Profiles populated")
                C.Wallets = r.GetChildRows("CustomerAccounts").Select(Function(x) New CustomerAccount(x, C.Apps, C.Plaids)).ToList()
                Log($"CreateCustomer({C.ID}) Wallets populated")
                Return C
            Finally
                Log($"CreateCustomer({r("id")}) finished")
            End Try
        End Function

        Private Async Function CreateCustomerAsync(r As DataRow) As Task(Of Customer)
            Log($"CreateCustomerAsync({r("id")}) started")
            Try
                Dim C = New Customer(r, r.GetChildRows("CustomerCoins"), r.GetChildRows("CustomerAccounts"))
                Log($"CreateCustomerAsync({C.ID}) customer created")
                C.FeeServiceWallet = Common.ConvertString(r("feeServiceWallet"))
                Dim ds = GlobalStaffing.SessionBasket.Plaids(C.ID)
                Log($"CreateCustomerAsync({C.ID}) got Plaids data")
                C.Plaids = ds.Tables(1).Select.Select(Function(x) New PlaidAccount(x)).ToList()
                C.PlaidTokens = ds.Tables(0).Select.Select(Function(x) New PlaidToken(x, C.Plaids)).ToList()
                Log($"CreateCustomerAsync({C.ID}) Plaids populated")
                C.Apps = SessionBasket.Apps(C.ID).Select().Select(Function(x) New CustomerApp(x, "")).ToList()
                Log($"CreateCustomerAsync({C.ID}) Apps populated")
                Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(C.ID).ConfigureAwait(False)
                Log($"CreateCustomerAsync({C.ID}) got Profiles")
                C.Profiles = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).ToList
                Log($"CreateCustomerAsync({C.ID}) Profiles populated")
                C.Wallets = r.GetChildRows("CustomerAccounts").Select(Function(x) New CustomerAccount(x, C.Apps, C.Plaids)).ToList()
                Log($"CreateCustomerAsync({C.ID}) Wallets populated")
                Return C
            Finally
                Log($"CreateCustomer({r("id")}) finished")
            End Try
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
