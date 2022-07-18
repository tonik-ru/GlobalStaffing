<Serializable>
Public Class EtherToken
    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        Id = r.Field(Of Integer)("Id")
        CoinCode = r.Field(Of String)("CoinCode")
        Network = r.Field(Of String)("Network")
        ContractAddress = r.Field(Of String)("ContractAddress")
        Decimals = r.Field(Of Byte)("Decimals")
        bbContractAddress = r.Field(Of String)("bbContractAddress")
        bbCoinCode = r.Field(Of String)("bbCoinCode")
    End Sub

    Public Property Id As Integer
    Public Property CoinCode As String
    Public Property Network As String
    Public Property ContractAddress As String
    Public Property Decimals As Byte
    Public Property bbContractAddress As String
    Public Property bbCoinCode As String
    Public Property IsGasRequired As Boolean
End Class
