Option Strict On
Imports System.Threading.Tasks
Imports GlobalStaffingCrypto.BlockchainAccess.Model
Imports GlobalStaffingCrypto.BlockchainAccess.Wyre.Model
Imports GlobalStaffingCrypto.Services
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.DbAccess
Imports Soss.Client
Imports GlobalStaffing.Biz.Model
Imports System.Threading

Namespace Biz.Services
    Public Class WyreApiKeyService
        Implements IWyreApiKeyService

        Private _themes As List(Of Theme)

        Public Sub New()
            _themes = SessionBasket.GetAllThemes()
        End Sub

        Public Function GetChainVariant(chainVariant As Integer) As WyreApiKeyInfo Implements IWyreApiKeyService.GetChainVariant
            'Dim customer = Await _custService.GetById(customerId).ConfigureAwait(False)
            Dim theme = _themes.First(Function(x) x.ID = chainVariant)
            Return CreateChainVariant(theme)
        End Function

        'Public Function GetChainVariant(customerId As Integer) As Integer Implements IWyreApiKeyService.GetChainVariant
        '    'Dim customer = Await _custService.GetById(customerId).ConfigureAwait(False)
        '    Dim custInfo As CustomerThemeInfo = Nothing
        '    If _customers.TryGetValue(customerId, custInfo) Then
        '        Return custInfo.ThemeId
        '    End If

        '    SyncLock Me
        '        If _customers.TryGetValue(customerId, custInfo) Then Return custInfo.ThemeId

        '        LoadAllCustomers()

        '        If _customers.TryGetValue(customerId, custInfo) Then Return custInfo.ThemeId
        '    End SyncLock
        '    Throw New ApplicationException($"Customer: {customerId} not found")
        'End Function

        Public Function GetAllChainVariants() As List(Of WyreApiKeyInfo) Implements IWyreApiKeyService.GetAllChainVariants
            Dim variants = _themes.Select(Function(x) CreateChainVariant(x)) _
                .ToList()
            Return variants
        End Function

        Private Function CreateChainVariant(theme As Theme) As WyreApiKeyInfo
            Return New WyreApiKeyInfo With
                {
                    .ChainVariant = theme.ID,
                    .ApiKey = theme.masterWyreApiKey,
                    .ApiSecret = theme.masterWyreApiSecret,
                    .Env = 1
                }
        End Function

        'Private Sub LoadAllCustomers()
        '    Dim customersList = _custService.GetAll()
        '    _customers = customersList.Select(Function(x) New CustomerThemeInfo With
        '        {
        '            .CustomerId = x.ID,
        '            .ThemeId = x.themeID
        '        }).ToDictionary(Function(x) x.CustomerId)
        'End Sub
    End Class
End Namespace