Imports System.CodeDom
Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Runtime.Versioning
Imports System.Text
Imports System.Threading
Imports GlobalStaffing
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.Core
Imports Nethereum.Contracts.Standards.ERC1155.ContractDefinition
Imports WyreApi.Model

<WorkingPeriod(30, 300)>
Public Class IncomingHandler
    Inherits CommonHandlerBase

    Protected Shared Blockchains As New List(Of BlockchainInfo)

    Protected Shared AllAddresses As Dictionary(Of String, Integer)
    Protected _currentAddressList As Dictionary(Of String, Integer)
    Private Shared BlockchainsSync As New SemaphoreSlim(1, 1)
    Protected Shared incomingTransferLog As New List(Of String)
    Protected Shared LastAppID As Integer = 0

    Protected ict As CancellationToken
    Protected iTask As Task

    Const KASPATHREADS As Integer = 1

    Public Class BlockchainInfo
        Friend ct As CancellationToken
        Public Property Height As ULong
        Public Property Network As String
        Public Property VariantID As Integer
        Public Property LastBlock As Long
        Public Property Task As Task

        Public Sub New()

        End Sub

        Public Sub New(r As DataRow)
            Network = GlobalStaffing.Common.ConvertString(r("blockchain"))
            VariantID = GlobalStaffing.Common.ConvertInteger(r("variant"))
            LastBlock = GlobalStaffing.Common.ConvertLong(r("lastBlock"))
        End Sub
    End Class

    Shared Sub New()
        Dim CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim dt = GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetBlockchainInfo", {}).GetAwaiter().GetResult()
        Blockchains = dt.Select.Select(Function(x) New BlockchainInfo(x)).ToList()
        Dim networks = GetCoinList().GetAwaiter().GetResult().Select(Function(x) x.Network).Distinct.ToList
        For Each nw In networks
            If nw = CryptoCoin.NetworkKda Then
                For i = 0 To 19
                    Dim v = New BlockchainInfo() With {.Network = nw, .VariantID = i}
                    If Blockchains.FirstOrDefault(Function(x) x.Network.ToLower = v.Network.ToLower AndAlso x.VariantID = v.VariantID) Is Nothing Then
                        Blockchains.Add(v)
                    End If
                Next
            Else
                If Blockchains.FirstOrDefault(Function(x) x.Network.ToLower = nw.ToLower) Is Nothing Then
                    Blockchains.Add(New BlockchainInfo() With {.Network = nw, .VariantID = 0, .LastBlock = 0})
                End If
            End If
            'If nw <> "WYRE" Then
            'Else
            '    ' get all themes existing in customers as available variants for wyre blockchain
            '    dt = GlobalStaffing.DB.ExecuteTextDTAsync(CN, "select distinct themeID from customer", {}).GetAwaiter().GetResult()
            '    Dim vars = dt.Select().Select(Function(x) New BlockchainInfo() With {.Network = nw, .VariantID = GlobalStaffing.Common.ConvertInteger(x("themeID")), .LastBlock = 0})
            '    For Each v In vars
            '        If Blockchains.FirstOrDefault(Function(x) x.Network.ToLower = v.Network.ToLower AndAlso x.VariantID = v.VariantID) Is Nothing Then
            '            Blockchains.Add(v)
            '        End If
            '    Next
            'End If
        Next
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        Try
            FlushIncomingTransferLog()
            If iTask Is Nothing OrElse iTask.IsCompleted OrElse iTask.IsCanceled OrElse iTask.IsFaulted Then
                Dim cts As New CancellationTokenSource
                ict = cts.Token
                iTask = Task.Run(Function() RunIncomingTransactionHandler(), ict)
            End If
            Await RefreshBlockchainInfo().ConfigureAwait(False)
            Await GetAddressList().ConfigureAwait(False)
            If _currentAddressList.Count = 0 Then Return

            Blockchains.ForEach(Sub(x)
                                    If x.Task Is Nothing OrElse x.Task.IsCompleted OrElse x.Task.IsCanceled OrElse x.Task.IsFaulted Then
                                        Dim cts As New CancellationTokenSource
                                        x.ct = cts.Token
                                        x.Task = Task.Run(Function() StartProcessBlockchain(x), x.ct)
                                    End If
                                End Sub)
            'Dim wt As Integer, cpt As Integer, wt1 As Integer, cpt1 As Integer
            'ThreadPool.GetMaxThreads(wt, cpt)
            'ThreadPool.GetAvailableThreads(wt1, cpt1)

            'wt.ToString()
            'wt1.ToString()
            'cpt.ToString()
            'cpt1.ToString()
        Catch ex As Exception
            Logger.Log("IncomingHandler.RunAsync", ex)
        End Try
    End Function

    Private Sub FlushIncomingTransferLog()
        If incomingTransferLog.Count = 0 Then Return
        Dim text As String
        SyncLock incomingTransferLog
            text = String.Join(vbCrLf, incomingTransferLog)
            incomingTransferLog.Clear()
        End SyncLock
        text &= vbCrLf
        IO.File.AppendAllText($"{Logger.LogPath}incomingTransfer-{Today:yyyy-MM-dd}.log", text)
    End Sub

    Private Async Function StartProcessBlockchain(x As BlockchainInfo) As Task
        Try
            Dim isInitialRun = True
            Do
                x.ct.ThrowIfCancellationRequested()
                Dim cnt = Await ProcessBlockchain(x, isInitialRun).ConfigureAwait(False)
                isInitialRun = False
                If cnt > 0 Then
                    Await IncomingTransactionHandler.ClearEvents().ConfigureAwait(False)
                End If
            Loop While (x.Height > x.LastBlock AndAlso x.Network <> "WYRE")
        Catch ex As NodeNotReadyException

        Catch ex As Exception
            Logger.Log($"IncomingHandler.StartProcessBlockchain - Network: {x.Network}, Variant: {x.VariantID}", ex)
        End Try
    End Function

    Protected Async Function ProcessBlockchain(blockchain As BlockchainInfo, isInitialRun As Boolean) As Task(Of Integer)
        Dim sameBlockchainCoins = CoinList.Where(Function(x) x.Network.ToLower = blockchain.Network.ToLower).ToList()
        If Not sameBlockchainCoins.Any() Then Return 0

        Dim coin = sameBlockchainCoins.First()

        Dim startBlock As ULong = blockchain.LastBlock + 1
        blockchain.Height = Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(coin, CryptoExtDataHelper.CreateExtData(blockchain.VariantID)).ConfigureAwait(False)
        If blockchain.Height = 0 Then Return 0
        blockchain.Height -= GetDelayedDepth(blockchain)
        Dim lastBlockRead = blockchain.Height
        If startBlock = 1 Then
            startBlock = lastBlockRead - If(blockchain.Network = "WYRE", 86400000, 20)
        End If

        'if no new block exists, do not reload last block
        'it may change, but we will reload it when new block arrives
        'otherwise we will reload last block on every handler run
        'the best solution will be tracking of Block Hash
        'but for BB we reload, even if no new blocks exist
        If blockchain.LastBlock = blockchain.Height AndAlso blockchain.Network <> CryptoCoin.NetworkBB Then Return 0

        Dim ret As Integer = 0
        If isInitialRun Then
            startBlock -= GetReorgDepth(blockchain)
        End If

        If startBlock < 1 Then startBlock = 1
        Dim pageSize = If(blockchain.Network = CryptoCoin.NetworkWyre, 0UL, 2000UL)
        Logger.Info($"IncomingHandler.ProcessBlockchain", $"Blockchain: {blockchain.Network}, Variant: {blockchain.VariantID}, Height: {blockchain.Height}")
        Dim endBlock = Math.Min(startBlock + pageSize, lastBlockRead)

        Dim taskLst = New Dictionary(Of Task(Of Integer), ULong)
        Dim qBlk = New Queue(Of ULong)
        Dim taskCount = If(blockchain.Network = CryptoCoin.NetworkKas, KASPATHREADS, 1)
        For b = startBlock To endBlock
            qBlk.Enqueue(b)
        Next
        Dim faultedBlocks As New Dictionary(Of Task(Of Integer), ULong)
        Dim lastCompleted As ULong = 0
        While qBlk.Count > 0 OrElse taskLst.Count > 0
            blockchain.ct.ThrowIfCancellationRequested()
            If taskLst.Count < taskCount AndAlso qBlk.Count > 0 Then
                Dim nBlock = qBlk.Dequeue()
                taskLst.Add(LookupNewTransactions(blockchain, sameBlockchainCoins, nBlock), nBlock)
            ElseIf taskLst.Count > 0 Then
                Dim t As Task(Of Integer)
                t = Await Task.WhenAny(taskLst.Keys).ConfigureAwait(False)
                If t.IsCompleted Then
                    ret += t.Result
                    taskLst.Remove(t)
                ElseIf t.IsFaulted OrElse t.IsCanceled Then
                    faultedBlocks.Add(t, taskLst(t))
                    taskLst.Remove(t)
                    qBlk.Clear()
                End If
            End If
            Dim lb = endBlock
            If qBlk.Count > 0 Then lb = Math.Min(lb, qBlk.Min() - 1)
            If taskLst.Count > 0 Then lb = Math.Min(lb, taskLst.Values.Min - 1)
            If faultedBlocks.Count = 0 AndAlso ((qBlk.Count = 0 AndAlso taskLst.Count = 0) OrElse lb >= blockchain.LastBlock + 100UL) Then
                Await syncObject.WaitAsync().ConfigureAwait(False)
                Try
                    Await SetLastBlock(blockchain.Network, blockchain.VariantID, lb).ConfigureAwait(False)
                Finally
                    syncObject.Release()
                End Try
            End If
        End While
        If faultedBlocks.Count > 0 Then
            If faultedBlocks.Count = 1 Then
                Throw New Exception("Error in ProcessBlockchain", faultedBlocks.Keys(0).Exception)
            Else
                Throw New AggregateException("Errors in ProcessBlockchain", faultedBlocks.Select(Function(x) x.Key.Exception))
            End If
        End If
        Return ret
    End Function

    Private Function GetReorgDepth(blockchain As BlockchainInfo) As Long
        Select Case blockchain.Network
            Case "BTC"
                Return 1
            Case "BB"
                Return 10
            Case Else
                Return 0
        End Select
    End Function

    Private Function GetDelayedDepth(blockchain As BlockchainInfo) As Long
        Select Case blockchain.Network
            Case "BTC"
                Return 0
            Case "ETH"
                Return 6
            Case "BB"
                Return 0
            Case "TRX"
                Return 20
            Case "LTC"
                Return 1
            Case CryptoCoin.NetworkZil
                Return 4
            Case CryptoCoin.NetworkEtc
                Return 6
            Case CryptoCoin.NetworkLtc
                Return 2
            Case CryptoCoin.NetworkDoge
                Return 6
            Case CryptoCoin.NetworkKda
                Return 6
            Case CryptoCoin.NetworkKas
                Return 60
            Case Else
                Return 0
        End Select
    End Function

    Private syncObject As SemaphoreSlim = New SemaphoreSlim(1, 1)
    Private syncObject2 As SemaphoreSlim = New SemaphoreSlim(1, 1)
    Public Async Function LookupNewTransactions(blockchain As BlockchainInfo, coins As List(Of GlobalStaffingCrypto.CryptoCoin), nBlock As ULong) As Task(Of Integer)
        Dim trans = Await GlobalStaffingCrypto.Crypto.GetBlockTransactionsAsync(coins, nBlock, If(blockchain.Network = "WYRE", ULong.MaxValue, nBlock), True, True, CryptoExtDataHelper.CreateExtData(blockchain.VariantID)).ConfigureAwait(False)
        If trans Is Nothing Then Return 0

        'trList = trans.Where(Function(x) CurrentAddressList.Overlaps(x.From.ToLower.Split(","c)) OrElse CurrentAddressList.Contains(x.To.ToLower)).ToList
        Dim trList = trans.Where(Function(x) x.To IsNot Nothing AndAlso _currentAddressList.ContainsKey(x.To.ToLower)).ToList
        For Each TE In trList
            If SavedEvents.Contains(TE.TxID.ToLower & "-" & TE.To.ToLower & "-" & TE.LogIndex.ToString()) Then Continue For
            SyncLock incomingTransferLog
                incomingTransferLog.Add($"{Now:yyyy.MM.dd HH:mm:ss.fff} - {blockchain.Network & If(blockchain.VariantID > 0, ":" & blockchain.VariantID.ToString(), "")}, nblk:{nBlock}, txID:{TE.TxID}, blkD:{TE.BlockDate:yyyy-MM-dd-HH:mm:ss}, coin:{TE.Coin.CoinCode}({TE.Coin.Network}), from:""{TE.From}"", to:""{TE.To}"", amount:{TE.Amount}{If(TE.LogIndex > 0, ", idx:" & TE.LogIndex.ToString, "")}")
            End SyncLock
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@amount", TE.Amount))
            pList.Add(New SqlParameter("@blockDate", TE.BlockDate))
            pList.Add(New SqlParameter("@blockNum", CLng(TE.BlockNumber)))
            pList.Add(New SqlParameter("@coinCode", TE.Coin.CoinCode))
            pList.Add(New SqlParameter("@network", TE.Coin.Network))
            pList.Add(New SqlParameter("@fromAddress", TE.From))
            pList.Add(New SqlParameter("@gasLimit", CLng(TE.GasLimit)))
            pList.Add(New SqlParameter("@gasPrice", CLng(TE.GasPrice)))
            pList.Add(New SqlParameter("@nonce", CLng(TE.Nonce)))
            If Not String.IsNullOrEmpty(TE.RawTx) Then
                pList.Add(New SqlParameter("@rawTx", TE.RawTx))
            End If
            pList.Add(New SqlParameter("@toAddress", TE.To))
            pList.Add(New SqlParameter("@txID", TE.TxID))
            pList.Add(New SqlParameter("@logIndex", TE.LogIndex))
            pList.Add(New SqlParameter("@customerID", _currentAddressList(TE.To.ToLower())))
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransferEvent", pList.ToArray()).ConfigureAwait(False)
        Next
        If blockchain.Network = "WYRE" Then
            If trans.Count > 0 Then
                blockchain.Height = trans.Max(Function(x) CULng(x.BlockNumber))
                nBlock = blockchain.Height
            Else
                nBlock = blockchain.LastBlock
            End If
        End If


        'If trList.Count > 0 Then
        '    'Await IncomingTransactionHandler.ClearEvents().ConfigureAwait(False)
        'End If
        Return trList.Count
    End Function

    Protected Async Function SetLastBlock(network As String, variantID As Integer, nBlock As Long) As Task
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@blockchain", network))
        pList.Add(New SqlParameter("@variant", variantID))
        pList.Add(New SqlParameter("@lastblock", nBlock))
        Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBlockchainInfo", pList.ToArray()).ConfigureAwait(False)
        If dt.Rows.Count > 0 Then
            Dim b = Blockchains.FirstOrDefault(Function(x) x.Network.ToLower = network.ToLower AndAlso x.VariantID = variantID)
            If b IsNot Nothing Then
                b.LastBlock = nBlock
            End If
        End If
    End Function

    Protected Shared AddressListSync As New SemaphoreSlim(1, 1)

    Public Async Function GetAddressList() As Task
        Using Await AddressListSync.UseWaitAsync().ConfigureAwait(False)
            'Dim ret As New HashSet(Of String)
            Dim needReload = False
            Dim newID = Await GetMaxAppId().ConfigureAwait(False)
            If newID <> LastAppID Then
                'AllAddresses.Clear()
                needReload = True
            End If
            If AllAddresses Is Nothing OrElse AllAddresses.Count = 0 OrElse needReload Then
                Await UpdateAddressList().ConfigureAwait(False)
                LastAppID = newID
            End If

            _currentAddressList = AllAddresses
        End Using
    End Function

    Private Async Function GetMaxAppId() As Task(Of Integer)
        Dim dt = Await DB.ExecuteDTAsync(CN, "spGetLastAppID", {}).ConfigureAwait(False)
        Return CInt(dt.Rows(0)("maxID"))
    End Function

    Private Async Function UpdateAddressList() As Task
        Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetAllWallets", {}).ConfigureAwait(False)
        Dim tmpAllAddresses = New Dictionary(Of String, Integer)
        Dim walletAppInfos = dt.Select().Select(Function(x) New WalletAppInfo(x)).ToList()
        Dim allCoins = Await GetCoinList()

        'we need address variants for KDA because we store chainId directly in address like k:address:2
        'but we dont want to store all addresses in database in advance
        'its should be better to iterate over each chain variant here, but this is too much for KDA only, so use default KDA accessor to get all variants
        For Each wai In walletAppInfos
            Dim coin = allCoins.FindCoin(wai.coinCode, wai.network)
            Dim addressVariants = GlobalStaffingCrypto.Crypto.GetAddressVariants(coin, wai.address)
            addressVariants.Where(Function(x) Not String.IsNullOrEmpty(x)).ToList().ForEach(Sub(x) tmpAllAddresses(x.ToLower()) = wai.customerID)
        Next
        walletAppInfos.Where(Function(w) Not String.IsNullOrEmpty(w.bbAddress)).ToList().ForEach(Sub(x) tmpAllAddresses(x.bbAddress.ToLower()) = x.customerID)
        AllAddresses = tmpAllAddresses
    End Function

    Private Shared Async Function RefreshBlockchainInfo() As Task
        Await BlockchainsSync.WaitAsync()
        Try
            Dim DT As DataTable = Nothing
            Dim key As String = "BlockchainInfo"
            Dim cache As NamedCache = CacheFactory.GetCache(SessionBasket.CacheName)
            Dim tm As String = cache.Retrieve(key, False)
            If String.IsNullOrEmpty(tm) Then
                Try
                    cache.Insert("lock-" & key, key, New CreatePolicy(2), False, False)
                    Dim CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

                    Try
                        DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetBlockchainInfo", {}).ConfigureAwait(False)
                        cache.Insert(key, Now.ToLongTimeString, New CreatePolicy(2, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    tm = SessionBasket.PollForCachedObj(key).ToString()
                Catch ex As Exception
                    Throw New Exception("Error getting BlockchainInfo", ex)
                End Try
            End If
            If DT IsNot Nothing Then
                Dim upd = DT.Select.Select(Function(x) New BlockchainInfo(x)).ToList()
                For Each U In upd
                    Dim B = Blockchains.FirstOrDefault(Function(x) x.Network.ToLower = U.Network.ToLower AndAlso x.VariantID = U.VariantID)
                    If U.LastBlock > 0 Then
                        If B IsNot Nothing Then
                            B.LastBlock = Math.Min(B.LastBlock, U.LastBlock)
                        Else
                            Blockchains.Add(New BlockchainInfo() With {.Network = U.Network, .VariantID = U.VariantID, .LastBlock = U.LastBlock})
                        End If
                    End If
                Next
            End If
        Finally
            BlockchainsSync.Release()
        End Try

    End Function
#Region "IncomingTransactionHandler part"
    Private Events As List(Of TransferEvent)
    Private workingEvents As List(Of TransferEvent)
    Private EventsSync As New SemaphoreSlim(1, 1)
    Private Shared SavedEvents As New HashSet(Of String)

    Private Async Function RunIncomingTransactionHandler() As Task
        Try
            Await LoadEvents().ConfigureAwait(False)
            If Events.Count = 0 Then Return
            Dim customerIDs = String.Join(",", workingEvents.Select(Function(x) x.CustomerID).Distinct)
            Dim pList As New List(Of SqlParameter) From {
            New SqlParameter("@getAll", 0),
            New SqlParameter("@ids", customerIDs)
        }
            Dim dsCust = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", pList.ToArray).ConfigureAwait(False)
            dsCust.Relations.Add(New DataRelation("CustomerCoins", dsCust.Tables(0).Columns("id"), dsCust.Tables(1).Columns("customerID")))
            dsCust.Relations.Add(New DataRelation("CustomerAccounts", dsCust.Tables(0).Columns("id"), dsCust.Tables(2).Columns("customerID")))
            dsCust.Relations.Add(New DataRelation("LastBlocks", dsCust.Tables(0).Columns("id"), dsCust.Tables(4).Columns("customerID")))

            Dim Customers = dsCust.Tables(0).Select().Select(Function(x)
                                                                 Dim h = New IncomingTransactionHandler()
                                                                 h.Init(x)
                                                                 Return h
                                                             End Function).ToList
            For Each C In Customers
                If Service1.isPaused(C.CustomerID) Then Continue For
                Dim trList = workingEvents.Where(Function(x) x.CustomerID = C.CustomerID).ToList
                If trList.Count = 0 Then Continue For
                For Each T In trList
                    Await ProcessEvent(T, C).ConfigureAwait(False)
                Next
            Next
        Catch ex As Exception
            ex.ToString()
        End Try
    End Function

    Private Async Function ProcessEvent(T As TransferEvent, C As IncomingTransactionHandler) As Task
        'lastProcessedBlock = Math.Max(lastProcessedBlock, CDec(T.BlockNumber))

        'Dim txKey = $"{T.TxID}-{T.To}".ToLower()
        Dim ReplAddr As String = Nothing
        Dim ReplAddr2 As String = Nothing
        Dim ReplAddr3 As String = Nothing
        Dim refAddr As String = Nothing
        Dim bbCoin As CryptoCoin = Nothing
        If T.Coin.isBBNetwork Then bbCoin = T.Coin

        Dim repl = ReplenishmentHandler.GetReplenishmentForNetwork(C.Customer.themeURL, T.Coin.Network, eReplenishmentType.Regular)
        If ReplAddr Is Nothing AndAlso (Not String.IsNullOrEmpty(repl?.PrivateKey)) Then
            ReplAddr = GlobalStaffingCrypto.Crypto.GetWalletAddress(repl.PrivateKey, ReplenishmentHandler.ethcoin).ToLower
        End If
        repl = ReplenishmentHandler.GetReplenishmentForNetwork(C.Customer.themeURL, T.Coin.Network, eReplenishmentType.Intermediate)
        If ReplAddr2 Is Nothing AndAlso (Not String.IsNullOrEmpty(repl?.PrivateKey)) Then
            ReplAddr2 = GlobalStaffingCrypto.Crypto.GetWalletAddress(repl.PrivateKey, ReplenishmentHandler.ethcoin).ToLower
        End If
        repl = ReplenishmentHandler.GetReplenishmentForNetwork(C.Customer.themeURL, T.Coin.Network, eReplenishmentType.Reserve)
        If ReplAddr3 Is Nothing AndAlso (Not String.IsNullOrEmpty(repl?.PrivateKey)) Then
            ReplAddr3 = GlobalStaffingCrypto.Crypto.GetWalletAddress(repl.PrivateKey, ReplenishmentHandler.ethcoin).ToLower
        End If
        If bbCoin IsNot Nothing AndAlso refAddr Is Nothing Then
            refAddr = HandlerBase.bbWalletAddress.ToLower
        End If
        If refAddr Is Nothing AndAlso (Not String.IsNullOrEmpty(C.RefundWalletPrivateKey)) Then
            refAddr = GlobalStaffingCrypto.Crypto.GetWalletAddress(C.RefundWalletPrivateKey, ReplenishmentHandler.ethcoin).ToLower
        End If

        Dim pList As New List(Of SqlParameter)
        If T.Amount = 0 Then
            Await RemoveEvent(T).ConfigureAwait(False)
            Return
        ElseIf T.From.ToLower = T.To.ToLower Then
            Await RemoveEvent(T).ConfigureAwait(False)
            Return
        End If

        If ((Not String.IsNullOrEmpty(ReplAddr) AndAlso T.From.ToLower = ReplAddr) _
                    OrElse (Not String.IsNullOrEmpty(ReplAddr2) AndAlso T.From.ToLower = ReplAddr2) _
                    OrElse (Not String.IsNullOrEmpty(ReplAddr3) AndAlso T.From.ToLower = ReplAddr3)) _
                 AndAlso T.Coin.IsNative Then
            Await RemoveEvent(T).ConfigureAwait(False)
            Return
        Else
            Select Case T.From.ToLower
                Case "0xc4b43133d0c8c2d068e0002c16affba0bf4cc301", "0xd62897abcbc39d0d90c8cd400396365d67166004"  'old gas wallets
                    Await RemoveEvent(T).ConfigureAwait(False)
                    Return
            End Select
        End If

        Dim CoinAmount As Decimal = CDec(T.Amount) / CDec(Math.Pow(10, T.Coin.Decimals))
        Dim eCoin As CryptoCoin = T.Coin
        If bbCoin IsNot Nothing AndAlso Not T.Coin.isCredit Then
            Dim wl = C.Wallets.Where(Function(x) x.bbAddress.ToLower = T.To.ToLower)
            Dim w = wl.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = T.Coin.CoinCode.ToLower)
            If w Is Nothing Then
                eCoin = CoinList.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = T.Coin.CoinCode.ToLower AndAlso wl.First.network.ToLower = x.Network.ToLower)
                If eCoin Is Nothing Then eCoin = CoinList.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = T.Coin.CoinCode.ToLower)
            Else
                eCoin = CoinList.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = T.Coin.CoinCode.ToLower AndAlso w.network.ToLower = x.Network.ToLower)
            End If
        End If

        Dim fromAmountFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(If(bbCoin IsNot Nothing, eCoin.CoinCode, T.Coin.CoinCode), C.FiatCode, CoinAmount).ConfigureAwait(False)

        Dim isValidTE As Boolean
        Try
            isValidTE = Await C.IsValidTransferEvent(T, refAddr)
        Catch ex As TaskNotReadyException
            Return
        End Try

        Try
            Await C.ProcessIncomingTxForNft(T, CoinAmount)
        Catch ex As TaskNotReadyException
            Return
        End Try

        If Not isValidTE Then
            Await RemoveEvent(T).ConfigureAwait(False)
            Return
        End If

        pList.Clear()
        pList.Add(New SqlParameter("@id", -1))
        pList.Add(New SqlParameter("@customerID", C.CustomerID))
        pList.Add(New SqlParameter("@coinCode", If(bbCoin IsNot Nothing, eCoin.CoinCode, T.Coin.CoinCode)))
        pList.Add(New SqlParameter("@network", If(bbCoin IsNot Nothing, eCoin.Network, T.Coin.Network)))
        If T.LogIndex > 0 Then
            pList.Add(New SqlParameter("@logIndex", T.LogIndex))
        End If
        If bbCoin IsNot Nothing Then
            If T.From <> "0x0000000000000000000000000000000000000000" Then
                If T.Coin.isCredit AndAlso T.Coin.creditCustomerID = C.CustomerID Then
                    If Await C.ExecuteBurnSteps(T).ConfigureAwait(False) Then
                        ' Burn executed. do not ignore this transaction. add burn transaction to maintain wallet balance
                    Else
                        Return ' Waiting burn execution
                    End If
                End If
                pList.Add(New SqlParameter("@fromWalletBB", T.From))
            Else
                Dim origTx = Await C.FindOriginalTransactionByMintTxId(T.TxID).ConfigureAwait(False)
                If origTx IsNot Nothing Then
                    pList.Add(New SqlParameter("@fromWalletBB", origTx.fromWalletBB))
                    pList.Add(New SqlParameter("@fromWallet", origTx.fromAddress))
                End If
            End If
            pList.Add(New SqlParameter("@toWalletBB", T.To))
            pList.Add(New SqlParameter("@txIDBB", T.TxID))
            pList.Add(New SqlParameter("@confirmStatusBB", eTransactionStatus.Complete))
            Dim w = C.Wallets.FirstOrDefault(Function(x) If(String.IsNullOrEmpty(x.bbAddress), x.address.ToLower, x.bbAddress.ToLower) = T.To.ToLower AndAlso x.CoinCode.ToLower = eCoin.CoinCode.ToLower AndAlso x.network.ToLower = eCoin.Network.ToLower)
            If w IsNot Nothing Then
                pList.Add(New SqlParameter("@toWallet", w.address))
            Else
                Dim newWallet = Await C.CreateWalletForCoin(eCoin, T.To, Nothing).ConfigureAwait(False)
                pList.Add(New SqlParameter("@toWallet", newWallet))
            End If
        Else
            If T.From.Contains(","c) Then
                pList.Add(New SqlParameter("@fromWallet", "Multiple addresses"))
            Else
                pList.Add(New SqlParameter("@fromWallet", T.From))
            End If
            pList.Add(New SqlParameter("@txID", T.TxID))
            Dim w = C.Wallets.FirstOrDefault(Function(x) x.address.ToLower = T.To.ToLower AndAlso x.CoinCode.ToLower = T.Coin.CoinCode.ToLower AndAlso (x.network.ToLower = T.Coin.Network.ToLower OrElse (x.Provider = eNetworkProvider.Wyre AndAlso T.Coin.isWyreBlockchain())))
            If w Is Nothing AndAlso T.Coin.isKdaBlockchain() Then
                w = Await C.GetOrCreateKdaWallet(T)
            End If
            If T.Coin.isKdaBlockchain() Then
                T.To = w.Address
            End If
            If w IsNot Nothing Then
                pList.Add(New SqlParameter("@toWallet", T.To))
            Else
                If C.Apps.
                        Where(Function(z) z.bankName.ToLower = T.Coin.CoinCode.ToLower AndAlso z.Network.ToLower = T.Coin.Network.ToLower).
                        SelectMany(Function(x) x.Archives.Select(Function(y) y.bankID.ToLower())).Contains(T.To.ToLower()) Then
                    pList.Add(New SqlParameter("@toWallet", T.To))
                Else
                    pList.Clear()
                    Return
                End If
            End If
        End If
        pList.Add(New SqlParameter("@amount", CoinAmount))
        pList.Add(New SqlParameter("@amountFiat", fromAmountFiat))
        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
        pList.Add(New SqlParameter("@createDate", T.BlockDate))
        pList.Add(New SqlParameter("@confirmDate", Now)) 'TODO get latest block date (ask Nick)
        Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spInsertIncomingTransaction", pList.ToArray()).ConfigureAwait(False)
        Dim dt As DataTable = DS.Tables(0)
        Dim newID = GlobalStaffing.Common.ConvertInteger(dt.Rows(0)("id"))
        Dim oldID = GlobalStaffing.Common.ConvertInteger(dt.Rows(0)("oldID"))
        Dim bbRow = 0
        Dim bbCoinCode As String = Nothing

        'bb mint
        Dim toWallet = C.Wallets.FirstOrDefault(Function(x) If(bbCoin IsNot Nothing AndAlso Not String.IsNullOrEmpty(x.bbAddress), x.bbAddress.ToLower, x.address.ToLower) = T.To.ToLower AndAlso If(bbCoin IsNot Nothing AndAlso Not String.IsNullOrEmpty(x.bbCoinCode), x.bbCoinCode, x.CoinCode).ToLower = T.Coin.CoinCode.ToLower)
        If toWallet Is Nothing Then
            toWallet = C.Wallets.FirstOrDefault(Function(x) x.App.Archives.Exists(Function(y) y.bankID.ToLower = T.To.ToLower AndAlso y.bankName.ToLower = T.Coin.CoinCode.ToLower AndAlso y.Network.ToLower = T.Coin.Network.ToLower))
        End If
        If Not String.IsNullOrEmpty(toWallet?.bbAddress) AndAlso bbCoin Is Nothing Then
            pList.Clear()
            pList.Add(New SqlParameter("@parentTransactionID", newID))
            dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetBBCoinBook", pList.ToArray).ConfigureAwait(False)
            If dt.Rows.Count = 0 Then
                dt = Nothing
            End If

            If dt Is Nothing OrElse dt.Select("opCode=1").Length = 0 Then
                Dim cc As CryptoCoin = CoinList.FindCoin(T.Coin.CoinCode, T.Coin.Network)
                Dim bbC As CryptoCoin = CoinList.FindCoin(cc.bbCoinCode, "BB")
                bbCoinCode = bbC.CoinCode
                Try
                    Dim requestID = (T.TxID & ":" & T.To & "[" & T.LogIndex.ToString & "]").ToLower
                    bbRow = Await BBCoinProcessor.RequestMintCoin(requestID, C.CustomerID, bbC.CoinCode, toWallet.bbAddress, CoinAmount, T.TxID, newID)
                Catch ex As Exception
                    Logger.Log("IncomingTransactionHandler.RequestMintCoin", ex)
                    Return
                End Try
            End If
        End If


        dt = (Await SessionBasket.ProfilesForCustomerAsync(C.CustomerID)).Tables(0)
        Dim rows As DataRow() = dt.Select("incomingTransfer = 1 and locked = 1")
        Dim IncomingProfile = New DestinationProfile(rows(0))


        If T.Coin.isCredit AndAlso T.Coin.creditCustomerID = C.CustomerID AndAlso T.From <> "0x0000000000000000000000000000000000000000" Then
            Dim existingBBCoinBook = Await BBCoinProcessor.GetBBCoinBookByRequestID(eBBOpCode.Burn, C.GetRequestID(T))
            Dim lastError As String = Nothing
            If Not BBCoinProcessor.IsFinished(existingBBCoinBook) Then
                Return
            ElseIf Not BBCoinProcessor.IsSuccessful(existingBBCoinBook) Then
                lastError = $"Warning! Burn coin is unsuccessful, bbCoinBook id: {existingBBCoinBook.Id}"
            End If
            Dim burnTxID As String = existingBBCoinBook.opTxID

            pList.Clear()
            pList.Add(New SqlParameter("@customerID", C.CustomerID))
            pList.Add(New SqlParameter("@type", eTransactionType.VendorAutoPay))
            pList.Add(New SqlParameter("@parentTransactionID", newID))
            pList.Add(New SqlParameter("@toWallet", "Burn"))
            Dim dsT = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", pList.ToArray()).ConfigureAwait(False)
            If dsT.Tables(0).Rows.Count = 0 Then
                pList.Clear()
                pList.Add(New SqlParameter("@id", -1))
                pList.Add(New SqlParameter("@lastError", lastError))
                pList.Add(New SqlParameter("@customerID", C.CustomerID))
                pList.Add(New SqlParameter("@fromWallet", T.To))
                pList.Add(New SqlParameter("@toWallet", "Burn"))
                pList.Add(New SqlParameter("@fromCoinCode", T.Coin.CoinCode))
                pList.Add(New SqlParameter("@toCoinCode", T.Coin.CoinCode))
                pList.Add(New SqlParameter("@fromAmount", CoinAmount))
                pList.Add(New SqlParameter("@toAmount", CoinAmount))
                pList.Add(New SqlParameter("@fromAmountFiat", fromAmountFiat))
                pList.Add(New SqlParameter("@toAmountFiat", fromAmountFiat))
                pList.Add(New SqlParameter("@network", T.Coin.Network))
                pList.Add(New SqlParameter("@fromNetwork", T.Coin.Network))
                pList.Add(New SqlParameter("@txID", burnTxID))
                pList.Add(New SqlParameter("@type", eTransactionType.VendorAutoPay))
                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                pList.Add(New SqlParameter("@confirmDate", Now))
                pList.Add(New SqlParameter("@parentTransactionID", newID))
                pList.Add(New SqlParameter("@destinationProfileID", IncomingProfile.ID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Auto))
                pList.Add(New SqlParameter("@fromWalletBB", T.To))
                pList.Add(New SqlParameter("@toWalletBB", "0x0000000000000000000000000000000000000000"))
                Try
                    Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                Catch ex As Exception
                    Return
                End Try
            End If
        End If
        Await C.SaveTransactionDetails(T, newID).ConfigureAwait(False)

        If toWallet Is Nothing Then Return

        Await C.Accounting(newID, fromAmountFiat, T.Coin.CoinCode, bbCoinCode, CoinAmount, toWallet, bbRow).ConfigureAwait(False)

        'If refreshsubject.Contains(toWallet) = False Then
        '    refreshsubject.Add(toWallet)
        'End If

        If T.To.ToLower = C.IncomingAddress.ToLower AndAlso newID > 0 Then
            'If Not T.Coin.isbbEthBlockchain Then
            Dim need1 As Boolean = False, need2 As Boolean = False
            If oldID <> -1 Then
                pList.Clear()
                pList.Add(New SqlParameter("@customerID", C.CustomerID))
                pList.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Incoming))
                pList.Add(New SqlParameter("@id", newID))
                Dim dsT = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", pList.ToArray()).ConfigureAwait(False)
                If dsT.Tables(0).Rows.Count > 0 Then
                    If GlobalStaffing.Common.ConvertInteger(dsT.Tables(0).Rows(0)("type")) <> eTransactionType.Transfer Then
                        If Convert.IsDBNull(dsT.Tables(0).Rows(0)("externalPrivateInvoiceID")) Then need1 = True
                        If Convert.IsDBNull(dsT.Tables(0).Rows(0)("externalPublicInvoiceID")) Then need2 = True
                    End If
                End If
            End If
            Dim newInvoice As GlobalStaffing.Invoice
            If oldID = -1 OrElse need1 Then
                newInvoice = New GlobalStaffing.Invoice() With {
                                .id = -1,
                                .items = New List(Of GlobalStaffing.InvoiceItem),
                                .discount = 0,
                                .exchangeFee = 0,
                                .networkFee = 0,
                                .tax = 0,
                                .shipping = 0,
                                .memo = ""}
                newInvoice.items.Add(New GlobalStaffing.InvoiceItem() With {
                                .ID = -1,
                                .Item = "Deposit USD to " + T.Coin.CoinCode,
                                .Description = "",
                                .Price = fromAmountFiat,
                                .Qty = 1})

                Await newInvoice.SaveAsync(CN, C.CustomerID, 1, newID).ConfigureAwait(False)
            End If
            If oldID = -1 OrElse need2 Then
                newInvoice = New GlobalStaffing.Invoice() With {
                                .id = -1,
                                .items = New List(Of GlobalStaffing.InvoiceItem),
                                .discount = 0,
                                .exchangeFee = 0,
                                .networkFee = 0,
                                .tax = 0,
                                .shipping = 0,
                                .memo = ""}
                newInvoice.items.Add(New GlobalStaffing.InvoiceItem() With {
                                .ID = -1,
                                .Item = "Deposit USD to " + T.Coin.CoinCode,
                                .Description = "",
                                .Price = fromAmountFiat,
                                .Qty = 1})
                Await newInvoice.SaveAsync(CN, C.CustomerID, 2, newID).ConfigureAwait(False)
            End If
            pList.Clear()
            pList.Add(New SqlParameter("@customerID", C.CustomerID))
            pList.Add(New SqlParameter("@type", -1))
            pList.Add(New SqlParameter("@parentTransactionID", newID))
            dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", pList.ToArray()).ConfigureAwait(False)


            If bbCoin IsNot Nothing Then
                T.Coin = eCoin
            End If
            If C.ServiceFee > 0 AndAlso dt.Select("type=2").Length = 0 Then
                Await C.CreateServiceFeeTransactionAsync(T, newID).ConfigureAwait(False)
            End If
            If C.TaxFee > 0 AndAlso dt.Select("type=3").Length = 0 Then
                Await C.CreateTaxFeeTransactionAsync(T, newID).ConfigureAwait(False)
            End If
            'End If

            If DS.Tables.Count > 1 Then  'notifications needed
                Dim themeURL As String = DS.Tables(1).Rows(0)("url").ToString()
                Dim Sender As String = DS.Tables(1).Rows(0)("incomename").ToString
                If Sender = "" Then Sender = "Unknown"
                Try
                    GlobalStaffing.Notifications.SendIncomeNotification(themeURL, C.CustomerID, Sender, FormatCurrency(fromAmountFiat))
                Catch ex As Exception
                    Logger.Log("IncomingTransactionHandler.runAsync SendIncomeNotification customerID: " & C.CustomerID, ex)
                End Try
            End If
        End If

        If T.Coin.isWyreBlockchain() Then Await C.CreateWyreConsolidation(T, newID)
        Dim isTransferToBBWallet = Not String.IsNullOrEmpty(toWallet?.bbAddress) AndAlso bbCoin Is Nothing

        If T.Coin.isKdaBlockchain() Then Await C.CreateKdaConsolidation(T, newID, isTransferToBBWallet)
        If newID > 0 Then
            Await RemoveEvent(T).ConfigureAwait(False)
        End If

    End Function

    Private Async Function LoadEvents() As Task
        Await EventsSync.WaitAsync().ConfigureAwait(False)
        Try
            If Events Is Nothing Then
                Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransferEvents", {}).ConfigureAwait(False)
                Dim allCoins = Await SessionBasket.AllCoins().ConfigureAwait(False)

                Events = dt.Select().Select(Function(x) New TransferEvent() With {
                    .ID = GlobalStaffing.Common.ConvertLong(x("id")),
                    .Amount = GlobalStaffing.Common.ConvertDecimal(x("amount")),
                    .BlockDate = GlobalStaffing.Common.ConvertDate(x("blockDate")),
                    .BlockNumber = GlobalStaffing.Common.ConvertLong(x("blockNum")),
                    .Coin = allCoins.FindCoin(GlobalStaffing.Common.ConvertString(x("coinCode")), GlobalStaffing.Common.ConvertString(x("network"))),
                    .From = GlobalStaffing.Common.ConvertString(x("fromAddress")),
                    .GasLimit = GlobalStaffing.Common.ConvertLong(x("gasLimit")),
                    .GasPrice = GlobalStaffing.Common.ConvertLong(x("gasPrice")),
                    .Nonce = GlobalStaffing.Common.ConvertLong(x("nonce")),
                    .[To] = GlobalStaffing.Common.ConvertString(x("toAddress")),
                    .TxID = GlobalStaffing.Common.ConvertString(x("txID")),
                    .LogIndex = GlobalStaffing.Common.ConvertInteger(x("logIndex")),
                    .CustomerID = GlobalStaffing.Common.ConvertInteger(x("customerID"))
                }).ToList()
            End If
            workingEvents = New List(Of TransferEvent)(Events)
        Finally
            EventsSync.Release()
        End Try
    End Function

    Public Async Function RemoveEvent(T As TransferEvent) As Task
        Await EventsSync.WaitAsync().ConfigureAwait(False)
        Try
            SavedEvents.Add(T.TxID.ToLower & "-" & T.To.ToLower() & "-" & T.LogIndex.ToString())
            If Events IsNot Nothing Then
                Events.Remove(T)
            End If
        Finally
            EventsSync.Release()
        End Try

        Dim pList As New List(Of SqlParameter) From {
            New SqlParameter("@id", T.ID),
            New SqlParameter("@txID", DBNull.Value)
        }
        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransferEvent", pList.ToArray()).ConfigureAwait(False)
    End Function
#End Region

End Class
