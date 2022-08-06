<Serializable>
Public Class AsanaTeam
    Public Property Name As String
    Public Property ID As String
    Public Property Projects As List(Of AsanaProject)
    Public Property Users As List(Of User)


    <Serializable>
    Public Class AsanaProject
        Public Property Name As String
        Public Property ID As String

        Public Property Fields As List(Of CustomField)
    End Class

    <Serializable>
    Public Class User
        Public Property ID As String
        Public Property Name As String
    End Class

    <Serializable>
    Public Class CustomField
        Public Property ID As String
        Public Property Name As String
        Public Property Required As Boolean
        Public Property Type As String
        Public Property Choices As List(Of CustomFieldChoice)
    End Class

    <Serializable>
    Public Class CustomFieldChoice
        Public Property ID As String
        Public Property Name As String
        Public Property Color As String
    End Class
End Class


Public Class asanaTeamView
    Public Sub New()
    End Sub
    Public Sub New(Source As AsanaTeam)
        Me.id = Source.ID
        Me.name = Source.Name
        Me.users = Source.Users.Select(Function(x) New User With {.ID = x.ID, .Name = x.Name}).ToList
        Me.projects = Source.Projects.Select(Function(x)
                                                 Return New asanaProject With {.ID = x.ID,
                                                 .Name = x.Name,
                                                 .Fields = x.Fields.Select(Function(z)
                                                                               Return New customField With {.id = z.ID,
                                                                               .name = z.Name,
                                                                               .type = z.Type,
                                                                               .required = z.Required,
                                                                               .choices = z.Choices?.Select(Function(y)
                                                                                                                Return New customFieldChoice With {.id = y.ID,
                                                                                                               .color = y.Color,
                                                                                                               .name = y.Name}
                                                                                                            End Function)?.ToList}
                                                                           End Function).ToList}
                                             End Function).ToList
    End Sub

    Public Property name As String
    Public Property id As String
    Public Property projects As List(Of asanaProject)
    Public Property users As List(Of User)

    Public Class asanaProject
        Public Property name As String
        Public Property id As String

        Public Property fields As List(Of CustomField)
    End Class

    Public Class user
        Public Property id As String
        Public Property name As String
    End Class

    Public Class customField
        Public Property id As String
        Public Property name As String
        Public Property required As Boolean
        Public Property type As String
        Public Property choices As List(Of customFieldChoice)
    End Class

    Public Class customFieldChoice
        Public Property id As String
        Public Property name As String
        Public Property color As String
    End Class
End Class
