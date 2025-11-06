Public Class GetInvestPositionsResult
    Public Property positions As New List(Of InvestPositionView1)
    Public Property todayBalanceFiat As Decimal
    Public Property monthBalanceFiat As Decimal


End Class

Public Class InvestPositionView1
    Public Property id As Integer
    Public Property name As String
    Public Property protocol As String
    Public Property feeTier As Decimal
    Public Property createDate As DateTime
    Public Property type As eInvestType
    Public Property apy As Decimal
    Public Property rewardAPY As Decimal

    Public Property todayDepositFiat As Decimal
    Public Property todayWithdrawFiat As Decimal
    Public Property monthDepositFiat As Decimal
    Public Property monthWithdrawFiat As Decimal
    Public Property todayBalanceFiat As Decimal
    Public Property monthBalanceFiat As Decimal
    Public Property todayEarnFiat As Decimal
    Public Property monthEarnFiat As Decimal

    Public Property avgAPY As Decimal
    Public Property avgDPY As Decimal

    Public Property coin1 As String
    Public Property coin2 As String
    Public Property url As String

    Public Property offerID As Integer
    Public Property providerAccountID As String
    Public Property appID As Integer

    Public Property entries As List(Of InvestPositionEntry)

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        id = R("id")
        offerID = R("offerID")
        appID = R("appID")
        providerAccountID = R("providerAccountID").ToString
        createDate = Common.ConvertDate(R("createDate"))
        name = R("name").ToString
        protocol = R("protocol").ToString
        feeTier = Common.ConvertDecimal(R("feeTier"))
        apy = Common.ConvertDecimal(R("apy"))
        rewardAPY = Common.ConvertDecimal(R("rewardAPY"))
        coin1 = R("coinCode1").ToString
        coin2 = R("coinCode2").ToString
        type = Common.ConvertInteger(R("providerID"))

        todayDepositFiat = Common.ConvertDecimal(R("todayDepositFiat"))
        todayWithdrawFiat = Common.ConvertDecimal(R("todayWithdrawFiat"))
        monthDepositFiat = Common.ConvertDecimal(R("monthDepositFiat"))
        monthWithdrawFiat = Common.ConvertDecimal(R("monthWithdrawFiat"))
        todayBalanceFiat = Common.ConvertDecimal(R("todayBalanceFiat"))
        monthBalanceFiat = Common.ConvertDecimal(R("monthBalanceFiat"))
        todayEarnFiat = Common.ConvertDecimal(R("todayEarnFiat"))
        monthEarnFiat = Common.ConvertDecimal(R("monthEarnFiat"))


        If todayDepositFiat - todayWithdrawFiat > 0 Then
            Dim yestEarnFiat = Common.ConvertDecimal(R("yestEarnFiat"))
            If yestEarnFiat > 0 Then
                avgAPY = (todayEarnFiat - yestEarnFiat) * 100 / (todayDepositFiat - todayWithdrawFiat) * 365
            End If
            avgDPY = todayEarnFiat * 100 / (todayDepositFiat - todayWithdrawFiat)
        End If

        entries = R.GetChildRows("positions").Select(Function(x) New InvestPositionEntry(x)).ToList

        Select Case type
            Case eInvestType.LP
                Dim parts = Split(providerAccountID, "_")
                If parts(0).ToLower.EndsWith("uni") Then
                    url = $"https://app.uniswap.org/positions/{parts(2)}/ethereum/{parts(4)}"
                Else
                    url = ""
                End If
            Case Else
                url = ""
        End Select
    End Sub
End Class

Public Enum eInvestType
    None = 0
    LP = 1
    Stake = 2
End Enum

Public Class InvestPositionEntry
    Public Property coinCode As String
    Public Property balance As Decimal
    Public Property balanceFiat As Decimal
    Public Property earned As Decimal
    Public Property earnedFiat As Decimal
    Public Property updateDate As DateTime

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        coinCode = R("coinCode").ToString
        balance = Common.ConvertDecimal(R("balance"))
        earned = Common.ConvertDecimal(R("earned"))
        updateDate = Common.ConvertDate(R("updateDate"))

        Dim amountFiat As Decimal = Threading.Tasks.Task.Run(Async Function() Await GlobalStaffing.CoinRates.ConvertAmountAsync(coinCode, SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode, balance)).GetAwaiter.GetResult
        balanceFiat = amountFiat

        amountFiat = Threading.Tasks.Task.Run(Async Function() Await GlobalStaffing.CoinRates.ConvertAmountAsync(coinCode, SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode, earned)).GetAwaiter.GetResult
        earnedFiat = amountFiat
    End Sub
End Class
