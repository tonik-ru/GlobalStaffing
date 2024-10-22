Imports BitcoreClient

Namespace BlockchainAccess.Bells
    Public Class BellsAccessor
        Inherits Bitcoin.BitcoinAccessor

        Public Sub New(nodeUrl As String, rpcUrl As String, rpcUsername As String, rpcPassword As String, bitcoreUrl As String, bitcoreClient As BitcoreApiClient, defaultFeeRate As String)
            MyBase.New(nodeUrl, rpcUrl, rpcUsername, rpcPassword, bitcoreUrl, bitcoreClient, defaultFeeRate)

            Me.Network = BellsAltCoin.Bellscoin.Instance.Mainnet
        End Sub

        Protected Overrides Sub Init()
            _nativeCoin = New CryptoCoin With {.CoinCode = "BEL", .Decimals = 8, .Network = "BEL"}

            MyBase.Init()
        End Sub

    End Class
End Namespace