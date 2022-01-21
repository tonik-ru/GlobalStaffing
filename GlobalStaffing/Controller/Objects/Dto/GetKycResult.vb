Public Class GetKycResult
    Public Property status As eLoginStatus
    Public Property errors As List(Of DataItem)
    Public Property data As Object
    Public Property lookup As Dictionary(Of String, List(Of LookupItem))
End Class
