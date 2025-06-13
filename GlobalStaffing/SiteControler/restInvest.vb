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

    Public Shared Function GetSwapLiquiditiyOffers(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As New GetSwapLiquiditiyOffersResult

        output.offers = New List(Of SwapLiquiditiyOffer)()
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 1, .providerID = 1, .coin1 = "USDC", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 11, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 2, .providerID = 1, .coin1 = "USDT", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.1D, .network = "Etherium", .apy = 8, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 3, .providerID = 1, .coin1 = "ETH", .coin2 = "PEPE", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 2, .rewardAPY = 10, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 4, .providerID = 1, .coin1 = "USDC", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 11, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 5, .providerID = 1, .coin1 = "USDT", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.1D, .network = "Etherium", .apy = 8, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 6, .providerID = 1, .coin1 = "ETH", .coin2 = "PEPE", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 2, .rewardAPY = 10, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 7, .providerID = 1, .coin1 = "USDC", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 11, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 8, .providerID = 1, .coin1 = "USDT", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.1D, .network = "Etherium", .apy = 8, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 9, .providerID = 1, .coin1 = "ETH", .coin2 = "PEPE", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 2, .rewardAPY = 10, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 10, .providerID = 1, .coin1 = "USDC", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 11, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 11, .providerID = 1, .coin1 = "USDT", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.1D, .network = "Etherium", .apy = 8, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 12, .providerID = 1, .coin1 = "ETH", .coin2 = "PEPE", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 2, .rewardAPY = 10, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 13, .providerID = 1, .coin1 = "USDC", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 11, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 14, .providerID = 1, .coin1 = "USDT", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.1D, .network = "Etherium", .apy = 8, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 15, .providerID = 1, .coin1 = "ETH", .coin2 = "PEPE", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 2, .rewardAPY = 10, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 16, .providerID = 1, .coin1 = "USDC", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 11, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 17, .providerID = 1, .coin1 = "USDT", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.1D, .network = "Etherium", .apy = 8, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 18, .providerID = 1, .coin1 = "ETH", .coin2 = "PEPE", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 2, .rewardAPY = 10, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 19, .providerID = 1, .coin1 = "USDC", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 11, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 20, .providerID = 1, .coin1 = "USDT", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.1D, .network = "Etherium", .apy = 8, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 21, .providerID = 1, .coin1 = "ETH", .coin2 = "PEPE", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 2, .rewardAPY = 10, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 22, .providerID = 1, .coin1 = "USDC", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 11, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 23, .providerID = 1, .coin1 = "USDT", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.1D, .network = "Etherium", .apy = 8, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 24, .providerID = 1, .coin1 = "ETH", .coin2 = "PEPE", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 2, .rewardAPY = 10, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 25, .providerID = 1, .coin1 = "USDC", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 11, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 26, .providerID = 1, .coin1 = "USDT", .coin2 = "ETH", .protocol = "v2", .feeTier = 0.1D, .network = "Etherium", .apy = 8, .rewardAPY = 0, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})
        output.offers.Add(New SwapLiquiditiyOffer With {.id = 27, .providerID = 1, .coin1 = "ETH", .coin2 = "PEPE", .protocol = "v2", .feeTier = 0.3D, .network = "Etherium", .apy = 2, .rewardAPY = 10, .tvl = 110000000, .vol1 = 30000000, .vol30 = 30000000, .createDate = Today})




        Dim temp = output.offers.Select(Function(x) x.coin1).ToList
        Dim temp2 = temp.Union(output.offers.Select(Function(x) x.coin2).ToList).ToList
        temp2.Sort()

        Dim C As ReportCriteria

        output.filters = New List(Of ReportCriteria)()

        C = New ReportCriteria With {.id = 1, .name = "Provider", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = "", .dataValues = New List(Of LookupItem), .required = True}
        C.dataValues.Add(New LookupItem() With {.ID = "1", .Value = "Uniswap"})
        output.filters.Add(C)

        C = New ReportCriteria With {.id = 2, .name = "Risk", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = "", .dataValues = New List(Of LookupItem), .required = True}
        C.dataValues.Add(New LookupItem() With {.ID = "1", .Value = "Any"})
        C.dataValues.Add(New LookupItem() With {.ID = "2", .Value = "Stable Only"})
        output.filters.Add(C)

        C = New ReportCriteria With {.id = 3, .name = "Coin", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = "", .dataValues = New List(Of LookupItem), .required = True}
        C.dataValues.AddRange(temp2.Select(Function(x) New LookupItem() With {.ID = x, .Value = x}))
        output.filters.Add(C)

        C = New ReportCriteria With {.id = 4, .name = "Network", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = "", .dataValues = New List(Of LookupItem), .required = True}
        C.dataValues.AddRange(output.offers.Select(Function(x) New LookupItem() With {.ID = x.network, .Value = x.network}))
        output.filters.Add(C)


        Return OK(Request, output)
    End Function
End Class