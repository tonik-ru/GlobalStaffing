Public Class Plaid
    Public Property id As Integer
    Public Property name As String
    Public Property institutionID As String
    Public Property institutionName As String

    Public Property accounts As List(Of PlaidAccountView1)

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        id = R("id")
        name = R("name").ToString
        institutionID = R("institutionID").ToString
        institutionName = R("institutionName").ToString

        accounts = R.GetChildRows("Account").Select(Function(x) New PlaidAccountView1(x)).ToList
    End Sub
End Class
