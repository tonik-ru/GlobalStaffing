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
    Public Shared Function ReadyToRun() As Boolean
        Dim r = SessionBasket.IsNewTransactionWaiting
        'ExecutionTimeLogger.Log($"IsNewTransactionWaiting({r})", TimeSpan.Zero).GetAwaiter.GetResult()
        Return r
    End Function
    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim pList As New List(Of SqlParameter)
            SessionBasket.IsNewTransactionWaiting = False
            Dim st = ExecutionTimeLogger.Start()
            Dim etReport = Await ExecutionTimeLogger.GetCollectedDataAsync().ConfigureAwait(False)
            Dim rpt As String = String.Join(vbCrLf, etReport.Select(Function(x) $"""{x.dt:yyyy/MM/dd HH:mm:ss.fff}""{vbTab}""{x.Action}""{vbTab}{x.executionTime}{vbTab}""{x.placeTag}"""))
            If Not String.IsNullOrEmpty(rpt) Then
                rpt &= vbCrLf
                IO.File.AppendAllText($"c:\Log\timeReport-{Now:yyyy-MM-dd}.txt", rpt)
                Await ExecutionTimeLogger.Stop($"WriteTimeLoggerReport({rpt.Length} chars)", st).ConfigureAwait(False)
            End If
            st = ExecutionTimeLogger.Start()
            Dim DS As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactionForProcess", Nothing).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("SQL:spGetTransactionForProcess", st).ConfigureAwait(False)
            If DS.Tables.Count > 1 Then
                'Array.ForEach(DS.Tables(0).Select("id<90000"), Sub(x) DS.Tables(0).Rows.Remove(x))
                'Array.ForEach(DS.Tables(1).Select("transactionID<90000"), Sub(x) DS.Tables(1).Rows.Remove(x))
                st = ExecutionTimeLogger.Start()
                If DS.Tables(0).Rows.Count = 0 Then Return
                DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
                Dim insResult = Await InsertTransactions(DS.Tables(0).Select()).ConfigureAwait(False)
                tLock.ExecuteLocked(Sub()
                                        Dim txToRemove = Transactions.Where(Function(x)
                                                                                Return (x.Value.confirmStatus = eTransactionStatus.Cancelled OrElse
                                                                                                x.Value.confirmStatus = eTransactionStatus.Complete) AndAlso
                                                                                                Handlers.ContainsKey(x.Key) = False
                                                                            End Function).Select(Function(y) y.Key).ToList
                                        txToRemove.ForEach(Sub(x) Transactions.Remove(x))
                                    End Sub)
                Dim customerIDs As String = ""
                Dim ids As New List(Of GlobalStaffing.Transaction)

                tLock.ExecuteLocked(Sub()
                                        customerIDs = String.Join(",", Transactions.Select(Function(x) x.Value.CustomerID.ToString()).Distinct())
                                        ids = Transactions.Where(Function(x) Handlers.ContainsKey(x.Key) = False).Select(Function(x) x.Value).ToList
                                    End Sub)
                Await ExecutionTimeLogger.Stop($"InsertTransactions", st).ConfigureAwait(False)
                st = ExecutionTimeLogger.Start()
                pList.Clear()
                pList.Add(New SqlParameter("@getAll", 0))
                pList.Add(New SqlParameter("@ids", customerIDs))
                Dim dsCust = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", pList.ToArray).ConfigureAwait(False)
                dsCust.Relations.Add(New DataRelation("CustomerCoins", dsCust.Tables(0).Columns("id"), dsCust.Tables(1).Columns("customerID")))
                dsCust.Relations.Add(New DataRelation("CustomerAccounts", dsCust.Tables(0).Columns("id"), dsCust.Tables(2).Columns("customerID")))
                dsCust.Relations.Add(New DataRelation("LastBlocks", dsCust.Tables(0).Columns("id"), dsCust.Tables(4).Columns("customerID")))
                Await ExecutionTimeLogger.Stop("SQL:GetCustomers", st).ConfigureAwait(False)
                If ids.Count > 0 Then
                    ids.ForEach(Sub(x)
                                    Task.Run(Async Sub()
                                                 Dim st1 = ExecutionTimeLogger.Start()
                                                 Dim instance As PendingTransactionHandler = Nothing
                                                 Dim lastError As Exception = Nothing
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

                                                 Service1.DecrementWorkingThreads(x.CustomerID)

                                                 Try
                                                     If instance IsNot Nothing Then
                                                         Await HandlerBase.TaskListSync.ExecuteLockedAsync(Async Function() HandlerBase.TaskList.Remove(instance)).ConfigureAwait(False)
                                                         instance.Dispose()
                                                     End If
                                                 Catch
                                                 End Try

                                                 If lastError IsNot Nothing Then
                                                     Logger.Log("CommonPendingTransactionHandler.RunAsync", lastError)
                                                 End If
                                             End Sub)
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
        End Try
    End Function

    Private Shared Async Function RunHandlerAsync(R As DataRow) As Task
        Try
            Dim id As Integer = GlobalStaffing.Common.ConvertInteger(R("id"))
            Dim isStarted As Boolean = False
            Await HandlerBase.TaskListSync.WaitAsync()
            Try
                Dim oldInstance = HandlerBase.TaskList.FirstOrDefault(Function(x) TypeOf (x) Is PendingTransactionHandler AndAlso CType(x, PendingTransactionHandler).CustomerID = id)
                If oldInstance IsNot Nothing AndAlso oldInstance.EndTime = DateTime.MinValue AndAlso (Now - oldInstance.StartTime).TotalMinutes > 3 Then
                    HandlerBase.TaskList.Remove(oldInstance)
                    oldInstance.Dispose()
                End If
                isStarted = oldInstance IsNot Nothing
            Finally
                HandlerBase.TaskListSync.Release()
            End Try
            If isStarted Then Return
            If Not Service1.isPaused(id) Then
                Service1.IncrementWorkingThreads(id)
                Dim instance As PendingTransactionHandler = Nothing
                Dim lastError As Exception = Nothing
                Dim startTime As DateTime
                Try
                    instance = Activator.CreateInstance(Of PendingTransactionHandler)()
                    instance.TaskName = "PendingTransactionHandler customerid: " & id
                    startTime = Now
                    instance.StartTime = startTime
                    Await HandlerBase.TaskListSync.WaitAsync()
                    Try
                        HandlerBase.TaskList.Add(instance)
                    Finally
                        HandlerBase.TaskListSync.Release()
                    End Try
                    instance.EndTime = DateTime.MinValue
                    instance.Init(R)

                    If instance.Customer.ActiveStatus = Customer.eActiveStatus.Active Then
                        instance.CoinList = New List(Of CryptoCoin)(instance.Coins) ' Await CommonHandlerBase.GetCoinList.ConfigureAwait(False)
                    End If
                    tLock.ExecuteLocked(Function()
                                            If Transactions.Values.Any(Function(x) x.sendTxDate < #1/1/2000# AndAlso x.createDate > Today.AddDays(-3)) Then SessionBasket.IsNewTransactionWaiting = True
                                        End Function)

                    Await instance.Run3Async().ConfigureAwait(False)
                Catch e As ObjectDisposedException
                    lastError = New Exception("handler hanged and disposed, customer:" & id.ToString & ", working time: " & (Now - startTime).ToString())
                Catch e As Exception
                    lastError = New Exception("unexpected error, customer:" & id & " - " & e.ToString)
                End Try
                If instance IsNot Nothing Then
                    instance.EndTime = Now
                End If

                Service1.DecrementWorkingThreads(id)

                Try
                    If instance IsNot Nothing Then
                        Await HandlerBase.TaskListSync.ExecuteLockedAsync(Async Function() HandlerBase.TaskList.Remove(instance)).ConfigureAwait(False)
                        instance.Dispose()
                    End If
                Catch
                End Try

                If lastError IsNot Nothing Then
                    Throw lastError
                End If
            End If
        Catch ex As Exception
            Logger.Log("CommonPendingTransactionHandler.RunHandlerAsync", ex)
        End Try

    End Function

    Protected Shared Handlers As New Dictionary(Of Integer, PendingTransactionHandler)
    Protected Shared HandlerTasks As New Dictionary(Of Integer, Task)

    Protected Shared Async Function isHandlerStarted(tID As Integer) As Task(Of Boolean)
        Return Await tLock.ExecuteLockedAsync(Async Function()
                                                  Return Handlers.ContainsKey(tID)
                                              End Function).ConfigureAwait(False)
    End Function

    Protected Shared Sub HandlerStarted(tID As Integer, handler As PendingTransactionHandler, task As Task)
        tLock.ExecuteLocked(Sub()
                                Handlers(tID) = handler
                                HandlerTasks(tID) = task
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
                            End Sub)
    End Sub


    Protected Shared Transactions As New Dictionary(Of Integer, GlobalStaffing.Transaction)
    Protected Shared tLock As New SemaphoreSlim(1, 1)

    Protected Shared Async Function InsertTransactions(rows As IEnumerable(Of DataRow)) As Task(Of List(Of String))
        Dim cn = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim output As New List(Of String)
        Await tLock.ExecuteLockedAsync(Async Function()
                                           Dim lastEx As Exception = Nothing
                                           Try
                                               For Each R In rows
                                                   Dim id = GlobalStaffing.Common.ConvertInteger(R("id"))
                                                   If Transactions.ContainsKey(id) = False Then
                                                       Transactions.Add(id, New GlobalStaffing.Transaction(cn, R))
                                                       output.Add($"{id.ToString} added")
                                                   Else
                                                       ' don't update if handler was started already
                                                       If Handlers.ContainsKey(id) = False Then
                                                           ' we come here only on first run after CommonPendingTransactionHandler was paused and then ran again
                                                           Transactions(id).Update(R)
                                                           output.Add($"{id.ToString} updated")
                                                       Else
                                                           output.Add($"{id.ToString} skipped")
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
                            End Sub)
        Return retVal
    End Function
End Class
