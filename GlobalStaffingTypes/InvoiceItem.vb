<Serializable>
Public Class InvoiceItem
    Public Property ID As Integer
    Public Property Item As String
    Public Property Price As Decimal
    Public Property Qty As Integer
    Public Property Description As String
    Public Property GroupName As String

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
