Imports System.CodeDom
Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Numerics
Imports System.Runtime.Versioning
Imports System.Text
Imports System.Threading
Imports GlobalStaffing
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffingCrypto.ExchangeService
Imports Nethereum.Contracts.Standards.ERC1155.ContractDefinition
Imports Org.BouncyCastle.Asn1
Imports SumSub.Models
Imports WyreApi.Model

<WorkingPeriod(30, 300)>
Public Class IncomingHandler
    Inherits CommonHandlerBase
    Private Shared RanCount As Long = 0
    Protected Shared Shadows Logger As New Logger With {.Prefix = "Incoming"}
    Friend Shared Blockchains As New List(Of BlockchainInfo)
    'Protected Blocks As List(Of BlockInfo)
    Protected Shared Blocks As Dictionary(Of String, Dictionary(Of ULong, BlockInfo))
    Private blocksSync As New SemaphoreSlim(1, 1)

    Protected Shared AllAddresses As Dictionary(Of String, Integer)
    Protected _currentAddressList As Dictionary(Of String, Integer)
    Private Shared BlockchainsSync As New SemaphoreSlim(1, 1)
    Protected Shared incomingTransferLog As New List(Of String)
    Protected Shared LastAppID As Integer = 0

    Protected ict As CancellationToken
    Protected iTask As Task

    Const KASPATHREADS As Integer = 3

    Public Class BlockchainInfo
        Friend ct As CancellationToken
        Public Property Height As ULong
        Public Property Network As String
        Public Property VariantID As Integer
        Public Property LastBlock As Long
        Public Property OldLastBlock As Long
        Public Property Task As Task
        Public RanCount As Long
        Public Sub New()

        End Sub

        Public Sub New(r As DataRow)
            Network = GlobalStaffing.Common.ConvertString(r("blockchain"))
            VariantID = GlobalStaffing.Common.ConvertInteger(r("variant"))
            LastBlock = GlobalStaffing.Common.ConvertLong(r("lastBlock"))
            OldLastBlock = GlobalStaffing.Common.ConvertLong(r("lastBlock"))
        End Sub
    End Class

    Public Class TaskLookupInfo
        Public t As Task(Of Integer)
        Public n As ULong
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
        Interlocked.Increment(RanCount)
        Try
            'Logger.Info("IncomingHandler.RunAsync", $"Started ({RanCount})", True)
            FlushIncomingTransferLog()
            'Logger.Info("IncomingHandler.RunAsync", "CP1", True)
            Await RefreshBlockchainInfo().ConfigureAwait(False)
            'Logger.Info("IncomingHandler.RunAsync", "CP2", True)
            Await ProcessSetLastBlockDB().ConfigureAwait(False)
            'Logger.Info("IncomingHandler.RunAsync", "CP3", True)
            Await GetAddressList().ConfigureAwait(False)
            If _currentAddressList.Count = 0 Then Return
            'Logger.Info("IncomingHandler.RunAsync", "CP4", True)


            'Dim cache = CacheFactory.GetCache(SessionBasket.CacheName)
            'Dim dt = cache.GetOrAddWithPolling("BlockInfo", Function()
            '                                                    Return GlobalStaffing.DB.ExecuteDTV2(CN, "spGetBlockInfo")
            '                                                End Function, 60)
            If Blocks Is Nothing Then
                Dim dt = GlobalStaffing.DB.ExecuteDTV2(CN, "spGetBlockInfo")
                Await blocksSync.WaitAsync().ConfigureAwait(False)
                Try
                    Dim grp = dt.Select().Select(Function(x)
                                                     Return New BlockInfo With {
                                                        .BlockDate = x("blockDate"),
                                                        .BlockHash = x("blockHash"),
                                                        .BlockNum = New BigInteger(Convert.ToUInt64(x("blockNum"))),
                                                        .Chain = x("chain"),
                                                        .Network = x("network")}
                                                 End Function).GroupBy(Of String)(Function(x) $"{x.Network.ToLower()}_{x.Chain}")
                    Blocks = grp.Select(Function(x) New KeyValuePair(Of String, Dictionary(Of ULong, BlockInfo))(x.Key, x.ToDictionary(Function(y) CULng(y.BlockNum)))).ToDictionary(Function(z) z.Key, Function(a) a.Value)
                Finally
                    blocksSync.Release()
                End Try
                'Logger.Info("IncomingHandler.RunAsync", "CP5", True)
            End If
            Blockchains.ForEach(Sub(x)
                                    'If x.Network = "KAS" Then Return
                                    'If x.Network = "KDA" AndAlso x.VariantID <> 0 AndAlso x.VariantID <> 2 Then Return
                                    If x.Network = "KDA" Then Return
                                    If x.Task Is Nothing OrElse x.Task.IsCompleted OrElse x.Task.IsCanceled OrElse x.Task.IsFaulted Then
                                        Interlocked.Increment(x.RanCount)
                                        Logger.Info($"IncomingHandler.RunAsync", $"Task started Blockchain: {x.Network}, Variant: {x.VariantID}, Height: {x.Height}, RanCount: {x.RanCount}")
                                        Dim cts As New CancellationTokenSource
                                        x.ct = cts.Token
                                        x.Task = Task.Run(Async Function()
                                                              Try
                                                                  Await StartProcessBlockchain(x)
                                                                  Logger.Info($"IncomingHandler.RunAsync", $"Task finished Blockchain: {x.Network}, Variant: {x.VariantID}, Height: {x.Height}, RanCount: {x.RanCount - 1}")
                                                              Finally
                                                                  Interlocked.Decrement(x.RanCount)
                                                              End Try
                                                          End Function, x.ct)
                                        'Else
                                        '    Logger.Info($"IncomingHandler.RunAsync", $"Already running Blockchain: {x.Network}, Variant: {x.VariantID}, Height: {x.Height}")
                                    End If
                                End Sub)
            Logger.Info("IncomingHandler.RunAsync", $"Finished ({RanCount - 1})", True)
        Catch ex As Exception
            Logger.Log("IncomingHandler.RunAsync", ex)
        Finally
            Interlocked.Decrement(RanCount)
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
            Dim oldLastBlock = x.OldLastBlock
            Do
                x.ct.ThrowIfCancellationRequested()
                Dim cnt = Await ProcessBlockchain(x, isInitialRun, oldLastBlock).ConfigureAwait(False)
                Await SaveBlockInfo(x).ConfigureAwait(False)
                isInitialRun = False
                If cnt > 0 Then
                    Await CommonIncomingTransactionHandler.ClearEvents().ConfigureAwait(False)
                End If
            Loop While (x.Height > x.LastBlock AndAlso x.Network <> "WYRE" AndAlso oldLastBlock <= x.OldLastBlock)
        Catch ex As AggregateException
            If ex.InnerExceptions.Count = 1 AndAlso TypeOf (ex.InnerExceptions(0)) Is NodeNotReadyException Then

            Else
                Logger.Log($"IncomingHandler.StartProcessBlockchain - Network: {x.Network}, Variant: {x.VariantID}", ex)
            End If
        Catch ex As NodeNotReadyException

        Catch ex As OperationCanceledException
            Logger.Info($"IncomingHandler.StartProcessBlockchain.Canceled", $"Blockchain: {x.Network}, Variant: {x.VariantID}, LastBlock: {x.LastBlock}, Height: {x.Height}")
        Catch ex As Exception
            Logger.Log($"IncomingHandler.StartProcessBlockchain - Network: {x.Network}, Variant: {x.VariantID}", ex)
        End Try

        Logger.Info($"IncomingHandler.StartProcessBlockchain.Finished", $"Blockchain: {x.Network}, Variant: {x.VariantID}, LastBlock: {x.LastBlock}, Height: {x.Height}")
    End Function

    Protected Async Function ProcessBlockchain(blockchain As BlockchainInfo, isInitialRun As Boolean, oldLastBlock As Long) As Task(Of Integer)
        Dim sameBlockchainCoins = CoinList.Where(Function(x) x.Network.ToLower = blockchain.Network.ToLower).ToList()
        If Not sameBlockchainCoins.Any() Then Return 0

        Dim coin = sameBlockchainCoins.First()
        Dim _Blocks As Dictionary(Of ULong, BlockInfo) = Nothing
        Blocks.TryGetValue($"{blockchain.Network.ToLower}_{blockchain.VariantID}", _Blocks)
        If _Blocks Is Nothing Then
            Blocks($"{blockchain.Network.ToLower}_{blockchain.VariantID}") = New Dictionary(Of ULong, BlockInfo)
            _Blocks = Blocks($"{blockchain.Network.ToLower}_{blockchain.VariantID}")
        End If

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

        If blockchain.Network <> CryptoCoin.NetworkKas Then
            Dim bi = Await GlobalStaffingCrypto.Crypto.GetBlockInfo(blockchain.Network, startBlock, Nothing, CryptoExtDataHelper.CreateExtData(blockchain.VariantID)).ConfigureAwait(False)
            Dim prevBI As BlockInfo = Nothing
            Await blocksSync.WaitAsync().ConfigureAwait(False)
            Try
                _Blocks.TryGetValue(startBlock - 1, prevBI)
            Finally
                blocksSync.Release()
            End Try
            While prevBI IsNot Nothing AndAlso (bi Is Nothing OrElse bi.ParentBlockHashes.Contains(prevBI.BlockHash) = False)
                startBlock = startBlock - 1
                bi = Await GlobalStaffingCrypto.Crypto.GetBlockInfo(blockchain.Network, startBlock, Nothing, CryptoExtDataHelper.CreateExtData(blockchain.VariantID)).ConfigureAwait(False)
                Await blocksSync.WaitAsync().ConfigureAwait(False)
                Try
                    prevBI = Nothing
                    _Blocks.TryGetValue(startBlock - 1, prevBI)
                Finally
                    blocksSync.Release()
                End Try
            End While
        End If
        Dim pageSize = If(blockchain.Network = CryptoCoin.NetworkWyre, 0UL, 2000UL)
        Logger.Info($"IncomingHandler.ProcessBlockchain", $"Blockchain: {blockchain.Network}, Variant: {blockchain.VariantID}, Height: {blockchain.Height}")
        Dim endBlock = Math.Min(startBlock + pageSize, lastBlockRead)

        Dim taskLst = New List(Of TaskLookupInfo)
        Dim qBlk = New Queue(Of ULong)
        Dim taskCount = If(blockchain.Network = CryptoCoin.NetworkKas, KASPATHREADS, 1)
        For b = startBlock To endBlock
            qBlk.Enqueue(b)
        Next
        Dim faultedBlocks As New List(Of Task(Of Integer))
        Dim lastCompleted As ULong = 0
        Try
            While qBlk.Count > 0 OrElse taskLst.Count > 0
                If oldLastBlock > blockchain.OldLastBlock AndAlso qBlk.Any Then qBlk.Clear()
                blockchain.ct.ThrowIfCancellationRequested()
                If taskLst.Count < taskCount AndAlso qBlk.Count > 0 Then
                    Dim nBlock = qBlk.Dequeue()
                    taskLst.Add(New TaskLookupInfo With {.n = nBlock, .t = LookupNewTransactions(blockchain, sameBlockchainCoins, nBlock)})
                ElseIf taskLst.Count > 0 Then
                    Dim t As Task(Of Integer)
                    t = Await Task.WhenAny(taskLst.Select(Function(x) x.t)).ConfigureAwait(False)
                    Dim tli = taskLst.FirstOrDefault(Function(x) x.t Is t)
                    If t.IsCompleted Then
                        ret += t.Result

                        lastCompleted = Math.Max(lastCompleted, tli.n)
                        taskLst.Remove(tli)
                    ElseIf t.IsFaulted OrElse t.IsCanceled Then
                        faultedBlocks.Add(t)
                        taskLst.Remove(tli)
                        qBlk.Clear()
                    End If
                End If
                Dim lb = endBlock
                If qBlk.Count > 0 Then lb = Math.Min(lb, qBlk.Min() - 1)
                If taskLst.Count > 0 Then lb = Math.Min(lb, taskLst.Min(Function(x) x.n) - 1)
                If faultedBlocks.Count = 0 AndAlso ((qBlk.Count = 0 AndAlso taskLst.Count = 0) OrElse lb >= blockchain.LastBlock + 100UL) Then
                    Await BlockchainsSync.WaitAsync().ConfigureAwait(False)
                    Try
                        If oldLastBlock <= blockchain.OldLastBlock Then
                            SetLastBlock(blockchain.Network, blockchain.VariantID, lb)
                        End If
                    Finally
                        BlockchainsSync.Release()
                    End Try
                End If
            End While

            If faultedBlocks.Count > 0 Then
                If faultedBlocks.Count = 1 Then
                    Throw New Exception("Error in ProcessBlockchain", faultedBlocks.First.Exception)
                Else
                    Throw New AggregateException("Errors in ProcessBlockchain", faultedBlocks.Select(Function(x) x.Exception))
                End If
            End If
        Catch ex As OperationCanceledException
            ' let it finish operations when cancellation token has triggered
        End Try

        Dim lastBlock As BlockInfo = Nothing
        Dim lst As List(Of BlockInfo)
        Await blocksSync.WaitAsync().ConfigureAwait(False)
        Try
            lastBlock = _Blocks(_Blocks.Values.Max(Function(x) CULng(x?.BlockNum)))
            lst = _Blocks.Values.Where(Function(x) x.UpdateAction = eBlockInfoUpdate.Ignore).ToList
        Finally
            blocksSync.Release()
        End Try

        If lastBlock IsNot Nothing Then
            Dim maxToDelete = 8000
            For Each B In lst

                If (lastBlock.BlockNum - B.BlockNum) <= 10 Then Continue For
                If B.BlockDate.AddMinutes(3) < lastBlock.BlockDate Then
                    B.UpdateAction = eBlockInfoUpdate.Remove
                    maxToDelete -= 1
                End If
                If maxToDelete = 0 Then Exit For
            Next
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
                Return 0
            Case "BB"
                Return 0
            Case "TRX"
                Return 0
            Case "LTC"
                Return 0
            Case CryptoCoin.NetworkZil
                Return 0
            Case CryptoCoin.NetworkEtc
                Return 0
            Case CryptoCoin.NetworkLtc
                Return 0
            Case CryptoCoin.NetworkDoge
                Return 0
            Case CryptoCoin.NetworkKda
                Return 0
            Case CryptoCoin.NetworkKas
                Return 60
            Case CryptoCoin.NetworkBel
                Return 0
            Case Else
                Return 0
                'Return GlobalStaffingCrypto.Crypto.GetReliablleConfirmationCount(New CryptoCoin With {.Network = blockchain.Network})
        End Select
    End Function

    'Private syncObject As SemaphoreSlim = New SemaphoreSlim(1, 1)
    'Private syncObject2 As SemaphoreSlim = New SemaphoreSlim(1, 1)
    Public Async Function LookupNewTransactions(blockchain As BlockchainInfo, coins As List(Of GlobalStaffingCrypto.CryptoCoin), nBlock As ULong) As Task(Of Integer)
        Logger.Info($"IncomingHandler.LookupNewTransactions.Start", $"Blockchain: {blockchain.Network}, Variant: {blockchain.VariantID}, Block: {nBlock}, Height: {blockchain.Height}")
        Try
            Dim info = Await GlobalStaffingCrypto.Crypto.GetBlockInfo(blockchain.Network, nBlock, Nothing, CryptoExtDataHelper.CreateExtData(blockchain.VariantID)).ConfigureAwait(False)
            If info IsNot Nothing AndAlso Blocks IsNot Nothing Then
                Dim _Blocks = Blocks($"{blockchain.Network.ToLower}_{blockchain.VariantID}")
                Dim B As BlockInfo
                Await blocksSync.WaitAsync().ConfigureAwait(False)
                Try
                    B = Nothing
                    _Blocks.TryGetValue(nBlock, B)
                Finally
                    blocksSync.Release()
                End Try
                If B IsNot Nothing Then
                    If B.BlockHash <> info.BlockHash Then
                        Await ProcessRolledBack(B).ConfigureAwait(False)
                        B.BlockHash = info.BlockHash
                        B.BlockDate = info.BlockDate
                        B.UpdateAction = eBlockInfoUpdate.Update
                    Else
                        B.UpdateAction = eBlockInfoUpdate.Ignore
                    End If
                Else
                    info.UpdateAction = eBlockInfoUpdate.Update
                    Await blocksSync.WaitAsync().ConfigureAwait(False)
                    Try
                        _Blocks.Add(nBlock, info)
                    Finally
                        blocksSync.Release()
                    End Try
                End If
            End If
        Catch ex As ArgumentException
            If ex.ParamName <> "blockNum" Then Throw
        End Try
        Logger.Info($"IncomingHandler.LookupNewTransactions.StartGetBlock", $"Blockchain: {blockchain.Network}, Variant: {blockchain.VariantID}, Block: {nBlock}, Height: {blockchain.Height}")
        Dim trans = Await GlobalStaffingCrypto.Crypto.GetBlockTransactionsAsync(coins, nBlock, If(blockchain.Network = "WYRE", ULong.MaxValue, nBlock), True, True, CryptoExtDataHelper.CreateExtData(blockchain.VariantID)).ConfigureAwait(False)
        Logger.Info($"IncomingHandler.LookupNewTransactions.GotBlock", $"Blockchain: {blockchain.Network}, Variant: {blockchain.VariantID}, Block: {nBlock}, Height: {blockchain.Height}")
        If trans Is Nothing Then Return 0

        'trList = trans.Where(Function(x) CurrentAddressList.Overlaps(x.From.ToLower.Split(","c)) OrElse CurrentAddressList.Contains(x.To.ToLower)).ToList
        Dim trList = trans.Where(Function(x) x.To IsNot Nothing AndAlso _currentAddressList.ContainsKey(x.To.ToLower)).ToList
        For Each TE In trList
            If CommonIncomingTransactionHandler.SavedEvents.Contains(TE.TxID.ToLower & "-" & TE.To.ToLower & "-" & TE.LogIndex.ToString() & "-" & TE.BlockHash) Then Continue For
            SyncLock incomingTransferLog
                incomingTransferLog.Add($"{Now:yyyy.MM.dd HH:mm:ss.fff} - {blockchain.Network & If(blockchain.VariantID > 0, ":" & blockchain.VariantID.ToString(), "")}, nblk:{nBlock}, txID:{TE.TxID}, blkD:{TE.BlockDate:yyyy-MM-dd-HH:mm:ss}, coin:{TE.Coin.CoinCode}({TE.Coin.Network}), from:""{TE.From}"", to:""{TE.To}"", amount:{TE.Amount}{If(TE.LogIndex > 0, ", idx:" & TE.LogIndex.ToString, "")}")
            End SyncLock

            Await SaveTransferEvent(TE).ConfigureAwait(False)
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
        Logger.Info($"IncomingHandler.LookupNewTransactions.FinishBlock", $"Blockchain: {blockchain.Network}, Variant: {blockchain.VariantID}, Block: {nBlock}, Height: {blockchain.Height}")
        Return trList.Count
    End Function

    Public Async Function SaveTransferEvent(TE As TransferEvent) As Task
        Dim pList As List(Of SqlParameter) = {
            New SqlParameter("@amount", TE.Amount),
            New SqlParameter("@blockDate", TE.BlockDate),
            New SqlParameter("@blockNum", CLng(TE.BlockNumber)),
            New SqlParameter("@blockHash", TE.BlockHash),
            New SqlParameter("@coinCode", TE.Coin.CoinCode),
            New SqlParameter("@network", TE.Coin.Network),
            New SqlParameter("@fromAddress", TE.From),
            New SqlParameter("@gasLimit", CLng(TE.GasLimit)),
            New SqlParameter("@gasPrice", CLng(TE.GasPrice)),
            New SqlParameter("@nonce", CLng(TE.Nonce)),
            New SqlParameter("@toAddress", TE.To),
            New SqlParameter("@txID", TE.TxID),
            New SqlParameter("@logIndex", TE.LogIndex),
            New SqlParameter("@customerID", _currentAddressList(TE.To.ToLower()))
            }.ToList()
        If Not String.IsNullOrEmpty(TE.RawTx) Then
            pList.Add(New SqlParameter("@rawTx", TE.RawTx))
        End If
        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransferEvent", pList.ToArray()).ConfigureAwait(False)
    End Function

    Private Shared _lastSetBlockchainTime As DateTime = DateTime.MinValue

    Private Async Function ProcessSetLastBlockDB() As Task
        Await Task.Delay(TimeSpan.FromSeconds(1))
        Dim timeSinceLastCall = DateTime.Now - _lastSetBlockchainTime
        If timeSinceLastCall < TimeSpan.FromMinutes(1) Then
            Return
        End If

        Await BlockchainsSync.WaitAsync().ConfigureAwait(False)
        Try
            Dim currentLastBlocks = Blockchains.Where(Function(x) x.OldLastBlock <> x.LastBlock).ToList()

            If currentLastBlocks.Count = 0 Then Return

            Dim data = currentLastBlocks.Select(Function(b) New With {
                .blockchain = b.Network,
                .variant = b.VariantID,
                .lastblock = b.LastBlock,
                .oldLastblock = b.OldLastBlock
            }).ToList()
            Dim jsonData = Newtonsoft.Json.JsonConvert.SerializeObject(data)

            Dim pl = ParametersList.Create("jsonData", jsonData)
            Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBlockchainInfos", pl.ToArray()).ConfigureAwait(False)
            If dt IsNot Nothing AndAlso dt.Rows.Count > 0 Then
                UpdateBlockchainsFromDT(dt)
                _lastSetBlockchainTime = DateTime.Now
            End If
        Finally
            BlockchainsSync.Release()
        End Try
    End Function

    Protected Sub SetLastBlock(network As String, variantID As Integer, nBlock As Long)
        Dim b = Blockchains.FirstOrDefault(Function(x) x.Network.ToLower = network.ToLower AndAlso x.VariantID = variantID)
        If b IsNot Nothing Then
            b.LastBlock = nBlock
        Else
            Blockchains.Add(New BlockchainInfo() With {.Network = network, .VariantID = variantID, .LastBlock = nBlock, .OldLastBlock = nBlock})
        End If
    End Sub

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
            If coin Is Nothing Then
                wai.ToString()
                Continue For
            End If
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
                    'tm = SessionBasket.PollForCachedObj(key).ToString()
                Catch ex As Exception
                    Throw New Exception("Error getting BlockchainInfo", ex)
                End Try
            End If
            If DT IsNot Nothing Then
                UpdateBlockchainsFromDT(DT)
            End If
        Finally
            BlockchainsSync.Release()
        End Try
    End Function

    Private Shared Sub UpdateBlockchainsFromDT(DT As DataTable)
        Dim upd = DT.Select.Select(Function(x) New BlockchainInfo(x)).ToList()
        For Each U In upd
            Dim B = Blockchains.FirstOrDefault(Function(x) x.Network.ToLower = U.Network.ToLower AndAlso x.VariantID = U.VariantID)
            If U.LastBlock > 0 Then
                If B IsNot Nothing Then
                    B.LastBlock = Math.Min(B.LastBlock, U.LastBlock)
                    B.OldLastBlock = U.LastBlock
                Else
                    Blockchains.Add(New BlockchainInfo() With {.Network = U.Network, .VariantID = U.VariantID, .LastBlock = U.LastBlock, .OldLastBlock = U.LastBlock})
                End If
            End If
        Next
    End Sub

    Private Async Function ProcessRolledBack(B As BlockInfo) As Task
        'Try
        '    Dim CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        '    Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateRolledBackTransactions", {New SqlParameter("@blockHash", B.BlockHash)}).ConfigureAwait(False)
        'Catch ex As Exception
        '    Logger.Log($"NetworkRollbackHandler.ProcessRolledBack({B.Network}, {B.BlockNum}, {B.BlockHash})", ex)
        'End Try
    End Function

    Private Async Function SaveBlockInfo(blockchain As BlockchainInfo) As Task
        Dim _Blocks = Blocks($"{blockchain.Network.ToLower}_{blockchain.VariantID}").Values _
            .Where(Function(x) x.UpdateAction = eBlockInfoUpdate.Update) _
            .Select(Function(v) New With {.n = v.BlockNum, .h = v.BlockHash, .d = v.BlockDate, .a = v.UpdateAction}) _
            .ToList
        Await blocksSync.WaitAsync().ConfigureAwait(False)
        Dim dt As DataTable = Nothing
        Try
            Dim iFrom As Integer = 0, iTo As Integer = _Blocks.Count - 1
            Dim rm As BigInteger = 0
            Try
                rm = Blocks($"{blockchain.Network.ToLower}_{blockchain.VariantID}").Values _
                .Where(Function(x) x.UpdateAction = eBlockInfoUpdate.Remove).Max(Function(x) x.BlockNum)
            Catch
            End Try

            While iFrom <= iTo
                Dim data = _Blocks.Skip(iFrom).Take(500).ToList()
                iFrom += data.Count
                Dim dataStr = Newtonsoft.Json.JsonConvert.SerializeObject(data)
                dt = Await DB.ExecuteDTAsyncV2(CN, "spSaveBlockInfos", {New SqlParameter("@network", blockchain.Network), New SqlParameter("@chain", blockchain.VariantID), New SqlParameter("@removeOlder", CLng(rm)), New SqlParameter("@json", dataStr)}).ConfigureAwait(False)
            End While
        Finally
            Try
                If dt IsNot Nothing Then
                    Dim bi = dt.Select().Select(Function(x)
                                                    Return New BlockInfo With {
                                                    .BlockDate = x("blockDate"),
                                                    .BlockHash = x("blockHash"),
                                                    .BlockNum = New BigInteger(Convert.ToUInt64(x("blockNum"))),
                                                    .Chain = blockchain.VariantID,
                                                    .Network = blockchain.Network}
                                                End Function).ToList
                    Dim key = $"{blockchain.Network.ToLower()}_{blockchain.VariantID}"
                    Blocks(key) = bi.ToDictionary(Of ULong, BlockInfo)(Function(y) CULng(y.BlockNum), Function(z) z)
                End If
            Catch ex As Exception
                Logger.Log("IncomingHandler.SaveBlockInfo.Finally", ex)
            End Try
            blocksSync.Release()
        End Try
    End Function
End Class
