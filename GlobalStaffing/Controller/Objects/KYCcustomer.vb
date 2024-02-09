<Serializable>
Public Class KYCcustomer
    Public Property id As Integer
    Public Property name As String
    Public Property activeStatus As Integer
    Public Property tierID As Integer
    Public Property balance As Decimal
    Public Property total As Decimal
    Public Property total30 As Decimal
    Public Property riskScore As Integer
    Public Property whiteListRules As New List(Of DataItem)
End Class
