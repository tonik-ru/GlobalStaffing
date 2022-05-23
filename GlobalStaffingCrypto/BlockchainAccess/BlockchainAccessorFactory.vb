Option Strict On
Imports GlobalStaffingCrypto.BlockchainAccess.Wyre
Imports GlobalStaffingCrypto.Services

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

        Public Shared Function GetWyreAccessor() As WyreAccessor
            Try
                Dim ws = ServiceFactory.GetService(Of IWyreWalletService)()
                Dim reader = New Configuration.AppSettingsReader()
                Dim apiKey = CStr(reader.GetValue("WyreReserveWalletApiKey", GetType(String)))
                Dim apiSecret = CStr(reader.GetValue("WyreReserveWalletApiSecret", GetType(String)))
                Dim apiEnv = DirectCast([Enum].Parse(GetType(WyreApi.Model.ApiEnvironment), CStr(reader.GetValue("WyreReserveWalletApiEnv", GetType(String)))), WyreApi.Model.ApiEnvironment)

                Return New WyreAccessor(ws, apiKey, apiSecret, apiEnv)
            Catch ex As Exception
                Return Nothing
            End Try
        End Function
    End Class
End Namespace