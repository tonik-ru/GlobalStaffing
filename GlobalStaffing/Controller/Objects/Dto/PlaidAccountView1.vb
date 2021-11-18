Public Class PlaidAccountView1
    Public Property id As Integer
    Public Property name As String
    Public Property officialName As String
    Public Property mask As String
    Public Property maskCustom As String

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        id = R("id")
        name = R("name").ToString
        officialName = R("officialname").ToString
        mask = R("mask").ToString
        maskCustom = R("maskCustom").ToString
    End Sub
End Class
