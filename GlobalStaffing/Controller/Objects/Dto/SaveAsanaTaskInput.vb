Public Class SaveAsanaTaskInput
    Public Property assetIDs As List(Of Integer)
    Public Property departmentID As String
    Public Property projectID As String
    Public Property userID As String
    Public Property dueDate As DateTime
    Public Property title As String
    Public Property description As String
    Public Property fields As List(Of LookupItem)
End Class
