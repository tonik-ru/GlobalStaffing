<Serializable>
Public Class Coin
    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        Id = r.Field(Of Integer)("Id")
        Code = r.Field(Of String)("Code")
        Decimals = r.Field(Of Integer)("Decimals")
    End Sub

    Public Property Id As Integer
    Public Property Code As String
    Public Property Decimals As Integer
End Class
