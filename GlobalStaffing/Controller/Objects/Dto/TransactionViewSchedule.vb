Public Class TransactionViewSchedule
    Public Property id As Integer
    Public Property receipient As String
    Public Property receipientDescription As String
    Public Property type As String
    Public Property nextTransactoin As DateTime
    Public Property amount As Decimal
    Public Property coinCode As String
    Public Property lastTransaction As DateTime

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        Dim Profile As DataRow = SessionBasket.Profiles.Select("id=" & R("destinationProfileID").ToString)(0)

        id = R("id")
        receipient = Profile("name").ToString
        receipientDescription = Left(Profile("description").ToString, 20)
        type = SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = R("Type").ToString).Value
        nextTransactoin = R("nextTransaction")
        amount = R("amount")
        coinCode = R("coinCode")
        lastTransaction = R("lastTransaction")
    End Sub
End Class
