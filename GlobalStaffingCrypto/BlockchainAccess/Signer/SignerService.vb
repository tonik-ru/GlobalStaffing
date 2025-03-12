Namespace BlockchainAccess.Signer
    Public Class SignerService
        Public Async Function StartCreateWallet(sessionUuid As String, network As String, shareCount As Integer, threshold As Integer, enableRecovery As Boolean) As Task
            Dim client = ApiClientFactory.GetSignerApiClient()
            Dim bcType = ConvertNetworkToBlockchain(network)

            Await client.StartCreateWalletAsync(New SignerApi.CreateWalletRequestDto With {.BlockchainType = bcType, .ShareCount = shareCount, .Threshold = threshold, .WalletType = SignerApi.WalletType.MPC, .CreateBackupKey = enableRecovery, .Uuid = sessionUuid}).ConfigureAwait(False)
        End Function

        Public Async Function GetCreatedWallet(sessionUuid As String, network As String) As Task(Of NewWallet)
            Dim client = ApiClientFactory.GetSignerApiClient()
            Dim r = Await client.GetCreatedWalletAsync(New SignerApi.GetCreatedWalletRequestDto With {.SessionUuid = sessionUuid}).ConfigureAwait(False)
            Dim w = New NewWallet With {.address = Crypto.GetWalletAddress(r.SecretKey, New CryptoCoin With {.Network = network}),
                .network = network,
                .privateKey = r.SecretKey
                }
            Return w
        End Function


        'Public Async Function SignTransaction(sessionId As String, message As String, secretKey As String, network As String) As Task(Of Object)
        '    Dim client = ApiClientFactory.GetSignerApiClient()
        '    Dim bcType = ConvertNetworkToBlockchain(network)

        '    Dim r = Await client.SignMessageAsync(New SignerApi.SignMessageRequestDto With {
        '                                        .BlockchainType = bcType,
        '                                        .SecretKey = secretKey,
        '                                        .WalletType = SignerApi.WalletType.MPC,
        '                                        .Message = message,
        '                                        .Uuid = sessionId})

        'End Function

        Public Shared Function ConvertNetworkToBlockchain(network As String) As SignerApi.BlockchainType
            Dim bcType = SignerApi.BlockchainType.Ethereum
            If Crypto.IsBitcoinLikeNetwork(network) Then
                bcType = SignerApi.BlockchainType.Bitcoin
            ElseIf Crypto.IsEthLikeNetwork(network) Then
                bcType = SignerApi.BlockchainType.Ethereum
            Else
                Throw New ApplicationException($"Network :{network} not supported")
            End If
            Return bcType
        End Function
    End Class
End Namespace