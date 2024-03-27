Option Strict On

<Serializable>
Public Class ReservePool
    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        ID = Common.ConvertInteger(R("id"))
        name = Common.ConvertString(R("name"))
        MasterCustomerId = Common.ConvertInteger(R("MasterCustomerId"))
        If R.Table.DataSet.Tables.Count = 1 Then Return

        Dim rows = R.GetChildRows("Wallets")
        If rows IsNot Nothing AndAlso rows.Length > 0 Then
            Wallets.AddRange(rows.Select(Function(x) New ReserveWallet(x)))
        End If

        ReserveRules.AddRange(R.GetChildRows("ReserveRules").Select(Function(x) New ReserveRule(x)))

        If R.Table.Columns.Contains("reserveUsedUSDC") Then
            ReserveUSDC = Common.ConvertDecimal(R("ReserveUSDC"))
            ReserveUsedUSDC = Common.ConvertDecimal(R("reserveUsedUSDC"))
            ReserveReplenishedUSDC = Common.ConvertDecimal(R("reserveReplenishUSDC"))
            ReserveUSDT = Common.ConvertDecimal(R("ReserveUSDT"))
            ReserveUsedUSDT = Common.ConvertDecimal(R("reserveUsedUSDT"))
            ReserveReplenishedUSDT = Common.ConvertDecimal(R("reserveReplenishUSDT"))
            ReserveETH = Common.ConvertDecimal(R("ReserveETH"))
            ReserveUsedETH = Common.ConvertDecimal(R("reserveUsedETH"))
            ReserveReplenishedETH = Common.ConvertDecimal(R("reserveReplenishETH"))
            ReserveBTC = Common.ConvertDecimal(R("ReserveBTC"))
            ReserveUsedBTC = Common.ConvertDecimal(R("reserveUsedBTC"))
            ReserveReplenishedBTC = Common.ConvertDecimal(R("reserveReplenishBTC"))
        End If
    End Sub

    Public Property ID As Integer
    Public Property name As String
    Public Property ReserveUSDC As Decimal
    Public Property ReserveUsedUSDC As Decimal
    Public Property ReserveReplenishedUSDC As Decimal
    Public Property ReserveUSDT As Decimal
    Public Property ReserveUsedUSDT As Decimal
    Public Property ReserveReplenishedUSDT As Decimal
    Public Property ReserveETH As Decimal
    Public Property ReserveUsedETH As Decimal
    Public Property ReserveReplenishedETH As Decimal
    Public Property ReserveBTC As Decimal
    Public Property ReserveUsedBTC As Decimal
    Public Property ReserveReplenishedBTC As Decimal
    Public Property MasterCustomerId As Integer

    <NonSerialized()> <Xml.Serialization.XmlIgnore()> Public Wallets As New List(Of ReserveWallet)

    Public Property ReserveRules As New List(Of ReserveRule)

    Public Function AvailableReserve(CoinCode As String) As Decimal
        Return Wallets.Where(Function(x) String.Compare(x.coinCode, CoinCode, True) = 0).Sum(Function(x) x.WalletBalance - x.PendingBalance)
    End Function
End Class