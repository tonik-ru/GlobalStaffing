Public Class getNFTPerfornaceResult
    Public Property coins As Dictionary(Of String, List(Of getNFTPerfornaceItem))
End Class

Public Class getNFTPerfornaceItem
    Public Property dt As DateTime
    Public Property units As Integer
    Public Property profit As Decimal
    Public Property rate As Decimal
End Class
