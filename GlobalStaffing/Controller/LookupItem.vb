Public Class LookupItem
    Public Property ID As String
    Public Property Value As String
    Public Property Selected As Boolean
End Class

Public Class LookupItem2
    Public Property ID As Integer
    Public Property Value As String
    Public Property Selected As Boolean
End Class

Public Class LookupItemEx
    Inherits LookupItem
    Public Property Data1 As String
    Public Property Data2 As String
End Class