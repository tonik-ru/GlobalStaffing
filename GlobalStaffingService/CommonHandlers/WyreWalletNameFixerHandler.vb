Option Strict On
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffingCrypto.BlockchainAccess.Model
Imports GlobalStaffingCrypto.BlockchainAccess.Wyre.Model

<WorkingPeriod(43200)>
<ObsoleteHandler>
Public Class WyreWalletNameFixerHandler
    Inherits CommonHandlerBase

    Private _wcws As WyreCustomerWalletService
    Private _allApps As List(Of CustomerCryptoWalletInfo)

    Public Sub New()
        _wcws = ServiceFactory.GetWyreCustomerWalletService()
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        Dim waks = ServiceFactory.GetWyreApiKeyService()
        Dim wyreVariants = waks.GetAllChainVariants() _
           .GroupBy(Function(x) $"{x.ApiKey}_{x.ApiSecret}")

        For Each wvG In wyreVariants
            Dim apiKey = wvG.First()
            Try
                Await ProcessApiKey(apiKey).ConfigureAwait(False)
            Catch ex As Exception
                Logger.Info("WyreWalletNameFixerHandler", $"ApiKey: {apiKey.ApiKey}{Environment.NewLine}{vbTab}{ex}")
            End Try
        Next
    End Function

    Private Async Function ProcessApiKey(apiKey As WyreApiKeyInfo) As Task
        Dim apiClient = GlobalStaffingCrypto.ApiClientFactory.GetMasterWyreApiClient(apiKey)
        Dim pageSize = 50
        Dim offset = 0

        Dim walletsToUpdate = New List(Of WyreApi.Model.WalletInfo)()

        While True
            Dim response = Await apiClient.ListWallets(pageSize, offset).ConfigureAwait(False)
            If response.Data.Count = 0 Then Exit While

            walletsToUpdate.AddRange(response.Data.Where(Function(x) x.Name.StartsWith("Customer 0 ")))

            offset += response.Data.Count
            If offset >= response.RecordsFiltered Then Exit While
        End While

        If walletsToUpdate.Count = 0 Then Return

        If _allApps Is Nothing Then
            _allApps = Await _wcws.GetAll().ConfigureAwait(False)
            _allApps = _allApps.Where(Function(x) x.WalletData IsNot Nothing AndAlso Not String.IsNullOrEmpty(x.Network)).ToList()
        End If

        Dim appsById = _allApps.GroupBy(Function(x) x.WalletData.Id.ToLower()) _
            .ToDictionary(Function(x) x.Key, Function(x) x.First())

        For Each w In walletsToUpdate
            Dim wCode = w.Name.Substring("Customer 0 ".Length)
            If String.IsNullOrEmpty(wCode) Then Continue For

            Dim ccwi As CustomerCryptoWalletInfo = Nothing
            If Not appsById.TryGetValue(w.Id.ToLower(), ccwi) Then Continue For

            If ccwi.CustomerId = 0 Then Continue For

            Dim updatedName = $"Customer {ccwi.CustomerId} {wCode}"
            Logger.Info("WyreWalletNameFixerHandler", $"Updating wallet name: {w.Id}, CustomerId: {ccwi.CustomerId}, {w.Name} -> {updatedName}")
            Await apiClient.UpdateWallet(w.Id, New WyreApi.Model.UpdateWalletRequest With {.Name = updatedName}).ConfigureAwait(False)
        Next
    End Function
End Class
