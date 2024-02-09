Public Class MonitorAlert
	Public Property sort As Integer
	Public Property ruleID As Integer
	Public Property name As String
	Public Property lastTriggerDate As DateTime
	Public Property reviewDate As DateTime
	Public Property reviewBy As Integer
	Public Property transactions As New List(Of MonitorAlertTransaction)

	Public Sub New()
	End Sub
	Public Sub New(R As DataRow)
		sort = Common.ConvertInteger(R("sort"))
		ruleID = Common.ConvertInteger(R("ruleID"))
		name = R("name").ToString
		lastTriggerDate = Common.ConvertDate(R("lastTriggerDate"))
		reviewDate = Common.ConvertDate(R("reviewDate"))
		reviewBy = Common.ConvertInteger(R("reviewBy"))
	End Sub
End Class
