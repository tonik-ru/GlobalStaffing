<Serializable>
Public Class Coin
    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        Id = r.Field(Of Integer)("Id")
        Code = r.Field(Of String)("Code")
    End Sub

    Public Property Id As Integer
    Public Property Code As String
End Class
