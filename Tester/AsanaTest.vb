Imports Asana.Api.Models.DTO

Public Class AsanaTest
    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        Dim asana = New Asana.Api.AsanaApiClient("1/1202280228011780:cbfd734f9ba5d2e5a8ec8429b992328f")
        Dim spaces = asana.GetWorkspaces().Data.ToList
        Dim teams = asana.GetTeamsInWorkspace(spaces.FirstOrDefault(Function(x) x.name = "wattum.io").gid).Data.ToList
        Dim team = teams.FirstOrDefault(Function(x) x.name = "Management & Hosting *")
        Dim projects = asana.GetTeamProjects(team.gid).Data.ToList
        Dim project = projects.FirstOrDefault(Function(x) x.name = "Technical Support")

        Dim users = asana.GetUsersInTeam(team.gid).Data.ToList
        Dim user = users.FirstOrDefault(Function(x) x.name = "George Kubrikov")

        Dim allFields = asana.GetProjectCustomFieldSettingAsync(project.gid).GetAwaiter.GetResult
        Dim fields = New Dictionary(Of String, String)
        fields.Add("1202030155774713", "1202030155774715") '"Facility", "MyRig"
        fields.Add("1202030155774704", "1202030155774705") '"Type of activity" "Operational"
        fields.Add("1202042102069999", "1202042102070001") '"Priority", "Middle"
        Dim task = asana.CreateTask(New AsanaRequest(Of PushAsanaTask) With {.data = New PushAsanaTask() With {
                                                                    .approval_status = "pending",
                                                                    .assignee = user.gid,
                                                                    .name = "testing2",
                                                                    .notes = "testing connection" & vbCrLf & "second line",
                                                                    .custom_fields = fields,
                                                                    .due_at = #6/1/2022#.ToUniversalTime,
                                                                    .projects = New String() {project.gid}
                        }})

        Dim subT = asana.CreateSubTask(task.Data.gid, New AsanaRequest(Of PushAsanaTask) With {.data = New PushAsanaTask With {
                                                                    .approval_status = "pending",
                                                                    .name = "sub task",
                                                                    .notes = "testing sub task"}
                        })


        'asana.DuplicateTask()
    End Sub
End Class