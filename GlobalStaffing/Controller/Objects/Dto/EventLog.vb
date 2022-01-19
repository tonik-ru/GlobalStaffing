Public Class EventLog
    Public Property score As Integer
    Public Property reasons As String()
    Public Property dt As DateTime
    Public Property name As String
    Public Property createBy As String
    Public Property type As String
    Public Property detail As String

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        score = Common.ConvertInteger(R("dangerScore"))

        If SessionBasket.CurrentVisitor.User.SuperUser Then
            reasons = SessionBasket.CurrentVisitor.DangerMgr.DangerScoreCodes(R("dangerScoreReason").ToString)
        End If

        dt = Common.ConvertDate(R("dt"))
        name = R("name").ToString
        createBy = R("createdBy").ToString
        type = R("type").ToString
        detail = R("detail").ToString
    End Sub
End Class
