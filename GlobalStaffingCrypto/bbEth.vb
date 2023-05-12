Imports System.Net
Imports System.Numerics
Imports Nethereum.JsonRpc.Client
Imports Nethereum.Web3

Public Class bbEth
    Inherits EthBase

    Public Shared ReadOnly bbethcoin As New CryptoCoin() With {.CoinCode = "ETH", .Decimals = 18, .isBBNetwork = True, .Network = "BB", .isCredit = False}

    Sub New()
        Dim reader = New System.Configuration.AppSettingsReader
        Username = reader.GetValue("bbEthUsername", GetType(String)) ' ""
        Password = reader.GetValue("bbEthPassword", GetType(String)) ' "7a046bee5fb4460b98f9c1f15f518eb7"
        Url = reader.GetValue("bbEthUrl", GetType(String)) ' "https://mainnet.infura.io/v3/b1510d0b17e545b59c3aa96db190a3c0"
        _NodeURL = reader.GetValue("bbEthNodeUrl", GetType(String))
        AuthenticationHeader = New Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(Text.Encoding.UTF8.GetBytes(Username + ":" + Password)))

        blockRemoveDates = New Dictionary(Of BigInteger, Date)
        blockDates = New Dictionary(Of BigInteger, Date)
        _RecommendedGasPrice("bbSafeLow") = 1000000000
        defaultGasSpeed = "bbSafeLow"

        web3 = New Web3(Url, Nothing, AuthenticationHeader)
        network = "BB"
        _supportsEIP1559 = False
    End Sub

    Friend Overrides Async Function GetLastBlock() As Task(Of ULong)
        Await StrictNodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            If GetLastBlockDt.AddSeconds(30) < Now Then
                GetLastBlockDt = Now
                Dim web3 As New Web3(Url, Nothing, AuthenticationHeader)
                GetLastBlockValue = (Await web3.Eth.Blocks.GetBlockNumber.SendRequestAsync().ConfigureAwait(False)).Value
            End If
        Finally
            StrictNodeAccessLimit.Release(1)
        End Try

        Return GetLastBlockValue
    End Function


End Class
