Imports System.CodeDom
Imports System.Net
Imports System.Net.Http
Imports System.Numerics
Imports System.Runtime.InteropServices.ComTypes
Imports System.Threading
Imports BitcoreClient
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffingCrypto.EthDTO
Imports NBitcoin
Imports NBitcoin.Protocol
Imports NBitcoin.RPC
Imports Nethereum.BlockchainProcessing.BlockStorage.Entities
Imports Nethereum.Hex.HexTypes
Imports Nethereum.RPC.Eth.DTOs
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq

Public Class Bitcoin
    Shared Property NodeUrl As String
    Shared Property RpcUrl As String
    Shared Property RpcUsername As String
    Shared Property RpcPassword As String
    Shared Property InsightUrl As String
    Private Shared defaultFeeRate As String = "averageBTC"
    Private Shared _RecommendedFeeRate As New Dictionary(Of String, Decimal)
    Private Shared NodeAccessLimit As New SemaphoreSlim(10, 10)
    Private Shared blockDates As New Dictionary(Of BigInteger, DateTime)
    Private Shared blockRemoveDates As New Dictionary(Of BigInteger, DateTime)
    Private Shared ReadOnly ReferenceDate As Date
    Shared Property btccoin As New CryptoCoin With {.CoinCode = "BTC", .Decimals = 0, .ContractAddress = "", .Network = "BTC"}

    Public Shared Network As Network = NBitcoin.Network.Main

    Shared Sub New()
        Dim reader = New System.Configuration.AppSettingsReader
        NodeUrl = reader.GetValue("BtcUrl", GetType(String)) ' "http://144.168.49.242:8333/"
        RpcUrl = reader.GetValue("BtcRpcUrl", GetType(String)) ' "http://144.168.49.242:8332/"
        RpcUsername = reader.GetValue("BtcRpcUsername", GetType(String)) ' "u1"
        RpcPassword = reader.GetValue("BtcRpcPassword", GetType(String)) ' "p1"
        InsightUrl = reader.GetValue("InsightBtcUrl", GetType(String)) ' "https://insight.bitpay.com/api/"

        ReferenceDate = New Date(1970, 1, 1)
        _RecommendedFeeRate("safeLowBTC") = 60
        _RecommendedFeeRate("averageBTC") = 80
        _RecommendedFeeRate("fastBTC") = 86
        _RecommendedFeeRate("fastestBTC") = 90
        defaultFeeRate = reader.GetValue("BtcSelectFeeRate", GetType(String))
        'Load from cache
    End Sub

    Public Shared ReadOnly Property RecommendedFeeRate As Dictionary(Of String, Decimal)
        Get
            Return _RecommendedFeeRate
        End Get
    End Property

    Public Shared Async Function GetBalanceAsync(Address As String, coin As CryptoCoin, Optional blockNumber As ULong = 0) As Task(Of BigInteger)
        If coin.CoinCode.ToLower <> "btc" Then Return 0
        Using wc As New WebClient()
            Dim json As String
            Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                Dim url = InsightUrl + "address/" + Address + "/balance"
                If blockNumber > 0 Then url = url + $"?blockId={blockNumber}"
                json = Await Executor.ExecuteWithRetryAsync(Function() wc.DownloadStringTaskAsync(url), 3).ConfigureAwait(False)
            Finally
                NodeAccessLimit.Release(1)
            End Try

            Dim o = Newtonsoft.Json.JsonConvert.DeserializeObject(json)
            Dim ret As Decimal = Decimal.Parse(o("confirmed").ToObject(Of String)) '/ CDec(Math.Pow(10, 8))
            Return ret
        End Using
    End Function

    Public Shared Function CreateWallet() As NewWallet
        Dim wallet As New NewWallet
        Dim k As New Key
        wallet.privateKey = k.GetWif(Network).ToString
        wallet.address = k.GetWif(Network).GetAddress(ScriptPubKeyType.Legacy).ToString
        Return wallet
    End Function

    Private Shared Async Function GetUtxoList(address As String, amount As Decimal, feeRate As String, Optional getFullList As Boolean = False) As Task(Of IEnumerable(Of Coin))
        Dim height = Await GetBlockCount.ConfigureAwait(False)

        Dim url = InsightUrl + "address/" + address + "?unspent=true&limit=100000"
        Dim jsonUtxo As String = Nothing
        Using wc As New HttpClient()
            Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                jsonUtxo = Await Executor.ExecuteWithRetryAsync(Function() wc.GetStringAsync(url), 3).ConfigureAwait(False)
            Finally
                NodeAccessLimit.Release(1)
            End Try
        End Using
        Dim o = Newtonsoft.Json.JsonConvert.DeserializeObject(jsonUtxo)
        Dim list = DirectCast(o, Newtonsoft.Json.Linq.JArray).Where(Function(x) CInt(x("mintHeight")) <= height AndAlso CInt(x("mintHeight")) > 0 AndAlso CInt(x("spentHeight")) = -2).Select(Function(x) New With {.isMempool = If(CInt(x("mintHeight")) > 0, 1, 0), .coin = New Coin(uint256.Parse(x("mintTxid")), CUInt(x("mintIndex")), New Money(CLng(x("value"))), Script.FromHex(x("script".ToString())))}).ToList
        'Dim list = DirectCast(o, Newtonsoft.Json.Linq.JArray).Where(Function(x) CInt(x("mintHeight")) <= height AndAlso CInt(x("mintHeight")) > 0).Select(Function(x) New Coin(uint256.Parse(x("mintTxid")), CUInt(x("mintIndex")), New Money(CLng(x("value"))), Script.FromHex(x("script".ToString())))).ToList
        'Dim list = DirectCast(o, Newtonsoft.Json.Linq.JArray).Where(Function(x) CInt(x("confirmations")) > 1).Select(Function(x) New Coin(uint256.Parse(x("txid")), CUInt(x("vout")), New Money(CLng(x("satoshis"))), Script.FromHex(x("scriptPubKey".ToString())))).ToList
        'If list.Count = 0 OrElse list.Count >= 20 Then Return list

        Dim fr As Decimal = 0
        If String.IsNullOrEmpty(feeRate) Then feeRate = "averageBTC"
        _RecommendedFeeRate.TryGetValue(feeRate, fr)
        If fr = 0 Then
            fr = _RecommendedFeeRate("averageBTC")
        End If
        Dim fee = fr * 226D
        Dim sortedList = list.OrderByDescending(Function(x) x.isMempool).ThenByDescending(Function(x) x.coin.Amount)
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

    Public Shared Async Function EstimateFeeAsync(privateKey As String, toAddress As String, amount As Decimal, feeRate As String) As Task(Of BigInteger)
        Dim key As New BitcoinSecret(privateKey, Network)
        If String.IsNullOrEmpty(feeRate) Then
            feeRate = "averageBTC"
        ElseIf feeRate.ToLower.EndsWith("btc") = False Then
            feeRate &= "BTC"
        End If
        If String.IsNullOrEmpty(toAddress) Then
            toAddress = "12bYRwRsJXAuQU6kJoWBBUG8BErtrJfM5X" 'got random address from explorer just for calculation
        End If
        Dim Coins = (Await GetUtxoList(key.GetAddress(ScriptPubKeyType.Legacy).ToString, amount, feeRate).ConfigureAwait(False)).ToList
        Dim AvailableAmount = Coins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.Satoshi))
        If AvailableAmount < amount Then
            Return Nothing
        End If
        Dim builder = Network.CreateTransactionBuilder()
        Dim t As NBitcoin.Transaction = Nothing
        Dim missing As NBitcoin.Money = Nothing
        Try
            t = builder.AddCoins(Coins).AddKeys(key).Send(key.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey, New Money(amount, MoneyUnit.Satoshi)) _
                .SetChange(key.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey).SendEstimatedFees(New FeeRate(_RecommendedFeeRate(feeRate))) _
                .BuildTransaction(True)
        Catch ex As NBitcoin.NotEnoughFundsException
            missing = ex.Missing
        Catch ex As Exception
            Return Nothing
        End Try

        If missing IsNot Nothing Then
            Return Await EstimateFeeAsync(privateKey, toAddress, amount - missing.ToUnit(MoneyUnit.Satoshi), feeRate).ConfigureAwait(False)
        End If

        If t Is Nothing Then Return Nothing
        Return t.GetFee(Coins.ToArray).Satoshi
    End Function

    Public Shared Async Function PrepareSendAsync(fromAddress As String, privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, feeRate As String, Optional tryCount As Integer = 3, Optional Nonce As BigInteger = Nothing, Optional fee As HexBigInteger = Nothing) As Task(Of TransferEvent)
        If coin.CoinCode.ToLower <> "btc" Then Return Nothing
        Dim key As New BitcoinSecret(privateKey, Network)
        If String.IsNullOrEmpty(feeRate) Then
            feeRate = "averageBTC"
        ElseIf feeRate.ToLower.StartsWith("special") = False AndAlso feeRate.ToLower.EndsWith("btc") = False Then
            feeRate &= "BTC"
        End If
        If Not RecommendedFeeRate.ContainsKey(feeRate) Then
            feeRate = "averageBTC"
        End If
        Dim tempAmount As Decimal = amount
        If fee IsNot Nothing Then
            tempAmount += CDec(fee.Value * 2)
        End If
        Dim Coins = (Await GetUtxoList(key.GetAddress(ScriptPubKeyType.Legacy).ToString, tempAmount, feeRate).ConfigureAwait(False)).ToList
        Dim AvailableAmount = Coins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.Satoshi))
        If AvailableAmount < amount Then
            Dim neededAmount = (amount + _RecommendedFeeRate(feeRate) * 226) / CDec(Math.Pow(10, coin.Decimals))
            Dim btcAmount = amount / CDec(Math.Pow(10, coin.Decimals))
            Throw New Exception("Not enough funds to send transaction + fee. Available amount: " & Coins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.BTC)).ToString() & " Needed: " & neededAmount.ToString() & " (amount: " & btcAmount.ToString() & " + fee: " & (neededAmount - btcAmount).ToString() & ")")
        End If
        Dim builder = Network.CreateTransactionBuilder()
        builder.OptInRBF = True

        Dim t As NBitcoin.Transaction = Nothing
        Try
            If fee Is Nothing Then
                t = builder.AddCoins(Coins).AddKeys(key).Send(BitcoinAddress.Create(toAddress, Network), New Money(amount, MoneyUnit.Satoshi)) _
                    .SetChange(key.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey).SendEstimatedFees(New FeeRate(_RecommendedFeeRate(feeRate))) _
                    .BuildTransaction(True)
            Else
                t = builder.AddCoins(Coins).AddKeys(key).Send(BitcoinAddress.Create(toAddress, Network), New Money(amount, MoneyUnit.Satoshi)) _
                    .SetChange(key.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey).SendFees(New Money(fee.ToUlong)) _
                    .BuildTransaction(True)
            End If
        Catch ex As NBitcoin.NotEnoughFundsException
            'Dim Missing = DirectCast(ex.Missing, NBitcoin.Money).ToDecimal(MoneyUnit.Satoshi)
            'If Missing <= _RecommendedFeeRate(feeRate) * 226 Then
            builder = Network.CreateTransactionBuilder()
            Try
                If fee Is Nothing Then
                    t = builder.AddCoins(Coins).AddKeys(key) _
                        .SetChange(BitcoinAddress.Create(toAddress, Network)) _
                        .SendEstimatedFees(New FeeRate(_RecommendedFeeRate(feeRate))) _
                        .BuildTransaction(True)
                Else
                    Throw New Exception("Not enough funds to send full transaction + fee. Available amount: " & Coins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.BTC)).ToString())
                    't = builder.AddCoins(Coins).AddKeys(key) _
                    '    .SetChange(BitcoinAddress.Create(toAddress, Network.Main)) _
                    '    .SendFees(New Money(fee.ToUlong - CULng(DirectCast(ex.Missing, NBitcoin.Money).Satoshi))) _
                    '    .BuildTransaction(True)
                End If
            Catch ex2 As NBitcoin.NotEnoughFundsException
                Throw New Exception("Not enough funds to send full transaction + fee. Available amount: " & Coins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.BTC)).ToString())
            Catch expt As Exception
                Throw New Exception("Error while building transaction with reduced amount", expt)
            End Try
            'Else
            '    Throw New Exception("Error while building transaction", ex)
            'End If
        Catch ex As Exception
            Throw New Exception("Error while building transaction", ex)
        End Try

        'For Each x In t.Inputs
        '    x.Sequence = UInteger.MaxValue - 100
        'Next
        builder.SignTransactionInPlace(t)
        Return New TransferEvent(btccoin, t.GetHash.ToString()) With {.RawBtcTx = t, .Amount = amount, .From = fromAddress, .[To] = toAddress, .RawTx = t.ToHex(), .SignStatus = eSignTransactionStatus.FullSigned}
    End Function

    Public Shared Async Function PrepareSend2Async(fromAddress As String, privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, feeRate As String, Optional tryCount As Integer = 3, Optional Nonce As BigInteger = Nothing, Optional fee As HexBigInteger = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent)
        If coin.CoinCode.ToLower <> "btc" Then Return Nothing
        Dim key As New BitcoinSecret(privateKey, Network)
        If String.IsNullOrEmpty(feeRate) Then
            feeRate = "averageBTC"
        ElseIf feeRate.ToLower.StartsWith("special") = False AndAlso feeRate.ToLower.EndsWith("btc") = False Then
            feeRate &= "BTC"
        End If
        If Not RecommendedFeeRate.ContainsKey(feeRate) Then
            feeRate = "averageBTC"
        End If
        Dim listCoins = (Await GetUtxoList(key.GetAddress(ScriptPubKeyType.Legacy).ToString, 0, feeRate, True).ConfigureAwait(False)).ToList
        Dim tempAmount As Decimal = amount
        If fee IsNot Nothing Then
            tempAmount += CDec(fee.Value * 2)
        End If
        Dim AvailableAmount = listCoins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.Satoshi))
        If AvailableAmount < amount Then
            Dim neededAmount = (amount + _RecommendedFeeRate(feeRate) * 226) / CDec(Math.Pow(10, coin.Decimals))
            Dim btcAmount = amount / CDec(Math.Pow(10, coin.Decimals))
            Throw New Exception("Not enough funds to send transaction + fee. Available amount: " & listCoins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.BTC)).ToString() & " Needed: " & neededAmount.ToString() & " (amount: " & btcAmount.ToString() & " + fee: " & (neededAmount - btcAmount).ToString() & ")")
        End If
        Dim builder = Network.CreateTransactionBuilder()
        builder.OptInRBF = True
        Dim Coins = New Queue(Of Coin)(listCoins)
        Dim t As NBitcoin.Transaction = Nothing
        Dim toA = BitcoinAddress.Create(toAddress, Network)
        Dim sentAmount As Decimal = 0
        Try
            If fee Is Nothing Then
                builder.AddKeys(key).Send(toA, New Money(amount, MoneyUnit.Satoshi)) _
                    .SetChange(key.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey).SendEstimatedFees(New FeeRate(_RecommendedFeeRate(feeRate)))
            Else
                builder.AddKeys(key).Send(toA, New Money(amount, MoneyUnit.Satoshi)) _
                    .SetChange(key.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey).SendFees(New Money(fee.ToUlong))
            End If
            While (Coins.Count > 0)
                Dim C = Coins.Dequeue()
                builder.AddCoin(C)
                sentAmount += C.Amount.Satoshi
                If sentAmount >= amount Then
                    Try
                        t = builder.BuildTransaction(True)
                    Catch ex As NBitcoin.NotEnoughFundsException

                    End Try
                End If
                If t IsNot Nothing Then
                    Dim out = t.Outputs.FirstOrDefault(Function(x) x.ScriptPubKey = toA.ScriptPubKey)
                    sentAmount = CDec(out?.Value.Satoshi)
                    Exit While
                End If
            End While
            If t Is Nothing AndAlso allowDecreaseAmount Then
                builder = Network.CreateTransactionBuilder()
                If fee Is Nothing Then
                    t = builder.AddCoins(listCoins).AddKeys(key) _
                        .SendAll(toA) _
                        .SendEstimatedFees(New FeeRate(_RecommendedFeeRate(feeRate))) _
                        .BuildTransaction(True)
                Else
                    t = builder.AddCoins(listCoins).AddKeys(key) _
                        .SendAll(toA) _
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
        builder.SignTransactionInPlace(t)
        Return New TransferEvent(btccoin, t.GetHash.ToString()) With {.RawBtcTx = t, .Amount = sentAmount, .From = fromAddress, .[To] = toAddress, .RawTx = t.ToHex(), .SignStatus = eSignTransactionStatus.FullSigned}
    End Function

    Public Shared Async Function SendTransaction(TE As TransferEvent) As Task(Of TransferEvent)
        If TE.RawBtcTx Is Nothing AndAlso Not String.IsNullOrEmpty(TE.RawTx) Then
            TE.RawBtcTx = NBitcoin.Transaction.Parse(TE.RawTx, Network.Main)
        End If
        Dim uri As New Uri(NodeUrl)
        Dim ep As New IPEndPoint(IPAddress.Parse(uri.Host), uri.Port)
        Using n = Await Node.ConnectAsync(Network, ep).ConfigureAwait(False)
            n.VersionHandshake()
            Await n.SendMessageAsync(New InvPayload(InventoryType.MSG_TX, TE.RawBtcTx.GetHash())).ConfigureAwait(False)
            Await n.SendMessageAsync(New TxPayload(TE.RawBtcTx)).ConfigureAwait(False)
            Await Task.Delay(2000).ConfigureAwait(False)
        End Using
        Return TE
    End Function

    Friend Shared Async Function GetTransactionStatusAsync(TE As TransferEvent, pk As String, coin As CryptoCoin, Optional ConfirmationsNeeded As Integer = -1) As Task(Of Crypto.TransactionStatusResult)
        If coin.CoinCode.ToLower <> "btc" Then Return New Crypto.TransactionStatusResult(0, 0, ConfirmationsNeeded, "wrong coin")
        If String.IsNullOrEmpty(TE.TxID) Then Return New Crypto.TransactionStatusResult(0, 0, ConfirmationsNeeded, "tx hash is empty")
        If ConfirmationsNeeded < 0 Then ConfirmationsNeeded = GetReliableConfirmationCount()
        Dim client = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network)
        Try
            Dim tx As RawTransactionInfo
            Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                tx = Await client.GetRawTransactionInfoAsync(uint256.Parse(TE.TxID)).ConfigureAwait(False)
            Finally
                NodeAccessLimit.Release(1)
            End Try
            'If tx.BlockHash Is Nothing OrElse tx.Confirmations =0 Then Return 1 ' To be mined
            If tx.Confirmations >= ConfirmationsNeeded Then Return New Crypto.TransactionStatusResult(2, tx.Confirmations, ConfirmationsNeeded) ' Completed
            Return New Crypto.TransactionStatusResult(4, tx.Confirmations, ConfirmationsNeeded) ' Processing
        Catch ex As Exception
            ' check if tx was cancelled by spending it's inputs
            If Not String.IsNullOrEmpty(TE.RawTx) Then
                Dim tx = NBitcoin.Transaction.Parse(TE.RawTx, Network.Main)
                If areTransactionInputsHaveSpent(tx).GetAwaiter().GetResult() Then
                    Return New Crypto.TransactionStatusResult(3, 0, ConfirmationsNeeded, "tx inputs have spent by another tx") ' Cancelled
                End If
            End If
            Return New Crypto.TransactionStatusResult(4, 0, ConfirmationsNeeded, ex.Message) ' Cancelled
        End Try
    End Function

    Private Shared Async Function areTransactionInputsHaveSpent(tx As NBitcoin.Transaction) As Task(Of Boolean)
        Dim client = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network)
        For Each txIn In tx.Inputs
            Dim t = txIn.ToRPCInputs()
            Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                Dim info = Await client.GetTxOutAsync(t.TxId, t.vout).ConfigureAwait(False)
                If info Is Nothing Then Return True
            Finally
                NodeAccessLimit.Release(1)
            End Try
        Next
        Return False
    End Function

    Private Shared blockDatesLock As New SemaphoreSlim(1, 1)
    Private Shared Async Function GetBlockDateAsync(client As RPCClient, blockNumber As UInteger) As Task(Of Date)
        Dim dt As Date
        Await blockDatesLock.WaitAsync().ConfigureAwait(False)
        Try
            If blockDates.TryGetValue(blockNumber, dt) Then
                blockRemoveDates(blockNumber) = Now.AddDays(3)
            Else
                Dim blk = Await client.GetBlockHeaderAsync(blockNumber).ConfigureAwait(False)
                If blk.BlockTime.DateTime.Kind = DateTimeKind.Unspecified Then
                    dt = New DateTime(blk.BlockTime.DateTime.Ticks, DateTimeKind.Utc)
                Else
                    dt = blk.BlockTime.DateTime
                End If
                blockDates(blockNumber) = dt
                blockRemoveDates(blockNumber) = Now.AddDays(3)
            End If
        Finally
            blockDatesLock.Release()
        End Try

        Return dt
    End Function

    Public Shared Function FindStartBlock(startDate As Date) As Task(Of UInteger)
        Return FindStartBlock(startDate, 0)
    End Function
    Public Shared Async Function FindStartBlock(startDate As Date, StartBlock As UInteger) As Task(Of UInteger)
        Dim latest As Integer = Await GetBlockCount().ConfigureAwait(False)
        Dim lo As UInteger = StartBlock
        Dim hi As UInteger = latest - 1
        If blockDates.Count > 0 Then

            For Each item In blockDates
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
        Dim client As New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network)
        While lo < hi
            Dim pos As BigInteger = lo + ((hi - lo) >> 1)
            Dim dt = Await GetBlockDateAsync(client, pos).ConfigureAwait(False)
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

    Private Shared Async Function LoadTxs(incomingAddress As String, pageNum As Integer) As Task(Of String)
        Dim url = InsightUrl + "address/" + incomingAddress + "?limit=50"
        ' this parameter is a fake and do nothing
        'If pageNum > 0 Then
        '    url += "&pageNum=" + pageNum.ToString 
        'End If

        Using wc As New WebClient()
            Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                Dim retJson = Await Executor.ExecuteWithRetryAsync(Function() wc.DownloadStringTaskAsync(url), 3).ConfigureAwait(False)
                Dim txs = DirectCast(Newtonsoft.Json.JsonConvert.DeserializeObject(retJson), Newtonsoft.Json.Linq.JArray)
                If txs.Count = 50 Then
                    url = InsightUrl + "address/" + incomingAddress + "?limit=10000"
                    retJson = Await Executor.ExecuteWithRetryAsync(Function() wc.DownloadStringTaskAsync(url), 3).ConfigureAwait(False)
                End If
                Return retJson
            Finally
                NodeAccessLimit.Release(1)
            End Try
        End Using
    End Function

    Private Shared GetBlockCountDt As DateTime
    Private Shared GetBlockCountValue As Integer
    Private Shared StrictNodeAccessLimit As New SemaphoreSlim(1, 1)
    Friend Shared Async Function GetBlockCount() As Task(Of Integer)
        Await StrictNodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            If GetBlockCountDt.AddSeconds(30) < Now Then
                GetBlockCountDt = Now

                Dim client = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network)
                GetBlockCountValue = Await client.GetBlockCountAsync().ConfigureAwait(False)
            End If
        Finally
            StrictNodeAccessLimit.Release(1)
        End Try

        Return GetBlockCountValue
    End Function

    Public Shared Async Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent))
        If coins.FirstOrDefault(Function(x) x.isBtcBlockchain) Is Nothing Then Return New List(Of TransferEvent)()

        Dim json As String = Await LoadTxs(incomingAddress, 0).ConfigureAwait(False)
        Dim client = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network)
        Dim height = Await GetBlockCount.ConfigureAwait(False)

        Dim txs = DirectCast(Newtonsoft.Json.JsonConvert.DeserializeObject(json), Newtonsoft.Json.Linq.JArray)
        Dim ret As New List(Of TransferEvent)
        For Each tx In txs
            Dim confirmations = height - tx("mintHeight").ToObject(Of Integer)
            If confirmations = 0 Then Continue For
            Dim rtx As RawTransactionInfo

            Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                rtx = Await client.GetRawTransactionInfoAsync(uint256.Parse(tx("mintTxid").ToObject(Of String))).ConfigureAwait(False)
            Finally
                NodeAccessLimit.Release(1)
            End Try
            Dim inputs = rtx.Transaction.Inputs.Select(Function(x) DecodeAddressFromInput(x)).Distinct.ToList

            Dim te = New TransferEvent(btccoin, "") With {
                    .Amount = tx("value").ToObject(Of Decimal) / 100000000D,
                    .BlockDate = Await GetBlockDateAsync(client, tx("mintHeight").ToObject(Of UInteger)).ConfigureAwait(False),
                    .BlockNumber = tx("mintHeight").ToObject(Of Integer),
                    .Coin = btccoin,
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

    Private Shared Function DecodeAddressFromInput(input As TxIn) As BitcoinAddress
        If input.ScriptSig.Length > 0 Then
            Return input.ScriptSig.GetSignerAddress(Network)
        Else
            Return input.WitScript.GetSigner().GetAddress(Network)
        End If
        Return Nothing
    End Function

    Public Shared Async Function GetBlockTransactionsAsync(startBlock As ULong, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent))
        Dim url = "http://66.216.18.211:3003/" & $"api/BTC/mainnet/tx/all?fromBlock={startBlock.ToString}&toBlock={endBlock.ToString}"
        Dim data As String
        Using wc As New WebClient
            Dim timestamp = Stopwatch.GetTimestamp()
            wc.Headers.Add(HttpRequestHeader.ContentType, "application/json")
            Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                data = Await Executor.ExecuteWithRetryAsync(Function() wc.UploadStringTaskAsync(New Uri(url), "{}"), 3).ConfigureAwait(False)
            Catch ex As Exception
                Throw New Exception("Error in GetBlockTransactionsAsync elapsed: " & New TimeSpan(Stopwatch.GetTimestamp() - timestamp).TotalSeconds & $" /  Url: {url}", ex)
            Finally
                NodeAccessLimit.Release(1)
            End Try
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
                .BlockNumber = T.blockHeight,
                .Coin = btccoin,
                .From = fromAddress,
                .[To] = x.address,
                .TxID = T.txid
                         }))
            End If
        Next
        Return list
    End Function

    'Public Shared Async Function GetBlockTransactionsAsync(startBlock As ULong, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent))
    '    Dim ret As New List(Of TransferEvent)
    '    Dim client = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network)
    '    Dim height As ULong = Await GetBlockCount.ConfigureAwait(False)
    '    For i = startBlock To Math.Min(height, endBlock)
    '        Dim block = Await client.GetBlockAsync(CUInt(i)).ConfigureAwait(False)
    '        For Each tx In block.Transactions
    '            Dim confirmations = height - i + 1
    '            Dim inputs = tx.Inputs.Select(Function(x) DecodeAddressFromInput(x)).Distinct.ToList
    '            For Each o In tx.Outputs
    '                Dim toAddress = o.ScriptPubKey.GetDestinationAddress(Network.Main)?.ToString
    '                If Not String.IsNullOrEmpty(toAddress) Then
    '                    Dim te = New TransferEvent(btccoin, "") With {
    '                        .Amount = o.Value.ToUnit(MoneyUnit.Satoshi),
    '                        .BlockDate = block.Header.BlockTime.DateTime,
    '                        .BlockNumber = i,
    '                        .Coin = btccoin,
    '                        .From = String.Join(",", inputs),
    '                        .[To] = toAddress,
    '                        .TxID = tx.GetHash().ToString,
    '                        .RawBtcTx = tx
    '                    }
    '                    te.BlockDate = TimeZoneInfo.ConvertTime(te.BlockDate, TimeZoneInfo.Utc, TimeZoneInfo.Local)
    '                    ret.Add(te)
    '                End If
    '            Next
    '        Next
    '    Next
    '    Return ret
    'End Function

    Public Shared Async Function GetAllTransactionsAsync(AddressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent))
        If coins.FirstOrDefault(Function(x) x.isBtcBlockchain) Is Nothing Then Return New List(Of TransferEvent)()
        Dim ret As New List(Of TransferEvent)
        Dim client = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network)
        Dim height = Await GetBlockCount.ConfigureAwait(False)
        For Each incomingAddress In AddressList
            Dim page As Integer = 0
            Dim txs As Newtonsoft.Json.Linq.JArray
            Do
                Dim json As String = Await LoadTxs(incomingAddress, page).ConfigureAwait(False)

                txs = DirectCast(Newtonsoft.Json.JsonConvert.DeserializeObject(json), Newtonsoft.Json.Linq.JArray)

                Dim txHashes = txs.Where(Function(x) x("mintHeight").ToObject(Of Integer) > startBlock).Select(Function(x) x("mintTxid").ToString)
                json = Await LoadTransactions(txHashes).ConfigureAwait(False)
                Dim rawTx = DirectCast(Newtonsoft.Json.JsonConvert.DeserializeObject(json), Newtonsoft.Json.Linq.JArray)
                For Each tx In rawTx
                    If tx("blockHeight").ToObject(Of Integer) <= startBlock Then Continue For


                    Dim confirmations = tx("confirmations").ToObject(Of Integer)
                    'If confirmations = 0 Then Continue For
                    'Dim rtx As RawTransactionInfo = Nothing

                    'Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
                    'Try
                    '    rtx = Await client.GetRawTransactionInfoAsync(uint256.Parse(tx("mintTxid").ToObject(Of String))).ConfigureAwait(False)
                    'Catch ex As Exception
                    '    Debug.Print(tx("mintTxid").ToString)
                    'Finally
                    '    NodeAccessLimit.Release(1)
                    'End Try
                    Dim inputs = tx("coins")("inputs").Select(Function(x) x("address").ToString()).Distinct.ToList

                    Dim te = New TransferEvent(btccoin, "") With {
                        .Amount = tx("value").ToObject(Of Decimal) / 100000000D,
                        .BlockDate = tx("blockTime").ToObject(Of DateTime),
                        .BlockNumber = tx("blockHeight").ToObject(Of Integer),
                        .Coin = btccoin,
                        .From = String.Join(",", inputs),
                        .[To] = incomingAddress,
                        .TxID = tx("txid").ToObject(Of String)
                    }

                    If te.BlockDate < startDate Then Exit For

                    'If te.BlockDate.Kind = DateTimeKind.Utc Then
                    te.BlockDate = TimeZoneInfo.ConvertTime(te.BlockDate, TimeZoneInfo.Utc, TimeZoneInfo.Local)
                    'End If

                    ret.Add(te)
                Next
                page += 1
            Loop While txs.Count = 100
        Next
        Return ret
    End Function

    Private Shared Async Function LoadTransactions(hashList As IEnumerable(Of String)) As Task(Of String)
        Dim tskList = hashList.Select(Async Function(x)
                                          Using wc As New WebClient
                                              Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
                                              Try
                                                  Return Await Executor.ExecuteWithRetryAsync(Function() wc.DownloadStringTaskAsync(InsightUrl + "tx/" + x + "/populated"), 3).ConfigureAwait(False)
                                              Finally
                                                  NodeAccessLimit.Release(1)
                                              End Try
                                          End Using
                                      End Function).ToList
        Return "[" & String.Join(",", Await Task.WhenAll(tskList).ConfigureAwait(False)) & "]"
    End Function

    Private Shared Async Function FindCoin(client As RPCClient, prevOut As OutPoint) As Task(Of ICoin)
        Try
            Dim tx = Await client.GetRawTransactionAsync(prevOut.Hash).ConfigureAwait(False)
            Return New NBitcoin.Coin(tx, prevOut.N)
        Catch ex As Exception

        End Try
        Return Nothing
    End Function

    Public Shared Async Function GetTransactionDetailsAsync(txID As String, coin As CryptoCoin) As Task(Of BlockchainDetail)
        Dim ret As New BlockchainDetail With {.Network = "BTC"}
        If coin.CoinCode.ToLower <> "btc" Then Return Nothing
        If String.IsNullOrEmpty(txID) Then Return Nothing
        Dim client = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network)
        Try
            Dim tx As RawTransactionInfo
            Dim coins As ICoin()
            Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                tx = Await client.GetRawTransactionInfoAsync(uint256.Parse(txID)).ConfigureAwait(False)
                Dim cTasks = tx.Transaction.Inputs.Select(Function(x) FindCoin(client, x.PrevOut)).ToArray()
                coins = Await Task.WhenAll(cTasks).ConfigureAwait(False)
                If tx.BlockHash IsNot Nothing Then
                    'Dim blk = Await client.GetBlockStatsAsync(tx.BlockHash).ConfigureAwait(False)
                    'ret.blockNum = blk.Height

                    Dim r1 = Await client.SendCommandAsync("getblockheader", tx.BlockHash, True).ConfigureAwait(False)
                    Dim json = DirectCast(r1.Result, JObject)
                    ret.blockNum = json.Value(Of Integer)("height")

                End If
            Finally
                NodeAccessLimit.Release(1)
            End Try
            Dim inputs = tx.Transaction.Inputs.Select(Function(x) DecodeAddressFromInput(x)).Distinct.ToList
            Dim outputs = tx.Transaction.Outputs.Where(Function(x) Not inputs.Contains(x.ScriptPubKey.GetDestinationAddress(Network)))
            Dim ou = outputs.Select(Function(x) New BlockchainDetail.BtcOutput With {.Address = x.ScriptPubKey.GetDestinationAddress(Network)?.ToString, .Amount = x.Value.ToDecimal(MoneyUnit.Satoshi)})
            ret.btcOutputs = ou.ToArray
            ret.amount = outputs.Sum(Function(x) x.Value.ToDecimal(MoneyUnit.Satoshi))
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
            ret.gasPrice = tx.Transaction.GetFeeRate(coins).SatoshiPerByte
            ret.gasUsed = tx.Transaction.GetFee(coins).ToDecimal(MoneyUnit.Satoshi)
            ret.Nonce = 0
            ret.To = String.Join(",", outputs.Select(Function(x) x.ScriptPubKey.GetDestinationAddress(Network)))
            ret.txID = tx.TransactionId.ToString()
        Catch ex As Exception
            Return Nothing
        End Try
        Return ret
    End Function

    Public Shared Function GetWalletAddress(pk As String) As String
        Dim key As New BitcoinSecret(pk, Network)
        Return key.GetAddress(ScriptPubKeyType.Legacy).ToString
    End Function

    Public Shared Async Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger))
        Dim client = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network)
        Dim height = Await Executor.ExecuteWithRetryAsync(Function() GetBlockCount(), 3).ConfigureAwait(False)
        Dim response = Await client.SendCommandAsync("getblockstats", height).ConfigureAwait(False)
        Dim p0 = CDec(response.Result("feerate_percentiles")(1))
        Dim p1 = CDec(response.Result("feerate_percentiles")(2))
        Dim p3 = CDec(response.Result("feerate_percentiles")(4))

        Dim output As New Dictionary(Of String, BigInteger)
        output.Add("safeLowBTC", New BigInteger(CULng(Math.Floor(p0 * 0.8))))
        output.Add("averageBTC", New BigInteger(CULng(Math.Floor((p0 + p1) / 2))))
        output.Add("fastBTC", New BigInteger(CULng(p1)))
        output.Add("fastestBTC", New BigInteger(CULng(p3)))

        Return output


        response.ToString()
        Return Nothing
    End Function

    Public Shared Async Function FeeAdjustTest(privateKey As String, txID As String, newFeeRate As Decimal) As Task(Of TransferEvent)
        Dim client = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network)
        Dim key As New BitcoinSecret(privateKey, Network)
        Dim tx = Await client.GetRawTransactionAsync(uint256.Parse(txID)).ConfigureAwait(False)
        Dim builder = Network.CreateTransactionBuilder()
        Dim t As NBitcoin.Transaction = Nothing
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
            builder = Network.CreateTransactionBuilder()

            Dim List = (Await GetUtxoList(key.GetAddress(ScriptPubKeyType.Legacy).ToString, tx.GetVirtualSize * newFeeRate, "fastestBTC").ConfigureAwait(False)).ToList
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

    Private Shared Async Function GetCoinFromTxIn(client As RPCClient, c As TxIn) As Task(Of Coin)
        Dim tx = Await client.GetRawTransactionAsync(c.PrevOut.Hash).ConfigureAwait(False)
        Return tx.Outputs.AsCoins.ElementAt(c.PrevOut.N)
    End Function

    Public Shared Async Function GetLastBlockAsync() As Task(Of ULong)
        Return Await GetBlockCount().ConfigureAwait(False)
    End Function

    Shared lastBlockValue As ULong
    Shared lastBlockDate As DateTime = DateTime.MinValue
    Shared lastBlockLock As New SemaphoreSlim(1, 1)

    Public Shared Async Function GetBitcoreLastBlockAsync() As Task(Of ULong)
        Await lastBlockLock.WaitAsync.ConfigureAwait(False)
        Try
            If lastBlockDate.AddSeconds(5) > Now Then
                Return lastBlockValue
            End If
        Finally
            lastBlockLock.Release()
        End Try

        Dim apiClient = ApiClientFactory.GetBitcoreClient("btc", ConvertNetworkToBitcoreNetwork(Network))
        Using Await NodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
            Dim tip = Await apiClient.GetBlockNumber().ConfigureAwait(False)
            Await lastBlockLock.WaitAsync.ConfigureAwait(False)
            Try
                lastBlockValue = tip.height
                lastBlockDate = Now
            Finally
                lastBlockLock.Release()
            End Try

            Return tip.height
        End Using
    End Function

    Public Shared Async Function GetBitcoreBtcTransactions(AddressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent))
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

    Public Shared Function ConvertNetworkToBitcoreNetwork(network As Network) As String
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

    Private Shared Async Function GetAllUtxo(address As String) As Task(Of List(Of BitcoreClient.Model.Coin))
        Dim apiClient = ApiClientFactory.GetBitcoreClient("btc", ConvertNetworkToBitcoreNetwork(Network))
        Using Await NodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
            Dim res = Await apiClient.GetAddressUtxos(address).ConfigureAwait(False)
            Return res.Where(Function(x) x.MintHeight <> -3).ToList()
        End Using
        Return Nothing
    End Function

    Private Shared Function GetFeeRateByKey(feeRate As String) As Decimal
        Dim feeRateKey = feeRate
        If String.IsNullOrEmpty(feeRateKey) Then
            feeRateKey = "averageBTC"
        ElseIf feeRateKey.ToLower.StartsWith("special") = False AndAlso feeRateKey.ToLower.EndsWith("btc") = False Then
            feeRateKey &= "BTC"
        End If
        If Not RecommendedFeeRate.ContainsKey(feeRateKey) Then
            feeRateKey = "averageBTC"
        End If
        Return _RecommendedFeeRate(feeRateKey)
    End Function

    'IMPORTANT note! after you adjust fee, do not overwrite old txid in database,
    'keep both txids, because successful call to SendTransaction doesn't guarantee that network will accept this tx
    Public Shared Async Function AdjustGasPriceAsync(te As TransferEvent, privateKey As String, feeRate As String, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent)
        Dim newFeeRate = GetFeeRateByKey(feeRate)
        Dim rpcClient = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network)
        'we could take utxos from Bitcore also
        Dim tx = Await rpcClient.GetRawTransactionAsync(uint256.Parse(te.TxID)).ConfigureAwait(False)

        Dim bitcoinPrivateKey = New BitcoinSecret(privateKey, Network)
        Dim utxos = Await GetAllUtxo(bitcoinPrivateKey.GetAddress(ScriptPubKeyType.Legacy).ToString()).ConfigureAwait(False)
        'utxos = utxos.Where(Function(x) x.MintHeight > 0).ToList()

        'take all outputs except change
        Dim outputs = tx.Outputs.Where(Function(x) x.ScriptPubKey <> bitcoinPrivateKey.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey).ToList()
        'take inputs from original transaction
        Dim prevUsedUtxos = utxos.Where(Function(x) tx.Inputs.Any(Function(y) String.Compare(y.PrevOut.Hash.ToString(), x.MintTxid, True) = 0 AndAlso y.PrevOut.N = x.MintIndex)).ToList()
        'here we take minted utxos, that we didn't use in original transaction yet
        Dim unusedInputs = utxos.Except(prevUsedUtxos).ToList()
        'if we have mempool utxos then try to remove them and change by minted already to make new transaction minted faster
        If prevUsedUtxos.Exists(Function(x) x.MintHeight < 0) AndAlso prevUsedUtxos.Exists(Function(x) x.MintHeight > 0) Then
            Dim available = utxos.Where(Function(x) x.MintHeight > 0).Sum(Function(x) x.Value)
            'if we have available non mempool utxos and enough amount for the transaction
            If available >= outputs.Sum(Function(x) x.Value.ToUnit(MoneyUnit.Satoshi)) Then
                'remove mempool previously used utxos (we have non mempool remaining there so at least one utxo will be spend from previuos version of the transaction)
                prevUsedUtxos.RemoveAll(Function(x) x.MintHeight < 0)
                'add all new non mempool utxos
                prevUsedUtxos.AddRange(unusedInputs.Where(Function(x) x.MintHeight > 0))
            End If

        End If
        Dim prevUsedInputs = prevUsedUtxos.Select(Function(x) CreateCoinFromBitcoreUtxo(x)).ToList()

        Dim builder = Network.CreateTransactionBuilder()
        builder.OptInRBF = True
        builder.AddCoins(prevUsedInputs) _
            .AddKeys(bitcoinPrivateKey) _
            .SetChange(bitcoinPrivateKey.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey)

        outputs.ForEach(Sub(txOut) builder.Send(txOut.ScriptPubKey, txOut.Value))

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
                    builder = Network.CreateTransactionBuilder()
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
        Dim te1 = New TransferEvent(te.Coin, tx1.GetHash().ToString()) With
        {
            .Amount = te.Amount,
            .From = te.From,
            .[To] = te.To,
            .RawBtcTx = tx1,
            .RawTx = tx1.ToHex()
        }

        Return Await SendTransaction(te1).ConfigureAwait(False)
    End Function

    Private Shared Function CreateCoinFromBitcoreUtxo(ByVal utxo As Model.Coin) As ICoin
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

    Public Shared Function GetAdjustInterval() As TimeSpan
        Return TimeSpan.FromMinutes(30)
    End Function

    Public Shared Async Function GetActiveWalletsAsync(incomingAddresses As List(Of String), startblock As BigInteger, endBlock As BigInteger) As Task(Of List(Of String))
        If startblock = 0 Then
            startblock = endBlock
        End If

        Dim wc As New WebClient
        Dim url As String = InsightUrl & "address/transactions?fromBlock=" & startblock.ToString & "&toBlock=" & endBlock.ToString

        Dim json As String = Newtonsoft.Json.JsonConvert.SerializeObject(New With {.addresses = incomingAddresses})

        Dim data As String = Nothing
        Dim timestamp = Stopwatch.GetTimestamp()

        Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            wc.Headers(HttpRequestHeader.ContentType) = "application/json"
            data = Await wc.UploadStringTaskAsync(url, "POST", json).ConfigureAwait(False)
        Catch ex As Exception
            Throw New Exception("Error in GetActiveWalletsAsync elapsed: " & New TimeSpan(Stopwatch.GetTimestamp() - timestamp).TotalSeconds & $" / Url: {url}{vbTab}payload: {json}", ex)
        Finally
            NodeAccessLimit.Release(1)
        End Try

        Dim trList = JArray.Parse(data)
        Dim output = trList.Select(Function(x) x("coin")?("address")?.ToString)
        Return output.Distinct.ToList
    End Function

    Public Shared Function GetReliableConfirmationCount() As Integer
        Return 6
    End Function

    Public Shared Async Function Test(pk As String, toWallet1 As String, amount1 As Decimal, toWallet2 As String, amount2 As Decimal) As Task(Of TransferEvent)
        Dim key As New BitcoinSecret(pk, Network.Main)
        Dim fromAddress As String = key.GetAddress(ScriptPubKeyType.Legacy).ToString
        Dim fromScript As Script = key.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey
        Dim feeRate As String = "fastBTC"
        Dim fr As New FeeRate(_RecommendedFeeRate(feeRate))
        Dim tempAmount As Decimal = amount1
        Dim Coins = (Await GetUtxoList(fromAddress, tempAmount, feeRate).ConfigureAwait(False)).ToList
        Dim AvailableAmount = Coins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.Satoshi))
        If AvailableAmount < amount1 Then
            Dim neededAmount = (amount1 + _RecommendedFeeRate(feeRate) * 226) / CDec(Math.Pow(10, btccoin.Decimals))
            Dim btcAmount = amount1 / CDec(Math.Pow(10, btccoin.Decimals))
            Throw New Exception("Not enough funds to send transaction + fee. Available amount: " & Coins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.BTC)).ToString() & " Needed: " & neededAmount.ToString() & " (amount: " & btcAmount.ToString() & " + fee: " & (neededAmount - btcAmount).ToString() & ")")
        End If
        Dim builder = Network.CreateTransactionBuilder()
        builder.OptInRBF = True
        Dim t1 As NBitcoin.Transaction = Nothing
        Try
            t1 = builder.AddCoins(Coins).AddKeys(key).Send(BitcoinAddress.Create(toWallet1, Network.Main), New Money(amount1, MoneyUnit.Satoshi)) _
                    .SetChange(fromScript).SendEstimatedFees(fr) _
                    .BuildTransaction(True)
        Catch ex As NBitcoin.NotEnoughFundsException
            Throw New Exception("Not enough funds (" & ex.Missing.ToString & ") to send full transaction + fee. Available amount: " & Coins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.BTC)).ToString())
        Catch ex As Exception
            Throw New Exception("Error while building transaction", ex)
        End Try
        builder.SignTransactionInPlace(t1)
        Dim te = New TransferEvent(btccoin, t1.GetHash.ToString()) With {.RawBtcTx = t1, .Amount = amount1, .From = fromAddress, .[To] = toWallet1, .RawTx = t1.ToHex()}
        te = Await SendTransaction(te).ConfigureAwait(False)
        Dim client As New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network)
        t1 = Await client.GetRawTransactionAsync(uint256.Parse("2dd09a7c8347a3bf6a78cdb099c695930754c5e27b8533e11c0c3b3922ff6354
")).ConfigureAwait(False)
        Coins = t1.Outputs.Where(Function(x) x.IsTo(key.GetAddress(ScriptPubKeyType.Legacy))).
            Select(Function(x)
                       Return New Coin(t1, x)
                   End Function).ToList
        tempAmount = amount2
        AvailableAmount = Coins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.Satoshi))
        If AvailableAmount < amount2 Then
            Dim neededAmount = (amount2 + _RecommendedFeeRate(feeRate) * 226) / CDec(Math.Pow(10, btccoin.Decimals))
            Dim btcAmount = amount2 / CDec(Math.Pow(10, btccoin.Decimals))
            Throw New Exception("Not enough funds to send transaction + fee. Available amount: " & Coins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.BTC)).ToString() & " Needed: " & neededAmount.ToString() & " (amount: " & btcAmount.ToString() & " + fee: " & (neededAmount - btcAmount).ToString() & ")")
        End If
        builder = Network.CreateTransactionBuilder()
        builder.OptInRBF = True
        Dim t2 As NBitcoin.Transaction = Nothing
        Try
            t2 = builder.AddCoins(Coins).AddKeys(key).Send(BitcoinAddress.Create(toWallet2, Network.Main), New Money(amount2, MoneyUnit.Satoshi)) _
                    .SetChange(fromScript).SendEstimatedFees(fr) _
                    .BuildTransaction(True)
        Catch ex As NBitcoin.NotEnoughFundsException
            Throw New Exception("Not enough funds (" & ex.Missing.ToString & ") to send full transaction + fee. Available amount: " & Coins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.BTC)).ToString())
        Catch ex As Exception
            Throw New Exception("Error while building transaction", ex)
        End Try
        builder.SignTransactionInPlace(t2)
        Dim te2 = New TransferEvent(btccoin, t2.GetHash.ToString()) With {.RawBtcTx = t2, .Amount = amount2, .From = fromAddress, .[To] = toWallet2, .RawTx = t2.ToHex()}
        te2 = Await SendTransaction(te2).ConfigureAwait(False)
        Return te2
    End Function

    Friend Shared Function SignTransaction(coin As CryptoCoin, privateKey As String, te As TransferEvent) As Task(Of TransferEvent)
        Throw New NotImplementedException()
    End Function
End Class
