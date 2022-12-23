Imports System.CodeDom
Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Threading
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports WyreApi.Model

<WorkingPeriod(30, 300)>
Public Class IncomingHandler
    Inherits CommonHandlerBase

    Protected Shared Blockchains As New List(Of BlockchainInfo)

    Protected Shared AllAddresses As New HashSet(Of String)
    Public Shared AddressListValid As Boolean
    Public Shared WalletAppInfos As List(Of WalletAppInfo)
    Protected CurrentAddressList As HashSet(Of String)
    Protected CurrentWalletInfos As List(Of WalletAppInfo)
    Private Shared BlockchainsSync As New SemaphoreSlim(1, 1)

    Protected LastAppID As Integer = 0

    Protected Class BlockchainInfo
        Friend ct As CancellationToken
        Public Property Height As ULong
        Public Property Network As String
        Public Property VariantID As Integer
        Public Property LastBlock As Long
        Public Property Task As Task
    End Class

    Shared Sub New()
        Dim CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim dt = GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetBlockchainInfo", {}).GetAwaiter().GetResult()
        Blockchains = dt.Select.Select(Function(x) New BlockchainInfo() With {.Network = x("blockchain").ToString(), .VariantID = GlobalStaffing.Common.ConvertInteger(x("variant")), .LastBlock = GlobalStaffing.Common.ConvertLong(x("lastBlock"))}).ToList
        Dim networks = GetCoinList().GetAwaiter().GetResult().Select(Function(x) x.Network).Distinct.ToList
        For Each nw In networks
            If nw <> "WYRE" Then
                If Blockchains.FirstOrDefault(Function(x) x.Network.ToLower = nw.ToLower) Is Nothing Then
                    Blockchains.Add(New BlockchainInfo() With {.Network = nw, .VariantID = 0, .LastBlock = 0})
                End If
            Else
                ' get all themes existing in customers as available variants for wyre blockchain
                dt = GlobalStaffing.DB.ExecuteTextDTAsync(CN, "select distinct themeID from customer", {}).GetAwaiter().GetResult()
                Dim vars = dt.Select().Select(Function(x) New BlockchainInfo() With {.Network = nw, .VariantID = GlobalStaffing.Common.ConvertInteger(x("themeID")), .LastBlock = 0})
                For Each v In vars
                    If Blockchains.FirstOrDefault(Function(x) x.Network.ToLower = v.Network.ToLower AndAlso x.VariantID = v.VariantID) Is Nothing Then
                        Blockchains.Add(v)
                    End If
                Next
            End If
        Next
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        Try
            Await RefreshBlockchainInfo().ConfigureAwait(False)
            Await GetAddressList().ConfigureAwait(False)
            If CurrentAddressList.Count = 0 Then Return

            Blockchains.ForEach(Sub(x)
                                    If x.Task Is Nothing OrElse x.Task.IsCompleted OrElse x.Task.IsCanceled OrElse x.Task.IsFaulted Then
                                        Dim cts As New CancellationTokenSource

                                        Dim t = Async Function()

                                                    Do
                                                        If x.ct.IsCancellationRequested Then
                                                            x.ct.ThrowIfCancellationRequested()
                                                        End If
                                                        Dim cnt = Await ProcessBlockchain(x).ConfigureAwait(False)
                                                        If cnt > 0 Then
                                                            Await IncomingTransactionHandler.ClearEvents().ConfigureAwait(False)
                                                        End If
                                                    Loop While (x.Height > x.LastBlock)
                                                End Function
                                        x.ct = cts.Token
                                        x.Task = Task.Run(t, x.ct)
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

    Protected Async Function ProcessBlockchain(blockchain As BlockchainInfo) As Task(Of Integer)
        Try
            Dim sameBlockchainCoins = CoinList.Where(Function(x) x.Network.ToLower = blockchain.Network.ToLower).ToList()
            If Not sameBlockchainCoins.Any() Then Return 0

            Dim coin = sameBlockchainCoins.First()

            Dim startBlock = blockchain.LastBlock + 1
            blockchain.Height = Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(coin, CryptoExtDataHelper.CreateExtData(blockchain.VariantID)).ConfigureAwait(False)
            Dim lastBlockRead = blockchain.Height - GetDelayedDepth(blockchain)
            If startBlock = 1 Then
                startBlock = lastBlockRead - If(blockchain.Network = "WYRE", 86400000, 1000)
            End If
            Dim ret As Integer = 0
            If (blockchain.Height - blockchain.LastBlock) < 10 Then
                startBlock -= GetReorgDepth(blockchain)
            End If
            If startBlock < 1 Then startBlock = 1
            If blockchain.Network = "WYRE" Then
                If blockchain.ct.IsCancellationRequested Then
                    blockchain.ct.ThrowIfCancellationRequested()
                End If
                If startBlock <= lastBlockRead Then
                    ret += Await LookupNewTransactions(blockchain, sameBlockchainCoins, startBlock).ConfigureAwait(False)
                End If
            Else
                For b As Long = startBlock To Math.Min(startBlock + 20, lastBlockRead)
                    If blockchain.ct.IsCancellationRequested Then
                        blockchain.ct.ThrowIfCancellationRequested()
                    End If
                    If b <= lastBlockRead Then
                        ret += Await LookupNewTransactions(blockchain, sameBlockchainCoins, b).ConfigureAwait(False)
                    End If
                Next
            End If
            Return ret
        Catch ex As TaskNotReadyException
            Logger.Info("IncomingHandler.ProcessBlockchain", $"MintTransaction not found: {ex.TxId}")
        Catch ex As Exception
            Logger.Log($"IncomingHandler.ProcessBlockchain, Network: {blockchain.Network}", ex)
        End Try
        Return 0
    End Function

    Private Function GetReorgDepth(blockchain As BlockchainInfo) As Long
        Select Case blockchain.Network
            Case "BTC"
                Return 1
            Case "ETH"
                Return 7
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
            Case Else
                Return 0
        End Select
    End Function

    Protected Async Function LookupNewTransactions(blockchain As BlockchainInfo, coins As List(Of GlobalStaffingCrypto.CryptoCoin), nBlock As ULong) As Task(Of Integer)
        Dim trans As List(Of TransferEvent) = Nothing
        Dim trList As List(Of TransferEvent) = Nothing
        Try
            Try
                trans = Await GlobalStaffingCrypto.Crypto.GetBlockTransactionsAsync(coins, nBlock, If(blockchain.Network = "WYRE", ULong.MaxValue, nBlock), True, True, CryptoExtDataHelper.CreateExtData(blockchain.VariantID)).ConfigureAwait(False)
            Catch ex As GlobalStaffingCrypto.NodeNotReadyException
                Return 0
            End Try
            If trans IsNot Nothing Then

                'trList = trans.Where(Function(x) CurrentAddressList.Overlaps(x.From.ToLower.Split(","c)) OrElse CurrentAddressList.Contains(x.To.ToLower)).ToList
                trList = trans.Where(Function(x) CurrentAddressList.Contains(x.To.ToLower)).ToList
                For Each TE In trList
                    If Not IncomingTransactionHandler.SavedEvents.Contains(TE.TxID.ToLower & "-" & TE.To.ToLower) Then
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
                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransferEvent", pList.ToArray()).ConfigureAwait(False)
                    End If
                Next
                If blockchain.Network = "WYRE" Then
                    If trList.Count > 0 Then
                        blockchain.Height = trList.Max(Function(x) CULng(x.BlockNumber))
                        nBlock = blockchain.Height
                    Else
                        nBlock = blockchain.LastBlock
                    End If
                End If
            End If
            If blockchain.LastBlock < nBlock Then
                Await SetLastBlock(blockchain.Network, blockchain.VariantID, nBlock).ConfigureAwait(False)
            End If
            'If trList.Count > 0 Then
            '    'Await IncomingTransactionHandler.ClearEvents().ConfigureAwait(False)
            'End If
            Return If(trList, New List(Of TransferEvent)).Count
        Catch ex As Exception
            ex.ToString()
        End Try
        Return 0
    End Function

    Protected Async Function SetLastBlock(network As String, variantID As Integer, nBlock As Long) As Task(Of Task)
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

    Protected Async Function GetAddressList() As Task(Of Task)
        Await AddressListSync.WaitAsync().ConfigureAwait(False)
        Try
            Dim ret As New HashSet(Of String)
            Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetLastAppID", {}).ConfigureAwait(False)
            Dim newID = CInt(dt.Rows(0)("maxID"))
            If newID <> LastAppID Then
                AllAddresses.Clear()
                LastAppID = newID
            End If
            If AllAddresses.Count = 0 Then
                Await UpdateAddressList().ConfigureAwait(False)
            End If
            ' create snapshot to use resultset locally in multitasking environment
            ' so we can finish lookups in started tasks with old version of list
            ' while new version will be loaded for upcoming tasks
            ' WARNING: this may significally reduce free memory in case we have huge list and many tasks using it
            ' even if new addresses will not come too often because every task will dublicate whole list
            ret.UnionWith(AllAddresses)
            CurrentAddressList = ret
            CurrentWalletInfos = New List(Of WalletAppInfo)(WalletAppInfos)
        Catch ex As Exception
            Logger.Log("IncomingHandler.UpdateAddressList", ex)
        Finally
            AddressListSync.Release()
        End Try
    End Function
    Private Async Function UpdateAddressList() As Task(Of Task)
        Try
            If AllAddresses.Count = 0 Then 'Clear hashset to reload addresses
                Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetAllWallets", {}).ConfigureAwait(False)
                If dt.Rows.Count > 0 Then
                    WalletAppInfos = dt.Select().Select(Function(x) New WalletAppInfo(x)).ToList
                    AllAddresses.UnionWith(WalletAppInfos.Where(Function(w) Not String.IsNullOrEmpty(w.address)).Select(Function(x) x.address.ToLower()))
                    AllAddresses.UnionWith(WalletAppInfos.Where(Function(w) Not String.IsNullOrEmpty(w.bbAddress)).Select(Function(x) x.bbAddress.ToLower()))
                End If
            End If
        Catch ex As Exception
            Logger.Log("IncomingHandler.UpdateAddressList", ex)
        End Try
    End Function
    Private Shared Async Function RefreshBlockchainInfo() As Task(Of Task)
        Await BlockchainsSync.WaitAsync()
        Try
            Dim DT As DataTable = Nothing
            Dim key As String = "BlockchainInfo"
            Dim cache As NamedCache = CacheFactory.GetCache(SessionBasket.CacheName)
            Dim tm As String = cache.Retrieve(key, False)
            If String.IsNullOrEmpty(tm) Then
                Try
                    cache.Insert("lock-" & key, BlockchainsSync, New CreatePolicy(2), False, False)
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
                Dim upd = DT.Select.Select(Function(x) New BlockchainInfo() With {.Network = x("blockchain").ToString(), .VariantID = GlobalStaffing.Common.ConvertInteger(x("variant")), .LastBlock = GlobalStaffing.Common.ConvertLong(x("lastBlock"))}).ToList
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

End Class
