Option Strict On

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
    End Class
End Namespace