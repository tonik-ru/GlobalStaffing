Option Strict On

Namespace Biz
    Public Class ApiClientFactory
        Public Shared Function CreateSpritzApiClient(theme As Theme) As SpritzApiClient.ApiClient
            Return CreateSpritzApiClient(theme, Nothing)
        End Function

        Public Shared Function CreateSpritzApiClient(theme As Theme, apiKey As String) As SpritzApiClient.ApiClient
            Dim reader = New AppSettingsReader()
            Dim endpointUrl = CStr(reader.GetValue("SpritzEndpoint", GetType(String))) ' "https://api-staging.spritz.finance/graphql"
            Dim integrationKey = CStr(reader.GetValue("SpritzIntegrationKey", GetType(String))) ' "ik_MDM1NDA4ZDQtOWIwNy00MDViLTg4OGMtY2QxZDkwZjZhYzdk"

            Return New SpritzApiClient.ApiClient(endpointUrl, integrationKey, apiKey)
        End Function

        Public Shared Function CreateTokensExchangeServiceClient() As ExchangeService.TokensExchangeServiceClient
            Return New ExchangeService.TokensExchangeServiceClient()
        End Function
    End Class
End Namespace