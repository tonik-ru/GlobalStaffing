Imports GlobalStaffingCrypto
Imports GlobalStaffingService
Imports GlobalStaffing
Imports System.Data.SqlClient

<WorkingPeriod(60)>
Public Class CommonPendingTransactionHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@customerID", -1))
            pList.Add(New SqlParameter("@type", -1))
            pList.Add(New SqlParameter("@status", -1))
            Dim DS As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", pList.ToArray).ConfigureAwait(False)
            If DS.Tables.Count > 1 Then
                DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
                Dim customerIDs As String = String.Join(",", DS.Tables(0).Select().Select(Function(x) x("customerID").ToString()).Distinct())
                pList.Clear()
                pList.Add(New SqlParameter("@getAll", 0))
                pList.Add(New SqlParameter("@ids", customerIDs))
                Dim dsCust = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", pList.ToArray).ConfigureAwait(False)
                dsCust.Relations.Add(New DataRelation("CustomerCoins", dsCust.Tables(0).Columns("id"), dsCust.Tables(1).Columns("customerID")))
                dsCust.Relations.Add(New DataRelation("CustomerAccounts", dsCust.Tables(0).Columns("id"), dsCust.Tables(2).Columns("customerID")))
                dsCust.Relations.Add(New DataRelation("LastBlocks", dsCust.Tables(0).Columns("id"), dsCust.Tables(4).Columns("customerID")))
                Dim tasks As IEnumerable(Of Task)
                tasks = dsCust.Tables(0).Select.Select(Function(x) RunHandlerAsync(DS, x))
                Await Task.WhenAll(tasks).ConfigureAwait(False)

            End If
        Catch ex As Exception
            Logger.Log("CommonPendingTransactionHandler.RunAsync", ex)
        End Try
    End Function

    Private Shared Async Function RunHandlerAsync(DS As DataSet, R As DataRow) As Task
        Try
            Dim id As Integer = GlobalStaffing.Common.ConvertInteger(R("id"))
            If Not Service1.isPaused(id) Then
                Service1.IncrementWorkingThreads(id)
                Dim instance As HandlerBase = Nothing
                Dim lastError As Exception = Nothing
                Try
                    instance = Activator.CreateInstance(Of PendingTransactionHandler)()
                    instance.TaskName = "PendingTransactionHandler customerid: " & id
                    instance.StartTime = Now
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

                    Await DirectCast(instance, PendingTransactionHandler).Run2Async(DS).ConfigureAwait(False)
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
