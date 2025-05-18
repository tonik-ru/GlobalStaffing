Option Strict On
Imports GlobalStaffingCrypto.BlockchainAccess.Bitcoin
Imports GlobalStaffingCrypto.BlockchainAccess.Litecoin
Imports GlobalStaffingCrypto.BlockchainAccess.Wyre
Imports GlobalStaffingCrypto.BlockchainAccess.Zil
Imports GlobalStaffingCrypto.Services
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffingCrypto.BlockchainAccess.Ethereum
Imports GlobalStaffingCrypto.BlockchainAccess.Kaspa
Imports GlobalStaffingCrypto.BlockchainAccess.Ethereum.Arbitrum

Namespace BlockchainAccess
    Public Class BlockchainAccessorFactory
        Public Shared Function GetStellarAccessor() As Stellar.StellarAccessor
            Dim reader = New Configuration.AppSettingsReader()
            Dim apiUrl = CStr(reader.GetValue("stellarExplorerUrl", GetType(String)))
            Return New Stellar.StellarAccessor(apiUrl, Stellar.ServerType.PublicServer)
        End Function

        Public Shared Function GetTronAccessor() As TronAccessor
            Dim reader = New Configuration.AppSettingsReader()
            Dim apiSecret As String = Nothing
            Try
                apiSecret = CStr(reader.GetValue("tronExplorerApiSecret", GetType(String)))
            Catch
            End Try

            Dim apiUrl = CStr(reader.GetValue("tronExplorerUrl", GetType(String)))
            Return New TronAccessor(apiUrl, apiSecret)
        End Function

        'Public Shared Function GetWyreAccessor() As WyreAccessor
        '    Try
        '        Dim ws = ServiceFactory.GetService(Of IWyreWalletService)()
        '        Dim apiClient = ApiClientFactory.GetMasterWyreApiClient()
        '        Return New WyreAccessor(ws, apiClient)
        '    Catch ex As Exception
        '        Return Nothing
        '    End Try
        'End Function

        Public Shared Function GetWyreAccessor(apiKey As Wyre.Model.WyreApiKeyInfo) As WyreAccessor
            Try
                Dim ws = ServiceFactory.GetService(Of IWyreWalletService)()
                Dim apiClient = ApiClientFactory.GetMasterWyreApiClient(apiKey)
                Return New WyreAccessor(ws, apiClient)
            Catch ex As Exception
                Return Nothing
            End Try
        End Function

        Public Shared Function GetBitcoinAccessor() As BitcoinAccessor
            Dim reader = New System.Configuration.AppSettingsReader()
            Dim nodeUrl = CStr(reader.GetValue("BtcUrl", GetType(String))) ' "http://144.168.49.242:8333/"
            Dim rpcUrl = CStr(reader.GetValue("BtcRpcUrl", GetType(String))) ' "http://144.168.49.242:8332/"
            Dim rpcUsername = CStr(reader.GetValue("BtcRpcUsername", GetType(String))) ' "u1"
            Dim rpcPassword = CStr(reader.GetValue("BtcRpcPassword", GetType(String))) ' "p1"
            Dim insightUrl = CStr(reader.GetValue("InsightBtcUrl", GetType(String))) ' "http://66.216.18.211:3003/api/BTC/mainnet/"
            Dim defaultFeeRate = CStr(reader.GetValue("BtcSelectFeeRate", GetType(String)))

            Dim bitcoreClient = ApiClientFactory.GetBitcoreClientFromUrl(insightUrl)
            Dim signerClient = ApiClientFactory.GetSignerApiClient()
            Return New BitcoinAccessor(nodeUrl, rpcUrl, rpcUsername, rpcPassword, insightUrl, bitcoreClient, defaultFeeRate, signerClient)
        End Function

        Public Shared Function GetLitecoinAccessor() As BitcoinAccessor
            Dim reader = New System.Configuration.AppSettingsReader()
            Dim nodeUrl = CStr(reader.GetValue("LtcUrl", GetType(String))) ' "http://144.168.49.242:8333/"
            Dim rpcUrl = CStr(reader.GetValue("LtcRpcUrl", GetType(String))) ' "http://144.168.49.242:8332/"
            Dim rpcUsername = CStr(reader.GetValue("LtcRpcUsername", GetType(String))) ' "u1"
            Dim rpcPassword = CStr(reader.GetValue("LtcRpcPassword", GetType(String))) ' "p1"
            Dim insightUrl = CStr(reader.GetValue("InsightLtcUrl", GetType(String))) ' "http://172.20.250.192:3000/api/LTC/mainnet"
            Dim defaultFeeRate = CStr(reader.GetValue("LtcSelectFeeRate", GetType(String)))

            Dim bitcoreClient = ApiClientFactory.GetBitcoreClientFromUrl(insightUrl)
            Dim signerClient = ApiClientFactory.GetSignerApiClient()
            Return New LitecoinAccessor(nodeUrl, rpcUrl, rpcUsername, rpcPassword, insightUrl, bitcoreClient, defaultFeeRate, signerClient)
        End Function

        Public Shared Function GetZillliqaAccessor() As ZilliqaAccessor
            Dim reader = New System.Configuration.AppSettingsReader()
            Dim apiEvmEndpoint = reader.GetValue("ZilApiEndpoint", "")
            Return New ZilliqaAccessor(apiEvmEndpoint)
        End Function

        Public Shared Function GetEtcAccessor() As EtcAccessor
            Return New EtcAccessor(New EtcEth())
        End Function

        Public Shared Function GetArbAccessor() As ArbAccessor
            Return New ArbAccessor(New ArbEth())
        End Function

        Public Shared Function GetDogeAccessor() As BitcoinAccessor
            Dim reader = New System.Configuration.AppSettingsReader()
            Dim nodeUrl = reader.GetValue("DogeUrl", "")
            Dim rpcUrl = reader.GetValue("DogeRpcUrl", "")
            Dim rpcUsername = reader.GetValue("DogeRpcUsername", "")
            Dim rpcPassword = reader.GetValue("DogeRpcPassword", "")
            Dim insightUrl = reader.GetValue("InsightDogeUrl", "")
            Dim defaultFeeRate = reader.GetValue("DogeSelectFeeRate", "")

            Dim bitcoreClient = ApiClientFactory.GetBitcoreClientFromUrl(insightUrl)
            Dim signerClient = ApiClientFactory.GetSignerApiClient()
            Return New Dogecoin.DogecoinAccessor(nodeUrl, rpcUrl, rpcUsername, rpcPassword, insightUrl, bitcoreClient, defaultFeeRate, signerClient)
        End Function

        Public Shared Function GetBelAccessor() As Bells.BellsAccessor
            Dim reader = New System.Configuration.AppSettingsReader()
            Dim nodeUrl = reader.GetValue("BelUrl", "")
            Dim rpcUrl = reader.GetValue("BelRpcUrl", "http://66.216.18.211:19918/")
            Dim rpcUsername = reader.GetValue("BelRpcUsername", "bitcorenodetest")
            Dim rpcPassword = reader.GetValue("BelRpcPassword", "local321")
            Dim insightUrl = reader.GetValue("InsightBelUrl", "http://66.216.18.211:3010/api/BEL/mainnet/")
            Dim defaultFeeRate = reader.GetValue("BelSelectFeeRate", "fast")

            Dim bitcoreClient = ApiClientFactory.GetBitcoreClientFromUrl(insightUrl)
            Dim signerClient = ApiClientFactory.GetSignerApiClient()
            Return New Bells.BellsAccessor(nodeUrl, rpcUrl, rpcUsername, rpcPassword, insightUrl, bitcoreClient, defaultFeeRate, signerClient)
        End Function

        Public Shared Function GetLkyAccessor() As Luckycoin.LuckyAccessor
            Dim reader = New System.Configuration.AppSettingsReader()
            Dim nodeUrl = reader.GetValue("LkyUrl", "")
            Dim rpcUrl = reader.GetValue("LkyRpcUrl", "http://66.216.18.211:19580/")
            Dim rpcUsername = reader.GetValue("LkyRpcUsername", "bitcorenodetest")
            Dim rpcPassword = reader.GetValue("LkyRpcPassword", "local321")
            Dim insightUrl = reader.GetValue("InsightLkyUrl", "http://66.216.18.211:3011/api/LKY/mainnet/")
            Dim defaultFeeRate = reader.GetValue("LkySelectFeeRate", "fast")

            Dim bitcoreClient = ApiClientFactory.GetBitcoreClientFromUrl(insightUrl)
            Dim signerClient = ApiClientFactory.GetSignerApiClient()
            Return New Luckycoin.LuckyAccessor(nodeUrl, rpcUrl, rpcUsername, rpcPassword, insightUrl, bitcoreClient, defaultFeeRate, signerClient)
        End Function

        Public Shared Function GetJkcAccessor() As Junkcoin.JunkcoinAccessor
            Dim reader = New System.Configuration.AppSettingsReader()
            Dim nodeUrl = reader.GetValue("JkcUrl", "")
            Dim rpcUrl = reader.GetValue("JkcRpcUrl", "http://66.216.18.211:19620/")
            Dim rpcUsername = reader.GetValue("JkcRpcUsername", "bitcorenodetest")
            Dim rpcPassword = reader.GetValue("JkcRpcPassword", "local321")
            Dim insightUrl = reader.GetValue("InsightJkcUrl", "http://66.216.18.211:3014/api/JKC/mainnet/")
            Dim defaultFeeRate = reader.GetValue("JkcSelectFeeRate", "fast")

            Dim bitcoreClient = ApiClientFactory.GetBitcoreClientFromUrl(insightUrl)
            Dim signerClient = ApiClientFactory.GetSignerApiClient()
            Return New Junkcoin.JunkcoinAccessor(nodeUrl, rpcUrl, rpcUsername, rpcPassword, insightUrl, bitcoreClient, defaultFeeRate, signerClient)
        End Function

        Public Shared Function GetPepAccessor() As Pepcoin.PepcoinAccessor
            Dim reader = New System.Configuration.AppSettingsReader()
            Dim nodeUrl = reader.GetValue("PepUrl", "")
            Dim rpcUrl = reader.GetValue("PepRpcUrl", "http://66.216.18.211:19590/")
            Dim rpcUsername = reader.GetValue("PepRpcUsername", "bitcorenodetest")
            Dim rpcPassword = reader.GetValue("PepRpcPassword", "local321")
            Dim insightUrl = reader.GetValue("InsightPepUrl", "http://66.216.18.211:3012/api/PEP/mainnet/")
            Dim defaultFeeRate = reader.GetValue("PepSelectFeeRate", "fast")

            Dim bitcoreClient = ApiClientFactory.GetBitcoreClientFromUrl(insightUrl)
            Dim signerClient = ApiClientFactory.GetSignerApiClient()
            Return New Pepcoin.PepcoinAccessor(nodeUrl, rpcUrl, rpcUsername, rpcPassword, insightUrl, bitcoreClient, defaultFeeRate, signerClient)
        End Function

        Public Shared Function GetKadenaAccessor(chain As String) As Kadena.KadenaAccessor
            Return New Kadena.KadenaAccessor(chain)
        End Function

        Public Shared Function GetKaspaAccessor() As KaspaAccessor
            Dim reader = New System.Configuration.AppSettingsReader()
            Dim nodeUrl = reader.GetValue("KaspaUrl", "http://66.216.18.211:16210")
            'Dim restUrl = reader.GetValue("KaspaRestUrl", "https://api.kaspa.org/")
            Dim restUrl = reader.GetValue("KaspaRestUrl", "http://66.216.18.211:3200")
            Dim walletUrl = reader.GetValue("KaspaWalletUrl", "66.216.18.211:8182")
            Return New KaspaAccessor(nodeUrl, restUrl, walletUrl)
        End Function

        Public Shared Function GetBBAccessor() As BBAccessor
            Return New BBAccessor(New bbEth())
        End Function

        Public Shared Function GetEthAccessor() As EthAccessor
            Return New EthAccessor()
        End Function

        Public Shared Function GetShicAccessor() As Shibacoin.ShibacoinAccessor
            Dim reader = New System.Configuration.AppSettingsReader()
            Dim nodeUrl = reader.GetValue("ShicUrl", "")
            Dim rpcUrl = reader.GetValue("ShicRpcUrl", "http://66.216.18.211:19630/")
            Dim rpcUsername = reader.GetValue("ShicRpcUsername", "bitcorenodetest")
            Dim rpcPassword = reader.GetValue("ShicRpcPassword", "local321")
            Dim insightUrl = reader.GetValue("InsightShicUrl", "http://66.216.18.211:3015/api/SHIC/mainnet/")
            Dim defaultFeeRate = reader.GetValue("ShicSelectFeeRate", "fast")

            Dim bitcoreClient = ApiClientFactory.GetBitcoreClientFromUrl(insightUrl)
            Dim signerClient = ApiClientFactory.GetSignerApiClient()
            Return New Shibacoin.ShibacoinAccessor(nodeUrl, rpcUrl, rpcUsername, rpcPassword, insightUrl, bitcoreClient, defaultFeeRate, signerClient)
        End Function
    End Class
End Namespace