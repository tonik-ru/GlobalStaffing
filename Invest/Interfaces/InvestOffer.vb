Public Interface IInvestOffer
	Property ID As Integer
	Property ProviderID As Integer
	Property PoolKey As String
	Property Name As String
	Property Protocol As String
	Property FeeLevel As Decimal
	Property TVL As Decimal
	Property APY As Decimal
	Property RewardAPY As Decimal
	Property Vol1 As Decimal
	Property Vol30 As Decimal
	Property CreateDate As DateTime

End Interface
