Public Interface IInvestProviderList
    Function GetList() As IList(Of IInvestProvider)
    Function GetOffers() As IList(Of IInvestOffer)

End Interface
