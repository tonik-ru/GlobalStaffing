Public Interface IInvestment
	Property ID As Integer
	Property CustomerID As Integer
	Property AppGroupID As Integer
	Property ProviderID As Integer
	Property OfferID As Integer
	Property ProviderAccountID As String
	Property CreateDate As DateTime
	Property CreateBy As Integer
	Property Status As Integer
	Function GetBalanceLog(Optional fromDate As DateTime = Nothing, Optional toDate As DateTime = Nothing) As IList(Of IInvestBalance)
	Function GetPositions() As IList(Of IInvestPosition)
	Function GetTransferLog(Optional fromDate As DateTime = Nothing, Optional toDate As DateTime = Nothing) As IList(Of IInvestTransfer)
End Interface
