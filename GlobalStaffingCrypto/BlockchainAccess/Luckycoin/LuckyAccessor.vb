Imports System.Numerics
Imports BitcoreClient
Imports GlobalStaffingCrypto.Core

Namespace BlockchainAccess.Luckycoin
    Public Class LuckyAccessor
        Inherits Bitcoin.BitcoinAccessor

        Public Sub New(nodeUrl As String, rpcUrl As String, rpcUsername As String, rpcPassword As String, bitcoreUrl As String, bitcoreClient As BitcoreApiClient, defaultFeeRate As String, signerClient As SignerApi.SignerApiClient)
            MyBase.New(nodeUrl, rpcUrl, rpcUsername, rpcPassword, bitcoreUrl, bitcoreClient, defaultFeeRate, signerClient)

            'Me.Network = AltNetworks.Luckycoin.Instance.Mainnet
            Me.Network = LuckycoinAlt.AltNetworks.Luckycoin.Instance.Mainnet
        End Sub

        Protected Overrides Sub Init()
            _nativeCoin = New CryptoCoin With {.CoinCode = "LKY", .Decimals = 8, .Network = "LKY"}

            MyBase.Init()
        End Sub

        'we need higher rates for gas
        'it's ok for regular transfers, but usually we have 1sat per byte rate, and this is too low
        'and exchanges do not like rbf txs
        Public Overrides Async Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger))
            Dim client = GetRpcClient()
            Dim height = Await Executor.ExecuteWithRetryAsync(Function() GetBlockCount(), 3).ConfigureAwait(False)
            Dim response = Await client.SendCommandAsync("getblockstats", height).ConfigureAwait(False)
            Dim p0 = CDec(response.Result("feerate_percentiles")(1))
            Dim p1 = CDec(response.Result("feerate_percentiles")(2))
            Dim p3 = CDec(response.Result("feerate_percentiles")(4))

            Dim output As New Dictionary(Of String, BigInteger)
            output.Add($"safeLow", New BigInteger(CULng(Math.Floor(p0 * 0.8 * 3))))
            output.Add($"average", New BigInteger(CULng(Math.Floor((p0 + p1) / 2 * 3))))
            output.Add($"fast", New BigInteger(CULng(p1 * 3)))
            output.Add($"fastest", New BigInteger(CULng(p3 * 3)))

            Return output
        End Function
    End Class
End Namespace