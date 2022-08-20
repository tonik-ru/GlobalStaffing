Option Strict On

Imports System.Numerics
Imports System.Threading
Imports GlobalStaffingCrypto.BlockchainAccess.Model
Imports GlobalStaffingCrypto.BlockchainAccess.Wyre.Model
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffingCrypto.Models
Imports GlobalStaffingCrypto.Services
Imports WyreApi

Namespace BlockchainAccess.Wyre
    Public Class WyreAccessor
        Implements IBlockchainAccess

        Private walletService As IWyreWalletService
        Private apiClient As ApiClient
        Private rateLimiter As SemaphoreSlim = New SemaphoreSlim(5, 5)
        Private _recommendedFeeRate As Dictionary(Of String, Decimal) = New Dictionary(Of String, Decimal)

        Public Sub New(walletService As IWyreWalletService, apiClient As WyreApi.ApiClient)
            Me.apiClient = apiClient
            Me.walletService = walletService

            InitFeeRates()
        End Sub

        Private Sub Log(text As String)
            Try
                IO.File.AppendAllText("c:\log\WyreAccessor.txt", Now & vbTab & text & vbCrLf)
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
            Dim ts = ConvertFromUnixTime(CLng(blockNumber))
            Return Task.FromResult(ts)
        End Function

        Public Function GetLastBlockAsync() As Task(Of BigInteger) Implements IBlockchainAccess.GetLastBlockAsync
            Dim ts = ConvertToUnixTime(DateTime.UtcNow)
            Return Task.FromResult(New BigInteger(ts))
        End Function

        Public Async Function SendTransaction(privateKey As String, te As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SendTransaction
            Dim req = ObjectMapper.RestoreFromString(Of WyreApi.Model.TransferRequest)(te.RawTx)

            Dim r = Await apiClient.Transfer(req).ConfigureAwait(False)
            Return te
        End Function

        Public Async Function PrepareSendAsync(fromAddress As String, privateKey As String, signerKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, possibleTxID As String, Optional Nonce As BigInteger? = Nothing, Optional gasLimit As BigInteger? = Nothing) As Task(Of TransferEvent) Implements IBlockchainAccess.PrepareSendAsync
            Dim w = Await walletService.FindWalletByAddress(fromAddress).ConfigureAwait(False)

            Dim clientTxId = If(Not String.IsNullOrEmpty(possibleTxID), possibleTxID, Guid.NewGuid().ToString())
            Dim amountNormalized = amount / CDec(Math.Pow(10, coin.Decimals))

            Dim req = New WyreApi.Model.TransferRequest With
            {
                .CustomId = clientTxId,
                .Source = w.WalletData.Srn,
                .SourceCurrency = coin.CoinCode,
                .DestAmount = $"{amountNormalized}",
                .Dest = toAddress,
                .DestCurrency = coin.CoinCode,
                .AutoConfirm = True,
                .AmountIncludesFees = False
            }

            Dim rawTx = ObjectMapper.Stringify(req)
            Dim te = New TransferEvent(coin, clientTxId) With
            {
                .Amount = amount,
                .From = w.WalletData.Srn,
                .To = toAddress,
                .RawTx = rawTx,
                .TxID = clientTxId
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

        Public Async Function GetTransactionStatusAsync(TE As TransferEvent, pk As String, coin As CryptoCoin, Optional ConfirmationsNeeded As Integer = 7) As Task(Of TransactionStatus) Implements IBlockchainAccess.GetTransactionStatusAsync
            Dim tx As WyreApi.Model.TransferResponse
            If TE.TxID.StartsWith("TF_") Then
                tx = Await apiClient.GetTransfer(TE.TxID).ConfigureAwait(False)
            Else
                tx = Await apiClient.GetTransferByCustomId(TE.TxID).ConfigureAwait(False)
            End If
            If tx Is Nothing Then Return TransactionStatus.Unknown

            Return ParseTransferStatus(tx.Status)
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
            Dim tx = Await apiClient.GetTransferByCustomId(txID).ConfigureAwait(False)
            Dim network = GetNetworkFromAddress(tx.Source)
            If tx.Send Then network = GetNetworkFromAddress(tx.Dest)

            Dim res = New BlockchainDetail With
            {
                .Network = network,
                .amount = New BigInteger(tx.SourceAmount * CDec(Math.Pow(10, coin.Decimals))),
                .blockNum = ConvertToUnixTime(tx.CreatedAt),
                .coinCode = coin.CoinCode,
                .ContractAddress = coin.ContractAddress,
                .From = StripAddressPrefix(tx.Source),
                .To = StripAddressPrefix(tx.Dest),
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

        Public Async Function GetAllTransactionsAsync(addressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetAllTransactionsAsync
            Dim pageSize = 200
            Dim dt1 = ConvertFromUnixTime(CLng(startBlock))
            If startBlock > 0 AndAlso (DateTime.Now - dt1).TotalHours > 72 Then startBlock = CULng(ConvertToUnixTime(DateTime.Now.AddHours(-72)))
            Dim allTransfers = New List(Of WyreApi.Model.TransferResponse)()

            Using Await rateLimiter.UseWaitAsync().ConfigureAwait(False)

                Dim offset = 0
                While True
                    Dim response = Await apiClient.ListTransfers(pageSize, offset).ConfigureAwait(False)
                    If response.Data.Count = 0 Then Exit While

                    'just a safety trigger
                    If allTransfers.Any(Function(x) x.Id = response.Data.Last().Id) Then Exit While


                    Dim validTxs = response.Data.Where(Function(x) ConvertToUnixTime(If(x.ClosedAt, x.CreatedAt)) >= startBlock).ToList()
                    'validTxs = validTxs.Where(Function(x) (x.Type = "INCOMING" AndAlso getIncoming) OrElse (x.Type = "OUTGOING" AndAlso getOutgoing)).ToList()
                    'validTxs = validTxs.Where(Function(x) x.Type = "INCOMING" OrElse x.Type ="OUTGOING" OrElse x.Type="TRANSFER")

                    Dim oldestTransfer = response.Data.Last()
                    allTransfers.AddRange(validTxs)
                    If oldestTransfer.CreatedAt < startDate OrElse ConvertToUnixTime(If(oldestTransfer.ClosedAt, oldestTransfer.CreatedAt)) < startBlock Then
                        Exit While
                    End If

                    offset += response.Data.Count
                    If offset >= response.RecordsTotal Then Exit While

                    Exit While
                End While

                'remove coins that are not in coins list
                allTransfers.RemoveAll(Function(x) Not coins.Any(Function(y) String.Compare(x.DestCurrency, y.CoinCode, True) = 0) AndAlso
                                           Not coins.Any(Function(y) String.Compare(x.SourceCurrency, y.CoinCode, True) = 0))
                allTransfers.RemoveAll(Function(x) x.Status <> "COMPLETED")
                Dim res = New List(Of TransferEvent)()

                'now we iterate all transfers and ADDRESSES
                'this is because internal transfers are not "INCOMING" or "OUTGOING", they are "TRANSFER"
                'so we need to create 1 INCOMING and/or 1 OUTGOING te
                Dim tmpAddrList = addressList.Select(Function(x) x.ToLower()).Distinct().ToList()
                For Each t In allTransfers
                    'Dim coin = coins.First(Function(x) String.Compare(x.CoinCode, t.DestCurrency, True) = 0)
                    Dim usedWallet = New HashSet(Of String)()
                    For Each a In tmpAddrList
                        Dim w = Await walletService.FindWalletByAddress(a).ConfigureAwait(False)
                        Try
                            If w Is Nothing Then
                                Log($"w is nothing. Address: {a}")
                                Continue For
                            End If
                            If w.WalletData Is Nothing Then Continue For

                            If t.Source <> w.WalletData.Srn AndAlso t.Dest <> w.WalletData.Srn Then Continue For
                        Catch ex As Exception
                            Dim strW = Newtonsoft.Json.JsonConvert.SerializeObject(w)
                            Log($"Address: {a}, w: {strW}{vbCrLf}{vbTab}{ex}")
                            Throw
                        End Try

                        If usedWallet.Contains(w.WalletData.Srn) Then Continue For

                        Dim te = New TransferEvent With {.TxID = If(t.BlockchainTxId, t.Id)}
                        te.To = StripAddressPrefix(t.Dest)
                        te.From = StripAddressPrefix(t.Source)
                        te.BlockNumber = ConvertToUnixTime(If(t.ClosedAt, t.CreatedAt))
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
                Return res.OrderBy(Function(x) x.BlockNumber).ToList()
            End Using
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

        Private Function ConvertToUnixTime(dt As DateTime) As Long
            Return CLng((dt - New DateTime(1970, 1, 1)).TotalMilliseconds)
        End Function

        Private Function ConvertFromUnixTime(val As Long) As DateTime
            Return New DateTime(1970, 1, 1).AddMilliseconds(val)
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
    End Class
End Namespace
