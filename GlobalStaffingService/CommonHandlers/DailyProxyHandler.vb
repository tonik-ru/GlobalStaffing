Imports System.Data.SqlClient
Imports GlobalStaffing
Imports System.Threading

<DailyStartTime("2 pm")>
Public Class DailyProxyHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim dt = Await DB.ExecuteDTAsync(CN, "spGetProxyList", New SqlParameter() {New SqlParameter("@checkSubject", 1)}).ConfigureAwait(False)
            'Dim tasks = dt.Select.Select(Function(x) CheckProxy(x))
            'Await Task.WhenAll(Tasks).ConfigureAwait(False)

            Parallel.ForEach(dt.Select(""), New ParallelOptions() With {.MaxDegreeOfParallelism = 10}, Sub(x)
                                                                                                           CheckProxy(x).GetAwaiter.GetResult()
                                                                                                       End Sub)
        Catch ex As Exception
            Logger.Log("DailyProxyHandler.RunAsync", ex)
        End Try
    End Function

    Private Shared sync As New SemaphoreSlim(1, 1)

    Protected Async Function CheckProxy(R As DataRow) As Task
        Try
            Dim proxy As String = GlobalStaffing.Common.ConvertString(R("proxy"))
            Dim pList As New List(Of SqlParameter)
            If Await SessionBasket.ProxyCheckAsync(proxy).ConfigureAwait(False) Then
                pList.Add(New SqlParameter("@status", -1))
            Else
                pList.Add(New SqlParameter("@status", 1))
            End If
            pList.Add(New SqlParameter("@proxy", proxy))
            Await sync.WaitAsync().ConfigureAwait(False)
            Try
                Await DB.ExecuteDTAsync(CN, "spSaveProxyStatus", pList.ToArray).ConfigureAwait(False)
            Finally
                sync.Release()
            End Try

        Catch ex As Exception
            Logger.Log("DailyProxyHandler.CheckProxy", ex)
        End Try
    End Function
End Class
