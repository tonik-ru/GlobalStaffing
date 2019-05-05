<Serializable()>
Public Class Customer
    Public Property ID As Integer
    Public Property Name As String
    Public Property User As User
    Public Property Coins As List(Of KeyValuePair(Of String, String))
End Class
