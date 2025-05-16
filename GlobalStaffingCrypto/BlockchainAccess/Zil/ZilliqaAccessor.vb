Option Strict On

Imports System.Net
Imports System.Numerics
Imports System.Security.Policy
Imports System.Threading
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.BlockchainAccess.Model
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffingCrypto.EthDTO
Imports NBitcoin
Imports Nethereum.ABI.FunctionEncoding.Attributes
Imports Nethereum.Contracts
Imports Nethereum.Contracts.MessageEncodingServices
Imports Nethereum.Hex.HexConvertors.Extensions
Imports Nethereum.Hex.HexTypes
Imports Nethereum.JsonRpc.Client
Imports Nethereum.RPC.Eth.DTOs
Imports Nethereum.RPC.TransactionManagers
Imports Nethereum.RPC.TransactionTypes
Imports Nethereum.StandardTokenEIP20
Imports Nethereum.StandardTokenEIP20.ContractDefinition
Imports Nethereum.Util
Imports Nethereum.Web3
Imports Nethereum.Web3.Accounts
Imports Newtonsoft.Json.Linq


Namespace BlockchainAccess.Zil
    Public Class ZilliqaAccessor
        Implements IBlockchainAccess, IIsContractAddress, IGetWalletTransactions, IGetBlockInfo

        Protected Shared ReadOnly _nativeCoin As New CryptoCoin() With {.CoinCode = "ZIL", .Decimals = 12, .Network = "ZIL"}
        Private Const _evmDecimals As Integer = 18

        Public Shared ReadOnly Property NativeCoin As CryptoCoin
            Get
                Return _nativeCoin
            End Get
        End Property


        Protected Shared _nodeAccessLimit As SemaphoreSlim = New SemaphoreSlim(5, 5)

        Protected _apiUsername As String
        Protected _apiPassword As String
        Protected _apiEvmEndpoint As String
        Protected _web3 As Web3
        Protected _lastBlockHeight As BigInteger
        Protected _lastBlockLoadDate As DateTime
        Protected _blockLock As SemaphoreSlim = New SemaphoreSlim(1, 1)
        Protected _lastLoadDates As Dictionary(Of String, DateTime) = New Dictionary(Of String, Date)
        Protected _cachedValues As Dictionary(Of String, Object) = New Dictionary(Of String, Object)
        Protected _authenticationHeader As Http.Headers.AuthenticationHeaderValue
        Protected _defaultFeeRate As String = "average"
        Protected _recommendedFeeRate As New Dictionary(Of String, Decimal)
        Protected _apiClient As Zilliqa.ApiClient
        Protected _graphQLClient As Zilliqa.GraphQLClient
        Protected _blockCachePeriod As TimeSpan = TimeSpan.FromSeconds(15)

        Sub New(apiEvmEndpoint As String)
            Dim reader = New System.Configuration.AppSettingsReader()

            _apiEvmEndpoint = apiEvmEndpoint
            _authenticationHeader = New Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(Text.Encoding.UTF8.GetBytes($"{_apiUsername}:{_apiPassword}")))

            _web3 = New Web3(_apiEvmEndpoint, Nothing, _authenticationHeader)
            _apiClient = ApiClientFactory.GetZilApiClient()
            _graphQLClient = ApiClientFactory.GetZilGraphQLClient()
        End Sub

        Private Function GetWeb3(privateKey As String) As IWeb3
            Return New Web3(New Account(privateKey), _apiEvmEndpoint, Nothing, _authenticationHeader)
        End Function

        'Private Async Function GetCachedValue(Of T)(key As String, valueFactory As Func(Of Task(Of T)), cacheInterval As TimeSpan) As Task(Of T)
        '    Dim oVal As Object = Nothing
        '    Dim lastLoad As DateTime
        '    _lastLoadDates.TryGetValue(key, lastLoad)
        '    If DateTime.Now < lastLoad + cacheInterval Then
        '        If _cachedValues.TryGetValue(key, oVal) Then
        '            Return DirectCast(oVal, T)
        '        End If

        '        Await

        '    End If
        'End Function

        Public Async Function GetTransactionByHash(coin As CryptoCoin, txID As String) As Task(Of TransferEvent) Implements IBlockchainAccess.GetTransactionByHash
            Using Await _nodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
                Dim t = Await Executor.ExecuteWithRetryAsync(Function() _web3.Eth.Transactions.GetTransactionByHash.SendRequestAsync(txID), 3).ConfigureAwait(False)
                If t Is Nothing Then Return Nothing
                Return New TransferEvent(coin, t)
            End Using
        End Function

        Public Function GetBlockTimestamp(blockNumber As BigInteger) As Task(Of Date) Implements IBlockchainAccess.GetBlockTimestamp
            Throw New NotImplementedException()
        End Function

        Public Async Function GetLastBlockAsync() As Task(Of BigInteger) Implements IBlockchainAccess.GetLastBlockAsync
            If DateTime.Now < _lastBlockLoadDate + _blockCachePeriod Then Return _lastBlockHeight

            Using Await _blockLock.UseWaitAsync().ConfigureAwait(False)
                If DateTime.Now < _lastBlockLoadDate + _blockCachePeriod Then Return _lastBlockHeight

                Dim curBlock = Await _apiClient.GetLatestTxBlock().ConfigureAwait(False)

                If curBlock.result.header.BlockNum > 1 Then
                    _lastBlockHeight = curBlock.result.header.BlockNum
                    _lastBlockLoadDate = DateTime.Now
                End If
                Return _lastBlockHeight
            End Using
        End Function

        Public Async Function SendTransaction(privateKey As String, TE As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SendTransaction
            Using Await _nodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
                Try
                    Dim txID = Await _web3.Eth.Transactions.SendRawTransaction.SendRequestAsync(TE.RawTx).ConfigureAwait(False)
                    TE.TxID = txID.EnsureHexPrefix()
                    Return TE
                Catch ex As Exception
                    If ex.ToString.IndexOf("already known") > 0 OrElse ex.ToString.IndexOf("connection was closed") > 0 OrElse ex.ToString().IndexOf("lower than current") > 0 Then
                        Return TE
                    Else
                        Throw New Exception("SendTransaction Error - " & ex.Message, ex)
                    End If
                End Try
            End Using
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

        Protected Async Function SignTransaction(web3 As IWeb3, ti As TransactionInput, Coin As CryptoCoin) As Task(Of TransferEvent)
            Try
                Dim rawTx = Await web3.TransactionManager.SignTransactionAsync(ti).ConfigureAwait(False)

                Dim txHash = Nethereum.Util.Sha3Keccack.Current.CalculateHash(rawTx.HexToByteArray()).ToHex(True)
                Dim nativeAmount = CDec(ti.Value.Value) / CDec(Math.Pow(10, _evmDecimals - _nativeCoin.Decimals))

                Return New TransferEvent(Coin, txHash) With {.RawTx = rawTx,
                                                        .GasLimit = ti.Gas.Value,
                                                        .GasPrice = ti.GasPrice.Value,
                                                        .Nonce = ti.Nonce.Value,
                                                        .From = ti.From,
                                                        .To = ti.To,
                                                        .Amount = nativeAmount}
            Catch ex As Exception
                Throw New Exception("Error on preparing transaction. ", ex)
            End Try
        End Function

        Public Async Function PrepareSendAsync(fromAddress As String, privateKey As String, signerKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, possibleTxID As String, Optional Nonce As BigInteger? = Nothing, Optional gasLimit As BigInteger? = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent) Implements IBlockchainAccess.PrepareSendAsync
            Dim selectedGasPrice = GetGasPriceByKey(gasSpeed)
            Dim gasLimitToUse = New HexBigInteger(21000)

            'we need to normalize amount!
            'natively ZIL has 12 decimals, but for Evm calls we need 18 decimals
            'also for gas price we need 50 native ZIL gas, but for EVM 21000
            'so we devide by 420
            Dim normalizedAmount = amount * CDec(Math.Pow(10, _evmDecimals - _nativeCoin.Decimals))
            Dim normalizedGasPrice = New BigInteger(CDec(selectedGasPrice) * 1.0001D * CDec(Math.Pow(10, _evmDecimals - _nativeCoin.Decimals)) / 420)

            Using Await _nodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
                Try
                    Dim account = New Account(privateKey)
                    Dim web3 = GetWeb3(privateKey)
                    Dim ti As TransactionInput = Nothing
                    ti = New TransactionInput With {
                        .From = ToEvmAddress(fromAddress),
                        .Gas = gasLimitToUse,
                        .GasPrice = New HexBigInteger(normalizedGasPrice),
                        .[To] = ToEvmAddress(toAddress),
                        .Value = New HexBigInteger(New BigInteger(normalizedAmount))
                    }
                    If Nonce IsNot Nothing Then
                        ti.Nonce = New HexBigInteger(Nonce.Value)
                    End If

                    Dim res = Await SignTransaction(web3, ti, coin).ConfigureAwait(False)
                    res.SignStatus = eSignTransactionStatus.FullSigned
                    Return res
                Catch ex As Exception
                    Throw New Exception("Error in SendAsync", ex)
                End Try
            End Using
        End Function

        Public Async Function GetBalanceAsync(incomingAddress As String, coin As CryptoCoin, Optional blockNumber As ULong = 0) As Task(Of BigInteger) Implements IBlockchainAccess.GetBalanceAsync
            Using Await _nodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
                Dim r = Await _apiClient.GetBalance(incomingAddress).ConfigureAwait(False)
                Return If(r.result?.balance, 0)
            End Using
        End Function

        Public Async Function GetTransactionStatusAsync(TE As TransferEvent, pk As String, coin As CryptoCoin, Optional confirmationsNeeded As Integer = -1) As Task(Of Crypto.TransactionStatusResult) Implements IBlockchainAccess.GetTransactionStatusAsync
            If String.IsNullOrEmpty(TE.TxID) Then Return New Crypto.TransactionStatusResult(TransactionStatus.Unknown, 0, 0, "tx hash is empty")
            If confirmationsNeeded < 0 Then confirmationsNeeded = GetReliableConfirmationCount()
            'Dim t As TransactionReceipt

            Using Await _nodeAccessLimit.UseWaitAsync().ConfigureAwait(False)
                Dim t = Await Executor.ExecuteWithRetryAsync(Function() _apiClient.GetTransaction(TE.TxID), 3).ConfigureAwait(False)
                't = Await Executor.ExecuteWithRetryAsync(Function() _web3.Eth.Transactions.GetTransactionReceipt.SendRequestAsync(TE.TxID), 3).ConfigureAwait(False)

                If t?.result Is Nothing Then Return New Crypto.TransactionStatusResult(TransactionStatus.Processing, confirmationsNeeded)
                If t.result.receipt.success = False Then Return New Crypto.TransactionStatusResult(TransactionStatus.Cancelled, confirmationsNeeded)
                If t.result.receipt?.epoch_num.IsZero Then Return New Crypto.TransactionStatusResult(TransactionStatus.Processing, confirmationsNeeded)
                Dim txBlockID = t.result.receipt.epoch_num

                Dim curBlock = Await GetLastBlockAsync().ConfigureAwait(False)
                Dim conf = CInt(curBlock - txBlockID)

                If conf >= confirmationsNeeded Then Return New Crypto.TransactionStatusResult(TransactionStatus.Completed, conf, confirmationsNeeded)
                Return New Crypto.TransactionStatusResult(TransactionStatus.Processing, conf, confirmationsNeeded)
            End Using
        End Function

        Public Async Function GetEstimateTransactionFeeAsync(privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, speed As String) As Task(Of BigInteger) Implements IBlockchainAccess.GetEstimateTransactionFeeAsync
            Dim feeRate = CDec((Await GetFeeRates())(GetDefaultSpeed()))
            Dim gasMult = GetGasMultiplier(coin.CoinCode)
            Dim gasNeeded = gasMult * feeRate
            Return New BigInteger(gasNeeded)
        End Function

        Public Function CreateWallet(coin As CryptoCoin, name As String) As NewWallet
            Dim key = Nethereum.Signer.EthECKey.GenerateKey()
            Dim wallet As New NewWallet
            wallet.privateKey = key.GetPrivateKey()
            wallet.address = ToZilAddress(key.GetPublicAddress())
            Return wallet
        End Function

        Public Function CreateWallets(coin As CryptoCoin, name As String) As Task(Of List(Of NewWallet)) Implements IBlockchainAccess.CreateWallets
            Dim w = CreateWallet(coin, name)
            Return Task.FromResult(New List(Of NewWallet) From {w})
        End Function

        Public Async Function GetTransactionDetailsAsync(txID As String, coin As CryptoCoin) As Task(Of BlockchainDetail) Implements IBlockchainAccess.GetTransactionDetailsAsync
            Dim td = Await _apiClient.GetTransaction(txID).ConfigureAwait(False)
            If td.result Is Nothing Then Return Nothing

            Dim curBlock = Await GetLastBlockAsync().ConfigureAwait(False)

            Dim res = New BlockchainDetail()
            res.amount = td.result.amount
            res.gasPrice = td.result.gasPrice
            res.coinCode = _nativeCoin.CoinCode
            res.Nonce = td.result.nonce
            res.From = PublicKeyToAddress(td.result.senderPubKey)
            res.To = ToZilAddress(td.result.toAddr)
            res.blockNum = If(td.result.receipt?.epoch_num, 0)
            res.gasUsed = If(td.result.receipt?.cumulative_gas, 0)
            res.Network = _nativeCoin.Network
            res.txID = td.result.ID.EnsureHexPrefix()

            If res.blockNum > 0 AndAlso curBlock >= res.blockNum Then
                res.Confirmations = CULng(curBlock) - res.blockNum
            End If
            If res.Confirmations > GetReliableConfirmationCount() Then
                res.ConfirmStatus = ConfirmationStatus.Confirmed
            ElseIf res.Confirmations > 0 Then
                res.ConfirmStatus = ConfirmationStatus.AwaitingMoreConfirmations
            ElseIf td.result.receipt?.success = False Then
                res.ConfirmStatus = ConfirmationStatus.Failed
            Else
                res.ConfirmStatus = ConfirmationStatus.NotConfirmed
            End If

            Return res
        End Function

        Public Function AdjustGasPriceAsync(TE As TransferEvent, privateKey As String, signerKey As String, coin As CryptoCoin, Optional maxGasSpeed As String = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent) Implements IBlockchainAccess.AdjustGasPriceAsync
            Return Task.FromResult(TE)
        End Function

        Public Function PopulateCoinDecimalsAsync(coin As CryptoCoin) As Task Implements IBlockchainAccess.PopulateCoinDecimalsAsync
            coin.Decimals = _nativeCoin.Decimals
            Return Task.FromResult(True)
        End Function

        Public Function GetWalletAddress(pk As String, coin As CryptoCoin) As Task(Of String) Implements IBlockchainAccess.GetWalletAddress
            Dim acc As New Account(pk)
            Return Task.FromResult(ToZilAddress(acc.Address))
        End Function

        Public Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetNewTransactionsAsync
            Throw New NotImplementedException()
        End Function

        Public Function IsValidCoin(coin As CryptoCoin) As Boolean Implements IBlockchainAccess.IsValidCoin
            Return coin.isZilBlockchain()
        End Function

        Public Function GetAllTransactionsAsync(AddressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetAllTransactionsAsync
            Throw New NotImplementedException()
        End Function

        Public Async Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger)) Implements IBlockchainAccess.GetFeeRates
            Dim ret As New Dictionary(Of String, BigInteger)
            Try
                'Dim gasPrice = Await _web3.Eth.GasPrice.SendRequestAsync().ConfigureAwait(False)
                Dim gasPriceR = Await _apiClient.GetMinimumGasPrice().ConfigureAwait(False)
                Dim gasPrice = gasPriceR.result

                ret.Add("safeLow", gasPrice)
                ret.Add("average", gasPrice)
                ret.Add("fast", gasPrice)
                ret.Add("fastest", gasPrice)

            Catch ex As Exception
                Throw New Exception("Error on getting fee per gas", ex)
            End Try

            Return ret
        End Function

        Public Function GetRecommendedFeeRates() As IDictionary(Of String, Decimal) Implements IBlockchainAccess.GetRecommendedFeeRates
            Return _recommendedFeeRate
        End Function

        Public Function GetGasMultiplier(coinCode As String) As Decimal Implements IBlockchainAccess.GetGasMultiplier
            Return 50
        End Function

        Public Function FindStartBlock(dt As Date, zero As BigInteger) As Task(Of BigInteger) Implements IBlockchainAccess.FindStartBlock
            Throw New NotImplementedException()
        End Function

        Public Function NormalizeToAddress(toAddress As String, toCoin As CryptoCoin) As String Implements IBlockchainAccess.NormalizeToAddress
            Return toAddress
        End Function

        Public Function GetDefaultSpeed() As String Implements IBlockchainAccess.GetDefaultSpeed
            Return _defaultFeeRate
        End Function

        Public Async Function GetBlockTransactionsAsync(coins As List(Of CryptoCoin), startBlock As ULong, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetBlockTransactionsAsync
            Dim res = New List(Of TransferEvent)()
            If endBlock = ULong.MaxValue Then
                endBlock = startBlock
            End If

            Dim blocksCount = CInt(endBlock - startBlock)
            For i = 0 To blocksCount
                Dim curBlock = startBlock + CULng(i)
                Dim txs = Await Executor.ExecuteWithRetryAsync(Function() _apiClient.GetBlockTransactions(curBlock), 3).ConfigureAwait(False)
                If txs.error IsNot Nothing AndAlso txs.error.code = -1 Then Continue For
                If txs.error IsNot Nothing Then Throw New NodeNotReadyException()

                Dim blockInfo = Await Executor.ExecuteWithRetryAsync(Function() _apiClient.GetBlockInfo(curBlock), 3).ConfigureAwait(False)

                For Each tx In txs.result
                    If tx.receipt?.success <> True Then Continue For

                    Dim te = ConvertTxToTransferEvent(coins, tx, blockInfo.result.header)
                    res.Add(te)
                Next
            Next
            Return res
        End Function

        Public Function PublicKeyToAddress(pubKey As String) As String
            Dim k1 = New Nethereum.Signer.EthECKey(HexByteConvertorExtensions.HexToByteArray(pubKey), False)
            Return ToZilAddress(k1.GetPublicAddress())
        End Function

        Public Function ToEvmAddress(address As String, Optional prefix As Boolean = False) As String
            If address.StartsWith("0x") Then
                Return address
            End If
            Return HexByteConvertorExtensions.ToHex(Zilliqa.Bech32Converter.DecodeBech32("zil", address), prefix)
        End Function

        Public Function ToZilAddress(address As String) As String
            If address.StartsWith("zil") Then
                Return address
            End If
            Return Zilliqa.Bech32Converter.EncodeBech32("zil", HexByteConvertorExtensions.HexToByteArray(address))
        End Function

        Private Function ConvertTxToTransferEvent(coins As List(Of CryptoCoin), tx As Zilliqa.Transaction, h As Zilliqa.BlockHeader) As TransferEvent
            Dim coin = coins.Where(Function(x) x.ContractAddress = Nothing).FirstOrDefault()
            If coin Is Nothing Then Return Nothing

            Dim te = New TransferEvent(coin, tx.ID.EnsureHexPrefix())
            te.Amount = CDec(tx.amount)
            te.BlockNumber = h.BlockNum
            te.BlockDate = h.Timestamp.ToLocalTime()
            te.From = PublicKeyToAddress(tx.senderPubKey)
            te.To = ToZilAddress(tx.toAddr)
            Return te
        End Function

        Public Function GetAdjustInterval() As TimeSpan Implements IBlockchainAccess.GetAdjustInterval
            Return TimeSpan.FromMinutes(5)
        End Function

        Public Function GetActiveWalletsAsync(incomingAddresses As List(Of String), startblock As BigInteger, endBlock As BigInteger) As Task(Of List(Of String)) Implements IBlockchainAccess.GetActiveWalletsAsync
            Throw New NotImplementedException()
        End Function

        Public Function GetReliableConfirmationCount() As Integer Implements IBlockchainAccess.GetReliableConfirmationCount
            Return 6
        End Function

        Public Function SignTransaction(coin As CryptoCoin, privateKey As String, te As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SignTransaction
            Throw New NotImplementedException()
        End Function

        Public Function GetWaitAdjustCancelled() As Boolean Implements IBlockchainAccess.GetWaitAdjustCancelled
            Return True
        End Function

        Public Async Function IsContractAddress(address As String) As Task(Of Boolean) Implements IIsContractAddress.IsContractAddress
            Dim contract = Await Executor.ExecuteWithRetryAsync(Function() _apiClient.GetSmartContractCode(address), 3).ConfigureAwait(False)
            Return contract?.error?.message <> "Address not contract address"
        End Function

        Public Async Function GetWalletTransactionsAsync(walletAddress As String, coins As List(Of CryptoCoin)) As Task(Of WalletDetails) Implements IGetWalletTransactions.GetWalletTransactionsAsync
            Return Await ProcessGetWalletTrxDevexApollo(walletAddress, coins).ConfigureAwait(False)
        End Function

        Private Async Function ProcessGetWalletTrxDevexApollo(address As String, coins As List(Of CryptoCoin)) As Task(Of WalletDetails)
            Dim walletAddress = ToEvmAddress(address, True)

            Dim coin = coins.First()
            Dim firstTxs As Zilliqa.GetTransactionsResponse = Nothing
            Try
                firstTxs = Await _graphQLClient.GetTransactionDetailsDevexApollo(walletAddress, True, True, Zilliqa.SortType.ASC).ConfigureAwait(False)
            Catch ex As Exception
            End Try
            If firstTxs Is Nothing Then ' if not loaded first tx it may be because of filer dificulty, so we have to get random first tx
                firstTxs = Await Executor.ExecuteWithRetryAsync(Function() _graphQLClient.GetTransactionDetailsDevexApollo(walletAddress, True, True, Zilliqa.SortType.NONE), 2).ConfigureAwait(False)
            End If
            Dim firstIsIncome = False, lastIsIncome = False
            Dim lastTx As Zilliqa.GetTransactionsItem = Nothing
            Dim inCount = 0, outCount = 0

            lastTx = firstTxs.data.txPagination.items.FirstOrDefault()
            Dim firstDate = If(lastTx?.timestamp, Date.MinValue).ToLocalTime()

            If firstTxs.data.txPagination.count = 1 Then
                If String.Equals(lastTx?.toAddr, walletAddress, StringComparison.OrdinalIgnoreCase) Then
                    inCount = firstTxs.data.txPagination.count
                    firstIsIncome = True
                Else
                    outCount = firstTxs.data.txPagination.count
                End If
            ElseIf firstTxs.data.txPagination.count > 1 Then
                Dim lastInTxs = Await Executor.ExecuteWithRetryAsync(Function() _graphQLClient.GetTransactionDetailsDevexApollo(walletAddress, True, False), 3).ConfigureAwait(False)
                lastTx = lastInTxs.data.txPagination.items.FirstOrDefault()
                If lastInTxs.data.txPagination.count <> firstTxs.data.txPagination.count Then ' has incomes
                    Dim lastOutTxs = Await Executor.ExecuteWithRetryAsync(Function() _graphQLClient.GetTransactionDetailsDevexApollo(walletAddress, False, True), 3).ConfigureAwait(False)
                    outCount = lastOutTxs.data.txPagination.count
                    lastTx = If(lastTx.timestamp > If(lastOutTxs.data.txPagination.items.FirstOrDefault()?.timestamp, Date.MinValue), lastTx, lastOutTxs.data.txPagination.items.First())
                End If
                inCount = lastInTxs.data.txPagination.count
            End If

            Dim last10Txs As Zilliqa.GetTransactionsResponse = Nothing
            If firstTxs.data.txPagination.count = 1 Then
                last10Txs = firstTxs
            Else
                last10Txs = Await Executor.ExecuteWithRetryAsync(Function() _graphQLClient.GetTransactionDetailsDevexApollo(walletAddress, True, True, Zilliqa.SortType.DESC, 1, 10), 3).ConfigureAwait(False)
            End If
            Dim bigIAmount As BigInteger = 0

            Dim lastTis = last10Txs.data.txPagination.items.Select(Function(x) New TransactionInfo() With {
                    .Amount = If(BigInteger.TryParse(x?.amount, bigIAmount), bigIAmount.ToDecimalWithPrecision(coin.Decimals), 0),
                    .[Date] = If(x?.timestamp.ToLocalTime, Date.MinValue),
                    .IsIncoming = String.Equals(x?.toAddr, walletAddress, StringComparison.OrdinalIgnoreCase)
                })

            Return New WalletDetails(
                {
                    New WalletCoinDetails() With {
                        .Balance = (Await GetBalanceAsync(walletAddress, coin).ConfigureAwait(False)).ToDecimalWithPrecision(coin.Decimals),
                        .Coin = coin,
                        .LastTransactions = lastTis.ToList()
                    }
                }.ToList(),
                GetExplorerUrl(address)
            ) With {
                .firstTxDate = firstDate,
                .incomingTransactionCount = inCount,
                .outcomingTransactionCount = outCount
            }
        End Function

        'Private Async Function ProcessGetWalletTrxZinda(walletAddress As String, coins As List(Of CryptoCoin)) As Task(Of WalletDetails)
        '    Dim coin = coins.First()

        '    Dim inTransactions = Await Executor.ExecuteWithRetryAsync(Function() _graphQLClient.GetTransactionDetailsZinda(walletAddress, ""), 3).ConfigureAwait(False)
        '    Dim outTransactions = Await Executor.ExecuteWithRetryAsync(Function() _graphQLClient.GetTransactionDetailsZinda("", walletAddress), 3).ConfigureAwait(False)

        '    Dim firstIsIncome = False, lastIsIncome = False
        '    Dim lastTx As Zilliqa.GetTransactionDetailsItem = Nothing
        '    Dim firstDate As Date = Date.MinValue
        '    If If(inTransactions.data?.getTransactionDetails.list.FirstOrDefault()?.timestamp, DateTime.MaxValue) < If(outTransactions.data?.getTransactionDetails.list.FirstOrDefault()?.timestamp, DateTime.MaxValue) Then
        '        lastTx = inTransactions.data?.getTransactionDetails.list.FirstOrDefault()
        '        firstIsIncome = True
        '    Else
        '        lastTx = outTransactions.data?.getTransactionDetails.list.FirstOrDefault()
        '    End If

        '    If If(inTransactions.data?.getTransactionDetails.list.FirstOrDefault()?.timestamp, DateTime.MinValue) > If(outTransactions.data?.getTransactionDetails.list.FirstOrDefault()?.timestamp, DateTime.MinValue) Then
        '        firstDate = inTransactions.data.getTransactionDetails.list.FirstOrDefault().timestamp
        '        lastIsIncome = True
        '    Else
        '        firstDate = outTransactions.data.getTransactionDetails.list.FirstOrDefault().timestamp
        '    End If

        '    Dim lastTi As New TransactionInfo() With {
        '            .Amount = Decimal.Parse(If(lastTx.amount, "0"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture),
        '            .[Date] = If(lastTx?.timestamp.ToLocalTime, Date.MinValue),
        '            .IsIncoming = firstIsIncome
        '        }

        '    Return New WalletDetails(
        '        {
        '            New WalletCoinDetails() With {
        '                .Balance = (Await GetBalanceAsync(walletAddress, coin).ConfigureAwait(False)).ToDecimalWithPrecision(coin.Decimals),
        '                .Coin = coin,
        '                .LastTransactionInfo = lastTi
        '            }
        '        }.ToList(),
        '        GetExplorerUrl(walletAddress)
        '    ) With {
        '        .firstTxDate = firstDate,
        '        .incomingTransactionCount = If(inTransactions.data?.getTransactionDetails.list.Count, 0),
        '        .outcomingTransactionCount = If(outTransactions.data?.getTransactionDetails.list.Count, 0)
        '    }
        'End Function

        Private Function GetExplorerUrl(address As String) As String
            Return $"https://devex.zilliqa.com/address/{ToZilAddress(address)}"
        End Function

        Public Async Function GetBlockInfo(blockNum As BigInteger, blockHash As String) As Task(Of BlockInfo) Implements IGetBlockInfo.GetBlockInfo
            If Not String.IsNullOrEmpty(blockHash) Then
                Dim b = Await Executor.ExecuteWithRetryAsync(Function() _web3.Eth.Blocks.GetBlockWithTransactionsByHash.SendRequestAsync(blockHash), 3).ConfigureAwait(False)
                Return New BlockInfo With {
                    .BlockDate = TimeZoneInfo.ConvertTime(#1/1/1970#.AddSeconds(CDbl(b.Timestamp.Value)), TimeZoneInfo.Utc, TimeZoneInfo.Local),
                    .BlockHash = b.BlockHash,
                    .BlockNum = b.Number.Value,
                    .ParentBlockHashes = {b.ParentHash}.ToList
                }
            Else
                Dim blockInfo As Zilliqa.GetBlockInfoResponse = Await Executor.ExecuteWithRetryAsync(Function() _apiClient.GetBlockInfo(CULng(blockNum)), 3).ConfigureAwait(False)
                Return New BlockInfo With {
                    .BlockDate = blockInfo.result.header.Timestamp.ToLocalTime(),
                    .BlockHash = blockInfo.result.body.BlockHash,
                    .BlockNum = blockInfo.result.header.BlockNum,
                    .ParentBlockHashes = {blockInfo.result.header.PrevBlockHash}.ToList
                }
            End If
        End Function
    End Class
End Namespace