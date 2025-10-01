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

    Public Shared Function GetInvestOffers(Request As HttpRequestMessage, req As GetInvestOffersInput) As HttpResponseMessage
        Dim output As New GetInvestOffersResult

        output.offers = SessionBasket.GetInvestOffers(req.typeID, req.providerID, req.riskID, req.coinCodes, req.networks, req.tvlId)

        Dim temp = output.offers.Select(Function(x) x.coin1).Where(Function(x) String.IsNullOrWhiteSpace(x) = False).ToList
        Dim temp2 = temp.Union(output.offers.Select(Function(x) x.coin2).Where(Function(x) String.IsNullOrWhiteSpace(x) = False).ToList).Distinct.ToList
        temp2.Sort()

        Dim C As ReportCriteria

        output.filters = New List(Of ReportCriteria)()

        C = New ReportCriteria With {.id = 1, .name = "Type", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = "0", .dataValues = New List(Of LookupItem), .required = True}
        C.dataValues.Add(New LookupItem() With {.ID = "0", .Value = "Any"})
        C.dataValues.Add(New LookupItem() With {.ID = "1", .Value = "Staking"})
        C.dataValues.Add(New LookupItem() With {.ID = "2", .Value = "Lending"})
        output.filters.Add(C)

        C = New ReportCriteria With {.id = 2, .name = "Provider", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = "0", .dataValues = New List(Of LookupItem), .required = True}
        C.dataValues.Add(New LookupItem() With {.ID = "0", .Value = "Any"})
        C.dataValues.Add(New LookupItem() With {.ID = "1", .Value = "Uniswap"})
        C.dataValues.Add(New LookupItem() With {.ID = "2", .Value = "Aave"})
        C.dataValues.Add(New LookupItem() With {.ID = "3", .Value = "Morpho"})
        output.filters.Add(C)

        C = New ReportCriteria With {.id = 3, .name = "Risk", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = "0", .dataValues = New List(Of LookupItem), .required = True}
        C.dataValues.Add(New LookupItem() With {.ID = "1", .Value = "Any"})
        C.dataValues.Add(New LookupItem() With {.ID = "2", .Value = "Stable Only"})
        output.filters.Add(C)

        C = New ReportCriteria With {.id = 4, .name = "Coin", .dataType = ReportCriteria.eCriteriaDataType.MultiSelect, .value = "", .dataValues = New List(Of LookupItem), .required = False}
        C.dataValues.AddRange(temp2.Select(Function(x) New LookupItem() With {.ID = x, .Value = x}))
        output.filters.Add(C)

        C = New ReportCriteria With {.id = 5, .name = "Network", .dataType = ReportCriteria.eCriteriaDataType.MultiSelect, .value = "", .dataValues = New List(Of LookupItem), .required = False}
        C.dataValues.AddRange(output.offers.Select(Function(x) x.network).Distinct.Select(Function(x) New LookupItem() With {.ID = x, .Value = x}))
        output.filters.Add(C)

        C = New ReportCriteria With {.id = 6, .name = "TVL", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = "0", .dataValues = New List(Of LookupItem), .required = True}
        C.dataValues.Add(New LookupItem() With {.ID = "0", .Value = "Any"})
        C.dataValues.Add(New LookupItem() With {.ID = "1", .Value = "Less 1m"})
        C.dataValues.Add(New LookupItem() With {.ID = "2", .Value = "1m - 5m"})
        C.dataValues.Add(New LookupItem() With {.ID = "3", .Value = "5m - 10m"})
        C.dataValues.Add(New LookupItem() With {.ID = "4", .Value = "Over 10m"})
        output.filters.Add(C)


        Return OK(Request, output)
    End Function

    Public Shared Function GetInvestPositions(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As New GetInvestPositionsResult

        Dim DS = SessionBasket.GetInvest(SessionBasket.CurrentVisitor.ActiveCustomer.ID)

        output.positions = DS.Tables("invest").Select.Select(Function(x) New InvestPositionView1(x)).ToList

        output.todayBalanceFiat = output.positions.Sum(Function(x) x.todayBalanceFiat)
        output.monthBalanceFiat = output.positions.Sum(Function(x) x.monthBalanceFiat)

        Return OK(Request, output)
    End Function

    Public Shared Function GetInvestTimeline(Request As HttpRequestMessage, req As GetInvestTimelineInput) As HttpResponseMessage
        Dim output As New GetInvestTimelineResult

        Dim DT = SessionBasket.GetInvestTimeline(SessionBasket.CurrentVisitor.ActiveCustomer.ID, req.type)


        Select Case req.type
            Case GetInvestTimelineInput.eInvestChartType.Balance

                Dim p As New GetInvestTimelineResult.position With {.id = 0, .name = "Total"}
                p.candles = DT.Select.Select(Function(x)
                                                 Return New GetInvestTimelineResult.candle With {.dt = Common.ConvertDate(x("dt")),
                                                                                                .label = x("label").ToString,
                                                                                                .principalFiat = CDec(x("principal")),
                                                                                                .earnFiat = CDec(x("earn")),
                                                                                                .totalFiat = CDec(x("principal")) + CDec(x("earn"))}
                                             End Function).ToList

                output.positions.Add(p)
            Case GetInvestTimelineInput.eInvestChartType.Assets

                Dim positions = DT.Select.Select(Function(x) x("id").ToString).Distinct.ToList

                For Each z In positions
                    Dim name = DT.Select($"id ={z}").Select(Function(x) x("name").ToString).FirstOrDefault
                    Dim p As New GetInvestTimelineResult.position With {.id = CInt(z), .name = name}

                    p.candles = DT.Select($"id={z}").Select(Function(x)
                                                                Return New GetInvestTimelineResult.candle With {.dt = Common.ConvertDate(x("dt")),
                                                                                                    .label = x("label").ToString,
                                                                                                    .principalFiat = CDec(x("principal")),
                                                                                                    .earnFiat = CDec(x("earn")),
                                                                                                    .totalFiat = CDec(x("principal")) + CDec(x("earn"))}
                                                            End Function).ToList

                    output.positions.Add(p)
                Next
        End Select

        Return OK(Request, output)
    End Function
End Class