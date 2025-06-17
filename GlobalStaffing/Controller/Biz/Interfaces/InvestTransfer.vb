
Imports System.Runtime.CompilerServices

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
	Function Save(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Integer
End Interface

Public Enum eInvestDirection As Byte
	Deposit = 1
	Withdrowal = 2
End Enum