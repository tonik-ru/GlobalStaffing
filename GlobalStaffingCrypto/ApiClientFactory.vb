Option Strict On
Imports BitcoreClient
Imports GlobalStaffingCrypto.BlockchainAccess.Wyre.Model
Imports GlobalStaffingCrypto.ExchangeService
Imports GlobalStaffingCrypto.Core

Public Class ApiClientFactory
    Private Shared btcBitcoreUrl As String
    Shared Sub New()
        Dim reader = New System.Configuration.AppSettingsReader
        btcBitcoreUrl = DirectCast(reader.GetValue("InsightBtcUrl", GetType(String)), String)
        If btcBitcoreUrl.IndexOf("/api") > 0 Then ' like in http://66.216.18.211:3003/api/BTC/mainnet/
            btcBitcoreUrl = btcBitcoreUrl.Substring(0, btcBitcoreUrl.IndexOf("/api"))
        End If
    End Sub

    Public Shared Function GetBitcoreClient(coin As String, Optional network As String = "mainnet") As BitcoreApiClient
        If String.Compare(coin, "BTC", True) = 0 Then
            Return New BitcoreApiClient("BTC", btcBitcoreUrl, network)
        Else
            Throw New ApplicationException($"No Bitcore available for {coin} {network}")
        End If
    End Function

    Public Shared Function GetNftServiceClient() As NftService.NftServiceClient
        Return New NftService.NftServiceClient()
    End Function

    Public Shared Function GetBitcoreClientFromUrl(bitcoreUrl As String) As BitcoreApiClient
        'we expect  http://66.216.18.211:3003/api/BTC/mainnet/
        'we can't have http://66.216.18.211:3003, because for ETC network component will be 'ETH', not 'ETC'
        Dim p1 = bitcoreUrl.IndexOf("/api")
        If p1 < 0 Then
            Throw New ApplicationException($"Invalid bitcore url: {bitcoreUrl}")
        End If
        Dim apiUrl = bitcoreUrl.Substring(0, p1)
        Dim spls = bitcoreUrl.Substring(p1).Split("/"c)
        If spls.Length > 2 Then
            Return New BitcoreApiClient(spls(2), apiUrl, spls(3))
        End If
        Throw New ApplicationException($"Invalid bitcore url: {bitcoreUrl}")
    End Function

    'Public Shared Function GetMasterWyreApiClient() As WyreApi.ApiClientusing System.Text;
    '    Dim reader = New Configuration.AppSettingsReader()
    '    Dim apiKey = CStr(reader.GetValue("MasterWyreApiKey", GetType(String)))
    '    Dim apiSecret = CStr(reader.GetValue("MasterWyreApiSecret", GetType(String)))
    '    Dim apiEnv = If(CInt(reader.GetValue("MasterWyreEnv", GetType(Integer))) = 0, WyreApi.Model.ApiEnvironment.Sandbox, WyreApi.Model.ApiEnvironment.Production)
    '    Return New WyreApi.ApiClient(apiKey, apiSecret, apiEnv)
    'End Function

    Public Shared Function GetMasterWyreApiClient(apiKey As WyreApiKeyInfo) As WyreApi.ApiClient
        Dim apiEnv = If(apiKey.Env = 0, WyreApi.Model.ApiEnvironment.Sandbox, WyreApi.Model.ApiEnvironment.Production)
        Return New WyreApi.ApiClient(apiKey.ApiKey, apiKey.ApiSecret, apiEnv)
    End Function

    Public Shared Function GetTokensExchangeService() As TokensExchangeServiceClient
        Return New TokensExchangeServiceClient()
    End Function

    Public Shared Function GetZilApiClient() As Zilliqa.ApiClient
        Dim reader = New System.Configuration.AppSettingsReader()
        Dim apiEvmEndpoint = reader.GetValue("ZilApiEndpoint", "")
        Return New Zilliqa.ApiClient(apiEvmEndpoint)
    End Function

    Public Shared Function GetZilGraphQLClient() As Zilliqa.GraphQLClient
        Dim reader = New System.Configuration.AppSettingsReader()
        Dim graphQLEvmEndpoint = reader.GetValue("ZilGraphQLEndpoint", "https://devex-apollo.zilliqa.com")
        Return New Zilliqa.GraphQLClient(graphQLEvmEndpoint)
    End Function

    Public Shared Function GetSignerApiClient() As SignerApi.SignerApiClient
        Dim reader = New System.Configuration.AppSettingsReader()
        Dim url = reader.GetValue("SignerServiceUrl", "https://66.216.18.211:7090")

        Dim client = New SignerApi.SignerApiClient(url, New Net.Http.HttpClient())
        Return client
    End Function
End Class
