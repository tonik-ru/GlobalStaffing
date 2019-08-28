Imports System.Data.SqlClient
Imports GlobalStaffing
Imports System.Threading

<DailyStartTime("2 pm")>
Public Class DailyProxyHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim dt = Await DB.ExecuteDTAsync(CN, "spGetProxyList", New SqlParameter() {New SqlParameter("@checkSubject", 1)}).ConfigureAwait(False)
            Dim tasks = dt.Select.Select(Function(x) CheckProxy(x))
            Await Task.WhenAll(tasks).ConfigureAwait(False)
        Catch ex As Exception
            Logger.Log("DailyProxyHandler.RunAsync", ex)
        End Try
    End Function

    Private Shared sync As New SemaphoreSlim(1, 1)

    Protected Async Function CheckProxy(R As DataRow) As Task
        Try
            Dim id As Integer = Common.ConvertInteger(R("id"))
            Dim externalID As Integer = Common.ConvertInteger(R("externalID"))
            Dim type As Integer = Common.ConvertInteger(R("type"))
            Dim proxy As String = Common.ConvertString(R("proxy"))
            Dim status As Integer = Common.ConvertInteger(R("status"))
            Dim lastCheckDate As Date = Common.ConvertDate(R("lastCheckDate"))

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", id))
            pList.Add(New SqlParameter("@lastCheckDate", Now))
            If Await SessionBasket.ProxyCheckAsync(proxy).ConfigureAwait(False) Then
                pList.Add(New SqlParameter("@status", 1))
            Else
                pList.Add(New SqlParameter("@status", status + 1))
            End If
            Await sync.WaitAsync().ConfigureAwait(False)
            Try
                Await DB.ExecuteDTAsync(CN, "spSaveProxy", pList.ToArray).ConfigureAwait(False)
            Finally
                sync.Release()
            End Try

        Catch ex As Exception
            Logger.Log("DailyProxyHandler.CheckProxy", ex)
        End Try
    End Function
End Class
