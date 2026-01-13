<Serializable>
Public Class InvoiceItem
    Public Property id As Integer
    Public Property item As String
    Public Property price As Decimal
    Public Property qty As Integer
    Public Property description As String
    Public Property groupName As String

    Public Property startDate As DateTime
    Public Property endDate As DateTime
    Public Property indexValue As Decimal
    Public Property indexValue2 As Decimal
    Public Property indexValue3 As Decimal
    Public Property indexValue4 As Decimal

    Public Property status As eStatus

    Public Overrides Function ToString() As String
        Return Item & " - " & Qty & " - " & Price
    End Function
End Class
