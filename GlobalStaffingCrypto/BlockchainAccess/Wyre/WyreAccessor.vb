Option Strict On

Imports System.Numerics
Imports System.Threading
Imports GlobalStaffingCrypto.BlockchainAccess.Model
Imports GlobalStaffingCrypto.BlockchainAccess.Wyre.Model
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffingCrypto.Models
Imports GlobalStaffingCrypto.Services
Imports GlobalStaffingCrypto.Utils
Imports WyreApi

Namespace BlockchainAccess.Wyre
    Public Class WyreAccessor
        Implements IBlockchainAccess


        Private walletService As IWyreWalletService
        Private apiClient As ApiClient
        Private rateLimiter As SemaphoreSlim = New SemaphoreSlim(5, 5)
        Private _recommendedFeeRate As Dictionary(Of String, Decimal) = New Dictionary(Of String, Decimal)
        Private _txLoader As WyreTxLoader
        Private _allWalletsBySrn As Dictionary(Of String, CustomerCryptoWalletInfo)
        Private _allWalletsBySrnLoadDate As DateTime

        Public Sub New(walletService As IWyreWalletService, apiClient As WyreApi.ApiClient)
            Me.apiClient = apiClient
            Me.walletService = walletService
            _txLoader = New WyreTxLoader(apiClient)
            InitFeeRates()
        End Sub

        Private Sub Log(text As String)
            Try
                IO.File.AppendAllText($"c:\log\WyreAccessor-{DateTime.Now:yyyy-MM-dd}.txt", Now & vbTab & text & vbCrLf)
            Catch

            End Try
        End Sub

        Public Async Function GetTransactionByHash(coin As CryptoCoin, txID As String) As Task(Of TransferEvent) Implements IBlockchainAccess.GetTransactionByHash
            Dim t = Await apiClient.GetTransferByCustomId(txID).ConfigureAwait(False)

            Dim te = New TransferEvent(coin, txID) With
            {
                .Amount = t.SourceAmount,
                .From = t.Source,
                .[To] = t.Dest,
                .BlockDate = If(t.ClosedAt, t.CreatedAt).ToLocalTime()
            }
            Return te
        End Function

        Public Function GetBlockTimestamp(blockNumber As BigInteger) As Task(Of Date) Implements IBlockchainAccess.GetBlockTimestamp
            Dim ts = TimeHelper.ConvertFromUnixTime(CLng(blockNumber))
            Return Task.FromResult(ts)
        End Function

        Public Function GetLastBlockAsync() As Task(Of BigInteger) Implements IBlockchainAccess.GetLastBlockAsync
            Dim ts = TimeHelper.ConvertToUnixTime(DateTime.UtcNow)
            Return Task.FromResult(New BigInteger(ts))
        End Function

        Public Async Function SendTransaction(privateKey As String, te As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SendTransaction
            Dim req = ObjectMapper.RestoreFromString(Of WyreApi.Model.TransferRequest)(te.RawTx)

            Await apiClient.ConfirmTransfer(te.TxID).ConfigureAwait(False)

            'Dim r = Await apiClient.Transfer(req).ConfigureAwait(False)
            'te.TxID = r.Id
            Return te
        End Function

        Public Async Function PrepareSendAsync(fromAddress As String, privateKey As String, signerKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, possibleTxID As String, Optional Nonce As BigInteger? = Nothing, Optional gasLimit As BigInteger? = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent) Implements IBlockchainAccess.PrepareSendAsync
            Dim w = Await walletService.FindWalletByAddress(fromAddress).ConfigureAwait(False)

            Dim clientTxId = If(Not String.IsNullOrEmpty(possibleTxID), possibleTxID, Guid.NewGuid().ToString())
            Dim amountNormalized = amount / CDec(Math.Pow(10, coin.Decimals))

            'set AutoConfirm=false. anc call ConfirmTransfer in SendTransaction
            'this is done to create TxID
            Dim req = New WyreApi.Model.TransferRequest With
            {
                .CustomId = clientTxId,
                .Source = w.WalletData.Srn,
                .SourceCurrency = coin.CoinCode,
                .DestAmount = $"{amountNormalized}",
                .Dest = toAddress,
                .DestCurrency = coin.CoinCode,
                .AutoConfirm = False,
                .AmountIncludesFees = False
            }

            Dim tr = Await apiClient.Transfer(req).ConfigureAwait(False)

            Dim rawTx = ObjectMapper.Stringify(req)
            Dim te = New TransferEvent(coin, clientTxId) With
            {
                .Amount = amount,
                .From = w.WalletData.Srn,
                .To = toAddress,
                .RawTx = rawTx,
                .TxID = tr.Id,
                .SignStatus = eSignTransactionStatus.FullSigned
            }

            Return te
        End Function

        Public Async Function GetBalanceAsync(address As String, coin As CryptoCoin, Optional blockNumber As ULong = 0) As Task(Of BigInteger) Implements IBlockchainAccess.GetBalanceAsync
            Dim w = Await walletService.FindWalletByAddress(address).ConfigureAwait(False)
            Dim r = Await apiClient.GetWallet(w.WalletData.Id).ConfigureAwait(False)
            Dim balance = 0D
            r.TotalBalances.TryGetValue(coin.CoinCode, balance)

            Return New BigInteger(balance * CDec(Math.Pow(10, coin.Decimals)))
        End Function

        Public Async Function GetTransactionStatusAsync(TE As TransferEvent, pk As String, coin As CryptoCoin, Optional ConfirmationsNeeded As Integer = -1) As Task(Of Crypto.TransactionStatusResult) Implements IBlockchainAccess.GetTransactionStatusAsync
            Dim tx As WyreApi.Model.TransferResponse
            If TE.TxID.StartsWith("TF_") Then
                tx = Await apiClient.GetTransfer(TE.TxID).ConfigureAwait(False)
            Else
                tx = Await apiClient.GetTransferByCustomId(TE.TxID).ConfigureAwait(False)
            End If
            If tx Is Nothing Then Return New Crypto.TransactionStatusResult(TransactionStatus.Unknown, 0, 0, "tx not found")

            Return New Crypto.TransactionStatusResult(ParseTransferStatus(tx.Status), ConfirmationsNeeded)
        End Function

        Public Function GetEstimateTransactionFeeAsync(privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, speed As String) As Task(Of BigInteger) Implements IBlockchainAccess.GetEstimateTransactionFeeAsync
            Throw New NotImplementedException()
        End Function

        Public Async Function CreateWallet(coin As CryptoCoin, name As String) As Task(Of NewWallet)
            Dim w = Await apiClient.CreateWallet(New WyreApi.Model.CreateWalletRequest With {.Type = "DEFAULT", .Name = name}).ConfigureAwait(False)
            Dim wi = New WalletInfo With {.Id = w.Id, .Srn = w.Srn}
            Dim address = w.DepositAddresses.First(Function(x) String.Compare(x.Key, coin.CoinCode, True) = 0)
            Dim res = New NewWallet With {.network = address.Key, .walletData = Models.ObjectMapper.Stringify(wi), .address = address.Value}
            Return res
        End Function

        Public Async Function CreateWallets(coin As CryptoCoin, name As String) As Task(Of List(Of NewWallet)) Implements IBlockchainAccess.CreateWallets
            Dim w = Await apiClient.CreateWallet(New WyreApi.Model.CreateWalletRequest With {.Type = "DEFAULT", .Name = name}).ConfigureAwait(False)
            Dim wi = New WalletInfo With {.Id = w.Id, .Srn = w.Srn}

            Dim res = New List(Of NewWallet)()
            For Each a In w.DepositAddresses
                res.Add(New NewWallet With {.network = a.Key, .address = a.Value, .walletData = Models.ObjectMapper.Stringify(wi)})
            Next
            Return res
        End Function

        Public Async Function GetTransactionDetailsAsync(txID As String, coin As CryptoCoin) As Task(Of BlockchainDetail) Implements IBlockchainAccess.GetTransactionDetailsAsync
            Dim tx As WyreApi.Model.TransferResponse
            If txID.StartsWith("TF_") OrElse txID.StartsWith("TR_") Then
                tx = Await apiClient.GetTransfer(txID).ConfigureAwait(False)
            Else
                tx = Await apiClient.GetTransferByCustomId(txID).ConfigureAwait(False)
            End If
            If tx Is Nothing Then Return Nothing

            Dim network = GetNetworkFromAddress(tx.Source)
            If tx.Send Then network = GetNetworkFromAddress(tx.Dest)

            Dim res = New BlockchainDetail With
            {
                .Network = network,
                .amount = New BigInteger(tx.SourceAmount * CDec(Math.Pow(10, coin.Decimals))),
                .blockNum = TimeHelper.ConvertToUnixTime(tx.CreatedAt),
                .coinCode = coin.CoinCode,
                .ContractAddress = coin.ContractAddress,
                .From = StripAddressPrefix(Await TryResolveAddressBySrn(tx.Source, tx.SourceCurrency).ConfigureAwait(False)),
                .To = StripAddressPrefix(Await TryResolveAddressBySrn(tx.Dest, tx.DestCurrency).ConfigureAwait(False)),
                .txID = If(tx.CustomId, tx.Id),
                .gasUsed = New BigInteger(tx.TotalFees * CDec(Math.Pow(10, coin.Decimals))),
                .GasCoinCode = coin.CoinCode
            }

            If tx.Status = "COMPLETED" Then
                res.Confirmations = 100
                res.ConfirmStatus = ConfirmationStatus.Confirmed
            ElseIf tx.Status = "PENDING" Then
                res.ConfirmStatus = ConfirmationStatus.AwaitingMoreConfirmations
            Else
                res.ConfirmStatus = ConfirmationStatus.Failed
            End If

            Return res
        End Function

        Private Async Function TryResolveAddressBySrn(srn As String, coinCode As String) As Task(Of String)
            If Not srn.StartsWith("account:") AndAlso Not srn.StartsWith("wallet:") Then Return srn

            If _allWalletsBySrn Is Nothing OrElse _allWalletsBySrnLoadDate.AddMinutes(15) < DateTime.Now Then
                Await LoadAllWalletsBySrn().ConfigureAwait(False)
            End If

            Dim cwi = FindCustomerWalletInfoBySrn(srn, coinCode)

            'Dim cwi = Await walletService.FindWalletByAddress(srn, coinCode).ConfigureAwait(False)
            Return If(cwi IsNot Nothing, cwi.Address, srn)
        End Function

        Private Function FindCustomerWalletInfoBySrn(srn As String, coinCode As String) As CustomerCryptoWalletInfo
            Dim key = BuildWalletKey(srn, coinCode)
            Dim cwi As CustomerCryptoWalletInfo = Nothing
            _allWalletsBySrn.TryGetValue(key, cwi)
            Return cwi
        End Function

        Public Function AdjustGasPriceAsync(TE As TransferEvent, privateKey As String, signerKey As String, coin As CryptoCoin, Optional maxGasSpeed As String = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent) Implements IBlockchainAccess.AdjustGasPriceAsync
            Throw New NotImplementedException()
        End Function

        Public Function PopulateCoinDecimalsAsync(coin As CryptoCoin) As Task Implements IBlockchainAccess.PopulateCoinDecimalsAsync
            Throw New NotImplementedException()
        End Function

        Public Async Function GetWalletAddress(pk As String, coin As CryptoCoin) As Task(Of String) Implements IBlockchainAccess.GetWalletAddress
            Throw New NotImplementedException()
            'Dim wi = ObjectMapper.RestoreFromString(Of WalletInfo)(pk)
            'Dim w = Await apiClient.GetAccount(wi.Srn).ConfigureAwait(False)
            'Dim address = w.DepositAddresses.First(Function(x) String.Compare(x.Key, coin.CoinCode, True) = 0).Value
            'Return address
        End Function

        Public Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetNewTransactionsAsync
            Throw New NotImplementedException()
        End Function

        Public Function IsValidCoin(coin As CryptoCoin) As Boolean Implements IBlockchainAccess.IsValidCoin
            Return coin.isWyreBlockchain()
        End Function

        Private Async Function GetAllWalletInfos(addressList As List(Of String)) As Task(Of Dictionary(Of String, CustomerCryptoWalletInfo))
            Dim res = New Dictionary(Of String, CustomerCryptoWalletInfo)()
            For Each a In addressList
                Dim w = Await walletService.FindWalletByAddress(a).ConfigureAwait(False)
                If w IsNot Nothing Then
                    res(a) = w
                End If
            Next
            Return res
        End Function

        Private Function BuildWalletKey(srn As String, coinCode As String) As String
            Return $"{srn.ToLower()}-{coinCode.ToLower()}"
        End Function

        Private Function GetCurrentTxWallets(t As WyreApi.Model.TransferResponse) As List(Of CustomerCryptoWalletInfo)
            Dim res = New List(Of CustomerCryptoWalletInfo)()

            Dim cwi = FindCustomerWalletInfoBySrn(t.Source, t.SourceCurrency)
            If cwi IsNot Nothing Then res.Add(cwi)

            cwi = FindCustomerWalletInfoBySrn(t.Dest, t.DestCurrency)
            If cwi IsNot Nothing Then res.Add(cwi)

            Return res
        End Function

        Private Async Function LoadAllWalletsBySrn() As Task
            _allWalletsBySrn = Await walletService.GetAllBySrn().ConfigureAwait(False)
            _allWalletsBySrnLoadDate = DateTime.Now
        End Function

        Public Async Function GetBlockTransactionsAsync(coins As List(Of CryptoCoin), startBlock As ULong, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetBlockTransactionsAsync
            Dim dt1 = TimeHelper.ConvertFromUnixTime(CLng(startBlock))
            'if we already have startBlock, do not load more than 3 days back
            'this is done to speedup process. since we can't get transactions for addresses, we always load all txs
            'and we dont have an easy way to filter by address
            If startBlock > 10 AndAlso (DateTime.Now - dt1).TotalHours > 240 Then startBlock = CULng(TimeHelper.ConvertToUnixTime(DateTime.Now.AddHours(-240)))

            Dim allTransfers = Await _txLoader.GetTransactions(startBlock, endBlock).ConfigureAwait(False)

            'remove coins that are not in coins list
            allTransfers.RemoveAll(Function(x) Not coins.Any(Function(y) String.Compare(x.DestCurrency, y.CoinCode, True) = 0) AndAlso
                                           Not coins.Any(Function(y) String.Compare(x.SourceCurrency, y.CoinCode, True) = 0))
            allTransfers.RemoveAll(Function(x) x.Status <> "COMPLETED")
            Dim res = New List(Of TransferEvent)()

            If Not allTransfers.Any() Then Return res

            'now we iterate all transfers and ADDRESSES
            'this is because internal transfers are not "INCOMING" or "OUTGOING", they are "TRANSFER"
            'so we need to create 1 INCOMING and/or 1 OUTGOING te

            Await LoadAllWalletsBySrn().ConfigureAwait(False)

            For Each t In allTransfers
                Dim usedWallet = New HashSet(Of String)()
                Dim currentTxWallets = GetCurrentTxWallets(t)

                For Each w In currentTxWallets

                    If usedWallet.Contains(w.WalletData.Srn) Then Continue For

                    'IMPORTANT!!!!
                    'we start using wyre's Id for TxId as of 2202-11-10
                    'NEVER remove this condition or we get TX duplicates for old txs
                    Dim txId = If(t.CreatedAt >= New DateTime(2022, 11, 10), t.Id, If(t.BlockchainTxId, t.Id))
                    Dim te = New TransferEvent With {.TxID = txId, .BlockchainTxId = t.BlockchainTxId}

                    te.To = StripAddressPrefix(t.Dest)
                    te.From = StripAddressPrefix(t.Source)
                    te.BlockNumber = TimeHelper.ConvertToUnixTime(If(t.ClosedAt, t.CreatedAt))
                    te.BlockDate = If(t.ClosedAt, t.CreatedAt).ToLocalTime()
                    If t.Source = w.WalletData.Srn Then
                        te.Direction = eTransferEventDirection.Outgoing
                    Else
                        te.Direction = eTransferEventDirection.Incoming
                    End If

                    If te.Direction = eTransferEventDirection.Incoming Then
                        te.Coin = coins.First(Function(x) String.Compare(x.CoinCode, t.DestCurrency, True) = 0)
                        te.Amount = t.DestAmount * CDec(Math.Pow(10, te.Coin.Decimals))
                    Else
                        te.Coin = coins.First(Function(x) String.Compare(x.CoinCode, t.SourceCurrency, True) = 0)
                        te.Amount = t.SourceAmount * CDec(Math.Pow(10, te.Coin.Decimals))
                    End If

                    If te.Direction = eTransferEventDirection.Incoming Then
                        'Dim w2 = Await walletService.FindWalletByAddress(a, t.DestCurrency).ConfigureAwait(False)
                        Dim w2 = currentTxWallets.FirstOrDefault(Function(x) String.Compare(x.WalletData.Srn, t.Dest, True) = 0 AndAlso String.Compare(x.CoinCode, t.DestCurrency, True) = 0)
                        If w2 Is Nothing Then Continue For
                        te.To = w2.Address
                    End If

                    res.Add(te)
                    usedWallet.Add(w.WalletData.Srn)
                Next
            Next
            If res.Any() Then
                Dim txsStr = String.Join(";", res.Select(Function(x) $"{x.TxID}, {x.Amount}"))
                Log("Processing: " & txsStr)
            End If
            Return res.OrderBy(Function(x) x.BlockNumber).ToList()
        End Function

        Public Async Function GetAllTransactionsAsync(addressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetAllTransactionsAsync
            Dim dt1 = TimeHelper.ConvertFromUnixTime(CLng(startBlock))
            'if we already have startBlock, do not load more than 3 days back
            'this is done to speedup process. since we can't get transactions for addresses, we always load all txs
            'and we dont have an easy way to filter by address
            If startBlock >= 10 AndAlso (DateTime.Now - dt1).TotalHours > 72 Then startBlock = CULng(TimeHelper.ConvertToUnixTime(DateTime.Now.AddHours(-72)))

            Dim allTransfers = Await _txLoader.GetTransactions(startBlock, endBlock).ConfigureAwait(False)

            'remove coins that are not in coins list
            allTransfers.RemoveAll(Function(x) Not coins.Any(Function(y) String.Compare(x.DestCurrency, y.CoinCode, True) = 0) AndAlso
                                           Not coins.Any(Function(y) String.Compare(x.SourceCurrency, y.CoinCode, True) = 0))
            allTransfers.RemoveAll(Function(x) x.Status <> "COMPLETED")
            Dim res = New List(Of TransferEvent)()

            If Not allTransfers.Any() Then Return res

            'now we iterate all transfers and ADDRESSES
            'this is because internal transfers are not "INCOMING" or "OUTGOING", they are "TRANSFER"
            'so we need to create 1 INCOMING and/or 1 OUTGOING te
            Dim tmpAddrList = addressList.Select(Function(x) x.ToLower()).Distinct().ToList()

            'this Is Not necessary, but should speedup
            'Dim allAddresses = Await walletService.GetAllSrnsByAddress().ConfigureAwait(False)
            'Dim walletsIds = New HashSet(Of String)
            'For Each a In tmpAddrList
            '    Dim strId As String = Nothing
            '    If allAddresses.TryGetValue(a, strId) Then walletsIds.Add(strId)
            'Next
            'allTransfers.RemoveAll(Function(x) Not walletsIds.Contains(x.Source) AndAlso Not walletsIds.Contains(x.Dest))

            Dim dictCWI = Await GetAllWalletInfos(tmpAddrList).ConfigureAwait(False)

            For Each t In allTransfers
                'Dim coin = coins.First(Function(x) String.Compare(x.CoinCode, t.DestCurrency, True) = 0)
                Dim usedWallet = New HashSet(Of String)()

                For Each a In tmpAddrList
                    'Dim w = Await walletService.FindWalletByAddress(a).ConfigureAwait(False)
                    Dim w As CustomerCryptoWalletInfo = Nothing
                    dictCWI.TryGetValue(a, w)
                    Try
                        If w Is Nothing Then
                            Continue For
                        End If
                        If w.WalletData Is Nothing Then Continue For

                        'if transfer was done from/to some other (not "a" address) then ignore it
                        If t.Source <> w.WalletData.Srn AndAlso t.Dest <> w.WalletData.Srn Then Continue For
                    Catch ex As Exception
                        Dim strW = Newtonsoft.Json.JsonConvert.SerializeObject(w)
                        Throw
                    End Try

                    If usedWallet.Contains(w.WalletData.Srn) Then Continue For

                    'IMPORTANT!!!!
                    'we start using wyre's Id for TxId as of 2202-11-10
                    'NEVER remove this condition or we get TX duplicates for old txs
                    Dim txId = If(t.CreatedAt >= New DateTime(2022, 11, 10), t.Id, If(t.BlockchainTxId, t.Id))
                    Dim te = New TransferEvent With {.TxID = txId, .BlockchainTxId = t.BlockchainTxId}

                    te.To = StripAddressPrefix(t.Dest)
                    te.From = StripAddressPrefix(t.Source)
                    te.BlockNumber = TimeHelper.ConvertToUnixTime(If(t.ClosedAt, t.CreatedAt))
                    te.BlockDate = If(t.ClosedAt, t.CreatedAt).ToLocalTime()
                    If t.Source = w.WalletData.Srn Then
                        te.Direction = eTransferEventDirection.Outgoing
                    Else
                        te.Direction = eTransferEventDirection.Incoming
                    End If

                    If te.Direction = eTransferEventDirection.Incoming Then
                        te.Coin = coins.First(Function(x) String.Compare(x.CoinCode, t.DestCurrency, True) = 0)
                        te.Amount = t.DestAmount * CDec(Math.Pow(10, te.Coin.Decimals))
                    Else
                        te.Coin = coins.First(Function(x) String.Compare(x.CoinCode, t.SourceCurrency, True) = 0)
                        te.Amount = t.SourceAmount * CDec(Math.Pow(10, te.Coin.Decimals))
                    End If

                    If te.Direction = eTransferEventDirection.Incoming Then
                        w = Await walletService.FindWalletByAddress(a, t.DestCurrency).ConfigureAwait(False)
                        If w Is Nothing OrElse t.DestCurrency.ToLower() <> w.CoinCode.ToLower() Then Continue For
                    End If

                    'te.Direction = If(t.Type = "INCOMING", eTransferEventDirection.Incoming, eTransferEventDirection.Outgoing)
                    If te.Direction = eTransferEventDirection.Incoming Then
                        te.To = w.Address
                    End If

                    res.Add(te)
                    usedWallet.Add(w.WalletData.Srn)
                Next
            Next

            res = res.OrderBy(Function(x) x.BlockNumber).ToList()
            If res.Any() Then
                Dim txsStr = String.Join(";", res.Select(Function(x) $"{x.TxID}, {x.Amount}"))
                Log("Processing: " & txsStr)
            End If
            Return res
        End Function

        Private Function StripAddressPrefix(address As String) As String
            Dim prefixes = New String() {"ethereum:", "bitcoin:"}
            For Each p In prefixes
                If address.StartsWith(p) Then address = address.Substring(p.Length)
            Next
            Return address
        End Function

        Public Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger)) Implements IBlockchainAccess.GetFeeRates
            Throw New NotImplementedException()
        End Function

        Public Function GetRecommendedFeeRates() As IDictionary(Of String, Decimal) Implements IBlockchainAccess.GetRecommendedFeeRates
            Return _recommendedFeeRate
        End Function

        Public Function GetGasMultiplier(coinCode As String) As Decimal Implements IBlockchainAccess.GetGasMultiplier
            Throw New NotImplementedException()
        End Function

        Public Function FindStartBlock(dt As Date, zero As BigInteger) As Task(Of BigInteger) Implements IBlockchainAccess.FindStartBlock
            Return Task.FromResult(New BigInteger(10))
        End Function

        Public Function NormalizeToAddress(toAddress As String, toCoin As CryptoCoin) As String Implements IBlockchainAccess.NormalizeToAddress
            Return GetDestinationAddressPrefix(toCoin) + toAddress
        End Function

        Private Function ParseTransferStatus(status As String) As TransactionStatus
            Dim st = status.ToLower()
            If st = "completed" Then
                Return TransactionStatus.Completed
            ElseIf st = "confirmed" Then
                Return TransactionStatus.Completed
            ElseIf st = "pending" Then
                Return TransactionStatus.Processing
            ElseIf st = "failed" Then
                Return TransactionStatus.Cancelled
            Else
                Return TransactionStatus.Unknown
            End If
        End Function

        Private Function GetDestinationAddressPrefix(coin As CryptoCoin) As String
            If coin.isEthBlockchain() Then
                Return "ethereum:"
            ElseIf coin.isBtcBlockchain() Then
                Return "bitcoin:"
            Else
                Throw New ApplicationException($"Unsupported coin {coin.CoinCode}@{coin.Network}")
            End If
        End Function

        Private Function GetNetworkFromAddress(address As String) As String
            If address.ToLower().StartsWith("ethereum:") Then
                Return "ETH"
            ElseIf address.ToLower().StartsWith("bitcoin:") Then
                Return "BTC"
            Else
                Return "WYRE"
            End If
        End Function

        Public Function GetMasterAcc() As Task(Of WyreApi.Model.AccountInfo)
            Return apiClient.GetMasterAccount()
        End Function

        Public Function GetDefaultSpeed() As String Implements IBlockchainAccess.GetDefaultSpeed
            Return "average"
        End Function

        Private Sub InitFeeRates()
            Dim output = New Dictionary(Of String, Decimal)
            output.Add("recommended", 1)
            output.Add("safeLow", 1)
            output.Add("average", 1)
            output.Add("fast", 1)
            output.Add("fastest", 1)
            _recommendedFeeRate = output
        End Sub

        Public Function GetAdjustInterval() As TimeSpan Implements IBlockchainAccess.GetAdjustInterval
            Return TimeSpan.FromMinutes(30)
        End Function

        Public Function GetActiveWalletsAsync(incomingAddresses As List(Of String), startblock As BigInteger, endBlock As BigInteger) As Task(Of List(Of String)) Implements IBlockchainAccess.GetActiveWalletsAsync
            Throw New NotImplementedException()
        End Function

        Public Function GetReliableConfirmationCount() As Integer Implements IBlockchainAccess.GetReliableConfirmationCount
            Throw New NotImplementedException()
        End Function

        Public Function SignTransaction(coin As CryptoCoin, privateKey As String, te As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SignTransaction
            Throw New NotImplementedException()
        End Function

        Public Function GetWaitAdjustCancelled() As Boolean Implements IBlockchainAccess.GetWaitAdjustCancelled
            Return True
        End Function
    End Class
End Namespace
