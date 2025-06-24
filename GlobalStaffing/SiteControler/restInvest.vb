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

    Public Shared Function GetInvestOffers(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As New GetInvestOffersResult

        output.offers = SessionBasket.GetInvestOffers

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

        output.positions.Add(New InvestPositionView1 With {.id = 1, .createDate = #2/1/2025#, .name = "ETH/USDC", .coin1 = "ETH", .coin2 = "USDC", .startPrincipalFiat = 1000, .monthPrincipalFiat = 1000, .yesterdayPrincipalFiat = 1002, .todayPrincipalFiat = 1003, .yesterdayEarnFiat = 1.5D, .todayEarnFiat = 1.55D, .apy = 10, .type = eInvestType.LP})
        output.positions.Add(New InvestPositionView1 With {.id = 2, .createDate = #2/1/2025#, .name = "BTC/USDC", .coin1 = "BTC", .coin2 = "USDC", .startPrincipalFiat = 8000, .monthPrincipalFiat = 1000, .yesterdayPrincipalFiat = 7800, .todayPrincipalFiat = 8050, .yesterdayEarnFiat = 11.5D, .todayEarnFiat = 14.55D, .apy = 8, .type = eInvestType.LP})
        output.positions.Add(New InvestPositionView1 With {.id = 3, .createDate = #2/1/2025#, .name = "BTC/ETH", .coin1 = "BTC", .coin2 = "ETH", .startPrincipalFiat = 3000, .monthPrincipalFiat = 1000, .yesterdayPrincipalFiat = 2800, .todayPrincipalFiat = 2750, .yesterdayEarnFiat = 4.5D, .todayEarnFiat = 4.5D, .apy = 5, .type = eInvestType.LP})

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