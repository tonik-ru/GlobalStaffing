Option Strict On

Imports BitcoreClient

Namespace BlockchainAccess.Litecoin

    Public Class LitecoinAccessor
        Inherits Bitcoin.BitcoinAccessor
        Implements IBlockchainAccess

        Public Sub New(nodeUrl As String, rpcUrl As String, rpcUsername As String, rpcPassword As String, bitcoreUrl As String, bitcoreClient As BitcoreApiClient, defaultFeeRate As String, signerClient As SignerApi.SignerApiClient)
            MyBase.New(nodeUrl, rpcUrl, rpcUsername, rpcPassword, bitcoreUrl, bitcoreClient, defaultFeeRate, signerClient)

            Me.Network = NBitcoin.Altcoins.AltNetworkSets.Litecoin.Mainnet
        End Sub

        Protected Overrides Sub Init()
            _nativeCoin = New CryptoCoin With {.CoinCode = "LTC", .Decimals = 8, .Network = "LTC"}

            MyBase.Init()
        End Sub

        Protected Overrides Function GetDefaultFeeRates() As Dictionary(Of String, Decimal)
            Dim tmpFeeRate = New Dictionary(Of String, Decimal)()
            tmpFeeRate("safeLow") = 1
            tmpFeeRate("average") = 5
            tmpFeeRate("fast") = 10
            tmpFeeRate("fastest") = 20
            Return tmpFeeRate
        End Function

        Protected Overrides Function GetExplorerURL(walletAddress As String) As String
            Return $"https://litecoinspace.org/address/{walletAddress}"
        End Function
    End Class
End Namespace