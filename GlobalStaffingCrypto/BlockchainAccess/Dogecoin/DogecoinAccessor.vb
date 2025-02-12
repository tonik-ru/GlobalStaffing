Option Strict On

Imports System.Numerics
Imports BitcoreClient
Imports GlobalStaffingCrypto.Core

Namespace BlockchainAccess.Dogecoin
    Public Class DogecoinAccessor
        Inherits Bitcoin.BitcoinAccessor
        Implements IBlockchainAccess

        Public Sub New(nodeUrl As String, rpcUrl As String, rpcUsername As String, rpcPassword As String, bitcoreUrl As String, bitcoreClient As BitcoreApiClient, defaultFeeRate As String, signerClient As SignerApi.SignerApiClient)
            MyBase.New(nodeUrl, rpcUrl, rpcUsername, rpcPassword, bitcoreUrl, bitcoreClient, defaultFeeRate, signerClient)

            Me.Network = NBitcoin.Altcoins.AltNetworkSets.Dogecoin.Mainnet
        End Sub

        Protected Overrides Sub Init()
            _nativeCoin = New CryptoCoin With {.CoinCode = "DOGE", .Decimals = 8, .Network = "DOGE"}

            MyBase.Init()
        End Sub

        Protected Overrides Function GetDefaultFeeRates() As Dictionary(Of String, Decimal)
            Dim tmpFeeRate = New Dictionary(Of String, Decimal)()
            tmpFeeRate("safeLow") = 3500
            tmpFeeRate("average") = 5000
            tmpFeeRate("fast") = 6000
            tmpFeeRate("fastest") = 7000
            Return tmpFeeRate
        End Function

        Public Overrides Async Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger)) Implements IBlockchainAccess.GetFeeRates
            'Dim dfr = GetDefaultFeeRates()
            'Dim res = dfr.ToDictionary(Function(x) x.Key, Function(x) New BigInteger(x.Value))
            'Return res

            Dim output As New Dictionary(Of String, BigInteger)

            'THIS CODE DOESN'T WORK ANY MORE
            'there is an issue on github about this.
            'for now we use fixed rates (as per docs)
            'and MinFee is 0.005 DOGE per tx
            Try
                Dim client = GetRpcClient()

                Dim feePerKb = Await client.EstimateSmartFeeAsync(10, NBitcoin.RPC.EstimateSmartFeeMode.Conservative)
                Dim p0 = feePerKb.FeeRate.SatoshiPerByte

                output = New Dictionary(Of String, BigInteger)
                output.Add($"safeLow", New BigInteger(CULng(Math.Floor(p0 * 0.8))))
                output.Add($"average", New BigInteger(CULng(Math.Floor(p0))))
                output.Add($"fast", New BigInteger(CULng(p0 * 1.2)))
                output.Add($"fastest", New BigInteger(CULng(p0 * 1.5)))
                Return output
            Catch ex As Exception
                Dim dfr = GetDefaultFeeRates()
                output = dfr.ToDictionary(Function(x) x.Key, Function(x) New BigInteger(x.Value))
            End Try
            Return output
        End Function

        'this is a workaround for old NBitcoin.Altcoins lib
        'lib forces MinFee to 1 DOGE, but this is not what we want
        'latest version doesn't set such limit, so we override it here
        Protected Overrides Function CreateTransactionBuilder() As NBitcoin.TransactionBuilder
            Dim builder = MyBase.CreateTransactionBuilder()
            builder.StandardTransactionPolicy.MinFee = NBitcoin.Money.Coins(1D)
            Return builder
        End Function

        Protected Overrides Function GetExplorerURL(walletAddress As String) As String
            Return $"https://dogechain.info/address/{walletAddress}"
        End Function
    End Class
End Namespace