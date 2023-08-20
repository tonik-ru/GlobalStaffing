Option Strict On

Namespace Biz
    Public Class ApiClientFactory
        Public Shared Function CreateSpritzApiClient(theme As Theme) As SpritzApiClient.ApiClient
            Return CreateSpritzApiClient(theme, If(theme.spritzApiKey, "ak_ZWZkZTA3ZGItYjBjOS00YzY1LTlkZDEtMmMxZGNkN2Y5N2Zk"))
        End Function

        Public Shared Function CreateSpritzApiClient(theme As Theme, apiKey As String) As SpritzApiClient.ApiClient
            Return New SpritzApiClient.ApiClient("https://api-staging.spritz.finance/graphql", If(theme.spritzIntegrationKey, "ik_MDM1NDA4ZDQtOWIwNy00MDViLTg4OGMtY2QxZDkwZjZhYzdk"), apiKey)
        End Function
    End Class
End Namespace