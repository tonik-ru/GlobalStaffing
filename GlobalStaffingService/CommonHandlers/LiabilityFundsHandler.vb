Option Strict On
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingService.Dto
Imports GlobalStaffing.Core.CacheManager.CacheExtensions
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.BlockchainAccess

<WorkingPeriod(600)>
Public Class LiabilityFundsHandler
    Inherits CommonHandlerBase

    Private Const RUN_INTERVAL_SECONDS = 60 * 60
    Private _wyreApiKeyService As Services.IWyreApiKeyService
    Private _cache As NamedCache
    Private _customerService As CustomerService
    Private _ctService As ConsolidationTransactionService = ServiceFactory.GetConsolidationTransactionService()

    Private _binanceBalances As ExchangeService.ListBalancesResult
    Private _pendingConsolidations As List(Of ConsolidationTransaction)
    Private _spreadBook As List(Of SpreadBookItem)

    Public Sub New()
        _wyreApiKeyService = Services.ServiceFactory.GetService(Of Services.IWyreApiKeyService)()
        _cache = ServiceFactory.GetJsonCache()
        _customerService = ServiceFactory.GetCustomerService()
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim lastCheckDate = GetLatestLiabilityReportDate().Dt
            If lastCheckDate.AddSeconds(RUN_INTERVAL_SECONDS) > DateTime.Now Then Return

            _pendingConsolidations = Await _ctService.GetPendingConsolidationTransactions()
            Dim sbs = ServiceFactory.GetSpreadBookService()
            _spreadBook = (Await sbs.GetSpreadBook()).Pending


            Dim pools = Await ReservePoolMgr.LoadAsync().ConfigureAwait(False)
            For Each p In pools

                'Dim cust = Await _customerService.GetById(p.MasterCustomerId)
                Await ProcessPool(p)

            Next

            SaveLiabilityReportDate()
        Catch ex As Exception
            Logger.Log("LiabilityFundsHandler.RunAsync", ex)
        End Try
    End Function

    Private Async Function ProcessPool(p As ReservePool) As Task
        If p.ID = 2 Then Return

        For Each pct In _pendingConsolidations.Where(Function(x) x.ReserveId = p.ID)
            Dim amountUsd = Await SafeGetAmountFromCoinAsync(pct.FromCoinCode, "USD", pct.Amount)
            If amountUsd > 200 Then
                Logger.Info("LiabilityFundsHandler", $"Pool {p.ID} has pending consolidation transaction. Skipping")
                Return
            End If
        Next

        Dim bbRest = Await ReservePoolMgr.LoadBBMintedAmountRests()
        Dim coinLiabilities = New List(Of CoinLiability)()

        For Each bbr In bbRest.Where(Function(x) x.PoolId = p.ID).GroupBy(Function(x) x.CoinCode)
            Dim spreadPending = _spreadBook.Where(Function(x) x.coinCode = bbr.Key AndAlso x.reserveId = p.ID) _
                .Select(Function(x) x.coinAmount) _
                .DefaultIfEmpty() _
                .Sum()

            Dim balanceRest = bbr.Sum(Function(x) x.BalanceRest) + spreadPending
            Dim mintedFiat = Await SafeGetAmountFromCoinAsync(bbr.Key, "USD", balanceRest)
            coinLiabilities.Add(New CoinLiability With {.Coin = bbr.Key, .MintedAmountCoin = balanceRest, .MintedAmountFiat = mintedFiat})
        Next

        Await PopulateAvailableFunds(p, coinLiabilities)

        Dim mintedAmountFiat = coinLiabilities.Sum(Function(x) x.MintedAmountFiat)
        Dim availableAmountFiat = coinLiabilities.Sum(Function(x) x.AvailableAmountFiat)

        Dim missingAmount = mintedAmountFiat - availableAmountFiat
        Dim msgStr = $"PoolId: {p.ID}, Minted: {mintedAmountFiat}, Available: {availableAmountFiat}, "
        If missingAmount < 0 Then msgStr &= $"ExcessAmount: {-missingAmount}" Else msgStr &= $"MissingAmount: {missingAmount}"

        Dim coinsStrs = Newtonsoft.Json.JsonConvert.SerializeObject(coinLiabilities)

        'Dim pl = ParametersList.Create("poolId", p.ID) _
        '    .Add("mintedAmountFiat", mintedAmountFiat) _
        '    .Add("availableAmountFiat", availableAmountFiat) _
        '    .Add("json", coinsStrs)
        'Await DB.ExecuteNonQueryAsync(CN, "spSaveLiabilityFundsReport", pl)

        If missingAmount > 0 Then
            Logger.Log("LiabilityFundsHandler", msgStr)
        Else
            Logger.Info("LiabilityFundsHandler", msgStr)
        End If
        Logger.Info("LiabilityFundsHandler", coinsStrs)
    End Function

    Private Async Function PopulateBinanceBalance(p As ReservePool, coinLiabilities As List(Of CoinLiability)) As Task
        If _binanceBalances Is Nothing Then
            _binanceBalances = Await GlobalStaffingCrypto.Crypto.ListBinanceBalancesV2()
        End If

        Dim allBalances = _binanceBalances.Accounts _
            .Where(Function(x) (Not x.PoolId.HasValue AndAlso p.ID = 1) OrElse If(x.PoolId, 0) = p.ID) _
            .SelectMany(Function(x) x.Balances) _
            .ToList()

        For Each curL In coinLiabilities
            Dim coinBalance = allBalances.Where(Function(x) String.Compare(x.Asset, curL.Coin, True) = 0) _
                .Select(Function(x) x.Balance) _
                .DefaultIfEmpty() _
                .Sum()
            curL.AvailableAmountCoin += coinBalance
            curL.AvailableAmountFiat += Await SafeGetAmountFromCoinAsync(curL.Coin, "USD", coinBalance)
        Next
    End Function

    'Private Async Function PopulateWyreBalance(coinLiabilities As List(Of CoinLiability)) As Task
    '    Dim wyreVariants = _wyreApiKeyService.GetAllChainVariants() _
    '        .GroupBy(Function(x) $"{x.ApiKey}_{x.ApiSecret}")

    '    For Each wvG In wyreVariants
    '        Dim apiKey = wvG.First()
    '        If String.IsNullOrEmpty(apiKey.ApiKey) Then Continue For

    '        Dim ma = Await GlobalStaffingCrypto.Crypto.GetWyreMasterAcc(CryptoExtDataHelper.CreateExtData(apiKey.ChainVariant))
    '        For Each af In ma.AvailableBalances
    '            Dim balanceFiat = Await CoinRates.GetAmountFromCoinAsync(af.Key, "USD", af.Value)

    '            Dim curL = coinLiabilities.FirstOrDefault(Function(x) x.Coin = af.Key)
    '            If curL Is Nothing Then
    '                curL = New CoinLiability With {.Coin = af.Key}
    '                coinLiabilities.Add(curL)
    '            End If

    '            curL.AvailableAmountCoin += af.Value
    '            curL.AvailableAmountFiat += balanceFiat
    '        Next
    '    Next
    'End Function

    Private Async Function PopulateAvailableFunds(p As ReservePool, coinLiabilities As List(Of CoinLiability)) As Task
        If Not ReservePoolMgr.IsWyrePool(p.ID) Then
            Await PopulateBinanceBalance(p, coinLiabilities)
        End If

        If ReservePoolMgr.IsWyrePool(p.ID) Then
            'Await PopulateWyreBalance(coinLiabilities)
            Return
        End If

        For Each curL In coinLiabilities
            Dim wallets = p.Wallets.Where(Function(x) x.coinCode = curL.Coin).ToList()
            If Not wallets.Any() Then Continue For

            Dim amountCoin = wallets.Sum(Function(x) x.Balance + x.PendingIncome)
            Dim amountFiat = Await SafeGetAmountFromCoinAsync(curL.Coin, "USD", amountCoin)

            curL.AvailableAmountCoin += amountCoin
            curL.AvailableAmountFiat += amountFiat
        Next
    End Function

    'Private Function GetLatestLiabilityReportDate() As Task(Of List(Of LiabilityReportInfo))
    '    Return DB.ExecuteListAsync(Of LiabilityReportInfo)(CN, "spGetLatestLiabilityReportDate", Nothing)
    'End Function

    Private Function GetLatestLiabilityReportDate() As LiabilityReportInfo
        Dim res = _cache.Get(Of LiabilityReportInfo)("LiabilityLastCheckDate")
        If res Is Nothing Then res = New LiabilityReportInfo()
        Return res
    End Function

    Private Sub SaveLiabilityReportDate()
        Dim r = New LiabilityReportInfo With {.Dt = DateTime.Now}
        _cache.Insert("LiabilityLastCheckDate", r, New CreatePolicy(2880), True, False)
    End Sub

    Private Async Function SafeGetAmountFromCoinAsync(coinCode As String, fiatCode As String, Amount As Decimal) As Task(Of Decimal)
        Try
            Return Await CoinRates.GetAmountFromCoinAsync(coinCode, fiatCode, Amount)
        Catch ex As Exception
            Return 0
        End Try
    End Function
End Class