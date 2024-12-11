Public Class SaveNFTAssetBulkResult
    Public Property errors As List(Of DataItem)
    Public Property matchFound As List(Of String)
    Public Property matchNotFound As List(Of String)
    Public Property skipped As Integer
    Public Property totalEntries As Integer
End Class
