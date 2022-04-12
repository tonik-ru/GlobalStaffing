Public Class KnownTxInfo
    Public Property Id As Integer
    Public Property ToWallet As String
    Public Property TxId As String
    Public Property CoinCode As String
    Public Property Network As String
    Public Property Amount As Decimal

    Public Sub New(r As DataRow)
        Id = r.Field(Of Integer)("id")
        ToWallet = r.Field(Of String)("ToWallet")
        TxId = r.Field(Of String)("TxId")
        CoinCode = r.Field(Of String)("CoinCode")
        Network = r.Field(Of String)("Network")
        Amount = r.Field(Of Decimal)("Amount")
    End Sub
End Class
