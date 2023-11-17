Option Strict On
Imports Nethereum.Hex.HexConvertors.Extensions
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports System.Threading
Imports GlobalStaffing.DbAccess
Imports System.Collections.Concurrent

<WorkingPeriod(60)>
Public Class ArchiveAppHandler
    Inherits HandlerBase

    Protected Shared ReadOnly checkAllDic As New ConcurrentDictionary(Of Integer, DateTime)
    Private checkAll As Boolean = True
    Dim profileId As Integer

    Private Shared ReadOnly lockedApps As New Dictionary(Of String, SemaphoreSlim)
    Private Shared ReadOnly lockLockerDic As New SemaphoreSlim(1, 1)

    Private Async Function LockNetwork(network As String) As Task(Of Boolean)
        Dim identifier = GenerateIdentifier(network)
        If Await lockLockerDic.WaitAsync(200) Then
            Try
                Dim lock As SemaphoreSlim
                If lockedApps.ContainsKey(identifier) Then
                    lock = lockedApps(identifier)
                Else
                    lock = New SemaphoreSlim(1, 1)
                    lockedApps(identifier) = lock
                End If
                Return Await lock.WaitAsync(100).ConfigureAwait(False)
            Finally
                lockLockerDic.Release()
            End Try
        End If
        Return Nothing
    End Function

    Private Async Function ReleaseNetwork(network As String) As Task
        Dim identifier = GenerateIdentifier(network)
        Await lockLockerDic.WaitAsync().ConfigureAwait(False)
        Try
            If lockedApps.ContainsKey(identifier) Then
                lockedApps(identifier).Release()
                lockedApps.Remove(identifier)
            End If
        Finally
            lockLockerDic.Release()
        End Try
    End Function

    Private Function GenerateIdentifier(network As String) As String
        Return $"{CustomerID}_{network.ToLower}"
    End Function

    Protected Overrides Async Function RunAsync() As Task
        SubTask.Enter("RunAsync")
        Try
            If Not GasPriceHandler.GasPriceReady OrElse Customer.ActiveStatus <> Customer.eActiveStatus.Active Then Return

            checkAllDic.AddOrUpdate(CustomerID, Function(key) Now, Function(key, oldDate)
                                                                       checkAll = oldDate.AddDays(1) < Now
                                                                       Return If(checkAll, Now, oldDate)
                                                                   End Function)

            Dim groupedAppsByNetwork = GetGroupedNetworks()
            Dim tasks = New List(Of Task)
            For Each coinsGroup In groupedAppsByNetwork
                tasks.Add(ProcessNetworkGroup(coinsGroup))
            Next
            Await Task.WhenAll(tasks.ToArray)

        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Function GetGroupedNetworks() As IEnumerable(Of IGrouping(Of String, AppAsCoin))
        Dim grpList = Wallets.Select(Function(x) x.appGroupID).ToList
        Dim groupedAppsWithArchives = Apps.Where(Function(x) x.Archives.Count > 0 _
                AndAlso BasicAppCheck(x) _
                AndAlso grpList.Contains(x.groupID)) _
                .Select(Function(x) New AppAsCoin(x, Me)).GroupBy(Function(x) x.App.Network, StringComparer.OrdinalIgnoreCase)

        Return groupedAppsWithArchives
    End Function

    Private Async Function ProcessNetworkGroup(appsGroup As IGrouping(Of String, AppAsCoin)) As Task
        Dim intermediaryDto = New IntermediaryBlockchainDTO()
        If Not Await LockNetwork(appsGroup.Key) Then Return
        Try
            intermediaryDto.ArchAppDataDic = Await GetAppsDataDic(appsGroup.Key)

            Dim aStartBlock As ULong
            Dim containedNonBBCoin As CryptoCoin = Nothing
            Dim addresses As New HashSet(Of String)
            For Each appCoin In appsGroup
                If containedNonBBCoin Is Nothing AndAlso Not IsBBApp(appCoin.App) Then containedNonBBCoin = appCoin.Coin
                addresses.Add(appCoin.App.bankID) ' i'd remove this address but maybe there are some point
                addresses.UnionWith(appCoin.App.Archives.Where(Function(x) String.IsNullOrWhiteSpace(x.bbWallet)).Select(Function(y) y.bankID))
            Next

            Dim activeNetworkWallets = New List(Of String)
            Dim nativeCoin As CryptoCoin = Nothing
            Dim notSkipNetwork = False
            If containedNonBBCoin IsNot Nothing Then
                nativeCoin = Await CryptoCoinService.Instance.GetNativeCoinAsync(containedNonBBCoin)
                intermediaryDto.NativeCoin = nativeCoin
                Dim aLastBlock As ULong = Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(nativeCoin).ConfigureAwait(False)
                intermediaryDto.BlockNum = aLastBlock

                Dim wfb As WalletFullBlockInfo = Nothing
                If LastWalletBlocks.TryGetValue(appsGroup.Key, wfb) Then
                    aStartBlock = wfb.ArchiveLastBlock
                End If
                If aStartBlock <= 0 Then
                    aStartBlock = 1
                End If
                Try
                    activeNetworkWallets = Await GlobalStaffingCrypto.Crypto.GetActiveWalletsAsync(nativeCoin, addresses.ToList, aStartBlock, aLastBlock).ConfigureAwait(False)
                Catch ex As Exception
                    notSkipNetwork = True
                End Try
            End If
            Dim sortedApps = appsGroup.OrderBy(Function(x) x.Coin.IsNative) 'make sure Native will be last one processed
            For Each toApp In sortedApps
                Await ProcessArchivedInApp(toApp, activeNetworkWallets, intermediaryDto, notSkipNetwork)
            Next

            If Not intermediaryDto.HasUnfinished AndAlso aStartBlock < intermediaryDto.PrevMaxBlockNum Then
                Dim pl = ParametersList.Create("id", CustomerID) _
                    .Add("blockchain", appsGroup.Key) _
                    .Add("archiveLastBlock", CLng(intermediaryDto.PrevMaxBlockNum))
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateCustomerLastBlock", pl.ToArray()).ConfigureAwait(False)
            End If
        Catch ex As Exception
            If Not isDisposed Then
                Logger.Log("ArchiveAppHandler.RunAsync appID = " & intermediaryDto.ThrownArchAppId, ex)
            End If
        Finally
            ReleaseNetwork(appsGroup.Key).GetAwaiter().GetResult()
        End Try
    End Function

    Private Async Function ProcessArchivedInApp(toApp As AppAsCoin, activeNetworkWallets As IEnumerable(Of String), intermediaryDto As IntermediaryBlockchainDTO, notSkipNetwork As Boolean) As Task
        For Each archApp In toApp.App.Archives.Where(Function(x) BasicAppCheck(x))
            If Not notSkipNetwork AndAlso SkipArchApp(archApp, activeNetworkWallets) Then Continue For
            Try
                If Await ProcessArchApp(archApp, toApp.App, intermediaryDto) Then
                    GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, toApp.App.bankID, toApp.App.bankName)
                End If
            Catch ex As Exception
                intermediaryDto.ThrownArchAppId = archApp.ID
                Throw
            End Try
        Next
    End Function

    Private Async Function ProcessArchApp(archApp As CustomerApp, toApp As CustomerApp, intermediaryDto As IntermediaryBlockchainDTO) As Task(Of Boolean)
        Dim archiveLastTransferDate = Date.MinValue
        Dim archAppData As ArchAppData = Nothing
        Dim appHasUnfinished = False
        If intermediaryDto.ArchAppDataDic.TryGetValue(archApp.ID, archAppData) Then
            appHasUnfinished = archAppData.UnfinishedCount > 0
            If appHasUnfinished Then intermediaryDto.HasUnfinished = True
            archiveLastTransferDate = archAppData.MaxCreateData
            intermediaryDto.PrevMaxBlockNum = archAppData.MaxBlockNum
        End If

        If appHasUnfinished Then Return False
        Dim processed = False

        Dim coin = ParseCoinFromApp(archApp)
        Dim balance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(archApp.bankID, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
        If balance > 0 Then
            Dim fiatBalance = Await CoinRates.GetAmountFromCoinAsync(coin.CoinCode, FiatCode, balance).ConfigureAwait(False)

            If IsBBApp(archApp) Then
                processed = Await ProcessBBNetwork(archApp, toApp, coin, fiatBalance, intermediaryDto)
            Else
                Dim feeFiat = GasMgr.NetworkFeeV2(archApp.bankName, archApp.Network, eTransferSpeed.Fast)
                If coin.IsNative Then
                    processed = Await ProcessNativeCoin(archApp, toApp, coin, fiatBalance, feeFiat, intermediaryDto)
                Else
                    processed = Await ProcessNonNativeCoin(archApp, toApp, coin, fiatBalance, feeFiat, intermediaryDto)
                End If
            End If
        End If

        If Not processed AndAlso Not coin.IsNative AndAlso Not IsBBApp(archApp) Then
            Await TryReturnReplenishChange(archApp, intermediaryDto)
        End If

        Dim pl = ParametersList.Create("id", archApp.ID) _
                        .Add("customerID", toApp.customerID) _
                        .Add("groupID", toApp.groupID) _
                        .Add("archiveScanDate", Now)
        If archiveLastTransferDate > archApp.archiveLastTransferDate Then pl.Add("archiveLastTransferDate", archiveLastTransferDate)
        Await DB.ExecuteDTAsync(CN, "spSaveCustomerApp", pl.ToArray).ConfigureAwait(False)
        Return processed
    End Function

    Private Async Function ProcessBBNetwork(archApp As CustomerApp, toApp As CustomerApp, coin As CryptoCoin, fiatBalance As Decimal, intermediaryDto As IntermediaryBlockchainDTO) As Task(Of Boolean)
        If IsBBApp(toApp) Then ' there always the same coin here
            If archApp.bbWallet.ToLower <> toApp.bbWallet.ToLower Then
                Await WriteTransactionToDB(archApp, toApp, coin, fiatBalance, intermediaryDto)
            End If
            Return True
        End If

        Dim feeFiat = GasMgr.NetworkFeeV2(archApp.bankName, archApp.Network, eTransferSpeed.Fast)
        If fiatBalance / 3 < feeFiat Then Return Nothing

        Await WriteTransactionToDB(archApp, toApp, coin, fiatBalance, intermediaryDto)
        Return True
    End Function

    Private Async Function WriteTransactionToDB(archApp As CustomerApp, toApp As CustomerApp, fromCoin As CryptoCoin, fiatBalance As Decimal, intermediaryDto As IntermediaryBlockchainDTO) As Task
        intermediaryDto.HasUnfinished = True
        If GlobalStaffingCrypto.Crypto.GetWalletAddress(toApp.SecretKey, fromCoin).HexToByteArray().ToHex(False) <> toApp.bankID.HexToByteArray().ToHex(False) Then
            Throw New AddressChangeAttackException($"AppID={toApp.ID}")
        End If

        If GlobalStaffingCrypto.Crypto.GetWalletAddress(archApp.SecretKey, fromCoin).HexToByteArray().ToHex(False) <> archApp.bankID.HexToByteArray().ToHex(False) Then
            Throw New AddressChangeAttackException($"AppID={archApp.ID}")
        End If

        If profileId <= 0 Then
            Dim Profile As DataRow = (Await SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)).Tables(0).Select("incomingTransfer=1", "id")(0)
            profileId = CInt(Profile("id"))
        End If

        Dim pl = ParametersList.Create("customerID", CustomerID) _
                    .Add("archAppID", archApp.ID) _
                    .Add("blockNum", CLng(intermediaryDto.BlockNum)) _
                    .Add("fromWallet", archApp.bankID) _
                    .Add("toWallet", toApp.bankID) _
                    .Add("coinCode", fromCoin.CoinCode) _
                    .Add("network", archApp.Network) _
                    .Add("destinationProfileID", profileId)
        If Not String.IsNullOrEmpty(archApp.bbWallet) Then
            pl.Add("fromWalletBB", archApp.bbWallet)
        End If
        If Not String.IsNullOrEmpty(toApp.bbWallet) Then
            pl.Add("toWalletBB", toApp.bbWallet)
        End If
        Logger.Log("ArchiveAppHandler.WriteTransactionToDB", New Exception($"Archived app needs transfer: cID:{CustomerID}, archAppID:{archApp.ID}, fromWallet:{archApp.bankID}"))

        'Await DB.ExecuteDTAsync(CN, "spCreateArchiveTransaction", pl.ToArray).ConfigureAwait(False)
    End Function

    Private Async Function TryReturnReplenishChange(archApp As CustomerApp, intermediaryDto As IntermediaryBlockchainDTO) As Task
        Try
            Dim nativeCoin = intermediaryDto.NativeCoin
            Dim nativeBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(archApp.bankID, nativeCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, nativeCoin.Decimals))
            If nativeBalance = 0 Then Return

            Dim feeFiat = GasMgr.NetworkFeeV2(nativeCoin.CoinCode, nativeCoin.Network, eTransferSpeed.Fast)
            Dim fee = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(nativeCoin.CoinCode, FiatCode, feeFiat).ConfigureAwait(False)
            Dim amount = nativeBalance - fee

            Dim repl = ReplenishmentHandler.GetReplenishmentForNetwork(Me.Customer.themeURL, nativeCoin.Network, eReplenishmentType.Regular)
            Await PendingTransactionHandler.SendAsync(CN, Nothing, 0, 0, 0, archApp.bankID, archApp.SecretKey, archApp.SignerKey, archApp.secretKeyID, archApp.signerKeyID, repl.FromAddress, nativeCoin, amount * CDec(Math.Pow(10, nativeCoin.Decimals)), "fast", Nothing, True, True, TransactionGroupTemplate(archApp, nativeCoin)).ConfigureAwait(False)
        Catch ex As Exception
        End Try
    End Function

    Private Async Function ProcessNativeCoin(archApp As CustomerApp, toApp As CustomerApp, coin As CryptoCoin, fiatBalance As Decimal, feeFiat As Decimal, intermediaryDto As IntermediaryBlockchainDTO) As Task(Of Boolean)
        ' when it's a native coin we must take into account the commission amount
        Dim fiatAmount = fiatBalance - feeFiat * 2
        If fiatAmount / 3 < feeFiat Then Return Nothing

        Await WriteTransactionToDB(archApp, toApp, coin, fiatBalance, intermediaryDto)
        Return True
    End Function

    Private Async Function ProcessNonNativeCoin(archApp As CustomerApp, toApp As CustomerApp, coin As CryptoCoin, fiatBalance As Decimal, feeFiat As Decimal, intermediaryDto As IntermediaryBlockchainDTO) As Task(Of Boolean)
        If fiatBalance / 3 < feeFiat Then Return Nothing

        Await WriteTransactionToDB(archApp, toApp, coin, fiatBalance, intermediaryDto)
        Return True
    End Function

    Private Async Function GetAppsDataDic(network As String) As Task(Of Dictionary(Of Integer, ArchAppData))
        Dim archAppDataDic = New Dictionary(Of Integer, ArchAppData)

        Dim pl = ParametersList.Create("customerID", CustomerID) _
                    .Add("network", network)
        Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetArchiveAppsData", pl.ToArray).ConfigureAwait(False)

        For Each r In dt.Select
            Dim archData = New ArchAppData(r)
            archAppDataDic(archData.Id) = archData
        Next
        Return archAppDataDic
    End Function

    Private Shared Function TransactionGroupTemplate(archApp As CustomerApp, coin As CryptoCoin) As String
        Return "archive" & archApp.ID & coin.CoinCode
    End Function

    Private Function BasicAppCheck(app As CustomerApp) As Boolean
        Return Not String.IsNullOrEmpty(app.secretKeyID) AndAlso app.Provider = eNetworkProvider.Blockchain AndAlso Not String.IsNullOrEmpty(app.bankID)
    End Function

    Private Function SkipArchApp(archApp As CustomerApp, activeNetworkWallets As IEnumerable(Of String)) As Boolean
        Return Not checkAll _
            AndAlso String.IsNullOrWhiteSpace(archApp.bbWallet) _
            AndAlso activeNetworkWallets.FirstOrDefault(Function(x) String.Compare(archApp.bankID, x, True) = 0) Is Nothing
    End Function

    Private Function IsBBApp(app As CustomerApp) As Boolean
        Return Not String.IsNullOrWhiteSpace(app.bbWallet)
    End Function

    Private Function ParseCoinFromApp(app As CustomerApp) As CryptoCoin
        Return Coins.FindCoin(app.bankName, app.Network)
    End Function

    Private Class AppAsCoin
        Public ReadOnly Property Coin As CryptoCoin
        Public ReadOnly Property App As CustomerApp
        Public Sub New(app As CustomerApp, aah As ArchiveAppHandler)
            Me.App = app
            Coin = aah.ParseCoinFromApp(app)
        End Sub
    End Class

    Private Class ArchAppData
        Property Id As Integer
        Property MaxBlockNum As ULong
        Property UnfinishedCount As Integer
        Property MaxCreateData As Date

        Public Sub New(r As DataRow)
            Id = GlobalStaffing.Common.ConvertInteger(r("id"))
            MaxBlockNum = GlobalStaffing.Common.ConvertULong(r("maxBlockNum"))
            UnfinishedCount = GlobalStaffing.Common.ConvertInteger(r("unfinishedCount"))
            MaxCreateData = GlobalStaffing.Common.ConvertDate(r("maxCreateDate"))
        End Sub
    End Class

    Private Class IntermediaryBlockchainDTO
        Private ReadOnly _maxLocker As New Object
        Private _maxBlockNum As ULong
        Property PrevMaxBlockNum As ULong
            Get
                Return _maxBlockNum
            End Get
            Set(value As ULong)
                SyncLock _maxLocker
                    If value > _maxBlockNum Then _maxBlockNum = value
                End SyncLock
            End Set
        End Property
        Property BlockNum As ULong
        Property HasUnfinished As Boolean
        Property NativeCoin As CryptoCoin
        Property ThrownArchAppId As Integer
        Property ArchAppDataDic As Dictionary(Of Integer, ArchAppData)
    End Class
End Class
