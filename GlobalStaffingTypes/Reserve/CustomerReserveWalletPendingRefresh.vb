Option Strict On

Public Class CustomerReserveWalletPendingRefresh
    Public Property Id As Integer
    Public Property ReserveId As Integer
    Public Property Address As String
    Public Property CoinCode As String
    Public Property Network As String
    Public Property Balance As Decimal?
    Public Property BalanceLastCheck As DateTime?
    Public Property BalanceBlock As Long?

    Public Sub New(r As DataRow)
        Id = r.Field(Of Integer)("Id")
        ReserveId = r.Field(Of Integer)("ReserveId")
        Address = r.Field(Of String)("Address")
        CoinCode = r.Field(Of String)("CoinCode")
        Network = r.Field(Of String)("Network")
        Balance = r.Field(Of Decimal?)("Balance")
        BalanceLastCheck = r.Field(Of DateTime?)("BalanceLastCheck")
        BalanceBlock = r.Field(Of Long?)("BalanceBlock")
    End Sub
End Class
