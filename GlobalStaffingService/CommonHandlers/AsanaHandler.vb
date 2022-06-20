Option Strict On
Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Xml.Serialization
Imports GlobalStaffing
Imports GlobalStaffing.DbAccess
Imports Newtonsoft.Json

<WorkingPeriod(900, 600)>
Public Class AsanaHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try

            Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetNftAssetTaskForClose", Nothing).ConfigureAwait(False)
            If DS.Tables(0).Rows.Count = 0 Then
                Return
            End If

            For Each R As DataRow In DS.Tables(0).Select("platformID = " & eTicketPlatform.Asana)
                Dim asana = New Asana.Api.AsanaApiClient("1/1202280228011780:cbfd734f9ba5d2e5a8ec8429b992328f")
                Dim asanaTask = Await asana.GetTaskAsync(R("taskID").ToString).ConfigureAwait(False)
                If asanaTask.Data.completed Then
                    Dim userID As Integer = 1
                    Dim rows = DS.Tables(1).Select($"fname + ' ' + lname = '{asanaTask.Data.assignee.name}'")
                    If rows.Count > 0 Then
                        userID = GlobalStaffing.Common.ConvertInteger(rows(0)("id"))
                    End If
                    Dim pList = ParametersList.Create("@id", R("id")) _
                                    .Add("@closeBy", userID)
                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveNftAssetTask", pList.ToArray).ConfigureAwait(False)
                End If

                Await Task.Delay(500).ConfigureAwait(False)
            Next

        Catch ex As Exception
            Logger.Log("AsanaHandler.RunAsync", ex)
        End Try
    End Function
End Class
