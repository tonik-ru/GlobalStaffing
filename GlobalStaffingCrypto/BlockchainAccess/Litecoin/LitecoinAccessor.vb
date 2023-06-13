Option Strict On

Imports BitcoreClient

Namespace BlockchainAccess.Litecoin

    Public Class LitecoinAccessor
        Inherits Bitcoin.BitcoinAccessor
        Implements IBlockchainAccess

        Public Sub New(nodeUrl As String, rpcUrl As String, rpcUsername As String, rpcPassword As String, bitcoreUrl As String, bitcoreClient As BitcoreApiClient, defaultFeeRate As String)
            MyBase.New(nodeUrl, rpcUrl, rpcUsername, rpcPassword, bitcoreUrl, bitcoreClient, defaultFeeRate)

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

        Public Overrides Function IsValidCoin(coin As CryptoCoin) As Boolean Implements IBlockchainAccess.IsValidCoin
            Return coin.isLtcBlockchain()
        End Function
    End Class
End Namespace