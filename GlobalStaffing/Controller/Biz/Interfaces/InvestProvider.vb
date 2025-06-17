Public Interface IInvestProvider
    Property ID As Integer
    Property Name As String
    Function GetOffers() As IList(Of IInvestOffer)
End Interface
