Imports System.Numerics
Imports BitcoreClient
Imports GlobalStaffingCrypto.Core

Namespace BlockchainAccess.Shibacoin
    Public Class ShibacoinAccessor
        Inherits Bitcoin.BitcoinAccessor

        Public Sub New(nodeUrl As String, rpcUrl As String, rpcUsername As String, rpcPassword As String, bitcoreUrl As String, bitcoreClient As BitcoreApiClient, defaultFeeRate As String, signerClient As SignerApi.SignerApiClient)
            MyBase.New(nodeUrl, rpcUrl, rpcUsername, rpcPassword, bitcoreUrl, bitcoreClient, defaultFeeRate, signerClient)

            Me.Network = AltNetworks.Shibacoin.Instance.Mainnet
        End Sub

        Protected Overrides Sub Init()
            _nativeCoin = New CryptoCoin With {.CoinCode = "SHIC", .Decimals = 8, .Network = "SHIC"}

            MyBase.Init()
        End Sub

        Public Overrides Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger))
            Dim output As New Dictionary(Of String, BigInteger)

            'fixed fee rate 0.01 / kb
            output = New Dictionary(Of String, BigInteger)
            output.Add($"safeLow", New BigInteger(1000))
            output.Add($"average", New BigInteger(1000))
            output.Add($"fast", New BigInteger(1000))
            output.Add($"fastest", New BigInteger(1000))
            Return Task.FromResult(output)
        End Function
    End Class
End Namespace