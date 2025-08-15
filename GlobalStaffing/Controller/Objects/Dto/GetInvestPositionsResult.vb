Public Class GetInvestPositionsResult
    Public Property positions As New List(Of InvestPositionView1)
    Public Property todayBalanceFiat As Decimal
    Public Property yesterdayBalanceFiat As Decimal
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
    Public Property startPrincipalFiat As Decimal
    Public Property prevMonthPrincipalFiat As Decimal
    Public Property monthPrincipalFiat As Decimal
    Public Property yesterdayPrincipalFiat As Decimal
    Public Property todayPrincipalFiat As Decimal
    Public Property prevMonthEarnFiat As Decimal
    Public Property monthEarnFiat As Decimal
    Public Property yesterdayEarnFiat As Decimal
    Public Property todayEarnFiat As Decimal
    Public Property totalDepositFiat As Decimal
    Public Property totalWithdrawFiat As Decimal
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

        startPrincipalFiat = Common.ConvertDecimal(R("startPrincipalFiat"))
        prevMonthPrincipalFiat = Common.ConvertDecimal(R("prevMonthPrincipalFiat"))
        monthPrincipalFiat = Common.ConvertDecimal(R("monthPrincipalFiat"))
        yesterdayPrincipalFiat = Common.ConvertDecimal(R("yesterdayPrincipalFiat"))
        todayPrincipalFiat = Common.ConvertDecimal(R("todayPrincipalFiat"))
        yesterdayEarnFiat = Common.ConvertDecimal(R("yesterdayEarnFiat"))
        todayEarnFiat = Common.ConvertDecimal(R("todayEarnFiat"))
        monthEarnFiat = Common.ConvertDecimal(R("monthEarnFiat"))
        prevMonthEarnFiat = Common.ConvertDecimal(R("prevMonthEarnFiat"))

        totalDepositFiat = Common.ConvertDecimal(R("totalDepositFiat"))
        totalWithdrawFiat = Common.ConvertDecimal(R("totalWithdrawFiat"))

        avgAPY = todayEarnFiat * 100 / (totalDepositFiat - totalWithdrawFiat) * 365
        avgDPY = todayEarnFiat * 100 / (totalDepositFiat - totalWithdrawFiat)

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
    Public Property earned As Decimal
    Public Property updateDate As DateTime

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        coinCode = R("coinCode").ToString
        balance = Common.ConvertDecimal(R("balance"))
        earned = Common.ConvertDecimal(R("earned"))
        updateDate = Common.ConvertDate(R("updateDate"))
    End Sub
End Class
