Imports System.Runtime.CompilerServices

Public Interface IInvestBalance
	Property ID As Integer
	Property InvestID As Integer
	Property PrincipalBalanceCoin As Decimal
	Property PrincipalBalanceFiat As Decimal
	Property PrincipalRunningBalanceCoin As Decimal
	Property PrincipalRunningBalanceFiat As Decimal
	Property EarnBalanceCoin As Decimal
	Property EarnBalanceFiat As Decimal
	Property CreateDate As DateTime
	Function Save(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Integer

End Interface
