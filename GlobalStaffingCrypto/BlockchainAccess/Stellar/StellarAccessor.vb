Option Strict On
Imports System.Globalization
Imports System.Numerics
Imports System.Threading
Imports GlobalStaffingCrypto.BlockchainAccess.Model
Imports GlobalStaffingCrypto.Core
Imports stellar_dotnet_sdk
Imports stellar_dotnet_sdk.requests
Imports stellar_dotnet_sdk.responses
Imports stellar_dotnet_sdk.responses.operations

Namespace BlockchainAccess.Stellar

    Public Class StellarAccessor
        Implements IBlockchainAccess

        Private stellarServer As Server

        Private stellarNetwork As Network

        Private lastBlock As Tuple(Of BigInteger, Date)

        Private semaphore As SemaphoreSlim = New SemaphoreSlim(5, 5)

        Private lastBlockSemaphore As SemaphoreSlim = New SemaphoreSlim(1, 1)

        Public Property CoinDecimals As Integer = 7

        Public Property RecordsPerPage As Integer = 200

        Public Property ConsensusPeriodSeconds As Integer = 5
        Private _recommendedFeeRate As Dictionary(Of String, Decimal) = New Dictionary(Of String, Decimal)


        Public Sub New(serverAddress As String, servertType As ServerType, Optional standaloneNetworkPassphrase As String = "")
            stellarServer = New Server(serverAddress)
            Dim networkPassphrase = standaloneNetworkPassphrase
            If servertType = ServerType.TestServer Then
                networkPassphrase = "Test SDF Network ; September 2015"
            ElseIf servertType = ServerType.PublicServer Then
                networkPassphrase = "Public Global Stellar Network ; September 2015"
            End If
            stellarNetwork = New Network(networkPassphrase)
            lastBlock = New Tuple(Of BigInteger, Date)(0, Date.UtcNow)
        End Sub

        Public Function ScaleUp(amount As Decimal, coin As CryptoCoin) As BigInteger
            Return Convert.ToUInt64(amount * (10 ^ coin.Decimals))
        End Function

        Public Function ScaleDown(amount As Decimal, coin As CryptoCoin) As Decimal
            Return CDec(CDec(amount) / (10 ^ coin.Decimals))
        End Function

        Private Function IsNativeCoin(coin As CryptoCoin) As Boolean
            Return String.IsNullOrEmpty(coin.ContractAddress)
        End Function

        Private Function IsStringEquals(first As String, second As String) As Boolean
            Return String.Compare(first, second, True) = 0
        End Function

        Private Function IsSameCoin(coin As CryptoCoin, assetCode As String, assetIssuer As String, assetType As String) As Boolean
            Return (IsNativeCoin(coin) AndAlso assetType = "native") OrElse (IsStringEquals(coin.CoinCode, assetCode) AndAlso IsStringEquals(coin.ContractAddress, assetIssuer))
        End Function

        Private Function FindCoin(coins As List(Of CryptoCoin), assetCode As String, assetIssuer As String, assetType As String) As CryptoCoin
            For Each coin In coins
                If IsSameCoin(coin, assetCode, assetIssuer, assetType) Then
                    Return coin
                End If
            Next

            Return Nothing
        End Function

        Private Function ParseAmount(amount As String) As Decimal
            Return Decimal.Parse(amount, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture)
        End Function

        Private Function ParseDate(dateString As String) As Date
            Return Date.Parse(dateString, New CultureInfo("en-US"), DateTimeStyles.AdjustToUniversal)
        End Function

        Public Async Function GetTransactionByHash(coin As CryptoCoin, txID As String) As Task(Of TransferEvent) Implements IBlockchainAccess.GetTransactionByHash
            Dim paymentOperationPages As page.Page(Of OperationResponse) = Nothing
            Try
                Await semaphore.WaitAsync()
                paymentOperationPages = Await stellarServer.Payments.ForTransaction(txID).Execute()
            Catch e As HttpResponseException
                If e.StatusCode <> 400 AndAlso e.StatusCode <> 404 Then ' 400 - txID has incorrect format, 404 - txID not found
                    Throw
                End If
            Finally
                semaphore.Release()
            End Try

            If paymentOperationPages IsNot Nothing Then
                For Each paymentOperationResponce In paymentOperationPages.Records
                    If paymentOperationResponce.TypeId = 1 Then
                        Dim paymentOperation = DirectCast(paymentOperationResponce, PaymentOperationResponse)
                        If IsSameCoin(coin, paymentOperation.AssetCode, paymentOperation.AssetIssuer, paymentOperation.AssetType) Then
                            Dim result = New TransferEvent(coin, txID)
                            Dim amount = ParseAmount(paymentOperation.Amount)
                            result.Amount = CLng(ScaleUp(amount, coin))
                            result.To = paymentOperation.To
                            result.From = paymentOperation.SourceAccount
                            Return result
                        End If
                    End If
                Next
            End If

            Return Nothing
        End Function

        Public Async Function GetBlockTimestamp(blockNumber As BigInteger) As Task(Of Date) Implements IBlockchainAccess.GetBlockTimestamp
            Dim ledgerResponce As LedgerResponse = Nothing
            Try
                Await semaphore.WaitAsync()
                ledgerResponce = Await stellarServer.Ledgers.Ledger(CLng(blockNumber))
            Finally
                semaphore.Release()
            End Try

            If ledgerResponce IsNot Nothing Then
                Return ParseDate(ledgerResponce.ClosedAt)
            Else
                Return Nothing
            End If
        End Function

        Public Async Function GetlastBlockAsync() As Task(Of BigInteger) Implements IBlockchainAccess.GetLastBlockAsync
            Try
                Await lastBlockSemaphore.WaitAsync()
                Dim now = Date.UtcNow
                Dim diff = Date.UtcNow - lastBlock.Item2
                If lastBlock.Item1 = 0 OrElse diff.TotalSeconds >= 60 Then
                    Dim ledgerPages = Await stellarServer.Ledgers.Limit(1).Order(OrderDirection.DESC).Execute()
                    If ledgerPages.Records.Count > 0 Then
                        lastBlock = New Tuple(Of BigInteger, Date)(ledgerPages.Records.First().Sequence, now)
                    End If
                End If
            Finally
                lastBlockSemaphore.Release()
            End Try

            Return lastBlock.Item1
        End Function

        Public Async Function SendTransaction(privateKey As String, TE As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SendTransaction
            Try
                Await semaphore.WaitAsync()
                Dim transaction = stellar_dotnet_sdk.Transaction.FromEnvelopeXdr(TE.RawTx)
                Dim transactionResponce = Await stellarServer.SubmitTransaction(transaction)
                If transactionResponce.IsSuccess Then
                    Return TE
                End If
            Finally
                semaphore.Release()
            End Try

            Return Nothing
        End Function

        Private Function ToHexString(byteArray As Byte()) As String
            Dim result = String.Empty

            For Each byteValue In byteArray
                result += byteValue.ToString("X2")
            Next

            Return result
        End Function

        Public Async Function PrepareSendAsync(fromAddress As String, privateKey As String, signerKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, possibleTxID As String, Optional Nonce As BigInteger? = Nothing, Optional gasLimit As BigInteger? = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent) Implements IBlockchainAccess.PrepareSendAsync
            Dim result As TransferEvent = Nothing
            Try
                Await semaphore.WaitAsync()
                Dim asset As Asset = New AssetTypeNative()
                If IsNativeCoin(coin) = False Then
                    asset = New AssetTypeCreditAlphaNum4(coin.CoinCode, coin.ContractAddress)
                End If

                Dim paymentOperationBuilder = New PaymentOperation.Builder(KeyPair.FromAccountId(toAddress), asset, ScaleDown(amount, coin).ToString(New CultureInfo("en-US")))
                Dim transactionBuilder = New TransactionBuilder(Await stellarServer.Accounts.Account(fromAddress))
                Dim transaction = transactionBuilder.AddOperation(paymentOperationBuilder.Build()).Build()
                Dim trHash = transaction.Hash(stellarNetwork)
                Dim txId = ToHexString(trHash).ToLower()
                result = New TransferEvent(coin, txId)
                transaction.Sign(KeyPair.FromSecretSeed(privateKey), stellarNetwork)
                result.Amount = amount
                result.From = fromAddress
                result.RawTx = transaction.ToEnvelopeXdrBase64()
                result.To = toAddress
                result.SignStatus = eSignTransactionStatus.FullSigned
            Finally
                semaphore.Release()
            End Try

            Return result
        End Function

        Public Async Function GetBalanceAsync(incomingAddress As String, coin As CryptoCoin, Optional blockNumber As ULong = 0) As Task(Of BigInteger) Implements IBlockchainAccess.GetBalanceAsync
            Dim accountResponce As AccountResponse = Nothing
            Try
                Await semaphore.WaitAsync()
                accountResponce = Await stellarServer.Accounts.Account(incomingAddress)
            Catch e As HttpResponseException
                If e.StatusCode <> 400 AndAlso e.StatusCode <> 404 Then ' 400 - account ID must start with `G` and contain 56 alphanum characters, 404 - account not exists
                    Throw
                End If
            Finally
                semaphore.Release()
            End Try

            If accountResponce IsNot Nothing Then
                Dim balances = accountResponce.Balances
                For Each balance In balances
                    If IsSameCoin(coin, balance.AssetCode, balance.AssetIssuer, balance.AssetType) Then
                        Dim amount = ParseAmount(balance.BalanceString)
                        Return ScaleUp(amount, coin)
                    End If
                Next
            End If

            Return Nothing
        End Function

        Public Async Function GetEstimateTransactionFeeAsync(privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, speed As String) As Task(Of BigInteger) Implements IBlockchainAccess.GetEstimateTransactionFeeAsync
            Dim result As BigInteger = 0
            Try
                Await semaphore.WaitAsync()
                Dim asset As Asset = New AssetTypeNative()
                If IsNativeCoin(coin) = False Then
                    asset = New AssetTypeCreditAlphaNum4(coin.CoinCode, coin.ContractAddress)
                End If

                Dim paymentOperationBuilder = New PaymentOperation.Builder(KeyPair.FromAccountId(toAddress), asset, ScaleDown(amount, coin).ToString(New CultureInfo("en-US")))
                Dim transactionBuilder = New TransactionBuilder(Await stellarServer.Accounts.Account(KeyPair.FromSecretSeed(privateKey).AccountId))
                result = transactionBuilder.AddOperation(paymentOperationBuilder.Build()).Build().Fee
            Finally
                semaphore.Release()
            End Try

            Return result
        End Function

        Public Async Function GetTransactionDetailsAsync(txID As String, coin As CryptoCoin) As Task(Of BlockchainDetail) Implements IBlockchainAccess.GetTransactionDetailsAsync
            If String.IsNullOrEmpty(txID) = False Then
                Try
                    Await semaphore.WaitAsync()
                    Dim paymentOperationPages = Await stellarServer.Payments.ForTransaction(txID).Limit(RecordsPerPage).Execute()

                    Do
                        For Each operationResponce In paymentOperationPages.Records
                            If operationResponce.TypeId = 1 Then
                                Dim result = New BlockchainDetail With {.Network = "XLM"}
                                Dim paymentOperation = DirectCast(operationResponce, PaymentOperationResponse)
                                If IsSameCoin(coin, paymentOperation.AssetCode, paymentOperation.AssetIssuer, paymentOperation.AssetType) Then
                                    Dim transactionResponce = Await stellarServer.Transactions.Transaction(txID)
                                    result.blockNum = transactionResponce.Ledger
                                    Dim amount = ParseAmount(paymentOperation.Amount)
                                    result.amount = ScaleUp(amount, coin)
                                    result.To = paymentOperation.To
                                    result.coinCode = paymentOperation.AssetCode
                                    If paymentOperation.TransactionSuccessful Then
                                        result.ConfirmStatus = ConfirmationStatus.Confirmed
                                    Else
                                        result.ConfirmStatus = ConfirmationStatus.NotConfirmed
                                    End If
                                    result.From = paymentOperation.SourceAccount
                                    result.txID = paymentOperation.TransactionHash

                                    Return result
                                End If
                            End If
                        Next

                        If paymentOperationPages.Records.Count = RecordsPerPage Then
                            paymentOperationPages = Await paymentOperationPages.NextPage()
                        Else
                            Exit Do
                        End If
                    Loop While paymentOperationPages.Records.Count > 0
                Catch e As HttpResponseException
                    If e.StatusCode <> 400 AndAlso e.StatusCode <> 404 Then ' 400 - txID has incorrect format, 404 - txID not found
                        Throw
                    End If
                Finally
                    semaphore.Release()
                End Try
            End If

            Return Nothing
        End Function

        Public Async Function PopulateCoinDecimalsAsync(coin As CryptoCoin) As Task Implements IBlockchainAccess.PopulateCoinDecimalsAsync
            coin.Decimals = CoinDecimals
        End Function

        Public Function GetWalletAddress(pk As String, coin As CryptoCoin) As Task(Of String) Implements IBlockchainAccess.GetWalletAddress
            Return Task.FromResult(GetWalletAddress(pk))
        End Function

        Private Function GetWalletAddress(pk As String) As String
            Return KeyPair.FromSecretSeed(pk).AccountId
        End Function

        Private Async Function FindBlockByDate(blockDate As Date) As Task(Of BigInteger)
            Dim result As BigInteger = Await GetlastBlockAsync()

            Dim diff = Date.UtcNow - blockDate
            While Math.Abs(diff.TotalSeconds) > ConsensusPeriodSeconds
                Dim blocksInPeriod = CInt(diff.TotalSeconds / ConsensusPeriodSeconds)
                result = result - blocksInPeriod
                Dim currentBlockDate = Await GetBlockTimestamp(result)
                diff = currentBlockDate - blockDate
                If Math.Abs(diff.TotalSeconds) <= ConsensusPeriodSeconds AndAlso currentBlockDate < blockDate Then
                    result += 1
                End If
            End While

            Return result
        End Function

        Private Async Function GetTransactionsAsync(address As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent))
            Dim result = New List(Of TransferEvent)
            If getOutgoing = False AndAlso getIncoming = False Then
                Return result
            End If

            Try
                Await semaphore.WaitAsync()
                Dim paymentOperationPages = Await stellarServer.Payments.ForAccount(address).Limit(RecordsPerPage).Order(OrderDirection.DESC).Execute()
                While paymentOperationPages.Records.Count > 0
                    For Each paymentOperationResponce In paymentOperationPages.Records
                        If paymentOperationResponce.TypeId <> 1 Then
                            Continue For
                        End If

                        Dim paymentOperation = DirectCast(paymentOperationResponce, PaymentOperationResponse)
                        Dim outgoingEquals = IsStringEquals(paymentOperation.From, address)
                        Dim incomingEquals = IsStringEquals(paymentOperation.To, address)
                        If (getOutgoing AndAlso outgoingEquals = False) AndAlso (getIncoming AndAlso incomingEquals = False) Then
                            Continue For
                        End If
                        If (getOutgoing AndAlso outgoingEquals = False) AndAlso getIncoming = False Then
                            Continue For
                        End If
                        If (getIncoming AndAlso incomingEquals = False) AndAlso getOutgoing = False Then
                            Continue For
                        End If

                        Dim transactionResponce = Await stellarServer.Transactions.Transaction(paymentOperation.TransactionHash)
                        If (startBlock > 0 AndAlso startBlock > transactionResponce.Ledger) OrElse endBlock < transactionResponce.Ledger OrElse startDate > ParseDate(paymentOperation.CreatedAt) Then
                            Return result
                        End If

                        Dim coin = FindCoin(coins, paymentOperation.AssetCode, paymentOperation.AssetIssuer, paymentOperation.AssetType)
                        If coin Is Nothing Then
                            Continue For
                        End If

                        Dim transferEvent = New TransferEvent(coin, paymentOperation.TransactionHash)
                        Dim amount = ParseAmount(paymentOperation.Amount)
                        transferEvent.Amount = CLng(ScaleUp(amount, coin))
                        transferEvent.To = paymentOperation.To
                        transferEvent.From = paymentOperation.SourceAccount
                        transferEvent.BlockNumber = transactionResponce.Ledger
                        result.Add(transferEvent)
                    Next

                    If paymentOperationPages.Records.Count = RecordsPerPage Then
                        paymentOperationPages = Await paymentOperationPages.NextPage()
                    Else
                        Exit While
                    End If
                End While
            Finally
                semaphore.Release()
            End Try

            Return result
        End Function

        Public Async Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetNewTransactionsAsync
            Return Await GetTransactionsAsync(incomingAddress, coins, startDate, startBlock)
        End Function

        Private Function ArrayContainsTransaction(transactions As List(Of TransferEvent), otherTransaction As TransferEvent) As Boolean
            Return transactions.Find(Function(x) x.TxID = otherTransaction.TxID AndAlso x.From = otherTransaction.From AndAlso
                                         x.To = otherTransaction.To AndAlso x.Amount = otherTransaction.Amount) IsNot Nothing
        End Function

        Public Async Function GetAllTransactionsAsync(AddressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetAllTransactionsAsync
            Dim result = New List(Of TransferEvent)

            Dim tasks = New List(Of Task(Of List(Of TransferEvent)))
            For Each address In AddressList
                tasks.Add(GetTransactionsAsync(address, coins, startDate, startBlock, endBlock, getIncoming, getOutgoing))
            Next
            Dim taskResults = Await Task.WhenAll(tasks.ToArray())
            For Each transactions In taskResults
                For Each transaction In transactions
                    If ArrayContainsTransaction(result, transaction) = False Then
                        result.Add(transaction)
                    End If
                Next
            Next

            Return result
        End Function

        Public Async Function GetTransactionStatusAsync(TE As TransferEvent, pk As String, coin As CryptoCoin, Optional ConfirmationsNeeded As Integer = -1) As Task(Of Crypto.TransactionStatusResult) Implements IBlockchainAccess.GetTransactionStatusAsync
            If ConfirmationsNeeded < 0 Then ConfirmationsNeeded = GetReliableConfirmationCount()
            Dim result = New Crypto.TransactionStatusResult(TransactionStatus.Unknown, ConfirmationsNeeded)
            Try
                Await semaphore.WaitAsync()
                Dim account = GetWalletAddress(pk)
                Dim transactionResponce As TransactionResponse = Await stellarServer.Transactions.Transaction(TE.TxID)
                If transactionResponce IsNot Nothing Then
                    If transactionResponce.Result.IsSuccess Then
                        result = New Crypto.TransactionStatusResult(TransactionStatus.Completed, ConfirmationsNeeded)
                    Else
                        result = New Crypto.TransactionStatusResult(TransactionStatus.Cancelled, ConfirmationsNeeded)
                    End If
                End If
            Finally
                semaphore.Release()
            End Try

            Return result
        End Function

        Public Function CreateWallet(coin As CryptoCoin, name As String) As Task(Of NewWallet)
            Dim keypair As KeyPair = KeyPair.Random()
            Dim result = New NewWallet()
            result.address = keypair.AccountId
            result.privateKey = keypair.SecretSeed
            Return Task.FromResult(result)
        End Function

        Public Async Function CreateWallets(coin As CryptoCoin, name As String) As Task(Of List(Of NewWallet)) Implements IBlockchainAccess.CreateWallets
            Dim w = Await CreateWallet(coin, name)
            Return New List(Of NewWallet) From {w}
        End Function

        Public Async Function CreateAccountAsync(fromAddress As String, privateKey As String, newWallet As NewWallet, amount As Decimal) As Task(Of TransferEvent)
            Dim TE As TransferEvent = Nothing
            Try
                Await semaphore.WaitAsync()
                Dim sourceAccount = Await stellarServer.Accounts.Account(fromAddress)
                Try
                    ' if the account does not exist we will get HttpResponseException
                    Dim account = Await stellarServer.Accounts.Account(newWallet.address)
                    Return Nothing
                Catch e As HttpResponseException
                    If e.StatusCode <> 404 Then
                        Throw
                    End If
                End Try

                Dim coin = New CryptoCoin()
                Dim operationBuilder = New CreateAccountOperation.Builder(KeyPair.FromSecretSeed(newWallet.privateKey), ScaleDown(amount, coin).ToString(New CultureInfo("en-US")))

                Dim transactionBuilder = New TransactionBuilder(sourceAccount)
                Dim transaction = transactionBuilder.AddOperation(operationBuilder.Build()).Build()
                TE = New TransferEvent(coin, ToHexString(transaction.Hash(stellarNetwork)).ToLower())
                transaction.Sign(KeyPair.FromSecretSeed(privateKey), stellarNetwork)
                TE.Amount = amount
                TE.From = fromAddress
                TE.RawTx = transaction.ToEnvelopeXdrBase64()
                TE.To = newWallet.address
            Finally
                semaphore.Release()
            End Try

            If TE IsNot Nothing Then
                Return Await SendTransaction(privateKey, TE)
            End If

            Return Nothing
        End Function

        Public Async Function AddAccountTrustAsync(destinationAccount As String, privateKey As String, coin As CryptoCoin) As Task(Of TransferEvent)
            If IsNativeCoin(coin) Then
                Return Nothing
            End If

            ' By checking the balance, we will find out if the account has an asset 
            Dim balance = Await GetBalanceAsync(destinationAccount, coin)
            If balance <> Nothing Then
                Return Nothing
            End If

            Dim asset = New AssetTypeCreditAlphaNum4(coin.CoinCode, coin.ContractAddress)
            Dim operationBuilder = New ChangeTrustOperation.Builder(asset)
            Dim transactionBuilder As TransactionBuilder = Nothing
            Try
                Await semaphore.WaitAsync()
                transactionBuilder = New TransactionBuilder(Await stellarServer.Accounts.Account(destinationAccount))
            Finally
                semaphore.Release()
            End Try

            If transactionBuilder IsNot Nothing Then
                Dim transaction = transactionBuilder.AddOperation(operationBuilder.Build()).Build()
                Dim TE = New TransferEvent(coin, ToHexString(transaction.Hash(stellarNetwork)).ToLower())
                transaction.Sign(KeyPair.FromSecretSeed(privateKey), stellarNetwork)
                TE.RawTx = transaction.ToEnvelopeXdrBase64()
                TE.To = destinationAccount
                Return Await SendTransaction(privateKey, TE)
            End If

            Return Nothing
        End Function

        Public Function AdjustGasPriceAsync(TE As TransferEvent, privateKey As String, signerKey As String, coin As CryptoCoin, Optional maxGasSpeed As String = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent) Implements IBlockchainAccess.AdjustGasPriceAsync
            Return Task.FromResult(TE)
        End Function

        Public Function IsValidCoin(coin As CryptoCoin) As Boolean Implements IBlockchainAccess.IsValidCoin
            Return coin.isStellarBlockchain()
        End Function

        Public Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger)) Implements IBlockchainAccess.GetFeeRates
            Return Task.FromResult(New Dictionary(Of String, BigInteger))
        End Function

        Public Function GetRecommendedFeeRates() As IDictionary(Of String, Decimal) Implements IBlockchainAccess.GetRecommendedFeeRates
            Return _recommendedFeeRate
        End Function

        Public Function GetGasMultiplier(coinCode As String) As Decimal Implements IBlockchainAccess.GetGasMultiplier
            Return 1
        End Function

        Function FindStartBlock(dt As Date, zero As BigInteger) As Task(Of BigInteger) Implements IBlockchainAccess.FindStartBlock
            Return FindBlockByDate(dt)
        End Function

        Public Function NormalizeToAddress(toAddress As String, toCoin As CryptoCoin) As String Implements IBlockchainAccess.NormalizeToAddress
            Return toAddress
        End Function

        Public Function GetDefaultSpeed() As String Implements IBlockchainAccess.GetDefaultSpeed
            Throw New NotImplementedException()
        End Function

        Public Function GetBlockTransactionsAsync(coins As List(Of CryptoCoin), startBlock As ULong, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetBlockTransactionsAsync
            Throw New NotImplementedException()
        End Function

        Public Function GetAdjustInterval() As TimeSpan Implements IBlockchainAccess.GetAdjustInterval
            Return TimeSpan.FromMinutes(2)
        End Function

        Public Function GetActiveWalletsAsync(incomingAddresses As List(Of String), startblock As BigInteger, endBlock As BigInteger) As Task(Of List(Of String)) Implements IBlockchainAccess.GetActiveWalletsAsync
            Throw New NotImplementedException()
        End Function

        Public Function GetReliableConfirmationCount() As Integer Implements IBlockchainAccess.GetReliableConfirmationCount
            Return 7
        End Function

        Public Function SignTransaction(coin As CryptoCoin, privateKey As String, te As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SignTransaction
            Throw New NotImplementedException()
        End Function

        Public Function GetWaitAdjustCancelled() As Boolean Implements IBlockchainAccess.GetWaitAdjustCancelled
            Return True
        End Function
    End Class
End Namespace