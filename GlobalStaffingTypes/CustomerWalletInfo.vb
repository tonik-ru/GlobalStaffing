Option Strict On
Public Class CustomerWalletInfo
    Public Property Address As String
    Public Property AppID As Integer
    Public Property CoinCode As String
    Public Property CustomerID As Integer
    Public Property WalletData As String

    Public Sub New(r As DataRow)
        Address = r.Field(Of String)("Address")
        AppID = r.Field(Of Integer)("AppID")
        CoinCode = r.Field(Of String)("CoinCode")
        CustomerID = r.Field(Of Integer)("CustomerID")
        WalletData = r.Field(Of String)("WalletData")
    End Sub
End Class
