Imports System.Numerics
Imports Nethereum.JsonRpc.Client

Public Class bbEth
    Inherits EthBase

    Protected Shared Shadows Username As String
    Protected Shared Shadows Password As String
    Protected Shared Shadows Url As String
    Protected Shared Shadows AuthenticationHeader As Net.Http.Headers.AuthenticationHeaderValue
    Protected Shared Shadows blockDates As Dictionary(Of BigInteger, DateTime)
    Protected Shared Shadows blockRemoveDates As Dictionary(Of BigInteger, DateTime)
    Protected Shared Shadows _RecommendedGasPrice As New Dictionary(Of String, BigInteger)

    Shared Sub New()
        Dim reader = New System.Configuration.AppSettingsReader
        Username = reader.GetValue("bbEthUsername", GetType(String)) ' ""
        Password = reader.GetValue("bbEthPassword", GetType(String)) ' "7a046bee5fb4460b98f9c1f15f518eb7"
        Url = reader.GetValue("bbEthUrl", GetType(String)) ' "https://mainnet.infura.io/v3/b1510d0b17e545b59c3aa96db190a3c0"
        Dim auth = New UserAuthentication() With {.UserName = Username, .Password = Password}
        AuthenticationHeader = auth.GetBasicAuthenticationHeaderValue()

        blockRemoveDates = New Dictionary(Of BigInteger, Date)
        blockDates = New Dictionary(Of BigInteger, Date)
        _RecommendedGasPrice("bbSafeLow") = 0
        defaultGasSpeed = "bbSafeLow"
    End Sub


End Class
