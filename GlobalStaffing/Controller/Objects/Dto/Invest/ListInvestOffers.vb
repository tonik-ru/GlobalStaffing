Namespace Objects.Dto.Invest
    Public Class ListInvestOffersRequestDto
        Public Property ProviderId As Integer
    End Class

    Public Class ListInvestOffersResultDto
		Public Property Offers As List(Of InvestOffer)
	End Class
End Namespace