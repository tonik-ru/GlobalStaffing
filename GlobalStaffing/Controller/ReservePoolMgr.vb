Imports System.Data.SqlClient
Imports System.Runtime.CompilerServices
Imports System.Threading.Tasks
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto.EthDTO
Imports RightSignatureApi.Model
Imports Soss.Client
Imports SumSub.Enums

Public Class ReservePoolMgr
    Private Shared sharedLock As New Object
    Private Shared _consolidationCustomerId As Integer
    Public Const CacheName As String = "globalStaffing_reserve"

    Private Shared cache As NamedCache = CacheFactory.GetCache(CacheName)
    Private Shared _jsCache As NamedCache = ServiceFactory.GetJsonCache()
    Private Shared preferredWallets As List(Of ReserveWallet)
    Private Shared preferredWalletsLoadDate As DateTime

    Const AnonymousReserve As Decimal = 0.005D
    Const OutputReserve As Decimal = 0.04D
    Const MinOutputReserve As Decimal = 0.02D

    Const wyrePoolId As Integer = 2
    Const DeFiPoolId As Integer = 3
    Const CustomerClosingPoolId As Integer = 4
    Const OKXPoolID As Integer = 7

    Private Shared tokenService As EtherTokenService = ServiceFactory.GetEtherTokenService()
    Private Shared _log As ILogger
    Private Shared rnd As Random = New Random()

    Shared Sub New()
        _log = ServiceFactory.TryGetService(Of ILogger)()
    End Sub

    Public Shared ReadOnly Property CN As SqlConnection
        Get
            Return New SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings("db").ConnectionString)
        End Get
    End Property

    Public Shared Function GetConsolidationCustomerId(Optional reserveId As Integer = 0) As Integer
        If _consolidationCustomerId = 0 Then
            Dim reader = New AppSettingsReader()
            _consolidationCustomerId = CInt(reader.GetValue("ConsolidationCustomerId", GetType(Integer)))
        End If
        Return _consolidationCustomerId
    End Function

    'this should be based on reserveId or themeId
    Public Shared Function GetConsolidationDestinationProfileID(Optional reserveId As Integer = 0) As Integer
        Dim reader = New AppSettingsReader()
        Dim dstProfileId = CInt(reader.GetValue("ConsolidationDestinationProfileID", GetType(Integer)))
        Return dstProfileId
    End Function

    '<Obsolete("no more reserves", False)>
    Public Shared Function LoadAsync() As Threading.Tasks.Task(Of List(Of GlobalStaffing.ReservePool))
        Return LoadReservePoolAsync(0)
        'Dim output As List(Of GlobalStaffing.ReservePool) = Nothing

        'Dim ds As DataSet = Await DB.ExecuteDSAsync(CN, "spGetReservePool", New SqlParameter() {New SqlParameter("@customerID", -1)}).ConfigureAwait(False)
        'ds.Relations.Add("Wallets", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("reserveID"))
        'ds.Relations.Add("ReserveRules", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("reserveId"))
        'ds.Relations.Add("ConsolidationRules", ds.Tables(2).Columns("id"), ds.Tables(3).Columns("customerReserveRuleId"))
        'output = ds.Tables(0).Select().Select(Function(x) New GlobalStaffing.ReservePool(x)).ToList

        'Return output
    End Function

    Public Shared Async Function GetBBMintedAmountRest(coinCode As String, network As String, poolId As Integer) As Task(Of BBRest)
        Dim cache = CacheFactory.GetCache(CacheName)
        Dim key = $"bbRests"
        Dim allBBRests = Await cache.GetOrAddWithPollingAsync(key, Function() LoadBBMintedAmountRests(), 1)
        Dim r = allBBRests.Where(Function(x) String.Compare(x.CoinCode, coinCode, True) = 0 AndAlso String.Compare(x.Network, network, True) = 0 AndAlso x.PoolId = poolId).FirstOrDefault()
        If r Is Nothing Then
            r = New BBRest()
        End If
        Return r
    End Function

    Public Shared Async Function LoadBBMintedAmountRests() As Task(Of List(Of BBRest))
        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spGetBBRestV3").ConfigureAwait(False)
        Dim r = dt.Select().Select(Function(x) New BBRest(x)).ToList()
        Return r
    End Function

    Public Shared Async Function LoadReservePoolAsync(id As Integer, Optional readLevel As Integer = 0) As Task(Of List(Of ReservePool))
        Dim ds = Await LoadReservePoolDSAsync(id, readLevel).ConfigureAwait(False)
        Dim output = ds.Tables(0).Select().Select(Function(x) New ReservePool(x)).ToList

        Return output
    End Function

    Public Shared Async Function LoadReservePoolDSAsync(id As Integer, Optional readLevel As Integer = 0) As Task(Of DataSet)
        Dim pList As New List(Of SqlParameter) From {
           New SqlParameter("@poolId", id)
           }
        If readLevel > 0 Then pList.Add(New SqlParameter("@readLevel", readLevel))
        Dim ds As DataSet = Await DB.ExecuteDSAsync(CN, "spGetReservePool", pList.ToArray).ConfigureAwait(False)
        ds.RemotingFormat = SerializationFormat.Binary
        If ds.Tables.Count > 1 Then
            ds.Relations.Add("Wallets", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("reserveID"))
            ds.Relations.Add("ReserveRules", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("reserveId"))
            ds.Relations.Add("ConsolidationRules", ds.Tables(2).Columns("id"), ds.Tables(3).Columns("customerReserveRuleId"))
        End If
        Return ds
    End Function

    Public Shared Async Function LoadReserveWalletAsync(id As Integer) As Task(Of ReserveWallet)
        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spGetReservePool", ParametersList.Create("walletID", id).ToArray()).ConfigureAwait(False)
        Dim output = dt.Select().Select(Function(x) New ReserveWallet(x)).FirstOrDefault()

        Return output
    End Function

    Public Shared Async Function GetReserveWalletAsync(id As Integer) As Task(Of ReserveWallet)
        Dim cache = CacheFactory.GetCache(CacheName)
        Dim key = $"reserveWallet-{id}"
        Dim r = Await cache.GetOrAddWithPollingAsync(key, Function() LoadReserveWalletAsync(id), 5)
        Return r
    End Function

    Public Shared Async Function LoadReservePoolByIdAsync(id As Integer, Optional readLevel As Integer = 0) As Task(Of ReservePool)
        Dim key = $"ReservePool_{id}_{readLevel}"
        Dim ds = Await cache.GetOrAddWithPollingAsync(key, Function() LoadReservePoolDSAsync(id, readLevel), 30, False).ConfigureAwait(False)
        Dim output = ds.Tables(0).Select().Select(Function(x) New ReservePool(x)).ToList()
        Return output.FirstOrDefault()
    End Function

    Public Shared Async Function ClearPoolCache(id As Integer, Optional readLevel As Integer = 0) As Task
        Dim key = $"ReservePool_{id}_{readLevel}"
        cache.Remove(key)
    End Function

    Public Shared Async Function LoadReservePoolByIdNoCacheAsync(id As Integer, Optional readLevel As Integer = 0) As Task(Of ReservePool)
        Dim r = Await LoadReservePoolAsync(id, readLevel).ConfigureAwait(False)
        Return r.FirstOrDefault()
    End Function

    Public Shared Async Function GetReservePoolSettlementRests(poolId As Integer) As Task(Of List(Of ReservePoolSettlementRest))
        Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetReservePoolSettlementRests", ParametersList.Create("reserveId", poolId).ToArray())
        Return ds.Tables(0).Select().Select(Function(x) New ReservePoolSettlementRest(x)).ToList()
    End Function

    Public Shared Function SettleReservePoolUsageFeeForTransaction(reserveId As Integer, documentId As Integer, fromCoin As CryptoCoin, toCoin As CryptoCoin, fromAmountCoin As Decimal, toAmountCoin As Decimal) As Task(Of ReservePoolUsageFee)
        Return SettleReservePoolUsageFeeV2(reserveId, eDocumentType.Transaction, documentId, fromCoin, toCoin, fromAmountCoin, toAmountCoin)
    End Function

    Public Shared Async Function SettleReservePoolUsageFee(reserveId As Integer, reserveWalletId As Integer, documentTypeId As Integer, documentId As Integer, amountCoin As Decimal) As Task(Of ReservePoolUsageFee)
        Dim pl = ParametersList.Create("reserveId", reserveId) _
            .Add("walletId", reserveWalletId) _
            .Add("documentTypeId", documentTypeId) _
            .Add("documentId", documentId) _
            .Add("amountCoin", amountCoin)
        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spSettleReservePoolUsageFee", pl.ToArray())
        Return dt.Select().Select(Function(x) New ReservePoolUsageFee(x)).First()
    End Function

    Public Shared Async Function SettleReservePoolUsageFeeV2(reserveId As Integer, documentTypeId As Integer, documentId As Integer, fromCoin As CryptoCoin, toCoin As CryptoCoin, fromAmountCoin As Decimal, toAmountCoin As Decimal) As Task(Of ReservePoolUsageFee)
        Dim fromToken = Await tokenService.ResolveEtherTokenAsync(fromCoin.CoinCode, fromCoin.Network).ConfigureAwait(False)
        Dim toToken = Await tokenService.ResolveEtherTokenAsync(toCoin.CoinCode, toCoin.Network).ConfigureAwait(False)

        If fromToken Is Nothing Then Throw New ApplicationException($"EtherToken not found: {fromCoin}")
        If toToken Is Nothing Then Throw New ApplicationException($"EtherToken not found: {toCoin}")

        Dim pl = ParametersList.Create("reserveId", reserveId) _
            .Add("fromTokenId", fromToken.Id) _
            .Add("toTokenId", toToken.Id) _
            .Add("documentTypeId", documentTypeId) _
            .Add("documentId", documentId) _
            .Add("fromAmountCoin", fromAmountCoin) _
            .Add("toAmountCoin", toAmountCoin)
        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spSettleReservePoolUsageFeeV2", pl.ToArray())
        Return dt.Select().Select(Function(x) New ReservePoolUsageFee(x)).First()
    End Function

    Public Shared Async Function EstimateReservePoolUsageFee(reserveId As Integer, reserveWalletId As Integer, amountCoin As Decimal) As Task(Of ReservePoolUsageFee)
        Dim pl = ParametersList.Create("reserveId", reserveId) _
                   .Add("walletId", reserveWalletId) _
                   .Add("amountCoin", amountCoin) _
                   .Add("@estimate", True)
        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spSettleReservePoolUsageFee", pl.ToArray())
        Return dt.Select().Select(Function(x) New ReservePoolUsageFee(x)).First()
    End Function

    Public Shared Async Function EstimateReservePoolUsageFeeV2(reserveId As Integer, fromCoin As CryptoCoin, toCoin As CryptoCoin, fromAmountCoin As Decimal, toAmountCoin As Decimal) As Task(Of ReservePoolUsageFee)
        Dim fromToken = Await tokenService.ResolveEtherTokenAsync(fromCoin.CoinCode, fromCoin.Network).ConfigureAwait(False)
        Dim toToken = Await tokenService.ResolveEtherTokenAsync(toCoin.CoinCode, toCoin.Network).ConfigureAwait(False)

        If fromToken Is Nothing OrElse toToken Is Nothing Then Return New ReservePoolUsageFee()

        Dim pl = ParametersList.Create("reserveId", reserveId) _
            .Add("fromTokenId", fromToken.Id) _
            .Add("toTokenId", toToken.Id) _
            .Add("fromAmountCoin", fromAmountCoin) _
            .Add("toAmountCoin", toAmountCoin) _
            .Add("estimate", True)
        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spSettleReservePoolUsageFeeV2", pl.ToArray())
        Return dt.Select().Select(Function(x) New ReservePoolUsageFee(x)).First()
    End Function


    '<Obsolete("no more reserves", False)>
    'Public Shared Async Function ReservePoolAsync_old(ID As Integer, CoinCode As String, network As String) As Threading.Tasks.Task(Of GlobalStaffing.ReservePool)
    '    Dim output As GlobalStaffing.ReservePool = Nothing

    '    Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

    '    Dim retryPull As Boolean = False

    '    Try
    '        cache.Insert("lockReserve-" & ID, sharedLock, New CreatePolicy(1), False, False)

    '        Dim querySpec As FilterCollection = New FilterCollection()
    '        querySpec(0) = New IndexValue(ID)
    '        If CoinCode <> "" Then
    '            querySpec(1) = New IndexValue(CoinCode.ToLower)
    '        End If
    '        querySpec.MatchOptions = MatchOptions.MatchAll

    '        output = New ReservePool With {.ID = ID}
    '        Dim result As ICollection = cache.Query(querySpec)
    '        For Each key As CachedObjectId In result
    '            Dim rw = CType(key.Value, ReserveWallet)
    '            If rw.network?.ToLower() = network.ToLower Then output.Wallets.Add(rw)
    '        Next

    '        If output.Wallets.Count = 0 Then
    '            Using CN
    '                Dim ds As DataSet = Await DB.ExecuteDSAsync(CN, "spGetReservePool", New SqlParameter() {New SqlParameter("@customerID", -1), New SqlParameter("@poolID", ID)}).ConfigureAwait(False)
    '                ds.Relations.Add("Wallets", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("reserveID"))
    '                output = ds.Tables(0).Select().Select(Function(x) New GlobalStaffing.ReservePool(x)).FirstOrDefault
    '            End Using

    '            For Each W As ReserveWallet In output.Wallets
    '                CacheWallet(W)
    '            Next
    '        End If

    '    Catch ex As Soss.Client.ObjectExistsException
    '        retryPull = True
    '    Catch ex As Exception
    '        Throw New Exception("Error getting ReservePool", ex)
    '    Finally
    '        If Not retryPull Then
    '            cache.Remove("lockReserve-" & ID)
    '        End If
    '    End Try

    '    If retryPull Then
    '        Await Threading.Tasks.Task.Delay(5000).ConfigureAwait(False)
    '        Return Await ReservePoolAsync_old(ID, CoinCode, network).ConfigureAwait(False)
    '    Else
    '        Return output
    '    End If

    'End Function

    Private Shared Async Function ReservePoolAsyncImp(ID As Integer, CoinCode As String, network As String) As Task(Of GlobalStaffing.ReservePool)
        Dim poolKey = $"reservePoolLoaded-{ID}"
        Dim forceReload = Not cache.Contains(poolKey)

        Dim output = New ReservePool With {.ID = ID}
        If Not forceReload Then
            Dim querySpec = New FilterCollection()
            querySpec(0) = New IndexValue(ID)
            If CoinCode <> "" Then
                querySpec(1) = New IndexValue(CoinCode.ToLower)
            End If
            querySpec.MatchOptions = MatchOptions.MatchAll

            Dim result = cache.Query(querySpec)
            For Each key As CachedObjectId In result
                Dim rw = CType(key.Value, ReserveWallet)
                If rw.network.ToLower = network.ToLower Then output.Wallets.Add(rw)
            Next
        End If

        Dim needLoadFromDb = forceReload OrElse output.Wallets.Count = 0

        If Not needLoadFromDb Then
            output.ReserveRules = GetReservePoolRules(output.ID)
            'if we dont have reserve pool rules in cache, force reload pool data from db
            If output.ReserveRules Is Nothing Then needLoadFromDb = True
        End If

        If needLoadFromDb Then
            output = Await LoadReservePoolByIdNoCacheAsync(ID)
            CacheReservePoolRules(output)

            cache.Insert(poolKey, True, New CreatePolicy(180, True), True, False)

            'Using CN
            '    Dim ds As DataSet = Await DB.ExecuteDSAsync(CN, "spGetReservePool", New SqlParameter() {New SqlParameter("@customerID", -1), New SqlParameter("@poolID", ID)}).ConfigureAwait(False)
            '    ds.Relations.Add("Wallets", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("reserveID"))
            '    ds.Relations.Add("ReserveRules", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("reserveId"))
            '    ds.Relations.Add("ConsolidationRules", ds.Tables(2).Columns("id"), ds.Tables(3).Columns("customerReserveRuleId"))
            '    output = ds.Tables(0).Select().Select(Function(x) New GlobalStaffing.ReservePool(x)).FirstOrDefault
            'End Using

            For Each W As ReserveWallet In output.Wallets
                CacheWallet(W)
            Next
        End If

        'filter only required coin and network
        output.Wallets = output.Wallets.Where(Function(x) x.coinCode.ToLower() = CoinCode.ToLower() AndAlso x.network.ToLower() = network.ToLower()).ToList()
        Return output
    End Function

    Private Shared Sub CacheReservePoolRules(pool As ReservePool)
        Dim key = $"ReservePoolRules-{pool.ID}"
        _jsCache.Insert(key, pool.ReserveRules, New CreatePolicy(1440, False), True, False)
    End Sub

    Private Shared Function GetReservePoolRules(poolId As Integer) As List(Of ReserveRule)
        Dim key = $"ReservePoolRules-{poolId}"
        Dim res = _jsCache.Get(Of List(Of ReserveRule))(key)
        Return res
    End Function

    Public Shared Async Function ReservePoolAsync(ID As Integer, CoinCode As String, network As String) As Threading.Tasks.Task(Of GlobalStaffing.ReservePool)
        Using Await cache.UseLockAsync($"lockReserve-{ID}", 100, 5000).ConfigureAwait(False)
            Dim res = Await ReservePoolAsyncImp(ID, CoinCode, network)
            Return res
        End Using
    End Function

    Public Shared Sub CacheWallet(W As ReserveWallet, <CallerFilePath> Optional CallerFilename As String = Nothing, <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = Nothing)
        Dim cache = CacheFactory.GetCache(CacheName)

        Dim key = $"reserveWallet-{W.ID}"

        cache.Insert(key, W, New CreatePolicy(1440, False), True, False)

        Dim metadata As New ObjectMetadata()
        metadata.IndexCollection(0) = New IndexValue(W.reserveID)
        metadata.IndexCollection(1) = New IndexValue(W.coinCode.ToLower())
        cache.SetMetadata(key, metadata, True)

        _log?.Info("ReservePoolMgr.CacheWallet", $"{W}, Block: {W.BalanceBlock}{Environment.NewLine}{vbTab}{CallerName} in {CallerFilename}:line {CallerLineNum}")
    End Sub

    Public Shared Async Function SetWalletBalanceV2(W As ReserveWallet, NewBalance As Decimal) As Task(Of Boolean)
        Dim cache = CacheFactory.GetCache(CacheName)
        'Using Await cache.UseLockAsync($"lockReserve-{W.reserveID}", 50, 5000).ConfigureAwait(False)
        W.WalletBalance = NewBalance

        CacheWallet(W)
        Return True
        'End Using
    End Function

    'Public Shared Async Function SetWalletBalance(W As ReserveWallet, NewBalance As Decimal) As Threading.Tasks.Task(Of Boolean)
    '    Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

    '    Dim retryPull As Boolean = False

    '    Try
    '        cache.Insert("lockReserve-" & W.reserveID, sharedLock, New CreatePolicy(1), False, False)

    '        W.WalletBalance = NewBalance

    '        CacheWallet(W)
    '    Catch ex As Soss.Client.ObjectExistsException
    '        retryPull = True
    '    Catch ex As Exception
    '        Throw New Exception("Error SetWalletBalance", ex)
    '    Finally
    '        If Not retryPull Then
    '            cache.Remove("lockReserve-" & W.reserveID)
    '        End If
    '    End Try

    '    If retryPull Then
    '        Await Threading.Tasks.Task.Delay(5000)
    '        Await SetWalletBalance(W, NewBalance)
    '    End If

    '    Return True

    'End Function

    '<Obsolete("no more reserves", False)>
    'Public Shared Function GetReserve(CoinCode As String, network As String, Amount As Decimal, MinAmount As Decimal, LockAmount As Boolean, ParentTransactionID As Integer) As List(Of ReserveAmount)
    '    Dim reserves As List(Of GlobalStaffing.ReserveAmount) = GetReserve(SessionBasket.CurrentVisitor.ActiveCustomer.ID,
    '                                                                                SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID, CoinCode, network, Amount, MinAmount, True, 0).GetAwaiter.GetResult

    '    Return reserves
    'End Function

    '<Obsolete("no more reserves", False)>
    'Public Shared Async Function GetReserve(CustomerID As Integer, PoolID As Integer, CoinCode As String, network As String, Amount As Decimal, MinAmount As Decimal, LockAmount As Boolean, ParentTransactionID As Integer) As Threading.Tasks.Task(Of List(Of ReserveAmount))
    '    Dim pool As ReservePool = Await ReservePoolAsync(PoolID, CoinCode, network).ConfigureAwait(False)
    '    Dim output As New List(Of ReserveAmount)

    '    If ParentTransactionID > 0 Then
    '        LockAmount = True
    '    End If

    '    output = Await CollectFunds(CoinCode, Amount, LockAmount, pool).ConfigureAwait(False)
    '    If output Is Nothing AndAlso Amount > MinAmount Then
    '        output = Await CollectFunds(CoinCode, MinAmount, LockAmount, pool).ConfigureAwait(False)
    '    End If
    '    If output Is Nothing Then
    '        Return Nothing
    '    End If


    '    If ParentTransactionID > 0 Then
    '        Await SaveReserveLock(CustomerID, ParentTransactionID, output).ConfigureAwait(False)
    '    ElseIf LockAmount Then
    '        ReserveLock(CustomerID, 0) = output
    '    End If

    '    Return output
    'End Function

    'Public Shared Async Function GetReserveV2(customerID As Integer, poolId As Integer, coinCode As String, network As String, amount As Decimal, minAmount As Decimal, lockAmount As Boolean, parentTransactionID As Integer, destinationProfileID As Integer) As Task(Of List(Of ReserveAmount))
    '    Dim cache = CacheFactory.GetCache(CacheName)
    '    Using cache.UseLock($"lockReserve-{poolId}", 10, 1000)
    '        Dim res = Await GetReserveV2Imp(customerID, poolId, coinCode, network, amount, minAmount, lockAmount, parentTransactionID, destinationProfileID)
    '        Return res
    '    End Using
    'End Function

    Private Shared Function SingleTxSpendsAllBalance(coin As CryptoCoin) As Boolean
        'do not use this feature for now
        Return False

        Return coin.isBtcBlockchain() OrElse
            coin.isDogeBlockchain() OrElse
            coin.isLtcBlockchain() OrElse
            coin.isBelBlockchain()
    End Function

    'TODO: we need some explicit attribute for reserve rules that are exclusions
    'for example, we don't care how much of total USDT we minted for TRX network reserves
    Public Shared Async Function ReserveAvailable(poolId As Integer, coin As CryptoCoin, amountCoin As Decimal, sourceCoin As CryptoCoin, Optional customer As Customer = Nothing) As Task(Of eReserveAvailability)
        If IsWyrePool(poolId) Then Return eReserveAvailability.NotAvailable
        If customer IsNot Nothing AndAlso customer.allowReserve = False Then Return eReserveAvailability.NotAvailable

        If coin.isEthBlockchain() AndAlso coin.CoinCode = "USDC" AndAlso amountCoin <= 500 Then Return eReserveAvailability.AvailableInSingleWallet
        Dim coinSpendsAll = SingleTxSpendsAllBalance(coin)

        Dim network = GetReserveProviderNetwork(coin, customer)
        Dim pool = Await ReservePoolAsyncImp(poolId, coin.CoinCode, network).ConfigureAwait(False)
        Dim mintedAmountCoin = 0D
        'here we need explicit attribute
        If True OrElse network <> CryptoCoin.NetworkTron Then
            Dim mintedAmount = Await GetBBMintedAmountRest(coin.CoinCode, coin.Network, poolId).ConfigureAwait(False)
            mintedAmountCoin = Math.Max(0D, mintedAmount.BalanceRest)
        End If

        Dim poolWallets = pool.Wallets.Where(Function(x) x.DeFi = False AndAlso x.coinCode.ToLower() = coin.CoinCode.ToLower() AndAlso x.network.ToLower() = network.ToLower())
        Dim totalAvailableAmount = poolWallets.Select(Function(x) x.Balance).DefaultIfEmpty().Sum() - mintedAmountCoin
        Dim maxAvailable = poolWallets.Select(Function(x) If(coinSpendsAll AndAlso x.PendingBalance > 0, 0, x.Balance)).DefaultIfEmpty().Max()
        Dim biggestWallet = poolWallets.FirstOrDefault(Function(x) x.Balance = maxAvailable)
        Dim reserveRule = pool.ReserveRules.FirstOrDefault(Function(x) String.Compare(x.CoinCode, coin.CoinCode, True) = 0 AndAlso String.Compare(x.Network, coin.Network, True) = 0)
        Dim replenishmentAmount = If(reserveRule IsNot Nothing, reserveRule.TargetBalanceCoin, 0D)

        'here we get a rule for source coin
        'if we dont have consolidation rule, this means we can't use reserve
        Dim sourceCoinReserveRule = pool.ReserveRules.FirstOrDefault(Function(x) String.Compare(x.CoinCode, sourceCoin.CoinCode, True) = 0 AndAlso String.Compare(x.Network, sourceCoin.Network, True) = 0)
        Dim sourceReplenishmentAmount = If(sourceCoinReserveRule IsNot Nothing, sourceCoinReserveRule.TargetBalanceCoin, 0D)
        Dim ignoreSourceRule = coin.isStableCoin() AndAlso sourceCoin.isStableCoin()

        Dim sourceAmount = Await CoinRates.ConvertAmountAsync(coin.CoinCode, sourceCoin.CoinCode, amountCoin).ConfigureAwait(False)

        Dim availableInSingleWallet = maxAvailable >= amountCoin

        If coin.isTronBlockchain() AndAlso Not availableInSingleWallet Then
            _log?.Info($"ReservePoolMgr.ReserveAvailable", $"Reserve not available in single wallet. Requested: {amountCoin}, BestWallet: {biggestWallet}")
        End If

        If (totalAvailableAmount < amountCoin AndAlso replenishmentAmount < amountCoin) OrElse (sourceReplenishmentAmount < sourceAmount AndAlso Not ignoreSourceRule) Then
            Return eReserveAvailability.NotAvailable
        ElseIf availableInSingleWallet Then
            Return eReserveAvailability.AvailableInSingleWallet
        Else
            Return eReserveAvailability.AvailableWithConsolidation
        End If
    End Function

    'do we need this? or we should use ReserveAvailable instead?
    Public Shared Async Function GetEstimatedReserve(poolId As Integer, coinCode As String, network As String, amountUsd As Decimal, transferSpeed As eTransferSpeed, Optional customer As Customer = Nothing) As Task(Of ReserveAmount)
        Dim coin = New CryptoCoin() With {.Network = network}
        Dim network2 = GetReserveProviderNetwork(coin, customer)
        Dim amount = Await CoinRates.GetAmountFromFiatAsync(coinCode, "USDC", amountUsd)
        Dim r = Await GetReserveV2(0, poolId, coinCode, network2, amount, amount, False, 0, 0, False)
        Return r.FirstOrDefault()
    End Function

    Public Shared Async Function GetReserveV2(customerID As Integer, poolId As Integer, coinCode As String, network As String, amount As Decimal, minAmount As Decimal, lockAmount As Boolean, parentTransactionID As Integer, destinationProfileID As Integer, Optional forceConsolidation As Boolean = False) As Task(Of List(Of ReserveAmount))
        Dim collectedAmount As Decimal = 0
        If poolId = 2 Then Return New List(Of ReserveAmount)
        Dim coin = Await CryptoCoinService.Instance.ResolveCoinAsync(coinCode, network).ConfigureAwait(False)
        Dim coinSpendsAll = SingleTxSpendsAllBalance(coin)

        Dim cache = CacheFactory.GetCache(CacheName)
        Using Await cache.UseLockAsync($"lockReserve-{poolId}", 10, 1000).ConfigureAwait(False)
            'we dont want second lock here
            Dim pool = Await ReservePoolAsyncImp(poolId, coinCode, network).ConfigureAwait(False)
            Dim consolidationWallet = GetPoolConsolidationWallet(pool, coinCode, network)
            If consolidationWallet Is Nothing Then
                If Not lockAmount Then Return New List(Of ReserveAmount)()
                Throw New Exception("Reserve is not available")
            End If
            'get wallet reserve
            Dim walletReserve = GetWalletReserveForTransaction(parentTransactionID)
            Dim otherReserves = GetReserveConversionTasks().Where(Function(x) x.RequestTransactionId <> parentTransactionID) _
                .GroupBy(Function(x) x.WalletId, Function(y) y, Function(a, b) New With {.WalletId = a, .SumReserve = b.Sum(Function(y) y.AmountCoin)}) _
                .ToDictionary(Function(x) x.WalletId)
            Dim getReserve = Function(x As Integer)
                                 If walletReserve IsNot Nothing AndAlso walletReserve.IsFinished = True Then Return 0
                                 If Not otherReserves.ContainsKey(x) Then Return 0
                                 Return otherReserves(x).SumReserve
                             End Function

            'if we have some reserve for this tx, check only this wallet
            'this should be consolidation wallet, but lets make this more generic
            Dim w = pool.Wallets.Where(Function(x) x.coinCode.ToLower() = coinCode.ToLower() AndAlso x.network.ToLower() = network.ToLower()) _
                .Where(Function(x) x.DeFi = False) _
                .Where(Function(x) walletReserve Is Nothing OrElse x.ID = walletReserve.WalletId) _
                .Where(Function(x) If(coinSpendsAll AndAlso x.PendingBalance > 0, 0, x.Balance) - getReserve(x.ID) >= amount) _
                .OrderByDescending(Function(x) x.Preferred) _
                .ThenByDescending(Function(x) x.Balance) _
                .FirstOrDefault()

            'this is for estimation
            If Not lockAmount AndAlso (Not forceConsolidation OrElse w IsNot Nothing) Then
                If w Is Nothing Then Return New List(Of ReserveAmount)()
                Return New List(Of ReserveAmount) From {New ReserveAmount With {.Amount = amount, .Wallet = w}}
            End If

            If lockAmount AndAlso w IsNot Nothing Then
                Dim a = New ReserveAmount With
{
                    .Amount = amount,
                    .Wallet = w
                }

                w.PendingBalance += amount
                CacheWallet(w)
                Dim res = Await SaveReserveLock(customerID, parentTransactionID, New List(Of ReserveAmount) From {a})

                'Dim token = Await tokenService.ResolveEtherTokenAsync(coinCode, network)
                RemoveReserveConversionTask(parentTransactionID)

                If coin.isTronBlockchain() Then
                    Dim idsStr = String.Join(",", res.Select(Function(x) x.Transaction.id))
                    _log?.Info("ReservePoolMgr.GetReserveV2", $"Reserve issued. Wallet: {w}, Amount: {amount}, RTIds: {idsStr}")
                End If
                Return res
            End If
        End Using

        'we dont have enough reserves. let's check default wallet (USDC@ETH)
        'Await CreateReserveConversionTask(pool, coinCode, network, amount, minAmount, parentTransactionID, destinationProfileID)


        If forceConsolidation Then
            Await ForceRunReserveHandler(poolId, coinCode, network, amount, parentTransactionID)
        End If
        Throw New ReserveNotReadyException()

    End Function
    Public Shared Async Function GetReserveV3(T As Transaction, poolId As Integer, coin As CryptoCoin, amount As Decimal, lockAmount As Boolean, Optional forceConsolidation As Boolean = False) As Task(Of List(Of ReserveAmount))
        Dim collectedAmount As Decimal = 0
        If poolId = 2 Then Return New List(Of ReserveAmount)
        'Dim coin = Await CryptoCoinService.Instance.ResolveCoinAsync(coinCode, Network).ConfigureAwait(False)
        Dim coinSpendsAll = SingleTxSpendsAllBalance(coin)

        Dim cache = CacheFactory.GetCache(CacheName)
        Using Await cache.UseLockAsync($"lockReserve-{poolId}", 10, 1000).ConfigureAwait(False)
            'we dont want second lock here
            Dim pool = Await ReservePoolAsyncImp(poolId, coin.CoinCode, coin.Network).ConfigureAwait(False)
            Dim consolidationWallet = GetPoolConsolidationWallet(pool, coin.CoinCode, coin.Network)
            If consolidationWallet Is Nothing Then
                If Not lockAmount Then Return New List(Of ReserveAmount)()
                Throw New Exception("Reserve is not available")
            End If
            'get wallet reserve
            Dim walletReserve = GetWalletReserveForTransaction(T.id)
            Dim otherReserves = GetReserveConversionTasks().Where(Function(x) x.RequestTransactionId <> T.id) _
                .GroupBy(Function(x) x.WalletId, Function(y) y, Function(a, b) New With {.WalletId = a, .SumReserve = b.Sum(Function(y) y.AmountCoin)}) _
                .ToDictionary(Function(x) x.WalletId)
            Dim getReserve = Function(x As Integer)
                                 If walletReserve IsNot Nothing AndAlso walletReserve.IsFinished = True Then Return 0
                                 If Not otherReserves.ContainsKey(x) Then Return 0
                                 Return otherReserves(x).SumReserve
                             End Function

            'if we have some reserve for this tx, check only this wallet
            'this should be consolidation wallet, but lets make this more generic
            Dim w = pool.Wallets.Where(Function(x) x.coinCode.ToLower() = coin.CoinCode.ToLower() AndAlso x.network.ToLower() = coin.Network.ToLower()) _
                .Where(Function(x) x.DeFi = False) _
                .Where(Function(x) walletReserve Is Nothing OrElse x.ID = walletReserve.WalletId) _
                .Where(Function(x) If(coinSpendsAll AndAlso x.PendingBalance > 0, 0, x.Balance) - getReserve(x.ID) >= amount) _
                .OrderBy(Function(x) If(x.address.ToLower = T.fromAddress, 0, 1)) _
                .ThenByDescending(Function(x) x.Preferred) _
                .ThenByDescending(Function(x) x.Balance) _
                .FirstOrDefault()

            'this is for estimation
            If Not lockAmount AndAlso (Not forceConsolidation OrElse w IsNot Nothing) Then
                If w Is Nothing Then Return New List(Of ReserveAmount)()
                Return New List(Of ReserveAmount) From {New ReserveAmount With {.Amount = amount, .Wallet = w}}
            End If

            If lockAmount AndAlso w IsNot Nothing Then
                Dim a = New ReserveAmount With
{
                    .Amount = amount,
                    .Wallet = w
                }

                w.PendingBalance += amount
                CacheWallet(w)
                Dim res = Await SaveReserveLock(T.CustomerID, T.id, New List(Of ReserveAmount) From {a})

                'Dim token = Await tokenService.ResolveEtherTokenAsync(coinCode, network)
                RemoveReserveConversionTask(T.id)

                If coin.isTronBlockchain() Then
                    Dim idsStr = String.Join(",", res.Select(Function(x) x.Transaction.id))
                    _log?.Info("ReservePoolMgr.GetReserveV2", $"Reserve issued. Wallet: {w}, Amount: {amount}, RTIds: {idsStr}")
                End If
                Return res
            End If
        End Using

        'we dont have enough reserves. let's check default wallet (USDC@ETH)
        'Await CreateReserveConversionTask(pool, coinCode, network, amount, minAmount, parentTransactionID, destinationProfileID)


        If forceConsolidation Then
            Await ForceRunReserveHandler(poolId, coin.CoinCode, coin.Network, amount, T.id)
        End If
        Throw New ReserveNotReadyException()

    End Function

    Public Shared Async Function GetDefaultReserveWallet(poolId As Integer) As Task(Of ReserveWallet)
        'do not pass pool here. it may contain incomplete wallets data
        Dim pool = Await ReservePoolAsync(poolId, "USDC", "ETH")
        Dim mainUsdcWallet = pool.Wallets.Where(Function(x) x.Preferred > 0 AndAlso x.coinCode.ToLower() = "usdc" AndAlso x.network.ToLower() = "eth") _
           .OrderBy(Function(x) x.ID) _
           .FirstOrDefault()
        Return mainUsdcWallet
    End Function

    Public Shared Function GetDefaultReserveWallet(pool As ReservePool) As ReserveWallet
        Dim preferredWallets = pool.Wallets.Where(Function(x) x.Preferred > 0 AndAlso x.coinCode.ToLower() = "usdc" AndAlso x.network.ToLower() = "eth").ToList()
        Dim idx = rnd.Next(preferredWallets.Count)
        Dim mainUsdcWallet = preferredWallets _
            .OrderBy(Function(x) x.ID) _
            .Skip(idx) _
            .FirstOrDefault()
        Return mainUsdcWallet
    End Function

    Public Shared Function GetPoolConsolidationWallet(pool As ReservePool, coinCode As String, network As String) As ReserveWallet
        Dim preferredWallets = pool.Wallets.Where(Function(x) x.Preferred > 0 AndAlso x.coinCode.ToLower() = coinCode.ToLower() AndAlso x.network.ToLower() = network.ToLower()).ToList()
        Dim idx = rnd.Next(preferredWallets.Count)
        Dim consolidationWallet = preferredWallets _
            .OrderBy(Function(x) x.ID) _
            .Skip(idx) _
            .FirstOrDefault()
        Return consolidationWallet
    End Function

    Public Shared Async Function ForceRunReserveHandler(poolId As Integer, coinCode As String, network As String, amountCoin As Decimal, txId As Integer) As Task(Of Boolean)
        Dim cache = CacheFactory.GetCache(CacheName)
        Dim token = Await ServiceFactory.GetEtherTokenService().ResolveEtherTokenAsync(coinCode, network).ConfigureAwait(False)
        Dim key = $"Pool_Conversion_Request-{txId}"

        Using Await cache.UseLockAsync($"lock-{key}", 100, 5000).ConfigureAwait(False)
            If cache.Contains(key) Then Return False

            _log?.Info("ForceRunReserveHandler", $"{coinCode}@{network} txid: {txId}, amount: {amountCoin}")
            Dim rca = New ReserveConversionAmount With
            {
                .TokenId = token.Id,
                .AmountCoin = amountCoin,
                .PoolId = poolId,
                .RequestTransactionId = txId,
                .CreateDate = DateTime.Now
            }

            SaveReserveConversionTask(rca)
            Return True
        End Using
    End Function

    'Private Shared Async Function CreateReserveConversionTask(pool As ReservePool, coinCode As String, network As String, amount As Decimal, minAmount As Decimal, parentTransactionID As Integer, destinationProfileID As Integer) As Task
    '    Dim cache = CacheFactory.GetCache(CacheName)

    '    Dim mainUsdcWallet = Await GetDefaultReserveWallet(pool.ID)

    '    If mainUsdcWallet Is Nothing Then
    '        Throw New ApplicationException($"Main USDC wallet not found for PoolId {pool.ID}")
    '    End If

    '    Using cache.UseLock($"lockReserve-{pool.ID}", 10, 1000)
    '        Dim amountFiat = Await CoinRates.GetAmountFromCoinAsync(coinCode, "USD", amount) * 1.05
    '        Dim walletBalanceUsd = Await CoinRates.GetAmountFromCoinAsync(mainUsdcWallet.coinCode, "USD", mainUsdcWallet.Balance)
    '        If walletBalanceUsd < amountFiat Then
    '            SessionBasket.CurrentTheme("").SendAdminAlert("Reserves depleted", $"Not enough reserves in Main USDC wallet. BalanceUSD: {walletBalanceUsd}, Required: {amountFiat}")

    '            Throw New ApplicationException($"Not enough funds in main USDC wallet. BalanceUSD: {walletBalanceUsd}, Required: {amountFiat}")
    '        End If

    '        Dim amountSrcCoin = Await CoinRates.GetAmountFromFiatAsync(mainUsdcWallet.coinCode, "USD", amountFiat)

    '        If Not ForceRunReserveHandler(pool.ID, coinCode, network, amount * 1.2, 0) Then Return

    '        mainUsdcWallet.PendingBalance += amountSrcCoin
    '        CacheWallet(mainUsdcWallet)
    '    End Using
    'End Function

    Public Shared Function GetReserveConversionTasks() As List(Of ReserveConversionAmount)
        Dim res = New List(Of ReserveConversionAmount)()

        Dim cache = CacheFactory.GetCache(CacheName)
        Dim qs = New FilterCollection()
        qs(0) = New IndexValue("Pool_Conversion_Request")
        qs.MatchOptions = MatchOptions.MatchAll

        Dim pendingConvRequest = cache.Query(qs)
        For Each key As CachedObjectId In pendingConvRequest
            Dim pca = CType(key.Value, ReserveConversionAmount)
            res.Add(pca)
        Next
        Return res
    End Function

    Public Shared Sub RemoveReserveConversionTask(requestTransactionId As Integer)
        Dim key = $"Pool_Conversion_Request-{requestTransactionId}"
        Dim cache = CacheFactory.GetCache(CacheName)
        cache.Remove(key)
    End Sub

    Public Shared Sub SaveReserveConversionTask(rt As ReserveConversionAmount)
        Dim cache = CacheFactory.GetCache(CacheName)
        Dim key = $"Pool_Conversion_Request-{rt.RequestTransactionId}"

        cache.Insert(key, rt, New CreatePolicy(60, True), True, False)

        Dim metadata = New ObjectMetadata()
        metadata.IndexCollection(0) = New IndexValue("Pool_Conversion_Request")
        cache.SetMetadata(key, metadata, True)
    End Sub

    Public Shared Function GetWalletReserveForTransaction(txId As Integer) As ReserveConversionAmount
        Dim key = $"Pool_Conversion_Request-{txId}"
        Dim res = TryCast(cache.Retrieve(key, False), ReserveConversionAmount)
        Return res
    End Function

    'Private Shared Async Function CollectFunds(CoinCode As String, Amount As Decimal, LockAmount As Boolean, pool As ReservePool, Optional StackLevel As Integer = 1) As Threading.Tasks.Task(Of List(Of ReserveAmount))
    '    Dim output As New List(Of ReserveAmount)
    '    Dim collectedAmount As Decimal = 0
    '    Dim retryPull As Boolean = False

    '    Try
    '        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
    '        cache.Insert("lockReserve-" & pool.ID, sharedLock, New CreatePolicy(1), False, False)

    '        Try
    '            Dim z = pool.Wallets.FirstOrDefault(Function(x) x.coinCode.ToLower = CoinCode.ToLower AndAlso x.Balance >= Amount)
    '            If z Is Nothing Then
    '                For Each w As ReserveWallet In pool.Wallets.Where(Function(x) x.coinCode.ToLower = CoinCode.ToLower AndAlso x.Balance > 0).OrderBy(Function(x) x.Balance)
    '                    If collectedAmount + w.Balance > Amount Then
    '                        Dim needed As Decimal = Amount - collectedAmount
    '                        collectedAmount += needed
    '                        output.Add(New ReserveAmount With {.Amount = needed, .Wallet = w})
    '                        If LockAmount Then
    '                            w.PendingBalance += needed
    '                        End If
    '                    Else
    '                        collectedAmount += w.Balance
    '                        output.Add(New ReserveAmount With {.Amount = w.Balance, .Wallet = w})
    '                        If LockAmount Then
    '                            w.PendingBalance += w.Balance
    '                        End If
    '                    End If

    '                    If collectedAmount >= Amount Then
    '                        Exit For
    '                    End If
    '                Next

    '                If collectedAmount < Amount Then
    '                    If LockAmount Then
    '                        For Each A As ReserveAmount In output
    '                            A.Wallet.PendingBalance -= A.Amount
    '                        Next
    '                    End If
    '                    Return Nothing
    '                Else
    '                    If LockAmount Then
    '                        For Each A As ReserveAmount In output
    '                            CacheWallet(A.Wallet)
    '                        Next
    '                    End If
    '                End If
    '            Else
    '                If LockAmount Then
    '                    z.PendingBalance += Amount
    '                    CacheWallet(z)
    '                End If

    '                output.Add(New ReserveAmount With {.Amount = Amount, .Wallet = z})
    '            End If
    '        Catch ex As Exception
    '            Throw New Exception("CollectFunds Error", ex)
    '        Finally
    '            cache.Remove("lockReserve-" & pool.ID)
    '        End Try
    '    Catch ex As Soss.Client.ObjectExistsException
    '        retryPull = True
    '    Catch ex As Exception
    '        Throw
    '    End Try

    '    If retryPull Then
    '        If StackLevel > 80 Then
    '            Throw New Exception("CollectFunds unsuccessful after 80 tries")
    '        End If

    '        Await Threading.Tasks.Task.Delay(5000)
    '        Return Await CollectFunds(CoinCode, Amount, LockAmount, pool, StackLevel + 1).ConfigureAwait(False)
    '    Else
    '        Return output
    '    End If

    'End Function

    Public Shared Async Function GetReserveTransactions(ParentTransactionID As Integer) As Threading.Tasks.Task(Of List(Of ReserveTransaction))
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@parentTransactionID", ParentTransactionID))
        Dim dt = Await DB.ExecuteDTAsync(CN, "spGetReserveTransaction", pList.ToArray).ConfigureAwait(False)
        pList.Clear()
        Dim txList = dt.Select.Select(Function(x) New ReserveTransaction(x)).ToList

        Return txList
    End Function

    Public Enum eReserveType As Integer
        None = 0
        NoReserve = 1
        Input = 2
        Output = 3
        InputEstimateFee = 4
    End Enum
    Public Shared ReadOnly Property ReserveType(ProfileType As eDestinationProfileType, TransactionType As eTransactionType, ToAddress As String, FromCoinCode As String, ToCoinCode As String, Anonymous As eAnonymousType, WithdrawExchangeID As Integer) As eReserveType
        Get
            Return eReserveType.None


            Dim isSkipReserve As Boolean = (ProfileType = eDestinationProfileType.Wallet OrElse ToAddress.StartsWith("card:") OrElse ToAddress.StartsWith("DebitCard:")) _
                                            AndAlso String.Compare(FromCoinCode, ToCoinCode, True) = 0 _
                                            AndAlso Anonymous = eAnonymousType.None


            If isSkipReserve Then
                If ToAddress.StartsWith("card:Mastercard") Then
                    Return eReserveType.InputEstimateFee
                Else
                    Return eReserveType.NoReserve
                End If
            ElseIf Anonymous = eAnonymousType.None AndAlso WithdrawExchangeID > 0 Then
                Return eReserveType.InputEstimateFee
            ElseIf Anonymous <> eAnonymousType.None OrElse TransactionType = eTransactionType.Transfer OrElse WithdrawExchangeID > 0 OrElse ToCoinCode.ToLower = "btc" Then
                Return eReserveType.Input
            Else
                Return eReserveType.Output
            End If
        End Get
    End Property

    <Obsolete("no more reserves", False)>
    Public Shared Function CalculateReserveAmount(FiatAmount As Decimal, FiatCode As String, Fees As Decimal, ProfileType As eDestinationProfileType, TransactionType As eTransactionType, ToAddress As String, FromCoin As CryptoCoin, ToCoin As CryptoCoin, Anonymous As eAnonymousType, WithdrawExchangeID As Integer) As DataItem

        'Dim isSkipReserve As Boolean = (ProfileType = eDestinationProfileType.BitPay OrElse ToAddress.StartsWith("card:") OrElse ToAddress.StartsWith("DebitCard:")) AndAlso String.Compare(FromCoinCode, ToCoinCode, True) = 0 AndAlso Not Anonymous

        Dim type As eReserveType = ReserveType(ProfileType, TransactionType, ToAddress, FromCoin.CoinCode, ToCoin.CoinCode, Anonymous, WithdrawExchangeID)
        Select Case type
            Case eReserveType.NoReserve
                Return New DataItem With {.ID = FromCoin.CoinCode, .Value = 0, .Value2 = 0, .Value3 = type.ToString}
            Case eReserveType.InputEstimateFee
                Dim reserveAmount As Decimal = Fees
                Dim reserveAmountCoin = GlobalStaffing.CoinRates.GetAmountFromFiatAsync(FromCoin.CoinCode, FiatCode, reserveAmount).GetAwaiter.GetResult

                If FromCoin.isStableCoin Then
                    reserveAmountCoin = Math.Ceiling(reserveAmountCoin)
                End If

                Return New DataItem With {.ID = FromCoin.CoinCode, .Value = reserveAmountCoin, .Value2 = reserveAmount, .Value3 = reserveAmountCoin, .Value4 = type.ToString}
            Case eReserveType.Input
                Dim reserveAmount As Decimal = FiatAmount * AnonymousReserve + Fees
                If reserveAmount < 10 Then reserveAmount = 10
                Dim reserveAmountCoin = GlobalStaffing.CoinRates.GetAmountFromFiatAsync(FromCoin.CoinCode, FiatCode, reserveAmount).GetAwaiter.GetResult

                If FromCoin.isStableCoin Then
                    reserveAmountCoin = Math.Ceiling(reserveAmountCoin)
                End If

                Return New DataItem With {.ID = FromCoin.CoinCode, .Value = reserveAmountCoin, .Value2 = reserveAmount, .Value3 = reserveAmountCoin, .Value4 = type.ToString}

            Case eReserveType.Output
                Dim reserveAmount As Decimal = FiatAmount + Math.Max(10, OutputReserve * Fees)
                Dim minReserve As Decimal = FiatAmount * MinOutputReserve

                If reserveAmount < 7 Then
                    reserveAmount = 7
                End If
                If minReserve < 7 Then
                    minReserve = 7
                End If

                Dim reserveAmountCoin = GlobalStaffing.CoinRates.GetAmountFromFiatAsync(ToCoin.CoinCode, FiatCode, reserveAmount).GetAwaiter.GetResult
                Dim minReserveAmountCoin = GlobalStaffing.CoinRates.GetAmountFromFiatAsync(ToCoin.CoinCode, FiatCode, minReserve).GetAwaiter.GetResult
                If ToCoin.isStableCoin Then
                    reserveAmountCoin = Math.Ceiling(reserveAmountCoin)
                    minReserveAmountCoin = Math.Ceiling(minReserveAmountCoin)
                Else
                    reserveAmountCoin = Math.Round(reserveAmountCoin, 8)
                    minReserveAmountCoin = Math.Round(minReserveAmountCoin, 8)
                End If



                Return New DataItem With {.ID = ToCoin.CoinCode, .Value = reserveAmountCoin, .Value2 = reserveAmount, .Value3 = minReserveAmountCoin, .Value4 = type.ToString}

            Case Else
                Return New DataItem With {.ID = FromCoin.CoinCode, .Value = 0, .Value2 = 0, .Value3 = 0, .Value4 = type.ToString}
        End Select
    End Function

    <Obsolete("no more reserves", False)>
    Public Shared Function SaveReserveLock(ParentTransactionID As Integer, Amounts As List(Of ReserveAmount)) As List(Of ReserveAmount)
        Return SaveReserveLock(SessionBasket.CurrentVisitor.ActiveCustomer.ID,
                                ParentTransactionID,
                                Amounts).GetAwaiter.GetResult
    End Function

    '<Obsolete("no more reserves", False)>
    Public Shared Async Function SaveReserveLock(CustomerID As Integer, ParentTransactionID As Integer, Amounts As List(Of ReserveAmount)) As Threading.Tasks.Task(Of List(Of ReserveAmount))
        For Each A As ReserveAmount In Amounts
            Dim rt As New ReserveTransaction
            rt.customerID = CustomerID
            rt.reserveWalletID = A.Wallet.ID
            rt.parentTransactionID = ParentTransactionID
            rt.fromWallet = A.Wallet.address
            rt.coinCode = A.Wallet.coinCode
            rt.amount = A.Amount
            rt.confirmStatus = eTransactionStatus.Unknown

            A.Transaction = rt
            Dim DT = Await rt.SaveAsync(CN).ConfigureAwait(False)
        Next

        Return Amounts
    End Function

    <Obsolete("no more reserves", False)>
    Public Shared Property ReserveLock(CustomerID As Integer, PoolID As Integer) As List(Of ReserveAmount)
        Get
            Dim key As String = "ReservePoolsLock" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Dim output As List(Of ReserveAmount)

            output = TryCast(cache.Retrieve(key, False), List(Of ReserveAmount))
            Return output
        End Get
        Set(value As List(Of ReserveAmount))
            Dim key As String = "ReservePoolsLock" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(20, True), True, False)

                Dim metadata As New ObjectMetadata()
                metadata.IndexCollection(0) = New IndexValue(PoolID)
                cache.SetMetadata(key, metadata, True)
            End If
        End Set
    End Property

    Public Shared Async Function RefreshWalletBalance(w As ReserveWallet, coin As CryptoCoin) As Task
        If coin Is Nothing Then Return

        Dim blockNumber = Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(coin).ConfigureAwait(False)
        Dim newBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(w.address, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))

        Await SaveWalletBalance(w, newBalance, blockNumber)
    End Function

    Public Shared Async Function SaveWalletBalance(w As ReserveWallet, newBalance As Decimal, Optional balanceBlock As ULong = 0) As Task
        Dim pl = ParametersList.Create("id", w.ID) _
                .Add("balance", newBalance) _
                .Add("balanceLastcheck", DateTime.Now)
        If balanceBlock > 0 Then pl.Add("balanceBlock", CLng(balanceBlock))

        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spSaveCustomerReserveWallet", pl.ToArray()).ConfigureAwait(False)
        Dim w2 = dt.Select().Select(Function(x) New ReserveWallet(x)).FirstOrDefault()
        Await ReservePoolMgr.SetWalletBalanceV2(w2, newBalance).ConfigureAwait(False)
    End Function

    Public Shared Function GetReserveProviderNetwork(coin As CryptoCoin, customer As Customer) As String
        If IsWyreReserveNeeded(customer) Then Return CryptoCoin.NetworkWyre
        Return coin.Network
    End Function

    Public Shared Function GetReserveProvider(customer As Customer) As eNetworkProvider
        If IsWyreReserveNeeded(customer) Then
            Return eNetworkProvider.Wyre
        Else
            Return eNetworkProvider.Blockchain
        End If
    End Function

    Public Shared Function IsWyreReserveNeeded(customer As Customer) As Boolean
        If customer Is Nothing Then Return False
        Return customer.ReserveID = GetWyrePoolId()
    End Function

    Public Shared Function IsWyreReserveNeeded(customerApp As CustomerApp) As Boolean
        Return customerApp.Provider = eNetworkProvider.Wyre
    End Function

    Public Shared Function GetMasterWyreExchangeAcc(themeURL As String) As ExchangeService.ExchangeAccountAuth
        Dim Theme = SessionBasket.CurrentTheme(themeURL)
        Dim apiKey As String = Theme.masterWyreApiKey
        Dim apiSecret As String = Theme.masterWyreApiSecret

        Dim acc = New ExchangeService.ExchangeAccountAuth With
        {
            .Credentials = New ExchangeService.ExchangeApi() With
            {
                .ApiKey = apiKey,
                .ApiSecret = apiSecret
            },
            .Exchange = ExchangeService.Exchange.SendWyre,
            .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified
        }
        Return acc
    End Function

    Public Shared Function IsWyrePool(poolId As Integer) As Boolean
        Return poolId = GetWyrePoolId()
    End Function

    Public Shared Function GetWyrePoolId() As Integer
        Return wyrePoolId
    End Function

    Public Shared Function GetDeFiPoolId() As Integer
        Return DeFiPoolId
    End Function
    Public Shared Function GetOKXPoolID() As Integer
        Return OKXPoolId
    End Function
    Public Shared Function GetCustomerClosingPoolId() As Integer
        Return CustomerClosingPoolId
    End Function

    Public Shared Async Function IsPreferredReserveWalletAddress(address As String) As Task(Of Boolean)
        Dim wallets = Await GetPreferredWallets().ConfigureAwait(False)
        Return wallets.Any(Function(x) String.Compare(x.address, address, True) = 0)
    End Function

    Public Shared Async Function GetPreferredPoolWallet(poolId As Integer, coinCode As String, network As String) As Task(Of ReserveWallet)
        Dim allWallets = Await GetPreferredWallets().ConfigureAwait(False)
        Dim poolWallets = allWallets.Where(Function(x) x.reserveID = poolId AndAlso x.coinCode = coinCode AndAlso x.network = network).ToList()
        Dim idx = rnd.Next(poolWallets.Count)
        Dim consolidationWallet = poolWallets _
            .Skip(idx) _
            .FirstOrDefault()
        Return consolidationWallet
    End Function

    Private Shared Async Function GetPreferredWallets() As Task(Of List(Of ReserveWallet))
        Dim key = "PreferredReserveWallets-lock"
        If preferredWallets IsNot Nothing AndAlso preferredWalletsLoadDate.AddHours(1) > DateTime.Now Then Return preferredWallets

        Using Await cache.UseLockAsync(key, 10).ConfigureAwait(False)
            If preferredWallets IsNot Nothing AndAlso preferredWalletsLoadDate.AddHours(1) > DateTime.Now Then Return preferredWallets

            preferredWallets = Await GetPreferredWalletsImp().ConfigureAwait(False)
            preferredWalletsLoadDate = DateTime.Now
        End Using
        Return preferredWallets
    End Function

    Private Shared Async Function GetPreferredWalletsImp() As Task(Of List(Of ReserveWallet))
        Dim res = New List(Of ReserveWallet)
        Dim pools = Await LoadReservePoolAsync(0).ConfigureAwait(False)
        For Each p In pools
            res.AddRange(p.Wallets.Where(Function(x) x.Preferred > 0).ToList())
        Next
        Return res
    End Function
End Class
