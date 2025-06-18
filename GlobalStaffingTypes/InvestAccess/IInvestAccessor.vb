Namespace InvestAccess
    Public Interface IInvestAccessor
        Function GetOffers() As IList(Of InvestOffer)
        Function GetPosition(providerAccountID As String) As InvestPosition
        Function GetBalance(providerAccountID As String) As InvestBalance
        Function PrepareInvestment(rec As InvestPrepare) As IList(Of InvestDetail)
        Function CloseInvestment(providerAccountID As String) As Boolean

    End Interface
End Namespace
