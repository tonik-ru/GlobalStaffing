Option Strict On
Imports System.Numerics
Imports System.Text.Json.Nodes
Imports System.Threading
Imports GlobalStaffingCrypto.BlockchainAccess.Model
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffingCrypto.Core.Cache
Imports GlobalStaffingCrypto.Services
Imports PactSharp
Imports PactSharp.Services
Imports PactSharp.Types

Namespace BlockchainAccess.Kadena
    Public Class KadenaAccessor
        Implements IBlockchainAccess, IAddressVariants, IIsContractAddress, IGetWalletTransactions, IGetBlockInfo

        Protected Shared ReadOnly _nativeCoin As New CryptoCoin() With {.CoinCode = "KDA", .Decimals = 12, .Network = "KDA"}

        Protected Shared _cache As ICache
        Protected Shared _nodeAccessLimit As SemaphoreSlim = New SemaphoreSlim(5, 5)
        Protected Shared _client As PactClient
        Protected Shared _syncObj As SemaphoreSlim = New SemaphoreSlim(1, 1)

        Protected Shared _timeConstraint As RateLimiter.TimeLimiter = RateLimiter.TimeLimiter.GetFromMaxCountByInterval(10, TimeSpan.FromSeconds(10))
        Protected Shared _timeConstraintBalance As RateLimiter.TimeLimiter = RateLimiter.TimeLimiter.GetFromMaxCountByInterval(5, TimeSpan.FromSeconds(5))

        Protected _chain As String
        Protected _apiUsername As String
        Protected _apiPassword As String
        Protected _apiUrl As String

        Protected _recommendedFeeRate As New Dictionary(Of String, Decimal)
        Protected ReadOnly _blockCachePeriod As TimeSpan = TimeSpan.FromSeconds(15)
        Private Shared _ncs As NullCacheService
        Private Shared _cqs As ChainwebQueryService

        Sub New(chain As String)
            _chain = chain
            Init()
        End Sub

        Shared Sub New()
            _cache = ServiceFactory.GetMemoryCache()
            _ncs = New NullCacheService()
            _client = New PactClient()
            _cqs = New ChainwebQueryService(_client, _ncs)
        End Sub

        Public Async Function InitClient(isTestNet As Boolean) As Task
            Dim sm = New PactClientSettings(If(isTestNet, Network.Testnet, Network.Mainnet), Nothing, Nothing)
            Await _client.UpdateSettings(sm).ConfigureAwait(False)
        End Function

        Protected Overridable Sub Init()
            Dim tmpFeeRate = GetDefaultFeeRates()

            For Each k In tmpFeeRate.Keys.ToList()
                _recommendedFeeRate($"{k}{_nativeCoin.Network}") = tmpFeeRate(k)
            Next
        End Sub

        Public Function GetChainVariants() As List(Of String)
            Return _client.RecognizedChains
        End Function

        Protected Overridable Function GetDefaultFeeRates() As Dictionary(Of String, Decimal)
            Dim tmpFeeRate = New Dictionary(Of String, Decimal)()
            tmpFeeRate("safeLow") = 0.000001D
            tmpFeeRate("average") = 0.000002D
            tmpFeeRate("fast") = 0.000003D
            tmpFeeRate("fastest") = 0.000003D

            For Each k In tmpFeeRate.Keys.ToList()
                tmpFeeRate(k) = tmpFeeRate(k) * CDec(Math.Pow(10, _nativeCoin.Decimals))
            Next
            Return tmpFeeRate
        End Function

        'this method is used to get BlockNumber only and validate that transaction is in blockchain
        Public Async Function GetTransactionByHash(coin As CryptoCoin, txID As String) As Task(Of TransferEvent) Implements IBlockchainAccess.GetTransactionByHash
            Try
                Dim ac = ParseAddressChain(txID)
                Dim tx = Await _client.PollRequestAsync(ac.Chain, ac.Address).ConfigureAwait(False)
                If tx Is Nothing Then Return Nothing
                Return New TransferEvent(coin, txID) With
                {
                    .Amount = 0D,
                    .BlockNumber = tx.Metadata.BlockHeight,
                    .From = "",
                    .[To] = "",
                    .BlockDate = Utils.TimeHelper.ConvertFromMicroseconds(tx.Metadata.BlockTime).ToLocalTime()
                }
            Catch ex As Exception
                Return Nothing
            End Try
        End Function

        Public Function GetBlockTimestamp(blockNumber As BigInteger) As Task(Of Date) Implements IBlockchainAccess.GetBlockTimestamp
            Throw New NotImplementedException()
        End Function

        Public Function GetLastBlockAsync() As Task(Of BigInteger) Implements IBlockchainAccess.GetLastBlockAsync
            Return GetLastBlockImp(_chain)
        End Function

        Private Async Function GetLastBlockImp(chain As String) As Task(Of BigInteger)
            Dim curCut = Await _cache.GetOrCreateAsync("KDA_LAST_BLOCKS", Function() _client.GetCutHeights(), _blockCachePeriod).ConfigureAwait(False)
            Return curCut(chain)
        End Function

        Public Async Function SendTransaction(privateKey As String, TE As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SendTransaction
            Dim cmdModel = Text.Json.JsonSerializer.Deserialize(Of PactCommand)(TE.RawTx, PactClient.PactJsonOptions)
            cmdModel.SetCommand(cmdModel.CommandEncoded)
            Try
                Dim res = Await _client.SendTransactionAsync(cmdModel).ConfigureAwait(False)
            Catch ex As Exception
                If ex.Message.Contains("Transaction already exists on chain") Then
                    Return TE
                End If
                Throw
            End Try
            Return TE
        End Function

        Public Async Function PrepareSendAsync(fromAddress As String, privateKey As String, signerKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, possibleTxID As String, Optional Nonce As BigInteger? = Nothing, Optional gasLimit As BigInteger? = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent) Implements IBlockchainAccess.PrepareSendAsync
            'if we send 1 KDA, in strCmd we need 1 (not 1*10^12)
            'also 1 is not a valid value, should be 1.0
            Dim normAmount = amount / CDec(Math.Pow(10, _nativeCoin.Decimals))
            Dim strFormat = "0.0" + Strings.StrDup(_nativeCoin.Decimals - 1, "#C")
            Dim strAmount = normAmount.ToString(strFormat)

            Dim acFrom = ParseAddressChain(fromAddress)
            Dim acTo = ParseAddressChain(toAddress)

            Dim isCrossChain = If(acFrom.Chain, "") <> If(acTo.Chain, "") AndAlso acTo.Chain IsNot Nothing
            Dim strCmd = $"(coin.transfer-create ""{acFrom.Address}"" ""{acTo.Address}"" (read-keyset ""ks"") {strAmount})"
            If isCrossChain Then
                strCmd = $"(coin.transfer-crosschain ""{acFrom.Address}"" ""{acTo.Address}"" (read-keyset ""ks"") ""{acTo.Chain}"" {strAmount})"
            End If

            Dim receiverPubKey = acTo.Address
            If receiverPubKey.StartsWith("k:", StringComparison.OrdinalIgnoreCase) Then
                receiverPubKey = receiverPubKey.Substring(2)
            End If

            Dim senderPubKey = acFrom.Address
            If senderPubKey.StartsWith("k:", StringComparison.OrdinalIgnoreCase) Then
                senderPubKey = senderPubKey.Substring(2)
            End If

            Dim selectedGasPrice = CDec(GetGasPriceByKey(gasSpeed))
            Dim cmd1 = _client.GenerateExecCommand(acFrom.Chain, strCmd)
            cmd1.Metadata.Sender = acFrom.Address
            'cmd1.Metadata.ChainId = ac.Chain
            cmd1.Metadata.GasPrice = selectedGasPrice / CDec(Math.Pow(10, _nativeCoin.Decimals))
            cmd1.Metadata.GasLimit = 1000

            Dim ks = New PactKeyset()
            ks.Keys.Add(receiverPubKey)
            Dim v1 = JsonValue.Create(ks)
            Dim n2str = v1.ToJsonString(PactClient.PactJsonOptions)
            Dim ksn = JsonNode.Parse(n2str)

            cmd1.Payload.Exec.DataAsObject.Add("ks", ksn)


            Dim ps = New PactSigner(senderPubKey)
            cmd1.Signers.Add(ps)
            ps.Capabilities.Add(New PactCapability("coin.GAS"))
            If isCrossChain Then
                ps.Capabilities.Add(New PactCapability("coin.TRANSFER_XCHAIN") With {.Arguments = New List(Of Object) From {acFrom.Address, acTo.Address, normAmount, acTo.Chain}})
            Else
                ps.Capabilities.Add(New PactCapability("coin.TRANSFER") With {.Arguments = New List(Of Object) From {acFrom.Address, acTo.Address, normAmount}})
            End If

            cmd1.Nonce = $"{Utils.TimeHelper.ConvertToUnixTime(DateTime.UtcNow)}"

            Dim cmdModel = _client.BuildCommand(cmd1)
            Dim kp = New PactKeypair(privateKey)
            cmdModel.Signatures = New PactSignature() {New PactSignature(kp.Sign(cmdModel).ToHexString())}
            cmdModel.UpdateHash()

            Dim r1 = Await _client.ExecuteLocalAsync(cmdModel).ConfigureAwait(False)
            Return New TransferEvent(_nativeCoin, $"{cmdModel.Hash}:{acFrom.Chain}") With {.RawTx = cmdModel.JsonEncodedForLocal, .Amount = amount, .From = fromAddress, .[To] = toAddress, .SignStatus = eSignTransactionStatus.FullSigned}
        End Function

        Public Async Function GetBalanceAsync(incomingAddress As String, coin As CryptoCoin, Optional blockNumber As ULong = 0) As Task(Of BigInteger) Implements IBlockchainAccess.GetBalanceAsync
            Await _timeConstraintBalance.Perform(Function() Task.FromResult(0)).ConfigureAwait(False)
            Return Await GetBalanceAsyncImp(incomingAddress, coin, blockNumber).ConfigureAwait(False)
        End Function

        Private Async Function GetBalanceAsyncImp(incomingAddress As String, coin As CryptoCoin, Optional blockNumber As ULong = 0) As Task(Of BigInteger)
            Dim ac = ParseAddressChain(incomingAddress)

            Dim res = Await Executor.ExecuteWithRetryAsync(Function() _cqs.GetAccountDetailsAsync(ac.Chain, "coin", New AccountIdentifier(ac.Address), True), 5).ConfigureAwait(False)
            Return New BigInteger(If(res.Balance, 0) * CDec(Math.Pow(10, _nativeCoin.Decimals)))
        End Function

        Public Async Function GetTransactionStatusAsync(TE As TransferEvent, pk As String, coin As CryptoCoin, Optional ConfirmationsNeeded As Integer = -1) As Task(Of Crypto.TransactionStatusResult) Implements IBlockchainAccess.GetTransactionStatusAsync
            Await _timeConstraint.Perform(Function() Task.FromResult(0)).ConfigureAwait(False)
            Return Await GetTransactionStatusAsyncImp(TE, pk, coin, ConfirmationsNeeded).ConfigureAwait(False)
        End Function

        Protected Async Function GetTransactionStatusAsyncImp(TE As TransferEvent, pk As String, coin As CryptoCoin, Optional ConfirmationsNeeded As Integer = -1) As Task(Of Crypto.TransactionStatusResult)
            If ConfirmationsNeeded < 0 Then ConfirmationsNeeded = GetReliableConfirmationCount()
            If String.IsNullOrEmpty(TE.TxID) Then Return New Crypto.TransactionStatusResult(TransactionStatus.Unknown, 0, ConfirmationsNeeded, "tx hash is null")

            Dim ac = ParseAddressChain(TE.TxID)

            Dim t = Await _client.PollRequestAsync(ac.Chain, ac.Address).ConfigureAwait(False)
            If t?.Result Is Nothing Then Return New Crypto.TransactionStatusResult(TransactionStatus.Processing, ConfirmationsNeeded)
            If t.Metadata.BlockHeight <= 0 Then Return New Crypto.TransactionStatusResult(TransactionStatus.Processing, ConfirmationsNeeded)
            If t.Result.Status = "failure" AndAlso t.Result.Error?.Message.StartsWith("resumePact: pact completed: ") Then Return New Crypto.TransactionStatusResult(TransactionStatus.Completed, ConfirmationsNeeded)
            If t.Result.Status <> "success" Then Return New Crypto.TransactionStatusResult(TransactionStatus.Cancelled, ConfirmationsNeeded)
            Dim txBlockID = t.Metadata.BlockHeight

            Dim curBlock = Await GetLastBlockAsync().ConfigureAwait(False)
            Dim conf = CInt(curBlock - txBlockID)
            If conf >= ConfirmationsNeeded Then Return New Crypto.TransactionStatusResult(TransactionStatus.Completed, conf, ConfirmationsNeeded)
            Return New Crypto.TransactionStatusResult(TransactionStatus.Processing, conf, ConfirmationsNeeded)
        End Function

        Private Function GetGasPriceByKey(feeRate As String) As BigInteger
            Dim feeRateKey = feeRate
            Dim rate As Decimal = 0
            If String.IsNullOrEmpty(feeRateKey) Then
                feeRateKey = "average"
            End If
            If feeRateKey.ToLower.StartsWith("special") = False AndAlso feeRateKey.ToLower.EndsWith(_nativeCoin.Network) = False Then
                feeRateKey &= _nativeCoin.Network
            End If
            If Not _recommendedFeeRate.ContainsKey(feeRateKey) Then
                feeRateKey = $"average{_nativeCoin.Network}"
            End If
            _recommendedFeeRate.TryGetValue(feeRateKey, rate)
            Return New BigInteger(rate)
        End Function

        Public Function GetEstimateTransactionFeeAsync(privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, speed As String) As Task(Of BigInteger) Implements IBlockchainAccess.GetEstimateTransactionFeeAsync
            Dim feeRate = CDec(GetGasPriceByKey(speed))
            'Dim feeRate = CDec((Await GetFeeRates().ConfigureAwait(False))(GetDefaultSpeed()))
            Dim gasMult = GetGasMultiplier(coin.CoinCode)
            Dim gasNeeded = gasMult * feeRate
            Return Task.FromResult(New BigInteger(gasNeeded))
        End Function

        Public Function CreateWallets(coin As CryptoCoin, name As String) As Task(Of List(Of NewWallet)) Implements IBlockchainAccess.CreateWallets
            Dim key = PactKeypair.CreateKeypair()
            Dim wallet = GetWallet(key)
            Return Task.FromResult(New List(Of NewWallet) From {wallet})
        End Function

        Public Async Function GetTransactionDetailsAsync(txID As String, coin As CryptoCoin) As Task(Of BlockchainDetail) Implements IBlockchainAccess.GetTransactionDetailsAsync
            Await _timeConstraint.Perform(Function() Task.FromResult(0)).ConfigureAwait(False)
            Return Await GetTransactionDetailsAsyncImp(txID, coin).ConfigureAwait(False)
        End Function

        Protected Async Function GetTransactionDetailsAsyncImp(txID As String, coin As CryptoCoin) As Task(Of BlockchainDetail)
            Dim ac = ParseAddressChain(txID)

            Dim t = Await _client.PollRequestAsync(ac.Chain, ac.Address).ConfigureAwait(False)

            If t?.Result Is Nothing Then Return Nothing
            Dim res = New BlockchainDetail()

            Dim curBlock = Await GetLastBlockImp(ac.Chain).ConfigureAwait(False)
            Dim txBlock = Await _client.GetBlockHeaderAsync(ac.Chain, t.Metadata.BlockHash).ConfigureAwait(False)
            Dim command As PactCommand = Nothing
            'sometimes FetchTransactionAsync returns null for subsequent requests
            For i = 1 To 3
                command = Await Executor.ExecuteWithRetryAsync(Function() _cqs.FetchTransactionAsync(ac.Chain, ac.Address), 3).ConfigureAwait(False)
                If command IsNot Nothing Then Exit For
            Next

            If command Is Nothing Then
                Return Nothing
            End If

            Dim events = t.Events.Where(Function(x) x.Name = "TRANSFER" OrElse x.Name = "TRANSFER_XCHAIN").ToList()
            Dim toEvent = events.OrderByDescending(Function(x) CDec(x.Parameters(2))).First()
            If command.Command.Payload.Exec.DataAsObject?("ks") IsNot Nothing Then
                Dim receiverPubKey = command.Command.Payload.Exec.DataAsObject("ks")("keys")(0).ToString()
                toEvent = events.Where(Function(x) (CStr(x.Parameters(1)).IndexOf(receiverPubKey, StringComparison.CurrentCultureIgnoreCase) <> -1)).FirstOrDefault()
            End If

            If toEvent IsNot Nothing Then
                res.To = CStr(toEvent.Parameters(1))
                res.amount = New BigInteger(CDec(toEvent.Parameters(2)) * CDec(Math.Pow(10, coin.Decimals)))
            End If

            res.From = command.Command.Metadata.Sender

            'res.amount = New BigInteger().Select(Function(x) CDec(x.Parameters(2)) * CDec(Math.Pow(10, _nativeCoin.Decimals))).Sum())
            res.gasUsed = New BigInteger(t.Gas.Value) * New BigInteger(command.Command.Metadata.GasPrice * CDec(Math.Pow(10, coin.Decimals)))
            res.gasPrice = New BigInteger(command.Command.Metadata.GasPrice * CDec(Math.Pow(10, coin.Decimals)))
            res.blockNum = t.Metadata.BlockHeight
            res.txID = $"{t.RequestKey}:{command.Command.Metadata.ChainId}"
            res.Network = coin.Network
            res.coinCode = coin.Network

            If res.blockNum > 0 AndAlso curBlock >= res.blockNum Then
                res.Confirmations = CULng(curBlock) - res.blockNum
            End If

            If t.Result Is Nothing OrElse t.Metadata.BlockHeight <= 0 Then
                res.ConfirmStatus = ConfirmationStatus.NotConfirmed
            ElseIf t.Result.Status <> "success" Then
                res.ConfirmStatus = ConfirmationStatus.Failed
            ElseIf res.Confirmations >= GetReliableConfirmationCount() Then
                res.ConfirmStatus = ConfirmationStatus.Confirmed
            Else
                res.ConfirmStatus = ConfirmationStatus.NotConfirmed
            End If

            If String.IsNullOrEmpty(res.From) Then
                Throw New ApplicationException("Tx not found in block payload")
            End If

            Return res
        End Function


        Public Function GetAdjustInterval() As TimeSpan Implements IBlockchainAccess.GetAdjustInterval
            Return TimeSpan.FromMinutes(10)
        End Function

        Public Function AdjustGasPriceAsync(TE As TransferEvent, privateKey As String, signerKey As String, coin As CryptoCoin, Optional maxGasSpeed As String = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent) Implements IBlockchainAccess.AdjustGasPriceAsync
            Throw New NotImplementedException()
        End Function

        Public Function PopulateCoinDecimalsAsync(coin As CryptoCoin) As Task Implements IBlockchainAccess.PopulateCoinDecimalsAsync
            coin.Decimals = _nativeCoin.Decimals
            Return Task.FromResult(True)
        End Function

        Private Function GetWallet(key As PactKeypair) As NewWallet
            Dim wallet As New NewWallet
            wallet.privateKey = key.PrivateKey.ToHexString()
            wallet.address = $"k:{key.PublicKey.ToHexString()}:{_chain}"
            Return wallet
        End Function
        Public Function GetWalletAddress(pk As String, coin As CryptoCoin) As Task(Of String) Implements IBlockchainAccess.GetWalletAddress
            Dim key = New PactKeypair(pk)
            Dim w = GetWallet(key)
            Return Task.FromResult(w.address)
        End Function

        Public Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetNewTransactionsAsync
            Throw New NotImplementedException()
        End Function

        Public Function IsValidCoin(coin As CryptoCoin) As Boolean Implements IBlockchainAccess.IsValidCoin
            Return coin.CoinCode = _nativeCoin.CoinCode
        End Function

        Public Function GetAllTransactionsAsync(AddressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetAllTransactionsAsync
            Throw New NotImplementedException()
        End Function

        Public Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger)) Implements IBlockchainAccess.GetFeeRates
            Dim output = GetDefaultFeeRates().ToDictionary(Function(x) x.Key, Function(y) New BigInteger(y.Value))
            Return Task.FromResult(output)
        End Function

        Public Function GetRecommendedFeeRates() As IDictionary(Of String, Decimal) Implements IBlockchainAccess.GetRecommendedFeeRates
            Return _recommendedFeeRate
        End Function

        Public Function GetGasMultiplier(coinCode As String) As Decimal Implements IBlockchainAccess.GetGasMultiplier
            Return 1000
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
            Try
                Await _timeConstraint.Perform(Function() Task.FromResult(0)).ConfigureAwait(False)
                Return Await GetBlockTransactionsAsyncImp(coins, startBlock, endBlock, getIncoming, getOutgoing).ConfigureAwait(False)
            Catch ex As Exception
                If ex.ToString().Contains("key not found") Then
                    Throw New NodeNotReadyException()
                End If
                Throw
            End Try
        End Function

        Protected Async Function GetBlockTransactionsAsyncImp(coins As List(Of CryptoCoin), startBlock As ULong, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent))
            Dim list = New List(Of TransferEvent)

            Dim blocks As IEnumerable(Of ChainwebBlockHeader) = Nothing
            For i = 1 To 3
                blocks = Await Executor.ExecuteWithRetryAsync(Function() _client.GetBlockHeadersAsync(_chain, CInt(startBlock), If(endBlock < ULong.MaxValue AndAlso endBlock > 0, CInt(endBlock), -1)), 3).ConfigureAwait(False)
                If blocks.Any() Then Exit For
            Next
            If Not blocks.Any() Then Throw New NodeNotReadyException()

            For Each b In blocks
                Dim pl1 = Await Executor.ExecuteWithRetryAsync(Function() _client.GetBlockPayloadAsync(_chain, b.PayloadHash), 3).ConfigureAwait(False)

                For Each tx In pl1.Transactions
                    Dim decodedInput = Base64UrlTextEncoder.Decode(tx(0))
                    Dim decodedOutput = Base64UrlTextEncoder.Decode(tx(1))
                    Dim command = Text.Json.JsonSerializer.Deserialize(Of PactCommand)(decodedInput, PactClient.PactJsonOptions)
                    Dim response = Text.Json.JsonSerializer.Deserialize(Of PactCommandResponse)(decodedOutput, PactClient.PactJsonOptions)

                    command.Command = Text.Json.JsonSerializer.Deserialize(Of PactCmd)(command.CommandEncoded, PactClient.PactJsonOptions)

                    Dim tes = response.Events.Where(Function(x) x.Name = "TRANSFER" AndAlso x.Module.Module = "coin").Select(Function(te) New TransferEvent With
                   {
                       .Amount = CDec(te.Parameters(2)) * CDec(Math.Pow(10, _nativeCoin.Decimals)),
                       .BlockDate = Utils.TimeHelper.ConvertFromMicroseconds(b.CreationTime).ToLocalTime(),
                       .BlockNumber = b.Height,
                       .Coin = _nativeCoin,
                       .From = te.Parameters(0).ToString(),
                       .[To] = $"{te.Parameters(1)}:{b.ChainId}",
                       .TxID = $"{response.RequestKey}:{b.ChainId}"
                   }).ToList()
                    list.AddRange(tes)
                Next
            Next
            Return list
        End Function

        Public Function GetActiveWalletsAsync(incomingAddresses As List(Of String), startblock As BigInteger, endBlock As BigInteger) As Task(Of List(Of String)) Implements IBlockchainAccess.GetActiveWalletsAsync
            Throw New NotImplementedException()
        End Function

        Public Function GetReliableConfirmationCount() As Integer Implements IBlockchainAccess.GetReliableConfirmationCount
            Return 6
        End Function

        Public Function ParseAddressChain(address As String) As AddressChain
            Dim p1 = address.LastIndexOf(":"c)
            If p1 < address.Length - 4 Then Return New AddressChain With {.Address = address, .Chain = _chain}
            Return New AddressChain With {.Address = address.Substring(0, p1), .Chain = address.Substring(p1 + 1)}
        End Function

        Public Function BuildAddressChain(address As String, chain As String) As String
            Return $"k:{address}:{chain}"
        End Function

        Public Function GetAddressVariants(address As String) As List(Of String) Implements IAddressVariants.GetAddressVariants
            Dim res = New List(Of String)
            If address Is Nothing Then Return res
            Dim ac = ParseAddressChain(address)

            For Each c In _client.RecognizedChains
                res.Add($"{ac.Address}:{c}")
            Next
            res.Add(ac.Address)
            Return res
        End Function

        Public Async Function GenerateContinuation(txid As String) As Task(Of TransferEvent)
            Dim ac = ParseAddressChain(txid)
            Dim priorCommandResponse = Await Executor.ExecuteWithRetryAsync(Function() _client.PollRequestAsync(ac.Chain, ac.Address), 3).ConfigureAwait(False)
            If priorCommandResponse Is Nothing Then
                Throw New ApplicationException($"Transaction {txid} not found in blockchain")
            End If
            Dim priorCommand = Await Executor.ExecuteWithRetryAsync(Function() _cqs.FetchTransactionAsync(ac.Chain, priorCommandResponse.Metadata.BlockHash, ac.Address), 3).ConfigureAwait(False)
            If priorCommand Is Nothing Then
                Throw New ApplicationException($"Transaction data {txid} not found in blockchain")
            End If

            Dim targetChain = priorCommandResponse.Continuation.Yield.Provenance.TargetChainId

            Dim cmdModel = New PactCommand()
            cmdModel.Command = New PactCmd(metadata:=_client.GenerateMetadata(gasLimit:=750,
                                                                               gasPrice:=0.00000001D,
                                                                               sender:="kadena-xchain-gas",
                                                                               chain:=targetChain),
                                            networkId:=priorCommand.Command.NetworkId)
            cmdModel.Command.Nonce = $"{Utils.TimeHelper.ConvertToUnixTime(DateTime.UtcNow)}"
            cmdModel.Command.Signers = New List(Of PactSigner)()
            cmdModel.Signatures = New PactSignature(cmdModel.Command.Signers.Count - 1) {}
            Dim proof = Await Executor.ExecuteWithRetryAsync(Function() _client.ObtainSpvAsync(priorCommand.Command.Metadata.ChainId, targetChain, priorCommandResponse.RequestKey), 3).ConfigureAwait(False)
            cmdModel.Command.Payload.Cont = New PactContPayload(pactId:=priorCommandResponse.Continuation.PactId,
                                                                 rollback:=False,
                                                                 [step]:=priorCommandResponse.Continuation.[Step] + 1,
                                                                 proof:=proof,
                                                                 data:=New Object())
            cmdModel.Command.Payload.Exec = Nothing

            '_cmdModel.Command.Signers.AddRange(priorCommand.Command.Signers)
            cmdModel.UpdateHash()

            'Dim kp = New PactKeypair(privateKey)
            '_cmdModel.Signatures = New PactSignature() {New PactSignature(kp.Sign(_cmdModel).ToHexString())}
            '_cmdModel.UpdateHash()

            Dim resp = Await _client.ExecuteLocalAsync(cmdModel)
            If resp.Result.Status <> "success" Then
                Throw New ApplicationException(resp.Result.Error.Message)
            End If
            Dim r2 = Await _client.SendTransactionAsync(cmdModel)
            Return New TransferEvent(_nativeCoin, $"{cmdModel.Hash}:{targetChain}") With {.RawTx = cmdModel.JsonEncodedForLocal}
        End Function

        Public Function SignTransaction(coin As CryptoCoin, privateKey As String, te As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SignTransaction
            Throw New NotImplementedException()
        End Function

        Public Function GetWaitAdjustCancelled() As Boolean Implements IBlockchainAccess.GetWaitAdjustCancelled
            Return True
        End Function

        Public Async Function IsContractAddress(address As String) As Task(Of Boolean) Implements IIsContractAddress.IsContractAddress
            Dim ac = ParseAddressChain(address)
            Return Await Executor.ExecuteWithRetryAsync(Function() _cqs.IsModuleExist(ac.Chain, ac.Address), 5).ConfigureAwait(False)
        End Function

        Public Async Function GetWalletTransactionsAsync(walletAddress As String, coins As List(Of CryptoCoin)) As Task(Of WalletDetails) Implements IGetWalletTransactions.GetWalletTransactionsAsync
            Dim ac = ParseAddressChain(walletAddress)
            Dim trxs = Await Executor.ExecuteWithRetryAsync(Function() _client.GetWalletTransactionsAsync(ac.Address, _chain), 3).ConfigureAwait(False)
            Dim coin = coins.First()

            If Not trxs?.Any() Then
                Return New WalletDetails({coin}, GetExplorerUrl(ac.Address))
            End If

            Dim firstTxDate As Date = trxs.Last().blockTime
            Dim inCount = 0, outCount = 0
            For Each tx In trxs
                If Not String.Equals(tx.toAccount, ac.Address, StringComparison.OrdinalIgnoreCase) Then
                    outCount += 1
                Else
                    inCount += 1
                End If
            Next

            Dim lastTis = trxs.Take(10).Select(Function(lastTx) New TransactionInfo() With {
                    .Amount = Decimal.Parse(lastTx.amount, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture),
                    .[Date] = lastTx.blockTime.ToLocalTime,
                    .IsIncoming = String.Equals(lastTx.toAccount, ac.Address, StringComparison.OrdinalIgnoreCase)
                })

            Return New WalletDetails(
                {
                    New WalletCoinDetails() With {
                        .Balance = (Await GetBalanceAsync(walletAddress, coin).ConfigureAwait(False)).ToDecimalWithPrecision(coin.Decimals),
                        .Coin = coin,
                        .LastTransactions = lastTis.ToList()
                    }
                }.ToList(),
                GetExplorerUrl(ac.Address)
            ) With {
                .firstTxDate = firstTxDate,
                .incomingTransactionCount = inCount,
                .outcomingTransactionCount = outCount
            }
        End Function

        Private Function GetExplorerUrl(walledAddress As String) As String
            Return $"https://explorer.chainweb.com/mainnet/account/{walledAddress}?token=coin"
        End Function

        Public Async Function GetBlockInfo(blockNum As BigInteger, blockHash As String) As Task(Of BlockInfo) Implements IGetBlockInfo.GetBlockInfo
            Dim bi As PactSharp.Types.ChainwebBlockHeader
            If Not String.IsNullOrEmpty(blockHash) Then
                bi = Await GlobalStaffingCrypto.Core.Executor.ExecuteWithRetryAsync(Function() _client.GetBlockHeaderAsync(_chain, blockHash), 3).ConfigureAwait(False)
            Else
                bi = (Await GlobalStaffingCrypto.Core.Executor.ExecuteWithRetryAsync(Function() _client.GetBlockHeadersAsync(_chain, CInt(blockNum), CInt(blockNum)), 3).ConfigureAwait(False))?.First()
            End If
            Return New BlockInfo With {
                .BlockDate = Utils.TimeHelper.ConvertFromMicroseconds(bi.CreationTime).ToLocalTime(),
                .BlockHash = bi.Hash,
                .BlockNum = bi.Height,
                .ParentBlockHashes = {bi.Parent}.ToList
                }
        End Function
    End Class
End Namespace