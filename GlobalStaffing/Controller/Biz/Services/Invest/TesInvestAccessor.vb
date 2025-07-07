Option Strict On
Imports System.Threading.Tasks
Imports GlobalStaffing.InvestAccess

Namespace Biz.Services.Invest
    Public Class TesInvestAccessor
        Implements IInvestAccessor

        Public Sub New()
        End Sub

        Public Async Function GetOffers() As Task(Of IList(Of InvestOffer)) Implements IInvestAccessor.GetOffers
            Dim client = ApiClientFactory.CreateTokensExchangeServiceClient()
            Dim r1 = Await client.GetInvestOffersAsync().ConfigureAwait(False)

            Dim res = New List(Of InvestOffer)()
            For Each o In r1.Offers
                Dim io = New InvestOffer With {
                    .Name = o.Name,
                    .Network = o.Network,
                    .PoolKey = o.PoolKey,
                    .CreateDate = DateTime.Now,
                    .Protocol = o.Protocol,
                    .FeeTier = CDec(o.FeeLevel),'.ProviderID = 1,
                    .RewardAPY = CDec(o.RewardAPY),
                    .APY = CDec(o.APY),
                    .TVL = CDec(o.TVL),
                    .Vol1 = CDec(o.Vol1),
                    .Vol30 = CDec(o.Vol30),
                    .CoinCode1 = o.Coin1,
                    .CoinCode2 = o.Coin2
                    }
                res.Add(io)
            Next

            Return res
        End Function

        Public Function GetPosition(providerAccountID As String) As Task(Of InvestPosition) Implements IInvestAccessor.GetPosition
            Throw New NotImplementedException()
        End Function

        Public Async Function PrepareInvestment(rec As InvestPrepare) As Task(Of InvestDetail) Implements IInvestAccessor.PrepareInvestment
            Dim client = ApiClientFactory.CreateTokensExchangeServiceClient()
            Dim r1 = Await client.CreateInvestmentAsync(New ExchangeService.CreateInvestmentRequest With {.ExternalTaskId = rec.TaskId,
                                                        .PoolKey = rec.PoolKey,
                                                        .InputCoin = rec.Coin.CoinCode,
                                                        .InputAmount = rec.Amount,
                                                        .Wallet = New ExchangeService.WalletAccount With {
                                                            .Network = rec.Coin.Network,
                                                            .Address = rec.FromAddress}}).ConfigureAwait(False)

            Return New InvestDetail With {.ExchangeTaskId = r1.ExchangeTaskId}
        End Function

        Public Async Function CloseInvestment(providerAccountID As String) As Task(Of Boolean) Implements IInvestAccessor.CloseInvestment
            Throw New NotImplementedException()
        End Function

        Public Function GetRawTransactions(ticketID As Integer) As Task(Of InvestRawTransactions) Implements IInvestAccessor.GetRawTransactions
            Throw New NotImplementedException()
        End Function

        Public Function NotifyTransaction(ticketID As Integer, groupID As String, txID As String, lastError As String) As Task Implements IInvestAccessor.NotifyTransaction
            Throw New NotImplementedException()
        End Function
    End Class
End Namespace