Option Strict On
Imports BitcoreClient

Public Class ApiClientFactory
    Private Shared btcBitcoreUrl As String
    Shared Sub New()
        Dim reader = New System.Configuration.AppSettingsReader
        btcBitcoreUrl = DirectCast(reader.GetValue("InsightBtcUrl", GetType(String)), String)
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
End Class
