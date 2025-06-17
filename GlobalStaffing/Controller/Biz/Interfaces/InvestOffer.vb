Imports System.Runtime.CompilerServices

Public Interface IInvestOffer
	Property ID As Integer
	Property ProviderID As Integer
	Property PoolKey As String
	Property Name As String
	Property Network As String
	Property Protocol As String
	Property FeeTier As Decimal
	Property TVL As Decimal
	Property APY As Decimal
	Property RewardAPY As Decimal
	Property Vol1 As Decimal
	Property Vol30 As Decimal
	Property CreateDate As DateTime
	Function Save(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Integer

End Interface
