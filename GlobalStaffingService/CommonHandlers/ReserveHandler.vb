Option Strict On

Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto
Imports GlobalStaffingService.Dto
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.Biz.Services.Accounting
Imports GlobalStaffing.Biz.Services
Imports System.Security.Cryptography

<WorkingPeriod(15)>
Public Class ReserveHandler
    Inherits CommonHandlerBase

    Public Shared ReservePools As List(Of GlobalStaffing.ReservePool)

    Private Const consolidationIntervalSeconds = 120
    Private Shared ReadOnly requestMaturitySeconds As Dictionary(Of String, Integer) = New Dictionary(Of String, Integer) From {{"TRX", 3 * 60}, {"ALL", 15 * 60}}


    Private Shared lastRunDate As DateTime
    Private Shared previousTransferRequests As List(Of WalletTransferRequest) = New List(Of WalletTransferRequest)()
    Private Shared _jsCache As NamedCache = ServiceFactory.GetJsonCache()

    Private pendingFromWallets As List(Of String) = New List(Of String)()
    Private pendingToWallets As List(Of Integer) = New List(Of Integer)()
    Private cache As NamedCache = CacheFactory.GetCache(SessionBasket.CacheName)
    Private etherTokenService As EtherTokenService = ServiceFactory.GetEtherTokenService()
    Private walletBlocks As List(Of WalletBlockInfo)
    Private allNewTxs As List(Of TransferEvent) = New List(Of TransferEvent)()
    Private pendingRefreshWalletsByNetwork As New Dictionary(Of String, List(Of CustomerReserveWalletPendingRefresh))
    Private finishedReserveConversionTasks As New List(Of ReserveConversionAmount)()
    Private instanceId As String = Guid.NewGuid().ToString()
    Private allImmediateTasks As List(Of ReserveConversionAmount)
    Private allAppBalances As New Dictionary(Of Integer, List(Of ExchangeService.BalanceInfo))()
    Private cts As ConsolidationTransactionService = ServiceFactory.GetConsolidationTransactionService()
    Private pendingConsolidations As List(Of ConsolidationTransaction) = New List(Of ConsolidationTransaction)()
    Private masterWallet As ReserveWallet
    Private needRefreshAllWallets As Boolean

    Protected Overrides Async Function RunAsync() As Task

        'Try
        '    ReservePools = Await GlobalStaffing.ReservePoolMgr.LoadAsync.ConfigureAwait(False)

        '    For Each P In ReservePools
        '        Dim Pool As GlobalStaffing.ReservePool = Await GlobalStaffing.ReservePoolMgr.ReservePoolAsync(P.ID, "", "").ConfigureAwait(False)

        '        For Each W In Pool.Wallets
        '            Dim coin = CoinList.FindCoin(W.coinCode, W.network)
        '            Dim newBalance As Decimal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(W.address, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
        '            'Dim newPending As Decimal
        '            If newBalance <> W.WalletBalance Then
        '                'Using CN
        '                '    Dim DT As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetReservePool", New SqlParameter() {New SqlParameter("@walletID", W.ID)}).ConfigureAwait(False)
        '                '    Dim Wallet As New GlobalStaffing.ReserveWallet(DT.Rows(0))
        '                '    newPending = DT.Rows(0).Item("pendingBalance")
        '                'End Using

        '                Await GlobalStaffing.ReservePoolMgr.SetWalletBalanceV2(W, newBalance).ConfigureAwait(False)
        '            End If

        '            Dim pList As New List(Of SqlParameter)
        '            pList.Add(New SqlParameter("@id", W.ID))
        '            pList.Add(New SqlParameter("@balance", W.WalletBalance))
        '            pList.Add(New SqlParameter("@balanceLastcheck", Now))

        '            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerReserveWallet", pList.ToArray).ConfigureAwait(False)
        '        Next

        '        If P.ReserveUSDC - P.AvailableReserve("USDC") > 1000 Then
        '            Dim PP = ReservePools.FirstOrDefault(Function(X) X.ID = Pool.ID)
        '            Dim W As ReserveWallet = PP.Wallets.Where(Function(x) x.coinCode = "USDC").OrderByDescending(Function(x) x.WalletBalance).First
        '            Await ReplenishReserve(P.ReserveUSDC - P.AvailableReserve("USDC"), W.ReplenishProfileID, W.address, "USDC").ConfigureAwait(False)
        '        End If
        '        If P.ReserveUSDT - P.AvailableReserve("USDT") > 1000 Then
        '            Dim PP = ReservePools.FirstOrDefault(Function(X) X.ID = Pool.ID)
        '            Dim W As ReserveWallet = PP.Wallets.Where(Function(x) x.coinCode = "USDT").OrderByDescending(Function(x) x.WalletBalance).First
        '            Await ReplenishReserve(P.ReserveUSDT - P.AvailableReserve("USDT"), W.ReplenishProfileID, W.address, "USDT").ConfigureAwait(False)
        '        End If

        '        Dim dollars As Decimal = CoinRates.GetAmountFromCoinAsync("ETH", "USD", Pool.AvailableReserve("ETH")).GetAwaiter.GetResult
        '        If P.ReserveETH - dollars > 1000 Then
        '            Dim PP = ReservePools.FirstOrDefault(Function(X) X.ID = Pool.ID)
        '            Dim W As ReserveWallet = PP.Wallets.Where(Function(x) x.coinCode = "ETH").OrderByDescending(Function(x) x.WalletBalance).First
        '            Await ReplenishReserve(P.ReserveETH - dollars, W.ReplenishProfileID, W.address, "ETH").ConfigureAwait(False)
        '        End If

        '        dollars = CoinRates.GetAmountFromCoinAsync("BTC", "USD", Pool.AvailableReserve("BTC")).GetAwaiter.GetResult
        '        If P.ReserveBTC - dollars > 1000 Then
        '            Dim PP = ReservePools.FirstOrDefault(Function(X) X.ID = Pool.ID)
        '            Dim W As ReserveWallet = PP.Wallets.Where(Function(x) x.coinCode = "BTC").OrderByDescending(Function(x) x.WalletBalance).First
        '            Await ReplenishReserve(P.ReserveBTC - dollars, W.ReplenishProfileID, W.address, "BTC").ConfigureAwait(False)
        '        End If
        '    Next
        'Catch ex As Exception
        '    Logger.Log("ReserveHandler.RunAsync", ex)
        'End Try
        'Return
        Await ProcessConsolidation().ConfigureAwait(False)
    End Function

    Private Async Function ProcessConsolidation() As Task
        Dim forcedTasksStarted = Await ProcessForcedConsolidations().ConfigureAwait(False)
        If lastRunDate.AddSeconds(consolidationIntervalSeconds) > DateTime.Now OrElse forcedTasksStarted Then
            Return
        End If

        Try
            Await ProcessConsolidationImpV2().ConfigureAwait(False)
        Catch ex As Exception
            Logger.Log("ReserveHandler.RunAsync", ex)
        End Try
        lastRunDate = DateTime.Now
    End Function

    'Private Async Function StartForcedTasks() As Task(Of Boolean)
    '    Dim forcedTasks = ReservePoolMgr.GetReserveConversionTasks()
    '    If forcedTasks.Count = 0 Then Return False

    '    For Each t In forcedTasks
    '        Try
    '            Await ProcessConsolidationImp(t.PoolId, True, t)
    '            ReservePoolMgr.RemoveReserveConversionTask(t)
    '        Catch ex As Exception
    '            Logger.Log("ReserveHandler.StartForcedTasks", ex)
    '        End Try
    '    Next
    '    Return True
    'End Function

    Private Async Function GetConsolidationsTransferRequests(p As ReservePool, r As ReserveRule) As Task(Of List(Of WalletTransferRequest))
        Dim transferReq = New List(Of WalletTransferRequest)()

        Dim gasFeePercent = Await GetGasFeePercent(r.Network).ConfigureAwait(False)

        Dim consolidationWallet = ReservePoolMgr.GetPoolConsolidationWallet(p, r.CoinCode, r.Network)

        If consolidationWallet Is Nothing Then Return transferReq
        Dim poolWallets = GetPoolWallets(p, r)
        Dim poolBalanceCoin = poolWallets.Sum(Function(x) x.Balance) '- bbMintedAmountRest

        Dim ruleWallets = poolWallets _
            .Where(Function(x) x.ID <> consolidationWallet.ID) _
            .OrderByDescending(Function(x) x.Balance) _
            .ToList()

        Dim collectedAmount = 0D

        Dim bbRest = (Await ReservePoolMgr.GetBBMintedAmountRest(r.CoinCode, p.ID).ConfigureAwait(False)).BalanceRest

        For Each w In ruleWallets
            For Each rcr In r.ConsolidationRules
                If pendingFromWallets.Contains(w.address) Then Continue For
                If Not ConsolidationRuleMeetsConditions(p, r, consolidationWallet, w, rcr, gasFeePercent, collectedAmount, bbRest, poolBalanceCoin) Then Continue For

                collectedAmount += w.Balance

                transferReq.Add(New WalletTransferRequest With
                {
                    .Network = r.Network,
                    .PoolId = p.ID,
                    .ReserveRuleId = r.Id,
                    .ConsolidationRuleId = rcr.Id,
                    .AmountCoin = w.Balance,
                    .FromWallet = w,
                    .ToWallet = consolidationWallet,
                    .SendFullAmount = True,
                    .TransferReason = eTransferReason.ReserveConsolidation
                })
                pendingFromWallets.Add(w.address)
            Next
        Next
        Return transferReq
    End Function

    'now we process by Rule, instead of procesing all rules together.
    'if some network is not available, we will ignore such rule
    Private Async Function ProcessConsolidationImpV2() As Task
        Dim pools = Await ReservePoolMgr.LoadAsync().ConfigureAwait(False)
        ReservePools = pools

        Dim transferReq = New List(Of WalletTransferRequest)()
        pendingConsolidations = Await cts.GetPendingConsolidationTransactions().ConfigureAwait(False)

        'exclude wallets that are still consolidating
        pendingFromWallets = pendingConsolidations _
            .Select(Function(x) x.FromWallet) _
            .ToList()
        pendingToWallets = pendingConsolidations _
            .Where(Function(x) x.ToWalletId.HasValue) _
            .Select(Function(x) x.ToWalletId.Value) _
            .ToList()

        Dim networksToProcess = New List(Of String)()
        walletBlocks = Await GetWalletsBlocks().ConfigureAwait(False)
        Init()
        needRefreshAllWallets = NeedFullRefresh()

        For Each tmpP In pools
            Dim rulesToProcess = New List(Of ReserveRule)()

            allNewTxs = New List(Of TransferEvent)()
            Dim activeRules = tmpP.ReserveRules.Where(Function(x) x.TargetBalanceCoin <> -1).ToList()
            Dim allNetworks = activeRules.Select(Function(x) x.Network).Distinct().ToList()

            For Each network In allNetworks
                Try
                    'remove this for now. need to check this logic
                    'Await LoadAllNewIncomingTransactions(tmpP, network).ConfigureAwait(False)
                    networksToProcess.Add(network)
                Catch ex As Exception
                    Logger.Log($"ProcessConsolidationImpV2 Failed to load new transactions for {network}", ex)
                End Try
            Next

            Dim ids = allNewTxs.Select(Function(x) x.TxID).ToList()
            Dim knownTxs = Await GetKnownTxs(ids).ConfigureAwait(False)
            allNewTxs.RemoveAll(Function(x) knownTxs.Any(Function(y) String.Compare(x.TxID, y.TxId, True) = 0))

            For Each r In activeRules.Where(Function(x) networksToProcess.Contains(x.Network) AndAlso x.Source = eReserveRuleSource.Blockchain)
                Try
                    Dim coin = CoinList.FindCoin(r.CoinCode, r.Network)

                    Await RefreshBalancesForCoin(tmpP, coin).ConfigureAwait(False)

                    rulesToProcess.Add(r)
                Catch ex As Exception
                    Logger.Log($"ProcessConsolidationImpV2, Coin: {r.CoinCode}@{r.Network}", ex)
                End Try
            Next

            If Not activeRules.Any() Then
                Continue For
            End If

            Logger.Info("ReserveHandler.ProcessConsolidationImpV2", "All balances refreshed. Proceeding to consolidation", instanceId)

            'load pool once more. this will give us actual PendingBalance
            'if we don't load, we will get real balance in WalletBalance, and Old PendingBalance
            Dim p = Await ReservePoolMgr.LoadReservePoolByIdAsync(tmpP.ID).ConfigureAwait(False)
            Logger.Info("ReserveHandler.ProcessConsolidationImpV2", "Reserve pool loaded", instanceId)

            masterWallet = ReservePoolMgr.GetDefaultReserveWallet(p)

            For Each r In rulesToProcess
                Dim convReq = Await ProcessConsolidationForRule(p, r).ConfigureAwait(False)
                transferReq.AddRange(convReq)
            Next

            For Each r In activeRules.Where(Function(x) x.Source = eReserveRuleSource.CustomerApp)
                Dim convReq = Await ProcessConsolidationForCustomerAppRule(p, r).ConfigureAwait(False)
                transferReq.AddRange(convReq)
            Next

            Logger.Info("ReserveHandler.ProcessConsolidationImpV2", "All consolidation rules processed", instanceId)
        Next

        transferReq = FilterNotMaturedTransferRequests(transferReq)
        For Each tr In transferReq
            Await ProcessTransferRequest(tr).ConfigureAwait(False)
        Next

        If needRefreshAllWallets Then
            SetFullRefreshDone()
        End If
    End Function

    Private Async Function ProcessConsolidationForRule(p As ReservePool, r As ReserveRule) As Task(Of List(Of WalletTransferRequest))
        If r.Source = eReserveRuleSource.CustomerApp Then Return Await ProcessConsolidationForCustomerAppRule(p, r).ConfigureAwait(False)

        Dim transferReq = New List(Of WalletTransferRequest)()

        'token may be nothing for CustomerApp source
        'and we can't have immediate tasks for such rules
        Dim token = Await etherTokenService.ResolveEtherTokenAsync(r.CoinCode, r.Network).ConfigureAwait(False)
        Dim immediateTasks = allImmediateTasks.Where(Function(x) token IsNot Nothing AndAlso x.TokenId = token.Id AndAlso x.IsFinished AndAlso x.UsedMasterWallet).ToList()

        Dim convReq = Await GetTransferRequestsToMasterWallet(p, r, immediateTasks).ConfigureAwait(False)
        transferReq.AddRange(convReq)

        convReq = Await GetConsolidationsTransferRequests(p, r).ConfigureAwait(False)
        transferReq.AddRange(convReq)

        convReq = Await GetTransferRequestsFromMasterWallet(p, r, immediateTasks).ConfigureAwait(False)
        transferReq.AddRange(convReq)

        Return transferReq
    End Function

    Private Async Function ProcessConsolidationForCustomerAppRule(p As ReservePool, r As ReserveRule) As Task(Of List(Of WalletTransferRequest))
        Dim transferReq = New List(Of WalletTransferRequest)()

        If r.Source <> eReserveRuleSource.CustomerApp Then Return transferReq

        Dim rules = r.ConsolidationRules.Where(Function(x) x.ConditionType = eConsolidationConditionType.Replenishment).ToList()
        If Not rules.Any() Then Return transferReq

        Dim masterCustomerId = ReservePoolMgr.GetConsolidationCustomerId(p.ID)
        Dim dsProfiles = Await SessionBasket.ProfilesForCustomerAsync(p.MasterCustomerId).ConfigureAwait(False)
        Dim profile = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).FirstOrDefault(Function(x) x.ID = r.DestinationProfileId.Value)
        If profile Is Nothing Then Return transferReq

        If pendingConsolidations.Any(Function(x) x.DestinationProfileId.HasValue AndAlso x.DestinationProfileId.Value = profile.ID) Then Return transferReq

        Dim allApps = SessionBasket.Apps(masterCustomerId).Select.Select(Function(x) New CustomerApp(x, SessionBasket.GetProxy(CInt(x("customerId")), GlobalStaffing.Common.ConvertInteger(x("proxyID")), False))).ToList()
        Dim app = allApps.FirstOrDefault(Function(x) x.ID = profile.exchangeProviderAppID)
        If app Is Nothing Then Return transferReq

        Dim appBalance = Await GetAppBalance(app, r).ConfigureAwait(False)
        If appBalance Is Nothing Then
            'this should happen if we can't resolve deposit address for Coin@Network
            Logger.Info("ReserveHandler.ProcessConsolidationForCustomerAppRule", $"ExchangeBalance not found for AppId: {app.ID} {r.CoinCode}@{r.Network}", instanceId)
            Return transferReq
        End If

        Dim totalAmountRequired = r.TargetBalanceCoin
        Dim freeAmount = appBalance.Balance
        Dim amountToConvert = Math.Round(totalAmountRequired - freeAmount, 2)
        If amountToConvert <= 0 Then Return transferReq

        Dim balancePercent = freeAmount / r.TargetBalanceCoin * 100
        Dim gasFeePercent = Await GetGasFeePercent(r.Network).ConfigureAwait(False)

        For Each rcr In rules
            If (balancePercent <= rcr.BalancePercent AndAlso amountToConvert > rcr.MinAmountCoin AndAlso gasFeePercent <= rcr.GasPricePercent) Then
                Dim dstWallet = New ReserveWallet With {.address = appBalance.DepositAddress, .coinCode = r.CoinCode}
                transferReq.Add(New WalletTransferRequest With
                {
                    .AmountCoin = amountToConvert,
                    .FromWallet = masterWallet,
                    .Network = r.Network,
                    .PoolId = p.ID,
                    .ReserveRuleId = r.Id,
                    .ConsolidationRuleId = rcr.Id,
                    .DestinationProfileId = profile.ID,
                    .TransferReason = eTransferReason.ReserveTransferFromMaster,
                    .ToWallet = dstWallet
                })

                Exit For
            End If
        Next
        Return transferReq
    End Function

    Private Async Function GetAppBalance(app As CustomerApp, r As ReserveRule) As Task(Of CoinBalanceInfo)
        Dim appBalances As List(Of ExchangeService.BalanceInfo) = Nothing
        If Not allAppBalances.TryGetValue(app.ID, appBalances) Then
            Dim balancesRes = Await GlobalStaffingCrypto.Crypto.GetAllExchangeBalancesAsync(app.exchangeID, app.apiKey, app.SecretKey, app.Tag, app.proxy).ConfigureAwait(False)
            allAppBalances(app.ID) = balancesRes.Balances.ToList()
        End If

        allAppBalances.TryGetValue(app.ID, appBalances)
        Dim bi = appBalances.FirstOrDefault(Function(x) x.Asset = r.CoinCode)
        If bi Is Nothing Then Return Nothing

        Dim da = bi.NetworkDepositAddresses.FirstOrDefault(Function(x) x.Network = r.Network)
        If da Is Nothing Then Return Nothing
        Return New CoinBalanceInfo With {.AppId = app.ID, .CoinCode = bi.Asset, .Balance = bi.Balance, .DepositAddress = da.DepositAddress}
    End Function

    Private Async Function GetTransferRequestsFromMasterWallet(p As ReservePool, r As ReserveRule, immediateTasks As List(Of ReserveConversionAmount)) As Task(Of List(Of WalletTransferRequest))
        Dim transferReq = New List(Of WalletTransferRequest)()
        Dim consolidationWallet = ReservePoolMgr.GetPoolConsolidationWallet(p, r.CoinCode, r.Network)
        If consolidationWallet Is Nothing OrElse
            pendingToWallets.Contains(consolidationWallet.ID) Then Return transferReq

        If masterWallet Is Nothing OrElse masterWallet.ID = consolidationWallet.ID Then Return transferReq

        Dim gasFeePercent = Await GetGasFeePercent(r.Network).ConfigureAwait(False)

        Dim bbRest = (Await ReservePoolMgr.GetBBMintedAmountRest(r.CoinCode, p.ID).ConfigureAwait(False)).BalanceRest
        bbRest = Math.Max(0, bbRest)
        If r.Network = CryptoCoin.NetworkTron Then
            bbRest = 0
        End If

        Dim rules = r.ConsolidationRules.Where(Function(x) x.ConditionType = eConsolidationConditionType.Replenishment).ToList()
        'Dim ruleWallets = GetPoolWallets(p, r)

        'THIS IS OVERCOMPLICATED! so remove this
        'here we try to get amount that we sent to master wallet within this run
        'amounts sent from previous run are reflected in PendingBalance
        'if we are consolidating, amount will be in PendingIncome, we should count this as available balance
        'lets consider that if we sent TO master wallet, we do not need to send FROM master within the same run
        'Dim collectedAmount = createdTransfers.Where(Function(x) ruleWallets.Any(Function(y) y.ID = x.FromWallet.ID)) _
        '    .Select(Function(x) x.AmountCoin) _
        '    .DefaultIfEmpty() _
        '    .Sum()

        For Each rcr In rules
            Dim amountCoin = Await GetAmountToConvertFromMasterWallet(p, r, rcr, gasFeePercent, bbRest, immediateTasks).ConfigureAwait(False)
            If amountCoin <= 0 Then Continue For

            transferReq.Add(New WalletTransferRequest With
            {
                .AmountCoin = amountCoin,
                .FromWallet = masterWallet,
                .Network = r.Network,
                .PoolId = p.ID,
                .ReserveRuleId = r.Id,
                .ConsolidationRuleId = rcr.Id,
                .ToWallet = consolidationWallet,
                .TransferReason = eTransferReason.ReserveTransferFromMaster
            })

            finishedReserveConversionTasks.AddRange(immediateTasks)

            For Each ric In immediateTasks
                ric.WalletId = consolidationWallet.ID
                ric.IsFinished = True
                ric.UsedMasterWallet = True
                ReservePoolMgr.SaveReserveConversionTask(ric)
            Next

            Exit For
        Next
        Return transferReq
    End Function

    Private Async Function GetTransferRequestsToMasterWallet(p As ReservePool, r As ReserveRule, immediateTasks As List(Of ReserveConversionAmount)) As Task(Of List(Of WalletTransferRequest))
        Dim transferReq = New List(Of WalletTransferRequest)()
        Dim consolidationWallet = ReservePoolMgr.GetPoolConsolidationWallet(p, r.CoinCode, r.Network)
        If consolidationWallet Is Nothing Then Return transferReq

        Dim gasFeePercent = Await GetGasFeePercent(r.Network).ConfigureAwait(False)

        If masterWallet Is Nothing Then Return transferReq
        'do not send to master wallet if this is the same coin
        If masterWallet.coinCode = r.CoinCode AndAlso masterWallet.network = r.Network Then Return transferReq


        Dim bbRest = (Await ReservePoolMgr.GetBBMintedAmountRest(r.CoinCode, p.ID).ConfigureAwait(False)).BalanceRest
        Dim rules = r.ConsolidationRules.Where(Function(x) x.ConditionType = eConsolidationConditionType.SendToMain).ToList()

        Dim poolWallets = GetPoolWallets(p, r)
        Dim ruleWallets = poolWallets.Where(Function(x) Not pendingFromWallets.Contains(x.address)) _
            .OrderByDescending(Function(x) x.ID = consolidationWallet.ID) _
            .ThenByDescending(Function(x) x.Balance) _
            .ToList()
        Dim collectedAmount = 0D
        Dim realPoolBalance = poolWallets.Sum(Function(x) x.Balance)

        For Each w In ruleWallets
            For Each rcr In rules
                If pendingFromWallets.Contains(w.address) Then Continue For

                Dim amountCoin = GetAmountToConvertToMasterWallet(p, r, w, rcr, gasFeePercent, collectedAmount, bbRest, realPoolBalance, immediateTasks, poolWallets)
                If amountCoin <= 0 Then Continue For

                collectedAmount += amountCoin
                transferReq.Add(New WalletTransferRequest With
                {
                    .AmountCoin = amountCoin,
                    .FromWallet = w,
                    .Network = masterWallet.network,
                    .PoolId = p.ID,
                    .ReserveRuleId = r.Id,
                    .ConsolidationRuleId = rcr.Id,
                    .ToWallet = masterWallet,
                    .SendFullAmount = amountCoin = w.Balance,
                    .TransferReason = eTransferReason.ReserveTransferToMaster
                })
                pendingFromWallets.Add(w.address)
            Next
        Next
        Return transferReq
    End Function

    Private Function GetPoolWallets(pool As ReservePool, coinCode As String, network As String) As List(Of ReserveWallet)
        Dim ruleWallets = pool.Wallets.Where(Function(x) Not String.IsNullOrEmpty(x.coinCode)) _
            .Where(Function(x) x.coinCode.Trim().ToLower() = coinCode.Trim().ToLower() AndAlso x.network.Trim().ToLower() = network.Trim().ToLower()) _
            .ToList()
        Return ruleWallets
    End Function

    Private Function GetPoolWallets(pool As ReservePool, r As ReserveRule) As List(Of ReserveWallet)
        Return GetPoolWallets(pool, r.CoinCode, r.Network)
    End Function

    Private Function GetPoolWallets(pool As ReservePool, coin As CryptoCoin) As List(Of ReserveWallet)
        Return GetPoolWallets(pool, coin.CoinCode, coin.Network)
    End Function

    Private Async Function GetGasFeePercent(network As String) As Task(Of Double)
        Dim nc = CryptoCoinService.Instance.GetNativeCoinForNetwork(network)

        Dim key = $"GasFeePercent_{network}"

        Dim gasFeePercent = Await cache.GetOrAddWithPollingAsync(key, Function() GetGasFeePercentImp(nc), 2).ConfigureAwait(False)
        Return gasFeePercent
    End Function

    Private Async Function GetGasFeePercentImp(coin As CryptoCoin) As Task(Of Double)
        Dim networkFee = Await GasMgr.GetGasPriceForNetwork(coin, eTransferSpeed.Normal).ConfigureAwait(False)
        If coin.isEthBlockchain() Then
            'we want price in GWei
            networkFee = networkFee / 1000000000D
        End If

        Dim pl = ParametersList.Create("coinCode", coin.CoinCode) _
            .Add("gasPrice", networkFee) _
            .Add("intervalDays", 14)
        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "getGasPricePercent", pl.ToArray()).ConfigureAwait(False)
        Dim positionPercent = dt.Rows(0).Field(Of Double)("PositionPercent")
        Return positionPercent
    End Function

    Private Function GetRequestMaturitySeconds(network As String) As Integer
        Dim maturity = 0
        If Not requestMaturitySeconds.TryGetValue(network, maturity) Then
            requestMaturitySeconds.TryGetValue("ALL", maturity)
        End If
        Return maturity
    End Function

    'we take only transfers that survived for requestMaturitySeconds seconds
    'if currently we do not need to transfer anything, remove from previousTransferRequests
    Private Function FilterNotMaturedTransferRequests(trs As List(Of WalletTransferRequest)) As List(Of WalletTransferRequest)
        Dim res = New List(Of WalletTransferRequest)()
        Dim bad = New List(Of WalletTransferRequest)()

        For Each tr In previousTransferRequests
            If Not trs.Any(Function(x) x.FromWallet.ID = tr.FromWallet.ID AndAlso x.ToWallet.ID = tr.ToWallet.ID) Then
                bad.Add(tr)
                Logger.Info($"ReserveHandler.ProcessTransferRequest", $"Transfer not needed any more {tr.FromWallet.address} {tr.AmountCoin} {tr.FromWallet.coinCode} -> {tr.ToWallet} {tr.ToWallet.coinCode}@{tr.Network} SourceBalance: {tr.FromWallet.Balance}, TargetBalance: {tr.ToWallet.Balance}, RRuleId: {tr.ReserveRuleId}, RCRuleId: {tr.ConsolidationRuleId}", instanceId)
            End If
        Next
        bad.ForEach(Sub(x) previousTransferRequests.Remove(x))

        For Each tr In trs
            tr.Dt = DateTime.Now
            If tr.TransferReason = eTransferReason.ReserveConsolidation Then
                res.Add(tr)
                Continue For
            End If

            Dim maturitySeconds = GetRequestMaturitySeconds(tr.Network)

            Dim isReady = previousTransferRequests.Any(Function(x) (x.FromWallet.ID = tr.FromWallet.ID AndAlso x.ToWallet.ID = tr.ToWallet.ID AndAlso x.AmountCoin >= tr.AmountCoin AndAlso x.Dt.AddSeconds(maturitySeconds) < DateTime.Now) _
                                                           OrElse finishedReserveConversionTasks.Any(Function(y) y.WalletId = tr.FromWallet.ID))
            If isReady Then
                res.Add(tr)
            Else
                'find biggest transfer request
                Dim bestTR = previousTransferRequests.Where(Function(x) x.FromWallet.ID = tr.FromWallet.ID AndAlso x.ToWallet.ID = tr.ToWallet.ID AndAlso x.Dt.AddSeconds(maturitySeconds) < DateTime.Now) _
                    .OrderByDescending(Function(x) x.AmountCoin) _
                    .FirstOrDefault()
                If bestTR IsNot Nothing AndAlso tr.SendFullAmount = False Then
                    tr.AmountCoin = bestTR.AmountCoin
                    res.Add(tr)
                    Logger.Info($"ReserveHandler.ProcessTransferRequest", $"Transfer request {tr.FromWallet.address} {tr.AmountCoin} {tr.FromWallet.coinCode} -> {tr.ToWallet} {tr.ToWallet.coinCode}@{tr.Network} SourceBalance: {tr.FromWallet.Balance}, TargetBalance: {tr.ToWallet.Balance}, RRuleId: {tr.ReserveRuleId}, RCRuleId: {tr.ConsolidationRuleId}. Amount updated!", instanceId)
                Else
                    Logger.Info($"ReserveHandler.ProcessTransferRequest", $"Transfer is not ready yet {tr.FromWallet.address} {tr.AmountCoin} {tr.FromWallet.coinCode} -> {tr.ToWallet} {tr.ToWallet.coinCode}@{tr.Network} SourceBalance: {tr.FromWallet.Balance}, TargetBalance: {tr.ToWallet.Balance}, RRuleId: {tr.ReserveRuleId}, RCRuleId: {tr.ConsolidationRuleId}", instanceId)
                End If
            End If
            previousTransferRequests.Add(tr)
        Next

        Return res
    End Function


    Private Sub ClearPreviousTransferRequest(tr As WalletTransferRequest)
        previousTransferRequests.RemoveAll(Function(x) x.FromWallet.ID = tr.FromWallet.ID AndAlso x.ToWallet.ID = tr.ToWallet.ID)
    End Sub

    Private Async Function ProcessTransferRequest(tr As WalletTransferRequest) As Task
        Logger.Info($"ReserveHandler.ProcessTransferRequest", $"{tr.FromWallet.address} {tr.AmountCoin} {tr.FromWallet.coinCode} -> {tr.ToWallet} {tr.ToWallet.coinCode}@{tr.Network} SourceBalance: {tr.FromWallet.Balance}, TargetBalance: {tr.ToWallet.Balance}, RRuleId: {tr.ReserveRuleId}, RCRuleId: {tr.ConsolidationRuleId}", instanceId)

        Dim customerId = ReservePoolMgr.GetConsolidationCustomerId(tr.PoolId)
        Dim dstProfileId = If(tr.DestinationProfileId, ReservePoolMgr.GetConsolidationDestinationProfileID(tr.PoolId))
        Dim fromAmount = If(tr.SendFullAmount, -100, tr.AmountCoin)
        Dim amountFiat = Await CoinRates.GetAmountFromCoinAsync(tr.FromWallet.coinCode, "USD", tr.AmountCoin).ConfigureAwait(False)
        Dim toAmountCoin = Await CoinRates.ConvertAmountAsync(tr.FromWallet.coinCode, tr.ToWallet.coinCode, tr.AmountCoin).ConfigureAwait(False)

        Dim pl1 = ParametersList.Create("id", 0) _
            .Add("customerID", customerId) _
            .Add("type", eTransactionType.Consolidation) _
            .Add("destinationProfileID", dstProfileId) _
            .Add("fromWallet", tr.FromWallet.address) _
            .Add("toWallet", tr.ToWallet.address) _
            .Add("fromCoinCode", tr.FromWallet.coinCode) _
            .Add("toCoinCode", tr.ToWallet.coinCode) _
            .Add("fromNetwork", tr.FromWallet.network) _
            .Add("network", tr.Network) _
            .Add("transactionSpeeed", eTransferSpeed.Immediate) _
            .Add("fromAmount", fromAmount) _
            .Add("fromAmountFixed", True) _ 'now we always use fromAmountFixed=true, even for -100
            .Add("createBy", DBNull.Value) _
            .Add("confirmStatus", eTransactionStatus.Pending) _
            .Add("notes", $"wallet consolidation for Pool {tr.PoolId}")

        Dim dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pl1.ToArray).ConfigureAwait(False)
        Dim txId = dt.Rows(0).Field(Of Integer)("id")

        Dim pl2 = ParametersList.Create("transactionId", txId) _
            .Add("FromCoinCode", tr.FromWallet.coinCode) _
            .Add("fromWalletId", tr.FromWallet.ID) _
            .Add("FromWallet", tr.FromWallet.address) _
            .Add("ToCoinCode", tr.ToWallet.coinCode) _
            .Add("ToWallet", tr.ToWallet.address) _
            .Add("ToWalletId", If(tr.ToWallet.ID > 0, DirectCast(tr.ToWallet.ID, Object), Nothing)) _
            .Add("Network", tr.Network) _
            .Add("Amount", tr.AmountCoin) _
            .Add("ReserveId", tr.PoolId) _
            .Add("CustomerId", customerId) _
            .Add("CustomerReserveRuleId", tr.ReserveRuleId) _
            .Add("TransferReason", tr.TransferReason) _
            .Add("ConfirmStatus", eTransactionStatus.Pending) _
            .Add("toAmountCoin", toAmountCoin) _
            .Add("destinationProfileId", tr.DestinationProfileId)

        dt = Await DB.ExecuteDTAsyncV2(CN, "spSaveConsolidationTransaction", pl2.ToArray()).ConfigureAwait(False)
        Dim ctxId = dt.Rows(0).Field(Of Integer)("id")

        tr.FromWallet.PendingBalance += tr.AmountCoin
        If tr.FromWallet.coinCode = tr.ToWallet.coinCode Then
            tr.ToWallet.PendingIncome += toAmountCoin
        End If

        ClearPreviousTransferRequest(tr)
        Await ReservePoolMgr.SetWalletBalanceV2(tr.FromWallet, tr.FromWallet.WalletBalance).ConfigureAwait(False)

        ' now this should be added in PendingTransactionHandler

        'Dim cs = ServiceFactory.GetCoinService()
        'Dim aps = ServiceFactory.GetAccountingPlanService()

        'Dim ar = New AccountingRegisterItem With
        '{
        '    .RecorderType = eDocumentType.ReserveConsolidation,
        '    .RecorderId = ctxId,
        '    .AccountIdDt = aps.GetByCode("3").Id,
        '    .AccountIdCt = aps.GetByCode("1").Id,
        '    .CustomerIdDt = customerId,
        '    .CustomerIdCt = customerId,
        '    .AmountFiat = amountFiat,
        '    .CoinIdDt = (Await cs.GetByCodeAsync(tr.FromWallet.coinCode)).Id,
        '    .CoinIdCt = (Await cs.GetByCodeAsync(tr.FromWallet.coinCode)).Id,
        '    .AmountCoinDt = tr.AmountCoin,
        '    .AmountCoinCt = tr.AmountCoin,
        '    .WalletTypeDt = eWalletType.ReserveWallet,
        '    .WalletIdDt = tr.FromWallet.ID,
        '    .WalletAddressDt = tr.FromWallet.address,
        '    .WalletTypeCt = eWalletType.ReserveWallet,
        '    .WalletIdCt = tr.FromWallet.ID,
        '    .WalletAddressCt = tr.FromWallet.address,
        '    .TransferReason = tr.TransferReason
        '}

        'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(ar)

        Logger.Info($"ReserveHandler.ProcessTransferRequest.Done", $"{tr.FromWallet.address} {tr.AmountCoin} {tr.FromWallet.coinCode} -> {tr.ToWallet} {tr.ToWallet.coinCode}@{tr.Network} created CTX: {ctxId}, txid: {txId}", instanceId)
    End Function

    Private Function ConsolidationRuleMeetsConditions(p As ReservePool, reserveRule As ReserveRule, cWallet As ReserveWallet, w As ReserveWallet, rcr As ReserveConsolidationRule, gasFeePercent As Double, collectedAmount As Decimal, bbMintedAmountRest As Decimal, poolBalanceCoin As Decimal) As Boolean
        If Not (rcr.ConditionType = eConsolidationConditionType.ConsolidationCheckWallet OrElse rcr.ConditionType = eConsolidationConditionType.ConsolidationCheckPool OrElse rcr.ConditionType = eConsolidationConditionType.CheckConsolidationWallet) Then
            Return False
        End If
        'Dim poolWallets = GetPoolWallets(p, reserveRule)

        Dim consolidationWalletBalanceCoin = cWallet.Balance + collectedAmount
        'Dim poolBalanceCoin = poolWallets.Sum(Function(x) x.Balance) '- bbMintedAmountRest

        Dim balancePercent = 0D
        Dim walletBalancePercent = 0D

        If poolBalanceCoin > 0 Then
            balancePercent = consolidationWalletBalanceCoin / poolBalanceCoin * 100
            walletBalancePercent = w.Balance / poolBalanceCoin * 100
        End If

        'here we check if consolidationWallet is low compared to total pool amount
        'eg if consolidationWallet contains <50% of total pool amount, consolidate current wallet
        If rcr.ConditionType = eConsolidationConditionType.ConsolidationCheckPool Then
            If balancePercent < rcr.BalancePercent AndAlso w.Balance > rcr.MinAmountCoin AndAlso gasFeePercent < rcr.GasPricePercent Then
                Return True
            End If
        End If

        'here we check if current wallet is high compared to total pool amount
        'eg if wallet contains 10+% of pool, consolidate it
        If rcr.ConditionType = eConsolidationConditionType.ConsolidationCheckWallet Then
            If walletBalancePercent >= rcr.BalancePercent AndAlso w.Balance > rcr.MinAmountCoin AndAlso gasFeePercent < rcr.GasPricePercent Then
                Return True
            End If
        End If

        'here we check if consolidationWallet is low compared to TARGET amount
        If rcr.ConditionType = eConsolidationConditionType.CheckConsolidationWallet AndAlso reserveRule.TargetBalanceCoin > 0 Then
            Dim balancePercentOfTarget = (cWallet.Balance + collectedAmount) / reserveRule.TargetBalanceCoin * 100
            If balancePercentOfTarget < rcr.BalancePercent AndAlso w.Balance > rcr.MinAmountCoin AndAlso gasFeePercent < rcr.GasPricePercent Then
                Return True
            End If
        End If

        Return False
    End Function

    'Private Async Function ProcessReserveConversionRequests() As Task
    '    Try
    '        Await ProcessReserveConversionsImp()
    '    Catch ex As Exception
    '        Logger.Log("ProcessReserveConversions", ex)
    '    End Try
    'End Function

    Private Async Function ProcessForcedConsolidations() As Task(Of Boolean)
        Dim someWorkDone = False

        allImmediateTasks = ReservePoolMgr.GetReserveConversionTasks()

        Dim tasks = allImmediateTasks
        Dim notFinishedTasks = tasks.Where(Function(x) x.IsFinished = False)
        If Not notFinishedTasks.Any() Then Return False

        Dim pools = Await ReservePoolMgr.LoadAsync().ConfigureAwait(False)
        Dim tasksByPoolToken = tasks.GroupBy(Function(x) New With {Key x.PoolId, Key x.TokenId})
        For Each t In tasksByPoolToken
            If Not t.Any(Function(x) x.IsFinished = False) Then Continue For

            Try
                Dim pool = pools.First(Function(x) x.ID = t.Key.PoolId)
                someWorkDone = someWorkDone Or (Await FulfillImmediateConsolidationRequest(pool, t.Key.TokenId, t.ToList()).ConfigureAwait(False))
            Catch ex As Exception
                Logger.Log("ProcessReserveConversions", ex)
            End Try
        Next
        Return someWorkDone
    End Function

    Private Async Function FulfillImmediateConsolidationRequest(p As ReservePool, tokenId As Integer, immediateTasks As List(Of ReserveConversionAmount)) As Task(Of Boolean)
        Dim walletTransferRequests = New List(Of WalletTransferRequest)()

        Dim token = Await etherTokenService.GetById(tokenId).ConfigureAwait(False)
        Dim cWallet = ReservePoolMgr.GetPoolConsolidationWallet(p, token.CoinCode, token.Network)
        Dim softReserve = immediateTasks.Where(Function(x) x.IsFinished AndAlso x.WalletId = cWallet.ID).Select(Function(x) x.AmountCoin).DefaultIfEmpty().Sum()
        'Dim reserves = Await walletReserveService.GetWalletReserves(cWallet.ID, token.Id)
        'Dim softReserve = reserves.Where(Function(x) x.ReserveType = eWalletReserveType.Soft).Select(Function(x) x.SumReserve).FirstOrDefault()
        'Dim hardReserve = reserves.Where(Function(x) x.ReserveType = eWalletReserveType.Hard).Select(Function(x) x.SumReserve).FirstOrDefault()

        'add 5%
        Dim tasksToProcess = immediateTasks.Where(Function(x) Not x.IsFinished).OrderBy(Function(x) x.CreateDate).ToList()
        Dim minTransferAmount = Await GetMinTransferAmount(token, p).ConfigureAwait(False)

        'Dim hardAmountAvailable = cWallet.Balance - hardReserve
        Dim amountRequired = tasksToProcess.Sum(Function(x) x.AmountCoin) - Math.Max(0, cWallet.Balance + cWallet.PendingIncome - softReserve)
        Dim amountCollected = 0D

        Dim wallets = p.Wallets.Where(Function(x) String.Compare(x.coinCode, token.CoinCode, True) = 0 AndAlso String.Compare(x.network, token.Network, True) = 0 AndAlso x.ID <> cWallet.ID) _
            .OrderByDescending(Function(x) x.Balance).ToList()
        For Each w In wallets

            If amountRequired <= 0 Then Exit For

            Dim amountAvailable = w.Balance
            If amountAvailable < minTransferAmount Then Continue For

            Logger.Info("Consolidation", $"FulfillImmediateConsolidationRequest. {w}", instanceId)

            Dim transferRequest = New WalletTransferRequest With
            {
                .AmountCoin = w.Balance,
                .ConsolidationRuleId = 0,
                .FromWallet = w,
                .PoolId = p.ID,
                .Network = token.Network,
                .ReserveRuleId = 0,
                .SendFullAmount = True,
                .TransferReason = eTransferReason.ReserveConsolidation,
                .ToWallet = cWallet
            }
            walletTransferRequests.Add(transferRequest)

            amountRequired -= amountAvailable
            amountCollected += amountAvailable
        Next

        Dim amountToSpread = amountCollected + Math.Max(0, cWallet.Balance + cWallet.PendingIncome - softReserve)
        For Each ric In tasksToProcess
            Dim amountToUse = Math.Min(ric.AmountCoin, amountToSpread)
            If amountToUse < ric.AmountCoin Then Continue For

            amountToSpread -= amountToUse
            ric.WalletId = cWallet.ID
            ric.IsFinished = True
        Next


        For Each tr In walletTransferRequests
            Await ProcessTransferRequest(tr).ConfigureAwait(False)
        Next

        For Each ric In tasksToProcess.Where(Function(x) x.IsFinished)
            ReservePoolMgr.SaveReserveConversionTask(ric)
        Next

        Return walletTransferRequests.Any()
    End Function

    Private Async Function GetMinTransferAmount(token As EtherToken, p As ReservePool) As Task(Of Decimal)
        Dim minAmount = p.ReserveRules.Where(Function(x) x.CoinCode = token.CoinCode AndAlso x.Network = token.Network) _
            .SelectMany(Function(x) x.ConsolidationRules) _
            .Select(Function(x) x.MinAmountCoin) _
            .DefaultIfEmpty() _
            .Min()
        If minAmount > 0 Then Return CDec(minAmount)

        Dim amountCoin = Await CoinRates.GetAmountFromFiatAsync(token.CoinCode, "USD", 50).ConfigureAwait(False)
        Return amountCoin
    End Function

    Private Function GetAmountToConvertToMasterWallet(p As ReservePool, reserveRule As ReserveRule, w As ReserveWallet, rcr As ReserveConsolidationRule, gasFeePercent As Double, collectedAmount As Decimal, bbMintedAmountRest As Decimal, realPoolBalance As Decimal, immediateTasks As List(Of ReserveConversionAmount), poolWallets As List(Of ReserveWallet)) As Decimal
        'Dim walletBalanceUsd = Await CoinRates.GetAmountFromCoinAsync(w.coinCode, "USD", w.Balance)
        'Dim poolWallets = GetPoolWallets(p, reserveRule)

        'Dim realPoolBalance = poolWallets.Sum(Function(x) x.Balance)
        Dim freePoolBalance = realPoolBalance - collectedAmount - bbMintedAmountRest
        Dim balancePercent = freePoolBalance / If(reserveRule.TargetBalanceCoin > 0, reserveRule.TargetBalanceCoin, rcr.MinAmountCoin) * 100

        'Dim token = Await etherTokenService.ResolveEtherTokenAsync(reserveRule.CoinCode, reserveRule.Network).ConfigureAwait(False)
        'Dim immediateTasks = ReservePoolMgr.GetReserveConversionTasks().Where(Function(x) x.TokenId = token.Id AndAlso x.IsFinished AndAlso x.UsedMasterWallet).ToList()
        'if we have some forced consolidation tasks that used MasterWallet, we need this amount, but its not in ReserveTransaction yet
        'so exclude it from ammount we have
        Dim immediateAmountCoin = immediateTasks.Select(Function(x) x.AmountCoin).DefaultIfEmpty().Sum()

        Dim amountToUse = Math.Min(w.Balance, freePoolBalance - reserveRule.TargetBalanceCoin - immediateAmountCoin)
        'we do not want to leave small amounts
        If w.Balance - amountToUse < rcr.MinAmountCoin Then amountToUse = w.Balance

        If amountToUse > 0 AndAlso rcr.BalancePercent > 100 AndAlso
            balancePercent >= rcr.BalancePercent AndAlso amountToUse > rcr.MinAmountCoin AndAlso
            gasFeePercent < rcr.GasPricePercent Then

            Dim pws = poolWallets.Where(Function(x) x.Balance <> 0).ToList()
            Dim pwsStr = String.Join(Environment.NewLine, pws.Select(Function(x) $"{vbTab}Id: {x.ID}, Balance: {x.Balance}, Pending: {x.PendingBalance}, WalletBalance: {x.WalletBalance}, Block: {x.BalanceBlock}"))

            Logger.Info("Consolidation", $"ToMasterWallet. RCRId: {rcr.Id}, realPoolBalance: {realPoolBalance}, freePoolBalance: {freePoolBalance}, collectedAmount: {collectedAmount}, bbMintedAmountRest: {bbMintedAmountRest}, amountToUse: {amountToUse}, pws: {Environment.NewLine}{pwsStr}", instanceId)
            Return amountToUse
        End If
        Return 0D

    End Function

    'Private Async Function GetAmountToConvertFromMasterWallet_old(p As ReservePool, reserveRule As ReserveRule, rcr As ReserveConsolidationRule, gasFeePercent As Double, collectedAmount As Decimal, bbMintedAmountRest As Decimal) As Task(Of Decimal)
    '    Dim poolWallets = GetPoolWallets(p, reserveRule)
    '    Dim consolidationWallet = ReservePoolMgr.GetPoolConsolidationWallet(p, reserveRule.CoinCode, reserveRule.Network)

    '    Dim amountRequired = bbMintedAmountRest + reserveRule.TargetBalanceCoin - (poolWallets.Sum(Function(x) x.Balance + x.PendingIncome) - collectedAmount)
    '    Dim balancePercent = amountRequired / reserveRule.TargetBalanceCoin * 100

    '    If amountRequired > 0 AndAlso
    '        balancePercent >= rcr.BalancePercent AndAlso amountRequired > rcr.MinAmountCoin AndAlso
    '        gasFeePercent < rcr.GasPricePercent Then

    '        Dim masterWallet = Await ReservePoolMgr.GetDefaultReserveWallet(p.ID).ConfigureAwait(False)
    '        Dim amountRequiredSrcCoin = Await CoinRates.ConvertAmountAsync(reserveRule.CoinCode, masterWallet.coinCode, amountRequired).ConfigureAwait(False)

    '        If masterWallet.Balance < amountRequiredSrcCoin Then
    '            Logger.Info("GetAmountToConvertFromDefaultCoin", $"Not enough reserves in Main USDC wallet. Balance: {masterWallet.Balance}, Required: {amountRequiredSrcCoin}", instanceId)
    '            Await Logger.SendEmailNotificationAsync("Reserves depleted", $"Not enough reserves in Main USDC wallet. Balance: {masterWallet.Balance}, Required: {amountRequiredSrcCoin}").ConfigureAwait(False)
    '            Return 0
    '        End If
    '        Return amountRequiredSrcCoin
    '    End If
    '    Return 0D

    'End Function

    Private Async Function GetAmountToConvertFromMasterWallet(p As ReservePool, reserveRule As ReserveRule, rcr As ReserveConsolidationRule, gasFeePercent As Double, bbMintedAmountRest As Decimal, immediateTasks As List(Of ReserveConversionAmount)) As Task(Of Decimal)
        Dim poolWallets = GetPoolWallets(p, reserveRule)
        Dim consolidationWallet = ReservePoolMgr.GetPoolConsolidationWallet(p, reserveRule.CoinCode, reserveRule.Network)

        Dim immediateAmountCoin = immediateTasks.Select(Function(x) x.AmountCoin).DefaultIfEmpty().Sum()

        'we use WalletBalance instead of Balance, because we don't know if pending transactions finished
        'so WalletBalance will be >
        Dim poolBalanceCoin = poolWallets.Sum(Function(x) x.WalletBalance + x.PendingIncome)
        Dim realPoolBalance = poolWallets.Sum(Function(x) x.Balance)
        Dim totalAmountRequired = bbMintedAmountRest + immediateAmountCoin + reserveRule.TargetBalanceCoin
        Dim freeAmount = poolBalanceCoin - bbMintedAmountRest
        Dim amountToConvert = totalAmountRequired - poolBalanceCoin
        If amountToConvert <= 0 Then Return 0D

        Dim balancePercent = freeAmount / reserveRule.TargetBalanceCoin * 100

        If (balancePercent <= rcr.BalancePercent AndAlso amountToConvert > rcr.MinAmountCoin AndAlso
            gasFeePercent < rcr.GasPricePercent) OrElse immediateAmountCoin > 0 Then

            Dim amountRequiredSrcCoin = Await CoinRates.ConvertAmountAsync(reserveRule.CoinCode, masterWallet.coinCode, amountToConvert).ConfigureAwait(False)

            Dim pws = poolWallets.Where(Function(x) x.Balance <> 0).ToList()
            Dim pwsStr = String.Join(Environment.NewLine, pws.Select(Function(x) $"{vbTab}Id: {x.ID}, Balance: {x.Balance}, Pending: {x.PendingBalance}, WalletBalance: {x.WalletBalance}, Block: {x.BalanceBlock}"))
            Logger.Info("Consolidation", $"FromMasterWallet. RCRId: {rcr.Id} poolBalanceCoin: {poolBalanceCoin}, realPoolBalance: {realPoolBalance}, totalAmountRequired: {totalAmountRequired}, bbMintedAmountRest: {bbMintedAmountRest}, amountToConvert: {amountToConvert}, freeAmount: {freeAmount}, pws:{Environment.NewLine}{pwsStr}", instanceId)

            If masterWallet.Balance < amountRequiredSrcCoin Then
                Logger.Info("GetAmountToConvertFromDefaultCoin", $"Not enough reserves in Main USDC wallet. Balance: {masterWallet.Balance}, Required: {amountRequiredSrcCoin}", instanceId)
                Await Logger.SendEmailNotificationAsync("Reserves depleted", $"Not enough reserves in Main USDC wallet. Balance: {masterWallet.Balance}, Required: {amountRequiredSrcCoin}").ConfigureAwait(False)
                Return 0
            End If

            Return amountRequiredSrcCoin
        End If
        Return 0D

    End Function

    'Private Async Function RefreshBalances(pool As ReservePool) As Task
    '    For Each w In pool.Wallets
    '        Dim coin = CoinList.FindCoin(w.coinCode, w.network)
    '        If coin Is Nothing Then Continue For

    '        Await ReservePoolMgr.RefreshWalletBalance(w, coin).ConfigureAwait(False)
    '    Next
    'End Function

    Private Async Function LoadAllNewIncomingTransactions(pool As ReservePool, network As String) As Task
        If network = CryptoCoin.NetworkTron Then Return

        Dim blockInfo = walletBlocks.FirstOrDefault(Function(x) x.Blockchain = network)
        If blockInfo Is Nothing OrElse blockInfo.StorageLastBlock < 2 Then
            Return
        End If

        Dim walletsInNet = pool.Wallets.Where(Function(x) String.Compare(x.network, network, True) = 0).ToList()
        Dim coinsInNet = walletsInNet.Select(Function(x) CoinList.FindCoin(x.coinCode, x.network)) _
            .Distinct() _
            .ToList()

        If Not walletsInNet.Any() Then Return

        Dim tmpAddresses = New HashSet(Of String)()
        For Each c In coinsInNet
            Dim poolWallets = Await GetWalletsToRefresh(pool, c, False).ConfigureAwait(False)
            For Each pw In poolWallets
                tmpAddresses.Add(pw.address)
            Next
        Next

        'Dim addressList = walletsInNet.Select(Function(x) x.address).Distinct().ToList()
        Dim addressList = tmpAddresses.ToList()

        Dim skip = 0
        Dim curBlock = Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(coinsInNet(0)).ConfigureAwait(False)

        While True
            Dim addressBatch = addressList.Skip(skip).Take(100).ToList()
            If addressBatch.Count = 0 Then Exit While

            Dim bcc = coinsInNet.First()
            'Dim curBlock = Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(bcc)
            Dim txs = Await GlobalStaffingCrypto.Crypto.GetAllTransactionsAsync(addressBatch, coinsInNet, DateTime.UtcNow.AddDays(-1), blockInfo.StorageLastBlock, curBlock, True, False).ConfigureAwait(False)

            allNewTxs.AddRange(txs.Where(Function(x) String.Compare(x.From, x.To, True) <> 0))

            skip += addressBatch.Count
        End While
    End Function

    Private Async Function RefreshBalancesForCoin(pool As ReservePool, coin As CryptoCoin) As Task
        Dim poolWallets = Await GetWalletsToRefresh(pool, coin, True).ConfigureAwait(False)
        Dim sw = Stopwatch.StartNew()
        For Each w In poolWallets
            'Dim unknownIncome = allNewTxs.Where(Function(x) String.Compare(x.To, w.address, True) = 0 AndAlso x.Coin.CoinCode = coin.CoinCode AndAlso x.Coin.Network = coin.Network) _
            '    .Select(Function(x) x.Amount * CDec(Math.Pow(10, -x.Coin.Decimals))) _
            '    .DefaultIfEmpty(0) _
            '    .Sum()
            Dim unknownIncome As Decimal = 0

            Await RefreshWalletBalance(w, coin, unknownIncome).ConfigureAwait(False)
        Next
        sw.Stop()
        Logger.Info("ReserveHandler.RefreshBalancesForCoin", $"Done {poolWallets.Count} wallets for {coin} in {sw.ElapsedMilliseconds} ms", instanceId)
    End Function

    Private Async Function RefreshWalletBalance(w As ReserveWallet, coin As CryptoCoin, unknownIncome As Decimal) As Task
        If coin Is Nothing Then Return

        Logger.Info("RefreshWalletBalance.Start", $"Wallet: {w.address} {w.coinCode}@{w.network}", instanceId)
        Dim blockNumber = Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(coin).ConfigureAwait(False)
        Dim newBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(w.address, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
        Dim updatedBalance = Math.Max(0, newBalance - unknownIncome)
        Logger.Info("RefreshWalletBalance.Done", $"Wallet: {w.address} {w.coinCode}@{w.network}, OldBalance: {w.Balance}, ChainBalance: {newBalance}, UnknownIncome: {unknownIncome}, block: {blockNumber}", instanceId)

        'If unkownIncome <> 0 Then
        '    Logger.Info("RefreshWalletBalance", $"Wallet: {w.address} {w.coinCode}@{w.network}, OldBalance: {w.Balance}, ChainBalance: {newBalance}, UnknownIncome: {unkownIncome}")
        'End If

        Await ReservePoolMgr.SaveWalletBalance(w, updatedBalance, blockNumber).ConfigureAwait(False)
        Logger.Info("RefreshWalletBalance.SaveWalletBalance", "Done", instanceId)
    End Function

    Public ReadOnly Property EthReplenishment As ReplenishmentConfig = New ReplenishmentConfig With {.ReplenishmentType = eReplenishmentType.Regular}

    'Public ReadOnly Property EthReplenishment As EthReplenishment
    '    Get
    '        If _EthReplenishment Is Nothing Then
    '            _EthReplenishment = New EthReplenishment
    '            _EthReplenishment.AmountFiat = CDec(ConfigurationManager.AppSettings.Item("EthReplenishmentAmount"))
    '            _EthReplenishment.LowLimit = CDec(ConfigurationManager.AppSettings.Item("EthReplenishmentLowLimit"))
    '            _EthReplenishment.FromAddress = ConfigurationManager.AppSettings.Item("EthReplenishmentFromAddress")
    '            _EthReplenishment.PrivateKey = ConfigurationManager.AppSettings.Item("EthReplenishmentPrivateKey")
    '        End If

    '        Return _EthReplenishment
    '    End Get
    'End Property
    'Public Async Function MasterAccount() As Task(Of GlobalStaffing.Account)
    '    If _MasterAccount Is Nothing Then
    '        Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0), New SqlParameter("@masterOnly", 1)}).ConfigureAwait(False)
    '        DS.Relations.Add(New DataRelation("CustomerCoins", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("customerID")))
    '        DS.Relations.Add(New DataRelation("CustomerAccounts", DS.Tables(0).Columns("id"), DS.Tables(2).Columns("customerID")))

    '        Dim R As DataRow = DS.Tables(0).Rows(0)

    '        _MasterCustomer = New GlobalStaffing.Customer(R, R.GetChildRows("CustomerCoins"), R.GetChildRows("CustomerAccounts"))
    '        Coins = R.GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertInteger(Row("decimals"))), .bbCoinCode = GlobalStaffing.Common.ConvertString(Row("bbCoinCode")), .bbContractAddress = GlobalStaffing.Common.ConvertString(Row("bbContractAddress")), .isBBNetwork = Row("coinCode").ToString().ToLower().StartsWith("bb"), .Network = GlobalStaffing.Common.ConvertString(Row("network")), .isCredit = GlobalStaffing.Common.ConvertBoolean(Row("isCredit")), .creditCustomerID = GlobalStaffing.Common.ConvertInteger(Row("creditCustomerID"))}).ToList()

    '        _MasterAccount = _MasterCustomer.EntryWallet
    '        _MasterAccount.Address = R("entryWallet").ToString
    '    End If
    '    Return _MasterAccount
    'End Function

    Private Async Function ReplenishReserve(AmountFiat As Decimal, ProfileID As Integer, ToAddress As String, ToCoinCode As String) As Task(Of Boolean)
        'Dim Account As Account = Await MasterAccount.ConfigureAwait(False)

        'Dim DT = (Await SessionBasket.ProfilesForCustomerAsync(_MasterCustomer.ID).ConfigureAwait(False)).Tables(0)
        'Dim rows As DataRow() = DT.Select("id=" & ProfileID)
        'Dim Profile = New DestinationProfile(rows(0))

        'Dim coin As CryptoCoin = Coins.FindCoin(Account.CoinCode, Account.Network)
        'Dim bal As Decimal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(Account.Address, coin).ConfigureAwait(False))
        'bal = bal / CDec(Math.Pow(10, coin.Decimals))

        'If AmountFiat > bal Then
        '    Return False
        'End If
        'Await ReplenishmentHandler.ReplenishGasIfNeeded(Nothing, 0, 0, 0, EthReplenishment, Account.Address, "USD", New Numerics.BigInteger(0 * CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))), coin, "", True).ConfigureAwait(False)

        'Dim pList As New List(Of SqlParameter)
        'pList.Add(New SqlParameter("@id", -1))
        'pList.Add(New SqlParameter("@customerID", _MasterCustomer.ID))
        'pList.Add(New SqlParameter("@fromWallet", _MasterAccount.Address))
        'pList.Add(New SqlParameter("@toWallet", ToAddress))
        'pList.Add(New SqlParameter("@fromCoinCode", coin.CoinCode))
        'pList.Add(New SqlParameter("@toCoinCode", ToCoinCode))
        'pList.Add(New SqlParameter("@fromAmount", AmountFiat))
        'pList.Add(New SqlParameter("@fromAmountFixed", 1))
        'pList.Add(New SqlParameter("@toAmount", 0))
        'pList.Add(New SqlParameter("@type", eTransactionType.Vendor))
        'pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
        'pList.Add(New SqlParameter("@confirmDate", Now))
        'pList.Add(New SqlParameter("@destinationProfileID", Profile.ID))
        'pList.Add(New SqlParameter("@createBy", DBNull.Value))
        'pList.Add(New SqlParameter("@transactionSpeeed", eTransferSpeed.Fast))

        'DT = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
        'Dim tID = CInt(DT.Rows(0)("id"))

        'Dim PublicInvoice = New Invoice With {.items = New List(Of InvoiceItem)}
        'Dim PrivateInvoice = New Invoice With {.items = New List(Of InvoiceItem)}
        'Dim SalesInvoice = New Invoice With {.items = New List(Of InvoiceItem)}

        'PrivateInvoice.addressID = Profile.addressID
        'PrivateInvoice.exchangeFee = 0
        'PrivateInvoice.networkFee = 0
        'Dim newItem As New InvoiceItem
        'newItem.Item = Profile.Name
        'newItem.Price = AmountFiat
        'newItem.Qty = 1
        'newItem.Description = ""
        'PrivateInvoice.items.Add(newItem)


        'PublicInvoice.addressID = Profile.publicAddressID
        'PublicInvoice.exchangeFee = 0
        'PublicInvoice.networkFee = 0
        'newItem = New InvoiceItem
        'newItem.Item = Profile.Name
        'newItem.Price = AmountFiat
        'newItem.Qty = 1
        'newItem.Description = ""
        'PublicInvoice.items.Add(newItem)


        'SalesInvoice.addressID = Profile.publicAddressID
        'SalesInvoice.exchangeFee = 0
        'SalesInvoice.networkFee = 0
        'newItem = New InvoiceItem
        'newItem.Item = Profile.Name
        'newItem.Price = AmountFiat
        'newItem.Qty = 1
        'newItem.Description = ""
        'SalesInvoice.items.Add(newItem)

        'Await PrivateInvoice.SaveAsync(CN, _MasterCustomer.ID, 1, tID).ConfigureAwait(False)
        'If _MasterCustomer.HasPublicInvoice Then
        '    Await PublicInvoice.SaveAsync(CN, _MasterCustomer.ID, 2, tID).ConfigureAwait(False)
        '    Await SalesInvoice.SaveAsync(CN, _MasterCustomer.ID, 3, tID).ConfigureAwait(False)
        'End If

        Return True
    End Function

    Private Async Function GetWalletsBlocks() As Task(Of List(Of WalletBlockInfo))
        Dim r = Await DB.ExecuteListAsync(Of WalletBlockInfo)(CN, "spGetMinStorageBlocks").ConfigureAwait(False)
        Return r
    End Function

    Private Async Function GetKnownTxs(txIds As List(Of String)) As Task(Of List(Of KnownTxInfo))
        If txIds.Count = 0 Then Return New List(Of KnownTxInfo)()

        Dim pl = ParametersList.Create("txIds", String.Join(",", txIds))
        Dim r = Await DB.ExecuteListAsync(Of KnownTxInfo)(CN, "spGetKnownTransactions", pl).ConfigureAwait(False)
        Return r
    End Function

    Private Async Function GetPendingWalletsToRefresh(network As String) As Task(Of List(Of CustomerReserveWalletPendingRefresh))
        Dim res As List(Of CustomerReserveWalletPendingRefresh) = Nothing
        If pendingRefreshWalletsByNetwork.TryGetValue(network, res) Then
            Return res
        End If

        Dim prws = Await DB.ExecuteListAsync(Of CustomerReserveWalletPendingRefresh)(CN, "spGetReserveWalletsAwaitingRefresh", ParametersList.Create("network", network)).ConfigureAwait(False)
        pendingRefreshWalletsByNetwork(network) = prws
        Return prws
    End Function

    Private Async Function GetWalletsToRefresh(pool As ReservePool, coin As CryptoCoin, includePreferred As Boolean) As Task(Of List(Of ReserveWallet))
        Dim poolWallets = GetPoolWallets(pool, coin)
        If needRefreshAllWallets Then Return poolWallets

        Dim prws = Await GetPendingWalletsToRefresh(coin.Network).ConfigureAwait(False)
        Dim res = poolWallets.Where(Function(x) prws.Any(Function(y) String.Compare(x.address, y.Address, True) = 0 AndAlso String.Compare(x.coinCode, y.CoinCode, True) = 0) OrElse (includePreferred AndAlso x.Preferred > 0)).ToList()
        Return res
    End Function

    Private Function NeedFullRefresh() As Boolean
        Return Not _jsCache.Contains("CRW_FullRefresh")
    End Function

    Private Sub SetFullRefreshDone()
        'refresh all balances once in 30 days
        _jsCache.Insert("CRW_FullRefresh", DateTime.Now, New CreatePolicy(60 * 24 * 30, True), True, False)
    End Sub

    Private Sub Init()
        If Not _jsCache.Contains("RH_Init") Then
            _jsCache.Insert("RH_Init", DateTime.Now, New CreatePolicy(60 * 24 * 30, True), True, False)
            _jsCache.Insert("CRW_FullRefresh", DateTime.Now, New CreatePolicy(60 * 24 * 30, True), True, False)
        End If
    End Sub
End Class
