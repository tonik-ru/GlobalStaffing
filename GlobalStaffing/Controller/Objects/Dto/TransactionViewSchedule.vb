Public Class TransactionViewSchedule
    Public Property id As Integer
    Public Property payeeName As String
    Public Property payeeDescription As String
    Public Property type As String
    Public Property nextTransactoin As DateTime
    Public Property amount As Decimal
    Public Property coinCode As String
    Public Property lastTransaction As DateTime
    Public Property nextTransaction As DateTime
    Public Property active As Boolean
    Public Property startDate As DateTime
    Public Property endDate As DateTime
    Public Property interval As eScheduleFrequency
    Public Property transactionID As Integer

    Public Property status As eStatus

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        Dim Profile As DataRow = SessionBasket.Profiles.Select("id=" & R("destinationProfileID").ToString)(0)

        id = R("id")
        payeeName = Profile("name").ToString
        payeeDescription = Left(Profile("description").ToString, 20)
        type = SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = R("Type").ToString).Value
        nextTransactoin = R("nextTransaction")
        amount = R("amount")
        coinCode = R("coinCode")
        lastTransaction = Common.ConvertDate(R("lastTransaction"))
        nextTransaction = Common.ConvertDate(R("nextTransaction"))
        active = If(R("status") = 1, True, False)
        startDate = Common.ConvertDate(R("startDate"))
        endDate = Common.ConvertDate(R("endDate"))
        interval = SessionBasket.Intervals.FirstOrDefault(Function(x) x.Key = R("interval")).Value
        transactionID = Common.ConvertInteger(R("transactionID"))

        status = eStatus.Existing
    End Sub
End Class
