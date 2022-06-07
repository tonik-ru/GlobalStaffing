Public Class TicketBoard
    Public Property platform As eTicketPlatform
    Public Property id As Integer
    Public Property name As String
    Public Property departmentName As String
    Public Property tasks As List(Of LookupItem)

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow, platform As eTicketPlatform)
        Me.platform = platform
        id = R.Item("id")
        name = R.Item("name").ToString
        departmentName = R.Item("deptName").ToString
        tasks = R.GetChildRows("Tasks").Where(Function(x) x("id") > 0).OrderBy(Function(x) Common.ConvertInteger(x.Item("displayOrder"))).Select(Function(x) New LookupItem With {.ID = x("id"), .Value = x("name").ToString}).ToList
    End Sub

End Class

Public Enum eTicketPlatform
    None = 0
    SCE = 1
    Zammad = 2
End Enum
