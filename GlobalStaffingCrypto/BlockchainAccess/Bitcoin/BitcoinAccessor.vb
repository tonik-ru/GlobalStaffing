Option Strict On
Imports System.Threading
Imports System.Net
Imports System.Net.Http
Imports System.Numerics
Imports BitcoreClient
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.Core
Imports NBitcoin
Imports NBitcoin.Protocol
Imports NBitcoin.RPC
Imports Nethereum.Hex.HexTypes
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq
Imports GlobalStaffingCrypto.BlockchainAccess.Model
Imports GlobalStaffingCrypto.EthDTO
Imports NBitcoin.Altcoins.HashX11
Imports Nethereum.Hex.HexConvertors.Extensions
Imports GlobalStaffingCrypto.Models
Imports GlobalStaffingCrypto.BlockchainAccess.Signer

Namespace BlockchainAccess.Bitcoin
    Public Class BitcoinAccessor
        Implements IBlockchainAccess, IGetWalletTransactions, IIsContractAddress, IGetBlockInfo

        Protected _nodeUrl As String
        Protected _rpcUrl As String
        Protected _rpcUsername As String
        Protected _rpcPassword As String
        Protected _insightUrl As String

        Protected _defaultFeeRate As String = "average"
        Protected _recommendedFeeRate As New Dictionary(Of String, Decimal)
        Protected _nodeAccessLimit As New SemaphoreSlim(10, 10)
        Protected _blockDates As New Dictionary(Of BigInteger, DateTime)
        Protected _blockRemoveDates As New Dictionary(Of BigInteger, DateTime)
        Protected _blockDatesLock As New SemaphoreSlim(1, 1)

        Protected _nativeCoin As CryptoCoin

        'Protected _network As Network = NBitcoin.Network.Main
        Protected Network As Network = NBitcoin.Network.Main
        Protected _bitcoreClient As BitcoreApiClient
        Protected _signerClient As SignerApi.SignerApiClient
        Public Sub New(nodeUrl As String, rpcUrl As String, rpcUsername As String, rpcPassword As String, bitcoreUrl As String, bitcoreClient As BitcoreApiClient, defaultFeeRate As String, signerClient As SignerApi.SignerApiClient)
            _nodeUrl = nodeUrl
            _rpcUrl = rpcUrl
            _rpcUsername = rpcUsername
            _rpcPassword = rpcPassword
            _insightUrl = bitcoreUrl
            _defaultFeeRate = defaultFeeRate
            _bitcoreClient = bitcoreClient
            _signerClient = signerClient

            _nativeCoin = New CryptoCoin With {.CoinCode = "BTC", .Decimals = 8, .Network = "BTC"}
            Init()
        End Sub

        Protected Overridable Sub Init()
            Dim tmpFeeRate = GetDefaultFeeRates()

            For Each k In tmpFeeRate.Keys.ToList()
                _recommendedFeeRate($"{k}{_nativeCoin.Network}") = tmpFeeRate(k)
            Next

            Dim client = GetRpcClient()
            client.HttpClient.Timeout = TimeSpan.FromSeconds(60)
        End Sub

        Protected Overridable Function GetDefaultFeeRates() As Dictionary(Of String, Decimal)
            Dim tmpFeeRate = New Dictionary(Of String, Decimal)()
            tmpFeeRate("safeLow") = 60
            tmpFeeRate("average") = 80
            tmpFeeRate("fast") = 86
            tmpFeeRate("fastest") = 90
            Return tmpFeeRate
        End Function

        Protected Function GetRpcClient() As RPCClient
            Return New RPCClient($"{_rpcUsername}:{_rpcPassword}", _rpcUrl, Network)
        End Function

        Public Async Function GetBalanceAsync(address As String, coin As CryptoCoin, Optional blockNumber As ULong = 0) As Task(Of BigInteger) Implements IBlockchainAccess.GetBalanceAsync
            Using Await _nodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
                Dim r = Await _bitcoreClient.GetAddressBalance(address, blockNumber).ConfigureAwait(False)
                Return r.Confirmed
            End Using
        End Function

        Public Function CreateWallets(coin As CryptoCoin, name As String) As Task(Of List(Of NewWallet)) Implements IBlockchainAccess.CreateWallets
            Dim wallet As New NewWallet
            Dim k As New Key
            wallet.privateKey = k.GetWif(Network).ToString
            wallet.address = k.GetWif(Network).GetAddress(ScriptPubKeyType.Legacy).ToString
            Return Task.FromResult(New List(Of NewWallet) From {wallet})
        End Function

        Public Async Function CreateWallet() As Task(Of NewWallet)
            Dim r = Await CreateWallets(_nativeCoin, Nothing).ConfigureAwait(False)
            Return r.First()
        End Function

        Private Async Function GetUtxoList(address As String, amount As Decimal, feeRate As String, Optional getFullList As Boolean = False) As Task(Of IEnumerable(Of Coin))
            Dim height = Await GetBlockCount.ConfigureAwait(False)
            Dim res = Await GetAllUtxo(address).ConfigureAwait(False)
            'we don't want current block here? why?
            Dim allList = res.Select(Function(x) New With {.isMempool = If(CInt(x.MintHeight) > 0, 1, 0), .coin = New Coin(uint256.Parse(x.MintTxid), CUInt(x.MintIndex), New Money(x.Value), Script.FromHex(x.Script))}).ToList()
            Dim list = res.Where(Function(x) x.MintHeight <= height AndAlso x.MintHeight > 0 AndAlso x.SpentHeight = -2).Select(Function(x) New With {.isMempool = If(CInt(x.MintHeight) > 0, 1, 0), .coin = New Coin(uint256.Parse(x.MintTxid), CUInt(x.MintIndex), New Money(x.Value), Script.FromHex(x.Script))}).ToList()
            'If list.Count = 0 OrElse list.Count >= 20 Then Return list

            Dim fr As Decimal = GetFeeRateByKey(feeRate)
            Dim fee = fr * 226D
            Dim sortedList = list.OrderByDescending(Function(x) x.isMempool).ThenByDescending(Function(x) x.coin.Amount).ToList()
            If getFullList Then Return sortedList.Where(Function(x) x.isMempool > 0).Select(Function(x) x.coin).ToList()
            Dim coinList As New List(Of Coin)
            For Each item In sortedList
                coinList.Add(item.coin)

                Dim targetAmount = amount + fr * (100 * (coinList.Count) + 226D)

                If coinList.Sum(Function(x) x.Amount.ToDecimal(MoneyUnit.Satoshi)) > targetAmount Then
                    Exit For
                End If
            Next
            Return coinList
        End Function

        Public Function EstimateFeeAsync(privateKey As String, toAddress As String, amount As Decimal, feeRate As String) As Task(Of BigInteger)
            Return GetEstimateTransactionFeeAsync(privateKey, toAddress, _nativeCoin, amount, feeRate)
        End Function

        Public Async Function GetEstimateTransactionFeeAsync(privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, feeRate As String) As Task(Of BigInteger) Implements IBlockchainAccess.GetEstimateTransactionFeeAsync
            'Dim key As New BitcoinSecret(privateKey, Network)
            Dim fromAddress = GetWalletAddress(privateKey)
            If String.IsNullOrEmpty(toAddress) Then
                toAddress = fromAddress
            End If
            Dim Coins = (Await GetUtxoList(fromAddress, amount, feeRate).ConfigureAwait(False)).ToList
            Dim AvailableAmount = Coins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.Satoshi))
            If AvailableAmount < amount Then
                Return Nothing
            End If
            Dim builder = CreateTransactionBuilder()
            Dim t As Transaction = Nothing
            Dim missing As NBitcoin.Money = Nothing
            Try
                t = builder.AddCoins(Coins).Send(BitcoinAddress.Create(toAddress, Network), New Money(amount, MoneyUnit.Satoshi)) _
                    .SetChange(BitcoinAddress.Create(fromAddress, Network)).SendEstimatedFees(New FeeRate(GetFeeRateByKey(feeRate))) _
                    .BuildTransaction(True)
            Catch ex As NBitcoin.NotEnoughFundsException
                missing = CType(ex.Missing, Money)
            Catch ex As Exception
                Return Nothing
            End Try

            If missing IsNot Nothing Then
                Return Await EstimateFeeAsync(privateKey, toAddress, amount - missing.ToUnit(MoneyUnit.Satoshi), feeRate).ConfigureAwait(False)
            End If

            If t Is Nothing Then Return Nothing
            Return t.GetFee(Coins.ToArray).Satoshi
        End Function

        Public Async Function PrepareSendAsync(fromAddress As String, privateKey As String, signerKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, feeRate As String, possibleTxID As String, Optional Nonce As BigInteger? = Nothing, Optional fee As BigInteger? = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent) Implements IBlockchainAccess.PrepareSendAsync
            Return Await PrepareSend2Async(fromAddress, privateKey, toAddress, coin, amount, feeRate, Nonce:=If(Nonce, 0), fee:=fee?.ToHexBigInteger, allowDecreaseAmount:=allowDecreaseAmount).ConfigureAwait(False)
        End Function

        Public Async Function PrepareSend2Async(fromAddress As String, privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, feeRate As String, Optional tryCount As Integer = 3, Optional Nonce As BigInteger = Nothing, Optional fee As HexBigInteger = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent)
            Dim key() = New ISecret() {}
            'do not add mpc key
            If Not String.IsNullOrEmpty(privateKey) AndAlso privateKey.Length < 512 Then
                key = {New BitcoinSecret(privateKey, Network)}
            End If
            'Dim key As New BitcoinSecret(privateKey, Network)
            Dim listCoins = (Await GetUtxoList(fromAddress, 0, feeRate, True).ConfigureAwait(False)).ToList
            'Dim tempAmount As Decimal = amount
            'If fee IsNot Nothing Then
            '    tempAmount += CDec(fee.Value * 2)
            'End If
            Dim AvailableAmount = listCoins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.Satoshi))
            If AvailableAmount < amount Then
                Dim neededAmount = (amount + GetFeeRateByKey(feeRate) * 226) / CDec(Math.Pow(10, coin.Decimals))
                Dim btcAmount = amount / CDec(Math.Pow(10, coin.Decimals))
                Throw New Exception("Not enough funds to send transaction + fee. Available amount: " & listCoins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.BTC)).ToString() & " Needed: " & neededAmount.ToString() & " (amount: " & btcAmount.ToString() & " + fee: " & (neededAmount - btcAmount).ToString() & ")")
            End If
            Dim builder = CreateTransactionBuilder()
            builder.OptInRBF = True
            Dim Coins = New Queue(Of Coin)(listCoins)
            Dim t As NBitcoin.Transaction = Nothing
            Dim toA = BitcoinAddress.Create(toAddress, Network)
            Dim sentAmount As Decimal = 0
            Try

                builder.DustPrevention = True
                builder.AddKeys(key)
                If fee Is Nothing Then
                    builder.SendEstimatedFees(New FeeRate(GetFeeRateByKey(feeRate)))
                Else
                    builder.SendFees(New Money(fee.ToUlong))
                End If
                'If allowDecreaseAmount Then ' means we have to send dust transaction
                '    builder.AddCoins(listCoins).SendAllRemaining(toA)
                '    Try
                '        t = builder.BuildTransaction(True)
                '    Catch ex As NBitcoin.NotEnoughFundsException

                '    End Try
                '    If t IsNot Nothing Then
                '        Dim out = t.Outputs.FirstOrDefault(Function(x) x.ScriptPubKey = toA.ScriptPubKey)
                '        sentAmount = CDec(out?.Value.Satoshi)
                '    End If
                'Else
                builder.Send(toA, New Money(amount, MoneyUnit.Satoshi)) _
                        .SetChange(BitcoinAddress.Create(fromAddress, Network))

                Dim enoughFunds As Boolean
                While (Coins.Count > 0)
                    Dim C = Coins.Dequeue()
                    builder.AddCoin(C)
                    sentAmount += C.Amount.Satoshi
                    enoughFunds = True
                    If (listCoins.Count < 10 OrElse Coins.Count = 0) AndAlso sentAmount >= amount Then
                        Try
                            t = builder.BuildTransaction(True)
                        Catch ex As NBitcoin.NotEnoughFundsException
                            enoughFunds = False 'looking for last iteration
                        End Try
                    End If
                    If t IsNot Nothing Then
                        Dim out = t.Outputs.FirstOrDefault(Function(x) x.ScriptPubKey = toA.ScriptPubKey)
                        sentAmount = CDec(out?.Value.Satoshi)
                        Exit While
                    End If
                End While
                'End If
                If t Is Nothing AndAlso allowDecreaseAmount AndAlso enoughFunds = False Then
                    builder = CreateTransactionBuilder()
                    builder.OptInRBF = True

                    If fee Is Nothing Then
                        t = builder.AddCoins(listCoins).AddKeys(key) _
                            .SendAllRemaining(BitcoinAddress.Create(toAddress, Network)) _
                            .SendEstimatedFees(New FeeRate(GetFeeRateByKey(feeRate))) _
                            .BuildTransaction(True)
                    Else
                        t = builder.AddCoins(listCoins).AddKeys(key) _
                            .SendAllRemaining(BitcoinAddress.Create(toAddress, Network)) _
                            .SendFees(New Money(fee.ToUlong)) _
                            .BuildTransaction(True)
                    End If
                    Dim out = t.Outputs.FirstOrDefault(Function(x) x.ScriptPubKey = toA.ScriptPubKey)
                    sentAmount = CDec(out?.Value.Satoshi)
                End If
                If t Is Nothing Then Throw New Exception("Not enough funds to send full transaction + fee. Amount decrease disabled. Available amount: " & listCoins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.BTC)).ToString())
            Catch ex As NBitcoin.NotEnoughFundsException
                Throw New Exception("Not enough funds to send full transaction + fee. Available amount: " & listCoins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.BTC)).ToString())
            Catch ex As Exception
                Throw New Exception("Error while building transaction", ex)
            End Try

            Dim te = New TransferEvent(_nativeCoin, t.GetHash.ToString()) With {.RawBtcTx = t, .Amount = sentAmount, .From = fromAddress, .[To] = toAddress, .RawTx = t.ToHex(), .SignStatus = If(key.Any(), eSignTransactionStatus.FullSigned, eSignTransactionStatus.NotSigned)}
            Return te
        End Function
        Public Function SendTransaction(TE As TransferEvent) As Task(Of TransferEvent)
            Return SendTransaction(Nothing, TE)
        End Function

        Public Async Function SendTransaction(privateKey As String, TE As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SendTransaction
            If TE.RawBtcTx Is Nothing AndAlso Not String.IsNullOrEmpty(TE.RawTx) Then
                TE.RawBtcTx = Transaction.Parse(TE.RawTx, Network)
            End If

            Dim client = GetRpcClient()
            Dim r1 = Await client.SendRawTransactionAsync(TE.RawBtcTx)
            'Dim uri As New Uri(_nodeUrl)
            'Dim ep As New IPEndPoint(IPAddress.Parse(uri.Host), uri.Port)
            'Using n = Await Node.ConnectAsync(Network, ep).ConfigureAwait(False)
            '    n.VersionHandshake()
            '    Await n.SendMessageAsync(New InvPayload(InventoryType.MSG_TX, TE.RawBtcTx.GetHash())).ConfigureAwait(False)
            '    Await n.SendMessageAsync(New TxPayload(TE.RawBtcTx)).ConfigureAwait(False)
            '    Await Task.Delay(2000).ConfigureAwait(False)
            'End Using
            Return TE
        End Function

        Public Async Function GetTransactionStatusAsync(TE As TransferEvent, pk As String, coin As CryptoCoin, Optional confirmationsNeeded As Integer = -1) As Task(Of Crypto.TransactionStatusResult) Implements IBlockchainAccess.GetTransactionStatusAsync
            If Not IsValidCoin(coin) Then Return New Crypto.TransactionStatusResult(0, 0, 0, "invalid coin")
            If String.IsNullOrEmpty(TE.TxID) Then Return New Crypto.TransactionStatusResult(0, 0, 0, "tx hash is empty")
            If confirmationsNeeded < 0 Then confirmationsNeeded = GetReliableConfirmationCount()
            Dim client = GetRpcClient()
            Try
                Dim tx As RawTransactionInfo
                Await _nodeAccessLimit.WaitAsync().ConfigureAwait(False)
                Try
                    tx = Await client.GetRawTransactionInfoAsync(uint256.Parse(TE.TxID)).ConfigureAwait(False)
                Finally
                    _nodeAccessLimit.Release(1)
                End Try
                'If tx.BlockHash Is Nothing OrElse tx.Confirmations =0 Then Return 1 ' To be mined
                If tx.Confirmations >= confirmationsNeeded Then Return New Crypto.TransactionStatusResult(TransactionStatus.Completed, CInt(tx.Confirmations), confirmationsNeeded)
                Return New Crypto.TransactionStatusResult(TransactionStatus.Processing, CInt(tx.Confirmations), confirmationsNeeded)
            Catch ex As Exception
                ' check if tx was cancelled by spending it's inputs
                If Not String.IsNullOrEmpty(TE.RawTx) Then
                    Dim tx = NBitcoin.Transaction.Parse(TE.RawTx, Network)
                    If areTransactionInputsHaveSpent(tx, GetWalletAddress(pk)).GetAwaiter().GetResult() Then
                        Return New Crypto.TransactionStatusResult(TransactionStatus.Cancelled, 0, 0, "tx inputs have spent by another tx")
                    End If
                End If
                Return New Crypto.TransactionStatusResult(TransactionStatus.Processing, 0, 0, ex.Message)
            End Try
        End Function

        Private Async Function areTransactionInputsHaveSpent(tx As NBitcoin.Transaction, fromAddress As String) As Task(Of Boolean)
            'Dim client = GetRpcClient()
            'Dim addresses As New HashSet(Of String)
            'Try
            '    Using Await _nodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
            '        Dim cTasks = tx.Inputs.Select(Function(x) FindCoin(client, x.PrevOut)).ToArray()
            '        Dim coins = Await Task.WhenAll(cTasks).ConfigureAwait(False)
            '        addresses.UnionWith(coins.Select(Function(x) x.TxOut.ScriptPubKey.GetDestinationAddress(Network).ToString()))
            '    End Using
            'Catch ex As Exception
            '    Return False
            'End Try
            'Dim addresses = tx.Inputs.Select(Function(x) x.ScriptSig.GetDestinationAddress(Network)).Distinct()
            Dim txos As New List(Of BitcoreClient.Model.Coin)
            Using Await _nodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
                'For Each address In addresses
                txos.AddRange(Await _bitcoreClient.GetAddressTxos(fromAddress.ToString(), 1000).ConfigureAwait(False))
                'Next
            End Using
            For Each txIn In tx.Inputs
                Dim t = txIn.ToRPCInputs()
                Dim coin = txos.FirstOrDefault(Function(x) x.MintTxid.ToLower() = t.TxId.ToString().ToLower())
                If coin IsNot Nothing AndAlso Not String.IsNullOrEmpty(coin.SpentTxid) AndAlso coin.SpentTxid.ToLower <> tx.GetHash().ToString().ToLower() Then
                    Return True
                End If
            Next
            Return False
        End Function


        Public Function GetBlockTimestamp(blockNumber As BigInteger) As Task(Of DateTime) Implements IBlockchainAccess.GetBlockTimestamp
            Dim client = GetRpcClient()
            Return GetBlockDateAsync(client, CUInt(blockNumber))
        End Function

        Protected Async Function GetBlockDateAsync(client As RPCClient, blockNumber As UInteger) As Task(Of Date)
            Dim dt As Date
            Using Await _blockDatesLock.UseWaitAsync().ConfigureAwait(False)
                If _blockDates.TryGetValue(blockNumber, dt) Then
                    _blockRemoveDates(blockNumber) = Now.AddDays(3)
                Else
                    Dim blk = Await client.GetBlockHeaderAsync(blockNumber).ConfigureAwait(False)
                    If blk.BlockTime.DateTime.Kind = DateTimeKind.Unspecified Then
                        dt = New DateTime(blk.BlockTime.DateTime.Ticks, DateTimeKind.Utc)
                    Else
                        dt = blk.BlockTime.DateTime
                    End If
                    _blockDates(blockNumber) = dt
                    _blockRemoveDates(blockNumber) = Now.AddDays(3)
                End If
            End Using

            Return dt
        End Function

        'Public Shared Function FindStartBlock(startDate As Date) As Task(Of UInteger)
        '    Return FindStartBlock(startDate, 0)
        'End Function

        Public Async Function FindStartBlock(startDate As Date, startBlock As BigInteger) As Task(Of BigInteger) Implements IBlockchainAccess.FindStartBlock
            Dim latest As Integer = Await GetBlockCount().ConfigureAwait(False)
            Dim lo As BigInteger = startBlock
            Dim hi As BigInteger = latest - 1
            If _blockDates.Count > 0 Then

                For Each item In _blockDates
                    If item.Value < startDate Then
                        If lo < item.Key Then
                            lo = item.Key + 1
                        End If
                    ElseIf item.Value > startDate Then
                        If hi > item.Key Then
                            hi = item.Key - 1
                        End If
                    Else
                        Return item.Key
                    End If
                Next
            End If
            Dim client = GetRpcClient()
            While lo < hi
                Dim pos As BigInteger = lo + ((hi - lo) >> 1)
                Dim dt = Await GetBlockDateAsync(client, CUInt(pos)).ConfigureAwait(False)
                If dt > startDate Then
                    hi = pos - 1
                ElseIf dt < startDate Then
                    lo = pos + 1
                Else
                    lo = pos
                    hi = pos
                End If
            End While
            Return lo
        End Function

        Protected Async Function LoadTxs(incomingAddress As String, pageNum As Integer) As Task(Of String)
            Dim url = _insightUrl + "address/" + incomingAddress + "?limit=100"
            If pageNum > 0 Then
                url += $"&pageNum={pageNum}"
            End If

            Using wc As New WebClient()
                Using Await _nodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
                    Return Await Executor.ExecuteWithRetryAsync(Function() wc.DownloadStringTaskAsync(url), 3).ConfigureAwait(False)
                End Using
            End Using
        End Function

        Protected Async Function LoadWalletTxs(walletAddress As String) As Task(Of AddressInfoDto)
            Dim url = _insightUrl + "address/" + walletAddress + "/info"

            Dim data As String
            Using wc As New WebClient()
                Using Await _nodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
                    data = Await Executor.ExecuteWithRetryAsync(Function() wc.DownloadStringTaskAsync(url), 3).ConfigureAwait(False)
                End Using
            End Using
            Return JToken.Parse(data).ToObject(Of AddressInfoDto)()
        End Function

        Protected _getBlockCountDt As DateTime
        Protected _getBlockCountValue As Integer
        Protected _strictNodeAccessLimit As New SemaphoreSlim(1, 1)
        Friend Async Function GetBlockCount() As Task(Of Integer)
            Using Await _strictNodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
                If _getBlockCountDt.AddSeconds(30) < Now Then
                    _getBlockCountDt = Now

                    Dim client = GetRpcClient()
                    _getBlockCountValue = Await client.GetBlockCountAsync().ConfigureAwait(False)
                End If
            End Using

            Return _getBlockCountValue
        End Function

        Public Async Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetNewTransactionsAsync
            If coins.FirstOrDefault(Function(x) IsValidCoin(x)) Is Nothing Then Return New List(Of TransferEvent)()

            Dim json As String = Await LoadTxs(incomingAddress, 0).ConfigureAwait(False)
            Dim client = GetRpcClient()
            Dim height = Await GetBlockCount.ConfigureAwait(False)

            Dim txs = DirectCast(Newtonsoft.Json.JsonConvert.DeserializeObject(json), Newtonsoft.Json.Linq.JArray)
            Dim ret As New List(Of TransferEvent)
            For Each tx In txs
                Dim confirmations = height - tx("mintHeight").ToObject(Of Integer)
                If confirmations = 0 Then Continue For
                Dim rtx As RawTransactionInfo

                Using Await _nodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
                    rtx = Await client.GetRawTransactionInfoAsync(uint256.Parse(tx("mintTxid").ToObject(Of String))).ConfigureAwait(False)
                End Using
                Dim inputs = rtx.Transaction.Inputs.Select(Function(x) DecodeAddressFromInput(x)).Distinct.ToList

                Dim te = New TransferEvent(_nativeCoin, "") With {
                        .Amount = tx("value").ToObject(Of Decimal) / 100000000D,
                        .BlockDate = Await GetBlockDateAsync(client, tx("mintHeight").ToObject(Of UInteger)).ConfigureAwait(False),
                        .BlockNumber = tx("mintHeight").ToObject(Of Integer),
                        .Coin = _nativeCoin,
                        .From = String.Join(",", inputs),
                        .[To] = incomingAddress,
                        .TxID = tx("mintTxid").ToObject(Of String)
                    }
                If te.BlockDate < startDate Then Exit For

                'If te.BlockDate.Kind = DateTimeKind.Utc Then
                te.BlockDate = TimeZoneInfo.ConvertTime(te.BlockDate, TimeZoneInfo.Utc, TimeZoneInfo.Local)
                'End If

                ret.Add(te)
            Next
            Return ret
        End Function

        Private Function DecodeAddressFromInput(input As TxIn) As BitcoinAddress
            If input.ScriptSig.Length > 0 Then
                Return input.ScriptSig.GetSignerAddress(Network)
            Else
                Return input.WitScript.GetSigner().GetAddress(Network)
            End If
            Return Nothing
        End Function

        Public Async Function GetAllTransactionsAsync(AddressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetAllTransactionsAsync
            If coins.FirstOrDefault(Function(x) IsValidCoin(x)) Is Nothing Then Return New List(Of TransferEvent)()
            Dim ret As New List(Of TransferEvent)
            Dim client = GetRpcClient()
            Dim height = Await GetBlockCount.ConfigureAwait(False)
            For Each incomingAddress In AddressList

                Dim json As String = Await LoadTxs(incomingAddress, 0).ConfigureAwait(False)

                Dim txs = DirectCast(Newtonsoft.Json.JsonConvert.DeserializeObject(json), Newtonsoft.Json.Linq.JArray)
                For Each tx In txs
                    If tx("mintHeight").ToObject(Of Integer) <= startBlock Then Continue For


                    Dim confirmations = height - tx("mintHeight").ToObject(Of Integer)
                    'If confirmations = 0 Then Continue For
                    Dim rtx As RawTransactionInfo = Nothing

                    Using Await _nodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
                        Try
                            rtx = Await client.GetRawTransactionInfoAsync(uint256.Parse(tx("mintTxid").ToObject(Of String))).ConfigureAwait(False)
                        Catch ex As Exception
                            Debug.Print(tx("mintTxid").ToString)
                        End Try
                    End Using

                    Dim inputs = rtx.Transaction.Inputs.Select(Function(x) DecodeAddressFromInput(x)).Distinct.ToList

                    Dim te = New TransferEvent(_nativeCoin, "") With {
                        .Amount = tx("value").ToObject(Of Decimal) / 100000000D,
                        .BlockDate = Await GetBlockDateAsync(client, tx("mintHeight").ToObject(Of UInteger)).ConfigureAwait(False),
                        .BlockNumber = tx("mintHeight").ToObject(Of Integer),
                        .Coin = _nativeCoin,
                        .From = String.Join(",", inputs),
                        .[To] = incomingAddress,
                        .TxID = tx("mintTxid").ToObject(Of String)
                    }

                    If te.BlockDate < startDate Then Exit For

                    'If te.BlockDate.Kind = DateTimeKind.Utc Then
                    te.BlockDate = TimeZoneInfo.ConvertTime(te.BlockDate, TimeZoneInfo.Utc, TimeZoneInfo.Local)
                    'End If

                    ret.Add(te)
                Next
            Next
            Return ret
        End Function

        Private Async Function FindCoin(client As RPCClient, prevOut As OutPoint) As Task(Of ICoin)
            Try
                Dim tx = Await client.GetRawTransactionAsync(prevOut.Hash).ConfigureAwait(False)
                Return New NBitcoin.Coin(tx, prevOut.N)
            Catch ex As Exception

            End Try
            Return Nothing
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

        Public Async Function GetTransactionDetailsAsync(txID As String, coin As CryptoCoin) As Task(Of BlockchainDetail) Implements IBlockchainAccess.GetTransactionDetailsAsync
            Dim ret As New BlockchainDetail With {.Network = _nativeCoin.Network}
            If Not IsValidCoin(coin) Then Return Nothing
            If String.IsNullOrEmpty(txID) Then Return Nothing
            Dim client = GetRpcClient()
            Try
                Dim tx As RawTransactionInfo

                Dim coins As ICoin()
                Using Await _nodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
                    tx = Await client.GetRawTransactionInfoAsync(uint256.Parse(txID)).ConfigureAwait(False)
                    Dim cTasks = tx.Transaction.Inputs.Select(Function(x) FindCoin(client, x.PrevOut)).ToArray()
                    coins = Await Task.WhenAll(cTasks).ConfigureAwait(False)
                    'Dim stats = Await client.GetBlockStatsAsync(tx.BlockHash).ConfigureAwait(False)
                    If tx.BlockHash Is Nothing Then
                        ret.blockNum = 0
                    Else
                        Dim r1 = Await client.SendCommandAsync("getblockheader", tx.BlockHash, True).ConfigureAwait(False)
                        Dim json = DirectCast(r1.Result, JObject)
                        ret.blockNum = json.Value(Of Integer)("height")
                    End If
                End Using

                Dim inputs = tx.Transaction.Inputs.Select(Function(x) DecodeAddressFromInput(x)).Distinct.ToList
                Dim outputs = tx.Transaction.Outputs.Where(Function(x) Not inputs.Contains(x.ScriptPubKey.GetDestinationAddress(Network)))
                Dim ou = outputs.Select(Function(x) New BlockchainDetail.BtcOutput With {.Address = x.ScriptPubKey.GetDestinationAddress(Network).ToString, .Amount = New BigInteger(x.Value.ToDecimal(MoneyUnit.Satoshi))})
                ret.btcOutputs = ou.ToArray
                ret.amount = New BigInteger(outputs.Sum(Function(x) x.Value.ToDecimal(MoneyUnit.Satoshi)))
                ret.coinCode = coin.CoinCode
                ret.Confirmations = tx.Confirmations
                If ret.Confirmations = 0 Then
                    ret.ConfirmStatus = -1
                ElseIf ret.Confirmations < GetReliableConfirmationCount() Then
                    ret.ConfirmStatus = 4
                Else
                    ret.ConfirmStatus = 2
                End If
                ret.ContractAddress = ""
                ret.From = String.Join(",", inputs)
                ret.gasLimit = 0
                'Dim coins = tx.Outputs.Select(Function(x) New NBitcoin.Coin(tx, x)).ToArray()
                ret.gasPrice = New BigInteger(tx.Transaction.GetFeeRate(coins).SatoshiPerByte)
                ret.gasUsed = New BigInteger(tx.Transaction.GetFee(coins).ToDecimal(MoneyUnit.Satoshi))
                ret.Nonce = 0
                ret.To = String.Join(",", outputs.Select(Function(x) x.ScriptPubKey.GetDestinationAddress(Network)))
                ret.txID = tx.TransactionId.ToString()
            Catch ex As Exception
                Return Nothing
            End Try
            Return ret
        End Function

        Public Function GetWalletAddress(pk As String) As String
            If pk.Length > 2000 Then
                Dim mpcKey = Models.ObjectMapper.RestoreFromString(Of MpcKeyDataDto)(pk)
                Dim pubKey = New PubKey(mpcKey.PublicKey)
                Return pubKey.GetAddress(ScriptPubKeyType.Legacy, Network).ToString()
            Else
                Dim key As New BitcoinSecret(pk, Network)
                Return key.GetAddress(ScriptPubKeyType.Legacy).ToString()
            End If
        End Function

        Public Function GetWalletAddress(pk As String, coin As CryptoCoin) As Task(Of String) Implements IBlockchainAccess.GetWalletAddress
            Return Task.FromResult(GetWalletAddress(pk))
        End Function

        Public Overridable Async Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger)) Implements IBlockchainAccess.GetFeeRates
            Dim client = GetRpcClient()
            Dim height = Await Executor.ExecuteWithRetryAsync(Function() GetBlockCount(), 3).ConfigureAwait(False)
            Dim response = Await client.SendCommandAsync("getblockstats", height).ConfigureAwait(False)
            Dim p0 = CDec(response.Result("feerate_percentiles")(1))
            Dim p1 = CDec(response.Result("feerate_percentiles")(2))
            Dim p3 = CDec(response.Result("feerate_percentiles")(4))

            Dim output As New Dictionary(Of String, BigInteger)
            output.Add($"safeLow", New BigInteger(CULng(Math.Floor(p0 * 0.8))))
            output.Add($"average", New BigInteger(CULng(Math.Floor((p0 + p1) / 2))))
            output.Add($"fast", New BigInteger(CULng(p1)))
            output.Add($"fastest", New BigInteger(CULng(p3)))

            Return output
        End Function

        Public Async Function FeeAdjustTest(privateKey As String, txID As String, newFeeRate As Decimal) As Task(Of TransferEvent)
            Dim client = GetRpcClient()
            Dim key As New BitcoinSecret(privateKey, Network)
            Dim tx = Await client.GetRawTransactionAsync(uint256.Parse(txID)).ConfigureAwait(False)
            Dim builder = CreateTransactionBuilder()
            Dim t As Transaction = Nothing
            Dim needMoreFunds As Boolean
            Try
                Dim coins = tx.Inputs.Select(Function(c) GetCoinFromTxIn(client, c).GetAwaiter().GetResult).ToArray
                builder.OptInRBF = True
                builder.AddCoins(coins)
                builder.AddKeys(key)
                Dim outputs = tx.Outputs.Where(Function(x) Not x.ScriptPubKey.GetDestinationAddress(Network).Equals(key.GetAddress(ScriptPubKeyType.Legacy)))
                For Each o In outputs
                    builder.Send(o.ScriptPubKey, o.Value)
                Next
                builder.SetChange(key.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey)
                builder.SendEstimatedFees(New FeeRate(newFeeRate))
                t = builder.BuildTransaction(True)
            Catch ex As Exception
                If ex.Message.StartsWith("Not enough funds") Then
                    needMoreFunds = True
                Else
                    Throw New Exception("Error while building transaction", ex)
                End If
            End Try

            If needMoreFunds Then
                builder = CreateTransactionBuilder()

                Dim List = (Await GetUtxoList(key.GetAddress(ScriptPubKeyType.Legacy).ToString, tx.GetVirtualSize * newFeeRate, "fastest").ConfigureAwait(False)).ToList
                If List.Count > 0 Then
                    Dim c As New Coin(tx, tx.Outputs.FirstOrDefault(Function(x) x.ScriptPubKey.GetDestinationAddress(Network).Equals(key.GetAddress(ScriptPubKeyType.Legacy))))
                    List.Add(c)
                    builder.AddCoins(List)
                Else
                    Throw New Exception("Not enough funds to adjust")
                End If
                builder.OptInRBF = True
                builder.AddKeys(key)
                builder.SetChange(key.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey)
                builder.SendEstimatedFees(New FeeRate((tx.GetVirtualSize + 300) * newFeeRate / 300))

                Try
                    t = builder.BuildTransaction(True)
                Catch ex As Exception
                    Throw New Exception("Error while building transaction", ex)
                End Try
            End If

            'For Each x In t.Inputs
            '    x.Sequence = x.Sequence.Value + 1
            'Next
            builder.SignTransactionInPlace(t)
            Dim te As New TransferEvent(Nothing, t.GetHash.ToString()) With {.RawBtcTx = t}
            Return Await SendTransaction(te).ConfigureAwait(False)
        End Function

        Private Async Function GetCoinFromTxIn(client As RPCClient, c As TxIn) As Task(Of Coin)
            Dim tx = Await client.GetRawTransactionAsync(c.PrevOut.Hash).ConfigureAwait(False)
            Return tx.Outputs.AsCoins.ElementAt(CInt(c.PrevOut.N))
        End Function

        Public Async Function GetLastBlockAsync() As Task(Of BigInteger) Implements IBlockchainAccess.GetLastBlockAsync
            Return Await GetBitcoreLastBlockAsync().ConfigureAwait(False)
        End Function

        Protected _lastBlockValue As ULong
        Protected _lastBlockDate As DateTime = DateTime.MinValue
        Protected _lastBlockLock As New SemaphoreSlim(1, 1)

        Protected Async Function GetBitcoreLastBlockAsync() As Task(Of ULong)
            Await _lastBlockLock.WaitAsync.ConfigureAwait(False)
            Try
                If _lastBlockDate.AddSeconds(5) > Now Then
                    Return _lastBlockValue
                End If
            Finally
                _lastBlockLock.Release()
            End Try

            Using Await _nodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
                Dim tip = Await _bitcoreClient.GetBlockNumber().ConfigureAwait(False)
                Await _lastBlockLock.WaitAsync.ConfigureAwait(False)
                Try
                    _lastBlockValue = tip.height
                    _lastBlockDate = Now
                Finally
                    _lastBlockLock.Release()
                End Try

                Return _lastBlockValue
            End Using
        End Function

        'not used any more
        Public Async Function GetBitcoreBtcTransactions(AddressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent))
            If coins.FirstOrDefault(Function(x) x.isBtcBlockchain) Is Nothing Then Return New List(Of TransferEvent)
            Dim addresses = AddressList.ToList
            Dim body = Newtonsoft.Json.JsonConvert.SerializeObject(New With {addresses})

            'Dim coinContractAddress = Nethereum.Util.AddressUtil.Current.ConvertToChecksumAddress(Coin.ContractAddress)
            Dim wc As New WebClient
            Dim url As String
            url = "http://144.168.49.242:3000/api/BTC/mainnet/address/transactions?fromBlock=" & startBlock.ToString & "&toBlock=" & endBlock.ToString()
            Dim data As String
            wc.Headers.Add(HttpRequestHeader.ContentType, "application/json")
            data = Await Executor.ExecuteWithRetryAsync(Function() wc.UploadStringTaskAsync(url, body), 3).ConfigureAwait(False)

            Dim trList = JToken.Parse(data).ToObject(Of IEnumerable(Of EthDTO.TransactionX))()

            Dim list As New List(Of TransferEvent)
            'For Each T In trList
            '    If T.AbiType?.Name = "approve" Then
            '        Continue For
            '    End If

            '    If Not getIncoming AndAlso Not addresses.FirstOrDefault(Function(x) x.EnsureHexPrefix.ToLower = T.FromAddress.EnsureHexPrefix.ToLower) Is Nothing Then
            '        'we don't need incoming and if FROM address doesn't contains in our address list this means this transaction was incoming and need to be filtered out
            '        Continue For
            '    End If
            '    If Not getOutgoing AndAlso Not addresses.FirstOrDefault(Function(x) x.EnsureHexPrefix.ToLower = T.ToAddress.EnsureHexPrefix.ToLower) Is Nothing Then
            '        'we don't need outgoing and if TO address doesn't contains in our address list this means this transaction was outgoing and need to be filtered out
            '        Continue For
            '    End If

            '    Await Me.Log("GetAllTransactionsAsync").ConfigureAwait(False)

            '    Dim rec = Await web3.Eth.Transactions.GetTransactionReceipt().SendRequestAsync(T.TxID).ConfigureAwait(False)
            '    If rec.Status.Value.IsZero Then
            '        Continue For
            '    End If
            '    Dim ev As New TransferEventDTO
            '    Dim log As New FilterLog
            '    ev.From = T.FromAddress.ToLower
            '    Dim p = T.AbiType.Params.FirstOrDefault(Function(x) x.Name = "_to")
            '    If p IsNot Nothing Then
            '        ev.To = p.Value.ToLower
            '    Else
            '        'T.Data = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(T.Data))
            '        'Dim func = BitConverter.ToInt32(T.Data.HexToByteArray(), 0)

            '        If Not String.IsNullOrEmpty(T.AbiType.Name) AndAlso rec.Logs.Count > 0 Then
            '            ev.To = rec.Logs(0)("topics").Last.ToString().HexToByteArray().Skip(12).Take(20).ToArray().ToHex(False).ToLower
            '        Else
            '            ev.To = T.ToAddress.ToLower
            '        End If
            '    End If

            '    p = T.AbiType.Params.FirstOrDefault(Function(x) x.Name = "_value")
            '    If p IsNot Nothing Then
            '        ev.Value = BigInteger.Parse(p.Value)
            '    Else
            '        If Not String.IsNullOrEmpty(T.AbiType.Name) AndAlso rec.Logs.Count > 0 Then
            '            ev.Value = rec.Logs(0)("data").ToString().HexToBigInteger(False)
            '        Else
            '            ev.Value = T.Value
            '        End If
            '    End If


            '    log.Address = T.FromAddress.ToLower
            '    log.BlockHash = T.BlockHash
            '    log.BlockNumber = New HexBigInteger(T.BlockHeight)
            '    log.Data = T.Data
            '    If rec.Logs.Count > 0 Then
            '        log.LogIndex = rec.Logs(0)("logIndex").ToString().HexToBigInteger(False).ToHexBigInteger
            '        log.Removed = Boolean.Parse(rec.Logs(0)("removed").ToString())
            '    Else
            '        log.LogIndex = New HexBigInteger(0)
            '        log.Removed = False
            '    End If

            '    log.TransactionHash = T.TxID
            '    log.TransactionIndex = New HexBigInteger(0)
            '    log.Type = ""
            '    Dim item As New EventLog(Of TransferEventDTO)(ev, log)
            '    list.Add(item)
            'Next
            Return list

        End Function

        Protected Function ConvertNetworkToBitcoreNetwork(network As Network) As String
            Select Case network.ChainName
                Case NBitcoin.ChainName.Mainnet
                    Return BitcoreClient.Model.Network.Mainnet
                Case NBitcoin.ChainName.Regtest
                    Return BitcoreClient.Model.Network.Regtest
                Case NBitcoin.ChainName.Testnet
                    Return BitcoreClient.Model.Network.Testnet
            End Select
            Return BitcoreClient.Model.Network.Mainnet
        End Function

        Private Async Function GetAllUtxo(address As String) As Task(Of List(Of BitcoreClient.Model.Coin))
            Using Await _nodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
                Dim res = Await _bitcoreClient.GetAddressUtxos(address).ConfigureAwait(False)
                Return res.Where(Function(x) x.MintHeight <> -3).ToList()
            End Using
            Return Nothing
        End Function

        Private Function GetFeeRateByKey(feeRate As String) As Decimal
            Dim feeRateKey = feeRate
            If String.IsNullOrEmpty(feeRateKey) Then
                feeRateKey = "average"
            End If
            If feeRateKey.ToLower.StartsWith("special") = False AndAlso feeRateKey.ToLower.EndsWith(_nativeCoin.Network) = False Then
                feeRateKey &= _nativeCoin.Network
            End If
            If Not _recommendedFeeRate.ContainsKey(feeRateKey) Then
                feeRateKey = $"average{_nativeCoin.Network}"
            End If
            Return _recommendedFeeRate(feeRateKey)
        End Function

        'IMPORTANT note! after you adjust fee, do not overwrite old txid in database,
        'keep both txids, because successful call to SendTransaction doesn't guarantee that network will accept this tx
        Public Async Function AdjustGasPriceAsync(te As TransferEvent, privateKey As String, signerKey As String, coin As CryptoCoin, Optional feeRate As String = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent) Implements IBlockchainAccess.AdjustGasPriceAsync
            Dim newFeeRate = GetFeeRateByKey(feeRate)
            Dim rpcClient = GetRpcClient()
            'we could take utxos from Bitcore also
            Dim tx = Await rpcClient.GetRawTransactionAsync(uint256.Parse(te.TxID)).ConfigureAwait(False)

            Dim bitcoinPrivateKey = New BitcoinSecret(privateKey, Network)
            Dim utxos = Await GetAllUtxo(bitcoinPrivateKey.GetAddress(ScriptPubKeyType.Legacy).ToString()).ConfigureAwait(False)
            utxos = utxos.Where(Function(x) x.MintHeight > 0).ToList()

            'take inputs from original transaction
            Dim prevUsedUtxos = utxos.Where(Function(x) tx.Inputs.Any(Function(y) String.Compare(y.PrevOut.Hash.ToString(), x.MintTxid, True) = 0 AndAlso y.PrevOut.N = x.MintIndex)).ToList()
            Dim prevUsedInputs = prevUsedUtxos.Select(Function(x) CreateCoinFromBitcoreUtxo(x)).ToList()

            Dim builder = CreateTransactionBuilder()
            builder.OptInRBF = True
            builder.AddCoins(prevUsedInputs) _
                .AddKeys(bitcoinPrivateKey) _
                .SetChange(bitcoinPrivateKey.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey)

            'take all outputs except change
            Dim outputs = tx.Outputs.Where(Function(x) x.ScriptPubKey <> bitcoinPrivateKey.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey).ToList()
            outputs.ForEach(Sub(txOut) builder.Send(txOut.ScriptPubKey, txOut.Value))

            'here we take minted utxos, that we didn't use in original transaction yet
            Dim unusedInputs = utxos.Except(prevUsedUtxos).ToList()
            Dim curIdx As Integer = 0

            While True
                Try
                    Dim tmpTx = builder.BuildTransaction(True)
                    Dim totalSize = tmpTx.GetVirtualSize()
                    'docs say that fee should cover both transactions.
                    'but if we use "Urgent" level, this should work fine also, so comment this out for now
                    'totalSize += tx.GetVirtualSize()
                    'Dim feeTotal = CLng(totalSize * CLng(newFeeRate))
                    'if we want to cover both transactions with "Urgent" fee level, recalculate this here. take total fee amount and devide by current tx size
                    'Dim updatedFeeRatePerK = CLng((feeTotal / CDbl(tmpTx.GetVirtualSize()) * 1000))
                    'builder.SendEstimatedFees(New FeeRate(New Money(updatedFeeRatePerK)))
                    builder.SendEstimatedFees(New FeeRate(newFeeRate))
                    builder.BuildTransaction(False)
                    Exit While
                Catch ex As NotEnoughFundsException
                    If curIdx >= unusedInputs.Count AndAlso Not allowDecreaseAmount Then
                        Throw New ApplicationException("Not enough funds to adjust", ex)
                    End If

                    'if we do not have more utxos, decrease value
                    If curIdx >= unusedInputs.Count AndAlso allowDecreaseAmount Then
                        builder = CreateTransactionBuilder()
                        builder.OptInRBF = True
                        builder.AddCoins(utxos.Select(Function(x) CreateCoinFromBitcoreUtxo(x))) _
                            .AddKeys(bitcoinPrivateKey) _
                            .SendAllRemaining(outputs.First().ScriptPubKey) _
                            .SendEstimatedFees(New FeeRate(newFeeRate)) _
                            .BuildTransaction(False)
                        Exit While
                    End If
                End Try

                builder.AddCoins(CreateCoinFromBitcoreUtxo(unusedInputs(curIdx)))
                curIdx += 1
            End While

            Dim tx1 = builder.BuildTransaction(True)
            'builder.SignTransactionInPlace(tx1)
            Dim te1 = New TransferEvent(te.Coin, tx1.GetHash().ToString()) With
            {
                .Amount = te.Amount,
                .From = te.From,
                .[To] = te.To,
                .RawBtcTx = tx1,
                .RawTx = tx1.ToHex(),
                .SignStatus = eSignTransactionStatus.FullSigned
            }

            Return Await SendTransaction(te1).ConfigureAwait(False)
        End Function

        Protected Function CreateCoinFromBitcoreUtxo(utxo As BitcoreClient.Model.Coin) As ICoin
            Dim c = New NBitcoin.Coin() With {
                .Amount = New Money(utxo.Value),
                .Outpoint = New OutPoint With {
                    .Hash = uint256.Parse(utxo.MintTxid),
                    .N = CUInt(utxo.MintIndex)
                },
                .ScriptPubKey = Script.FromHex(utxo.Script),
                .TxOut = New TxOut With {
                    .Value = New Money(utxo.Value),
                    .ScriptPubKey = Script.FromHex(utxo.Script)
                }
            }
            Return c
        End Function

        Public Overridable Function PopulateCoinDecimalsAsync(coin As CryptoCoin) As Task Implements IBlockchainAccess.PopulateCoinDecimalsAsync
            coin.Decimals = 8
            Return Task.FromResult(True)
        End Function

        Public Overridable Function IsValidCoin(coin As CryptoCoin) As Boolean Implements IBlockchainAccess.IsValidCoin
            Return String.Compare(coin.Network, _nativeCoin.Network, True) = 0
        End Function

        Public Overridable Function GetRecommendedFeeRates() As IDictionary(Of String, Decimal) Implements IBlockchainAccess.GetRecommendedFeeRates
            Return _recommendedFeeRate
        End Function

        Public Overridable Function GetDefaultSpeed() As String Implements IBlockchainAccess.GetDefaultSpeed
            Return _defaultFeeRate
        End Function

        Public Overridable Function GetGasMultiplier(coinCode As String) As Decimal Implements IBlockchainAccess.GetGasMultiplier
            Return 400
        End Function

        Public Overridable Function NormalizeToAddress(toAddress As String, toCoin As CryptoCoin) As String Implements IBlockchainAccess.NormalizeToAddress
            Return toAddress
        End Function

        Public Async Function GetBlockTransactionsAsync(coins As List(Of CryptoCoin), startBlock As ULong, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetBlockTransactionsAsync
            Dim url = New Uri(New Uri(_insightUrl), $"tx/all?fromBlock={startBlock}&toBlock={endBlock}").ToString()
            Dim data As String
            Using wc As New WebClient
                Dim timestamp = Stopwatch.GetTimestamp()
                wc.Headers.Add(HttpRequestHeader.ContentType, "application/json")
                Using Await _nodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
                    Try
                        data = Await Executor.ExecuteWithRetryAsync(Function() wc.UploadStringTaskAsync(New Uri(url), "{}"), 3).ConfigureAwait(False)
                    Catch ex As Exception
                        Throw New Exception("Error in GetBlockTransactionsAsync elapsed: " & New TimeSpan(Stopwatch.GetTimestamp() - timestamp).TotalSeconds & $" /  Url: {url}", ex)
                    End Try
                End Using
            End Using
            Dim trList = JToken.Parse(data).ToObject(Of IEnumerable(Of TransactionBTCFB))()
            'If trList?.Count > 0 Then
            '    Await Me.Log("GetBlockTransactionsAsync").ConfigureAwait(False)
            'End If

            Dim list As New List(Of TransferEvent)
            For Each T In trList
                Dim from = T.from.Select(Function(y) y.address).Distinct
                Dim fromAddress = String.Join(",", from)
                If T.to IsNot Nothing Then
                    list.AddRange(T.to.Where(Function(z) Not from.Contains(z.address)).Select(Function(x) New TransferEvent With {
                    .Amount = x.value,
                    .BlockDate = T.blockTime.ToLocalTime(),
                    .BlockHash = T.blockHash,
                    .BlockNumber = T.blockHeight,
.Coin = _nativeCoin,
                    .From = fromAddress,
                    .[To] = x.address,
                    .TxID = T.txid
                             }))
                End If
            Next
            Return list
        End Function

        Protected Overridable Function CreateTransactionBuilder() As TransactionBuilder
            Return Network.CreateTransactionBuilder()
        End Function

        Public Function GetAdjustInterval() As TimeSpan Implements IBlockchainAccess.GetAdjustInterval
            Return TimeSpan.FromMinutes(30)
        End Function

        Public Async Function GetActiveWalletsAsync(incomingAddresses As List(Of String), startblock As BigInteger, endBlock As BigInteger) As Task(Of List(Of String)) Implements IBlockchainAccess.GetActiveWalletsAsync
            If startblock = 0 Then
                startblock = endBlock
            End If

            Dim wc As New WebClient
            Dim url As String = _insightUrl & "address/transactions?fromBlock=" & startblock.ToString & "&toBlock=" & endBlock.ToString

            Dim json As String = Newtonsoft.Json.JsonConvert.SerializeObject(New With {.addresses = incomingAddresses})

            Dim data As String = Nothing
            Dim timestamp = Stopwatch.GetTimestamp()

            Await _nodeAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                wc.Headers(HttpRequestHeader.ContentType) = "application/json"
                data = Await wc.UploadStringTaskAsync(url, "POST", json).ConfigureAwait(False)
            Catch ex As Exception
                Throw New Exception("Error in GetActiveWalletsAsync elapsed: " & New TimeSpan(Stopwatch.GetTimestamp() - timestamp).TotalSeconds & $" / Url: {url}{vbTab}payload: {json}", ex)
            Finally
                _nodeAccessLimit.Release(1)
            End Try

            Dim trList = JArray.Parse(data)
            Dim output = trList.Select(Function(x) x("coin")?("address")?.ToString)
            Return output.Distinct.ToList
        End Function

        Public Function GetReliableConfirmationCount() As Integer Implements IBlockchainAccess.GetReliableConfirmationCount
            Return 7
        End Function

        Public Function SignTransaction(coin As CryptoCoin, privateKey As String, te As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SignTransaction
            Return SignTransactionWithService(privateKey, te)
        End Function

        Public Function GetWaitAdjustCancelled() As Boolean Implements IBlockchainAccess.GetWaitAdjustCancelled
            Return True
        End Function

        Public Async Function GetWalletTransactionsAsync(walletAddress As String, coins As List(Of CryptoCoin)) As Task(Of WalletDetails) Implements IGetWalletTransactions.GetWalletTransactionsAsync
            Dim coin = coins.FirstOrDefault(Function(x) IsValidCoin(x))
            If coin Is Nothing Then Return New WalletDetails("No valid coin")
            Dim trxData = Await LoadWalletTxs(walletAddress).ConfigureAwait(False)
            trxData.coin = coin
            Return New WalletDetails({trxData}, GetExplorerURL(walletAddress))
        End Function

        Protected Overridable Function GetExplorerURL(walletAddress As String) As String
            Return $"https://www.blockchain.com/explorer/addresses/btc/{walletAddress}"
        End Function

        Public Function IsContractAddress(address As String) As Task(Of Boolean) Implements IIsContractAddress.IsContractAddress
            Return Task.FromResult(False)
        End Function

        Public Async Function GetBlockInfo(blockNum As BigInteger, blockHash As String) As Task(Of BlockInfo) Implements IGetBlockInfo.GetBlockInfo
            Dim client = GetRpcClient()
            Dim ret As New BlockInfo
            If String.IsNullOrEmpty(blockHash) Then
                Dim blk = Await Executor.ExecuteWithRetryAsync(Function() client.GetBlockHeaderAsync(CType(blockNum, Integer)), 3).ConfigureAwait(False)
                If blk Is Nothing Then Return Nothing
                ret.BlockDate = SpecifyingDate(blk.BlockTime)
                ret.BlockHash = blk.GetHash().ToString()
                ret.ParentBlockHashes = {blk.HashPrevBlock.ToString}.ToList
                ret.BlockNum = blockNum

            Else
                Dim response = Await Executor.ExecuteWithRetryAsync(Function() client.SendCommandAsync("getblockheader", uint256.Parse(blockHash)), 3).ConfigureAwait(False)
                ret.BlockNum = CInt(response.Result("height"))
                ret.BlockDate = SpecifyingDate(DateTimeOffset.FromUnixTimeSeconds(CLng(response.Result("time"))))
                ret.BlockHash = response.Result("hash").ToString()
            End If
            Return ret
        End Function

        Private Shared Function SpecifyingDate(dOffset As DateTimeOffset) As DateTime
            If dOffset.DateTime.Kind = DateTimeKind.Unspecified Then
                Return New DateTime(dOffset.DateTime.Ticks, DateTimeKind.Utc)
            Else
                Return dOffset.DateTime
            End If
        End Function

        Private Function GetNextReqUuid(uuid As String, msgIdx As Integer) As String
            Dim s1 = uuid.Substring(0, uuid.Length - 2)
            Dim lb = Convert.ToByte(uuid.Substring(uuid.Length - 2, 2), 16)
            Dim suff = CByte(lb + msgIdx)
            Return $"{s1}{suff:x2}"
        End Function


        Private Async Function GetMessagesToSign(te As TransferEvent, uuid As String) As Task(Of List(Of MsgToSign))
            Dim builder = CreateTransactionBuilder()
            Dim tmpTx = Transaction.Parse(te.RawTx, Network)
            Dim listCoins = (Await GetUtxoList(te.From, 0, "", True).ConfigureAwait(False)).ToList()

            Dim messagesToSign = New List(Of MsgToSign)()
            Dim idx = 0

            For Each c1 In tmpTx.Inputs
                Dim coin = listCoins.FirstOrDefault(Function(x) x.Outpoint = c1.PrevOut)
                If coin Is Nothing Then Throw New ApplicationException($"Utxo not found. {c1.PrevOut}")

                Dim msgUuid = GetNextReqUuid(uuid, idx)
                idx += 1
                Dim indexedIn = tmpTx.Inputs.FindIndexedInput(c1.PrevOut)
                If indexedIn Is Nothing Then Continue For
                Dim signHash = indexedIn.GetSignatureHash(coin, SigHash.All)
                messagesToSign.Add(New MsgToSign With {.Uuid = msgUuid, .Message = signHash.ToBytes(True).ToHex()})
            Next
            Return messagesToSign
        End Function

        Private Async Function FinalizeSignature(te As TransferEvent, sm As SignerApi.SignMessageResponseDto) As Task
            Dim pubKey = New PubKey(sm.PublicKey.HexToByteArray())

            Dim builder = CreateTransactionBuilder()
            Dim tmpTx = Transaction.Parse(te.RawTx, Network)

            Dim listCoins = (Await GetAllUtxo(te.From).ConfigureAwait(False)).Select(Function(x) CreateCoinFromBitcoreUtxo(x)).ToList()

            For Each c1 In tmpTx.Inputs
                Dim coin = listCoins.FirstOrDefault(Function(x) x.Outpoint = c1.PrevOut)
                If coin Is Nothing Then Throw New ApplicationException($"Utxo not found. {c1.PrevOut}")

                Dim indexedIn = tmpTx.Inputs.FindIndexedInput(c1.PrevOut)
                If indexedIn Is Nothing Then Continue For
                Dim signHash = indexedIn.GetSignatureHash(coin, SigHash.All)

                Dim idx2 = te.MpcSignatureData.MessagesToSign.FindIndex(Function(x) String.Compare(x.Message, signHash.ToBytes(True).ToHex(), True) = 0)
                Dim tb1 = sm.Results(idx2).Signature.HexToByteArray()
                Dim txSig = New TransactionSignature(tb1, SigHash.All)
                builder.AddKnownSignature(pubKey, txSig, coin.Outpoint)
                builder.AddCoin(coin)
            Next

            builder.SignTransactionInPlace(tmpTx)
            Dim r1 = builder.Verify(tmpTx)

            te.SignStatus = eSignTransactionStatus.FullSigned
            te.TxID = tmpTx.GetHash().ToString()
            te.RawTx = tmpTx.ToHex()
        End Function

        Protected Async Function SignTransactionWithService(privateKey As String, te As TransferEvent) As Task(Of TransferEvent)
            Dim mpcSd = te.MpcSignatureData

            If mpcSd Is Nothing Then
                Dim uuid = Guid.NewGuid().ToString()
                uuid = uuid.Substring(0, uuid.Length - 2) & "00"
                Dim msgs = Await GetMessagesToSign(te, uuid).ConfigureAwait(False)
                mpcSd = New MpcSignatureData With {.TransactionId = te.TransactionId.Value, .MessagesToSign = msgs, .SessionUuid = uuid, .CreateDate = DateTime.Now}
                Dim normAmount = te.Amount / CDec(Math.Pow(10, te.Coin.Decimals))
                mpcSd.Details = ObjectMapper.Stringify(New With {.From = te.From, .To = te.To, .Amount = normAmount, .Coin = te.Coin.CoinCode, .RawTx = te.RawTx})
                Throw New NotSignedYetException(mpcSd)
            End If

            If mpcSd.CreateDate.AddMinutes(5) < DateTime.Now Then
                Throw New SigningAbortedException()
            End If

            If Not mpcSd.ClientStartedSigning Then
                Throw New NotSignedYetException("Awaiting client to start signing")
            End If

            If Not mpcSd.ServerStartedSigning Then
                Await _signerClient.StartSignMessageAsync(New SignerApi.SignMessageRequestDto With {
                                                          .BlockchainType = SignerApi.BlockchainType.Ethereum,
                                                          .SecretKey = privateKey,
                                                          .WalletType = SignerApi.WalletType.MPC,
                                                          .MessagesV2 = mpcSd.MessagesToSign.Select(Function(x) New SignerApi.MsgToSignDto With {.Uuid = x.Uuid, .Message = x.Message}).ToList(),
                                                          .Uuid = mpcSd.SessionUuid}).ConfigureAwait(False)

                mpcSd.ServerStartedSigning = True
                Throw New NotSignedYetException(mpcSd)
            End If

            If Not mpcSd.ClientFinishedSigning Then
                Throw New NotSignedYetException("Waiting for all parties to sign transaction")
            End If

            Dim sm = Await _signerClient.GetSignedMessageAsync(New SignerApi.GetSignedMessageRequestDto With {.SessionUuid = mpcSd.SessionUuid}).ConfigureAwait(False)
            If sm Is Nothing Then
                Throw New NotSignedYetException("Waiting for server to sign transaction")
            End If

            If Not String.IsNullOrWhiteSpace(sm.Error) Then
                Throw New SigningAbortedException(mpcSd, sm.Error)
            End If

            If mpcSd.MessagesToSign.Count <> sm.Results.Count Then
                Throw New SigningAbortedException(mpcSd, "Signer returned incorrect number of signatures")
            End If
            If mpcSd.MessagesToSign.Count <> mpcSd.ExtSignatures.Count Then
                Throw New SigningAbortedException(mpcSd, "Client returned incorrect number of signatures")
            End If

            For i = 0 To mpcSd.MessagesToSign.Count - 1
                If sm.Results(i) Is Nothing OrElse sm.Results(i).RawSignature <> mpcSd.ExtSignatures(i) Then
                    Throw New SigningAbortedException(mpcSd, sm)
                End If
            Next

            Await FinalizeSignature(te, sm)
            Return te
        End Function
    End Class
End Namespace