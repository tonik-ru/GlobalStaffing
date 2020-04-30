<Serializable>
Public Class Theme
    Public Property ID As Integer
    Public Property URL As String

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        ID = R("id")
        URL = R("url").ToString.ToLower
    End Sub
End Class
