Imports System.CodeDom
Imports System.Collections.Concurrent
Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Reflection
Imports System.Threading
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffingCrypto
Imports GlobalStaffingService.Model

<WorkingPeriod(15, 0)>
Public Class TransactionProcessor
    Public Shared ExitRequested As Boolean = False
    Public Shared LatestTransactionID As Integer
    Public Shared Logger As New Logger
    Public Shared ConnStr As String


    Protected Shared trList As New ConcurrentDictionary(Of Integer, TransactionProcessor)

    Protected T As Transaction

    Public Shared Property ServicePaused As Boolean
    Protected Property Handler As PendingTransactionHandler

    Protected Sub New(R As DataRow)
        Faulted = False
        T = New Transaction(CN, R)
        Task.Run(AddressOf Start)
    End Sub

    Private Async Function Start() As Task(Of Task)
        Dim dsCustomers As DataSet = Await GetCustomersDS().ConfigureAwait(False)

        Dim custR As DataRow = dsCustomers.Tables(0).Select($"id={T.CustomerID}").First

        Dim instance As PendingTransactionHandler = Activator.CreateInstance(GetType(PendingTransactionHandler))
        instance.TaskName = $"PendingTransactionHandler customerid: {T.CustomerID} TID: {T.id}"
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
        Handler = instance
        Dim tsk = Task.Run(AddressOf Process)
    End Function

    Shared Sub New()
        ConnStr = ConfigurationManager.ConnectionStrings("db").ConnectionString
    End Sub


    Shared ReadOnly Property CN As SqlConnection
        Get
            Return New SqlConnection(ConnStr)
        End Get
    End Property
    Public Shared Async Function RunAsync() As Task
        LatestTransactionID = -1
        While Not ExitRequested
            Try
                If Not ServicePaused Then
                    'Await CheckNewTransactions().ConfigureAwait(False)
                End If
                CheckNewCommands()
            Catch ex As Exception
                Logger.Log("TransactionProcessor.RunAsync", ex)
            End Try
            If Not ExitRequested Then Await Task.Delay(1000)
        End While
    End Function

    Private Shared WaitTask As Task

    Private Shared Sub CheckNewCommands()
        If WaitTask Is Nothing OrElse WaitTask.IsCompleted Then
            WaitTask = Task.Delay(TimeSpan.FromSeconds(30))
            Dim t = Task.Run(Async Function()
                                 Try
                                     Dim DT = Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "spGetCommands", {}).ConfigureAwait(False)
                                     Dim tasks = DT?.Select.Select(Async Function(x)
                                                                       Dim cmd = x("command").ToString
                                                                       Dim parts = Split(cmd)
                                                                       Await ParseAndExecuteCommand(parts).ConfigureAwait(False)
                                                                   End Function).ToList()
                                     Await Task.WhenAll(tasks).ConfigureAwait(False)
                                 Catch
                                     ' ignore any exception here
                                 End Try
                             End Function
                             )
        End If
    End Sub

    Private Shared Async Function ParseAndExecuteCommand(parts As IEnumerable(Of String)) As Task
        Dim ID As Integer
        If Not parts.Any Then Return
        Select Case parts(0).ToLower
            Case "pause", "p"
                If Not parts.Count < 2 Then Return
                Select Case parts(1).ToLower
                    Case "service", "s"
                        ServicePaused = True
                    Case "customer", "c"
                        If Integer.TryParse(parts(2), ID) Then
                            Service1.CustomerSetPause(ID, True)
                        End If
                    Case "transaction", "t"
                        If Integer.TryParse(parts(2), ID) Then
                            Dim p As TransactionProcessor = Nothing
                            If trList.TryGetValue(ID, p) Then
                                p.Paused = True
                            End If
                        End If
                End Select
            Case "unpause", "u"
                If Not parts.Count < 2 Then Return
                Select Case parts(1).ToLower
                    Case "service", "s"
                        ServicePaused = False
                    Case "customer", "c"
                        If Integer.TryParse(parts(2), ID) Then
                            Service1.CustomerSetPause(ID, False)
                        End If
                    Case "transaction", "t"
                        Dim p As TransactionProcessor = Nothing
                        If trList.TryGetValue(ID, p) Then
                            p.Paused = False
                        End If
                    Case "all", "a"
                        ' unpause transactions
                        Dim lst = trList.Where(Function(x) x.Value.Paused).ToList()
                        If lst.Any Then lst.ForEach(Sub(x) x.Value.Paused = False)
                        ' unpause customers
                        Dim lst2 = Service1.customerWorkingInfos.Where(Function(x) x.Value.Paused).ToList
                        If lst2.Any Then lst2.ForEach(Sub(x) Service1.CustomerSetPause(x.Key, False))
                        ' unpause service
                        ServicePaused = False
                End Select
            Case "clear", "c"
                If Not parts.Count < 2 Then Return
                Select Case parts(1).ToLower
                    Case "cache", "c"
                        If Not parts.Count < 3 Then Return
                        Select Case parts(2).ToLower
                            Case "applications", "apps", "ca"
                                If Not parts.Count < 4 Then Return
                                SessionBasket.Apps(CInt(parts(3))) = Nothing
                        End Select
                End Select
        End Select
    End Function

    Private Shared newTransactionsAwaiter As Task = Nothing
    Private Shared Async Function CheckNewTransactions() As Task(Of Task)
        Dim cachedID = ServiceFactory.GetTransactionsService().LatestTransactionID
        If cachedID <> LatestTransactionID OrElse newTransactionsAwaiter Is Nothing OrElse
newTransactionsAwaiter.status = TaskStatus.RanToCompletion OrElse
newTransactionsAwaiter.status = TaskStatus.Canceled OrElse
            newTransactionsAwaiter.status = TaskStatus.Faulted Then
            If newTransactionsAwaiter IsNot Nothing Then
                newTransactionsAwaiter.Dispose()
            End If
            newTransactionsAwaiter = Task.Delay(TimeSpan.FromMinutes(1))
            Await LoadNew().ConfigureAwait(False)
            LatestTransactionID = cachedID
        End If
    End Function

    Private Shared Async Function LoadNew() As Task
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@customerID", -1))
        pList.Add(New SqlParameter("@type", -1))
        pList.Add(New SqlParameter("@status", -1))
        Dim DS As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", pList.ToArray).ConfigureAwait(False)

        'Array.ForEach(DS.Tables(0).Select("id>74000"), Sub(x) DS.Tables(0).Rows.Remove(x))
        'Array.ForEach(DS.Tables(1).Select("transactionID>74000"), Sub(x) DS.Tables(1).Rows.Remove(x))

        DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))

        Dim IDs = DS.Tables(0).Select().Select(Function(x) CInt(x("id"))).ToList()
        If IDs.Count = 0 Then Return
        For Each id In IDs
            If trList.ContainsKey(id) Then Continue For

            Dim row = DS.Tables(0).Select($"id={id}").First
            Dim P As New TransactionProcessor(row)
            trList.TryAdd(id, P)
        Next
    End Function

    Private Shared Async Function LoadTransaction(id As Integer) As Task(Of DataSet)
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@customerID", -1))
        pList.Add(New SqlParameter("@type", -1))
        pList.Add(New SqlParameter("@id", id))
        Dim DS As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", pList.ToArray).ConfigureAwait(False)
        If DS.Tables.Count < 2 Then Return Nothing
        If DS.Tables(0).Rows.Count = 0 Then
            RemoveTransaction(id)
        Else
            DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
        End If
        Return DS
    End Function

    Private Shared Sub RemoveTransaction(id As Integer)
        Dim p As TransactionProcessor = Nothing
        trList.TryRemove(id, p)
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
                             Dim td = Task.Delay(tm)    ' start requested delay counter
                             ' now wait till requested delay will count off.
                             ' we will check if exit requested every second while waiting requested delay.
                             ' if so then exit immediately and skip transaction processing
                             While Await Task.WhenAny(Task.Delay(TimeSpan.FromSeconds(1)), td).ConfigureAwait(False) IsNot td
                                 If ExitRequested Then Return
                             End While
                             Await Me.Process().ConfigureAwait(False)
                         End Sub)
        Return t
    End Function

    Private _Paused As Boolean = False
    Public Property Paused As Boolean
        Get
            Return _Paused
        End Get
        Set(value As Boolean)
            Task.Run(Async Sub()
                         If _Paused AndAlso value = False Then
                             Await Reload().ConfigureAwait(False)
                         End If
                         _Paused = value
                     End Sub
                )
        End Set
    End Property

    Public Property Faulted As Boolean

    Private Async Function Reload() As Task
        Dim DS = Await LoadTransaction(T.id).ConfigureAwait(False)
        Dim R = DS.Tables(0).Select($"id={T.id}").FirstOrDefault()
        If R IsNot Nothing Then
            T = New Transaction(CN, R)
        End If
    End Function

    Protected Async Function Process() As Task
        Service1.IncrementWorkingThreads(T.CustomerID)
        Dim lastException As Exception = Nothing
        Try
            Try
                If Paused OrElse ServicePaused Then
                    Defer(TimeSpan.FromSeconds(2))
                    Return
                End If
                If Service1.isPaused(T.CustomerID) Then
                    Defer(TimeSpan.FromMinutes(1))
                    Return
                End If

                If Faulted Then Await Reload().ConfigureAwait(False)

                If T.confirmStatus = eTransactionStatus.Cancelled OrElse T.confirmStatus = eTransactionStatus.Complete Then
                    RemoveTransaction(T.id)
                    Return
                End If

                If T.type = eTransactionType.Refund Then
                    Return
                End If

                If Not Await AllowProceed().ConfigureAwait(False) OrElse
                Not Await HandlerBase.LockTransaction(T.id).ConfigureAwait(False) Then
                    Defer(TimeSpan.FromSeconds(2))
                    Return
                End If

                Try
                    Select Case T.confirmStatus
                        Case eTransactionStatus.Pending
                            If Await AllowToProceed().ConfigureAwait(False) Then
                                If T.type = eTransactionType.VendorAutoPay OrElse trList.Values.FirstOrDefault(Function(x) x.T.CustomerID = T.CustomerID AndAlso x.T.fromAddress.ToLower = T.fromAddress.ToLower AndAlso x.T.confirmStatus < 7 AndAlso x.T.id < T.id AndAlso x.T.fromCoinCode.ToLower = T.fromCoinCode.ToLower AndAlso x.T.fromNetwork.ToLower = T.fromNetwork.ToLower) Is Nothing Then
                                    Await Handler.ProcessStep1(T).ConfigureAwait(False)
                                End If
                            End If
                        Case eTransactionStatus.Processing
                            Await Handler.ProcessStep4(T).ConfigureAwait(False)
                        Case eTransactionStatus.ProcessingInt
                            Await Handler.ProcessStep5(T).ConfigureAwait(False)
                        Case eTransactionStatus.Step6
                            Await Handler.ProcessStep6(T).ConfigureAwait(False)
                        Case eTransactionStatus.Step7
                            Await Handler.ProcessStep7(T).ConfigureAwait(False)
                        Case eTransactionStatus.SentToDestination
                            Await Handler.ProcessStep8(T).ConfigureAwait(False)
                        Case eTransactionStatus.bbBurn
                            Await Handler.ProcessStep9(T).ConfigureAwait(False)
                    End Select
                Finally
                    HandlerBase.ReleaseTransaction(T.id)
                End Try
            Catch ex As Exception
                If ex.Message.Contains("Sending Fees") Then
                    Defer(TimeSpan.FromSeconds(5))
                    Return
                End If
                lastException = ex
                Faulted = True
            End Try
            If lastException IsNot Nothing Then
                Dim pList As New List(Of SqlParameter)
                Logger.Log("TransactionProcessor.Process", lastException)

                If lastException.ToString.Contains("TES: Validation errors") Then 'crypto.exchange can throw validation error
                    pList.Add(New SqlParameter("@exchangeTicketID", -2)) 'treat as cancel, because Exchange rejected to accept
                    pList.Add(New SqlParameter("@lastError", lastException.Message))
                ElseIf lastException.ToString.Contains("UVE:") Then
                    pList.Add(New SqlParameter("@lastError", lastException.Message))
                Else
                    pList.Add(New SqlParameter("@lastError", "Unexpected error: " & lastException.Message))
                End If

                Try
                    pList.Add(New SqlParameter("@id", T.id))
                    pList.Add(New SqlParameter("@customerID", T.CustomerID))
                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                    Dim dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(T, pList).ConfigureAwait(False)
                Catch ex As Exception
                    Logger.Log("PendingTransactionHandler.RunAsync.ExceptionHandler", ex)
                End Try
                Defer(TimeSpan.FromMinutes(1))
                Return
            End If

            If (T.confirmStatus = eTransactionStatus.Pending OrElse T.confirmStatus = eTransactionStatus.Step6) AndAlso T.createDate.AddDays(3) < Now Then
                Defer(TimeSpan.FromMinutes(30))
                Return
            End If
            Defer(TimeSpan.FromSeconds(5))
        Finally
            Service1.DecrementWorkingThreads(T.CustomerID)
        End Try
    End Function

    Private Async Function AllowToProceed() As Task(Of Boolean)
        Dim tl = trList.Values.Where(Function(x) x.T.CustomerID = T.CustomerID AndAlso x.T.type = eTransactionType.ServiceReplenish).ToList()
        If tl.Count = 0 Then Return True
        For Each tx As Transaction In tl.Select(Function(x) x.T)
            If tx.Details.Any Then
                Return False
            End If
        Next
        Return True
    End Function

    Private Async Function AllowProceed() As Task(Of Boolean)
        If Not Await Handler.AllowProceed(T, New List(Of Transaction), False).ConfigureAwait(False) Then Return False
        If T.type = eTransactionType.ServiceReplenish OrElse
                 T.type = eTransactionType.ServiceFee OrElse
                 T.type = eTransactionType.ServiceTax OrElse
                 T.type = eTransactionType.VendorAutoPay Then Return True
        If trList.Values.FirstOrDefault(Function(x) x.T.CustomerID = T.CustomerID AndAlso x.T.type = eTransactionType.VendorAutoPay) Is Nothing Then Return True
        If Handler.Wallets.FirstOrDefault(Function(x) x.address.ToLower = T.toAddress.ToLower AndAlso String.IsNullOrEmpty(x.bbAddress) = False) Is Nothing Then Return False
        Return True
    End Function
End Class
