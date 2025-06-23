Namespace InvestAccess
    Public Interface IInvestAccessor
        Function GetOffers() As Task(Of IList(Of InvestOffer))
        Function GetPosition(providerAccountID As String) As Task(Of InvestPosition)
        Function GetBalance(providerAccountID As String) As Task(Of InvestBalance)
        Function PrepareInvestment(rec As InvestPrepare) As Task(Of IList(Of InvestDetail))
        Function CloseInvestment(providerAccountID As String) As Task(Of Boolean)

    End Interface
End Namespace
