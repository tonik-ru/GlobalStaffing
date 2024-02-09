Public Class MonitorAlertTransaction
	Public Property transID As Integer
	Public Property transDate As DateTime
	Public Property fromAmountFiat As Decimal
	Public Property name As String
	Public Property description As String
	Public Property trigger As String
	Public Property triggerDate As DateTime
	Public Property riskScore As Integer

	Public Sub New()
	End Sub
	Public Sub New(R As DataRow)
		transID = R("id")
		transDate = R("createDate")
		fromAmountFiat = R("fromAmountFiat")
		name = R("name").ToString
		description = R("description").ToString

		If R.Table.Columns.Contains("trigger") Then
			trigger = R("trigger").ToString
			triggerDate = Common.ConvertDate(R("triggerDate"))
			riskScore = Common.ConvertInteger(R("riskScore"))
		End If
	End Sub
End Class
