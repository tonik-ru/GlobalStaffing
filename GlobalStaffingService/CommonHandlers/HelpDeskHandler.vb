Option Strict On
Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Xml.Serialization
Imports GlobalStaffing
Imports GlobalStaffing.DbAccess
Imports Newtonsoft.Json

<WorkingPeriod(900, 600)>
Public Class HelpDeskHandler
    Inherits CommonHandlerBase

    Private Shared zammadAccessURL As String = "https://zammad-prod.wattum.pro"
    Private Shared zammadAccessKey As String = "HFoItCTq8quBfJ3dmYI5ygSVuiNZzdxG35Y6Fu95t4GKriKKjG-QoDGYSWCLuxLX"
    Protected Overrides Async Function RunAsync() As Task
        Try

            Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetNftAssetTaskForClose", Nothing).ConfigureAwait(False)
            If DS.Tables(0).Rows.Count = 0 Then
                Return
            End If

            For Each R As DataRow In DS.Tables(0).Rows
                If GlobalStaffing.Common.ConvertInteger(R("platformID")) = eTicketPlatform.Asana Then
                    Dim asana = New Asana.Api.AsanaApiClient("1/1202280228011780:cbfd734f9ba5d2e5a8ec8429b992328f")
                    Dim asanaTask = Await asana.GetTaskAsync(R("taskID").ToString).ConfigureAwait(False)
                    If asanaTask.Data.completed Then
                        Dim userID As Integer = 1
                        Dim rows = DS.Tables(1).Select($"fname + ' ' + lname = '{asanaTask.Data.assignee.name}'")
                        If rows.Count > 0 Then
                            userID = GlobalStaffing.Common.ConvertInteger(rows(0)("id"))
                        End If
                        Dim pList = ParametersList.Create("@id", R("id")) _
                                        .Add("@closeBy", userID) _
                                        .Add("@customerID", R("customerID"))
                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveHelpDeskTasks", pList.ToArray).ConfigureAwait(False)
                    End If

                    Await Task.Delay(500).ConfigureAwait(False)

                ElseIf GlobalStaffing.Common.ConvertInteger(R("platformID")) = eTicketPlatform.Zammad Then
                    Dim zammadAccess = Zammad.Client.ZammadAccount.CreateBearerAccount(zammadAccessURL, zammadAccessKey)
                    Dim ticketClient = zammadAccess.CreateTicketClient

                    Try
                        Dim ticket = Await ticketClient.GetTicketAsync(GlobalStaffing.Common.ConvertInteger(R("taskID"))).ConfigureAwait(False)
                        If ticket.StateId.HasValue AndAlso ticket.StateId.Value = 4 Then 'closed
                            Dim pList = ParametersList.Create("@id", R("id")) _
                                            .Add("@closeBy", 1) _
                                            .Add("@customerID", R("customerID"))
                            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveHelpDeskTasks", pList.ToArray).ConfigureAwait(False)
                        End If
                    Catch ex As Exception
                        If ex.Message <> "Not Found" Then
                            Throw
                        End If
                    End Try
                End If

            Next

        Catch ex As Exception
            Logger.Log("AsanaHandler.RunAsync", ex)
        End Try
    End Function
End Class
