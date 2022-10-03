Option Strict On

Imports GlobalStaffingCrypto.BlockchainAccess.Wyre.Model

Namespace Services
    Public Interface IWyreApiKeyService
        Function GetChainVariant(chainVariant As Integer) As WyreApiKeyInfo
        Function GetAllChainVariants() As List(Of WyreApiKeyInfo)
    End Interface
End Namespace