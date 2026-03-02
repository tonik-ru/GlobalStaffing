Imports System.Net
Imports System.Net.Http
Imports System.Numerics
Imports System.Threading
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.BlockchainAccess.Ethereum
Imports GlobalStaffingCrypto.BlockchainAccess.Ethereum.Etherscan.DTO
Imports GlobalStaffingCrypto.BlockchainAccess.Signer
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffingCrypto.Core.Cache
Imports GlobalStaffingCrypto.EthDTO
Imports GlobalStaffingCrypto.Services
Imports Nethereum.ABI.FunctionEncoding.Attributes
Imports Nethereum.Contracts
Imports Nethereum.Contracts.MessageEncodingServices
Imports Nethereum.Hex.HexConvertors.Extensions
Imports Nethereum.Hex.HexTypes
Imports Nethereum.JsonRpc.Client
Imports Nethereum.RPC.Eth.Blocks
Imports Nethereum.RPC.Eth.DTOs
Imports Nethereum.RPC.TransactionManagers
Imports Nethereum.RPC.TransactionTypes
Imports Nethereum.Signer
Imports Nethereum.StandardTokenEIP20
Imports Nethereum.StandardTokenEIP20.ContractDefinition
Imports Nethereum.Util
Imports Nethereum.Web3
Imports Nethereum.Web3.Accounts
Imports Nett
Imports Newtonsoft.Json.Linq

Public Class EthBase

    Protected LongTimeNodeURL As String
    Protected _NodeURL As String
    Public ReadOnly Property NodeURL As String
        Get
            Return _NodeURL
        End Get
    End Property
    'Public Shared ReadOnly ethcoin As New CryptoCoin() With {.CoinCode = "ETH", .Decimals = 18, .Network = "ETH", .isCredit = False, .ContractAddress = ""}

    Protected _cache As ICache
    Protected ReadOnly _blockCachePeriod As TimeSpan = TimeSpan.FromMinutes(1)

    Protected _nativeCoin As New CryptoCoin() With {.CoinCode = "ETH", .Decimals = 18, .Network = "ETH"}
    Protected _supportsEIP1559 As Boolean = True

    Protected blockDates As Dictionary(Of BigInteger, DateTime)
    Protected blockRemoveDates As Dictionary(Of BigInteger, DateTime)
    Protected Const ReferenceDate = #1-1-1970#
    Protected Username As String
    Protected Password As String
    Protected Url As String
    Protected AuthenticationHeader As Net.Http.Headers.AuthenticationHeaderValue

    Protected syncRecommendedGasPrice As New Object

    Protected Shared defaultGasSpeed As String = "average"
    Protected _RecommendedGasPrice As New Dictionary(Of String, Decimal)
    Protected NodeAccessLimit As New SemaphoreSlim(70, 70)
    Protected NodeHeavyAccessLimit As New SemaphoreSlim(10, 10)
    Protected Shared FileAccessLoc As New Object
    Protected Shared LogTransactionsFromNode As Boolean

    Protected web3 As Web3
    Protected network As String

    Protected _etherscanApiSecret As String
    Protected _etherscanBaseUrl As String
    Private _hc As HttpClient

    Public ReadOnly Property RecommendedGasPrices As Dictionary(Of String, Decimal)
        Get
            Return _RecommendedGasPrice
        End Get
    End Property

    Public Property RecommendedGasPrice(gasSpeed As String) As BigInteger
        Get
            SyncLock syncRecommendedGasPrice
                'Dim web3 As New Web3(Url, Nothing, AuthenticationHeader)
                'Dim gp = web3.Eth.GasPrice.SendRequestAsync().GetAwaiter().GetResult()
                Dim v As BigInteger = 0
                If _RecommendedGasPrice.TryGetValue(If(gasSpeed, defaultGasSpeed), v) Then
                    Return v
                End If
                Return 0
            End SyncLock
        End Get
        Set(value As BigInteger)
            SyncLock syncRecommendedGasPrice
                _RecommendedGasPrice(If(gasSpeed, defaultGasSpeed)) = value
            End SyncLock
        End Set
    End Property

    Sub New()
        Dim reader = New System.Configuration.AppSettingsReader
        Username = reader.GetValue("EthUsername", GetType(String)) ' ""
        Password = reader.GetValue("EthPassword", GetType(String)) ' "7a046bee5fb4460b98f9c1f15f518eb7"
        Url = reader.GetValue("EthUrl", GetType(String)) ' "https://mainnet.infura.io/v3/b1510d0b17e545b59c3aa96db190a3c0"
        _NodeURL = reader.GetValue("EthNodeUrl", GetType(String))
        LongTimeNodeURL = "http://144.168.49.233:3000/"
        AuthenticationHeader = New Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(Text.Encoding.UTF8.GetBytes(Username + ":" + Password)))

        blockRemoveDates = New Dictionary(Of BigInteger, Date)
        blockDates = New Dictionary(Of BigInteger, Date)
        _RecommendedGasPrice("safeLow") = 10000000000
        _RecommendedGasPrice("average") = 12500000000
        _RecommendedGasPrice("fast") = 20000000000
        _RecommendedGasPrice("fastest") = 35000000000
        defaultGasSpeed = reader.GetValue("EthSelectGasPrice", GetType(String))
        LogTransactionsFromNode = reader.GetValue("LogTransactionsFromNode", GetType(Boolean))
        Nethereum.JsonRpc.Client.ClientBase.ConnectionTimeout = TimeSpan.FromSeconds(300)

        web3 = New Web3(Url, Nothing, AuthenticationHeader)
        network = "ETH"

        Try
            _etherscanApiSecret = CStr(reader.GetValue("etherscanApiSecret", GetType(String)))
        Catch
        End Try
        If String.IsNullOrWhiteSpace(_etherscanApiSecret) Then _etherscanApiSecret = "UGSWU26N2IM4YV1WD3TEAYF7T546C342QD"
        _hc = New HttpClient()
        _hc.DefaultRequestHeaders.Add(HttpRequestHeader.ContentType.ToString(), "application/json")
        _etherscanBaseUrl = "https://api.etherscan.io/v2"
        _cache = ServiceFactory.GetMemoryCache()
    End Sub

    Friend Async Function GetBalanceAsync(incomingAddress As String, coin As CryptoCoin, Optional blockNumber As ULong = 0) As Task(Of BigInteger)
        If coin.CoinCode.ToLower = "btc" Then Return 0
        'Dim web3 As New Web3(Url, Nothing, AuthenticationHeader)

        Dim result As BigInteger

        Await Log("GetBalanceAsync" & vbTab & System.Environment.StackTrace.Replace(vbCr, " ").Replace(vbLf, " ")).ConfigureAwait(False)

        Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            Debug.Print(incomingAddress & " " & coin.CoinCode)
            Dim block = New BlockParameter()
            If blockNumber > 0 Then block.SetValue(blockNumber)
            Dim st = ExecutionTimeLogger.Start()
            If String.IsNullOrEmpty(coin.ContractAddress) Then
                result = (Await Executor.ExecuteWithRetryAsync(Function() web3.Eth.GetBalance.SendRequestAsync(incomingAddress, block), 3).ConfigureAwait(False)).Value
                'Await ExecutionTimeLogger.Stop("Eth.GetBalance", st).ConfigureAwait(False)
            Else
                Dim service As New StandardTokenService(web3, coin.ContractAddress)
                result = Await Executor.ExecuteWithRetryAsync(Function() service.BalanceOfQueryAsync(incomingAddress, block), 3).ConfigureAwait(False)
                'Await ExecutionTimeLogger.Stop("Eth.BalanceOfQueryAsync", st).ConfigureAwait(False)
            End If
        Finally
            NodeAccessLimit.Release(1)
        End Try
        Return result
    End Function

    Public Async Function GetTransactionByHash(txID As String) As Task(Of Transaction)
        'Dim web3 As New Web3(Url, Nothing, AuthenticationHeader)
        Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            Dim st = ExecutionTimeLogger.Start()
            Dim T = Await Executor.ExecuteWithRetryAsync(Function() web3.Eth.Transactions.GetTransactionByHash.SendRequestAsync(txID), 3).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetTransactionByHash", st).ConfigureAwait(False)
            Return T
        Finally
            NodeAccessLimit.Release(1)
        End Try
    End Function

    Public Async Function GetTransactionWithLogs(txID As String) As Task(Of TransactionFB)
        Dim ret As TransactionFB = Nothing
        Dim st = ExecutionTimeLogger.Start()
        Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            Dim st1 = ExecutionTimeLogger.Start()
            Dim T = Await Executor.ExecuteWithRetryAsync(Function() web3.Eth.Transactions.GetTransactionByHash.SendRequestAsync(txID), 3).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetTransactionByHash", st1).ConfigureAwait(False)
            If T Is Nothing Then Return Nothing
            st1 = ExecutionTimeLogger.Start()
            Dim R = Await Executor.ExecuteWithRetryAsync(Function() web3.Eth.Transactions.GetTransactionReceipt.SendRequestAsync(txID), 3).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetTransactionReceipt", st1).ConfigureAwait(False)
            ret = New TransactionFB
            ret.blockHeight = T.BlockNumber.ToUlong
            ret.blockTime = Await GetBlockDateAsync(web3, T.BlockNumber).ConfigureAwait(False)
            ret.fee = R?.CumulativeGasUsed
            ret.from = T.From
            ret.gasLimit = T.Gas
            ret.gasPrice = T.GasPrice
            ret.logs = R.Logs.Select(Function(x) New Log() With {
                                         .address = x("address"),
                                         .data = x("data"),
                                         .logIndex = New HexBigInteger(x("logIndex")).ToUlong,
                                         .name = "",
                                         .topics = x("topics").Select(Function(y) y.ToString()).ToList,
                                         .events = Nothing}).ToList
            ret.transferEvents = R.DecodeAllEvents(Of TransferEventDTO)
            ret.nonce = T.Nonce.ToUlong
            ret.receipt = New Receipt() With {.Status = R.Status.ToUlong}
            ret.transactionIndex = T.TransactionIndex.ToUlong
            ret.txid = T.TransactionHash
            ret.value = T.Value
            ret._to = T.To
        Finally
            NodeAccessLimit.Release(1)
        End Try
        Await ExecutionTimeLogger.Stop("Eth.GetTransactionWithLogs", st).ConfigureAwait(False)
        Return ret
    End Function

    Public Async Function GetTransactionStatusAsync(TE As TransferEvent, pk As String, coin As CryptoCoin, Optional ConfirmationsNeeded As Integer = -1) As Task(Of Crypto.TransactionStatusResult)
        If coin.CoinCode.ToLower = "btc" Then Return New Crypto.TransactionStatusResult(0, 0)
        If String.IsNullOrEmpty(TE.TxID) Then Return New Crypto.TransactionStatusResult(0, 0)
        If ConfirmationsNeeded < 0 Then ConfirmationsNeeded = GetReliableConfirmationCount()
        'Dim web3 As New Web3(Url, Nothing, AuthenticationHeader)
        Dim T As TransactionReceipt

        Await Log("GetTransactionStatusAsync").ConfigureAwait(False)
        Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            Dim st = ExecutionTimeLogger.Start()
            web3.Eth.Transactions.SetDefaultBlock(BlockParameter.CreatePending())
            T = Await Executor.ExecuteWithRetryAsync(Function() web3.Eth.Transactions.GetTransactionReceipt.SendRequestAsync(TE.TxID), 3).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetTransactionReceipt", st).ConfigureAwait(False)
        Finally
            NodeAccessLimit.Release(1)
        End Try
        'Dim T = Await web3.Eth.Transactions.GetTransactionByHash.SendRequestAsync(txID).ConfigureAwait(False)
        If T Is Nothing AndAlso Not String.IsNullOrEmpty(TE.RawTx) AndAlso Not String.IsNullOrEmpty(pk) Then
            Try
                Dim teNew = Await SendTransaction(pk, TE).ConfigureAwait(False)
                If teNew.TxID = TE.TxID Then Return New Crypto.TransactionStatusResult(4, ConfirmationsNeeded)
            Catch ex As Exception
                If ex.ToString.IndexOf("nonce too low") > -1 Then
                    Return New Crypto.TransactionStatusResult(0, 0, ConfirmationsNeeded, ex.Message)
                Else
                    Return New Crypto.TransactionStatusResult(3, 0, ConfirmationsNeeded, ex.Message)
                End If
            End Try
        End If
        If T Is Nothing Then Return New Crypto.TransactionStatusResult(4, ConfirmationsNeeded) ' Processing
        If T.Status.Value.IsZero Then Return New Crypto.TransactionStatusResult(3, ConfirmationsNeeded) ' Cancelled
        If T.BlockNumber.Value.IsZero Then Return New Crypto.TransactionStatusResult(4, ConfirmationsNeeded) ' Processing
        Dim txBlockID = T.BlockNumber.Value
        Dim LastBlockID As BigInteger
        'Await Task.Delay(5000).ConfigureAwait(False)
        Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            Dim st = ExecutionTimeLogger.Start()
            LastBlockID = (Await web3.Eth.Blocks.GetBlockNumber.SendRequestAsync().ConfigureAwait(False)).Value
            Await ExecutionTimeLogger.Stop("Eth.GetBlockNumber", st).ConfigureAwait(False)
        Finally
            NodeAccessLimit.Release(1)
        End Try
        Dim conf = LastBlockID - txBlockID + 1
        If conf >= ConfirmationsNeeded Then Return New Crypto.TransactionStatusResult(2, conf, ConfirmationsNeeded) ' Completed
        Return New Crypto.TransactionStatusResult(2, conf, ConfirmationsNeeded) ' Processing
    End Function

    Public Overridable Async Function PrepareSendAsync(fromAddress As String, privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, Optional tryCount As Integer = 3, Optional Nonce As HexBigInteger = Nothing, Optional gasLimit As HexBigInteger = Nothing) As Task(Of TransferEvent)
        Dim needRestart = False
        Dim throwEx As Exception = Nothing
        Await Log("SendAsync").ConfigureAwait(False)
        Dim st = ExecutionTimeLogger.Start()
        Dim selectedGasPrice As BigInteger = 1
        If coin.isBBNetwork = False Then
            Dim gasPrices = Await GetGasPrices().ConfigureAwait(False)
            If String.IsNullOrEmpty(gasSpeed) OrElse (Not gasPrices.TryGetValue(gasSpeed, selectedGasPrice)) Then
                selectedGasPrice = RecommendedGasPrice(gasSpeed)
            End If
        End If
        If gasLimit Is Nothing OrElse gasLimit.Value > 500000 Then
            gasLimit = New HexBigInteger(Await EstimateGasAsync(Nothing, toAddress, coin, amount, fromAddress).ConfigureAwait(False))
            If String.IsNullOrEmpty(coin.ContractAddress) Then
                If gasLimit.Value < 21000 Then gasLimit = New HexBigInteger(21000)
            Else
                If gasLimit.Value < 75000 Then gasLimit = New HexBigInteger(75000)
            End If
        End If
        Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            If coin.CoinCode.ToLower = "btc" Then Return Nothing
            'Dim account As New Account(privateKey)
            Dim web3 As New Web3(Url, Nothing, AuthenticationHeader)
            Dim ti As TransactionInput = Nothing
            Dim gasKey = If(String.IsNullOrEmpty(gasSpeed), "average", gasSpeed)
            Dim MaxPriorityFeePerGas As BigInteger = 0
            Dim MaxFeePerGas As BigInteger = 0

            If _supportsEIP1559 Then
                Dim feeSuggestion = Await GetGasPrices1559().ConfigureAwait(False)
                If feeSuggestion.MaxPriorityFeePerGas.ContainsKey(gasKey) Then
                    MaxPriorityFeePerGas = feeSuggestion.MaxPriorityFeePerGas(gasKey)
                Else
                    MaxPriorityFeePerGas = feeSuggestion.MaxPriorityFeePerGas("average")
                End If

                MaxFeePerGas = If(String.Compare(gasKey, "fastest", True) = 0, feeSuggestion.MaxFeePerGas * 2, feeSuggestion.MaxFeePerGas)
                If MaxPriorityFeePerGas > MaxFeePerGas Then
                    MaxPriorityFeePerGas = MaxFeePerGas
                End If
            End If

            If String.IsNullOrEmpty(coin.ContractAddress) Then
                ti = New TransactionInput With {
                    .From = fromAddress,
                    .Gas = If(gasLimit, New HexBigInteger(21000)),
                    .GasPrice = New HexBigInteger(selectedGasPrice),
                    .[To] = toAddress,
                    .Value = New HexBigInteger(coin.AmountToBigInteger(Math.Floor(amount)))
                }

                If _supportsEIP1559 Then
                    ti.MaxFeePerGas = New HexBigInteger(MaxFeePerGas)
                    ti.MaxPriorityFeePerGas = New HexBigInteger(MaxPriorityFeePerGas)
                    ti.Type = New HexBigInteger(TransactionType.EIP1559)
                End If

                If Nonce IsNot Nothing Then
                    ti.Nonce = New HexBigInteger(Nonce)
                End If
            Else
                Dim svc As New FunctionMessageEncodingService(Of TransferFunction)
                svc.SetContractAddress(coin.ContractAddress)
                Dim func As TransferFunction
                func = New TransferFunction With {
                    .[To] = toAddress,
                    .Value = coin.AmountToBigInteger(amount),
                    .GasPrice = selectedGasPrice,
                    .Gas = If(gasLimit, New BigInteger(75000))
                }

                If _supportsEIP1559 Then
                    func.MaxFeePerGas = New HexBigInteger(MaxFeePerGas)
                    func.MaxPriorityFeePerGas = New HexBigInteger(MaxPriorityFeePerGas)
                    func.TransactionType = TransactionType.EIP1559
                End If

                If Nonce IsNot Nothing Then func.Nonce = Nonce.Value
                ti = svc.CreateTransactionInput(func)
                ti.From = fromAddress
            End If
            If ti IsNot Nothing Then
                If ti.Nonce Is Nothing Then
                    ti.Nonce = Await web3.Eth.Transactions.GetTransactionCount.SendRequestAsync(ti.From, BlockParameter.CreatePending).ConfigureAwait(False)
                End If
                If ti.Gas Is Nothing Then
                    Dim estGas = Await web3.TransactionManager.EstimateGasAsync(ti).ConfigureAwait(False)
                    ti.Gas = estGas
                End If

                Dim res As New TransferEvent(coin, "") With {
                    .RawTx = Newtonsoft.Json.JsonConvert.SerializeObject(ti),
                    .GasLimit = ti.Gas.Value,
                    .GasPrice = ti.GasPrice.Value,
                    .Nonce = ti.Nonce.Value,
                    .From = ti.From,
                    .[To] = toAddress,
                    .Amount = amount,
                    .SignStatus = eSignTransactionStatus.NotSigned
                    }

                'res = Await SignTransaction(web3, ti, coin).ConfigureAwait(False)
                'If Not String.IsNullOrEmpty(coin.ContractAddress) Then
                '    res.Amount = amount
                '    res.To = toAddress
                'End If



                Await ExecutionTimeLogger.Stop("Eth.PrepareSendAsync", st).ConfigureAwait(False)
                Return res
            End If
        Catch ex As LostTransactionException
            ex.fromAddress = fromAddress
            ex.toAddress = toAddress
            ex.coin = coin
            ex.lastBlock = New HexBigInteger(GetLastBlockValue)
            throwEx = ex
        Catch ex As Exception
            If Nonce Is Nothing AndAlso ex.Message.IndexOf("nonce too low") >= 0 AndAlso tryCount > 1 Then
                needRestart = True
            Else
                throwEx = New Exception("Error in SendAsync", ex)
            End If
        Finally
            NodeAccessLimit.Release(1)
        End Try
        If needRestart Then
            Return Await PrepareSendAsync(fromAddress, privateKey, toAddress, coin, amount, gasSpeed, tryCount - 1, Nonce, gasLimit)
        End If

        If throwEx IsNot Nothing Then Throw throwEx
        Return Nothing
    End Function

    Public Async Function SendTransaction(privateKey As String, TE As TransferEvent) As Task(Of TransferEvent)
        'this will happen, if we just sign message and dont need to send it onchain (for CowSwap for ex)
        'maybe we should make it mote generic, but for test it ok
        If TE.RawTx.Contains("message") Then
            Return TE
        End If

        Dim web3 = New Web3(Url, Nothing, AuthenticationHeader)
        Await Log("SendTransaction").ConfigureAwait(False)
        Dim lastException As Exception = Nothing

        Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            Try
                Dim st = ExecutionTimeLogger.Start()
                Dim txID = Await web3.Eth.Transactions.SendRawTransaction.SendRequestAsync(TE.RawTx).ConfigureAwait(False)
                Await ExecutionTimeLogger.Stop($"Eth.SendRawTransaction({TE.TransactionId}):{txID}", st).ConfigureAwait(False)
                TE.TxID = txID
                Return TE
            Catch ex As Exception
                lastException = ex
                If ex.ToString.IndexOf("already known") > 0 OrElse ex.ToString.IndexOf("connection was closed") > 0 Then
                    Return TE
                Else
                    Throw New Exception("SendTransaction Error - " & ex.Message, ex)
                End If
            Finally
                Dim rec As New SendTxLogRecord With {.txID = TE.TxID, .err = lastException?.ToString, .rawTx = TE.RawTx}
                LogTx("SendTransaction: " & vbCrLf & Newtonsoft.Json.JsonConvert.SerializeObject(rec, Newtonsoft.Json.Formatting.Indented))
            End Try
        Finally
            NodeAccessLimit.Release(1)
        End Try
    End Function

    Public Async Function SignTransaction(coin As CryptoCoin, privateKey As String, te As TransferEvent) As Task(Of TransferEvent)
        Dim account As Nethereum.RPC.Accounts.IAccount

        If te.IsColdStorage Then
            If IsMessageSignature(te) Then
                Return Await SignMessage(coin, privateKey, te)
            End If
            Dim mpcSigner = New EthExternalServiceSigner(ApiClientFactory.GetSignerApiClient(), privateKey, te)
            Dim extAcc = New ExternalAccount(mpcSigner)
            Await extAcc.InitialiseAsync()
            extAcc.InitialiseDefaultTransactionManager(New RpcClient(New Uri(Url)))
            account = extAcc
        Else
            account = New Account(privateKey)
        End If

        Dim web3 As New Web3(account, Url, Nothing, AuthenticationHeader)
        Dim ti = Newtonsoft.Json.JsonConvert.DeserializeObject(Of TransactionInput)(te.RawTx)
        Return Await SignTransaction(web3, ti, coin).ConfigureAwait(False)
    End Function

    Private Async Function SignMessage(coin As CryptoCoin, privateKey As String, te As TransferEvent) As Task(Of TransferEvent)
        Dim mpcSigner = New EthExternalServiceSigner(ApiClientFactory.GetSignerApiClient(), privateKey, te)
        Dim smd = Newtonsoft.Json.JsonConvert.DeserializeObject(Of SignatureDto)(te.RawTx)
        If smd.SignatureType = "message" Then
            Dim msgSignnature = Await mpcSigner.SignAsync(HexByteConvertorExtensions.HexToByteArray(smd.Message))
            smd.Signature = EcdsaSignatureToHex(msgSignnature)
            te.RawTx = Newtonsoft.Json.JsonConvert.SerializeObject(smd)
            te.SignStatus = eSignTransactionStatus.FullSigned
            Return te
        Else
            Throw New ApplicationException("Unknown signature request type")
        End If
    End Function

    Private Function IsMessageSignature(te As TransferEvent) As Boolean
        If Not String.IsNullOrEmpty(te.RawTx) AndAlso te.RawTx.Contains("message") Then
            Return True
        End If
        Return False
    End Function

    Public Function EcdsaSignatureToHex(ecSignature As EthECDSASignature) As String
        Dim vValue As Integer = 0
        If ecSignature.V IsNot Nothing AndAlso ecSignature.V.Length > 0 Then
            vValue = CInt(New BigInteger(ecSignature.V))
        End If
        If vValue < 27 Then vValue += 27

        Dim r(31) As Byte
        Dim s(31) As Byte
        Dim rSrc = ecSignature.R
        Dim sSrc = ecSignature.S
        Array.Copy(rSrc, Math.Max(0, rSrc.Length - 32), r, Math.Max(0, 32 - rSrc.Length), Math.Min(32, rSrc.Length))
        Array.Copy(sSrc, Math.Max(0, sSrc.Length - 32), s, Math.Max(0, 32 - sSrc.Length), Math.Min(32, sSrc.Length))

        Dim combined(64) As Byte
        Array.Copy(r, 0, combined, 0, 32)
        Array.Copy(s, 0, combined, 32, 32)
        combined(64) = CByte(vValue)

        Return combined.ToHex(True)
    End Function

    Protected Async Function SignTransaction(Web3 As Web3, ti As TransactionInput, Coin As CryptoCoin) As Task(Of TransferEvent)
        Dim txID As String = Nothing
        Dim rawtx As String = Nothing
        Dim logNonce As String = "Nonce: " & ti.Nonce?.ToString
        Dim lastException As Exception = Nothing
        Dim logGas As String = "Gas: " & ti.Gas?.ToString()
        Dim txHash As String = ""
        Try

            rawtx = Await Web3.TransactionManager.SignTransactionAsync(ti).ConfigureAwait(False)

            txHash = Nethereum.Util.Sha3Keccack.Current.CalculateHash(rawtx.HexToByteArray()).ToHex(True)
            txID = txHash
            'txID = Await Web3.Eth.Transactions.SendRawTransaction.SendRequestAsync(rawtx).ConfigureAwait(False)
        Catch ex As Exception
            lastException = ex
            If ex.ToString.IndexOf("timeout") < 0 Then Throw
        Finally
            Dim rec As New SendTxLogRecord With {.tx = ti, .txID = txHash, .err = lastException?.ToString, .gasDetails = logGas, .nonceDetails = logNonce, .maxFeePerGas = (CDec(If(ti.MaxFeePerGas, New HexBigInteger(0)).Value) / 1000000000D).ToString, .maxPriorityFeePerGas = (CDec(If(ti.MaxPriorityFeePerGas, New HexBigInteger(0)).Value) / 1000000000D).ToString}
            LogTx("PrepareSendAsync: " & vbCrLf & Newtonsoft.Json.JsonConvert.SerializeObject(rec, Newtonsoft.Json.Formatting.Indented))
        End Try
        If lastException?.ToString.IndexOf("timeout") >= 0 AndAlso String.IsNullOrEmpty(txHash) = False Then
            'For i As Integer = 1 To 10
            '    Dim trx = Await Web3.Eth.Transactions.GetTransactionByHash.SendRequestAsync(txHash).ConfigureAwait(False)
            '    If trx IsNot Nothing Then
            '        Return New TransferEvent(Coin, txHash) With {.GasLimit = trx.Gas.Value,
            '                                            .GasPrice = trx.GasPrice.Value,
            '                                            .Nonce = trx.Nonce.Value,
            '                                            .From = ti.From,
            '                                            .To = ti.To,
            '                                            .Amount = CDec(ti.Value.Value)}
            '    End If
            '    Await Task.Delay(5000).ConfigureAwait(False)
            'Next
            'Throw New LostTransactionException("Failed to recover from timeout", txHash, ti.From, ti.To, Nothing, ti.Value, Nothing, ti)
        End If
        If lastException IsNot Nothing Then
            Throw New Exception("Error on preparing transaction. ", lastException)
        End If

        Return New TransferEvent(Coin, txID) With {.RawTx = rawtx,
                                                        .GasLimit = ti.Gas.Value,
                                                        .GasPrice = If(ti.GasPrice?.Value, BigInteger.Zero),
                                                        .Nonce = ti.Nonce.Value,
                                                        .From = ti.From,
                                                        .To = ti.To,
                                                        .Amount = CDec(ti.Value.Value),
                                                        .SignStatus = eSignTransactionStatus.FullSigned}
    End Function


    Public Async Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent))

        'Dim account = New Account(privateKey)
        Dim startBlk As New BigInteger(startBlock)
        If startBlk < 2 Then
            startBlk = Await FindStartBlock(startDate).ConfigureAwait(False)
        End If

        Dim TransferEvents As New List(Of TransferEvent)
        Dim tasks = coins.Select(Function(x) GetNewTransactionsForCoinAsync(incomingAddress, x, startDate, startBlk))
        Dim results = Await Task.WhenAll(tasks).ConfigureAwait(False)
        results.ToList.ForEach(Sub(x) TransferEvents.AddRange(x))
        Return TransferEvents
    End Function

    Public Async Function GetAllTransactionsAsync(AddressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent))
        Dim TransferEvents As New List(Of TransferEvent)
        'Dim account = New Account(privateKey)
        Dim startBlk As New BigInteger(startBlock)
        If startBlk < 2 Then
            startBlk = Await FindStartBlock(startDate).ConfigureAwait(False)
            If endBlock < startBlk Then Return TransferEvents
        End If

        Dim endBlk = If(endBlock < startBlock OrElse endBlock = ULong.MaxValue, Await GetLastBlock().ConfigureAwait(False), endBlock)

        Dim tasks = coins.Select(Function(x) GetTransactionsForCoinAsync(AddressList, x, startBlk, endBlk, getIncoming, getOutgoing))
        Dim results = Await Task.WhenAll(tasks).ConfigureAwait(False)
        results.ToList.ForEach(Sub(x) TransferEvents.AddRange(x))
        Return TransferEvents
    End Function

    Private Async Function GetBBWalletInfo(address As String, coin As CryptoCoin) As Task(Of AddressInfoDto)
        Dim url = $"{LongTimeNodeURL}api/ETH/mainnet/address/{address}/info"
        If String.IsNullOrEmpty(coin.ContractAddress) Then
            url += "?type=eth"
        Else
            url += $"?type=erc20&contractAddress={coin.ContractAddress}"
        End If

        Dim data As String
        Dim timestamp = Stopwatch.GetTimestamp()
        Await NodeHeavyAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            Dim st = ExecutionTimeLogger.Start()
            data = Await Executor.ExecuteWithRetryAsync(Function() _hc.GetStringAsync(url), 3).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetBBWalletInfo", st).ConfigureAwait(False)
        Catch ex As Exception
            Throw New Exception("Error in GetBBWalletInfo elapsed: " & New TimeSpan(Stopwatch.GetTimestamp() - timestamp).TotalSeconds & $" /  Url: {url}", ex)
        Finally
            NodeHeavyAccessLimit.Release(1)
        End Try

        If LogTransactionsFromNode Then
            Dim txt = Now.ToString("yyyy-MM-dd HH-mm-ss.fff") + " " + url + vbCrLf + data + vbCrLf + vbCrLf
            Await NodeTransactionLogSync.WaitAsync()
            Try
                IO.File.AppendAllText("c:\log\NodeTransaction.log", txt)
            Catch
            Finally
                NodeTransactionLogSync.Release()
            End Try
        End If

        Dim trsData = JToken.Parse(data).ToObject(Of AddressInfoDto)()
        Return trsData
    End Function

    Private Async Function GetEtherscanWalletInfo(address As String, coin As CryptoCoin) As Task(Of AddressInfoDto)
        Dim client = New EtherscanClient(_etherscanBaseUrl, _etherscanApiSecret, _hc)
        Dim data As EtherscanTransactionDto
        Dim trxCountIn = 0, trxCountOut = 0
        Dim timestamp = Stopwatch.GetTimestamp()
        Try
            Dim st = ExecutionTimeLogger.Start()
            If String.IsNullOrEmpty(coin.ContractAddress) Then
                data = Await client.GetNormalTransactions(address, 1, 100)
            Else
                data = Await client.GetERC20Transactions(address, coin.ContractAddress, 1, 100)
            End If

            If data.result.Count >= 100 Then
                Dim firstTrxData As EtherscanTransactionDto
                If String.IsNullOrEmpty(coin.ContractAddress) Then
                    firstTrxData = Await client.GetNormalTransactions(address, 1, 1, True)
                Else
                    firstTrxData = Await client.GetERC20Transactions(address, coin.ContractAddress, 1, 1, True)
                End If

                If firstTrxData.result?.Count > 0 Then
                    data.result.Add(firstTrxData.result(0))
                End If
            End If

            Await ExecutionTimeLogger.Stop("Eth.GetEtherscanWalletInfo", st).ConfigureAwait(False)
        Catch ex As Exception
            Throw New Exception("Error in GetEtherscanWalletInfo elapsed: " & New TimeSpan(Stopwatch.GetTimestamp() - timestamp).TotalSeconds, ex)
        End Try

        Dim firstIn As TxDataDto = Nothing
        Dim firstOut As TxDataDto = Nothing
        Dim lastIn As TxDataDto = Nothing
        Dim lastOut As TxDataDto = Nothing

        Dim lastTsx As New List(Of TxDataDto)

        For i As Integer = 0 To data.result.Count - 1
            Dim txData = data.result(i)
            Dim curTx = TxResDtoToTxDataDto(txData)
            If IsIncome(address, txData.to) OrElse String.IsNullOrWhiteSpace(txData.to) Then ' first contract transaction has empty to address
                trxCountIn += 1
                If If(firstIn?.date, Date.MaxValue) > txData.timeStamp Then
                    firstIn = curTx
                End If
                If If(lastIn?.date, Date.MinValue) < txData.timeStamp Then
                    lastIn = curTx
                End If
                curTx.isIncoming = True
                lastTsx.Add(curTx)
            Else
                trxCountOut += 1
                If If(firstOut?.date, Date.MaxValue) > txData.timeStamp Then
                    firstOut = curTx
                End If
                If If(lastOut?.date, Date.MinValue) < txData.timeStamp Then
                    lastOut = curTx
                End If
                curTx.isIncoming = False
                lastTsx.Add(curTx)
            End If
        Next

        lastTsx = lastTsx.OrderByDescending(Function(x) x.date).Take(10).ToList()

        Return New AddressInfoDto() With {
                .balance = New Balance With {.balance = Await GetBalanceAsync(address, coin)},
                .firstTxIn = firstIn,
                .firstTxOut = firstOut,
                .lastTxIn = lastIn,
                .lastTxOut = lastOut,
                .transactionsCount = data.result.Count,
                .txsInCount = trxCountIn,
                .txsOutCount = trxCountOut,
                .LastTransactions = lastTsx,
                .coin = coin
            }
    End Function

    Private Function TxResDtoToTxDataDto(txResDto As TransactionResultDto) As TxDataDto
        Return New TxDataDto With {.[date] = txResDto.timeStamp, .txid = txResDto.hash, .blockHeight = ULong.Parse(txResDto.blockNumber), .amount = txResDto.value}
    End Function

    Public Function IsIncome(address As String, toAddress As String) As Boolean
        Return address.EnsureHexPrefix.ToLower = toAddress.EnsureHexPrefix.ToLower
    End Function

    Public Async Function GetWalletTransactionsAsync(walletAddress As String, coins As List(Of CryptoCoin)) As Task(Of WalletDetails)
        Dim address = Nethereum.Util.AddressUtil.Current.ConvertToChecksumAddress(walletAddress).EnsureHexPrefix

        Dim trsDatas As New List(Of AddressInfoDto)
        For Each coin In coins
            Dim trsData As AddressInfoDto = Nothing
            If coin.isBBNetwork Then
                trsData = Await GetBBWalletInfo(address, coin).ConfigureAwait(False)
            Else
                trsData = Await GetEtherscanWalletInfo(address, coin).ConfigureAwait(False)
            End If
            trsData.coin = coin
            trsDatas.Add(trsData)
        Next

        Return New WalletDetails(trsDatas, GetExplorerURL(walletAddress))
    End Function

    Protected Overridable Function GetExplorerURL(walletAddress As String) As String
        Return $"https://etherscan.io/address/{walletAddress}"
    End Function

    Private Function FindStartBlock(startDate As Date) As Task(Of BigInteger)
        Return FindStartBlock(startDate, BigInteger.Zero)
    End Function
    Public Async Function FindStartBlock(startDate As Date, StartBlock As BigInteger) As Task(Of BigInteger)
        Dim latest As BigInteger
        'Dim web3 As New Web3(Url, Nothing, AuthenticationHeader)
        Await Log("FindStartBlock").ConfigureAwait(False)

        Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            latest = New BigInteger(Await GetLastBlock.ConfigureAwait(False))
        Finally
            NodeAccessLimit.Release(1)
        End Try
        Dim lo As BigInteger = StartBlock
        Dim hi As BigInteger = latest - 1
        If blockDates.Count > 0 Then
            Await blockDatesLock.WaitAsync().ConfigureAwait(False)
            Try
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
            Finally
                blockDatesLock.Release()
            End Try
        End If
        While lo < hi
            Dim pos As BigInteger = lo + ((hi - lo) >> 1)
            Dim dt = Await GetBlockDateAsync(web3, pos).ConfigureAwait(False)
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

    Public Async Function GetDecimalsAsync(coin As CryptoCoin) As Task
        If coin.CoinCode.ToLower = "btc" Then Return
        'Dim web3 As New Web3(Url, Nothing, AuthenticationHeader)

        Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            If coin.IsNative Then
                coin.Decimals = _nativeCoin.Decimals
            Else
                Dim S As New StandardTokenService(web3, coin.ContractAddress)
                coin.Decimals = Await S.DecimalsQueryAsync.ConfigureAwait(False)
            End If
        Finally
            NodeAccessLimit.Release()
        End Try
    End Function

    Public Async Function GetNewTransactionsForCoinAsync(incomingAddress As String, coin As CryptoCoin, startDate As Date, startBlock As BigInteger) As Task(Of IEnumerable(Of TransferEvent))
        If coin.CoinCode.ToLower = "btc" Then Return New List(Of TransferEvent)

        'Dim web3 As New Web3(Url, Nothing, AuthenticationHeader)

        If coin.Decimals < 0 Then
            Await GetDecimalsAsync(coin).ConfigureAwait(False)
        End If

        Dim TransferEvents As New List(Of TransferEvent)

        Dim changes As List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO)) = Await GetIncomingTransactionsAsync(incomingAddress, startBlock, coin, web3, New BigInteger(0)).ConfigureAwait(False)
        If changes IsNot Nothing Then
            'Dim blocks As IEnumerable(Of BigInteger) = Await GetSuitableBlocksAsync(web3, changes.Select(Function(y) y.Log.BlockNumber.Value).Distinct.OrderBy(Function(z) z), startDate)
            'changes.Where(Function(z) blocks.Contains(z.Log.BlockNumber.Value)).ToList.ForEach(Sub(y) TransferEvents.Add(New TransferEvent(x, y)))
            changes.ForEach(Sub(y) TransferEvents.Add(New TransferEvent(coin, y)))
        End If
        Return TransferEvents
    End Function

    Friend Async Function GetTransactionReceiptAsync(coin As CryptoCoin, txID As String) As Task(Of TransactionReceipt)
        Await Log("GetTransactionReceiptAsync").ConfigureAwait(False)

        Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            'Dim web3 As New Web3(Url, Nothing, AuthenticationHeader)
            Dim st = ExecutionTimeLogger.Start()
            Dim retVal = Await web3.Eth.Transactions.GetTransactionReceipt.SendRequestAsync(txID).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetTransactionReceipt", st).ConfigureAwait(False)
            Return retVal
        Finally
            NodeAccessLimit.Release(1)
        End Try
    End Function

    Private blockDatesLock As New SemaphoreSlim(1, 1)

    Public Async Function GetBlockDateAsync(web3 As Web3, blockNumber As BigInteger) As Task(Of Date)
        Await Log("GetBlockDateAsync").ConfigureAwait(False)

        'If web3 Is Nothing Then
        '    web3 = New Web3(Url, Nothing, AuthenticationHeader)
        'End If
        web3 = If(web3, Me.web3)
        If blockNumber < 1 Then blockNumber = 1
        Dim dt As Date
        Await blockDatesLock.WaitAsync().ConfigureAwait(False)
        Try
            If blockDates.TryGetValue(blockNumber, dt) Then
                blockRemoveDates(blockNumber) = Now.AddDays(3)
            Else
                Dim st = ExecutionTimeLogger.Start()
                Dim blk = Await web3.Eth.Blocks.GetBlockWithTransactionsHashesByNumber.SendRequestAsync(New Nethereum.RPC.Eth.DTOs.BlockParameter(New Nethereum.Hex.HexTypes.HexBigInteger(blockNumber))).ConfigureAwait(False)
                Await ExecutionTimeLogger.Stop("Eth.GetBlockWithTransactionsHashesByNumber", st).ConfigureAwait(False)
                If blk Is Nothing OrElse blk.Timestamp Is Nothing Then
                    Throw New Exception("ETH GetBlockDate: block " & blockNumber.ToString & " doesn't found or timestamp is not set")
                End If
                dt = TimeZoneInfo.ConvertTime(ReferenceDate.AddSeconds(blk.Timestamp.Value), TimeZoneInfo.Utc, TimeZoneInfo.Local)
                blockDates(blockNumber) = dt
                blockRemoveDates(blockNumber) = Now.AddDays(3)
            End If
        Finally
            blockDatesLock.Release()
        End Try

        Return dt
    End Function

    'Friend Async Function GetLastBlockAsync() As Task(Of ULong)
    '    Await Log("GetLastBlockAsync" & vbTab & System.Environment.StackTrace.Replace(vbCr, " ").Replace(vbLf, " ")).ConfigureAwait(False)

    '    Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
    '    Try
    '        'Dim web3 As New Web3(Url, Nothing, AuthenticationHeader)
    '        Dim st = ExecutionTimeLogger.Start()
    '        Dim latest = Await web3.Eth.Blocks.GetBlockNumber.SendRequestAsync().ConfigureAwait(False)
    '        Await ExecutionTimeLogger.Stop("Eth.GetBlockNumber", st).ConfigureAwait(False)
    '        Dim retVal As Decimal = 0
    '        Decimal.TryParse(latest.Value.ToString(), retVal)
    '        Return retVal
    '    Finally
    '        NodeAccessLimit.Release(1)
    '    End Try
    'End Function

    Protected lastBlockValue As ULong
    Protected lastBlockDate As DateTime = DateTime.MinValue
    Protected lastBlockLock As New SemaphoreSlim(1, 1)

    Public Overridable Async Function GetNodeLastBlockAsync() As Task(Of ULong)
        Await lastBlockLock.WaitAsync.ConfigureAwait(False)
        Try
            If lastBlockDate.AddSeconds(5) > Now Then
                Return lastBlockValue
            End If

            Dim wc As New WebClient

            Await Log("GetParityLastBlockAsync" & vbTab & System.Environment.StackTrace.Replace(vbCr, " ").Replace(vbLf, " ")).ConfigureAwait(False)

            Dim data As String
            Dim timestamp = Stopwatch.GetTimestamp()
            Await NodeHeavyAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                Dim st = ExecutionTimeLogger.Start()
                data = Await Executor.ExecuteWithRetryAsync(Function() wc.DownloadStringTaskAsync(NodeURL & "api/ETH/mainnet/block/tip"), 5).ConfigureAwait(False)
                Await ExecutionTimeLogger.Stop("Eth.GetParityLastBlockAsync", st).ConfigureAwait(False)
            Catch ex As Exception
                Throw New Exception("Error in GetParityLastBlockAsync elapsed: " & New TimeSpan(Stopwatch.GetTimestamp() - timestamp).TotalSeconds & " /  payload: none", ex)
            Finally
                NodeHeavyAccessLimit.Release(1)
            End Try

            Dim jo As Newtonsoft.Json.Linq.JObject = Newtonsoft.Json.JsonConvert.DeserializeObject(data)
            Dim retVal = jo("height").ToObject(Of ULong)

            lastBlockValue = retVal
            lastBlockDate = Now

            Return retVal
        Finally
            lastBlockLock.Release()
        End Try

    End Function

    Friend Async Function FindTransactionAsync(blockAfter As BigInteger, fromAddress As String, destAddress As String, coin As CryptoCoin, amount As Decimal) As Task(Of TransferEvent)
        Dim trans = Await GetNewTransactionsForCoinAsync(destAddress, coin, Now.AddMinutes(-5), blockAfter).ConfigureAwait(False)
        For Each T In trans
            If T.From = fromAddress AndAlso T.To = destAddress AndAlso coin.CoinCode = T.Coin.CoinCode AndAlso amount = T.Amount Then Return T
        Next
        Return Nothing
    End Function

    Protected GetLastBlockDt As DateTime
    Protected GetLastBlockValue As ULong
    Protected StrictNodeAccessLimit As New SemaphoreSlim(1, 1)
    Friend Overridable Async Function GetLastBlock() As Task(Of ULong)
        Await StrictNodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            If GetLastBlockDt.AddSeconds(30) < Now Then
                GetLastBlockDt = Now
                GetLastBlockValue = Await GetNodeLastBlockAsync.ConfigureAwait(False)
            End If
        Finally
            StrictNodeAccessLimit.Release(1)
        End Try

        Return GetLastBlockValue
    End Function

    Public Async Function GetActiveWalletsAsync(incomingAddresses As List(Of String), startblock As BigInteger, endBlock As BigInteger) As Task(Of List(Of String))
        If startblock = 0 Then
            startblock = endBlock
        End If

        Dim wc As New WebClient
        Dim url As String = NodeURL & "api/ETH/mainnet/address/transactions?fromBlock=" & startblock.ToString & "&toBlock=" & endBlock.ToString

        Dim json As String = Newtonsoft.Json.JsonConvert.SerializeObject(New With {.addresses = incomingAddresses.Select(Function(x) Nethereum.Util.AddressUtil.Current.ConvertToChecksumAddress(x)).ToArray()})

        Dim data As String = Nothing
        Dim timestamp = Stopwatch.GetTimestamp()

        Await NodeHeavyAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            wc.Headers(HttpRequestHeader.ContentType) = "application/json"
            Dim st = ExecutionTimeLogger.Start()
            data = Await wc.UploadStringTaskAsync(url, "POST", json).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetActiveWalletsAsync", st).ConfigureAwait(False)
        Catch ex As Exception
            Throw New Exception("Error in GetActiveWalletsAsync elapsed: " & New TimeSpan(Stopwatch.GetTimestamp() - timestamp).TotalSeconds & $" / Url: {url}{vbTab}payload: {json}", ex)
        Finally
            NodeHeavyAccessLimit.Release(1)
        End Try

        Dim trList = JToken.Parse(data).ToObject(Of IEnumerable(Of TransactionX))()
        Dim output = trList.Select(Function(x)
                                       If x.AbiType IsNot Nothing AndAlso x.AbiType.Params IsNot Nothing AndAlso x.AbiType.Params.FirstOrDefault(Function(y) y.Name = "_to") IsNot Nothing Then
                                           Return x.AbiType.Params.First(Function(z) z.Name = "_to").Value.ToString()  'erc20
                                       Else
                                           Return x.ToAddress 'eth
                                       End If
                                   End Function)?.ToList

        output.AddRange(trList.Select(Function(x) x.FromAddress)?.ToList)
        Return output.Distinct.ToList
    End Function

    Protected Shared NodeTransactionLogSync As New SemaphoreSlim(1, 1)

    Private Function GetAbiObjectForContractFromInternal(t As TransactionX, contractAddress As String) As AbiFunc
        If Not String.IsNullOrEmpty(t.AbiType?.Name) Then
            Return t.AbiType
        End If

        If t.internal Is Nothing Then
            Return t.AbiType
        End If

        Dim res = t.internal.Where(Function(x) String.Compare(x.action?.to, contractAddress, True) = 0).FirstOrDefault()?.abiType
        Return If(res, t.AbiType)
    End Function

    Protected Function NormalizeAddress(address As String) As String
        If String.IsNullOrEmpty(address) Then Return address
        If address.Length <= 42 Then Return address
        Return "0x" & address.Substring(26)
    End Function

    Private Function GetAbiObjectForContractFromLogs(t As TransactionX, contractAddress As String, addressList As IEnumerable(Of String), ByRef fromAddress As String) As AbiFunc
        If t.Logs Is Nothing Then
            Return Nothing
        End If

        'check only logs where _to is in our address list
        Dim res = t.Logs.Where(Function(x) String.Compare(x.address, contractAddress, True) = 0 AndAlso x.topics(0) = "0xddf252ad1be2c89b69c2b068fc378daa952ba7f163c4a11628f55a4df523b3ef") _
            .Where(Function(x) addressList.Any(Function(a) String.Compare(a, NormalizeAddress(x.topics(2)), True) = 0)).LastOrDefault()
        If res Is Nothing Then Return Nothing

        Dim p = New List(Of AbiFuncParam)(2)
        p.Add(New AbiFuncParam With {.Name = "_to", .Type = "address", .Value = NormalizeAddress(res.topics(2))})
        p.Add(New AbiFuncParam With {.Name = "_value", .Type = "uint256", .Value = New HexBigInteger(res.data).Value.ToString()})
        fromAddress = NormalizeAddress(res.topics(1))
        Return New AbiFunc With {.Name = "transfer", .Type = "ERC20", .Params = p}
    End Function

    Public Async Function GetBlockTransactionsAsync(coins As List(Of CryptoCoin), startBlock As ULong, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent))
        Dim body = Newtonsoft.Json.JsonConvert.SerializeObject(coins.Where(Function(w) Not String.IsNullOrEmpty(w.ContractAddress)).Select(Function(x) x.ContractAddress))
        Dim url = NodeURL & $"api/ETH/mainnet/tx/all?fromBlock={startBlock.ToString}&toBlock={endBlock.ToString}"
        Dim data As String
        Using wc As New WebClient
            Dim timestamp = Stopwatch.GetTimestamp()
            wc.Headers.Add(HttpRequestHeader.ContentType, "application/json")
            Await NodeHeavyAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                Dim st = ExecutionTimeLogger.Start()
                data = Await Executor.ExecuteWithRetryAsync(Function() wc.UploadStringTaskAsync(url, body), 3).ConfigureAwait(False)
                Await ExecutionTimeLogger.Stop("Eth.GetBlockTransactionsAsync", st).ConfigureAwait(False)
            Catch ex As Exception
                Throw New Exception("Error in GetBlockTransactionsAsync elapsed: " & New TimeSpan(Stopwatch.GetTimestamp() - timestamp).TotalSeconds & $" /  Url: {url}{vbTab}payload: {body}", ex)
            Finally
                NodeHeavyAccessLimit.Release(1)
            End Try
        End Using
        Dim trList = JToken.Parse(data).ToObject(Of IEnumerable(Of TransactionFB))()
        If trList?.Count > 0 Then
            Await Me.Log("GetBlockTransactionsAsync").ConfigureAwait(False)
        End If

        Dim list As New List(Of TransferEvent)
        For Each T In trList
            If T.abiType?.Name = "approve" Then
                Continue For
            End If
            If T.receipt Is Nothing OrElse Not T.receipt.Status Then
                Continue For
            End If
            Dim coin As CryptoCoin
            If T.logs IsNot Nothing Then
                For Each L In T.logs
                    coin = coins.FirstOrDefault(Function(x) x.ContractAddress.ToLower = L.address.ToLower)
                    If coin IsNot Nothing Then
                        Dim ev As New TransferEvent With {
                            .Amount = coin.AmountToDecimal(L.data.HexToBigInteger(False)),
                            .BlockDate = TimeZoneInfo.ConvertTime(T.blockTime, TimeZoneInfo.Utc, TimeZoneInfo.Local),
                            .BlockNumber = T.blockHeight,
                            .BlockHash = T.blockHash,
                            .Coin = coin,
                            .From = NormalizeAddress(L.topics(1)),
                            .[To] = NormalizeAddress(L.topics(2)),
                            .TxID = T.txid,
                            .GasLimit = T.gasLimit,
                            .GasPrice = T.gasPrice,
                            .Nonce = T.nonce,
                            .LogIndex = L.logIndex
                            }
                        list.Add(ev)
                    End If
                Next
            End If
            coin = coins.FirstOrDefault(Function(x) x.IsNative)
            If coin IsNot Nothing Then
                If Not T.value.IsZero Then
                    Dim amount As Decimal
                    Try
                        amount = CDec(T.value)
                    Catch ex As OverflowException
                        amount = Decimal.MaxValue
                    End Try
                    Dim ev As New TransferEvent With {
                        .Amount = amount,
                        .BlockDate = TimeZoneInfo.ConvertTime(T.blockTime, TimeZoneInfo.Utc, TimeZoneInfo.Local),
                        .BlockNumber = T.blockHeight,
                        .BlockHash = T.blockHash,
                        .Coin = coin,
                        .From = T.from,
                        .[To] = T._to,
                        .TxID = T.txid,
                        .GasLimit = T.gasLimit,
                        .GasPrice = T.gasPrice,
                        .Nonce = T.nonce,
                        .LogIndex = 0
                        }
                    list.Add(ev)
                End If
                If T.calls?.Count > 0 Then
                    For Each C In T.calls
                        Dim amount As Decimal
                        Try
                            amount = CDec(C.value)
                        Catch ex As OverflowException
                            amount = Decimal.MaxValue
                        End Try
                        If Not C.value.IsZero Then
                            Dim ev As New TransferEvent With {
                                .Amount = amount,
                                .BlockDate = TimeZoneInfo.ConvertTime(T.blockTime, TimeZoneInfo.Utc, TimeZoneInfo.Local),
                                .BlockNumber = T.blockHeight,
                                .BlockHash = T.blockHash,
                                .Coin = coin,
                                .From = C.from,
                                .[To] = C._to,
                                .TxID = T.txid,
                                .GasLimit = C.gas,
                                .GasPrice = T.gasPrice,
                                .Nonce = T.nonce,
                                .LogIndex = 0 'TODO: check if we can add something here instead of 0
                                }
                            list.Add(ev)
                        End If
                    Next
                End If
            End If
        Next
        Return list
    End Function

    Private Async Function GetAllTransactionsAsync(AddressList As IEnumerable(Of String), startblock As BigInteger, coin As CryptoCoin, web3 As Web3, endBlock As BigInteger, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO)))
        If coin.CoinCode.ToLower = "btc" Then Return New List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO))
        Dim addresses = AddressList.Select(Function(x) Nethereum.Util.AddressUtil.Current.ConvertToChecksumAddress(x).EnsureHexPrefix)
        Dim body = Newtonsoft.Json.JsonConvert.SerializeObject(New With {addresses})
        Dim coinContractAddress = Nethereum.Util.AddressUtil.Current.ConvertToChecksumAddress(coin.ContractAddress)
        Dim wc As New WebClient
        Dim url As String
        Dim startDate = Await GetBlockDateAsync(web3, startblock).ConfigureAwait(False)
        If coin.isBBNetwork OrElse startDate.AddDays(13) > Now Then
            If String.IsNullOrEmpty(coin.ContractAddress) Then
                url = NodeURL & "api/ETH/mainnet/address/transactions?type=eth&fromBlock=" & startblock.ToString & "&toBlock=" & endBlock.ToString()
            Else
                url = NodeURL & "api/ETH/mainnet/address/transactions?type=erc20&normContractAddress=" & coinContractAddress & "&fromBlock=" & startblock.ToString() & "&toBlock=" & endBlock.ToString()
            End If
        Else
            If String.IsNullOrEmpty(coin.ContractAddress) Then
                url = LongTimeNodeURL & "api/ETH/mainnet/address/transactions?type=eth&fromBlock=" & startblock.ToString & "&toBlock=" & endBlock.ToString()
            Else
                url = LongTimeNodeURL & "api/ETH/mainnet/address/transactions?type=erc20&normContractAddress=" & coinContractAddress & "&fromBlock=" & startblock.ToString() & "&toBlock=" & endBlock.ToString()
            End If
        End If

        Dim data As String
        Dim timestamp = Stopwatch.GetTimestamp()
        wc.Headers.Add(HttpRequestHeader.ContentType, "application/json")
        Await NodeHeavyAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            Dim st = ExecutionTimeLogger.Start()
            data = Await Executor.ExecuteWithRetryAsync(Function() wc.UploadStringTaskAsync(url, body), 3).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetAllTransactionsAsync", st).ConfigureAwait(False)
        Catch ex As Exception
            Throw New Exception("Error in GetAllTransactionsAsync elapsed: " & New TimeSpan(Stopwatch.GetTimestamp() - timestamp).TotalSeconds & $" /  Url: {url}{vbTab}payload: {body}", ex)
        Finally
            NodeHeavyAccessLimit.Release(1)
        End Try

        If LogTransactionsFromNode Then
            Dim txt = Now.ToString("yyyy-MM-dd HH-mm-ss.fff") + " " + url + vbCrLf + body + vbCrLf + data + vbCrLf + vbCrLf
            Await NodeTransactionLogSync.WaitAsync()
            Try
                IO.File.AppendAllText("c:\log\NodeTransaction.log", txt)
            Catch
            Finally
                NodeTransactionLogSync.Release()
            End Try
        End If

        Dim trList = JToken.Parse(data).ToObject(Of IEnumerable(Of TransactionX))()

        Dim list As New List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO))
        For Each T In trList

            T.AbiType = GetAbiObjectForContractFromInternal(T, coinContractAddress)
            If T.AbiType?.Name = "approve" Then
                Continue For
            End If

            Dim toAddress = T.ToAddress
            If T.AbiType?.Type = "ERC20" Then
                toAddress = If(T.AbiType.Params.FirstOrDefault(Function(x) x.Name = "_to")?.Value, "")
            End If
            Dim isOutgoing = AddressList.Any(Function(x) x.ToLower() = T.FromAddress.ToLower())
            Dim isIncoming = AddressList.Any(Function(x) x.ToLower() = toAddress.ToLower())

            'T.AbiType?.Type - check for some unknown contract
            'if tx Not isOutgoing AndAlso Not isIncoming - this means that real receiver is in logs. for ex UniSwap router
            If String.IsNullOrEmpty(T.AbiType?.Type) OrElse (Not isOutgoing AndAlso Not isIncoming) Then
                Dim tmpFromAddress As String = Nothing
                Dim tmpAbi = GetAbiObjectForContractFromLogs(T, coinContractAddress, AddressList, tmpFromAddress)
                If tmpAbi IsNot Nothing Then
                    T.AbiType = tmpAbi
                    T.FromAddress = tmpFromAddress
                End If
            End If
            If T.AbiType?.Type = "ERC20" Then
                T.ToAddress = T.AbiType.Params.FirstOrDefault(Function(x) x.Name = "_to")?.Value
            End If

            If Not getIncoming AndAlso Not addresses.FirstOrDefault(Function(x) x.EnsureHexPrefix.ToLower = T.FromAddress.EnsureHexPrefix.ToLower) Is Nothing Then
                'we don't need incoming and if FROM address doesn't contains in our address list this means this transaction was incoming and need to be filtered out
                Continue For
            End If
            If Not getOutgoing AndAlso addresses.FirstOrDefault(Function(x) x.EnsureHexPrefix.ToLower = T.ToAddress.EnsureHexPrefix.ToLower) Is Nothing Then
                'we don't need outgoing and if TO address doesn't contains in our address list this means this transaction was outgoing and need to be filtered out
                Continue For
            End If

            Await Me.Log("GetAllTransactionsAsync").ConfigureAwait(False)
            Dim st = ExecutionTimeLogger.Start()
            Dim rec = Await web3.Eth.Transactions.GetTransactionReceipt().SendRequestAsync(T.TxID).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetTransactionReceipt", st).ConfigureAwait(False)
            If rec Is Nothing OrElse rec.Status Is Nothing Then
                Throw New NodeNotReadyException
            End If
            If rec.Status.Value.IsZero Then
                Continue For
            End If
            Dim ev As New TransferEventDTO
            Dim log As New FilterLog
            ev.From = T.FromAddress.ToLower
            Dim p = T.AbiType.Params.FirstOrDefault(Function(x) x.Name = "_to")
            If p IsNot Nothing Then
                ev.To = p.Value.ToLower
            Else
                'T.Data = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(T.Data))
                'Dim func = BitConverter.ToInt32(T.Data.HexToByteArray(), 0)

                If Not String.IsNullOrEmpty(T.AbiType.Name) AndAlso rec.Logs.Count > 0 Then
                    ev.To = rec.Logs(0)("topics").Last.ToString().HexToByteArray().Skip(12).Take(20).ToArray().ToHex(False).ToLower
                Else
                    ev.To = T.ToAddress.ToLower
                End If
            End If

            p = T.AbiType.Params.FirstOrDefault(Function(x) x.Name = "_value")
            If p IsNot Nothing Then
                ev.Value = BigInteger.Parse(p.Value)
            Else
                If Not String.IsNullOrEmpty(T.AbiType.Name) AndAlso rec.Logs.Count > 0 Then
                    ev.Value = rec.Logs(0)("data").ToString().HexToBigInteger(False)
                Else
                    ev.Value = T.Value
                End If
            End If


            log.Address = T.FromAddress.ToLower
            log.BlockHash = T.BlockHash
            log.BlockNumber = New HexBigInteger(T.BlockHeight)
            log.Data = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(T.Data))
            If rec.Logs.Count > 0 Then
                log.LogIndex = rec.Logs(0)("logIndex").ToString().HexToBigInteger(False).ToHexBigInteger
                log.Removed = Boolean.Parse(rec.Logs(0)("removed").ToString())
            Else
                log.LogIndex = New HexBigInteger(0)
                log.Removed = False
            End If

            log.TransactionHash = T.TxID
            log.TransactionIndex = New HexBigInteger(0)
            log.Type = ""
            Dim item As New EventLog(Of TransferEventDTO)(ev, log)
            list.Add(item)
        Next
        Return list
    End Function

    Private Async Function GetAllTransactionsAsync(incomingAddress As String, startblock As BigInteger, coin As CryptoCoin, web3 As Web3, endBlock As BigInteger) As Task(Of List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO)))
        If coin.CoinCode.ToLower = "btc" Then Return New List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO))
        Dim chkSumAddress = Nethereum.Util.AddressUtil.Current.ConvertToChecksumAddress(incomingAddress)
        Dim coinContractAddress = Nethereum.Util.AddressUtil.Current.ConvertToChecksumAddress(coin.ContractAddress)
        Dim wc As New WebClient
        Dim url As String
        If String.IsNullOrEmpty(coin.ContractAddress) Then
            url = NodeURL & "api/ETH/mainnet/address/" & chkSumAddress & "/transactions?type=eth&fromBlock=" & startblock.ToString & "&toBlock=" & endBlock.ToString()
        Else
            url = NodeURL & "api/ETH/mainnet/address/" & chkSumAddress & "/transactions?type=erc20&normContractAddress=" & coinContractAddress & "&fromBlock=" & startblock.ToString() & "&toBlock=" & endBlock.ToString()
        End If
        Dim data As String
        Await NodeHeavyAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            Dim st = ExecutionTimeLogger.Start()
            data = Await Executor.ExecuteWithRetryAsync(Function() wc.DownloadStringTaskAsync(url), 3).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetAllTransactionsAsync", st).ConfigureAwait(False)
        Finally
            NodeHeavyAccessLimit.Release(1)
        End Try

        If LogTransactionsFromNode Then
            Dim txt = Now.ToString("yyyy-MM-dd HH-mm-ss.fff") + " " + url + vbCrLf + data + vbCrLf + vbCrLf
            Await NodeTransactionLogSync.WaitAsync()
            Try
                IO.File.AppendAllText("c:\log\NodeTransaction.log", txt)
            Catch
            Finally
                NodeTransactionLogSync.Release()
            End Try
        End If

        Dim trList = JToken.Parse(data).ToObject(Of IEnumerable(Of TransactionX))()

        Dim list As New List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO))
        For Each T In trList

            Await Me.Log("GetAllTransactionsAsync").ConfigureAwait(False)
            Dim st = ExecutionTimeLogger.Start()
            Dim rec = Await web3.Eth.Transactions.GetTransactionReceipt().SendRequestAsync(T.TxID).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetTransactionReceipt", st).ConfigureAwait(False)
            If rec.Status.Value.IsZero Then
                Continue For
            End If

            Dim ev As New TransferEventDTO
            Dim log As New FilterLog
            ev.From = T.FromAddress.ToLower
            Dim p = T.AbiType.Params.FirstOrDefault(Function(x) x.Name = "_to")
            If p IsNot Nothing Then
                ev.To = p.Value.ToLower
            Else
                'T.Data = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(T.Data))
                'Dim func = BitConverter.ToInt32(T.Data.HexToByteArray(), 0)

                If rec.Logs.Count > 0 Then
                    ev.To = rec.Logs(0)("topics").Last.ToString().HexToByteArray().Skip(12).Take(20).ToArray().ToHex(False).ToLower
                Else
                    ev.To = T.ToAddress.ToLower
                End If
            End If

            p = T.AbiType.Params.FirstOrDefault(Function(x) x.Name = "_value")
            If p IsNot Nothing Then
                ev.Value = BigInteger.Parse(p.Value)
            Else
                If rec.Logs.Count > 0 Then
                    ev.Value = rec.Logs(0)("data").ToString().HexToBigInteger(False)
                Else
                    ev.Value = T.Value
                End If
            End If


            log.Address = T.FromAddress.ToLower
            log.BlockHash = T.BlockHash
            log.BlockNumber = New HexBigInteger(T.BlockHeight)
            log.Data = T.Data
            If rec.Logs.Count > 0 Then
                log.LogIndex = rec.Logs(0)("logIndex").ToString().HexToBigInteger(False).ToHexBigInteger
                log.Removed = Boolean.Parse(rec.Logs(0)("removed").ToString())
            Else
                log.LogIndex = New HexBigInteger(0)
                log.Removed = False
            End If

            log.TransactionHash = T.TxID
            log.TransactionIndex = New HexBigInteger(0)
            log.Type = ""
            Dim item As New EventLog(Of TransferEventDTO)(ev, log)
            list.Add(item)
        Next
        Return list
    End Function

    Private Async Function GetIncomingTransactionsAsync(incomingAddress As String, startblock As BigInteger, coin As CryptoCoin, web3 As Web3, blockCount As BigInteger) As Task(Of List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO)))
        If coin.CoinCode.ToLower = "btc" Then Return New List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO))
        Dim chkSumAddress = Nethereum.Util.AddressUtil.Current.ConvertToChecksumAddress(incomingAddress)
        Dim coinContractAddress = Nethereum.Util.AddressUtil.Current.ConvertToChecksumAddress(coin.ContractAddress)
        Dim wc As New WebClient
        Dim url As String
        If String.IsNullOrEmpty(coin.ContractAddress) Then
            url = NodeURL & "api/ETH/mainnet/address/" & chkSumAddress & "/transactions?type=eth&fromBlock=" & startblock.ToString
        Else
            url = NodeURL & "api/ETH/mainnet/address/" & chkSumAddress & "/transactions?type=erc20&normContractAddress=" & coinContractAddress & "&fromBlock=" & startblock.ToString()
        End If

        Dim data As String
        Await NodeHeavyAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            Dim st = ExecutionTimeLogger.Start()
            data = Await Executor.ExecuteWithRetryAsync(Function() wc.DownloadStringTaskAsync(url), 3).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetIncomingTransactionsAsync", st).ConfigureAwait(False)
        Finally
            NodeHeavyAccessLimit.Release(1)
        End Try

        If LogTransactionsFromNode Then
            Dim txt = Now.ToString("yyyy-MM-dd HH-mm-ss.fff") + " " + url + vbCrLf + data + vbCrLf + vbCrLf
            Await NodeTransactionLogSync.WaitAsync()
            Try
                IO.File.AppendAllText("c:\log\NodeTransaction.log", txt)
            Catch
            Finally
                NodeTransactionLogSync.Release()
            End Try
        End If


        Dim trList = JToken.Parse(data).ToObject(Of IEnumerable(Of TransactionX))()

        Dim list As New List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO))
        For Each T In trList
            If T.FromAddress = incomingAddress Then
                Continue For
            End If

            Await Me.Log("GetIncomingTransactionsAsync").ConfigureAwait(False)
            Dim st = ExecutionTimeLogger.Start()
            Dim rec = Await web3.Eth.Transactions.GetTransactionReceipt().SendRequestAsync(T.TxID).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetTransactionReceipt", st).ConfigureAwait(False)
            If rec Is Nothing OrElse rec.Status Is Nothing Then
                Throw New Exception("Transaction Receipt is missing. txID: " & T.TxID)
            End If
            If rec.Status.Value.IsZero Then
                Continue For
            End If

            Dim ev As New TransferEventDTO
            Dim log As New FilterLog
            ev.From = T.FromAddress.ToLower
            Dim p = T.AbiType.Params.FirstOrDefault(Function(x) x.Name = "_to")
            If p IsNot Nothing Then
                ev.To = p.Value.ToLower
            Else
                'T.Data = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(T.Data))
                'Dim func = BitConverter.ToInt32(T.Data.HexToByteArray(), 0)

                If rec.Logs.Count > 0 Then
                    ev.To = rec.Logs(0)("topics").Last.ToString().HexToByteArray().Skip(12).Take(20).ToArray().ToHex(False).ToLower
                Else
                    ev.To = T.ToAddress.ToLower
                End If
            End If

            p = T.AbiType.Params.FirstOrDefault(Function(x) x.Name = "_value")
            If p IsNot Nothing Then
                ev.Value = BigInteger.Parse(p.Value)
            Else
                If rec.Logs.Count > 0 Then
                    ev.Value = rec.Logs(0)("data").ToString().HexToBigInteger(False)
                Else
                    ev.Value = T.Value
                End If
            End If


            log.Address = T.FromAddress.ToLower
            log.BlockHash = T.BlockHash
            log.BlockNumber = New HexBigInteger(T.BlockHeight)
            log.Data = T.Data
            If rec.Logs.Count > 0 Then
                log.LogIndex = rec.Logs(0)("logIndex").ToString().HexToBigInteger(False).ToHexBigInteger
                log.Removed = Boolean.Parse(rec.Logs(0)("removed").ToString())
            Else
                log.LogIndex = New HexBigInteger(0)
                log.Removed = False
            End If

            log.TransactionHash = T.TxID
            log.TransactionIndex = New HexBigInteger(0)
            log.Type = ""
            Dim item As New EventLog(Of TransferEventDTO)(ev, log)
            list.Add(item)
        Next
        Return list


        Dim events As [Event](Of TransferEventDTO)

        Await Me.Log("GetIncomingTransactionsAsync").ConfigureAwait(False)

        Await NodeHeavyAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            Dim st = ExecutionTimeLogger.Start()
            events = web3.Eth.GetEvent(Of TransferEventDTO)(coin.ContractAddress)
            Await ExecutionTimeLogger.Stop("Eth.GetEvent", st).ConfigureAwait(False)
        Finally
            NodeHeavyAccessLimit.Release(1)
        End Try


        Dim fromBlock As New Nethereum.RPC.Eth.DTOs.BlockParameter(startblock)
        Dim toBlock As Nethereum.RPC.Eth.DTOs.BlockParameter = Nothing
        If blockCount > 0 Then
            toBlock = New Nethereum.RPC.Eth.DTOs.BlockParameter(startblock + blockCount - 1)
        Else
            toBlock = New Nethereum.RPC.Eth.DTOs.BlockParameter(Await GetLastBlock().ConfigureAwait(False))
            blockCount = toBlock.BlockNumber.Value - fromBlock.BlockNumber.Value + 1
        End If
        Dim restart = False
        If blockCount > 2000 Then
            restart = True
        Else
            Dim filter As NewFilterInput

            Await NodeHeavyAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                Dim st = ExecutionTimeLogger.Start()
                filter = events.CreateFilterInput(Of String, String)(Nothing, incomingAddress, fromBlock, toBlock)
                Await ExecutionTimeLogger.Stop("Eth.CreateFilterInput", st).ConfigureAwait(False)
            Finally
                NodeHeavyAccessLimit.Release(1)
            End Try
            Await Log(incomingAddress & " - " & fromBlock.BlockNumber.Value.ToString & " / " & toBlock?.BlockNumber.Value.ToString & " - " & blockCount.ToString).ConfigureAwait(False)
            Try
                Dim changes As List(Of EventLog(Of TransferEventDTO))

                Await NodeHeavyAccessLimit.WaitAsync().ConfigureAwait(False)
                Try
                    Dim st = ExecutionTimeLogger.Start()
                    changes = Await events.GetAllChangesAsync(filter).ConfigureAwait(False)
                    Await ExecutionTimeLogger.Stop("Eth.GetAllChangesAsync", st).ConfigureAwait(False)
                Finally
                    NodeHeavyAccessLimit.Release(1)
                End Try
                Return changes.Where(Function(x) x.Log.Removed = False).ToList
            Catch ex As Exception
                If ex.Message.IndexOf("more than 1000 results") > 0 Then
                    restart = True
                End If
            End Try
        End If
        If restart AndAlso blockCount <> 1 Then
            Dim res As New List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO))
            Dim latestBlock = toBlock?.BlockNumber.Value ' be Nothing only if blockCount=0 

            If blockCount = 0 Then
                Await Me.Log("GetIncomingTransactionsAsync").ConfigureAwait(False)

                Await NodeHeavyAccessLimit.WaitAsync().ConfigureAwait(False)
                Try
                    Dim st = ExecutionTimeLogger.Start()
                    latestBlock = (Await web3.Eth.Blocks.GetBlockNumber.SendRequestAsync().ConfigureAwait(False)).Value
                    Await ExecutionTimeLogger.Stop("Eth.GetBlockNumber", st).ConfigureAwait(False)
                Finally
                    NodeHeavyAccessLimit.Release(1)
                End Try
                blockCount = latestBlock - startblock + 1
                toBlock = New Nethereum.RPC.Eth.DTOs.BlockParameter(latestBlock)
            End If
            startblock = fromBlock.BlockNumber.Value
            While startblock < toBlock.BlockNumber.Value
                Dim changes = Await GetIncomingTransactionsAsync(incomingAddress, startblock, coin, web3, 2000).ConfigureAwait(False)
                If changes IsNot Nothing Then
                    res.AddRange(changes)
                End If
                startblock += 2000
            End While

            'blockCount /= 2
            'While blockCount > 0 AndAlso startblock < latestBlock
            '    If (startblock + blockCount) > latestBlock Then
            '        blockCount = latestBlock - startblock + 1
            '    End If
            '    Dim changes = Await GetIncomingTransactionsAsync(incomingAddress, startblock, coin, web3, blockCount).ConfigureAwait(False)
            '    If changes IsNot Nothing Then
            '        res.AddRange(changes)
            '        startblock += blockCount
            '    End If

            'End While
            Return res
        End If
        Return Nothing
    End Function

    Public Shared Function GetWalletAddress(pK As String) As String
        If pK.Length > 2000 Then
            Dim mpcKey = Models.ObjectMapper.RestoreFromString(Of MpcKeyDataDto)(pK)
            Return mpcKey.Address
        Else
            Dim acc As New Account(pK)
            Return acc.Address
        End If
    End Function

    Public Async Function PeriodicMaintenance() As Task
        Await blockDatesLock.WaitAsync().ConfigureAwait(False)
        Try
            Dim blocksToRemove = blockRemoveDates.Where(Function(x) x.Value < Now).Select(Function(y) y.Key).ToArray
            For Each block In blocksToRemove
                blockDates.Remove(block)
                blockRemoveDates.Remove(block)
            Next
        Finally
            blockDatesLock.Release()
        End Try
    End Function

    Friend Async Function GetTransactionHistoryAsync(AddressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, endDate As Date) As Task(Of List(Of TransferEvent))
        Dim startBlock = Await FindStartBlock(startDate).ConfigureAwait(False)
        Dim endBlock = Await FindStartBlock(endDate, startBlock).ConfigureAwait(False)

        Dim TransferEvents As New List(Of TransferEvent)
        Dim tasks = coins.Select(Function(x) GetTransactionsForCoinAsync(AddressList, x, startBlock, endBlock)).ToList
        Dim results = Await Task.WhenAll(tasks).ConfigureAwait(False)
        results.ToList.ForEach(Sub(x) TransferEvents.AddRange(x))
        Return TransferEvents
    End Function
    Public Async Function GetTransactionsForCoinAsync(AddressList As IEnumerable(Of String), coin As CryptoCoin, startBlock As BigInteger, endBlock As BigInteger, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of IEnumerable(Of TransferEvent))
        If coin.CoinCode.ToLower = "btc" Then Return New List(Of TransferEvent)

        'Dim web3 As New Web3(Url, Nothing, AuthenticationHeader)

        If coin.Decimals < 0 Then
            Await GetDecimalsAsync(coin).ConfigureAwait(False)
        End If

        Dim TransferEvents As New List(Of TransferEvent)

        Dim changes As New List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO))
        Dim list As List(Of EventLog(Of TransferEventDTO)) = Await GetAllTransactionsAsync(AddressList, startBlock, coin, web3, endBlock, getIncoming, getOutgoing).ConfigureAwait(False)
        If list IsNot Nothing Then
            changes.AddRange(list)
        End If
        If changes.Count > 0 Then
            changes.ForEach(Sub(y) TransferEvents.Add(New TransferEvent(coin, y, GetBlockDateAsync(web3, y.Log.BlockNumber).GetAwaiter().GetResult())))
        End If
        Return TransferEvents
    End Function


    Private Async Function GetTransactionsAsync(incomingAddress As String, startBlock As BigInteger, coin As CryptoCoin, web3 As Web3, blockCount As BigInteger) As Task(Of List(Of EventLog(Of TransferEventDTO)))
        If coin.CoinCode.ToLower = "btc" Then Return New List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO))
        Dim restart = False
        Dim events As [Event](Of TransferEventDTO)
        Await Log("GetTransactionsAsync").ConfigureAwait(False)

        Await NodeHeavyAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            Dim st = ExecutionTimeLogger.Start()
            events = web3.Eth.GetEvent(Of TransferEventDTO)(coin.ContractAddress)
            Await ExecutionTimeLogger.Stop("Eth.GetEvent", st).ConfigureAwait(False)
        Finally
            NodeHeavyAccessLimit.Release(1)
        End Try
        Dim fromBlock As New Nethereum.RPC.Eth.DTOs.BlockParameter(startBlock)
        Dim toBlock As Nethereum.RPC.Eth.DTOs.BlockParameter = Nothing
        If blockCount > 0 Then
            toBlock = New Nethereum.RPC.Eth.DTOs.BlockParameter(startBlock + blockCount - 1)
        Else
            toBlock = New Nethereum.RPC.Eth.DTOs.BlockParameter(Await GetLastBlock().ConfigureAwait(False))
            blockCount = toBlock.BlockNumber.Value - fromBlock.BlockNumber.Value + 1
        End If
        If blockCount > 2000 Then
            restart = True
        Else
            Dim filter As NewFilterInput
            Await NodeHeavyAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                Dim st = ExecutionTimeLogger.Start()
                filter = events.CreateFilterInput(Of String, String)(incomingAddress, Nothing, fromBlock, toBlock)
                Await ExecutionTimeLogger.Stop("Eth.CreateFilterInput", st).ConfigureAwait(False)
            Finally
                NodeHeavyAccessLimit.Release(1)
            End Try
            Await Log(incomingAddress & " - " & fromBlock.BlockNumber.Value.ToString & " / " & toBlock?.BlockNumber.Value.ToString & " - " & blockCount.ToString).ConfigureAwait(False)

            Try
                Dim changes As List(Of EventLog(Of TransferEventDTO))
                Await NodeHeavyAccessLimit.WaitAsync().ConfigureAwait(False)
                Try
                    Dim st = ExecutionTimeLogger.Start()
                    changes = Await events.GetAllChangesAsync(filter).ConfigureAwait(False)
                    Await ExecutionTimeLogger.Stop("Eth.GetAllChangesAsync", st).ConfigureAwait(False)
                Finally
                    NodeHeavyAccessLimit.Release(1)
                End Try
                Return changes.Where(Function(x) x.Log.Removed = False).ToList
            Catch ex As Exception
                If ex.Message.IndexOf("more than 1000 results") > 0 Then
                    restart = True
                End If
            End Try
        End If
        If restart AndAlso blockCount <> 1 Then
            Dim res As New List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO))
            Dim latestBlock = toBlock?.BlockNumber.Value ' be Nothing only if blockCount=0 

            If blockCount = 0 Then
                Await Log("GetTransactionsAsync").ConfigureAwait(False)

                Await NodeHeavyAccessLimit.WaitAsync().ConfigureAwait(False)
                Try
                    Dim st = ExecutionTimeLogger.Start()
                    latestBlock = (Await web3.Eth.Blocks.GetBlockNumber.SendRequestAsync().ConfigureAwait(False)).Value
                    Await ExecutionTimeLogger.Stop("Eth.GetBlockNumber", st).ConfigureAwait(False)
                Finally
                    NodeHeavyAccessLimit.Release(1)
                End Try
                blockCount = latestBlock - startBlock + 1
                toBlock = New Nethereum.RPC.Eth.DTOs.BlockParameter(latestBlock)
            End If
            blockCount /= 2
            While blockCount > 0 AndAlso startBlock < latestBlock
                If (startBlock + blockCount) > latestBlock Then
                    blockCount = latestBlock - startBlock + 1
                End If
                Dim changes = Await GetTransactionsAsync(incomingAddress, startBlock, coin, web3, blockCount).ConfigureAwait(False)
                If changes IsNot Nothing Then
                    res.AddRange(changes)
                    startBlock += blockCount
                End If
            End While
            Return res
        End If
        Return Nothing
    End Function
    Public Function CreateWallet() As NewWallet
        Dim key = Nethereum.Signer.EthECKey.GenerateKey()
        Dim wallet As New NewWallet
        wallet.privateKey = key.GetPrivateKey()
        wallet.address = key.GetPublicAddress()
        Return wallet
    End Function

    Class RecieptLog
        Public Property Data As Byte() = New Byte() {}
        Public Property Topics As List(Of Byte()) = New List(Of Byte())
    End Class
    Private Function GetDataFromLogs(tr As TransactionReceipt, address As String, funcAsTopic As String) As RecieptLog
        Dim res = New RecieptLog()
        If tr.Logs Is Nothing OrElse Not tr.Logs.Any Then Return res
        Dim jToken = tr.Logs.FirstOrDefault(Function(x) x("address")?.ToString.ToLower = address.ToLower AndAlso DirectCast(x("topics"), Newtonsoft.Json.Linq.JArray).FirstOrDefault?.ToString.ToLower = funcAsTopic.ToLower)
        If jToken Is Nothing Then Return res
        Dim jsObj = jToken.Children.FirstOrDefault(Function(y) DirectCast(y, Newtonsoft.Json.Linq.JProperty).Name = "data")
        If jsObj Is Nothing Then Return res
        res.Data = DirectCast(jsObj, Newtonsoft.Json.Linq.JProperty).Value.ToString.HexToByteArray
        res.Topics = jToken("topics").Select(Function(x) x.ToString.HexToByteArray).ToList
        Return res
    End Function

    Public Async Function GetTransactionDetailsAsync(txID As String, coin As CryptoCoin) As Task(Of BlockchainDetail)
        If coin.CoinCode.ToLower = "btc" Then Return Nothing
        If String.IsNullOrEmpty(txID) Then Throw New ArgumentException("Empty txID", "txID")
        'Dim web3 As New Web3(Url, Nothing, AuthenticationHeader)
        web3.Eth.Transactions.SetDefaultBlock(BlockParameter.CreatePending())
        'Dim T = Await web3.Eth.Transactions.GetTransactionReceipt.SendRequestAsync(txID).ConfigureAwait(False)
        Dim T As Transaction
        Await Log("GetTransactionDetailsAsync").ConfigureAwait(False)

        Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            Dim st = ExecutionTimeLogger.Start()
            T = Await web3.Eth.Transactions.GetTransactionByHash().SendRequestAsync(txID).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetTransactionByHash", st).ConfigureAwait(False)
        Finally
            NodeAccessLimit.Release(1)
        End Try

        If T IsNot Nothing Then
            Dim ret As New BlockchainDetail With {.Network = network}
            Dim tr As TransactionReceipt

            Await Log("GetTransactionDetailsAsync").ConfigureAwait(False)

            Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                Dim st = ExecutionTimeLogger.Start()
                tr = Await web3.Eth.Transactions.GetTransactionReceipt.SendRequestAsync(txID).ConfigureAwait(False)
                Await ExecutionTimeLogger.Stop("Eth.GetTransactionReceipt", st).ConfigureAwait(False)
            Finally
                NodeAccessLimit.Release(1)
            End Try
            ret.To = T.To
            If T.Input.Length > 4 Then
                Dim inputHexByteArray = T.Input.HexToByteArray()
                If T.To.ToLower = coin.ContractAddress.ToLower Then ' ERC20 token transfer
                    ret.To = inputHexByteArray.Skip(16).Take(20).ToArray.ToHex(True)
                    Dim valBytes = inputHexByteArray.Skip(36).Take(32).Reverse.ToArray
                    T.Value = New HexBigInteger(New BigInteger(valBytes))
                    ret.ContractAddress = coin.ContractAddress
                ElseIf BitConverter.ToInt32(inputHexByteArray, 0) = &H6C7ACD0D AndAlso T.Input.Length > 100 Then 'multisig token transfer
                    ret.ContractAddress = inputHexByteArray.Skip(80).Take(20).ToArray.ToHex(True).ToLower
                    T.From = T.To
                    ret.To = inputHexByteArray.Skip(16).Take(20).ToArray.ToHex(True)
                    Dim valBytes = inputHexByteArray.Skip(36).Take(32).Reverse.ToArray
                    T.Value = New HexBigInteger(New BigInteger(valBytes))
                ElseIf BitConverter.ToInt32(inputHexByteArray, 0) = &H15521239 AndAlso T.Input.Length > 100 Then 'multisig eth transfer
                    ret.ContractAddress = ""
                    T.From = T.To
                    ret.To = inputHexByteArray.Skip(16).Take(20).ToArray.ToHex(True)
                    Dim valBytes = inputHexByteArray.Skip(36).Take(32).Reverse.ToArray
                    T.Value = New HexBigInteger(New BigInteger(valBytes))
                ElseIf BitConverter.ToInt32(inputHexByteArray, 0) = &H190FC140 AndAlso T.Input.Length = 138 Then 'BB mint token
                    ret.ContractAddress = T.To
                    T.To = inputHexByteArray.Skip(16).Take(20).ToArray.ToHex(True)
                    Dim valBytes = inputHexByteArray.Skip(36).Take(32).Reverse.ToArray
                    T.Value = New HexBigInteger(New BigInteger(valBytes))
                ElseIf BitConverter.ToInt32(inputHexByteArray, 0) = &H9067CC79 AndAlso T.Input.Length = 138 Then 'BB burn coin
                    ret.ContractAddress = T.To
                    T.To = inputHexByteArray.Skip(16).Take(20).ToArray.ToHex(True)
                    Dim valBytes = inputHexByteArray.Skip(36).Take(32).Reverse.ToArray
                    T.Value = New HexBigInteger(New BigInteger(valBytes))
                ElseIf BitConverter.ToInt32(inputHexByteArray, 0) = &HD85096AC AndAlso T.Input.Length >= 138 Then ' uniswap v3 DeFi data, function: multicall. Big-endian hex: AC9650D8
                    ret.ContractAddress = T.To
                    For i As Integer = 4 To inputHexByteArray.Length - 5
                        If BitConverter.ToInt32(inputHexByteArray, i) = &H89F34B41 Then ' exactInputSingle. Big-endian hex: 414BF389
                            Dim recipient = inputHexByteArray.Skip(i + 112).Take(20).ToArray.ToHex(True)
                            If ret.To = T.To AndAlso recipient.ToArray.Any(Function(x) x <> "x"c AndAlso x <> "0"c) Then ' check for empty address
                                ret.To = recipient
                            End If
                            i += 260
                        ElseIf BitConverter.ToInt32(inputHexByteArray, i) = &H7C4B4049 Then ' unwrapWETH9. Big-endian hex: 49404b7c
                            Dim recipient = inputHexByteArray.Skip(i + 48).Take(20).ToArray.ToHex(True)
                            If ret.To = T.To AndAlso recipient.ToArray.Any(Function(x) x <> "x"c AndAlso x <> "0"c) Then ' check for empty address
                                ret.To = recipient
                            End If
                            i += 64
                        End If
                    Next i
                    If tr?.Logs IsNot Nothing Then
                        Try
                            Dim recLog = GetDataFromLogs(tr, "0xc02aaa39b223fe8d0a0e5c4f27ead9083c756cc2", "0x7fcf532c15f0a6db0bd6d0e038bea71d30d808c7d98cb3bf7268a95bf5081b65") ' withdrawal function
                            If recLog.Data.Length = 0 Then
                                recLog = GetDataFromLogs(tr, "0x7858e59e0c01ea06df3af3d20ac7b0003275d4bf", "0xc42079f94a6350d7e6235f29174924f928cc2ac818eb64fed8004e115fbcca67") ' swap function
                                If New BigInteger(recLog.Data.Reverse.ToArray) < 0 Then 'recLog.Data.Length >= 32 Then
                                    recLog.Data = recLog.Data.Take(32).ToArray
                                Else
                                    recLog.Data = recLog.Data.Skip(32).Take(32).ToArray
                                End If
                            End If
                            T.Value = New HexBigInteger(BigInteger.Abs(New BigInteger(recLog.Data.Reverse.ToArray)))
                        Catch ex As Exception

                        End Try
                    End If
                ElseIf BitConverter.ToInt32(inputHexByteArray, 0) = &H32961DD7 AndAlso T.Input.Length >= 138 Then ' TransparentUpgradeableProxy contract, function: payWithToken. Big-endian hex: d71d9632
                    ret.ContractAddress = T.To
                    ret.To = inputHexByteArray.Skip(80).Take(20).ToArray.ToHex(False).TrimStart("0"c)
                    Dim valBytes = inputHexByteArray.Skip(36).Take(32).Reverse.ToArray
                    T.Value = New HexBigInteger(New BigInteger(valBytes))
                ElseIf BitConverter.ToInt32(inputHexByteArray, 0) = &H17A74D57 AndAlso T.Input.Length >= 138 Then ' THORChain_Router contract, function: transferOut. Big-endian hex: 574da717
                    ret.ContractAddress = T.To
                    ret.To = inputHexByteArray.Skip(16).Take(20).ToArray.ToHex(True)
                    Dim valBytes = inputHexByteArray.Skip(68).Take(32).Reverse.ToArray
                    T.Value = New HexBigInteger(New BigInteger(valBytes))
                ElseIf BitConverter.ToInt32(inputHexByteArray, 0) = &HFF554253 AndAlso T.Input.Length >= 138 Then ' QuickAccManager contract, function: send. Big-endian hex: 534255ff
                    ret.ContractAddress = T.To
                    If tr?.Logs IsNot Nothing Then
                        Dim recLog = GetDataFromLogs(tr, "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48", "0xddf252ad1be2c89b69c2b068fc378daa952ba7f163c4a11628f55a4df523b3ef") ' transfer function
                        If recLog.Topics.Count = 3 Then
                            ret.To = "0x" & recLog.Topics(2).ToArray.ToHex(False).Substring(24)
                            If recLog.Data IsNot Nothing Then
                                T.Value = New HexBigInteger(New BigInteger(recLog.Data.Reverse.ToArray))
                            End If
                        End If
                    End If
                End If
            End If
            ret.coinCode = coin.CoinCode
            ret.txID = T.TransactionHash
            ret.gasLimit = T.Gas.Value
            If tr IsNot Nothing AndAlso tr.GasUsed IsNot Nothing Then
                ret.gasUsed = tr.GasUsed.Value
            Else
                ret.gasUsed = 0
            End If
            ret.gasPrice = T.GasPrice.Value
            ret.blockNum = If(T.BlockNumber IsNot Nothing, T.BlockNumber.Value, 0)
            ret.Nonce = T.Nonce.Value
            ret.amount = T.Value.Value
            ret.From = T.From
            ret.LogIndex = CInt(tr?.TransactionIndex.ToUlong())
            If ret.blockNum > 0 Then
                Dim blocks As HexBigInteger
                Await Log("GetTransactionDetailsAsync").ConfigureAwait(False)


                Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
                Try
                    Dim st = ExecutionTimeLogger.Start()
                    blocks = Await web3.Eth.Blocks.GetBlockNumber().SendRequestAsync().ConfigureAwait(False)
                    Await ExecutionTimeLogger.Stop("Eth.GetBlockNumber", st).ConfigureAwait(False)
                Finally
                    NodeAccessLimit.Release(1)
                End Try
                ret.Confirmations = blocks.Value - T.BlockNumber.Value
            Else
                ret.Confirmations = -1
            End If
            If ret.Confirmations < 0 Then
                ret.ConfirmStatus = 1
            ElseIf ret.Confirmations < GetReliableConfirmationCount() Then
                ret.ConfirmStatus = 4
            Else
                ret.ConfirmStatus = 2
            End If
            If tr?.Status.Value = 0 Then
                ret.ConfirmStatus = 3
            End If

            Return ret
        End If
        Return Nothing
    End Function

    Public Async Function AdjustGasPriceFixedAsync(TE As TransferEvent, privateKey As String, signerKey As String, coin As CryptoCoin, newGasPrice As Decimal) As Task(Of TransferEvent)

        Dim details = Await GetTransactionDetailsAsync(TE.TxID, coin).ConfigureAwait(False)
        If details IsNot Nothing AndAlso details?.blockNum <> 0 Then
            Return TE
        ElseIf details IsNot Nothing Then
            TE = New TransferEvent(coin, details.txID) With {.Amount = details.amount,
                                                    .From = details.From,
                                                    .GasLimit = details.gasLimit,
                                                    .GasPrice = details.gasPrice,
                                                    .Nonce = details.Nonce,
                                                    .[To] = details.To,
                                                    .TxID = details.txID,
                                                    .SignStatus = eSignTransactionStatus.FullSigned,
                                                    .IsColdStorage = TE.IsColdStorage}
        ElseIf String.IsNullOrEmpty(TE.From) Then
            Return TE

        End If

        If _RecommendedGasPrice.Keys.Contains("Adjust" + TE.TxID) Then
            _RecommendedGasPrice.Remove("Adjust" + TE.TxID)
        End If
        Dim newGasSpeed = "Adjust" + TE.TxID

        _RecommendedGasPrice(newGasSpeed) = newGasPrice


        If String.IsNullOrEmpty(signerKey) Then
            TE = Await PrepareSendAsync(TE.From, privateKey, TE.To, TE.Coin, TE.Amount, newGasSpeed, 3, New HexBigInteger(TE.Nonce)).ConfigureAwait(False)
        Else
            TE = Await SendMultisigAsync(TE.From, privateKey, signerKey, TE.To, TE.Coin, TE.Amount, newGasSpeed, 3, New HexBigInteger(TE.Nonce)).ConfigureAwait(False)
        End If

        If TE.SignStatus <> eSignTransactionStatus.FullSigned Then
            TE = Await SignTransaction(TE.Coin, privateKey, TE).ConfigureAwait(False)
        End If

        Return (Await SendTransaction(privateKey, TE).ConfigureAwait(False))
    End Function
    Public Async Function AdjustGasPriceAsync(TE As TransferEvent, privateKey As String, signerKey As String, coin As CryptoCoin, Optional maxGasSpeed As String = Nothing) As Task(Of TransferEvent)
        'Return New TransferEvent(coin, TE.TxID)



        Dim details = Await GetTransactionDetailsAsync(TE.TxID, coin).ConfigureAwait(False)
        If details IsNot Nothing AndAlso details?.blockNum <> 0 Then
            Return TE
        ElseIf details IsNot Nothing Then
            TE = New TransferEvent(coin, details.txID) With {.Amount = details.amount,
                                                    .From = details.From,
                                                    .GasLimit = details.gasLimit,
                                                    .GasPrice = details.gasPrice,
                                                    .Nonce = details.Nonce,
                                                    .[To] = details.To,
                                                    .TxID = details.txID,
                                                    .SignStatus = eSignTransactionStatus.FullSigned,
                                                    .IsColdStorage = TE.IsColdStorage}
        ElseIf String.IsNullOrEmpty(TE.From) Then
            Return TE

        End If


        Dim newGasSpeed As String = Nothing
        If _RecommendedGasPrice.Keys.Contains("Adjust" + TE.TxID) Then
            _RecommendedGasPrice.Remove("Adjust" + TE.TxID)
        End If
        Dim maxGasPrice = If(String.IsNullOrEmpty(maxGasSpeed), 0, RecommendedGasPrice(maxGasSpeed))
        If TE.GasPrice < maxGasPrice OrElse (maxGasPrice = 0 AndAlso TE.GasPrice < 550000000000) Then
            'newGasSpeed = "Adjust" + TE.TxID
            newGasSpeed = maxGasSpeed
            Dim newGasPrice As BigInteger = CDec(TE.GasPrice) * 1.1D
            Dim nextBlock = RecommendedGasPrice("average")
            If nextBlock > newGasPrice Then
                newGasPrice = nextBlock
            End If
            If maxGasPrice > 0 AndAlso newGasPrice > maxGasPrice AndAlso TE.GasPrice < maxGasPrice Then
                newGasPrice = maxGasPrice
            End If
            If newGasPrice > TE.GasPrice Then
                RecommendedGasPrice(newGasSpeed) = newGasPrice
            Else
                Return New TransferEvent(coin, TE.TxID)
            End If
        Else
            Return New TransferEvent(coin, TE.TxID)
        End If

        If String.IsNullOrEmpty(signerKey) Then
            TE = Await PrepareSendAsync(TE.From, privateKey, TE.To, TE.Coin, TE.Amount, newGasSpeed, 3, New HexBigInteger(TE.Nonce)).ConfigureAwait(False)
        Else
            TE = Await SendMultisigAsync(TE.From, privateKey, signerKey, TE.To, TE.Coin, TE.Amount, newGasSpeed, 3, New HexBigInteger(TE.Nonce)).ConfigureAwait(False)
        End If

        If TE.SignStatus <> eSignTransactionStatus.FullSigned Then
            TE = Await SignTransaction(TE.Coin, privateKey, TE).ConfigureAwait(False)
        End If

        Return (Await SendTransaction(privateKey, TE).ConfigureAwait(False))
    End Function

    Public Async Function LoadBlock(number As BigInteger) As Task(Of BlockWithTransactions)
        Await Log("LoadBlock").ConfigureAwait(False)
        Try
            'Dim web3 As New Web3(Url, Nothing, AuthenticationHeader)
            Dim st = ExecutionTimeLogger.Start()
            Return Await web3.Eth.Blocks.GetBlockWithTransactionsByNumber().SendRequestAsync(New BlockParameter(New HexBigInteger(number))).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetBlockNumber", st).ConfigureAwait(False)
        Catch ex As Exception
            Return Nothing
        End Try
    End Function

    Public Overridable Async Function GetGasPrices1559() As Task(Of FeeSuggestion1559)
        Await Log("GetGasPrices1559").ConfigureAwait(False)
        Dim ret As New FeeSuggestion1559
        Try
            Dim st = ExecutionTimeLogger.Start()
            Dim sugg1 = Await web3.FeeSuggestion.GetSimpleFeeSuggestionStrategy().SuggestFeeAsync(Nothing).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetSimpleFeeSuggestionStrategy", st).ConfigureAwait(False)
            ret.MaxFeePerGas = CDec(sugg1.BaseFee) * 1.125D * 1.125D
            '-------------------------------------------------------------------------------------------------
            ' safeLow - just 0 if last blocks used less than 80% of capacity
            ' safeLow - 0.1% of next block's BaseFee if last blocks used less than 95% of capacity
            ' safeLow - 1% of next block's BaseFee if at least one of last blocks used 95% or more of capacity
            '-------------------------------------------------------------------------------------------------
            ' average - take weighted mean from last block
            '-------------------------------------------------------------------------------------------------
            ' fast    - 50% point of range between next 2 blocks: (MaxFeePerGas-MaxFeePerGas/1.125)/2
            '-------------------------------------------------------------------------------------------------
            ' fastest - set same as MaxFeePerGas so at any BaseFee it will pay MaxFeePerGas
            '-------------------------------------------------------------------------------------------------

            ret.MaxPriorityFeePerGas.Add("safeLow", 0)
            ret.MaxPriorityFeePerGas.Add("fastest", sugg1.MaxPriorityFeePerGas * 2)
            Dim avg = sugg1.MaxPriorityFeePerGas / 2
            ret.MaxPriorityFeePerGas.Add("average", avg)
            ret.MaxPriorityFeePerGas.Add("fast", avg)
            Return ret
        Catch ex As Exception
            Throw New Exception("Error on getting fee1559 per gas", ex)
        End Try
    End Function

    Public Async Function GetGasPrices1559Pavel() As Task(Of FeeSuggestion1559)
        Await Log("GetGasPrices1559").ConfigureAwait(False)
        Dim ret As New FeeSuggestion1559
        Try
            Dim st = ExecutionTimeLogger.Start()
            Dim sugg1 = Await web3.FeeSuggestion.GetSimpleFeeSuggestionStrategy().SuggestFeeAsync(Nothing).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetSimpleFeeSuggestionStrategy", st).ConfigureAwait(False)
            st = ExecutionTimeLogger.Start()
            Dim hist = Await web3.Eth.FeeHistory.SendRequestAsync(New HexBigInteger(10), BlockParameter.CreateLatest()).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.FeeHistory", st).ConfigureAwait(False)
            ret.MaxFeePerGas = CDec(hist.BaseFeePerGas(hist.BaseFeePerGas.Length - 1).Value) * 1.125D * 1.125D
            '-------------------------------------------------------------------------------------------------
            ' safeLow - just 0 if last blocks used less than 80% of capacity
            ' safeLow - 0.1% of next block's BaseFee if last blocks used less than 95% of capacity
            ' safeLow - 1% of next block's BaseFee if at least one of last blocks used 95% or more of capacity
            '-------------------------------------------------------------------------------------------------
            ' average - take weighted mean from last block
            '-------------------------------------------------------------------------------------------------
            ' fast    - 50% point of range between next 2 blocks: (MaxFeePerGas-MaxFeePerGas/1.125)/2
            '-------------------------------------------------------------------------------------------------
            ' fastest - set same as MaxFeePerGas so at any BaseFee it will pay MaxFeePerGas
            '-------------------------------------------------------------------------------------------------

            If hist.GasUsedRatio.Max < 0.8D Then
                ret.MaxPriorityFeePerGas.Add("safeLow", 0)
            ElseIf hist.GasUsedRatio.Max < 0.95D Then
                ret.MaxPriorityFeePerGas.Add("safeLow", CDec(hist.BaseFeePerGas(hist.BaseFeePerGas.Length - 1).Value) * 0.001)
            Else
                ret.MaxPriorityFeePerGas.Add("safeLow", CDec(hist.BaseFeePerGas(hist.BaseFeePerGas.Length - 1).Value) * 0.01)
            End If
            ret.MaxPriorityFeePerGas.Add("fastest", ret.MaxFeePerGas)
            st = ExecutionTimeLogger.Start()
            Dim lb = Await web3.Eth.Blocks.GetBlockWithTransactionsByNumber().SendRequestAsync(BlockParameter.CreateLatest()).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetBlockWithTransactionsByNumber", st).ConfigureAwait(False)

            Dim t = New With {.Sum = 0D, .Avg = 0D, .Cnt = 0}
            Dim lst = {t}.Take(0).ToList
            Dim granularity As Decimal = 100000000D '0.1gwei in wei

            For Each v In lb.Transactions.Where(Function(x) x.Is1559).Select(Function(x) CDec(x.MaxPriorityFeePerGas.Value))
                Dim i As Integer
                For i = 0 To lst.Count - 1
                    If (lst(i).Avg - granularity) < v AndAlso (lst(i).Avg + granularity) > v Then
                        Exit For
                    End If
                Next
                If i < lst.Count Then
                    lst(i).Sum += v
                    lst(i).Cnt += 1
                    lst(i).Avg = lst(i).Sum / CDec(lst(i).Cnt)
                Else
                    Dim item = Activator.CreateInstance(t.GetType(), v, v, 1)
                    item.Sum = v
                    item.Avg = v
                    item.Cnt = 1
                    lst.Add(item)
                End If
            Next
            Dim cnt = lst.Sum(Function(x) x.Cnt)
            Dim avg As Decimal
            If cnt > 0 Then
                Dim cnt80 As Integer
                Dim sum As Decimal = 0
                lst = lst.OrderByDescending(Function(x) x.Cnt).ThenBy(Function(x) x.Avg).ToList
                For i = 0 To lst.Count - 1
                    cnt80 += lst(i).Cnt
                    sum += lst(i).Sum
                    If cnt80 >= cnt * 0.8D Then Exit For
                Next
                avg = sum / cnt80
            Else
                avg = 1000000000D '1gwei if not found any 1559 transaction
            End If
            ret.MaxPriorityFeePerGas.Add("average", New BigInteger(avg))
            avg = (CDec(ret.MaxFeePerGas) - CDec(ret.MaxFeePerGas) / 1.125D) / 2D
            ret.MaxPriorityFeePerGas.Add("fast", New BigInteger(avg))
            Return ret
        Catch ex As Exception
            Throw New Exception("Error on getting fee1559 per gas", ex)
        End Try
    End Function
    Public Overridable Async Function GetGasPrices() As Task(Of Dictionary(Of String, BigInteger))
        Await Log("GetGasPrices").ConfigureAwait(False)
        Dim ret As New Dictionary(Of String, BigInteger)
        Try
            'Dim web3 As New Web3(Url, Nothing, AuthenticationHeader)
            Dim st = ExecutionTimeLogger.Start()
            Dim lb = Await web3.Eth.Blocks.GetBlockNumber().SendRequestAsync().ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.GetBlockNumber", st).ConfigureAwait(False)
            st = ExecutionTimeLogger.Start()
            Dim hist = Await web3.Eth.FeeHistory.SendRequestAsync(New HexBigInteger(1), New BlockParameter(lb)).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop("Eth.FeeHistory", st).ConfigureAwait(False)
            ' safeLow - current block base fee - 10%
            ' average - next block base fee
            ' fast    - next block base fee +  2 Gwei
            ' fastest - next block base fee + 10 Gwei

            ret.Add("safeLow", Math.Max(CDec(Math.Round(CDec(hist.BaseFeePerGas(0).Value) / 100000000.0) * 90000000.0), 1D))
            ret.Add("average", Math.Max(CDec(hist.BaseFeePerGas(1).Value), 1D))
            ret.Add("fast", CDec(hist.BaseFeePerGas(1).Value + 2000000000))
            ret.Add("fastest", CDec(hist.BaseFeePerGas(1).Value + 10000000000))

        Catch ex As Exception
            Throw New Exception("Error on getting fee per gas", ex)
        End Try

        'gasTable.ToString()

        Return ret

    End Function

    Public Async Function GetGasPrice() As Task(Of BigInteger)
        Dim st = ExecutionTimeLogger.Start()
        Dim r = Await web3.Eth.GasPrice.SendRequestAsync().ConfigureAwait(False)
        Await ExecutionTimeLogger.Stop("Eth.GasPrice", st).ConfigureAwait(False)
        Return r.Value
    End Function

    Public Async Function EstimateGasAsync(privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, Optional fromAddress As String = Nothing) As Task(Of BigInteger)
        Await Log("EstimateGasAsync").ConfigureAwait(False)
        Try
            If String.IsNullOrEmpty(fromAddress) Then fromAddress = GetWalletAddress(privateKey)
            'Dim web3 As New Web3(Url, Nothing, AuthenticationHeader)
            If String.IsNullOrEmpty(toAddress) Then
                toAddress = "0xAB62cB8F53D16D7077EAf96Bb19dcc66784c9253" 'got random address from explorer just for calculation
            End If

            Dim ti As TransactionInput = Nothing
            If String.IsNullOrEmpty(coin.ContractAddress) Then
                ti = New TransactionInput With {
                    .From = fromAddress,
                    .[To] = toAddress,
                    .Value = New HexBigInteger(New BigInteger(1))
                    }
            Else
                Dim svc As New FunctionMessageEncodingService(Of TransferFunction)
                svc.SetContractAddress(coin.ContractAddress)
                Dim func = New TransferFunction With {
                        .[To] = toAddress,
                        .Value = coin.AmountToBigInteger(amount)
                    }
                ti = svc.CreateTransactionInput(func)
                ti.From = fromAddress
            End If

            If ti IsNot Nothing Then
                Dim st = ExecutionTimeLogger.Start()
                Dim retVal = Await web3.Eth.Transactions.EstimateGas.SendRequestAsync(ti).ConfigureAwait(False)
                Await ExecutionTimeLogger.Stop("Eth.EstimateGas", st).ConfigureAwait(False)
                Return retVal
            End If
        Catch ex As Exception
        End Try
        Return Nothing

    End Function

    Public Async Function Log(text As String) As Task
        Return

        Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
        Try
            IO.File.AppendAllText("c:\log\ETHrequest.txt", Now & vbTab & text & vbCrLf)
        Finally
            NodeAccessLimit.Release(1)
        End Try
    End Function

    Public Function LogTx(text As String) As Boolean
        'Return
        Dim st = ExecutionTimeLogger.Start()
        SyncLock FileAccessLoc
            IO.File.AppendAllText("c:\log\SendRequest.txt", Now & vbTab & text & vbCrLf)
        End SyncLock
        ExecutionTimeLogger.Stop("Eth.LogTx", st).ConfigureAwait(False).GetAwaiter().GetResult()
        Return True
    End Function

    Public Overridable Async Function SendMultisigAsync(fromAddress As String, privateKey As String, signerKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, Optional tryCount As Integer = 3, Optional Nonce As HexBigInteger = Nothing, Optional gasLimit As HexBigInteger = Nothing) As Task(Of TransferEvent)
        Return Nothing
    End Function

    Public Async Function testTransactions() As Task
        Try

            Dim addresses = {
                "0x1c68d60aDbC139d2E3e6BC7557885305F0dfBf57",
                "0xceF48edC4869e46C54A9198dF5436607e81811dA",
                "0xC24263dA0FaD49598a6E20060eC252A6960c65aC",
                "0xC24263dA0FaD49598a6E20060eC252A6960c65aC",
                "0x71b607C4ed833bde9E9639E451F4bC5F26AB66ca",
                "0x780aCfd6d8BF27B14A7504C8F7119331b47CEe57",
                "0x300A055E6a8e75893FE67de339fD4160e49696De"
                }.Select(Function(x) Nethereum.Util.AddressUtil.Current.ConvertToChecksumAddress(x))
            Dim body = Newtonsoft.Json.JsonConvert.SerializeObject(New With {addresses})
            Dim url = NodeURL & "api/ETH/mainnet/address/transactions?type=eth&fromBlock=1001&toBlock=2000"
            Dim wc As New WebClient
            wc.Headers.Add(HttpRequestHeader.ContentType, "application/json")
            Dim data = Await wc.UploadStringTaskAsync(url, body).ConfigureAwait(False)
            Dim trList = JToken.Parse(data).ToObject(Of IEnumerable(Of TransactionX))()
            trList.ToString()
        Catch ex As WebException
            Dim sr As New IO.StreamReader(ex.Response.GetResponseStream())
            Dim resp = sr.ReadToEnd()
            resp.ToString()
        Catch ex As Exception
            ex.ToString()
        End Try
    End Function

    Public Shared Async Function TestNew() As Task
        Dim reader = New System.Configuration.AppSettingsReader
        Dim web3 As New Web3(reader.GetValue("EthUrl", GetType(String)),
                             Nothing,
                             New Http.Headers.AuthenticationHeaderValue("Basic",
                                                                        Convert.ToBase64String(Text.Encoding.UTF8.GetBytes(reader.GetValue("EthUsername", GetType(String)) + ":" + reader.GetValue("EthPassword", GetType(String))))))
        Dim sugg1 = Await web3.FeeSuggestion.GetSimpleFeeSuggestionStrategy().SuggestFeeAsync(Nothing).ConfigureAwait(False)
        Dim sugg2 = Await web3.FeeSuggestion.GetMedianPriorityFeeHistorySuggestionStrategy().SuggestFeeAsync(Nothing).ConfigureAwait(False)
        Dim sugg3 = Await web3.FeeSuggestion.GetTimePreferenceFeeSuggestionStrategy().SuggestFeeAsync(Nothing).ConfigureAwait(False)
        Dim sugg4 = Await web3.FeeSuggestion.GetTimePreferenceFeeSuggestionStrategy().SuggestFeesAsync().ConfigureAwait(False)
        Dim sugg5 = Await web3.TransactionManager.Fee1559SuggestionStrategy.SuggestFeeAsync().ConfigureAwait(False)
        Dim sugg6 = Await DirectCast(Crypto.ResolveChainAccessor(New CryptoCoin() With {.Network = CryptoCoin.NetworkEth}), EthAccessor).GetEth.GetGasPrices1559().ConfigureAwait(False)
        sugg1.ToString()
        Dim lb = Await web3.Eth.Blocks.GetBlockNumber().SendRequestAsync().ConfigureAwait(False)
        Dim hist = Await web3.Eth.FeeHistory.SendRequestAsync(New HexBigInteger(1), New BlockParameter(lb)).ConfigureAwait(False)
        hist.ToString()
        Dim blk = Await web3.Eth.Blocks.GetBlockWithTransactionsHashesByNumber().SendRequestAsync(New BlockParameter(lb)).ConfigureAwait(False)
        blk.ToString()
        'Dim resp = Await web3.Client.SendRequestAsync(Of Object)("txpool_content", Nothing).ConfigureAwait(False)
        'resp.ToString()
        Dim resp = Await web3.Client.SendRequestAsync(Of JToken)("eth_getTransactionByHash", Nothing, "0x6b519f5bb39df71185367ef082450a3ad934fce8c2547ebeb84ffa566f9e9081").ConfigureAwait(False)
        resp.ToString()
        Dim t = resp.ToObject(Of Transaction)()
        Dim resp2 = Await web3.Client.SendRequestAsync(Of Transaction)("eth_getTransactionByHash", Nothing, "0x6b519f5bb39df71185367ef082450a3ad934fce8c2547ebeb84ffa566f9e9081").ConfigureAwait(False)
        resp2.ToString()
    End Function

    Public Shared Async Function Research() As Task
        Dim reader = New System.Configuration.AppSettingsReader
        Dim web3 As New Web3(reader.GetValue("EthUrl", GetType(String)),
                             Nothing,
                             New Http.Headers.AuthenticationHeaderValue("Basic",
                                                                        Convert.ToBase64String(Text.Encoding.UTF8.GetBytes(reader.GetValue("EthUsername", GetType(String)) + ":" + reader.GetValue("EthPassword", GetType(String))))))
        Dim lbn = Await web3.Eth.Blocks.GetBlockNumber.SendRequestAsync().ConfigureAwait(False)
        Dim poi = New List(Of BigInteger)
        For i = 0 To 1000
            Dim hist = Await web3.Eth.FeeHistory.SendRequestAsync(New HexBigInteger(1000), New BlockParameter(lbn)).ConfigureAwait(False)
            lbn = New HexBigInteger(lbn.Value - 1000)
            Dim last As Integer = -10
            For j = 2 To hist.GasUsedRatio.Length - 1
                If hist.GasUsedRatio(j - 2) >= 0.98D AndAlso
                   hist.GasUsedRatio(j - 1) >= 0.98D AndAlso
                   hist.GasUsedRatio(j) >= 0.98D Then
                    If j > last + 1 Then
                        poi.Add(hist.OldestBlock.Value + j - 2)
                    End If
                    last = j
                End If
            Next
        Next
        poi = poi.OrderBy(Function(x) x).ToList
        poi.ToString()
        'Dim lb = Await web3.Eth.Blocks.GetBlockWithTransactionsByNumber().SendRequestAsync(BlockParameter.CreateLatest()).ConfigureAwait(False)
        'Dim fees = lb.Transactions.Where(Function(x) x.Is1559).Select(Function(x) New With {.txid = x.TransactionHash, .BaseFee = CDec(lb.BaseFeePerGas.Value) / 1000000000D, .PriorityFee = CDec(x.MaxPriorityFeePerGas.Value) / 1000000000D, .GasPrice = CDec(x.GasPrice.Value) / 1000000000D}).ToList
        'fees.ToString()
    End Function

    Public Function GetAdjustInterval() As TimeSpan
        Return TimeSpan.FromMinutes(2)
    End Function

    Public Function GetReliableConfirmationCount() As Integer
        Return 6
    End Function

    Friend Async Function EstimateFeeAsync(privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, speed As String) As Task(Of BigInteger)
        Dim gas = Await EstimateGasAsync(privateKey, toAddress, coin, amount).ConfigureAwait(False)
        Dim price = RecommendedGasPrices(If(String.IsNullOrEmpty(speed), defaultGasSpeed, speed))
        Return New BigInteger(CDec(gas) * price)
    End Function

    Public Async Function IsContractAddressAsync(address As String) As Task(Of Boolean)
        Try
            Dim code As String = Await web3.Eth.GetCode.SendRequestAsync(address).ConfigureAwait(False)

            Return Not String.IsNullOrEmpty(code) AndAlso code <> "0x"
        Catch ex As Exception
            Console.WriteLine($"Error when determining if the address is the contract: {ex}")
            Return False
        End Try
    End Function

    Protected Async Function GetTokenTransferLogsBatchAsync(blockNumbers As List(Of BigInteger)) As Task(Of IDictionary(Of BigInteger, FilterLog()))
        Dim startBlock = blockNumbers.Min()
        Dim endBlock = blockNumbers.Max()
        Dim logs = Await web3.Eth.Filters.GetLogs.SendRequestAsync(New NewFilterInput With {
                                                                     .FromBlock = New BlockParameter(startBlock.ToHexBigInteger()),
                                                                     .ToBlock = New BlockParameter(endBlock.ToHexBigInteger()),
                                                                     .Topics = New String() {"0xddf252ad1be2c89b69c2b068fc378daa952ba7f163c4a11628f55a4df523b3ef"}}).ConfigureAwait(False)

        Dim grouperdLogs = logs.GroupBy(Function(x) x.BlockNumber.Value).ToDictionary(Function(x) x.Key, Function(x) x.ToArray())
        Dim result As New Dictionary(Of BigInteger, FilterLog())
        For Each blockNum In blockNumbers
            If grouperdLogs.ContainsKey(blockNum) Then
                result.Add(blockNum, grouperdLogs(blockNum))
            Else
                result.Add(blockNum, New FilterLog() {})
            End If
        Next
        Return result
    End Function

    Protected Async Function GetBlocksWithTransactionsBatchAsync(blockNumbers As List(Of BigInteger)) As Task(Of IDictionary(Of BigInteger, BlockWithTransactions))
        Dim client = web3.Client

        Dim batch = New RpcRequestResponseBatch()

        Try
            For i As Integer = 0 To blockNumbers.Count - 1
                Dim blockParam = New BlockParameter(blockNumbers(i).ToHexBigInteger())

                Dim rpcRequest = web3.Eth.Blocks.GetBlockWithTransactionsByNumber.BuildRequest(blockParam, blockNumbers(i))
                Dim batchItem As New RpcRequestResponseBatchItem(Of EthGetBlockWithTransactionsByNumber, BlockWithTransactions)(TryCast(web3.Eth.Blocks.GetBlockWithTransactionsByNumber, EthGetBlockWithTransactionsByNumber), rpcRequest)
                batch.BatchItems.Add(batchItem)
            Next

            Await client.SendBatchRequestAsync(batch).ConfigureAwait(False)
        Catch ex As Nethereum.JsonRpc.Client.RpcResponseBatchException
            Dim messages = ex.RpcErrors.Where(Function(x) Not x.Message.Contains("response too large")).Select(Function(x) x.Message).ToList()
            If messages.Count = 0 Then ' that means that all failed requests are too large
                DecreaseBatchSize(ex.RpcErrors.Length)
            Else
                Throw New Exception($"{ex.Message} Messages:{String.Join("; ", messages)}", ex)
            End If
        End Try
        Return batch.BatchItems.ToDictionary(Function(x) CType(x.RpcRequestMessage.Id, BigInteger), Function(x) TryCast(x, RpcRequestResponseBatchItem(Of EthGetBlockWithTransactionsByNumber, BlockWithTransactions)).Response)
    End Function

    Protected _batchSize As Integer = 100
    Protected ReadOnly _minBatchSize As Integer = 1
    Protected ReadOnly _maxBatchSize As Integer = 100
    Protected _lastDecreaseTime As Date = Date.MinValue
    Protected _lastIncreaseTime As Date = Date.MinValue
    Protected _batchSizeSemaphore As New SemaphoreSlim(1, 1)
    Public ReadOnly Property BatchSize As Integer
        Get
            Using _batchSizeSemaphore.UseWait()
                If _batchSize < _maxBatchSize AndAlso _lastIncreaseTime.AddMinutes(10) < Date.Now AndAlso _lastDecreaseTime.AddMinutes(10) < Date.Now Then
                    _batchSize += 1
                    _lastIncreaseTime = Date.Now
                End If
                Return _batchSize
            End Using
        End Get
    End Property

    Protected Sub DecreaseBatchSize(decreaseValue As Integer)
        If _batchSize > _minBatchSize AndAlso _batchSizeSemaphore.Wait(1) Then
            Try
                If _batchSize > _minBatchSize AndAlso _lastDecreaseTime.AddSeconds(5) < Date.Now Then
                    _batchSize = Math.Max(_minBatchSize, _batchSize - decreaseValue)
                    _lastDecreaseTime = Date.Now
                End If
            Finally
                _batchSizeSemaphore.Release()
            End Try
        End If
    End Sub

    Private Async Function GenerateBlockNumberRange(blockNum As BigInteger) As Task(Of List(Of BigInteger))
        Dim blockNumbers As New List(Of BigInteger)

        Dim toNlockNum = CULng(blockNum + BatchSize - 1)
        If toNlockNum > lastBlockValue Then
            toNlockNum = Math.Min(toNlockNum, Await GetNodeLastBlockAsync())
        End If
        For i As BigInteger = blockNum To toNlockNum
            blockNumbers.Add(i)
        Next

        Return blockNumbers
    End Function

    Private Function GenerateCacheKey(blockNum As BigInteger, prefix As String) As String
        Return $"{prefix}-{blockNum}"
    End Function

    Private ReadOnly _coinProcessingLock As New SemaphoreSlim(1, 1)
    Private ReadOnly _transferProcessingLock As New SemaphoreSlim(1, 1)
    Protected Async Function GetOrFetchCachedBlockDataAsync(Of T)(blockNum As BigInteger, fetchFunc As Func(Of List(Of BigInteger), Task(Of IDictionary(Of BigInteger, T))), processingLock As SemaphoreSlim, cacheKeyPrefix As String) As Task(Of T)
        Dim res As T = Nothing
        Dim blockKey = GenerateCacheKey(blockNum, cacheKeyPrefix)
        Dim cachedValue As Object = Nothing
        If _cache.TryGetValue(blockKey, cachedValue) Then
            Dim blockTask = TryCast(cachedValue, Task(Of T))
            res = Await blockTask.ConfigureAwait(False)
            If res IsNot Nothing Then
                Return res
            Else
                _cache.Remove(blockKey)
            End If
        End If

        Dim resultTask As Task(Of T) = Nothing
        Dim blocksRange = Await GenerateBlockNumberRange(blockNum)
        If blocksRange.Count = 0 Then ' that means blockNum > lastBlock
            Return Nothing
        End If
        Using Await processingLock.UseWaitAsync().ConfigureAwait(False)
            For i As Integer = blocksRange.Count - 1 To 0 Step -1
                If _cache.TryGetValue(GenerateCacheKey(blocksRange(i), cacheKeyPrefix), cachedValue) Then
                    Dim cachedTask = TryCast(cachedValue, Task(Of T))
                    If (blocksRange(i) = blockNum) Then
                        resultTask = cachedTask
                        Exit For
                    End If
                    If Not cachedTask.IsCompleted OrElse cachedTask.Result IsNot Nothing Then
                        blocksRange.RemoveAt(i)
                    End If
                End If
            Next

            If resultTask Is Nothing Then
                Dim batchTask = fetchFunc(blocksRange)

                For Each block In blocksRange
                    Dim task = _cache.GetOrCreate(GenerateCacheKey(block, cacheKeyPrefix),
                        Function()
                            Return batchTask.ContinueWith(
                            Function(tsk)
                                If tsk.IsFaulted Then
                                    If block = blockNum Then
                                        Dim exDispatchInfo = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(tsk.Exception.GetBaseException())
                                        exDispatchInfo.Throw()
                                    Else
                                        Return Nothing
                                    End If
                                End If
                                If Not tsk.Result.ContainsKey(block) Then
                                    Return Nothing
                                End If
                                Return tsk.Result(block)
                            End Function,
                                                    TaskContinuationOptions.ExecuteSynchronously)
                        End Function,
                        _blockCachePeriod, True)
                    If block = blockNum Then resultTask = task
                Next
            End If
        End Using

        res = Await resultTask.ConfigureAwait(False)
        If res Is Nothing Then
            _cache.Remove(blockKey)
        End If
        Return res
    End Function
    Protected Function GetBlockWithTransactions(blockNum As BigInteger) As Task(Of BlockWithTransactions)
        Return GetOrFetchCachedBlockDataAsync(blockNum, Function(x) GetBlocksWithTransactionsBatchAsync(x), _coinProcessingLock, $"{Me.GetType().Name}CoinBlock")
    End Function

    Private Function GetBlockWithLogs(blockNum As BigInteger) As Task(Of FilterLog())
        Return GetOrFetchCachedBlockDataAsync(blockNum, Function(x) GetTokenTransferLogsBatchAsync(x), _transferProcessingLock, $"{Me.GetType().Name}TransferBlock")
    End Function

    Friend Overridable Async Function GetBlockInfo(blockNum As BigInteger, blockHash As String) As Task(Of BlockInfo)
        Dim b As BlockWithTransactionHashes
        If Not String.IsNullOrEmpty(blockHash) Then
            b = Await web3.Eth.Blocks.GetBlockWithTransactionsHashesByHash.SendRequestAsync(blockHash).ConfigureAwait(False)
        Else
            b = Await web3.Eth.Blocks.GetBlockWithTransactionsHashesByNumber.SendRequestAsync(New BlockParameter(blockNum.ToHexBigInteger())).ConfigureAwait(False)
        End If
        If b Is Nothing Then Return Nothing
        Dim ret = New BlockInfo With {
                .BlockDate = TimeZoneInfo.ConvertTime(#1/1/1970#.AddSeconds(b.Timestamp.Value), TimeZoneInfo.Utc, TimeZoneInfo.Local),
                .BlockHash = b.BlockHash,
                .ParentBlockHashes = {b.ParentHash}.ToList,
                .BlockNum = b.Number.Value
                }
        Return ret
    End Function

    Public Async Function GetBlockTransactionsFromNodeAsync(coins As List(Of CryptoCoin), startBlock As ULong, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent))
        If startBlock <> endBlock Then Throw New ArgumentException($"StartBlock != EndBlock")

        Dim res = New List(Of TransferEvent)()
        Dim r1 = Await GetBlockWithTransactions(startBlock).ConfigureAwait(False)
        If r1 Is Nothing Then Throw New NodeNotReadyException()

        Dim nativeCoin = coins.FirstOrDefault(Function(x) x.IsNative)

        If nativeCoin IsNot Nothing Then
            For Each T In r1.Transactions
                If T.Value.Value.IsZero Then Continue For

                Dim amount As Decimal
                Try
                    amount = CDec(T.Value.Value)
                Catch ex As OverflowException
                    amount = Decimal.MaxValue
                End Try

                Dim ev As New TransferEvent With {
                    .Amount = amount,
                    .BlockDate = Utils.TimeHelper.ConvertFromUnixSeconds(CLng(r1.Timestamp.Value)).ToLocalTime(),
                    .BlockNumber = r1.Number,
                    .BlockHash = T.BlockHash,
                    .Coin = nativeCoin,
                    .From = T.From,
                    .[To] = T.To,
                    .TxID = T.TransactionHash,
                    .GasLimit = T.Gas,
                    .GasPrice = T.GasPrice,
                    .Nonce = T.Nonce,
                    .LogIndex = 0
                    }
                res.Add(ev)
            Next
        End If

        Dim logs = Await GetBlockWithLogs(startBlock).ConfigureAwait(False)
        For Each L In logs
            Dim coin = coins.FirstOrDefault(Function(x) String.Compare(x.ContractAddress, L.Address, True) = 0)
            If coin Is Nothing Then Continue For

            Dim tx = r1.Transactions.FirstOrDefault(Function(x) x.TransactionHash = L.TransactionHash)
            If tx Is Nothing Then Continue For 'this should not happen

            Dim ev As New TransferEvent With {
                        .Amount = coin.AmountToDecimal(L.Data.HexToBigInteger(False)),
                        .BlockDate = Utils.TimeHelper.ConvertFromUnixSeconds(CLng(r1.Timestamp.Value)).ToLocalTime(),
                        .BlockNumber = r1.Number,
                        .BlockHash = r1.BlockHash,
                        .Coin = coin,
                        .From = NormalizeAddress($"{L.Topics(1)}"),
                        .[To] = NormalizeAddress($"{L.Topics(2)}"),
                        .TxID = L.TransactionHash,
                        .GasLimit = tx.Gas,
                        .GasPrice = tx.GasPrice,
                        .Nonce = tx.Nonce,
                        .LogIndex = CInt(L.LogIndex.Value)
                        }
            res.Add(ev)
        Next

        Return res
    End Function
End Class

