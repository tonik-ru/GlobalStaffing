Option Strict On
Imports System.Threading.Tasks
Imports Antlr.Runtime.Misc
Imports GlobalStaffing.InvestAccess

Namespace Biz.Services.Invest
    Public Class TesInvestAccessor
        Implements IInvestAccessor

        Protected _provider As String

        Public Sub New(provider As String)
            _provider = provider
        End Sub

        Public Async Function GetOffers() As Task(Of IList(Of InvestOffer)) Implements IInvestAccessor.GetOffers
            Dim client = ApiClientFactory.CreateTokensExchangeServiceClient()
            Dim r1 = Await client.GetInvestOffersAsync(New ExchangeService.GetInvestOffersRequest With {.Provider = _provider}).ConfigureAwait(False)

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

        Public Async Function GetPosition(providerAccountID As String) As Task(Of List(Of InvestPosition)) Implements IInvestAccessor.GetPosition
            Dim client = ApiClientFactory.CreateTokensExchangeServiceClient()
            Dim r1 = Await client.GetInvestmentHoldingsAsync(New ExchangeService.GetInvestmentHoldingsRequest With {.InvestId = providerAccountID}).ConfigureAwait(False)
            Return r1.Amounts.Select(Function(x) New InvestPosition With {.CoinCode = x.CoinCode, .Balance = x.HoldingAmount, .Earned = x.EarnedFees, .Network = x.Network}).ToList()
        End Function

        Public Async Function PrepareInvestment(req As InvestPrepare) As Task(Of InvestDetail) Implements IInvestAccessor.PrepareInvestment
            Dim client = ApiClientFactory.CreateTokensExchangeServiceClient()
            Dim r1 = Await client.CreateInvestmentAsync(New ExchangeService.CreateInvestmentRequest With {.ExternalTaskId = req.TaskId,
                                                        .PoolKey = req.PoolKey,
                                                        .InputCoin = req.Coin.CoinCode,
                                                        .InputAmount = req.Amount,
                                                        .MaxSlippagePercent = req.MaxSlippagePercent,
                                                        .Wallet = New ExchangeService.WalletAccount With {
                                                            .Network = req.Coin.Network,
                                                            .Address = req.FromAddress}}).ConfigureAwait(False)

            Return New InvestDetail With {.ExchangeTaskId = r1.ExchangeTaskId}
        End Function


        Public Async Function GetRawTransactions(ticketID As Integer, clientIsOnline As Boolean) As Task(Of InvestRawTransactions) Implements IInvestAccessor.GetRawTransactions
            Dim ets = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(ticketID, False, 20, clientIsOnline).ConfigureAwait(False)
            Dim res = New InvestRawTransactions With {.Transactions = New List(Of ExchangeTaskResult.TransactionInfo)}
            res.Transactions = If(ets.Transactions, New List(Of ExchangeTaskResult.TransactionInfo)())
            res.lastError = ets.LastError
            res.Status = CType(ets.State, ExchangeService.ExchangeTaskState)
            res.Fees = New List(Of ExchangeService.Fee)(If(res.Fees, New List(Of ExchangeService.Fee)()))

            If ets.InvestTaskResult IsNot Nothing Then
                res.ExpectedTransactionsCount = ets.InvestTaskResult.ExpectedTransactionsCount
                res.InvestId = ets.InvestTaskResult.InvestId
                If ets.InvestTaskResult.ExpectedActions IsNot Nothing Then
                    res.ExpectedActions = ets.InvestTaskResult.ExpectedActions.Select(Function(x) New TxKeyDataInfo With {.TxKey = x.TxKey, .InfoDataStr = x.InfoDataStr}).ToList()
                End If
                res.FromAmount = ets.InvestTaskResult.FromAmount
                res.ToAmount = ets.InvestTaskResult.ToAmount
            End If
            Return res
        End Function

        Public Function NotifyTransaction(ticketID As Integer, groupID As String, txID As String, rawTx As String, lastError As String) As Task Implements IInvestAccessor.NotifyTransaction
            Dim req = New ExchangeService.SetInvestDetailsRequest With {.ExchangeTaskId = ticketID, .Transactions = {New ExchangeService.WalletTxInfo With {.Id = Integer.Parse(groupID), .TxId = txID, .RawTx = rawTx, .LastError = lastError}}}
            Dim client = ApiClientFactory.CreateTokensExchangeServiceClient()
            Return client.SetInvestDetailsAsync(req)
        End Function

        Public Async Function PrepareWithdrawal(req As InvestWithdrawalPrepare) As Task(Of InvestDetail) Implements IInvestAccessor.PrepareWithdrawal
            Dim client = ApiClientFactory.CreateTokensExchangeServiceClient()
            Dim r1 = Await client.CreateInvestmentAsync(New ExchangeService.CreateInvestmentRequest With {.ExternalTaskId = req.TaskID,
                                                        .PoolKey = req.ProviderAccountID,
                                                        .InputCoin = req.Coin.CoinCode,
                                                        .InputAmount = req.Amount,
                                                        .MaxSlippagePercent = req.MaxSlippagePercent,
                                                        .Wallet = New ExchangeService.WalletAccount With {
                                                            .Network = req.Coin.Network,
                                                            .Address = req.FromWallet}}).ConfigureAwait(False)

            Return New InvestDetail With {.ExchangeTaskId = r1.ExchangeTaskId}
        End Function
    End Class
End Namespace