Public Class Report
    Public Property ID As Integer
    Public Property Name As String
    Public Property Creteria As New List(Of ReportCriteria)
End Class

Public Class ReportCriteria
    Public Property ID As Integer
    Public Property Name As String
    Public Property Value As String
    Public Property DataType As eCriteriaDataType
    Public Property DataValues As List(Of LookupItem)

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

