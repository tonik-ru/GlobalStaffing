
Public Interface IInvestTransfer
	Property ID As Integer
	Property Dt As DateTime
	Property InvestID As Integer
	Property TransactionID As Integer
	Property Direction As eInvestDirection
	Property CoinCode As String
	Property Network As String
	Property Amount As Decimal
	Property AmountFiat As Decimal
End Interface

Public Enum eInvestDirection
	Deposit = 1
	Withdrowal = 2
End Enum