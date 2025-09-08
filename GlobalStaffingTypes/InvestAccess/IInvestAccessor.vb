Namespace InvestAccess
    Public Interface IInvestAccessor
        Function GetOffers() As Task(Of IList(Of InvestOffer))
        Function GetPosition(providerAccountID As String) As Task(Of List(Of InvestPosition))
        'Function GetBalance(providerAccountID As String) As Task(Of InvestBalance)
        Function PrepareInvestment(req As InvestPrepare) As Task(Of InvestDetail)
        Function PrepareWithdrawal(req As InvestWithdrawalPrepare) As Task(Of InvestDetail)
        Function GetRawTransactions(ticketID As Integer, clientIsOnline As Boolean) As Task(Of InvestRawTransactions)
        Function NotifyTransaction(ticketID As Integer, groupID As String, txID As String, rawTx As String, lastError As String) As Task
    End Interface
End Namespace
