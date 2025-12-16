Imports GlobalStaffingCrypto
Imports GlobalStaffingService
Imports GlobalStaffing
Imports System.Data.SqlClient
Imports GlobalStaffingService.Model
Imports System.Configuration
Imports System.Threading
Imports System.CodeDom
Imports GlobalStaffingCrypto.Core
Imports System.Data.Odbc
Imports System.Text

<WorkingPeriod(15)>
Public Class CommonPendingTransactionHandler
    Inherits CommonHandlerBase

    Private lastException As Exception
    Private lastExceptionCount As Integer
    Private Shared pausedTransactionIDs As New HashSet(Of Integer)
    Private Shared HangedTransactions As New HashSet(Of Integer)
    Private Shared HangedTransactionsRunnerTask As Task

    Private Shared taskScheduled As New HashSet(Of Integer)
    Public Shared Function ReadyToRun() As Boolean
        Dim r = SessionBasket.IsNewTransactionWaiting
        'ExecutionTimeLogger.Log($"IsNewTransactionWaiting({r})", TimeSpan.Zero).GetAwaiter.GetResult()
        Return r
    End Function

    Private Shared syncRun As New SemaphoreSlim(1, 1)
    Protected Overrides Async Function RunAsync() As Task
        If Await syncRun.WaitAsync(0).ConfigureAwait(False) = False Then
            Await ExecutionTimeLogger.Log("CommonPendingTransactionHandler.RunAsync skipped", TimeSpan.Zero).ConfigureAwait(False)
            Return
        End If
        Dim stRun = ExecutionTimeLogger.Start()
        Try
            Dim pList As New List(Of SqlParameter)
            SessionBasket.IsNewTransactionWaiting = False
            Dim etReport = Await ExecutionTimeLogger.GetCollectedDataAsync().ConfigureAwait(False)
            Dim rpt As String = String.Join(vbCrLf, etReport.Select(Function(x) $"""{x.dt:yyyy/MM/dd HH:mm:ss.fff}""{vbTab}""{x.Action}""{vbTab}{x.executionTime}{vbTab}""{x.placeTag}"""))
            If Not String.IsNullOrEmpty(rpt) Then
                rpt &= vbCrLf
                IO.File.AppendAllText($"c:\Log\timeReport-{Now:yyyy-MM-dd}.txt", rpt)
                Await ExecutionTimeLogger.Stop($"WriteTimeLoggerReport({rpt.Length} chars)", stRun).ConfigureAwait(False)
            End If
            Dim st = ExecutionTimeLogger.Start()
            Dim DS As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactionForProcess", Nothing).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("SQL:spGetTransactionForProcess", st).ConfigureAwait(False)
            If DS.Tables.Count > 1 Then
                'Array.ForEach(DS.Tables(0).Select("id<90000"), Sub(x) DS.Tables(0).Rows.Remove(x))
                'Array.ForEach(DS.Tables(1).Select("transactionID<90000"), Sub(x) DS.Tables(1).Rows.Remove(x))
                st = ExecutionTimeLogger.Start()
                If DS.Tables(0).Rows.Count = 0 Then Return
                DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
                Dim insResult = Await InsertTransactions(DS.Tables(0).Select()).ConfigureAwait(False)
                Await ExecutionTimeLogger.Stop($"InsertTransactions [{String.Join(",", insResult)}]", st).ConfigureAwait(False)
                tLock.ExecuteLocked(Sub()
                                        Dim txToRemove = Transactions.Where(Function(x)
                                                                                Return (x.Value.confirmStatus = eTransactionStatus.Cancelled OrElse
                                                                                            x.Value.confirmStatus = eTransactionStatus.Complete) AndAlso
                                                                                            Handlers.ContainsKey(x.Key) = False AndAlso
                                                                                            HangedTransactions.Contains(x.Key) = False
                                                                            End Function).Select(Function(y) y.Key).ToList
                                        txToRemove.ForEach(Sub(x) Transactions.Remove(x))
                                    End Sub)
                Dim customerIDs As String = ""
                Dim ids As New List(Of GlobalStaffing.Transaction)

                tLock.ExecuteLocked(Sub()
                                        customerIDs = String.Join(",", Transactions.Select(Function(x) x.Value.CustomerID.ToString()).Distinct())
                                        ids = Transactions.Where(Function(x) Handlers.ContainsKey(x.Key) = False AndAlso (HangedTransactions.Contains(x.Key) = False OrElse x.Value.confirmDate.AddMinutes(5) > Now) AndAlso taskScheduled.Contains(x.Key) = False).Select(Function(x) x.Value).ToList
                                    End Sub)
                Await ExecutionTimeLogger.Stop($"InsertTransactions", st).ConfigureAwait(False)
                st = ExecutionTimeLogger.Start()
                Dim dsCust = Await LoadCustomers(customerIDs).ConfigureAwait(False)
                Await ExecutionTimeLogger.Stop("SQL:GetCustomers", st).ConfigureAwait(False)
                If ids.Count > 0 Then
                    ids.ForEach(Sub(x)
                                    If isTransactionPaused(x.id) Then Return
                                    If x.Hanged AndAlso x.confirmDate.AddMinutes(5) < Now Then
                                        HangedTransactions.Add(x.id)
                                    Else
                                        HangedTransactions.Remove(x.id)
                                        x.Hanged = False
                                        Task.Run(Async Sub()
                                                     Dim st1 = ExecutionTimeLogger.Start()
                                                     Dim instance As PendingTransactionHandler = Nothing
                                                     Dim lastError As Exception = Nothing
                                                     Service1.IncrementWorkingThreads(x.CustomerID)
                                                     Try

                                                         Dim cRow = dsCust.Tables(0).Select($"id={x.CustomerID}").FirstOrDefault()
                                                         If cRow Is Nothing Then
                                                             Logger.Log("CommonPendingTransactionHandler.RunAsync", $"The customer not loaded for transaction {x.id}")
                                                             Return
                                                         End If
                                                         Try
                                                             instance = Activator.CreateInstance(Of PendingTransactionHandler)()
                                                             instance.TaskName = $"PendingTransactionHandler customerid: {x.CustomerID} tID: {x.id}"
                                                             StartTime = Now
                                                             instance.StartTime = StartTime
                                                             Await HandlerBase.TaskListSync.ExecuteLockedAsync(Async Function()
                                                                                                                   HandlerBase.TaskList.Add(instance)
                                                                                                               End Function).ConfigureAwait(False)
                                                             instance.EndTime = DateTime.MinValue
                                                             instance.Init(cRow)

                                                             If instance.Customer.ActiveStatus = Customer.eActiveStatus.Active Then
                                                                 instance.CoinList = New List(Of CryptoCoin)(instance.Coins)
                                                             End If
                                                             Dim t = instance.RunTransactionAsync(x)
                                                             HandlerStarted(x.id, instance, t)
                                                             Await ExecutionTimeLogger.Stop($"TransactionProcessorStarted({x.id})", st1).ConfigureAwait(False)
                                                             st1 = ExecutionTimeLogger.Start()
                                                             Await t.ConfigureAwait(False)
                                                             Await ExecutionTimeLogger.Stop($"TransactionProcessorStopped({x.id})", st1).ConfigureAwait(False)
                                                         Catch e As ObjectDisposedException
                                                             lastError = New Exception($"handler hanged and disposed, customer:{x.CustomerID}, working time: {Now - StartTime}")
                                                             ExecutionTimeLogger.Stop($"TransactionProcessorWasDisposed({x.id})", st1).ConfigureAwait(False).GetAwaiter().GetResult()
                                                         Catch e As Exception
                                                             lastError = New Exception($"unexpected error, customer:{x.CustomerID} - {e.ToString}")
                                                             ExecutionTimeLogger.Stop($"TransactionProcessorStoppedWithException({x.id})", st1).ConfigureAwait(False).GetAwaiter().GetResult()
                                                         End Try
                                                         If instance IsNot Nothing Then
                                                             instance.EndTime = Now
                                                         End If

                                                         HandlerStopped(x.id)
                                                         If x.Outdated Then
                                                             SessionBasket.IsNewTransactionWaiting = True ' set the flag to process immediately
                                                         End If

                                                     Finally
                                                         Service1.DecrementWorkingThreads(x.CustomerID)
                                                     End Try

                                                     Try
                                                         If instance IsNot Nothing Then
                                                             Await HandlerBase.TaskListSync.ExecuteLockedAsync(Async Function() HandlerBase.TaskList.Remove(instance)).ConfigureAwait(False)
                                                             instance.Dispose()
                                                         End If
                                                     Catch
                                                     End Try

                                                     If x.Hanged Then
                                                         HangedTransactions.Add(x.id)
                                                     End If

                                                     If lastError IsNot Nothing Then
                                                         Logger.Log("CommonPendingTransactionHandler.RunAsync", lastError)
                                                     End If
                                                 End Sub)
                                        taskScheduled.Add(x.id)
                                        ExecutionTimeLogger.Stop($"Added task for ({x.id})", st).GetAwaiter().GetResult()
                                    End If
                                End Sub)
                End If
                If HangedTransactionsRunnerTask Is Nothing OrElse
                    HangedTransactionsRunnerTask.IsCanceled OrElse
                    HangedTransactionsRunnerTask.IsFaulted OrElse
                    HangedTransactionsRunnerTask.IsCompleted Then
                    HangedTransactionsRunnerTask = Task.Run(Async Sub()
                                                                Await HangedTransactionsRunner().ConfigureAwait(False)
                                                            End Sub)
                End If
                'Dim tasks As List(Of Task)
                'tasks = dsCust.Tables(0).Select.Select(Function(x) RunHandlerAsync(x)).ToList()
                'Await Task.WhenAll(tasks).ConfigureAwait(False)

            End If
        Catch ex As Exception
            If lastException Is Nothing OrElse lastException.Message <> ex.Message Then
                lastException = ex
                lastExceptionCount = 0
            Else
                lastExceptionCount += 1
            End If
            If ex.Message.Contains("This constraint cannot be enabled") AndAlso lastExceptionCount < 5 Then
                SessionBasket.IsNewTransactionWaiting = True
            Else
                Logger.Log("CommonPendingTransactionHandler.RunAsync", ex)
            End If
        Finally
            syncRun.Release()
            ExecutionTimeLogger.Stop($"CommonPendingTransactionHandler.RunAsync exited", stRun).GetAwaiter().GetResult()
        End Try
    End Function

    Private Shared syncHanged As New SemaphoreSlim(1, 1)
    Private Shared Async Function HangedTransactionsRunner() As Task
        If Await syncHanged.WaitAsync(0) = False Then
            Await ExecutionTimeLogger.Log("HangedTransactionsRunner skipped", TimeSpan.Zero).ConfigureAwait(False)
            Return
        End If
        Try
            Await Task.Delay(500).ConfigureAwait(False)
            While HangedTransactions.Any
                Try

                    Dim customerIDs = String.Join(",", Transactions.Values.Where(Function(x) HangedTransactions.Contains(x.id)).Select(Function(y) y.CustomerID).Distinct)

                    Dim dsCust As DataSet
                    Using CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                        dsCust = Await LoadCustomers(CN, customerIDs).ConfigureAwait(False)
                        Dim ids = HangedTransactions.ToArray
                        For Each id In ids
                            Dim x As Transaction = Nothing
                            For Each id1 In ids
                                tLock.ExecuteLocked(Sub()
                                                        Transactions.TryGetValue(id1, x)
                                                    End Sub)
                                If x IsNot Nothing AndAlso x.Outdated OrElse NeedRefresh(id1) Then
                                    HangedTransactions.Remove(id1)
                                    Transactions.Remove(id1)
                                    SessionBasket.IsNewTransactionWaiting = True
                                    ExecutionTimeLogger.Log($"Transaction data was outdated ({id1}). Handler restarted.", TimeSpan.Zero)
                                End If

                            Next
                            tLock.ExecuteLocked(Sub()
                                                    Transactions.TryGetValue(id, x)
                                                End Sub)
                            If Not HangedTransactions.Contains(id) Then Continue For
                            If x IsNot Nothing AndAlso isTransactionPaused(id) Then
                                x.Hanged = False
                                HangedTransactions.Remove(id)
                            End If
                            If x IsNot Nothing AndAlso isTransactionPaused(id) = False Then
                                Dim st1 = ExecutionTimeLogger.Start()
                                Dim instance As PendingTransactionHandler = Nothing
                                Dim lastError As Exception = Nothing
                                Dim cRow = dsCust.Tables(0).Select($"id={x.CustomerID}").FirstOrDefault()
                                If cRow Is Nothing Then
                                    Logger.Log("CommonPendingTransactionHandler.RunAsync", $"The customer not loaded for transaction {x.id}")
                                    Return
                                End If
                                Dim StartTime As Date
                                Service1.IncrementWorkingThreads(x.CustomerID)
                                Try
                                    Try
                                        instance = Activator.CreateInstance(Of PendingTransactionHandler)()
                                        instance.TaskName = $"PendingTransactionHandler customerid: {x.CustomerID} hanged tID: {x.id}"
                                        StartTime = Now
                                        instance.StartTime = StartTime
                                        Await HandlerBase.TaskListSync.ExecuteLockedAsync(Async Function()
                                                                                              HandlerBase.TaskList.Add(instance)
                                                                                          End Function).ConfigureAwait(False)
                                        instance.EndTime = DateTime.MinValue
                                        instance.Init(cRow)

                                        If instance.Customer.ActiveStatus = Customer.eActiveStatus.Active Then
                                            instance.CoinList = New List(Of CryptoCoin)(instance.Coins)
                                        End If
                                        Dim t = instance.RunTransactionAsync(x)
                                        HandlerStarted(x.id, instance, t)
                                        Await ExecutionTimeLogger.Stop($"HangedTransactionProcessorStarted({x.id})", st1).ConfigureAwait(False)
                                        st1 = ExecutionTimeLogger.Start()
                                        Await t.ConfigureAwait(False)
                                        Await ExecutionTimeLogger.Stop($"HangedTransactionProcessorStopped({x.id})", st1).ConfigureAwait(False)
                                    Catch e As ObjectDisposedException
                                        lastError = New Exception($"handler hanged and disposed, customer:{x.CustomerID}, working time: {Now - StartTime}")
                                        ExecutionTimeLogger.Stop($"HangedTransactionProcessorWasDisposed({x.id})", st1).ConfigureAwait(False).GetAwaiter().GetResult()
                                    Catch e As Exception
                                        lastError = New Exception($"unexpected error, customer:{x.CustomerID} - {e.ToString}")
                                        ExecutionTimeLogger.Stop($"HangedTransactionProcessorStoppedWithException({x.id})", st1).ConfigureAwait(False).GetAwaiter().GetResult()
                                    End Try
                                    If instance IsNot Nothing Then
                                        instance.EndTime = Now
                                    End If

                                    HandlerStopped(x.id)
                                    If Not x.Hanged Then
                                        HangedTransactions.Remove(x.id)
                                        SessionBasket.IsNewTransactionWaiting = True ' set the flag to process immediately
                                    End If
                                    If x.Outdated Then
                                        SessionBasket.IsNewTransactionWaiting = True ' set the flag to process immediately
                                    End If

                                Finally
                                    Service1.DecrementWorkingThreads(x.CustomerID)
                                End Try

                                Try
                                    If instance IsNot Nothing Then
                                        Await HandlerBase.TaskListSync.ExecuteLockedAsync(Async Function() HandlerBase.TaskList.Remove(instance)).ConfigureAwait(False)
                                        instance.Dispose()
                                    End If
                                Catch
                                End Try

                                If lastError IsNot Nothing Then
                                    Logger.Log("CommonPendingTransactionHandler.HangedTransactionsRunner", lastError)
                                End If
                                Await Task.Delay(500).ConfigureAwait(False)
                            End If
                        Next
                    End Using
                Catch ex As Exception
                    Logger.Log("CommonPendingTransactionHandler.HangedTransactionsRunner", ex)
                End Try
                Await Task.Delay(500).ConfigureAwait(False)
            End While
        Catch ex As Exception
            Logger.Log("CommonPendingTransactionHandler.HangedTransactionsRunner", ex)
        Finally
            syncHanged.Release()
        End Try
    End Function


    Protected Shared Handlers As New Dictionary(Of Integer, PendingTransactionHandler)
    Protected Shared HandlerTasks As New Dictionary(Of Integer, Task)

    Protected Shared Async Function isHandlerStarted(tID As Integer) As Task(Of Boolean)
        Return Await tLock.ExecuteLockedAsync(Async Function()
                                                  Return Handlers.ContainsKey(tID) OrElse taskScheduled.Contains(tID)
                                              End Function).ConfigureAwait(False)
    End Function

    Protected Shared Sub HandlerStarted(tID As Integer, handler As PendingTransactionHandler, task As Task)
        tLock.ExecuteLocked(Sub()
                                Handlers(tID) = handler
                                HandlerTasks(tID) = task
                                taskScheduled.Remove(tID)
                            End Sub)
    End Sub

    Public Shared Sub HandlerStopped(tID As Integer)
        tLock.ExecuteLocked(Sub()
                                If Handlers.ContainsKey(tID) Then
                                    Handlers.Remove(tID)
                                End If
                                If HandlerTasks.ContainsKey(tID) Then
                                    HandlerTasks.Remove(tID)
                                End If
                                SessionBasket.ServiceTransactionRefresh(tID) = False
                            End Sub)
    End Sub


    Protected Shared Transactions As New Dictionary(Of Integer, GlobalStaffing.Transaction)
    Protected Shared tLock As New SemaphoreSlim(1, 1)
    'Protected Shared dicNeedRefresh As New Dictionary(Of Integer, Boolean)

    Public Shared ReadOnly Property RunningTransactions As List(Of Integer)
        Get
            Dim retVal As List(Of Integer)
            tLock.ExecuteLocked(Sub()
                                    retVal = Transactions.Select(Function(x) x.Key).ToList
                                End Sub)
            Return retVal
        End Get
    End Property

    Friend Shared Property NeedRefresh(transactionID As Integer) As Boolean
        Get
            Return SessionBasket.ServiceTransactionRefresh(transactionID)
        End Get
        Set(value As Boolean)
            SessionBasket.ServiceTransactionRefresh(transactionID) = value
        End Set
    End Property

    Friend Shared Async Function InsertTransactions(rows As IEnumerable(Of DataRow)) As Task(Of List(Of String))
        Dim cn = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim output As New List(Of String)
        Await tLock.ExecuteLockedAsync(Async Function()
                                           Dim lastEx As Exception = Nothing
                                           Try
                                               Dim activeIDs = rows.Select(Function(x) GlobalStaffing.Common.ConvertInteger(x("id"))).ToList
                                               Dim idsToRemove = Transactions.Keys.Where(Function(x) Not activeIDs.Contains(x)).ToList()
                                               For Each tid In idsToRemove
                                                   output.Add($"{tid.ToString} removed")
                                                   Transactions.Remove(tid)
                                                   HangedTransactions.Remove(tid)
                                               Next
                                               For Each R In rows
                                                   Dim id = GlobalStaffing.Common.ConvertInteger(R("id"))
                                                   If Transactions.ContainsKey(id) = False Then
                                                       Dim T = New GlobalStaffing.Transaction(cn, R)
                                                       'If T.createDate.AddDays(2) < Now Then
                                                       '    T.Hanged = True
                                                       'End If
                                                       Transactions.Add(id, T)
                                                       output.Add($"{id.ToString} added{If(T.Hanged, " hanged", "")}")
                                                   Else
                                                       If Transactions(id).versionStamp < GlobalStaffing.Common.ConvertLong(R("versionStamp")) Then
                                                           Transactions(id).Outdated = True
                                                           NeedRefresh(id) = True ' outdated transaction will be removed when Handler processes NeedRefresh, it will be added next run
                                                           output.Add($"{id.ToString} outdated")
                                                       Else
                                                           ' don't update if handler was started already
                                                           If Handlers.ContainsKey(id) = False OrElse (Transactions(id).confirmStatus < 0 AndAlso CInt(R("confirmStatus")) > 0) Then
                                                               ' we come here only on first run after CommonPendingTransactionHandler was paused and then ran again
                                                               ' also we can come here if transaction was outdated we removed it and added again
                                                               Transactions(id).Update(R)
                                                               output.Add($"{id.ToString} updated")
                                                           Else
                                                               output.Add($"{id.ToString} skipped")
                                                           End If
                                                       End If
                                                   End If
                                               Next
                                           Catch ex As Exception
                                               lastEx = ex
                                           End Try
                                           If lastEx IsNot Nothing Then
                                               Await ExecutionTimeLogger.Log(lastEx.ToString, TimeSpan.Zero).ConfigureAwait(False)
                                           End If
                                       End Function).ConfigureAwait(False)
        Return output
    End Function

    Public Shared Async Function GetCustomerTransactions(cID As Integer) As Task(Of List(Of GlobalStaffing.Transaction))
        Return Await tLock.ExecuteLockedAsync(Async Function()
                                                  Return Transactions.Values.Where(Function(x) x.CustomerID = cID).ToList
                                              End Function).ConfigureAwait(False)
    End Function

    Public Shared Function RemoveTransaction(tID As Integer) As Boolean
        Dim retVal As Boolean = False
        tLock.ExecuteLocked(Sub()
                                retVal = Transactions.Remove(tID)
                                HangedTransactions.Remove(tID)
                            End Sub)
        Return retVal
    End Function

    Friend Shared Function isTransactionPaused(id As Integer) As Boolean
        Return pausedTransactionIDs.Contains(id)
    End Function

    Public Shared Sub TransactionSetPause(id As Integer, isPaused As Boolean)
        If isPaused Then
            pausedTransactionIDs.Add(id)
            ExecutionTimeLogger.Log($"Transaction {id} set paused", TimeSpan.Zero)
        Else
            pausedTransactionIDs.Remove(id)
            ExecutionTimeLogger.Log($"Transaction {id} set unpaused", TimeSpan.Zero)
        End If
    End Sub
    Friend Shared Sub OnStop()
        HangedTransactions.Clear()
        Transactions.Clear()
        pausedTransactionIDs.Clear()
        taskScheduled.Clear()
        Handlers.Clear()
        HandlerTasks.Clear()
    End Sub
End Class
