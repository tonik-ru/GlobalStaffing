Imports System.Net
Imports System.Numerics
Imports System.Threading
Imports GlobalStaffingCrypto
Imports NBitcoin
Imports NBitcoin.Protocol
Imports NBitcoin.RPC
Imports Nethereum.Hex.HexTypes
Imports Newtonsoft.Json

Public Class Bitcoin
    Shared Property NodeUrl As String
    Shared Property RpcUrl As String
    Shared Property RpcUsername As String
    Shared Property RpcPassword As String
    Shared Property InsightUrl As String
    Private Shared defaultFeeRate As String = "averageBTC"
    Private Shared _RecommendedFeeRate As New Dictionary(Of String, Decimal)
    Private Shared NodeAccessLimit As New SemaphoreSlim(10, 10)
    Private Shared blockDates As Dictionary(Of BigInteger, DateTime)
    Private Shared blockRemoveDates As Dictionary(Of BigInteger, DateTime)
    Private Shared ReadOnly ReferenceDate As Date
    Shared Property btccoin As New CryptoCoin With {.CoinCode = "BTC", .Decimals = 0, .ContractAddress = ""}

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

    Public Shared Async Function GetBalanceAsync(Address As String, coin As CryptoCoin) As Task(Of BigInteger)
        If coin.CoinCode.ToLower <> "btc" Then Return 0
        Using wc As New WebClient()
            Dim json As String
            Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                json = Await wc.DownloadStringTaskAsync(InsightUrl + "address/" + Address + "/balance").ConfigureAwait(False)
            Finally
                NodeAccessLimit.Release(1)
            End Try

            Dim o = Newtonsoft.Json.JsonConvert.DeserializeObject(json)
            Dim ret As Decimal = Decimal.Parse(o("balance").ToObject(Of String)) '/ CDec(Math.Pow(10, 8))
            Return ret
        End Using
    End Function

    Public Shared Function CreateWallet() As NewWallet
        Dim wallet As New NewWallet
        Dim k As New Key
        wallet.privateKey = k.GetWif(Network.Main).ToString
        wallet.address = k.GetWif(Network.Main).GetAddress(ScriptPubKeyType.Legacy).ToString
        Return wallet
    End Function

    Private Shared Async Function GetUtxoList(address As String, amount As Decimal, feeRate As String) As Task(Of IEnumerable(Of Coin))
        Dim client = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network.Main)
        Dim height = Await client.GetBlockCountAsync().ConfigureAwait(False)

        Dim url = InsightUrl + "address/" + address + "?unspent=true&limit=100000"
        Dim jsonUtxo As String = Nothing
        Using wc As New WebClient()
            Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                jsonUtxo = Await wc.DownloadStringTaskAsync(url).ConfigureAwait(False)
            Finally
                NodeAccessLimit.Release(1)
            End Try
        End Using
        Dim o = Newtonsoft.Json.JsonConvert.DeserializeObject(jsonUtxo)
        Dim list = DirectCast(o, Newtonsoft.Json.Linq.JArray).Where(Function(x) CInt(x("mintHeight")) < height AndAlso CInt(x("mintHeight")) > 0).Select(Function(x) New Coin(uint256.Parse(x("mintTxid")), CUInt(x("mintIndex")), New Money(CLng(x("value"))), Script.FromHex(x("script".ToString())))).ToList
        'Dim list = DirectCast(o, Newtonsoft.Json.Linq.JArray).Where(Function(x) CInt(x("confirmations")) > 1).Select(Function(x) New Coin(uint256.Parse(x("txid")), CUInt(x("vout")), New Money(CLng(x("satoshis"))), Script.FromHex(x("scriptPubKey".ToString())))).ToList
        If list.Count = 0 OrElse list.Count >= 20 Then Return list
        Dim fr As Decimal = 0
        If String.IsNullOrEmpty(feeRate) Then feeRate = "averageBTC"
        _RecommendedFeeRate.TryGetValue(feeRate, fr)
        If fr = 0 Then
            fr = _RecommendedFeeRate("averageBTC")
        End If
        Dim fee = fr * 226D
        Dim targetAmount = amount + fee
        Dim sortedList = list.OrderByDescending(Function(x) x.Amount)
        Dim coin = sortedList.ElementAt(0)
        If coin.Amount.ToDecimal(MoneyUnit.Satoshi) >= targetAmount Then
            Return New Coin() {coin}
        Else
            Return list
        End If
    End Function

    Public Shared Async Function EstimateFeeAsync(privateKey As String, toAddress As String, amount As Decimal, feeRate As String) As Task(Of BigInteger)
        Dim key As New BitcoinSecret(privateKey)
        If String.IsNullOrEmpty(feeRate) Then
            feeRate = "averageBTC"
        ElseIf feeRate.ToLower.EndsWith("btc") = False Then
            feeRate &= "BTC"
        End If
        Dim Coins = (Await GetUtxoList(key.GetAddress(ScriptPubKeyType.Legacy).ToString, amount, feeRate).ConfigureAwait(False)).ToList
        Dim AvailableAmount = Coins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.Satoshi))
        If AvailableAmount < amount Then
            Return Nothing
        End If
        Dim builder = Network.Main.CreateTransactionBuilder()
        Dim t As Transaction = Nothing
        Try
            t = builder.AddCoins(Coins).AddKeys(key).Send(key.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey, New Money(AvailableAmount / 2, MoneyUnit.Satoshi)) _
                .SetChange(key.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey).SendEstimatedFees(New FeeRate(_RecommendedFeeRate(feeRate))) _
                .BuildTransaction(True)
            'Catch ex As NBitcoin.NotEnoughFundsException
            '    Return Nothing
        Catch ex As Exception
            Return Nothing
        End Try
        If t Is Nothing Then Return Nothing
        Return t.GetFee(Coins.ToArray).Satoshi
    End Function

    Public Shared Async Function PrepareSendAsync(fromAddress As String, privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, feeRate As String, Optional tryCount As Integer = 3, Optional Nonce As BigInteger = Nothing, Optional fee As HexBigInteger = Nothing) As Task(Of TransferEvent)
        If coin.CoinCode.ToLower <> "btc" Then Return Nothing
        Dim key As New BitcoinSecret(privateKey)
        If String.IsNullOrEmpty(feeRate) Then
            feeRate = "averageBTC"
        ElseIf feeRate.ToLower.EndsWith("btc") = False Then
            feeRate &= "BTC"
        End If
        Dim Coins = (Await GetUtxoList(key.GetAddress(ScriptPubKeyType.Legacy).ToString, amount, feeRate).ConfigureAwait(False)).ToList
        Dim AvailableAmount = Coins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.Satoshi))
        If AvailableAmount < amount Then
            Dim neededAmount = (amount + _RecommendedFeeRate(feeRate) * 226) / Math.Pow(10, coin.Decimals)
            Dim btcAmount = amount / Math.Pow(10, coin.Decimals)
            Throw New Exception("Not enough funds to send transaction + fee. Available amount: " & Coins.Sum(Function(x) x.Amount.ToUnit(MoneyUnit.BTC)).ToString() & " Needed: " & neededAmount.ToString() & " (amount: " & btcAmount.ToString() & " + fee: " & (neededAmount - btcAmount).ToString() & ")")
        End If
        Dim builder = Network.Main.CreateTransactionBuilder()
        builder.OptInRBF = True
        Dim t As Transaction = Nothing
        Try
            If fee Is Nothing Then
                t = builder.AddCoins(Coins).AddKeys(key).Send(BitcoinAddress.Create(toAddress, Network.Main), New Money(amount, MoneyUnit.Satoshi)) _
                    .SetChange(key.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey).SendEstimatedFees(New FeeRate(_RecommendedFeeRate(feeRate))) _
                    .BuildTransaction(True)
            Else
                t = builder.AddCoins(Coins).AddKeys(key).Send(BitcoinAddress.Create(toAddress, Network.Main), New Money(amount, MoneyUnit.Satoshi)) _
                    .SetChange(key.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey).SendFees(New Money(fee.ToUlong)) _
                    .BuildTransaction(True)
            End If
        Catch ex As NBitcoin.NotEnoughFundsException
            'Dim Missing = DirectCast(ex.Missing, NBitcoin.Money).ToDecimal(MoneyUnit.Satoshi)
            'If Missing <= _RecommendedFeeRate(feeRate) * 226 Then
            builder = Network.Main.CreateTransactionBuilder()
            Try
                t = builder.AddCoins(Coins).AddKeys(key) _
                    .SetChange(BitcoinAddress.Create(toAddress, Network.Main)) _
                    .SendEstimatedFees(New FeeRate(_RecommendedFeeRate(feeRate))) _
                    .BuildTransaction(True)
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

        For Each x In t.Inputs
            x.Sequence = UInteger.MaxValue - 100
        Next
        builder.SignTransactionInPlace(t)
        Return New TransferEvent(btccoin, t.GetHash.ToString()) With {.RawBtcTx = t, .Amount = amount, .From = fromAddress, .[To] = toAddress}
    End Function

    Public Shared Async Function SendTransaction(TE As TransferEvent) As Task(Of TransferEvent)
        Dim uri As New Uri(NodeUrl)
        Dim ep As New IPEndPoint(IPAddress.Parse(uri.Host), uri.Port)
        Using n = Await Node.ConnectAsync(Network.Main, ep).ConfigureAwait(False)
            n.VersionHandshake()
            Await n.SendMessageAsync(New InvPayload(InventoryType.MSG_TX, TE.RawBtcTx.GetHash())).ConfigureAwait(False)
            Await n.SendMessageAsync(New TxPayload(TE.RawBtcTx)).ConfigureAwait(False)
            Await Task.Delay(2000).ConfigureAwait(False)
        End Using
        Return TE
    End Function

    Friend Shared Async Function GetTransactionStatusAsync(txID As String, coin As CryptoCoin, ConfirmationsNeeded As Integer) As Task(Of Integer)
        If coin.CoinCode.ToLower <> "btc" Then Return 0
        If String.IsNullOrEmpty(txID) Then Return 0
        Dim client = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network.Main)
        Try
            Dim tx As RawTransactionInfo
            Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                tx = Await client.GetRawTransactionInfoAsync(uint256.Parse(txID)).ConfigureAwait(False)
            Finally
                NodeAccessLimit.Release(1)
            End Try
            'If tx.BlockHash Is Nothing OrElse tx.Confirmations =0 Then Return 1 ' To be mined
            If tx.Confirmations >= ConfirmationsNeeded Then Return 2 ' Completed
            Return 4 ' Processing
        Catch ex As Exception
            Return 3 ' Cancelled
        End Try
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
                dt = blk.BlockTime.DateTime
                blockDates(blockNumber) = dt
                blockRemoveDates(blockNumber) = Now.AddDays(3)
            End If
        Finally
            blockDatesLock.Release()
        End Try

        Return dt
    End Function

    Private Shared Function FindStartBlock(startDate As Date) As Task(Of UInteger)
        Return FindStartBlock(startDate, 0)
    End Function
    Private Shared Async Function FindStartBlock(startDate As Date, StartBlock As UInteger) As Task(Of UInteger)
        Dim latest As UInteger
        Dim client As New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network.Main)
        Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            latest = Await client.GetBlockCountAsync().ConfigureAwait(False)
        Finally
            NodeAccessLimit.Release(1)
        End Try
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
        Dim url = InsightUrl + "address/" + incomingAddress + "?limit=100"
        If pageNum > 0 Then
            url += "&pageNum=" + pageNum
        End If

        Using wc As New WebClient()
            Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                Return Await wc.DownloadStringTaskAsync(url).ConfigureAwait(False)
            Finally
                NodeAccessLimit.Release(1)
            End Try
        End Using
    End Function


    Public Shared Async Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent))
        If coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = "btc") Is Nothing Then Return New List(Of TransferEvent)()

        Dim json As String = Await LoadTxs(incomingAddress, 0).ConfigureAwait(False)
        Dim client = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network.Main)
        Dim height = Await client.GetBlockCountAsync().ConfigureAwait(False)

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
            Dim inputs = rtx.Transaction.Inputs.Select(Function(x) x.ScriptSig.GetSignerAddress(Network.Main)).Distinct.ToList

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
            ret.Add(te)
        Next
        Return ret
    End Function

    Public Shared Async Function GetAllTransactionsAsync(AddressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent))
        If coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = "btc") Is Nothing Then Return New List(Of TransferEvent)()

        'Dim json As String = Await LoadTxs(incomingAddress, 0).ConfigureAwait(False)
        'Dim client = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network.Main)
        'Dim height = Await client.GetBlockCountAsync().ConfigureAwait(False)

        'Dim txs = DirectCast(Newtonsoft.Json.JsonConvert.DeserializeObject(json), Newtonsoft.Json.Linq.JArray)
        Dim ret As New List(Of TransferEvent)
        'For Each tx In txs

        '    Dim confirmations = height - tx("mintHeight").ToObject(Of Integer)
        '    If confirmations = 0 Then Continue For
        '    Dim rtx As RawTransactionInfo

        '    Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
        '    Try
        '        rtx = Await client.GetRawTransactionInfoAsync(uint256.Parse(tx("mintTxid").ToObject(Of String))).ConfigureAwait(False)
        '    Finally
        '        NodeAccessLimit.Release(1)
        '    End Try
        '    Dim inputs = rtx.Transaction.Inputs.Select(Function(x) x.ScriptSig.GetSignerAddress(Network.Main)).Distinct.ToList

        '    Dim vin = tx("vin").FirstOrDefault(Function(x) x("addr").ToObject(Of String) = incomingAddress)
        '    If vin IsNot Nothing Then
        '        Dim toAddresses As New HashSet(Of String)
        '        tx("vout").ToList.ForEach(Sub(x) x("scriptPubKey")("addresses").Values(Of String).Where(Function(z) z <> incomingAddress).ToList.ForEach(Sub(y) toAddresses.Add(y)))
        '        'If toAddresses.Count = 0 Then
        '        '    toAddresses.Add(incomingAddress)
        '        'End If
        '        Dim te = New TransferEvent(btccoin, "") With {
        '                .Amount = tx("vin").Where(Function(x) x("addr").ToObject(Of String) = incomingAddress).Sum(Function(y) y("value").ToObject(Of Decimal)) - tx("vout").Where(Function(x) x("scriptPubKey")("addresses").Values(Of String).Contains(incomingAddress)).Sum(Function(y) y("value").ToObject(Of Decimal)),
        '                .BlockDate = ReferenceDate.AddSeconds(tx("blocktime").ToObject(Of Long)),
        '                .BlockNumber = tx("blockheight").ToObject(Of Integer),
        '                .Coin = btccoin,
        '                .From = incomingAddress,
        '                .[To] = String.Join(",", toAddresses),
        '                .TxID = tx("txid").ToObject(Of String)
        '            }
        '        If te.BlockDate < startDate Then Exit For
        '        ret.Add(te)
        '    Else
        '        Dim vout = tx("vout").FirstOrDefault(Function(x) x("scriptPubKey")("addresses").Values(Of String).Contains(incomingAddress))
        '        If vout IsNot Nothing Then
        '            Dim fromAddresses As New HashSet(Of String)
        '            tx("vin").ToList.ForEach(Sub(x) fromAddresses.Add(x("addr")))
        '            Dim te = New TransferEvent(btccoin, "") With {
        '                .Amount = tx("vout").Where(Function(x) x("scriptPubKey")("addresses").Values(Of String).Contains(incomingAddress)).Sum(Function(y) y("value").ToObject(Of Decimal)),
        '                .BlockDate = ReferenceDate.AddSeconds(tx("blocktime").ToObject(Of Long)),
        '                .BlockNumber = tx("blockheight").ToObject(Of Integer),
        '                .Coin = btccoin,
        '                .From = String.Join(",", fromAddresses),
        '                .[To] = incomingAddress,
        '                .TxID = tx("txid").ToObject(Of String)
        '            }
        '            If te.BlockDate < startDate Then Exit For
        '            ret.Add(te)
        '        End If
        '    End If
        'Next
        Return ret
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
        Dim ret As New BlockchainDetail
        If coin.CoinCode.ToLower <> "btc" Then Return Nothing
        If String.IsNullOrEmpty(txID) Then Return Nothing
        Dim client = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network.Main)
        Try
            Dim tx As RawTransactionInfo

            Dim coins As ICoin()
            Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                tx = Await client.GetRawTransactionInfoAsync(uint256.Parse(txID)).ConfigureAwait(False)
                Dim cTasks = tx.Transaction.Inputs.Select(Function(x) FindCoin(client, x.PrevOut)).ToArray()
                coins = Await Task.WhenAll(cTasks).ConfigureAwait(False)
            Finally
                NodeAccessLimit.Release(1)
            End Try
            Dim inputs = tx.Transaction.Inputs.Select(Function(x) x.ScriptSig.GetSignerAddress(Network.Main)).Distinct.ToList
            Dim outputs = tx.Transaction.Outputs.Where(Function(x) Not inputs.Contains(x.ScriptPubKey.GetDestinationAddress(Network.Main)))
            ret.amount = outputs.Sum(Function(x) x.Value.ToDecimal(MoneyUnit.Satoshi))
            ret.coinCode = coin.CoinCode
            ret.Confirmations = tx.Confirmations
            If ret.Confirmations = 0 Then
                ret.ConfirmStatus = -1
            ElseIf ret.Confirmations < 6 Then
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
            ret.To = String.Join(",", outputs.Select(Function(x) x.ScriptPubKey.GetDestinationAddress(Network.Main)))
            ret.txID = tx.Hash.ToString()
        Catch ex As Exception
            Return Nothing
        End Try
        Return ret
    End Function

    Public Shared Function GetWalletAddress(pk As String) As String
        Dim key As New BitcoinSecret(pk)
        Return key.GetAddress(ScriptPubKeyType.Legacy).ToString
    End Function

    Public Shared Async Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger))
        Dim client = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network.Main)
        Dim height = Await client.GetBlockCountAsync().ConfigureAwait(False)
        Dim response = Await client.SendCommandAsync("getblockstats", height).ConfigureAwait(False)
        Dim p0 = CDec(response.Result("feerate_percentiles")(0))
        Dim p1 = CDec(response.Result("feerate_percentiles")(1))
        Dim p3 = CDec(response.Result("feerate_percentiles")(3))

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
        Dim client = New RPCClient($"{RpcUsername}:{RpcPassword}", RpcUrl, Network.Main)
        Dim key As New BitcoinSecret(privateKey)
        Dim tx = Await client.GetRawTransactionAsync(uint256.Parse(txID)).ConfigureAwait(False)
        Dim builder = Network.Main.CreateTransactionBuilder()
        Dim t As Transaction = Nothing
        Try
            Dim coins = tx.Inputs.Select(Function(c) GetCoinFromTxIn(client, c).GetAwaiter().GetResult).ToArray
            builder.AddCoins(coins)
            builder.OptInRBF = True
            builder.AddKeys(key)
            Dim outputs = tx.Outputs.Where(Function(x) Not x.ScriptPubKey.GetDestinationAddress(Network.Main).Equals(key.GetAddress(ScriptPubKeyType.Legacy)))
            For Each o In outputs
                builder.Send(o.ScriptPubKey, o.Value)
            Next
            builder.SetChange(key.GetAddress(ScriptPubKeyType.Legacy).ScriptPubKey)
            builder.SendEstimatedFees(New FeeRate(newFeeRate))
            t = builder.BuildTransaction(True)
        Catch ex As Exception
            Throw New Exception("Error while building transaction", ex)
        End Try

        For Each x In t.Inputs
            x.Sequence = x.Sequence.Value + 1
        Next
        builder.SignTransactionInPlace(t)
        Dim te As New TransferEvent(Nothing, t.GetHash.ToString()) With {.RawBtcTx = t}
        Return Await SendTransaction(te).ConfigureAwait(False)
    End Function

    Private Shared Async Function GetCoinFromTxIn(client As RPCClient, c As TxIn) As Task(Of Coin)
        Dim tx = Await client.GetRawTransactionAsync(c.PrevOut.Hash).ConfigureAwait(False)
        Return tx.Outputs.AsCoins.ElementAt(c.PrevOut.N)
    End Function
End Class
