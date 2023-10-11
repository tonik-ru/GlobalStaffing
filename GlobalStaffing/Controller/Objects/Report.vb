Public Class Report
    Public Property id As Integer
    Public Property name As String
    Public Property creterias As New List(Of ReportCriteria)
    Public Property actions As New List(Of ReportAction)
End Class

Public Class ReportCriteria
    Public Property id As Integer
    Public Property name As String
    Public Property value As String
    Public Property values As List(Of String)
    Public Property group As String
    Public Property dataType As eCriteriaDataType
    Public Property dataValues As List(Of LookupItem)
    Public Property required As Boolean = True
    Public Enum eCriteriaDataType
        None = 0
        Text = 1
        Number = 2
        [Date] = 3
        SingleSelect = 4
        MultiSelect = 5
        Checkbox = 6
    End Enum
End Class

Public Class ReportAction
    Public Property id As Integer
    Public Property name As String
End Class

