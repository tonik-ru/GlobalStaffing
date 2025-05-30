Option Strict On
Imports System.Numerics
Imports System.Threading
Imports GlobalStaffingCrypto.BlockchainAccess.Model
Imports Newtonsoft.Json.Linq
Imports Org.BouncyCastle.Crypto
Imports Tron.Api
Imports Tron.Api.Model

Namespace BlockchainAccess
    Public Class TronAccessor
        Implements IBlockchainAccess, IIsContractAddress, IGetWalletTransactions, IGetBlockInfo

        Private _wallet As Wallet
        'Private blockStateManager As BlockStateManager

        Private _lastBlockGetDate As DateTime = DateTime.MinValue
        Private _latestBlockNum As ULong
        Private blockLock As SemaphoreSlim = New SemaphoreSlim(1, 1)
        Private _apiClient As ApiClient
        Private _recommendedFeeRate As Dictionary(Of String, Decimal) = New Dictionary(Of String, Decimal)
        Private consensusPeriodSeconds As Integer = 5
        Private _txLoader As TronTxLoader
        Private _blockNumCachePeriod As TimeSpan = TimeSpan.FromSeconds(15)

        'this will be updated in GetFeeRates
        Private _feePerEnergy As Decimal = 420D

        Public Sub New(apiUrl As String, apiSecret As String)
            Init(apiUrl, apiSecret)
        End Sub

        Private Sub Init(apiUrl As String, apiSecret As String)
            _apiClient = New ApiClient(apiUrl, apiSecret)
            _wallet = New Wallet(Nothing, Function() _apiClient)
            AddHandler _wallet.BlockLoaded, AddressOf wallet_blockLoaded
            'blockStateManager = New BlockStateManager(Me)
            _txLoader = New TronTxLoader(_wallet)
        End Sub

        Private Function GetWallet(privateKey As String) As Wallet
            Return New Wallet(privateKey, Function() _apiClient)
        End Function

        Private Sub wallet_blockLoaded(sender As Object, e As BlockLoadedEventArgs)
            'BlockStateManager.RegisterBlockTimestamp(e.BlockNumber, e.BlockTimestamp)
        End Sub

        Public Async Function GetTransactionByHash(coin As CryptoCoin, txID As String) As Task(Of TransferEvent) Implements IBlockchainAccess.GetTransactionByHash
            txID = RemoveHexPrefix(txID)
            Dim tx = Await _wallet.GetTransactionDetails(txID).ConfigureAwait(False)
            If tx Is Nothing Then
                Return Nothing
            End If

            Return New TransferEvent(coin, txID) With
            {
                .Amount = tx.Amount,
                .BlockNumber = tx.BlockNum,
                .From = tx.FromAddress,
                .[To] = tx.ToAddress,
                .BlockDate = tx.Timestamp.ToLocalTime()
            }
        End Function

        Public Function GetBlockTimestamp(blockNumber As BigInteger) As Task(Of Date) Implements IBlockchainAccess.GetBlockTimestamp
            Return _wallet.GetBlockTimestampAsync(CULng(blockNumber))
        End Function

        Public Async Function GetLastBlockAsync() As Task(Of BigInteger) Implements IBlockchainAccess.GetLastBlockAsync
            Using Await blockLock.UseWaitAsync().ConfigureAwait(False)
                If _lastBlockGetDate + _blockNumCachePeriod > DateTime.Now Then Return _latestBlockNum
                _latestBlockNum = Await _wallet.GetNowBlock().ConfigureAwait(False)
                _lastBlockGetDate = DateTime.Now
            End Using

            Return _latestBlockNum
        End Function

        Public Function IsValidCoin(coin As CryptoCoin) As Boolean Implements IBlockchainAccess.IsValidCoin
            Return coin.isTronBlockchain()
        End Function

        Public Async Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetNewTransactionsAsync
            Return New List(Of TransferEvent)()
        End Function

        Public Async Function PrepareSendAsync(fromAddress As String, privateKey As String, signerKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, possibleTxID As String, Optional Nonce As BigInteger? = Nothing, Optional gasLimit As BigInteger? = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent) Implements IBlockchainAccess.PrepareSendAsync
            Try
                Dim w = GetWallet(privateKey)
                Dim pt As PreparedTransaction
                If Not String.IsNullOrEmpty(coin.ContractAddress) Then
                    Dim estRes = Await w.EstimateTRC20Transfer(coin.ContractAddress, toAddress, CLng(amount))
                    If estRes.constant_result Is Nothing OrElse estRes.result.message IsNot Nothing Then Throw New ApplicationException("Failed to estimate gas")
                    Dim gasLimit2 = estRes.energy_used * _feePerEnergy * 1.2D
                    'Dim gasLimit2 = EstimateTransfer(coin.CoinCode) * 4
                    pt = Await w.PrepareTransferTRC20(coin.ContractAddress, toAddress, CLng(amount), CULng(gasLimit2)).ConfigureAwait(False)
                    Dim ptJO = DirectCast(pt.transaction.raw_data, JObject)

                Else
                    pt = Await w.PrepareTransfer(toAddress, CLng(amount)).ConfigureAwait(False)
                End If
                Return New TransferEvent(coin, pt.transaction.txID) With
                {
                    .Amount = amount,
                    .From = fromAddress,
                    .To = toAddress,
                    .RawTx = Newtonsoft.Json.JsonConvert.SerializeObject(pt),
                    .SignStatus = eSignTransactionStatus.FullSigned
                }
            Catch ex As Exception
                Return New TransferEvent(ex)
            End Try
        End Function

        Public Async Function SendTransaction(privateKey As String, te As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SendTransaction
            Dim pt = Newtonsoft.Json.JsonConvert.DeserializeObject(Of PreparedTransaction)(RemoveHexPrefix(te.RawTx))
            Dim res = Await _wallet.BroadcastTx(pt).ConfigureAwait(False)
            Return te
        End Function

        Public Async Function GetBalanceAsync(incomingAddress As String, coin As CryptoCoin, Optional blockNumber As ULong = 0) As Task(Of BigInteger) Implements IBlockchainAccess.GetBalanceAsync
            Dim balance = Await _wallet.GetBalance(coin.ContractAddress, incomingAddress).ConfigureAwait(False)
            Return New BigInteger(balance)
        End Function

        Public Async Function PopulateCoinDecimalsAsync(coin As CryptoCoin) As Task Implements IBlockchainAccess.PopulateCoinDecimalsAsync
            If Not IsValidCoin(coin) Then Return

            If String.IsNullOrEmpty(coin.ContractAddress) Then
                coin.Decimals = 6
            Else
                Dim decimals = Await _wallet.GetTRC20ContractDecimals(coin.ContractAddress).ConfigureAwait(False)
                coin.Decimals = CInt(decimals)
            End If
        End Function

        Public Async Function GetTransactionStatusAsync(te As TransferEvent, pk As String, coin As CryptoCoin, Optional ConfirmationsNeeded As Integer = -1) As Task(Of Crypto.TransactionStatusResult) Implements IBlockchainAccess.GetTransactionStatusAsync
            If ConfirmationsNeeded < 0 Then ConfirmationsNeeded = GetReliableConfirmationCount()
            If Not IsValidCoin(coin) Then Return New Crypto.TransactionStatusResult(TransactionStatus.Unknown, 0, 0, $"invalid coin {coin.CoinCode}")

            Dim tx = Await _wallet.GetTransactionById(RemoveHexPrefix(te.TxID)).ConfigureAwait(False)
            Dim txDet = Await _wallet.GetTransactionDetails(RemoveHexPrefix(te.TxID)).ConfigureAwait(False)

            If tx Is Nothing Then Return New Crypto.TransactionStatusResult(TransactionStatus.Unknown, 0, 0, "tx not found")

            If tx.ret Is Nothing OrElse tx.ret.Length = 0 OrElse txDet Is Nothing Then Return New Crypto.TransactionStatusResult(TransactionStatus.Processing, ConfirmationsNeeded)

            Dim curBlock = Await GetLastBlockAsync().ConfigureAwait(False)
            Dim conf = CInt(curBlock - txDet.BlockNum)

            If tx.ret(0).contractRet <> "SUCCESS" Then Return New Crypto.TransactionStatusResult(TransactionStatus.Cancelled, conf, ConfirmationsNeeded)

            If conf >= ConfirmationsNeeded Then Return New Crypto.TransactionStatusResult(TransactionStatus.Completed, conf, ConfirmationsNeeded)
            Return New Crypto.TransactionStatusResult(TransactionStatus.Processing, conf, ConfirmationsNeeded)
        End Function

        Public Async Function GetEstimateTransactionFeeAsync(privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, speed As String) As Task(Of BigInteger) Implements IBlockchainAccess.GetEstimateTransactionFeeAsync
            Dim feeRate = CDec((Await GetFeeRates())(GetDefaultSpeed()))
            Dim gasMult = GetGasMultiplier(coin.CoinCode)
            'we add 1.1 TRX because we assume that toAddress is new
            Dim gasNeeded = gasMult * feeRate
            If coin.IsNative Then gasNeeded = gasNeeded + CDec(1.1 * Math.Pow(10, 6))
            Return New BigInteger(gasNeeded)
        End Function

        Public Function CreateWallet(coin As CryptoCoin, name As String) As Task(Of NewWallet)
            Dim w = New Wallet()
            Return Task.FromResult(New NewWallet With
            {
                .address = w.Address,
                .privateKey = w.PrivateKey
            })
        End Function

        Public Async Function CreateWallets(coin As CryptoCoin, name As String) As Task(Of List(Of NewWallet)) Implements IBlockchainAccess.CreateWallets
            Dim w = Await CreateWallet(coin, name)
            Return New List(Of NewWallet) From {w}
        End Function

        Public Async Function GetTransactionDetailsAsync(txID As String, coin As CryptoCoin) As Task(Of BlockchainDetail) Implements IBlockchainAccess.GetTransactionDetailsAsync
            Dim tx = Await _wallet.GetTransactionDetails(RemoveHexPrefix(txID)).ConfigureAwait(False)
            If tx Is Nothing Then
                Return Nothing
            End If
            Dim curBlock = Await GetLastBlockAsync().ConfigureAwait(False)
            Dim res = New BlockchainDetail With
            {
                .Network = "TRX",
                .amount = tx.Amount,
                .blockNum = tx.BlockNum,
                .coinCode = coin.CoinCode,
                .ContractAddress = coin.ContractAddress,
                .From = tx.FromAddress,
                .To = tx.ToAddress,
                .txID = tx.TxId,
                .gasUsed = tx.Fee
            }
            If res.blockNum > 0 AndAlso curBlock >= tx.BlockNum Then
                res.Confirmations = CULng(curBlock) - tx.BlockNum
            End If
            If res.Confirmations > GetReliableConfirmationCount() Then
                res.ConfirmStatus = ConfirmationStatus.Confirmed
            ElseIf res.Confirmations > 0 Then
                res.ConfirmStatus = ConfirmationStatus.AwaitingMoreConfirmations
            ElseIf tx.ContractResult <> "SUCCESS" Then
                res.ConfirmStatus = ConfirmationStatus.Failed
            Else
                res.ConfirmStatus = ConfirmationStatus.NotConfirmed
            End If

            Return res
        End Function

        Public Async Function AdjustGasPriceAsync(TE As TransferEvent, privateKey As String, signerKey As String, coin As CryptoCoin, Optional maxGasSpeed As String = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent) Implements IBlockchainAccess.AdjustGasPriceAsync
            Return Nothing
        End Function

        Public Function GetWalletAddress(pk As String, coin As CryptoCoin) As Task(Of String) Implements IBlockchainAccess.GetWalletAddress
            Dim w = GetWallet(pk)
            Return Task.FromResult(w.Address)
        End Function

        Public Async Function GetAllTransactionsAsync(addressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetAllTransactionsAsync
            If coins.Count = 0 Then Return New List(Of TransferEvent)()

            If endBlock = 0 OrElse endBlock = ULong.MaxValue Then
                endBlock = CULng(Await GetLastBlockAsync().ConfigureAwait(False))
            End If

            Dim transferEvents = New List(Of TransferEvent)()

            Dim contractAddresses = coins.Select(Function(x) x.ContractAddress) _
                .Where(Function(x) Not String.IsNullOrEmpty(x)) _
                .Distinct() _
                .ToArray()

            Dim txs = Await _txLoader.GetTransactions(addressList.ToArray(), contractAddresses, startBlock, endBlock).ConfigureAwait(False)
            Dim res = New List(Of TransferEvent)()
            For Each tx In txs
                Dim te = ConvertTxToTransferEvent(coins, tx)
                If te Is Nothing Then Continue For
                res.Add(te)
            Next
            Return res
        End Function

        Private Function ConvertTxToTransferEvent(coins As List(Of CryptoCoin), tx As TxLogInfo) As TransferEvent
            Dim coin = coins.Where(Function(x) x.ContractAddress = tx.ContractAddress).FirstOrDefault()
            If coin Is Nothing Then Return Nothing

            Dim te = New TransferEvent(coin, tx.TxId)
            te.Amount = tx.Amount
            te.BlockNumber = tx.BlockNum
            te.BlockDate = tx.Timestamp.ToLocalTime()
            te.From = tx.FromAddress
            te.To = tx.ToAddress
            Return te
        End Function

        Private Function RemoveHexPrefix(str As String) As String
            If String.IsNullOrEmpty(str) Then Return str

            If str.IndexOf("0x", StringComparison.OrdinalIgnoreCase) = 0 Then str = str.Substring(2)
            Return str
        End Function

        Private Function EnsureHexPrefix(str As String) As String
            If String.IsNullOrEmpty(str) Then Return str

            If str.IndexOf("0x", StringComparison.OrdinalIgnoreCase) <> 0 Then str = "0x" & str
            Return str
        End Function

        Public Async Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger)) Implements IBlockchainAccess.GetFeeRates
            Dim cps = Await Core.Executor.ExecuteWithRetryAsync(Function() _wallet.GetChainParameters(), 5).ConfigureAwait(False)
            _feePerEnergy = cps.ChainParameter.First(Function(x) x.Key = "getEnergyFee").Value

            Dim output = New Dictionary(Of String, BigInteger)
            output.Add("recommended", New BigInteger(_feePerEnergy))
            output.Add("safeLow", New BigInteger(_feePerEnergy))
            output.Add("average", New BigInteger(_feePerEnergy))
            output.Add("fast", New BigInteger(_feePerEnergy))
            output.Add("fastest", New BigInteger(_feePerEnergy))

            Return output
        End Function

        Public Function GetRecommendedFeeRates() As IDictionary(Of String, Decimal) Implements IBlockchainAccess.GetRecommendedFeeRates
            Return _recommendedFeeRate
        End Function

        Public Function GetGasMultiplier(coinCode As String) As Decimal Implements IBlockchainAccess.GetGasMultiplier
            Dim cc = coinCode.ToLower()
            ' we need 31895 of energy for USDT transfer. each energy costs _feePerEnergy TRX base units (0.000420 TRX)
            If cc = "usdt" Then
                Return 31895
            Else
                ' we need ~ 275 bandwidth. 1 bandwidth = 0.001 trx = 1000 SUN
                ' so when we 1/280*275*1000
                ' for GasPrice we get 280 * (1/280)*275*1000=275000 = 0.275 TRX
                Return 1 / _feePerEnergy * 275 * 1000
            End If
        End Function

        Private Function EstimateTransfer(coinCode As String) As Decimal
            Return GetGasMultiplier(coinCode) * _feePerEnergy
        End Function

        Private Function GetFeeRateByKey(feeRate As String) As Decimal
            Dim feeRateKey = feeRate
            If String.IsNullOrEmpty(feeRateKey) Then
                feeRateKey = "average"
            End If
            If feeRateKey.ToLower.StartsWith("special") = False AndAlso feeRateKey.ToLower.EndsWith("TRX") = False Then
                feeRateKey &= "TRX"
            End If
            If Not _recommendedFeeRate.ContainsKey(feeRateKey) Then
                feeRateKey = $"averageTRX"
            End If
            Dim rate As Decimal = 0
            Return _recommendedFeeRate(feeRateKey)
        End Function

        Public Async Function FindStartBlock(dt As Date, zero As BigInteger) As Task(Of BigInteger) Implements IBlockchainAccess.FindStartBlock
            Dim result As BigInteger = Await GetLastBlockAsync()

            Dim diff = Date.UtcNow - dt
            While Math.Abs(diff.TotalSeconds) > consensusPeriodSeconds
                Dim blocksInPeriod = CInt(diff.TotalSeconds / consensusPeriodSeconds)
                result = result - blocksInPeriod
                Dim currentBlockDate = Await GetBlockTimestamp(result)
                diff = currentBlockDate - dt
                If Math.Abs(diff.TotalSeconds) <= consensusPeriodSeconds AndAlso currentBlockDate < dt Then
                    result += 1
                End If
            End While

            Return result
        End Function

        Public Function NormalizeToAddress(toAddress As String, toCoin As CryptoCoin) As String Implements IBlockchainAccess.NormalizeToAddress
            Return toAddress
        End Function

        Public Function GetDefaultSpeed() As String Implements IBlockchainAccess.GetDefaultSpeed
            Return "average"
        End Function

        Public Async Function GetBlockTransactionsAsync(coins As List(Of CryptoCoin), startBlock As ULong, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetBlockTransactionsAsync
            If coins.Count = 0 Then Return New List(Of TransferEvent)()

            If endBlock = 0 OrElse endBlock = ULong.MaxValue Then
                endBlock = CULng(Await GetLastBlockAsync().ConfigureAwait(False))
            End If

            Dim transferEvents = New List(Of TransferEvent)()

            Dim contractAddresses = coins.Select(Function(x) x.ContractAddress) _
                .Where(Function(x) Not String.IsNullOrEmpty(x)) _
                .Distinct() _
                .ToArray()

            Dim txs = Await _txLoader.GetTransactionsWithoutCache(contractAddresses, startBlock, endBlock).ConfigureAwait(False)
            Dim res = New List(Of TransferEvent)()
            For Each tx In txs
                Dim te = ConvertTxToTransferEvent(coins, tx)
                If te Is Nothing Then Continue For
                res.Add(te)
            Next
            Return res
        End Function

        Public Function GetAdjustInterval() As TimeSpan Implements IBlockchainAccess.GetAdjustInterval
            Return TimeSpan.FromMinutes(2)
        End Function

        Public Function GetActiveWalletsAsync(incomingAddresses As List(Of String), startblock As BigInteger, endBlock As BigInteger) As Task(Of List(Of String)) Implements IBlockchainAccess.GetActiveWalletsAsync
            Throw New NotImplementedException()
        End Function

        Public Function GetReliableConfirmationCount() As Integer Implements IBlockchainAccess.GetReliableConfirmationCount
            Return 20
        End Function

        Public Function SignTransaction(coin As CryptoCoin, privateKey As String, te As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SignTransaction
            Throw New NotImplementedException()
        End Function

        Public Function GetWaitAdjustCancelled() As Boolean Implements IBlockchainAccess.GetWaitAdjustCancelled
            Return True
        End Function

        Public Async Function IsContractAddress(address As String) As Task(Of Boolean) Implements IIsContractAddress.IsContractAddress
            Return Await _wallet.IsContract(address).ConfigureAwait(False)
        End Function

        Public Async Function GetWalletTransactionsAsync(walletAddress As String, coins As List(Of CryptoCoin)) As Task(Of WalletDetails) Implements IGetWalletTransactions.GetWalletTransactionsAsync
            Dim trsDatas = New List(Of AddressInfoDto)
            Dim maxTrsxCnt = 100
            Dim processedContracts As New HashSet(Of String)

            Dim trxCountIn = 0, trxCountOut = 0

            For Each coin In coins
                Dim addrTrxs As New List(Of TxLogInfo)
                If String.IsNullOrWhiteSpace(coin.ContractAddress) Then
                    Dim curAddrTrxs = Await _wallet.GetNativeTransactionsByWallet(walletAddress, maxTrsxCnt).ConfigureAwait(False)
                    addrTrxs.AddRange(curAddrTrxs)
                    If addrTrxs.Count >= maxTrsxCnt Then
                        curAddrTrxs = Await _wallet.GetNativeTransactionsByWallet(walletAddress, 1, True).ConfigureAwait(False)
                        addrTrxs.AddRange(curAddrTrxs)
                    End If
                ElseIf Not processedContracts.Contains(coin.ContractAddress) Then
                    Dim curAddrTrxs = Await _wallet.GetTRC20TransactionsByWallet(walletAddress, coin.ContractAddress, maxTrsxCnt).ConfigureAwait(False)
                    processedContracts.Add(coin.ContractAddress)
                    addrTrxs.AddRange(curAddrTrxs)
                    If addrTrxs.Count >= maxTrsxCnt Then
                        curAddrTrxs = Await _wallet.GetTRC20TransactionsByWallet(walletAddress, coin.ContractAddress, 1, True).ConfigureAwait(False)
                        addrTrxs.AddRange(curAddrTrxs)
                    End If
                End If

                Dim firstIn As TxDataDto = Nothing
                Dim firstOut As TxDataDto = Nothing
                Dim lastIn As TxDataDto = Nothing
                Dim lastOut As TxDataDto = Nothing

                Dim lastTsx As New List(Of TxDataDto)

                For i As Integer = 0 To addrTrxs.Count - 1
                    Dim txData = addrTrxs(i)
                    Dim curTx = TxResDtoToTxDataDto(txData)
                    If String.Equals(walletAddress, txData.ToAddress, StringComparison.OrdinalIgnoreCase) Then ' is income
                        trxCountIn += 1
                        If If(firstIn?.date, Date.MaxValue) > txData.Timestamp Then
                            firstIn = curTx
                        End If
                        If If(lastIn?.date, Date.MinValue) < txData.Timestamp Then
                            lastIn = curTx
                        End If
                        curTx.isIncoming = True
                        lastTsx.Add(curTx)
                    Else
                        trxCountOut += 1
                        If If(firstOut?.date, Date.MaxValue) > txData.Timestamp Then
                            firstOut = curTx
                        End If
                        If If(lastOut?.date, Date.MinValue) < txData.Timestamp Then
                            lastOut = curTx
                        End If
                        curTx.isIncoming = False
                        lastTsx.Add(curTx)
                    End If
                Next

                lastTsx = lastTsx.OrderByDescending(Function(x) x.date).Take(10).ToList()

                trsDatas.Add(New AddressInfoDto() With {
                        .balance = New Balance With {.balance = Await GetBalanceAsync(walletAddress, coin).ConfigureAwait(False)},
                        .firstTxIn = firstIn,
                        .firstTxOut = firstOut,
                        .lastTxIn = lastIn,
                        .lastTxOut = lastOut,
                        .transactionsCount = addrTrxs.Count,
                        .txsInCount = trxCountIn,
                        .txsOutCount = trxCountOut,
                        .coin = coin,
                        .LastTransactions = lastTsx
                    })
            Next

            Dim explorerUrl = $"https://tronscan.org/#/address/{walletAddress}"
            Return New WalletDetails(trsDatas, explorerUrl)
        End Function

        Private Function TxResDtoToTxDataDto(txResDto As TxLogInfo) As TxDataDto
            Return New TxDataDto With {.[date] = txResDto.Timestamp, .txid = txResDto.TxId, .blockHeight = txResDto.BlockNum, .amount = txResDto.Amount}
        End Function

        Public Async Function GetBlockInfo(blockNum As BigInteger, blockHash As String) As Task(Of BlockInfo) Implements IGetBlockInfo.GetBlockInfo
            Dim bi As Tron.Api.Model.BlockInfo
            If Not String.IsNullOrEmpty(blockHash) Then
                bi = Await GlobalStaffingCrypto.Core.Executor.ExecuteWithRetryAsync(Function() _apiClient.GetBlockByHash(blockHash), 3).ConfigureAwait(False)
            Else
                bi = Await GlobalStaffingCrypto.Core.Executor.ExecuteWithRetryAsync(Function() _apiClient.GetBlockByNum(CULng(blockNum)), 3).ConfigureAwait(False)
            End If
            If bi Is Nothing Then Throw New ApplicationException($"Block {If(blockHash, blockNum.ToString())} not found")

            Return New BlockInfo With {
                .BlockDate = bi.block_header.raw_data.timestamp.ToLocalTime(),
                .BlockHash = bi.blockID,
                .BlockNum = bi.block_header.raw_data.number,
                .ParentBlockHashes = {bi.block_header.raw_data.parentHash}.ToList
                }
        End Function
    End Class
End Namespace