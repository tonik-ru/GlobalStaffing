Imports System.CodeDom
Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Reflection
Imports System.Threading
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports GlobalStaffingService.Model


Public Class TransactionProcessor
    Public Shared ExitRequested As Boolean = False
    Public Shared LatestTransactionID As Integer = 0
    Public Shared Logger As New Logger
    Public Shared ConnStr As String


    Protected Shared trList As New Dictionary(Of Integer, TransactionProcessor)
    Protected Shared dsT As New DataSet

    Protected T As Transaction


    Protected Sub New(R As DataRow)
        T = New Transaction(CN, R)
        Task.Run(AddressOf Process)
    End Sub

    Shared Sub New()
        ConnStr = ConfigurationManager.ConnectionStrings("db").ConnectionString
    End Sub


    Shared ReadOnly Property CN As SqlConnection
        Get
            Return New SqlConnection(ConnStr)
        End Get
    End Property
    Public Shared Async Function RunAsync() As Task
        While Not ExitRequested
            Try
                Await CheckNewTransactions().ConfigureAwait(False)
            Catch ex As Exception
                Logger.Log("TransactionProcessor.RunAsync", ex)
            End Try
            If Not ExitRequested Then Await Task.Delay(1000)
        End While
    End Function

    Private Shared Async Function CheckNewTransactions() As Task
        Dim cache As NamedCache = CacheFactory.GetCache(GlobalStaffing.SessionBasket.CacheName)
        Dim cachedID = CInt(cache.Retrieve("LatestTransactionID", False))
        If cachedID <> LatestTransactionID Then
            Await Task.Run(AddressOf LoadNew).ConfigureAwait(False)
            LatestTransactionID = cachedID
        End If
    End Function

    Private Shared Async Function LoadNew() As Task
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@customerID", -1))
        pList.Add(New SqlParameter("@type", -1))
        pList.Add(New SqlParameter("@status", -1))
        Dim DS As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", pList.ToArray).ConfigureAwait(False)
        If DS.Tables.Count < 2 Then Return

        DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
        dsT.Merge(DS, False, MissingSchemaAction.Add)

        Dim IDs = DS.Tables(0).Select().Select(Function(x) CInt(x("id"))).ToList()
        For Each id In IDs
            If trList.ContainsKey(id) Then Continue For

            Dim row = DS.Tables(0).Select($"id={id}").First
            Dim P As New TransactionProcessor(row)
            trList.Add(id, P)
        Next
    End Function

    Private Shared Async Function LoadTransaction(id As Integer) As Task
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@customerID", -1))
        pList.Add(New SqlParameter("@type", -1))
        pList.Add(New SqlParameter("@id", id))
        Dim DS As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", pList.ToArray).ConfigureAwait(False)
        If DS.Tables.Count < 2 Then Return
        If DS.Tables(0).Rows.Count = 0 Then
            Dim R = dsT.Tables(0).Select($"id={id}").FirstOrDefault()
            RemoveTransaction(R)
        Else
            DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
            dsT.Merge(DS, False, MissingSchemaAction.Add)
        End If
    End Function

    Private Shared Sub RemoveTransaction(R As DataRow)
        If R Is Nothing Then Return
        Dim detailsToRemove = dsT.Tables(1).Select($"transactionID={R("id")}").ToArray()
        For Each row In detailsToRemove
            dsT.Tables(1).Rows.Remove(row)
        Next
        dsT.Tables(0).Rows.Remove(R)
    End Sub

    Protected Shared Async Function LoadCustomers() As Task(Of DataSet)
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@getAll", 0))
        Dim ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", pList.ToArray).ConfigureAwait(False)
        ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
        ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))
        ds.Relations.Add(New DataRelation("LastBlocks", ds.Tables(0).Columns("id"), ds.Tables(4).Columns("customerID")))
        Return ds
    End Function

    Protected Shared Sync As New SemaphoreSlim(1, 1)

    Protected Shared Async Function GetCustomersDS() As Task(Of DataSet)
        Dim cache As NamedCache = CacheFactory.GetCache(GlobalStaffing.SessionBasket.CacheName)
        Dim ds As DataSet = Nothing
        Dim key = "TransactionProcessorCustomers"
        Await Sync.WaitAsync().ConfigureAwait(False)
        Try
            Try
                ds = CType(cache.Retrieve(key, False), DataSet)
            Catch
            End Try
            If ds IsNot Nothing Then Return ds
            ds = Await LoadCustomers().ConfigureAwait(False)
            cache.Insert(key, ds, New CreatePolicy(5, True), True, False)
        Finally
            Sync.Release()
        End Try
        Return ds
    End Function

    Private Function Defer(tm As TimeSpan) As Task
        Dim t = Task.Run(Async Sub()
                             Await Task.Delay(tm)
                             Await Me.Process().ConfigureAwait(False)
                         End Sub)
        Return t
    End Function

    Protected Async Function Process() As Task
        Try

            Await LoadTransaction(T.id).ConfigureAwait(False)

            Dim R = dsT.Tables(0).Select($"id={T.id}").FirstOrDefault()
            If R Is Nothing Then Return

            T = New Transaction(CN, R)

            If T.ConfirmStatus = eTransactionStatus.Cancelled OrElse T.ConfirmStatus = eTransactionStatus.Complete Then
                RemoveTransaction(R)
            End If

            Dim dsCustomers As DataSet = Nothing
            Await Sync.WaitAsync().ConfigureAwait(False)
            Try
                dsCustomers = Await GetCustomersDS().ConfigureAwait(False)
            Finally
                Sync.Release()
            End Try

            Dim custR As DataRow = dsCustomers.Tables(0).Select($"id={T.CustomerID}").First
            If Service1.isPaused(T.CustomerID) Then
                Defer(TimeSpan.FromMinutes(1))
                Return
            End If

            Dim instance As PendingTransactionHandler = Activator.CreateInstance(GetType(PendingTransactionHandler))
            instance.TaskName = "PendingTransactionHandler customerid: " & T.CustomerID.ToString()
            instance.StartTime = Now
            'Dim hri As HandlerRunInfo = Nothing
            'hri = New HandlerRunInfo With {.Instance = instance, .TaskName = instance.TaskName, .StartTime = Now, .CustomerId = T.CustomerID}
            instance.EndTime = DateTime.MinValue
            instance.Init(custR)
            If instance.Customer.ActiveStatus = Customer.eActiveStatus.Active Then
                instance.CoinList = New List(Of CryptoCoin)(instance.Coins)
            End If
            Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(T.CustomerID).ConfigureAwait(False)
            instance.Profiles = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).ToList

            If T.type = eTransactionType.Refund Then
                Return
            End If

            If Not Await instance.AllowProceed(T, dsT).ConfigureAwait(False) OrElse
               Not Await HandlerBase.LockTransaction(T.id).ConfigureAwait(False) Then
                Defer(TimeSpan.FromSeconds(2))
                Return
            End If

            Try
                Select Case T.confirmStatus
                    Case eTransactionStatus.Pending
                        If Await PendingTransactionHandler.AllowToProceed(CN, T.CustomerID, dsT).ConfigureAwait(False) Then
                            If dsT.Tables(0).Select($"customerID={T.CustomerID} and fromWallet='{T.fromAddress}' and confirmStatus<7 and id<{T.id} and fromCoinCode='{T.fromCoinCode}' and fromNetwork = '{T.fromNetwork}'").Length = 0 Then
                                Await instance.ProcessStep1(T).ConfigureAwait(False)
                            End If
                        End If
                    Case eTransactionStatus.Processing
                        Await instance.ProcessStep4(T).ConfigureAwait(False)
                    Case eTransactionStatus.ProcessingInt
                        Await instance.ProcessStep5(T).ConfigureAwait(False)
                    Case eTransactionStatus.Step6
                        Await instance.ProcessStep6(T).ConfigureAwait(False)
                    Case eTransactionStatus.Step7
                        Await instance.ProcessStep7(T).ConfigureAwait(False)
                    Case eTransactionStatus.SentToDestination
                        Await instance.ProcessStep8(T).ConfigureAwait(False)
                    Case eTransactionStatus.bbBurn
                        Await instance.ProcessStep9(T).ConfigureAwait(False)
                End Select
            Finally
                HandlerBase.ReleaseTransaction(T.id)
            End Try
        Catch ex As Exception
            Defer(TimeSpan.FromMinutes(1))
            Return
        End Try

        Defer(TimeSpan.FromSeconds(5))
    End Function
End Class
