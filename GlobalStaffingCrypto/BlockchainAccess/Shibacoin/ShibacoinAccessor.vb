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
    End Class
End Namespace