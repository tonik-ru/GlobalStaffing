Imports System.Numerics
Imports System.Runtime.Serialization
Imports System.Threading
Imports BitcoreClient.Model
Imports GlobalStaffingCrypto.Core
Imports Google.Protobuf
Imports Kaspa
Imports KaspaClient
Imports Kaspawalletd
Imports Kaspawalletd.kaspawalletd
Imports NBitcoin
Imports Nethereum.Hex.HexTypes
Imports Org.BouncyCastle.Crypto
Imports Org.BouncyCastle.Ocsp
Imports Org.BouncyCastle.Utilities.Encoders
Imports Protowire

Namespace BlockchainAccess.Kaspa

    Public Class KaspaAccessor
        Implements IBlockchainAccess, IGetWalletTransactions, IIsContractAddress, IGetBlockInfo

        Protected Property KaspadUrl As String
        Protected Property RestUrl As String
        Protected _nativeCoin As CryptoCoin
        Private _recommendedFeeRate As Dictionary(Of String, Decimal) = New Dictionary(Of String, Decimal)
        Protected _walletUrl As String
        'Protected _rc As KaspaRestClient
        Protected _rcBlocks As KaspaClient.BlocksClient


        'Protected Property restClient As KaspaRestClient


        Public Sub New(kaspadUrl As String)
            Me.New(kaspadUrl, "https://api.kaspa.org/", "66.216.18.211:8182")
        End Sub

        Public Sub New(kaspadUrl As String, restUrl As String, walletUrl As String)
            Me.KaspadUrl = kaspadUrl
            _walletUrl = walletUrl
            Me.RestUrl = restUrl
            _nativeCoin = New CryptoCoin With {.CoinCode = "KAS", .Decimals = 8, .Network = "KAS"}
            '_rc = GetRestClient()

            Dim fee = 1000D
            _recommendedFeeRate.Add("recommended", fee)
            _recommendedFeeRate.Add("safeLow", fee)
            _recommendedFeeRate.Add("average", fee)
            _recommendedFeeRate.Add("fast", fee)
            _recommendedFeeRate.Add("fastest", fee)
        End Sub

        'Protected Function GetRestClient() As KaspaRestClient
        '    'Return New KaspaRestClient(RestUrl, New Net.Http.HttpClient())
        '    If _rc Is Nothing Then
        '        Dim hc = New Net.Http.HttpClient()
        '        _rc = New KaspaRestClient(RestUrl, hc)
        '        _rc.ReadResponseAsString = True
        '    End If
        '    Return _rc
        'End Function

        Protected Function GetBlocksClient() As KaspaClient.BlocksClient
            Dim hc = New Net.Http.HttpClient()
            Dim _rc = New KaspaClient.BlocksClient(RestUrl, hc)
            _rc.ReadResponseAsString = True
            Return _rc
        End Function
        Protected Function GetClient() As KaspaClient.Client
            Dim hc = New Net.Http.HttpClient()
            Dim _rc = New KaspaClient.Client(RestUrl, hc)
            _rc.ReadResponseAsString = True
            Return _rc
        End Function
        Protected Function GetBluescoreClient() As KaspaClient.BluescoreClient
            Dim hc = New Net.Http.HttpClient()
            Dim _rc = New KaspaClient.BluescoreClient(RestUrl, hc)
            _rc.ReadResponseAsString = True
            Return _rc
        End Function
        Protected Function GetBlockdagClient() As KaspaClient.BlockdagClient
            Dim hc = New Net.Http.HttpClient()
            Dim _rc = New KaspaClient.BlockdagClient(RestUrl, hc)
            _rc.ReadResponseAsString = True
            Return _rc
        End Function
        Protected Function GetBalanceClient() As KaspaClient.BalanceClient
            Dim hc = New Net.Http.HttpClient()
            Dim _rc = New KaspaClient.BalanceClient(RestUrl, hc)
            _rc.ReadResponseAsString = True
            Return _rc
        End Function
        Protected Function GetTransactionsClient() As KaspaClient.TransactionsClient
            Dim hc = New Net.Http.HttpClient()
            Dim _rc = New KaspaClient.TransactionsClient(RestUrl, hc)
            _rc.ReadResponseAsString = True
            Return _rc
        End Function
        Protected Function GetSearchClient() As KaspaClient.SearchClient
            Dim hc = New Net.Http.HttpClient()
            Dim _rc = New KaspaClient.SearchClient(RestUrl, hc)
            _rc.ReadResponseAsString = True
            Return _rc
        End Function
        Protected Function GetCountClient() As KaspaClient.CountClient
            Dim hc = New Net.Http.HttpClient()
            Dim _rc = New KaspaClient.CountClient(RestUrl, hc)
            _rc.ReadResponseAsString = True
            Return _rc
        End Function

        'Protected Function GetStream() As Grpc.Core.AsyncDuplexStreamingCall(Of Protowire.KaspadMessage, Protowire.KaspadMessage)
        '    Dim client = New KaspadClient(KaspadUrl)
        '    Dim stream = client.Client.MessageStream()
        '    Return stream
        'End Function

        Protected Function GetWalletClient() As WalletClient
            Return New WalletClient(_walletUrl)
        End Function

        Public Function HexStringToByteArray(hex As String) As Byte()
            Dim nChars = hex.Length
            Dim bytes = New Byte(nChars / 2 - 1) {}
            For i As Integer = 0 To nChars - 1 Step 2
                bytes(i / 2) = Convert.ToByte(hex.Substring(i, 2), 16)
            Next
            Return bytes
        End Function

        'Public Async Function Test() As Task
        '    Dim blkList As New List(Of BlockModel)
        '    Dim trList As New List(Of TxModel)
        '    Try

        '        Dim rc = GetRestClient()
        '        Dim blk As BlockModel
        '        Dim hash = "d971146c33a174623fcc1b218bfcdeea41330107bf5d11fd81df28ffd99460ed"
        '        blk = Await rc.GetBlockAsync(hash, False).ConfigureAwait(False)
        '        Do
        '            blkList.Add(blk)
        '            If blk.Transactions IsNot Nothing AndAlso blk.Transactions.Any Then
        '                For Each T In blk.Transactions
        '                    Dim txID = T("verboseData")("transactionId").ToString
        '                    Await ExecuteWithRetry(Async Function()
        '                                               Dim tx = Await rc.GetTransactionAsync(txID, True, True, Endpoints__get_address_transactions__PreviousOutpointLookupMode.Light).ConfigureAwait(False)
        '                                               trList.Add(tx)
        '                                           End Function, 3).ConfigureAwait(False)
        '                Next
        '            End If
        '            If blk.VerboseData.ChildrenHashes.Any Then
        '                For Each hash In blk.VerboseData.ChildrenHashes
        '                    Dim b As BlockModel = Nothing
        '                    Await ExecuteWithRetry(Async Function()
        '                                               b = Await rc.GetBlockAsync(hash, False).ConfigureAwait(False)
        '                                           End Function, 3)
        '                    If b.VerboseData.IsChainBlock Then
        '                        blk = b
        '                        Exit For
        '                    End If
        '                Next
        '            End If
        '            Await Task.Delay(200).ConfigureAwait(False)
        '        Loop While blk.VerboseData.ChildrenHashes.Count > 0
        '    Catch ex As Exception
        '        ex.ToString()
        '    End Try
        'End Function

        'Public Async Function Test2() As Task
        '    'Using stream = GetStream()
        '    '    Dim msg = New KaspadMessage() With {
        '    '        .GetBlockRequest = New GetBlockRequestMessage() With {
        '    '            .Hash = "e4666ab9727aafeb1e3ec2b00396048f24b3735854cb2564fb4b39b2ac629d9d",
        '    '            .IncludeTransactions = True
        '    '        }
        '    '    }
        '    '    Await stream.RequestStream.WriteAsync(msg).ConfigureAwait(False)
        '    '    Await stream.ResponseStream.MoveNext(CancellationToken.None).ConfigureAwait(False)
        '    '    Dim resp = stream.ResponseStream.Current
        '    '    resp.ToString()
        '    'End Using
        'End Function

        Private Async Function ExecuteWithRetry(action As Func(Of Task), tryCount As Integer) As Task
            While tryCount > 0
                tryCount -= 1
                Try
                    Await action().ConfigureAwait(False)
                    Return
                Catch ex As Exception
                    If tryCount = 0 Then Throw New Exception("Persistent error exist", ex)
                End Try
            End While
        End Function

        Public Async Function GetTransactionByHash(coin As CryptoCoin, txID As String) As Task(Of TransferEvent) Implements IBlockchainAccess.GetTransactionByHash
            Dim bD = Await GetTransactionDetailsAsync(txID, coin).ConfigureAwait(False)
            If bD Is Nothing Then Return Nothing
            Dim te = New TransferEvent(coin, txID) With
            {
                .Amount = CDec(bD.amount),
                .From = bD.From,
                .GasLimit = bD.gasLimit,
                .GasPrice = bD.gasPrice,
                .Nonce = bD.Nonce,
                .RawBtcTx = Nothing,
                .[To] = bD.To,
                .BlockNumber = bD.blockNum
            }
            Return te
        End Function

        Public Async Function GetBlockTimestamp(blockNumber As BigInteger) As Task(Of Date) Implements IBlockchainAccess.GetBlockTimestamp
            Dim b As KaspaClient.BlockModel = Nothing
            Await ExecuteWithRetry(Async Function()
                                       Dim rc = GetBluescoreClient()
                                       Dim bc = Await rc.GetAsync(blockNumber, False).ConfigureAwait(False)
                                       b = bc.FirstOrDefault()
                                   End Function, 3).ConfigureAwait(False)
            If b Is Nothing Then Throw New ArgumentException("The block is not found", "blockNumber")
            Dim ts As ULong
            ULong.TryParse(b.Header.Timestamp, ts)
            Return #1/1/1970#.AddMilliseconds(ts)
        End Function

        Public Async Function GetLastBlockAsync() As Task(Of BigInteger) Implements IBlockchainAccess.GetLastBlockAsync
            Dim lb As BigInteger = Nothing
            Await ExecuteWithRetry(Async Function()
                                       Dim bdc = GetBlockdagClient()
                                       Dim bd = Await bdc.GetAsync().ConfigureAwait(False)
                                       Dim tryNext As Boolean = False
                                       Dim rc = GetClient()
                                       Try
                                           Dim b = Await rc.GetAsync(bd.TipHashes.First, False, False).ConfigureAwait(False)
                                           BigInteger.TryParse(b.VerboseData.BlueScore, lb)
                                       Catch ex As Exception
                                           If ex.Message.IndexOf("response was not expected (404)") Then
                                               tryNext = True
                                           End If
                                       End Try
                                       If tryNext Then
                                           Dim b = Await rc.GetAsync(bd.TipHashes.Skip(1).First, False, False).ConfigureAwait(False)
                                           BigInteger.TryParse(b.VerboseData.BlueScore, lb)
                                       End If
                                   End Function, 3).ConfigureAwait(False)
            Return lb
        End Function

        Public Async Function SendTransaction(privateKey As String, TE As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SendTransaction
            Using client = GetWalletClient()
                Dim req3 = New BroadcastRequest With {.IsDomain = False}
                req3.Transactions.Add(ByteString.FromBase64(TE.RawTx))
                Dim res = Await client.Client.BroadcastAsync(req3)
                Return TE
            End Using
        End Function

        Public Async Function PrepareSendAsync(fromAddress As String, privateKey As String, signerKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, possibleTxID As String, Optional Nonce As BigInteger? = Nothing, Optional gasLimit As BigInteger? = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent) Implements IBlockchainAccess.PrepareSendAsync
            Using client = GetWalletClient()
                Dim req1 = New CreateUnsignedTransactionsRequest With
                    {
                        .Address = toAddress,
                        .Amount = CULng(amount),
                        .Password = privateKey
                    }
                req1.From.Add(fromAddress)
                Dim txUnsigned As CreateUnsignedTransactionsResponse = Nothing
                Dim req1a As CreateUnsignedTransactionsRequest = Nothing
                Try
                    txUnsigned = Await client.Client.CreateUnsignedTransactionsAsync(req1)

                Catch ex As Exception
                    If ex.Message.IndexOf("Insufficient funds for send") >= 0 AndAlso allowDecreaseAmount Then
                        req1a = New CreateUnsignedTransactionsRequest With
                        {
                            .Address = toAddress,
                            .Amount = CULng(amount),
                            .Password = privateKey,
                            .IsSendAll = True
                        }
                        req1a.From.Add(fromAddress)
                    Else
                        Throw
                    End If
                End Try
                If req1a IsNot Nothing Then
                    txUnsigned = Await client.Client.CreateUnsignedTransactionsAsync(req1a).ConfigureAwait(False)
                End If
                Dim req2 = New SignRequest With {.Password = privateKey}
                req2.UnsignedTransactions.AddRange(txUnsigned.UnsignedTransactions)
                Dim rawTx = Await client.Client.SignAsync(req2)
                Return New TransferEvent(coin, txUnsigned.TxIDs.First()) With {.RawTx = rawTx.SignedTransactions.First().ToBase64(), .Amount = amount, .SignStatus = eSignTransactionStatus.FullSigned}
            End Using
        End Function

        Public Async Function GetBalanceAsync(incomingAddress As String, coin As CryptoCoin, Optional blockNumber As ULong = 0) As Task(Of BigInteger) Implements IBlockchainAccess.GetBalanceAsync
            Dim bal As BigInteger = Nothing
            If String.IsNullOrEmpty(incomingAddress) Then
                Throw New ArgumentNullException("incomingAddress")
            End If
            Await ExecuteWithRetry(Async Function()
                                       Dim rc = GetBalanceClient()
                                       Dim resp = Await rc.GetAsync(incomingAddress).ConfigureAwait(False)
                                       bal = resp.Balance
                                   End Function, 3).ConfigureAwait(False)
            Return bal
        End Function

        Public Async Function GetTransactionStatusAsync(TE As TransferEvent, pk As String, coin As CryptoCoin, Optional ConfirmationsNeeded As Integer = -1) As Task(Of Crypto.TransactionStatusResult) Implements IBlockchainAccess.GetTransactionStatusAsync
            If ConfirmationsNeeded < 0 Then ConfirmationsNeeded = GetReliableConfirmationCount()
            Dim bd = Await GetTransactionDetailsAsync(TE.TxID, coin).ConfigureAwait(False)
            If bd.Confirmations >= ConfirmationsNeeded Then Return New Crypto.TransactionStatusResult(2, bd.Confirmations, ConfirmationsNeeded) ' Completed
            Return New Crypto.TransactionStatusResult(4, bd.Confirmations, ConfirmationsNeeded) ' Processing
        End Function

        Public Async Function GetEstimateTransactionFeeAsync(privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, speed As String) As Task(Of BigInteger) Implements IBlockchainAccess.GetEstimateTransactionFeeAsync
            Return New BigInteger(10000)
        End Function

        Public Async Function CreateWallets(coin As CryptoCoin, name As String) As Task(Of List(Of NewWallet)) Implements IBlockchainAccess.CreateWallets
            Using client = GetWalletClient()
                Dim r = Await client.Client.NewAddressAsync(New NewAddressRequest())
                Return New List(Of NewWallet) From {New NewWallet With {.address = r.Address, .privateKey = r.Secret, .network = _nativeCoin.Network}}
            End Using
        End Function

        Public Async Function GetTransactionDetailsAsync(txID As String, coin As CryptoCoin) As Task(Of BlockchainDetail) Implements IBlockchainAccess.GetTransactionDetailsAsync
            Dim rc = GetClient()
            Dim T As TxModel = Nothing
            If txID.StartsWith("0x") Then txID = txID.Substring(2)
            Await ExecuteWithRetry(Async Function()
                                       T = Await rc.GetAsync(txID, Nothing, True, True, PreviousOutpointLookupMode.Light).ConfigureAwait(False)
                                   End Function, 3).ConfigureAwait(False)
            Dim ret As BlockchainDetail = Nothing
            If T IsNot Nothing Then
                Dim daaScore As ULong = 0
                Dim from = T.Inputs.Where(Function(x) x.Previous_outpoint_address <> Nothing).Select(Function(x) x.Previous_outpoint_address).Distinct.ToList
                ret = New BlockchainDetail() With {.Network = _nativeCoin.Network}
                If T.Block_hash.Count = 0 Then
                    ret.blockNum = 0
                Else
                    Dim B As BlockModel = Nothing
                    Await ExecuteWithRetry(Async Function()
                                               B = Await rc.GetAsync(T.Block_hash.First(), False, False).ConfigureAwait(False)
                                           End Function, 3).ConfigureAwait(False)
                    ULong.TryParse(B.Header.DaaScore, daaScore)
                    ULong.TryParse(B.Header.BlueScore, ret.blockNum)
                End If
                Dim outputs = T.Outputs.Where(Function(x) Not from.Contains(x.Script_public_key_address))
                Dim ou = outputs.Select(Function(x) New BlockchainDetail.BtcOutput With {.Address = x.Script_public_key_address, .Amount = x.Amount})
                ret.btcOutputs = ou.ToArray
                ret.amount = New BigInteger(outputs.Sum(Function(x) CDec(x.Amount)))
                ret.coinCode = _nativeCoin.CoinCode
                Dim height As ULong
                Dim bdc = GetBlockdagClient()
                Await ExecuteWithRetry(Async Function()
                                           Dim bd = Await bdc.GetAsync().ConfigureAwait(False)
                                           ULong.TryParse(bd.VirtualDaaScore, height)
                                       End Function, 3).ConfigureAwait(False)
                ret.Confirmations = New BigInteger(If(ret.blockNum.IsZero, 0UL, height - daaScore))
                If ret.Confirmations = 0 Then
                    ret.ConfirmStatus = -1
                ElseIf ret.Confirmations < GetReliableConfirmationCount() Then
                    ret.ConfirmStatus = 4
                Else
                    ret.ConfirmStatus = 2
                End If
                ret.ContractAddress = ""
                ret.From = String.Join(",", from)
                ret.gasLimit = 0
                ret.gasPrice = 1
                ret.gasUsed = If(T.Inputs.Count > 0, New BigInteger(T.Inputs.Sum(Function(x) CDec(x.Previous_outpoint_amount)) - T.Outputs.Sum(Function(x) CDec(x.Amount))), 0)
                ret.Nonce = 0
                ret.To = String.Join(",", outputs.Select(Function(x) x.Script_public_key_address))
                ret.txID = T.Transaction_id
            End If
            Return ret
        End Function

        Public Function GetAdjustInterval() As TimeSpan Implements IBlockchainAccess.GetAdjustInterval
            Return TimeSpan.FromMinutes(10)
        End Function

        Public Function AdjustGasPriceAsync(TE As TransferEvent, privateKey As String, signerKey As String, coin As CryptoCoin, Optional maxGasSpeed As String = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent) Implements IBlockchainAccess.AdjustGasPriceAsync
            Return Task.FromResult(TE)
        End Function

        Public Function PopulateCoinDecimalsAsync(coin As CryptoCoin) As Task Implements IBlockchainAccess.PopulateCoinDecimalsAsync
            coin.Decimals = _nativeCoin.Decimals
            Return Task.CompletedTask
        End Function

        Public Function GetWalletAddress(pk As String, coin As CryptoCoin) As Task(Of String) Implements IBlockchainAccess.GetWalletAddress
            Throw New NotImplementedException()
        End Function

        Public Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetNewTransactionsAsync
            Throw New NotImplementedException()
        End Function

        Public Function IsValidCoin(coin As CryptoCoin) As Boolean Implements IBlockchainAccess.IsValidCoin
            Return String.Compare(coin.Network, _nativeCoin.Network, True) = 0
        End Function

        Public Function GetAllTransactionsAsync(AddressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetAllTransactionsAsync
            Throw New NotImplementedException()
        End Function

        Public Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger)) Implements IBlockchainAccess.GetFeeRates
            Dim fee = 1000
            Dim output = New Dictionary(Of String, BigInteger)
            output.Add("recommended", New BigInteger(fee))
            output.Add("safeLow", New BigInteger(fee))
            output.Add("average", New BigInteger(fee))
            output.Add("fast", New BigInteger(fee))
            output.Add("fastest", New BigInteger(fee))

            Return Task.FromResult(output)
        End Function

        Public Function GetRecommendedFeeRates() As IDictionary(Of String, Decimal) Implements IBlockchainAccess.GetRecommendedFeeRates
            Return _recommendedFeeRate
        End Function

        Public Function GetGasMultiplier(coinCode As String) As Decimal Implements IBlockchainAccess.GetGasMultiplier
            Return 100000
        End Function

        Public Function FindStartBlock(dt As Date, zero As BigInteger) As Task(Of BigInteger) Implements IBlockchainAccess.FindStartBlock
            Throw New NotImplementedException()
        End Function

        Public Function NormalizeToAddress(toAddress As String, toCoin As CryptoCoin) As String Implements IBlockchainAccess.NormalizeToAddress
            Throw New NotImplementedException()
        End Function

        Public Function GetDefaultSpeed() As String Implements IBlockchainAccess.GetDefaultSpeed
            Return "average"
        End Function

        Public Async Function GetBlockTransactionsAsync(coins As List(Of CryptoCoin), startBlock As ULong, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetBlockTransactionsAsync
            Dim ret = New List(Of TransferEvent)
            Dim bc = GetBluescoreClient()
            Dim rc = GetClient()
            Dim sc = GetSearchClient()
            Dim blkList = Await Executor.ExecuteWithRetryAsync(Function() bc.GetAsync(startBlock, False), 3).ConfigureAwait(False)
            If Not blkList.Any Then Return ret
            Dim txIds As New HashSet(Of String)
            Dim Blocks As New List(Of BlockModel)
            For Each Hash In blkList.Select(Function(x) x.VerboseData.Hash)
                Dim B = Await Executor.ExecuteWithRetryAsync(Function() rc.GetAsync(Hash, False, False), 3)
                Blocks.Add(B)
                'If Not B.VerboseData.IsChainBlock Then Continue For
                If B.VerboseData.TransactionIds.Any Then
                    txIds.UnionWith(B.VerboseData.TransactionIds)
                End If
            Next
            Dim txList As New List(Of TxModel)
            While txIds.Any
                Dim idsToRemove = txIds.Take(40).ToList()
                txList.AddRange(Await Executor.ExecuteWithRetryAsync(Function() sc.PostAsync(Nothing,
                                                                   PreviousOutpointLookupMode.Light,
                                                                   AcceptanceMode.Accepted,
                                                                   New TxSearch() With {.TransactionIds = idsToRemove}), 3).ConfigureAwait(False))
                idsToRemove.ForEach(Sub(x) txIds.Remove(x))
            End While
            For Each T In txList
                Try
                    If T.Is_accepted = False Then Continue For
                    Dim from = New List(Of String)
                    If T.Inputs IsNot Nothing Then
                        from.AddRange(T.Inputs.Where(Function(x) Not String.IsNullOrEmpty(x.Previous_outpoint_address)).Select(Function(x) x.Previous_outpoint_address.ToLower).Distinct)
                    End If
                    Dim fromAddress = String.Join(",", from)
                    If T.Outputs?.Any Then
                        ret.AddRange(T.Outputs.Where(Function(x) x.Script_public_key_address Is Nothing OrElse Not from.Contains(x.Script_public_key_address.ToLower)).
                                             Select(Function(x)
                                                        Dim B = Blocks.FirstOrDefault(Function(y) T.Block_hash.Contains(y.VerboseData.Hash))
                                                        Return New TransferEvent(_nativeCoin, T.Transaction_id) With {
                                                            .Amount = CDec(x.Amount),
                                                            .BlockDate = New DateTime(#1/1/1970#.AddMilliseconds(CULng(B.Header.Timestamp)).Ticks, DateTimeKind.Utc).ToLocalTime,
                                                            .BlockNumber = CULng(B.Header.BlueScore),
                                                            .BlockHash = B.VerboseData.Hash,
                                                            .From = fromAddress,
                                                            .[To] = x.Script_public_key_address,
                                                            .LogIndex = x.Index
                                                        }
                                                    End Function))
                    End If
                Catch ex As Exception
                    Throw New KaspaException(T.Block_hash.First, T, ex)
                End Try
            Next

            Return ret
        End Function

        Public Function GetActiveWalletsAsync(incomingAddresses As List(Of String), startblock As BigInteger, endBlock As BigInteger) As Task(Of List(Of String)) Implements IBlockchainAccess.GetActiveWalletsAsync
            Throw New NotImplementedException()
        End Function

        Public Function GetReliableConfirmationCount() As Integer Implements IBlockchainAccess.GetReliableConfirmationCount
            Return 60
        End Function

        Public Function SignTransaction(coin As CryptoCoin, privateKey As String, te As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SignTransaction
            Throw New NotImplementedException()
        End Function

        Public Function GetWaitAdjustCancelled() As Boolean Implements IBlockchainAccess.GetWaitAdjustCancelled
            Return True
        End Function

        Private Function ParseTxModelToTransactionInfo(isIncome As Boolean, tx As TxModel, walletAddress As String) As TransactionInfo
            Dim amount As BigInteger = 0
            Dim txs As IEnumerable(Of TxOutput)
            If isIncome Then
                txs = tx.Outputs.Where(Function(x) String.Equals(x.Script_public_key_address, walletAddress, StringComparison.OrdinalIgnoreCase))
            Else
                txs = tx.Outputs.Where(Function(x) Not String.Equals(x.Script_public_key_address, walletAddress, StringComparison.OrdinalIgnoreCase))
            End If
            For Each txO In txs
                amount += txO.Amount
            Next
            Return New TransactionInfo With {
                .Date = #1/1/1970#.AddMilliseconds(tx.Block_time).ToLocalTime(),
                .IsIncoming = isIncome,
                .Amount = amount.ToDecimalWithPrecision(_nativeCoin.Decimals)
            }
        End Function

        Public Async Function GetWalletTransactionsAsync(walletAddress As String, coins As List(Of CryptoCoin)) As Task(Of WalletDetails) Implements IGetWalletTransactions.GetWalletTransactionsAsync
            Dim coin = coins.First()
            Dim acceptedTrxs As New Dictionary(Of String, TxModel)
            Dim firstTx As TxModel = Nothing
            Dim inCount = 0, outCount = 0, offset = 0, bucketSize = 50
            Dim lastTis As New List(Of TransactionInfo)
            Dim tc = GetTransactionsClient()
            Dim cc = GetCountClient()
            While acceptedTrxs.Count < 100
                Dim lastTxs = Await Executor.ExecuteWithRetryAsync(Function() tc.GetAsync(walletAddress, bucketSize, offset, Nothing, PreviousOutpointLookupMode.Light), 3).ConfigureAwait(False)
                For Each tx As TxModel In lastTxs
                    If Not tx.Is_accepted OrElse acceptedTrxs.ContainsKey(tx.Transaction_id) Then Continue For
                    acceptedTrxs.Add(tx.Transaction_id, tx)
                    Dim isIncome = tx.Inputs?.FirstOrDefault(Function(x) String.Equals(walletAddress, x.Previous_outpoint_address, StringComparison.OrdinalIgnoreCase)) Is Nothing
                    If isIncome Then
                        inCount += 1
                    Else
                        outCount += 1
                    End If
                    Dim lastTi = ParseTxModelToTransactionInfo(isIncome, tx, walletAddress)
                    If lastTi IsNot Nothing Then
                        lastTis.Add(lastTi)
                    End If
                    firstTx = tx
                Next
                If lastTxs Is Nothing OrElse Not lastTxs.Any() Then
                    Exit While
                End If
                offset += bucketSize
            End While

            If acceptedTrxs.Count = 0 Then
                Return New WalletDetails({coin}, GetExplorerUrl(walletAddress))
            End If

            If acceptedTrxs.Count >= 100 Then
                For i As Integer = 0 To 2
                    Dim firstTxRes = Await Executor.ExecuteWithRetryAsync(Async Function()
                                                                              Dim cnt = Await cc.GetAsync(walletAddress)
                                                                              Return Await tc.GetAsync(walletAddress, 1, cnt.Total - 1, Nothing, PreviousOutpointLookupMode.No)
                                                                          End Function, 3).ConfigureAwait(False)
                    Dim fTx = firstTxRes?.FirstOrDefault()
                    If fTx IsNot Nothing Then
                        firstTx = fTx
                        Exit For
                    End If
                Next
            End If

            Return New WalletDetails(
                {
                    New WalletCoinDetails() With {
                        .Balance = (Await GetBalanceAsync(walletAddress, coin).ConfigureAwait(False)).ToDecimalWithPrecision(coin.Decimals),
                        .Coin = coin,
                        .LastTransactions = lastTis.Take(10).ToList()
                    }
                }.ToList(),
                GetExplorerUrl(walletAddress)
            ) With {
                .firstTxDate = #1/1/1970#.AddMilliseconds(firstTx.Block_time).ToLocalTime(),
                .incomingTransactionCount = inCount,
                .outcomingTransactionCount = outCount
            }

        End Function

        Private Function GetExplorerUrl(walledAddress As String) As String
            Return $"https://explorer.kaspa.org/addresses/{walledAddress}"
        End Function

        Public Function IsContractAddress(address As String) As Task(Of Boolean) Implements IIsContractAddress.IsContractAddress
            Return Task.FromResult(False)
        End Function

        Public Async Function GetBlockInfo(blockNum As BigInteger, blockHash As String) As Task(Of BlockInfo) Implements IGetBlockInfo.GetBlockInfo
            Dim B As BlockModel
            Dim _rc = GetBluescoreClient()
            Dim rc = GetClient()
            If String.IsNullOrEmpty(blockHash) Then
                Dim bc = Await _rc.GetAsync(CType(blockNum, ULong), False).ConfigureAwait(False)
                B = bc.FirstOrDefault()
                If B Is Nothing Then
                    Throw New ArgumentException($"The block {blockNum} is not found", "blockNum")
                End If
                'B = Await Executor.ExecuteWithRetryAsync(Function() _rc.GetBlockAsync(B.VerboseData.Hash, False), 3).ConfigureAwait(False)
            Else
                B = Await Executor.ExecuteWithRetryAsync(Function() rc.GetAsync(blockHash, False, False), 3).ConfigureAwait(False)
            End If
            Dim ret As New BlockInfo With {
                .BlockDate = #1/1/1970#.AddMilliseconds(CULng(B.Header.Timestamp)),
                .BlockHash = B.VerboseData.Hash,
                .BlockNum = B.VerboseData.BlueScore,
                .ParentBlockHashes = B.Header.Parents.SelectMany(Function(x) x.ParentHashes).Distinct.ToList
            }
            Return ret
        End Function

        <Serializable>
        Private Class KaspaException
            Inherits Exception

            Private hash As String
            Private t As TxModel
            Private ex As Exception

            Public Sub New(hash As String, t As TxModel, ex As Exception)
                Me.hash = hash
                Me.t = t
                Me.ex = ex
            End Sub

            Public Overrides ReadOnly Property Message As String
                Get
                    Return $"Exception thrown while getting Kaspa transaction {t.Transaction_id} from block {hash}"
                End Get
            End Property

        End Class
    End Class
End Namespace
