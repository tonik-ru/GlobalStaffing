Option Strict On
Public Class ReserveWalletInfo
    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        Id = Common.ConvertInteger(r("id"))
        ReserveId = Common.ConvertInteger(r("ReserveId"))
        Address = Common.ConvertString(r("address"))
        CoinCode = Common.ConvertString(r("CoinCode"))
        Network = Common.ConvertString(r("Network"))
        PrivateKeyId = Common.ConvertString(r("PrivateKeyId"))
    End Sub

    Public Property Id As Integer
    Public Property ReserveId As Integer
    Public Property Address As String
    Public Property CoinCode As String
    Public Property Network As String
    Public Property PrivateKeyId As String
End Class
