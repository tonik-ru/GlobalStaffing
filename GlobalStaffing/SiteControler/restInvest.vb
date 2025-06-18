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

    Public Shared Function GetInvestPositions(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As New GetInvestPositionsResult

        output.positions.Add(New InvestPositionView1 With {.id = 1, .createDate = #2/1/2025#, .name = "ETH/USDC", .startPrincipalFiat = 1000, .yesterdayPrincipalFiat = 1002, .todayPrincipalFiat = 1003, .yesterdayEarnFiat = 1.5D, .todayEarnFiat = 1.55D, .type = eInvestType.LP})
        output.positions.Add(New InvestPositionView1 With {.id = 2, .createDate = #2/1/2025#, .name = "BTC/USDC", .startPrincipalFiat = 8000, .yesterdayPrincipalFiat = 7800, .todayPrincipalFiat = 8050, .yesterdayEarnFiat = 11.5D, .todayEarnFiat = 14.55D, .type = eInvestType.LP})
        output.positions.Add(New InvestPositionView1 With {.id = 3, .createDate = #2/1/2025#, .name = "BTC/ETH", .startPrincipalFiat = 3000, .yesterdayPrincipalFiat = 2800, .todayPrincipalFiat = 2750, .yesterdayEarnFiat = 4.5D, .todayEarnFiat = 4.5D, .type = eInvestType.LP})

        output.activeOffers.Add(New InvestActiveOffersView With {.id = 1, .createDate = #6/16/2025#, .name = "ETH/USDC", .coin1 = "ETH", .coin2 = "USDC", .startPrincipalFiat = 1000, .yesterdayPrincipalFiat = 1002, .todayPrincipalFiat = 1003, .yesterdayEarnFiat = 1.5D, .todayEarnFiat = 1.55D, .apy = 10, .monthEarnFiat = 5.55D, .monthPrincipalFiat = 5002, .type = eInvestType.LP})
        output.activeOffers.Add(New InvestActiveOffersView With {.id = 2, .createDate = #6/17/2025#, .name = "BTC/USDC", .coin1 = "BTC", .coin2 = "USDC", .startPrincipalFiat = 8000, .yesterdayPrincipalFiat = 7800, .todayPrincipalFiat = 8050, .yesterdayEarnFiat = 11.5D, .todayEarnFiat = 14.55D, .apy = 8, .monthEarnFiat = 3.55D, .monthPrincipalFiat = 3002, .type = eInvestType.LP})
        output.activeOffers.Add(New InvestActiveOffersView With {.id = 3, .createDate = #2/1/2025#, .name = "BTC/ETH", .coin1 = "BTC", .coin2 = "ETH", .startPrincipalFiat = 3000, .yesterdayPrincipalFiat = 2800, .todayPrincipalFiat = 2750, .yesterdayEarnFiat = 4.5D, .todayEarnFiat = 4.5D, .apy = 5, .monthEarnFiat = 2.55D, .monthPrincipalFiat = 1002, .type = eInvestType.LP})

        output.todayBalanceFiat = 10005
        output.yesterdayBalanceFiat = 9800
        output.monthBalanceFiat = 5000

        Return OK(Request, output)
    End Function

    Public Shared Function GetInvestTimeline(Request As HttpRequestMessage, req As GetInvestTimelineInput) As HttpResponseMessage
        Dim output As New GetInvestTimelineResult

        Select Case req.type
            Case GetInvestTimelineInput.eInvestChartType.Balance
                Dim p As New GetInvestTimelineResult.position With {.id = 0, .name = "Total"}
                p.candles.Add(New GetInvestTimelineResult.candle With {.label = "Mon Jun 9", .principalFiat = 5000, .earnFiat = 5, .totalFiat = 5005})
                p.candles.Add(New GetInvestTimelineResult.candle With {.label = "Tue Jun 10", .principalFiat = 5000, .earnFiat = 5.05D, .totalFiat = 5005.05D})
                p.candles.Add(New GetInvestTimelineResult.candle With {.label = "Wed Jun 11", .principalFiat = 4900, .earnFiat = 5.05D, .totalFiat = 4905.05D})
                p.candles.Add(New GetInvestTimelineResult.candle With {.label = "Thur Jun 12", .principalFiat = 4800, .earnFiat = 5.15D, .totalFiat = 4805.15D})
                p.candles.Add(New GetInvestTimelineResult.candle With {.label = "Fri Jun 15", .principalFiat = 5200, .earnFiat = 5.15D, .totalFiat = 5205.15D})

                output.positions.Add(p)
            Case GetInvestTimelineInput.eInvestChartType.Assets
                Dim p As New GetInvestTimelineResult.position With {.id = 0, .name = "ETH/USDC"}
                p.candles.Add(New GetInvestTimelineResult.candle With {.label = "Mon Jun 9", .principalFiat = 5000, .earnFiat = 5, .totalFiat = 5005})
                p.candles.Add(New GetInvestTimelineResult.candle With {.label = "Tue Jun 10", .principalFiat = 5000, .earnFiat = 5.05D, .totalFiat = 5005.05D})
                p.candles.Add(New GetInvestTimelineResult.candle With {.label = "Wed Jun 11", .principalFiat = 4900, .earnFiat = 5.05D, .totalFiat = 4905.05D})
                p.candles.Add(New GetInvestTimelineResult.candle With {.label = "Thur Jun 12", .principalFiat = 4800, .earnFiat = 5.15D, .totalFiat = 4805.15D})
                p.candles.Add(New GetInvestTimelineResult.candle With {.label = "Fri Jun 15", .principalFiat = 5200, .earnFiat = 5.15D, .totalFiat = 5205.15D})
                output.positions.Add(p)

                Dim pos As New GetInvestTimelineResult.position With {.id = 0, .name = "BTC/USDC"}
                pos.candles.Add(New GetInvestTimelineResult.candle With {.label = "Mon Jun 9", .principalFiat = 15000, .earnFiat = 5, .totalFiat = 15005})
                pos.candles.Add(New GetInvestTimelineResult.candle With {.label = "Tue Jun 10", .principalFiat = 15000, .earnFiat = 5.05D, .totalFiat = 15005.05D})
                pos.candles.Add(New GetInvestTimelineResult.candle With {.label = "Wed Jun 11", .principalFiat = 14900, .earnFiat = 5.05D, .totalFiat = 14905.05D})
                pos.candles.Add(New GetInvestTimelineResult.candle With {.label = "Thur Jun 12", .principalFiat = 14800, .earnFiat = 5.15D, .totalFiat = 14805.15D})
                pos.candles.Add(New GetInvestTimelineResult.candle With {.label = "Fri Jun 15", .principalFiat = 15200, .earnFiat = 5.15D, .totalFiat = 15205.15D})
                output.positions.Add(pos)

        End Select

        Return OK(Request, output)
    End Function
End Class