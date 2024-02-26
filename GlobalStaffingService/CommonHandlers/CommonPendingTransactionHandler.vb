Imports GlobalStaffingCrypto
Imports GlobalStaffingService
Imports GlobalStaffing
Imports System.Data.SqlClient
Imports GlobalStaffingService.Model

<WorkingPeriod(15)>
Public Class CommonPendingTransactionHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function ReadyToRun(hi As HandlerInfo) As Task(Of Boolean)
        Return SessionBasket.IsNewTransactionWaiting
    End Function
    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim pList As New List(Of SqlParameter)
            SessionBasket.IsNewTransactionWaiting = False
            'pList.Add(New SqlParameter("@customerID", -1))
            'pList.Add(New SqlParameter("@type", -1))
            'pList.Add(New SqlParameter("@status", -1))
            'Dim DS As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", pList.ToArray).ConfigureAwait(False)
            'If DS.Tables.Count > 1 Then
            '    'Array.ForEach(DS.Tables(0).Select("id<90000"), Sub(x) DS.Tables(0).Rows.Remove(x))
            '    'Array.ForEach(DS.Tables(1).Select("transactionID<90000"), Sub(x) DS.Tables(1).Rows.Remove(x))

            '    If DS.Tables(0).Rows.Count = 0 Then Return
            '    DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
            '    Dim customerIDs As String = String.Join(",", DS.Tables(0).Select().Select(Function(x) x("customerID").ToString()).Distinct())
            'pList.Clear()
            pList.Add(New SqlParameter("@getAll", 0))
            pList.Add(New SqlParameter("@pendingTransactionsOnly", 1))
            Dim dsCust = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", pList.ToArray).ConfigureAwait(False)
            dsCust.Relations.Add(New DataRelation("CustomerCoins", dsCust.Tables(0).Columns("id"), dsCust.Tables(1).Columns("customerID")))
            dsCust.Relations.Add(New DataRelation("CustomerAccounts", dsCust.Tables(0).Columns("id"), dsCust.Tables(2).Columns("customerID")))
            dsCust.Relations.Add(New DataRelation("LastBlocks", dsCust.Tables(0).Columns("id"), dsCust.Tables(4).Columns("customerID")))
                Dim tasks As List(Of Task)
            tasks = dsCust.Tables(0).Select.Select(Function(x) RunHandlerAsync(x)).ToList()
            'Await Task.WhenAll(tasks).ConfigureAwait(False)

            'End If
        Catch ex As Exception
            Logger.Log("CommonPendingTransactionHandler.RunAsync", ex)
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
                Dim instance As HandlerBase = Nothing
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
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@customerID", id))
                    pList.Add(New SqlParameter("@type", -1))
                    pList.Add(New SqlParameter("@status", -1))
                    Dim DSTrans As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(HandlerBase.CN, "spGetTransactions", pList.ToArray).ConfigureAwait(False)
                    DSTrans.Relations.Add(New DataRelation("Details", DSTrans.Tables(0).Columns("id"), DSTrans.Tables(1).Columns("transactionID")))
                    If DSTrans.Tables(0).Select($"sendTxDate is null and createDate>'{Today.AddDays(-3)}'").Length > 0 Then SessionBasket.IsNewTransactionWaiting = True
                    Await DirectCast(instance, PendingTransactionHandler).Run2Async(DSTrans).ConfigureAwait(False)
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
                        Await HandlerBase.TaskListSync.WaitAsync.ConfigureAwait(False)
                        Try
                            HandlerBase.TaskList.Remove(instance)
                        Finally
                            HandlerBase.TaskListSync.Release()
                        End Try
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

End Class
