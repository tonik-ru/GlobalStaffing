<Serializable>
Public Class ReservePool
    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        ID = Common.ConvertInteger(R("id"))
        name = Common.ConvertString(R("name"))
        Dim rows = R.GetChildRows("Wallets")
        If rows IsNot Nothing AndAlso rows.Length > 0 Then
            Wallets.AddRange(rows.Select(Function(x) New ReserveWallet(x)))
        End If

        If R.Table.Columns.Contains("reserveUsedUSDC") Then
            ReserveUsedUSDC = Common.ConvertDecimal(R("reserveUsedUSDC"))
            ReserveReplenishedUSDC = Common.ConvertDecimal(R("reserveReplenishUSDC"))
            ReserveUsedUSDT = Common.ConvertDecimal(R("reserveUsedUSDT"))
            ReserveReplenishedUSDT = Common.ConvertDecimal(R("reserveReplenishUSDT"))
            ReserveUsedETH = Common.ConvertDecimal(R("reserveUsedETH"))
            ReserveReplenishedETH = Common.ConvertDecimal(R("reserveReplenishETH"))
            ReserveUsedBTC = Common.ConvertDecimal(R("reserveUsedBTC"))
            ReserveReplenishedBTC = Common.ConvertDecimal(R("reserveReplenishBTC"))
        End If
    End Sub

    Public Property ID As Integer
    Public Property name As String
    Public Property ReserveUsedUSDC As Decimal
    Public Property ReserveReplenishedUSDC As Decimal
    Public Property ReserveUsedUSDT As Decimal
    Public Property ReserveReplenishedUSDT As Decimal
    Public Property ReserveUsedETH As Decimal
    Public Property ReserveReplenishedETH As Decimal
    Public Property ReserveUsedBTC As Decimal
    Public Property ReserveReplenishedBTC As Decimal

    <NonSerialized()> <Xml.Serialization.XmlIgnore()> Public Wallets As New List(Of ReserveWallet)
End Class
