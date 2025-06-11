Option Strict On
Imports System.Net.Http
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Documents
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.Objects.Dto.Invest
Imports GlobalStaffing.Objects.Dto.Mpc
Imports GlobalStaffingCrypto.Core
Imports Soss.Client
Imports Twilio.Rest.Chat.V2.Service.User

Public Class RestInvest
    Inherits RestBase

    Public Shared Function ListInvestProviders(request As HttpRequestMessage, req As ListInvestProvidersRequestDto) As HttpResponseMessage
        Dim res = New ListInvestProvidersResponseDto With {.Providers = New List(Of InvestProviderDto)()}
        res.Providers.Add(New InvestProviderDto With {.Id = 1, .Title = "Dummy Uniswap"})
        res.Providers.Add(New InvestProviderDto With {.Id = 2, .Title = "Dummy 2"})

        Return OK(request, res)
    End Function

    Public Shared Function ListInvestOffers(request As HttpRequestMessage, req As ListInvestOffersRequestDto) As HttpResponseMessage
        Dim rnd = New Random()
        If req Is Nothing OrElse req.ProviderId <= 0 Then
            Throw New ApplicationException($"Unknown provider id")
        End If
        Dim res = New ListInvestOffersResultDto With {.Offers = New List(Of InvestOffer)()}
        For i = 1 To 10
            res.Offers.Add(New InvestOffer With {
                       .ID = (req.ProviderId - 1) * 100 + i,
                       .Name = $"Offer {req.ProviderId} ({i})",
                       .FeeLevel = 0.3D,
                       .PoolKey = $"DUMMY_{req.ProviderId}_{i}",
                       .Protocol = "V3",
                       .ProviderID = req.ProviderId,
                       .TVL = Math.Round(15_000_00 * (i + rnd.NextDouble())),
                       .Vol1 = Math.Round(750_00 * (i + rnd.NextDouble())),
                       .Vol30 = Math.Round(12_000_00 * (i + rnd.NextDouble())),
                       .APY = Math.Round(i + rnd.NextDouble(), 2),
                       .RewardAPY = 0})
        Next
        Return OK(request, res)
    End Function
End Class