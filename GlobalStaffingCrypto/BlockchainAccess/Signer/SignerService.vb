Imports SignerApi

Namespace BlockchainAccess.Signer
    Public Class SignerService
        Public Async Function StartCreateWallet(sessionUuid As String, network As String, shareCount As Integer, threshold As Integer) As Task
            Dim client = ApiClientFactory.GetSignerApiClient()
            Dim bcType = ConvertNetworkToBlockchain(network)

            Await client.StartCreateWalletAsync(New SignerApi.CreateWalletRequestDto With {.BlockchainType = bcType, .ShareCount = shareCount, .Threshold = threshold, .WalletType = SignerApi.WalletType.MPC, .CreateBackupKey = True, .Uuid = sessionUuid}).ConfigureAwait(False)
        End Function

        Public Async Function GetCreatedWallet(sessionUuid As String) As Task(Of CreateWalletResponseDto)
            Dim client = ApiClientFactory.GetSignerApiClient()
            Dim r = Await client.GetCreatedWalletAsync(New SignerApi.GetCreatedWalletRequestDto With {.SessionUuid = sessionUuid}).ConfigureAwait(False)
            'Dim w = New NewWallet With {.address = r.Address,
            '    .network = r.BlockchainType.ToString(),
            '    .privateKey = r.SecretKey
            '    }
            Return r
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
            Dim bcType = SignerApi.BlockchainType.Bitcoin
            If network = "BTC" Then
                bcType = SignerApi.BlockchainType.Binance
            ElseIf network = "ETH" Then
                bcType = SignerApi.BlockchainType.Ethereum
            Else
                Throw New ApplicationException($"Network :{network} not supported")
            End If
            Return bcType
        End Function
    End Class
End Namespace