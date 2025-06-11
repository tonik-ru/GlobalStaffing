Namespace Objects.Dto.Invest
    Public Class ListInvestOffersRequestDto
        Public Property ProviderId As Integer
    End Class

	Public Class InvestOffer
		Property ID As Integer
		Property ProviderID As Integer
		Property PoolKey As String
		Property Name As String
		Property Protocol As String
		Property FeeLevel As Double
		Property TVL As Double
		Property APY As Double
		Property RewardAPY As Double
		Property Vol1 As Double
		Property Vol30 As Double
	End Class

	Public Class ListInvestOffersResultDto
		Public Property Offers As List(Of InvestOffer)
	End Class
End Namespace