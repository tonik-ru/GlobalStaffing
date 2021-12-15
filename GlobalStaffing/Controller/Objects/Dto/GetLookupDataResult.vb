Public Class GetLookupDataResult
    Public Property history As List(Of LookupItem)
    Public Property status As List(Of LookupItem)
    Public Property language As List(Of LookupItem)
    Public Property tier As List(Of LookupItem)
    Public Property feeRules As List(Of LookupItem)
    Public Property questions As Dictionary(Of Integer, List(Of LookupItem))
    Public Property proxyZones As List(Of LookupItem)
End Class
