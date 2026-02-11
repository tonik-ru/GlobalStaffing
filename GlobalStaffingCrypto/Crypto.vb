Imports System.CodeDom
Imports System.Numerics
Imports System.Runtime.Serialization
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.BlockchainAccess
Imports GlobalStaffingCrypto.BlockchainAccess.Bitcoin
Imports GlobalStaffingCrypto.BlockchainAccess.Ethereum
Imports GlobalStaffingCrypto.BlockchainAccess.Kadena
Imports GlobalStaffingCrypto.BlockchainAccess.Model
Imports GlobalStaffingCrypto.ExchangeService
Imports GlobalStaffingCrypto.Models
Imports GlobalStaffingCrypto.Services
Imports NBitcoin
Imports Nethereum.Hex.HexTypes
Imports PactSharp.Types

Public Class Crypto
    Public Const DefaultKDAChain = 2

    'Protected Shared _Eth As New EthBase
    'Protected Shared _bbEth As New bbEth
    'Protected Shared EthMultiSig As New EthMultiSig
    Protected Shared blockchainAccessors As Dictionary(Of String, IBlockchainAccess) = New Dictionary(Of String, IBlockchainAccess)()
    Protected Shared wyreApiKeyService As IWyreApiKeyService

    Public Class TransactionStatusResult
        Public Sub New(status As Integer, confirmaions As Integer, neededConfirmations As Integer, Optional msg As String = Nothing)
            Me.Status = status
            Me.ConfirmationCount = confirmaions
            Me.neededConfirmations = neededConfirmations
            Me.Message = msg
        End Sub
        Public Sub New(status As Integer, neededConfirmations As Integer)
            Me.Status = status
            Me.neededConfirmations = neededConfirmations
        End Sub
        Public Status As Integer
        Public ConfirmationCount As Integer
        Public Message As String
        Public neededConfirmations As Integer
    End Class

    'Public Shared ReadOnly Property Eth As EthBase
    '    Get
    '        Return _Eth
    '    End Get
    'End Property
    'Public Shared ReadOnly Property bbEth As EthBase
    '    Get
    '        Return _bbEth
    '    End Get
    'End Property
    Private Shared Sub Log(text As String)
        Try
            IO.File.AppendAllText($"c:\log\Crypto-{DateTime.Now:yyyy-MM-dd}.txt", Now & vbTab & text & vbCrLf)
        Catch

        End Try
    End Sub

    Shared Sub New()
        SafeRegisterAccessor(CryptoCoin.NetworkBB, Function() BlockchainAccessorFactory.GetBBAccessor())
        SafeRegisterAccessor(CryptoCoin.NetworkEth, Function() BlockchainAccessorFactory.GetEthAccessor())
        SafeRegisterAccessor(CryptoCoin.NetworkBtc, Function() BlockchainAccessorFactory.GetBitcoinAccessor())
        SafeRegisterAccessor(CryptoCoin.NetworkTron, Function() BlockchainAccessorFactory.GetTronAccessor())
        SafeRegisterAccessor(CryptoCoin.NetworkStellar, Function() BlockchainAccessorFactory.GetStellarAccessor())
        SafeRegisterAccessor(CryptoCoin.NetworkLtc, Function() BlockchainAccessorFactory.GetLitecoinAccessor())
        SafeRegisterAccessor(CryptoCoin.NetworkZil, Function() BlockchainAccessorFactory.GetZillliqaAccessor())
        SafeRegisterAccessor(CryptoCoin.NetworkEtc, Function() BlockchainAccessorFactory.GetEtcAccessor())
        SafeRegisterAccessor(CryptoCoin.NetworkDoge, Function() BlockchainAccessorFactory.GetDogeAccessor())
        SafeRegisterAccessor(CryptoCoin.NetworkKas, Function() BlockchainAccessorFactory.GetKaspaAccessor())
        SafeRegisterAccessor(CryptoCoin.NetworkBel, Function() BlockchainAccessorFactory.GetBelAccessor())
        SafeRegisterAccessor(CryptoCoin.NetworkLky, Function() BlockchainAccessorFactory.GetLkyAccessor())
        SafeRegisterAccessor(CryptoCoin.NetworkJkc, Function() BlockchainAccessorFactory.GetJkcAccessor())
        SafeRegisterAccessor(CryptoCoin.NetworkPep, Function() BlockchainAccessorFactory.GetPepAccessor())
        SafeRegisterAccessor(CryptoCoin.NetworkArbitrum, Function() BlockchainAccessorFactory.GetArbAccessor())
        SafeRegisterAccessor(CryptoCoin.NetworkShiba, Function() BlockchainAccessorFactory.GetShicAccessor())
        RegisterKadenaAccessors()

        'wyreApiKeyService = ServiceFactory.GetService(Of IWyreApiKeyService)()
        'RegisterWyreAccessors()
    End Sub

    'Private Shared Sub RegisterWyreAccessors()
    '    Dim wyreVariants = wyreApiKeyService.GetAllChainVariants() _
    '        .GroupBy(Function(x) $"{x.ApiKey}_{x.ApiSecret}")

    '    'if multiple themes have the same wyreApiKey, we create a single accessor
    '    'and use it for all others with the same key
    '    'we want to reuse accessor because it contains txLoader that caches all transactions
    '    For Each wvG In wyreVariants
    '        Dim apiKey = wvG.First()
    '        If String.IsNullOrEmpty(apiKey.ApiKey) Then Continue For

    '        Dim accessor = BlockchainAccessorFactory.GetWyreAccessor(apiKey)
    '        If accessor Is Nothing Then Continue For
    '        For Each wv In wvG
    '            Dim chainKey = GetChainVariantKey(CryptoCoin.NetworkWyre, wv.ChainVariant)
    '            SafeRegisterAccessor(chainKey, Function() accessor)
    '        Next
    '    Next
    'End Sub

    Private Shared Function RegisterKadenaAccessors() As Task
        Try
            Dim accessor = BlockchainAccessorFactory.GetKadenaAccessor(Nothing)
            Task.Run(Function() accessor.InitClient(False)).GetAwaiter().GetResult()
            'SafeRegisterAccessor(CryptoCoin.NetworkKda, Function() accessor)

            Dim variants = accessor.GetChainVariants()
            For Each c In variants
                Dim chainKey = GetChainVariantKey(CryptoCoin.NetworkKda, New ExtData() With {.VariantId = Integer.Parse(c)})
                Dim variantAccessor = BlockchainAccessorFactory.GetKadenaAccessor(c)
                SafeRegisterAccessor(chainKey, Function() variantAccessor)
            Next
        Catch ex As Exception
            Console.WriteLine(ex.ToString())
        End Try
    End Function

    Private Shared Sub SafeRegisterAccessor(network As String, accessorFactory As Func(Of IBlockchainAccess))
        Try
            Dim accessor = accessorFactory()
            If accessor IsNot Nothing Then
                blockchainAccessors.Add(network, accessor)
            End If
        Catch ex As Exception
            Log(ex.ToString())
        End Try
    End Sub

    Private Shared Function GetChainVariantKey(network As String, extData As ExtData) As String
        If String.Compare(network, CryptoCoin.NetworkKda, True) = 0 Then
            Dim variantId = If(extData?.VariantId, DefaultKDAChain)
            Return $"{network}_{variantId}".ToUpper()
        Else
            Return $"{network}".ToUpper()
        End If
    End Function

    'Private Shared Function GetChainKey(network As String, customerId As Integer) As String
    '    Dim chainVariant = 0
    '    If network = CryptoCoin.NetworkWyre AndAlso customerId > 0 Then
    '        chainVariant = wyreApiKeyService.GetChainVariant(customerId)
    '    End If
    '    Return GetChainVariantKey(network, chainVariant)
    'End Function

    Public Shared Function ResolveChainAccessor(coin As CryptoCoin, Optional extData As ExtData = Nothing) As IBlockchainAccess
        Return ResolveChainAccessor(coin?.Network, extData)
    End Function

    Protected Shared Function ResolveChainAccessor(network As String, Optional extData As ExtData = Nothing) As IBlockchainAccess
        Dim accessor As IBlockchainAccess = Nothing
        If String.IsNullOrEmpty(network) Then Throw New ArgumentNullException("network")

        Dim chainKey = GetChainVariantKey(network, extData)
        blockchainAccessors.TryGetValue(chainKey, accessor)

        If accessor Is Nothing Then Throw New ChainAccessorNotFoundException(network)

        Return accessor
    End Function

    Public Shared Async Function GetTransactionHistoryAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, endDate As Date) As Task(Of List(Of TransferEvent))
        Dim teList As New List(Of TransferEvent)
        Dim acc = ResolveChainAccessor(coins.First.Network)
        If acc.GetType.IsSubclassOf(GetType(EthAccessor)) Then
            Dim lst = Await DirectCast(acc, EthAccessor).GetEth.GetTransactionHistoryAsync({incomingAddress}.ToList, coins, startDate, endDate).ConfigureAwait(False)
            If lst?.Count > 0 Then
                teList.AddRange(lst)
            End If
        End If
        Return teList
    End Function
    Public Shared Async Function GetTransactionByHash(coin As CryptoCoin, txID As String, Optional extData As ExtData = Nothing) As Task(Of TransferEvent)
        Dim accessor = ResolveChainAccessor(coin, extData)
        Return Await accessor.GetTransactionByHash(coin, txID).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent))
        Dim teList As New List(Of TransferEvent)

        For Each ba In blockchainAccessors.Values
            Dim baCoins = coins.Where(Function(x) ba.IsValidCoin(x)).ToList()
            If Not baCoins.Any() Then
                Continue For
            End If
            Dim lst = Await ba.GetNewTransactionsAsync(incomingAddress, baCoins, startDate, startBlock).ConfigureAwait(False)
            teList.AddRange(lst)
        Next

        Return teList
    End Function

    Public Shared Async Function GetBlockByDate(coin As CryptoCoin, dt As Date, Optional extData As ExtData = Nothing) As Task(Of BigInteger)
        Dim accessor = ResolveChainAccessor(coin, extData)
        Return Await accessor.FindStartBlock(dt, BigInteger.Zero).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetMintTokensTaskResult(task As Integer) As Task(Of MintTokensResult)
        Dim client As New ExchangeService.TokensExchangeServiceClient()
        Return Await client.GetMintTokensTaskResultAsync(task).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetMintTokensTaskResultByTxId(txId As String) As Task(Of MintTokensResult)
        Dim client As New ExchangeService.TokensExchangeServiceClient()
        Return Await client.GetMintTokensTaskResultByTxIdAsync(txId).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetBurnTokensTaskResult(task As Integer) As Task(Of BurnTokensResult)
        Dim client As New ExchangeService.TokensExchangeServiceClient()
        Return Await client.GetBurnTokensTaskResultAsync(task).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetBlockTransactionsAsync(coins As List(Of CryptoCoin), startBlock As ULong, endBlock As ULong, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True, Optional extData As ExtData = Nothing) As Task(Of List(Of TransferEvent))
        If coins Is Nothing Then Throw New ArgumentNullException("coins")
        If coins.Count = 0 Then Throw New ArgumentException("Should contain at list one coin", "coins")
        Dim fCoin = coins.First
        Dim accessor = ResolveChainAccessor(fCoin, extData)
        Return Await accessor.GetBlockTransactionsAsync(coins, startBlock, endBlock, getIncoming, getOutgoing).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetAllTransactionsAsync(AddressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True, Optional extData As ExtData = Nothing) As Task(Of List(Of TransferEvent))
        Dim teList As New List(Of TransferEvent)

        For Each ba In GetAccessorsForCoins(coins, extData)
            Dim baCoins = coins.Where(Function(x) ba.IsValidCoin(x)).ToList()
            If Not baCoins.Any() Then
                Continue For
            End If
            Dim lst = Await ba.GetAllTransactionsAsync(AddressList, baCoins, startDate, startBlock, endBlock, getIncoming, getOutgoing).ConfigureAwait(False)
            teList.AddRange(lst)
        Next

        Return teList
    End Function

    Public Shared Function GetWaitAdjustCancelled(coin As CryptoCoin, Optional extData As ExtData = Nothing) As Boolean
        Dim accessor = ResolveChainAccessor(coin, extData)
        Return accessor.GetWaitAdjustCancelled()
    End Function

    Private Shared Function GetAccessorsForCoins(coins As List(Of CryptoCoin), Optional extData As ExtData = Nothing) As List(Of IBlockchainAccess)
        Dim accessors = coins.Select(Function(x) x.Network) _
            .Distinct() _
            .Select(Function(x) ResolveChainAccessor(x, extData)) _
            .Where(Function(x) x IsNot Nothing) _
            .ToList()
        Return accessors
    End Function

    Public Shared Async Function GetActiveWalletsAsync(incomingAddresses As List(Of String), startBlock As ULong, endBlock As ULong) As Task(Of List(Of String))
        Dim acc As EthAccessor = ResolveChainAccessor(CryptoCoin.NetworkEth)
        Return Await acc.GetEth.GetActiveWalletsAsync(incomingAddresses, startBlock, endBlock).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetActiveWalletsAsync(coin As CryptoCoin, incomingAddresses As List(Of String), startBlock As ULong, endBlock As ULong) As Task(Of List(Of String))
        Dim accessor = ResolveChainAccessor(coin)
        Return Await accessor.GetActiveWalletsAsync(incomingAddresses, startBlock, endBlock).ConfigureAwait(False)
    End Function

    Public Shared Async Function SendTransaction(coin As CryptoCoin, privateKey As String, TE As TransferEvent, Optional extData As ExtData = Nothing) As Task(Of TransferEvent)
        Dim accessor = ResolveChainAccessor(coin, extData)
        Return Await accessor.SendTransaction(privateKey, TE).ConfigureAwait(False)
    End Function

    Public Shared Async Function PrepareSendAsync(fromAddress As String, privateKey As String, signerKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, possibleTxID As String, Optional Nonce As HexBigInteger = Nothing, Optional gasLimit As HexBigInteger = Nothing, Optional extData As ExtData = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent)
        Dim accessor = ResolveChainAccessor(coin, extData)
        Try
            Dim te = Await accessor.PrepareSendAsync(fromAddress, privateKey, signerKey, toAddress, coin, amount, gasSpeed, possibleTxID, Nonce?.Value, gasLimit?.Value, allowDecreaseAmount).ConfigureAwait(False)
            Return te
        Catch ex As Exception
            If ex.Message = "Error while building transaction" Then
                Return New TransferEvent(ex.InnerException)
            End If
            Return New TransferEvent(ex)
        End Try
    End Function

    Public Shared Async Function PeriodicMaintenance() As Task
        Dim ethAcc As EthAccessor = ResolveChainAccessor(CryptoCoin.NetworkEth)
        Dim t1 = ethAcc.PeriodicMaintenance()
        Dim bbAcc As EthAccessor = ResolveChainAccessor(CryptoCoin.NetworkBB)
        Dim t2 = bbAcc.PeriodicMaintenance()
        Await Task.WhenAll(t1, t2).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetBalanceAsync(incomingAddress As String, coin As CryptoCoin, Optional blockNumber As ULong = 0, Optional extData As ExtData = Nothing) As Task(Of BigInteger)
        Dim accessor = ResolveChainAccessor(coin, extData)
        Return Await accessor.GetBalanceAsync(incomingAddress, coin).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetBalancesAsync(exchangeID As Exchange, apiKey As String, secret As String, tag As String, proxy As String, coin As CryptoCoin) As Task(Of Decimal)
        Dim ec As New GlobalStaffingCrypto.ExchangeService.TokensExchangeServiceClient()
        Dim res As GlobalStaffingCrypto.ExchangeService.GetBalancesResult = Await ec.GetBalancesAsync(New GlobalStaffingCrypto.ExchangeService.GetBalancesRequest _
                                                                                                With {.Exchange = exchangeID,
                                                                                                      .ExchangeApi = New GlobalStaffingCrypto.ExchangeService.ExchangeApi With {.ApiKey = apiKey, .ApiSecret = secret, .Email = tag},
                                                                                                      .Proxy = New GlobalStaffingCrypto.ExchangeService.ProxyAccount With {.RawData = proxy}
                                                                                                }).ConfigureAwait(False)
        Dim ret As Decimal = res.Balances.FirstOrDefault(Function(x) x.Asset.ToLower = coin.CoinCode.ToLower)?.Balance
        If coin.CoinCode.ToLower = "usdc" Then
            ret += res.Balances.FirstOrDefault(Function(x) x.Asset.ToLower = "usd")?.Balance
        End If
        Return ret
    End Function

    Public Shared Async Function GetAllExchangeBalancesAsync(exchangeID As Exchange, apiKey As String, secret As String, tag As String, proxy As String) As Task(Of GetBalancesResult)
        Dim ec = ApiClientFactory.GetTokensExchangeService()
        Dim res = Await ec.GetBalancesAsync(New GetBalancesRequest With {
                                           .Exchange = exchangeID,
                                           .ExchangeApi = New ExchangeApi With {.ApiKey = apiKey, .ApiSecret = secret, .Email = tag},
                                           .Proxy = New ProxyAccount With {.RawData = proxy},
                                           .ResolveDepositAddress = True
                                           }).ConfigureAwait(False)
        Return res
    End Function

    Public Shared Async Function GetCoinDecimalsAsync(coin As CryptoCoin) As Task
        Dim accessor = ResolveChainAccessor(coin)
        Await accessor.PopulateCoinDecimalsAsync(coin).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetEstimateTransactionFeeAsync(privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, speed As String, Optional extData As ExtData = Nothing) As Task(Of BigInteger)
        Dim accessor = ResolveChainAccessor(coin, extData)
        Return Await accessor.GetEstimateTransactionFeeAsync(privateKey, toAddress, coin, amount, speed).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetTransactionStatusAsync(TE As TransferEvent, pk As String, coin As CryptoCoin, Optional ConfirmationsNeeded As Integer = -1, Optional extData As ExtData = Nothing) As Task(Of TransactionStatusResult)
        Dim accessor = ResolveChainAccessor(coin, extData)
        Return Await accessor.GetTransactionStatusAsync(TE, pk, coin, ConfirmationsNeeded).ConfigureAwait(False)
    End Function

    'Public Shared Async Function Transfer(toAddress As String, tocoin As CryptoCoin, amountFiat As Decimal, amount As Decimal, exchange As ExchangeService.Exchange, apiKey As String, apiSecretKey As String, urgency As ExchangeService.ExchangeUrgency, proxy As String) As Task(Of ExchangeTaskResult)
    '    Dim ec As New ExchangeService.TokensExchangeServiceClient()
    '    Dim req As New ExchangeService.CreateExchangeTaskRequest With {
    '        .Amount = amountFiat,
    '        .OutputAmount = amount,
    '        .Exchange = exchange,
    '        .ExchangeApiKey = apiKey,
    '        .ExchangeApiSecret = apiSecretKey,
    '        .OutputContractAddress = tocoin.ContractAddress,
    '        .ToAddress = toAddress,
    '        .Urgency = urgency,
    '        .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
    '        .WithdrawToBankProxy = If(String.IsNullOrEmpty(proxy), Nothing, New ExchangeService.ProxyAccount With {.RawData = proxy})
    '        }
    '    Dim res = Await ec.CreateExchangeTaskAsync(req).ConfigureAwait(False)
    '    Dim ret As New ExchangeTaskResult
    '    ret.TaskID = res.ExchangeTaskId
    '    ret.EstimatedFinishDate = res.EstimatedFinishDate
    '    ret.State = ExchangeTaskState.New
    '    Return ret
    'End Function

    Public Shared Async Function Exchange(fromAddress As String, privateKey As String, toAddress As String, fromCoin As CryptoCoin,
                                          toCoin As CryptoCoin, deadline As Date, urgency As Integer, amount As Decimal, outputAmount As Decimal,
                                          withdrawAPI As String, withdrawSecret As String, withdrawToBank As Boolean, bankAccountID As String,
                                          Anonymous As Integer, replenishmentAddress As String, replenishmentPrivateKey As String,
                                          withdrawProxy As String, bankExchange As Integer, ExchangeApiKey As String, ExchangeApiSecret As String,
                                          ExchangeProxy As String, replenishAmountFiat As Decimal, BankSettings As BankSettings,
                                          ClientID As Integer, interWallets As IEnumerable(Of WalletAccount), withdrawDelay As TimeSpan,
                                          splitCount As Integer, RefundWallet As String, exchangeID As Integer, taskID As String, TaskDestination As Integer) As Task(Of ExchangeTaskResult)
        Dim ec As New ExchangeService.TokensExchangeServiceClient()
        Dim bankInfo As ExchangeService.ExchangeApi = Nothing
        If withdrawToBank AndAlso Not String.IsNullOrEmpty(withdrawAPI) Then
            bankInfo = New ExchangeService.ExchangeApi With {
                .ApiKey = withdrawAPI,
                .ApiSecret = withdrawSecret
            }
        End If
        Dim accountToUse As ExchangeService.ExchangeAccountUseType = If(Not String.IsNullOrEmpty(ExchangeApiKey), ExchangeService.ExchangeAccountUseType.UseSpecified, ExchangeService.ExchangeAccountUseType.UseCarousel)
        Dim outputCoin As ExchangeService.Asset
        Select Case (toCoin.CoinCode.ToLower)
            Case "btc"
                outputCoin = ExchangeService.Asset.BTC
            Case "eth"
                outputCoin = ExchangeService.Asset.ETH
            Case Else
                outputCoin = ExchangeService.Asset.ERC20Token
        End Select
        Dim inputCoin As ExchangeService.Asset
        Select Case (fromCoin.CoinCode.ToLower)
            Case "btc"
                inputCoin = ExchangeService.Asset.BTC
            Case "eth"
                inputCoin = ExchangeService.Asset.ETH
            Case Else
                inputCoin = ExchangeService.Asset.ERC20Token
        End Select

        Dim ReplenishmentWallet As New ExchangeService.WalletAccount With {
            .PrivateKey = replenishmentPrivateKey,
            .Address = replenishmentAddress
            }
        Dim intermediateWallets As List(Of ExchangeService.WalletAccount) = Nothing
        If interWallets IsNot Nothing Then
            intermediateWallets = New List(Of ExchangeService.WalletAccount)()
            For Each W In interWallets
                Dim acc As New ExchangeService.WalletAccount
                acc.PrivateKey = W.privateKey
                acc.Address = EthBase.GetWalletAddress(W.privateKey)
                acc.AddressTag = W.Tag
                intermediateWallets.Add(acc)
            Next
            splitCount = intermediateWallets.Count
        End If

        Dim proxyAccount = If(String.IsNullOrEmpty(withdrawProxy), Nothing, New ExchangeService.ProxyAccount With {.RawData = withdrawProxy})
        Dim exchangeProxyAccount = If(String.IsNullOrEmpty(ExchangeProxy), Nothing, New ExchangeService.ProxyAccount With {.RawData = ExchangeProxy})

        Dim req As New ExchangeService.CreateExchangeTaskRequest With {
            .Amount = amount,
            .OutputAmount = outputAmount,
            .Deadline = deadline,
            .Exchange = exchangeID,
            .ExchangeApiKey = If(String.IsNullOrEmpty(ExchangeApiKey), Nothing, ExchangeApiKey),
            .ExchangeApiSecret = If(String.IsNullOrEmpty(ExchangeApiKey), Nothing, ExchangeApiSecret),
            .ExchangeProxy = exchangeProxyAccount,
            .ExtensionData = Nothing,
            .FromAddress = fromAddress,
            .InputContractAddress = fromCoin.ContractAddress,
            .OutputContractAddress = toCoin.ContractAddress,
            .ToAddress = If((bankInfo IsNot Nothing OrElse bankExchange = ExchangeService.Exchange.BitPay) AndAlso withdrawToBank, Nothing, toAddress),
            .Urgency = urgency + 1,
            .WalletPrivateKey = privateKey,
            .BankExchangeInfo = bankInfo,
            .WithdrawToBank = bankInfo IsNot Nothing AndAlso withdrawToBank,
            .BankAccountId = If(bankExchange <> ExchangeService.Exchange.SendWyre AndAlso bankAccountID <> "", bankAccountID, Nothing),
            .ExchangeAccountToUse = accountToUse,
            .InputCoin = inputCoin,
            .OutputCoin = outputCoin,
            .ReplenishmentWallet = ReplenishmentWallet,
            .WithdrawToBankProxy = proxyAccount,
            .BankExchange = bankExchange,
            .EthReplenishmentVolume = replenishAmountFiat,
            .SendWyreBankPaymentMethod = Nothing,'If(bankExchange = ExchangeService.Exchange.SendWyre OrElse exchangeID = ExchangeService.Exchange.SendWyre, BankSettings, Nothing),
            .ClientId = If(ClientID > 0, ClientID, Nothing),
            .IntermediateWallets = intermediateWallets?.ToArray,
            .WithdrawDelay = withdrawDelay,
            .WithdrawalsCount = splitCount,
            .ChangeAddress = RefundWallet,
            .ExternalTaskId = taskID,
            .TaskDestination = TaskDestination
            }
        'Newtonsoft.Json.JsonConvert.SerializeObject(req)
        Dim st = ExecutionTimeLogger.Start()
        Dim res = Await ec.CreateExchangeTaskAsync(req).ConfigureAwait(False)
        Await ExecutionTimeLogger.Stop("ExchangeService.CreateExchangeTaskAsync", st).ConfigureAwait(False)
        Dim ret As New ExchangeTaskResult
        ret.TaskID = res.ExchangeTaskId
        ret.EstimatedFinishDate = res.EstimatedFinishDate
        ret.State = ExchangeTaskState.New
        Return ret
    End Function

    Public Shared Async Function GetTransactionReceiptAsync(coin As CryptoCoin, txID As String) As Task(Of Boolean?)
        Dim accessor = ResolveChainAccessor(coin)
        If accessor.GetType().IsSubclassOf(GetType(EthAccessor)) Then
            Dim receipt = Await DirectCast(accessor, EthAccessor).GetEth.GetTransactionReceiptAsync(coin, txID).ConfigureAwait(False)
            If receipt Is Nothing Then Return Nothing
            Return receipt.Status.Value.IsOne
        End If
        Return Nothing
    End Function

    Public Shared Async Function FindTicketIDByTxID(txID As String) As Task(Of Integer)
        Dim ec As New ExchangeService.TokensExchangeServiceClient()
        Dim res = Await ec.FindTaskByRefundTransactionIdAsync(txID).ConfigureAwait(False)
        If res.HasValue Then Return res
        Return -1
    End Function

    Public Shared Async Function GetExchangeStatusAsync(exchangeTaskID As Integer, chargeNetworkFee As Boolean, Optional waitTime As Integer = 0, Optional clientIsOnline As Boolean = False) As Task(Of ExchangeTaskResult)
        Dim ec As New ExchangeService.TokensExchangeServiceClient()
        Dim req = New ExchangeService.GetExchangeTaskStatusRequest With {.ExchangeTaskId = exchangeTaskID, .MaxWaitSeconds = waitTime, .SignerClientIsOnline = clientIsOnline}
        Dim status = Await ec.GetExchangeTaskStatusV2Async(req).ConfigureAwait(False)
        Dim ret As New ExchangeTaskResult
        ret.OriginalStatus = status
        ret.DepositAddress = status.DepositAddress
        ret.TaskID = status.ExchangeTaskId
        ret.EstimatedFinishDate = status.EstimatedFinishDate
        ret.PercentDone = status.DonePercent
        ret.Amount = status.Amount
        ret.SentAmount = status.SentAmount
        ret.LeftAmount = status.LeftAmount
        ret.LockedAmount = status.LockedAmount
        ret.ProcessedAmount = status.ProcessedAmount
        ret.outTxID = status.WalletTxId
        ret.Fees = New List(Of Fee)(status.Fees)
        ret.PurchasedGiftCard = status.PurchasedGiftCard
        ret.SentToDestination = status.CoinsSentToDestination
        If status.InvestmentResult IsNot Nothing Then
            ret.InvestTaskResult = New ExchangeTaskResult.InvestTaskInfo With {.ExpectedTransactionsCount = status.InvestmentResult.ExpectedTransactionsCount, .InvestId = status.InvestmentResult.InvestId, .FromAmount = status.InvestmentResult.FromAmount, .ToAmount = status.InvestmentResult.ToAmount, .ExpectedActions = status.InvestmentResult.ExpectedActions?.ToList()}
        End If
        If Not chargeNetworkFee Then
            Dim amountUSD = ret.Fees.Where(Function(x) x.FeeType = FeeType.Network).Sum(Function(x) x.AmountUSD)
            ret.Fees.Add(New Fee() With {.FeeType = FeeType.Network, .AmountUSD = -amountUSD})
        End If

        If status.AmountUserWillReceive IsNot Nothing Then
            ret.OutputAmountUSDC = status.AmountUserWillReceive.AmountUSDC
            ret.OutputCoin = status.AmountUserWillReceive.Asset
            ret.OutputAmount = status.AmountUserWillReceive.Amount
        End If

        If status.Withdrawals?.Count > 0 Then
            ret.Withdrawals = New List(Of ExchangeTaskResult.WithdrawalInfo)
            For Each W In status.Withdrawals
                Dim ww = New ExchangeTaskResult.WithdrawalInfo With {
                    .AddressTag = W.AddressTag,
                    .Amount = W.Amount,
                    .CurrencyCode = W.CurrencyCode,
                    .Data = W.Data,
                    .[Date] = W.Date,
                    .Status = W.WithdrawStatus,
                    .TxId = W.TxId,
                    .ToAddress = W.ToAddress
                    }
                ret.Withdrawals.Add(ww)
            Next
            'ElseIf status.Withdrawal IsNot Nothing Then
            'ret.txID = status.Withdrawal.TxId
            'ret.ExchangeAmount = status.Withdrawal.Amount
            'ret.WithdrawDate = status.Withdrawal.Date
            'ret.WithdrawCurrency = status.Withdrawal.CurrencyCode
            'ret.WithdrawData = status.Withdrawal.Data
        End If
        If status.Transactions?.Count > 0 Then
            ret.Transactions = New List(Of ExchangeTaskResult.TransactionInfo)
            For Each T In status.Transactions
                Dim tt = New ExchangeTaskResult.TransactionInfo With {
                    .Amount = T.Amount,
                    .[Date] = T.Date,
                    .FromAddress = T.FromAddress,
                    .FromAddressTag = T.FromAddressTag,
                    .ToAddress = T.ToAddress,
                    .ToAddressTag = T.ToAddressTag,
                    .TxId = T.TxId, 'TODO add extra fields
                    .RawTx = T.RawTx,
                    .FromCoinCode = T.FromCoinCode,
                    .GroupID = T.Id.ToString(),
                    .Network = T.Network,
                    .Description = T.InfoData,
                    .Nonce = T.Nonce,
                    .SentAmount = T.SentAmount,
                    .AwaitingSignature = T.AwaitingSignature
                    }
                ret.Transactions.Add(tt)
            Next
        End If
        If status.ExpectedActions?.Any Then
            ret.ExpectedActions = status.ExpectedActions.Select(Function(x) New ExchangeTaskResult.TxKeyDataInfo With {.TxKey = x.TxKey, .InfoDataStr = x.InfoDataStr}).ToList()
        Else
            ret.ExpectedActions = New List(Of ExchangeTaskResult.TxKeyDataInfo)()
        End If

        ret.LastError = status.LastError
        ret.ResumeWaitFor = status.ResumeWaitFor
        ret.State = status.State
        Select Case status.State
            Case ExchangeService.ExchangeTaskState.New
                ret.Status = ExchangeTaskStatus.StatusNew
            Case ExchangeService.ExchangeTaskState.Completed
                ret.Status = ExchangeTaskStatus.StatusCompleted
            Case ExchangeService.ExchangeTaskState.Cancelled
                ret.Status = ExchangeTaskStatus.StatusCancelled
            Case Else
                ret.Status = ExchangeTaskStatus.StatusInProgress
        End Select
        Return ret
    End Function

    Public Shared Async Function SetExchangeTaskDetails(ticketID As Integer, groupID As String, txID As String, rawTx As String, lastError As String) As Task
        Dim ec As New ExchangeService.TokensExchangeServiceClient()
        Dim req = New ExchangeService.SetExchangeTaskDetailsRequest With {.ExchangeTaskId = ticketID, .Transactions = {New ExchangeService.WalletTxInfo With {.Id = Integer.Parse(groupID), .TxId = txID, .RawTx = rawTx, .LastError = lastError}}}
        Await ec.SetExchangeTaskDetailsAsync(req).ConfigureAwait(False)
    End Function


    Public Shared Async Function GetLastBlockAsync(coin As CryptoCoin, Optional extData As ExtData = Nothing) As Task(Of ULong)
        Dim accessor = ResolveChainAccessor(coin, extData)
        Return Await accessor.GetLastBlockAsync().ConfigureAwait(False)
    End Function

    Public Shared Async Function FindTransactionAsync(blockAfter As Decimal, fromAddress As String, destAddress As String, coin As CryptoCoin, amount As Decimal) As Task(Of String)
        Dim accessor = ResolveChainAccessor(coin)
        If accessor.GetType().IsSubclassOf(GetType(EthAccessor)) Then
            Dim T = Await DirectCast(accessor, EthAccessor).GetEth.FindTransactionAsync(blockAfter, fromAddress, destAddress, coin, amount).ConfigureAwait(False)
            Return T?.TxID
        End If
        Return Nothing
    End Function

    Public Shared Async Function ResumeExchange(taskID As Integer, InvoiceID As String) As Task
        Dim ec As New ExchangeService.TokensExchangeServiceClient()
        Dim req As New ExchangeService.ResumeTaskRequest With {
            .BitPayInvoiceId = InvoiceID,
            .ExchangeTaskId = taskID
            }
        Await ec.ResumeExchangeTaskAsync(req).ConfigureAwait(False)
    End Function

    'CryptoCoin should be here?
    'Public Shared Function CreateWallet(network As String) As NewWallet
    '    Dim wallet As NewWallet
    '    If network.ToLower = "btc" Then
    '        wallet = Bitcoin.CreateWallet()
    '    ElseIf network.ToLower = "bb" Then
    '        wallet = bbEth.CreateWallet()
    '    ElseIf network.ToLower() = CryptoCoin.NetworkEth.ToLower() Then
    '        wallet = Eth.CreateWallet()
    '    Else
    '        Throw New ApplicationException($"Not supported network: {network}")
    '    End If
    '    Return wallet
    'End Function

    'we have createWalletS, because Wyre creates addresses for all available networks
    'and we take FirstOrDefault()
    Public Shared Async Function CreateWallet(coin As CryptoCoin, Optional name As String = Nothing, Optional extData As ExtData = Nothing) As Task(Of NewWallet)
        Dim accessor = ResolveChainAccessor(coin, extData)
        Dim res = Await CreateWallets(coin, name).ConfigureAwait(False)
        If res Is Nothing Then Return Nothing
        Return res.FirstOrDefault()
    End Function

    'we have createWalletS, because Wyre creates addresses for all available networks
    'so we use it for Wyre, but it can work with any accessor
    Public Shared Async Function CreateWallets(coin As CryptoCoin, Optional name As String = Nothing, Optional extData As ExtData = Nothing) As Task(Of List(Of NewWallet))
        Dim accessor = ResolveChainAccessor(coin, extData)
        Return Await accessor.CreateWallets(coin, name).ConfigureAwait(False)
    End Function

    Public Shared Async Function CreateMultisigWalletAsync(privateKey As String, signer2 As String, coinCode As String, Optional gasSpeed As String = Nothing) As Task(Of String)
        If coinCode.ToLower = "btc" OrElse coinCode.ToLower.StartsWith("bb") Then
            Return Nothing
        Else
            Dim acc = ResolveChainAccessor(CryptoCoin.NetworkEth)
            Return Await DirectCast(acc, EthAccessor).GetEthMultiSig.CreateMultisigWalletAsync(privateKey, signer2, gasSpeed).ConfigureAwait(False)
        End If
    End Function

    Public Shared Async Function RequestDeposit(Exchange As ExchangeService.Exchange, apiKey As String, apiSecret As String, fromAddress As String, toAddress As String, coin As CryptoCoin, outputAmount As Decimal, exchangeProxy As String, taskID As String) As Task(Of ExchangeTaskResult)
        Dim ec As New ExchangeService.TokensExchangeServiceClient()

        Dim outputCoin As ExchangeService.Asset
        Dim contractAddress As String = Nothing
        Select Case coin.CoinCode.ToLower
            Case "usdc"
                outputCoin = ExchangeService.Asset.USDC
            Case "usdt"
                outputCoin = ExchangeService.Asset.USDT
            Case "eth"
                outputCoin = ExchangeService.Asset.ETH
            Case "btc"
                outputCoin = ExchangeService.Asset.BTC
            Case Else
                outputCoin = ExchangeService.Asset.ERC20Token
                contractAddress = coin.ContractAddress
        End Select

        Dim t As New ExchangeService.CreateExchangeTaskRequest With
        {
            .InputCoin = ExchangeService.Asset.USD,
            .Exchange = Exchange,
            .ExchangeApiKey = apiKey,
            .ExchangeApiSecret = apiSecret,
            .FromAddress = fromAddress,
            .ToAddress = toAddress,
            .OutputAmount = outputAmount,
            .OutputCoin = outputCoin,
            .Deadline = DateTime.Now.AddDays(5),
            .Urgency = ExchangeService.ExchangeUrgency.Level1,
            .ExternalTaskId = taskID
        }
        If Not String.IsNullOrEmpty(contractAddress) Then t.OutputContractAddress = contractAddress
        If Not String.IsNullOrEmpty(exchangeProxy) Then t.ExchangeProxy = New ExchangeService.ProxyAccount With {.RawData = exchangeProxy}

        Dim res = Await ec.CreateExchangeTaskAsync(t).ConfigureAwait(False)

        Dim ret As New ExchangeTaskResult
        ret.TaskID = res.ExchangeTaskId
        ret.EstimatedFinishDate = res.EstimatedFinishDate
        ret.State = ExchangeTaskState.New
        Return ret
    End Function

    Public Shared Async Function GetTransactionDetailsAsync(txID As String, coin As CryptoCoin, Optional extData As ExtData = Nothing) As Task(Of BlockchainDetail)
        Dim accessor = ResolveChainAccessor(coin, extData)
        Dim retval = Await accessor.GetTransactionDetailsAsync(txID, coin).ConfigureAwait(False)
        If coin.isbbEthBlockchain AndAlso retval IsNot Nothing AndAlso retval.ConfirmStatus = 4 AndAlso Not retval.blockNum.IsZero Then
            retval.ConfirmStatus = 2
        End If
        Return retval
    End Function

    Public Shared Function GetAdjustInterval(coin As CryptoCoin, Optional extData As ExtData = Nothing) As TimeSpan
        Dim accessor = ResolveChainAccessor(coin, extData)
        Return accessor.GetAdjustInterval()
    End Function

    Public Shared Async Function AdjustGasPriceAsync(TE As TransferEvent, privateKey As String, signerKey As String, coin As CryptoCoin, Optional maxGasSpeed As String = Nothing, Optional extData As ExtData = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent)
        Dim accessor = ResolveChainAccessor(coin, extData)
        Return Await accessor.AdjustGasPriceAsync(TE, privateKey, signerKey, coin, maxGasSpeed, allowDecreaseAmount).ConfigureAwait(False)
    End Function

    Public Shared Async Function ExchangeV2(fromWallet As WalletAccount, toWallet As String, amount As Decimal, outputAmount As Decimal, ClientID As Integer, fromCoin As CryptoCoin, toCoin As CryptoCoin, outputMemo As String, nominatedCoin As CryptoCoin, Anonymous As Integer, ExchangeInfo As ExchangeService.ExchangeAccountAuth, taskID As String, splitCount As Integer, interWallets As IEnumerable(Of WalletAccount), reservesAddress As String, reserveWallets As IEnumerable(Of WalletAccount), taskDestination As TaskDestination, urgency As ExchangeUrgency, withdrawToBank As Boolean, useSecondExchange As Boolean, withdrawDelay As TimeSpan, secondExchange As ExchangeAccountAuth, withdrawToBankExchangeInfo As WithdrawToBankInfo, replenishmentWallet As WalletAccount, AnonymousExchangeInfo As ExchangeService.ExchangeAccountAuth, RefundAddress As String, RefundAmount As Decimal, BlockchainNetwork As String, cardProvider As ExchangeService.CardProvider, iwa As IntermediateWyreAccount, systemFee As Decimal, MaxSlippagePercent As Decimal, DeFiAllowedRetries As Integer, MaxAmountOverride As Boolean, minAmountCoin As Decimal, customerInfo As CustomerInfo) As Task(Of ExchangeTaskResult)
        Dim client As New ExchangeService.TokensExchangeServiceClient()
        Dim Addresses As New List(Of ExchangeService.AddressInfo)

        Dim inputAmount As New AssetAmount With {
            .Amount = amount,
            .Asset = CreateAssetInfo(fromCoin)
            }

        Dim IntermediateWallets As List(Of ExchangeService.WalletAccount) = Nothing
        If interWallets IsNot Nothing AndAlso ExchangeInfo.Exchange <> ExchangeService.Exchange.Kraken Then
            IntermediateWallets = New List(Of ExchangeService.WalletAccount)()
            For Each W In interWallets
                Dim acc As New ExchangeService.WalletAccount
                acc.PrivateKey = W.privateKey
                acc.Address = Crypto.GetWalletAddress(W.privateKey, toCoin)
                acc.Network = W.coin.Network
                'acc.AddressTag = W.Tag
                IntermediateWallets.Add(acc)
                Addresses.Add(New AddressInfo With {.Address = acc.Address, .Tag = W.Tag})
            Next
            splitCount = IntermediateWallets.Count
        End If
        Dim AddressOwner As AddressOwner = Nothing
        If customerInfo IsNot Nothing Then
            AddressOwner = New AddressOwner With {
                .CountryCode = customerInfo.CountryCode,
                .FirstName = customerInfo.FName,
                .LastName = customerInfo.LName,
                .StreetName = customerInfo.Address,
                .TownName = customerInfo.City
                }

        End If
        Dim output As New AssetOutput With {
            .Amount = New AssetAmount With {
                .Amount = outputAmount,
                .Asset = CreateAssetInfo(toCoin)
                },
            .NominatedIn = CreateAssetInfo(nominatedCoin),
            .OutputAddress = toWallet,
            .Memo = outputMemo,
            .Network = If(String.IsNullOrEmpty(BlockchainNetwork), Nothing, BlockchainNetwork),
            .MinAmountCoin = minAmountCoin,
            .OutputAddressOwner = AddressOwner
            }
        Dim rWallets As New List(Of WalletAssetAmount)
        If replenishmentWallet IsNot Nothing AndAlso Not String.IsNullOrEmpty(replenishmentWallet.address) Then
            rWallets.Add(New WalletAssetAmount With {
                          .Type = WalletType.Replenishment,
                          .Amount = New AssetAmount With {
                            .Asset = CreateAssetInfo(replenishmentWallet.coin),
                            .Amount = replenishmentWallet.amount},
                          .Wallet = New ExchangeService.WalletAccount With {
                            .Address = replenishmentWallet.address,
                            .AddressTag = replenishmentWallet.Tag,
                            .PrivateKey = replenishmentWallet.privateKey
                            }
                          })
        End If
        If reserveWallets IsNot Nothing Then
            For Each rw In reserveWallets
                Dim W As New WalletAssetAmount With {
                    .Amount = New AssetAmount With {
                        .Amount = rw.amount,
                        .Asset = CreateAssetInfo(rw.coin)
                        },
                    .Type = WalletType.Reserve,
                    .Wallet = New ExchangeService.WalletAccount With {
                        .Address = rw.address,
                        .PrivateKey = rw.privateKey
                        }
                    }
                rWallets.Add(W)
                Addresses.Add(New AddressInfo With {.Address = rw.address, .Tag = rw.Tag})
            Next
        End If
        Dim FundsSource As FundsSource = FundsSource.None
        Dim source As ExchangeService.WalletAccount = Nothing
        If fromWallet IsNot Nothing AndAlso fromWallet.Tag <> "exchange" Then
            source = New ExchangeService.WalletAccount With {
            .Address = fromWallet.address,
            .PrivateKey = fromWallet.privateKey,
            .Blockchain = GetTesBlockchain(fromWallet.coin),
            .Network = fromWallet.coin.Network
            }
            Addresses.Add(New AddressInfo With {.Address = fromWallet.address, .Tag = fromWallet.Tag})
            FundsSource = FundsSource.Wallet
        ElseIf fromWallet IsNot Nothing AndAlso fromWallet.Tag = "exchange" Then
            FundsSource = FundsSource.ExchangeFunds
            If Not String.IsNullOrEmpty(fromWallet.address) Then
                source = New ExchangeService.WalletAccount With
                {
                    .Address = fromWallet.address
                }
            End If
        Else
            FundsSource = FundsSource.AwaitDeposit
        End If

        If ExchangeInfo?.Exchange = ExchangeService.Exchange.SendWyreExternal Then ExchangeInfo.Exchange = ExchangeService.Exchange.SendWyre
        If secondExchange?.Exchange = ExchangeService.Exchange.SendWyreExternal Then secondExchange.Exchange = ExchangeService.Exchange.SendWyre

        Dim req As New ExchangeService.CreateExchangeTaskRequestV2 With {
            .Addresses = If(Addresses?.Count > 0, Addresses.ToArray, Nothing),
            .ClientId = If(ClientID > 0, ClientID, Nothing),
            .ExchangeInfo = ExchangeInfo,
            .AnonymousExchangeInfo = AnonymousExchangeInfo,
            .ExternalTaskId = taskID,
            .Input = inputAmount,
            .IntermediateWallets = If(IntermediateWallets?.Count > 0, IntermediateWallets.ToArray, Nothing),
            .Output = output,
            .ReservesAddress = reservesAddress,
            .ReserveWallets = If(rWallets?.Count > 0, rWallets.ToArray, Nothing),
            .SendAnonymously = Anonymous = 2,
            .TaskDestination = taskDestination,
            .Urgency = urgency,
            .WalletFundsSource = source,
            .WithdrawDelay = withdrawDelay,
            .UseSecondExchange = useSecondExchange,
            .SecondExchangeInfo = secondExchange,
            .WithdrawToBankExchangeInfo = If(withdrawToBank, withdrawToBankExchangeInfo, Nothing),
            .RefundAddress = RefundAddress,
            .RefundAmount = RefundAmount,
            .FundsSourceInput = New FundsSourceInput With {.FundsSource = FundsSource, .Blockchain = GetTesBlockchain(fromCoin), .Network = fromCoin.Network},
            .CardProvider = cardProvider,
            .IntermediateWyreAccount = iwa,
            .UseIntermediateWyreAccount = (iwa IsNot Nothing),
            .SystemCommissionPercent = systemFee,
            .MaxSlippagePercent = MaxSlippagePercent,
            .DeFiAllowedRetries = DeFiAllowedRetries,
            .MaxAmountOverride = MaxAmountOverride
        }
        'Newtonsoft.Json.JsonConvert.SerializeObject(req,Newtonsoft.Json.Formatting.Indented)
        Dim st = ExecutionTimeLogger.Start()
        Dim res = Await client.CreateExchangeTaskV2Async(req).ConfigureAwait(False)
        Await ExecutionTimeLogger.Stop("ExchangeService.CreateExchangeTaskV2Async", st).ConfigureAwait(False)
        Dim ret As New ExchangeTaskResult
        ret.TaskID = res.ExchangeTaskId
        ret.EstimatedFinishDate = res.EstimatedFinishDate
        ret.State = ExchangeTaskState.New
        ret.DepositAddress = res.DepositAddress
        Return ret
    End Function

    Public Shared Async Function SetExchangeTaskDepositDetails(ticketID As Integer, txID As String) As Task
        Dim client As New ExchangeService.TokensExchangeServiceClient()
        Dim req As New ExchangeTaskDepositDetails() With {
            .ExchangeTaskId = ticketID,
            .TxId = txID
            }
        Await client.SetExchangeTaskDepositDetailsAsync(req).ConfigureAwait(False)
    End Function

    Public Shared Function CreateAssetInfo(coin As CryptoCoin) As AssetInfo
        Dim ret As New AssetInfo
        Select Case coin.CoinCode.ToLower
            Case "btc"
                ret.Asset = Asset.BTC
            Case "eth"
                ret.Asset = Asset.ETH
            Case "usdc"
                ret.Asset = Asset.USDC
            Case "usdt"
                ret.Asset = Asset.USDT
            Case "xmr"
                ret.Asset = Asset.XMR
            Case "usd"
                ret.Asset = Asset.USD
            Case "gbp"
                ret.Asset = Asset.GBP
            Case "eur"
                ret.Asset = Asset.EUR
            Case "trx"
                ret.Asset = Asset.TRX
            Case "zil"
                ret.Asset = Asset.ZIL
            Case "etc"
                ret.Asset = Asset.ETC
            Case "xrp"
                ret.Asset = Asset.XRP
            Case "ltc"
                ret.Asset = Asset.LTC
            Case "doge"
                ret.Asset = Asset.DOGE
            Case "kda"
                ret.Asset = Asset.KDA
            Case "kas"
                ret.Asset = Asset.KAS
            Case "bel"
                ret.Asset = Asset.BEL
            Case "lky"
                ret.Asset = Asset.LKY
            Case Else
                'ret.Asset = Asset.ERC20Token
                'ret.ContractAddress = coin.ContractAddress
                ret.CoinCode = coin.CoinCode
        End Select
        Return ret
    End Function

    Private Shared Function GetTesBlockchain(coin As CryptoCoin) As Blockchain
        If coin.isBtcBlockchain() Then Return ExchangeService.Blockchain.BTC
        If coin.isbbEthBlockchain() Then Return ExchangeService.Blockchain.BBMainNet
        If coin.isEthBlockchain() Then Return ExchangeService.Blockchain.EthereumMainnet
        If coin.isMoneroBlockchain() Then Return ExchangeService.Blockchain.Monero
        If coin.isTronBlockchain() Then Return ExchangeService.Blockchain.Tron
        If coin.isDogeBlockchain() Then Return ExchangeService.Blockchain.DOGE
        If coin.isLtcBlockchain() Then Return Blockchain.LTC
        If coin.isEtcBlockchain Then Return Blockchain.ETC
        If coin.isBelBlockchain() Then Return Blockchain.BEL
        If coin.isLkyBlockchain() Then Return Blockchain.LKY
        'If isStellarBlockchain() Then Return ExchangeService.Blockchain.Stellar 
        Return Blockchain.None
    End Function

    Public Shared Async Function CancelTask(taskID As Integer) As Task
        Dim client As New ExchangeService.TokensExchangeServiceClient()
        Await client.CancelTaskAsync(taskID).ConfigureAwait(False)
    End Function

    Public Shared Function GetWalletAddress(pk As String, coin As CryptoCoin, Optional extData As ExtData = Nothing) As String
        Dim accessor = ResolveChainAccessor(coin, extData)
        Return accessor.GetWalletAddress(pk, coin).GetAwaiter().GetResult()
    End Function

    Public Shared Async Function GetWalletDetails(walletAddress As String, coins As List(Of CryptoCoin)) As Task(Of WalletDetails)
        If coins Is Nothing OrElse Not coins.Any() Then Return New WalletDetails("Empty coins")
        Try
            Dim natCoin = coins.FirstOrDefault(Function(x) x.IsNative)
            Dim isContract = False
            Dim ica = TryCast(ResolveChainAccessor(coins.First()), IIsContractAddress)
            If (ica IsNot Nothing) Then
                Try
                    isContract = Await ica.IsContractAddress(walletAddress)
                Catch ex As Exception
                    Return New WalletDetails($"Failed to determine whether the address is a contract. Error: {ex.Message}")
                End Try
            Else
                Return New WalletDetails("Can not determine whether the address is a contract")
            End If

            Dim coinList = If(isContract, {natCoin}.ToList(), coins)

            Dim gwt = TryCast(ResolveChainAccessor(coins.First()), IGetWalletTransactions)
            If (gwt IsNot Nothing) Then
                Dim wInfo = Await gwt.GetWalletTransactionsAsync(walletAddress, coinList)
                wInfo.IsContract = isContract
                Return wInfo
            Else
                Return New WalletDetails("GetWalletTransactions Not implemented for this network")
            End If
        Catch ex As Exception
            Dim msg As String = ""
            Dim e As Exception = ex
            Do While e IsNot Nothing
                msg &= e.Message & Environment.NewLine
                e = e.InnerException
            Loop
            Return New WalletDetails(msg)
        End Try
    End Function

    Public Shared Property RecommendedGasPrice(gasSpeed As String) As BigInteger
        Get
            Dim accessor As EthAccessor = ResolveChainAccessor(CryptoCoin.NetworkEth)
            Return accessor.GetEth.RecommendedGasPrice(gasSpeed)
        End Get
        Set(value As BigInteger)
            Dim accessor As EthAccessor = ResolveChainAccessor(CryptoCoin.NetworkEth)
            accessor.GetEth.RecommendedGasPrice(gasSpeed) = value
        End Set
    End Property
    Public Shared Property RecommendedFeeRate(gasSpeed As String) As BigInteger
        Get
            Dim accessor As BlockchainAccess.Bitcoin.BitcoinAccessor = ResolveChainAccessor(CryptoCoin.NetworkBtc)
            Return accessor.GetRecommendedFeeRates(gasSpeed)
        End Get
        Set(value As BigInteger)
            Dim accessor As BlockchainAccess.Bitcoin.BitcoinAccessor = ResolveChainAccessor(CryptoCoin.NetworkBtc)
            accessor.GetRecommendedFeeRates(gasSpeed) = value
        End Set
    End Property
    Public Shared Async Function GetGasPrices() As Task(Of Dictionary(Of String, BigInteger))
        Dim accessor As EthAccessor = ResolveChainAccessor(CryptoCoin.NetworkEth)
        Return Await accessor.GetEth.GetGasPrices().ConfigureAwait(False)
    End Function

    Public Shared Async Function MintCoin(coin As CryptoCoin, address As String, amount As Decimal, id As String) As Task(Of Integer)
        Dim client As New ExchangeService.TokensExchangeServiceClient()
        Dim req As New MintTokensRequest
        req.Id = id
        req.Address = address
        req.Amount = amount
        req.ContractAddress = If(String.IsNullOrEmpty(coin.bbContractAddress), coin.ContractAddress, coin.bbContractAddress) ' use bbContractAddress if coin is eth/btc blockchain (has bbContractAddress filled in) and if coin is bb blockchain then use ContractAddress instead 
        req.Blockchain = Blockchain.BBMainNet
        'req.Id = requiestID

        Dim resp = Await client.MintTokensAsync(req).ConfigureAwait(False)
        Return resp.TaskId

    End Function

    Public Shared Async Function WithdrawFundsV2(accountId As Integer, taskID As String, toWallet As String, amount As Decimal, clientID As Integer, fromCoin As CryptoCoin, toCoin As CryptoCoin, nominatedCoin As CryptoCoin) As Task(Of Integer)
        Dim client = CreateExchangeService()

        Dim inputAmount = New AssetAmount With {
            .Amount = amount,
            .Asset = CreateAssetInfo(fromCoin)
            }

        Dim output = New AssetOutput With {
           .Amount = New AssetAmount With {
               .Amount = -1,
               .Asset = CreateAssetInfo(toCoin)
               },
           .NominatedIn = CreateAssetInfo(nominatedCoin),
           .OutputAddress = toWallet,
           .Network = nominatedCoin.Network
           }

        Dim req = New WithdrawFundsV2Request With
        {
            .AccountId = accountId,
            .ExternalTaskId = taskID,
            .Input = inputAmount,
            .Output = output
        }

        Dim resp = Await client.WithdrawFundsV2Async(req).ConfigureAwait(False)
        Return resp.ExchangeTaskId
    End Function

    Public Shared Async Function BurnCoin(coin As CryptoCoin, address As String, amount As Decimal, id As String) As Task(Of Integer)
        Dim client As New ExchangeService.TokensExchangeServiceClient()
        Dim req As New BurnTokensRequest
        req.Id = id
        req.Address = address
        req.Amount = amount
        req.ContractAddress = If(String.IsNullOrEmpty(coin.bbContractAddress), coin.ContractAddress, coin.bbContractAddress) ' use bbContractAddress if coin is eth/btc blockchain (has bbContractAddress filled in) and if coin is bb blockchain then use ContractAddress instead 
        req.Blockchain = Blockchain.BBMainNet

        Dim resp = Await client.BurnTokensAsync(req).ConfigureAwait(False)
        Return resp.TaskId

    End Function

    Public Shared Function GetFeeRates(coin As CryptoCoin, Optional extData As ExtData = Nothing) As Task(Of Dictionary(Of String, BigInteger))
        Dim accessor = ResolveChainAccessor(coin, extData)
        Return accessor.GetFeeRates()
    End Function

    Public Shared Function GetRecommendedFeeRates(coin As CryptoCoin, Optional extData As ExtData = Nothing) As IDictionary(Of String, Decimal)
        Dim accessor = ResolveChainAccessor(coin, extData)
        Return accessor.GetRecommendedFeeRates()
    End Function

    Public Shared Function GetGasMultiplier(coinCode As String, network As String, Optional extData As ExtData = Nothing) As Decimal
        Dim accessor = ResolveChainAccessor(network, extData)
        Return accessor.GetGasMultiplier(coinCode)

        'Select Case coinCode.ToLower
        '    Case "usdc", "usdt", "dai", "wbtc"
        '        Return 75000
        '    Case "eth"
        '        Return 21000
        '    Case "btc"
        '        Return 400
        '    Case Else
        '        Return 75000
        'End Select
        'Return 0
    End Function

    Public Shared Function MintNft(req As MintNftRequestData) As Task(Of NftService.MintTaskResult)
        Dim client = ApiClientFactory.GetNftServiceClient()
        Dim r = ObjectMapper.ToNftWcf(req)
        Return client.MintTokensAsync(r)
    End Function

    Public Shared Function GetMintNftTaskStatus(taskId As Integer) As Task(Of NftService.MintTaskStatusResult)
        Dim client = ApiClientFactory.GetNftServiceClient()
        Return client.GetMintTaskStatusAsync(taskId)
    End Function

    Public Shared Function GetNftDistribution(nftContract As eNftContractType, contractTokenId As Long) As Task(Of NftService.TokenDistributionDto)
        Dim client = ApiClientFactory.GetNftServiceClient()
        Return client.GetTokenDistributionsAsync(New NftService.GetTokenDistributionRequest With
            {
                .NftContract = ObjectMapper.ToNftWcf(nftContract),
                .ContractTokenId = contractTokenId
            })
    End Function

    Public Shared Function GetNftDistribution(tokenId As Integer) As Task(Of NftService.TokenDistributionDto)
        Dim client = ApiClientFactory.GetNftServiceClient()
        Return client.GetTokenDistributionsByTokenIdAsync(New NftService.GetTokenDistributionByTokendIdRequest With
            {
                .TokenId = tokenId
            })
    End Function

    Public Shared Function NormalizeDestinationAddress(toAddress As String, toCoin As CryptoCoin, providerNetwork As String, Optional extData As ExtData = Nothing) As String
        Dim accessor = ResolveChainAccessor(providerNetwork, extData)
        Return accessor.NormalizeToAddress(toAddress, toCoin)
    End Function

    Public Shared Function GetAddressVariants(coin As CryptoCoin, address As String, Optional extData As ExtData = Nothing) As List(Of String)
        Dim avp = TryCast(ResolveChainAccessor(coin, extData), IAddressVariants)
        If avp Is Nothing Then Return New List(Of String) From {address}
        Return avp.GetAddressVariants(address)
    End Function

    Public Shared Function GetWyreMasterAcc(extData As ExtData) As Task(Of WyreApi.Model.AccountInfo)
        Dim accessor = DirectCast(ResolveChainAccessor(CryptoCoin.NetworkWyre, extData), Wyre.WyreAccessor)
        Return accessor.GetMasterAcc()
    End Function

    Public Shared Async Function GetWyreMasterAccConsolidationAddress(extData As ExtData) As Task(Of String)
        Dim ma = Await GetWyreMasterAcc(extData).ConfigureAwait(False)
        Return ma.Srn
    End Function

    Public Shared Async Function GetWyreMasterAccDepositAddress(extData As ExtData, network As String) As Task(Of String)
        Dim ma = Await GetWyreMasterAcc(extData).ConfigureAwait(False)
        Return ma.DepositAddresses(network.ToUpper())
    End Function

    Public Shared Function ListBinanceBalancesV2() As Task(Of ListBalancesResult)
        Dim ec = ApiClientFactory.GetTokensExchangeService()
        Return ec.ListBinanceBalancesV2Async(New ListBalancesRequest With {.IncludeCarousel = True})
    End Function

    Public Shared Function AccessorExists(coin As CryptoCoin, extData As ExtData) As Boolean
        Try
            Dim accessor = ResolveChainAccessor(coin, extData)
            Return accessor IsNot Nothing
        Catch ex As Exception

        End Try
        Return False
    End Function

    Public Shared Function CreateExchangeService() As TokensExchangeServiceClient
        Dim ec = New ExchangeService.TokensExchangeServiceClient()
        Return ec
    End Function

    Public Shared Function ParseKadenaAddressChain(address As String) As AddressChain
        Dim accessor = DirectCast(ResolveChainAccessor(CryptoCoin.NetworkKda), KadenaAccessor)
        Return accessor.ParseAddressChain(address)
    End Function

    Public Shared Async Function SignTransaction(coin As CryptoCoin, privateKey As String, te As TransferEvent, Optional extData As ExtData = Nothing) As Task(Of TransferEvent)
        Dim accessor = ResolveChainAccessor(coin, extData)
        Return Await accessor.SignTransaction(coin, privateKey, te).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetExchangeServiceMaximumAmount(ExchangeInfo As ExchangeService.ExchangeAccountAuth) As Task(Of Decimal)
        Dim client As New ExchangeService.TokensExchangeServiceClient()
        Dim req As New ExchangeService.GetMaximumExchangeAmountRequest()
        req.ExchangeInfo = ExchangeInfo
        Dim res = Await client.GetMaximumExchangeAmountAsync(req).ConfigureAwait(False)
        Return res.AmountUsd
    End Function

    Public Shared Async Function GetBlockInfo(network As String, blockNum As BigInteger, blockHash As String, Optional extData As ExtData = Nothing) As Task(Of BlockInfo)
        Dim accessor = ResolveChainAccessor(network, extData)
        Dim ica = TryCast(accessor, IGetBlockInfo)
        If ica Is Nothing Then Throw New Exception($"GetBlockInfo method is not implemented for {network} blockchain")
        Dim ret = Await ica.GetBlockInfo(blockNum, blockHash).ConfigureAwait(False)
        If ret IsNot Nothing Then
            ret.Network = network
            ret.Chain = If(extData?.VariantId, 0)
        End If
        Return ret
    End Function

    Public Shared Function IsBitcoinLikeNetwork(network As String) As Boolean
        Dim accessor = ResolveChainAccessor(network)

        Return accessor.GetType().IsAssignableFrom(GetType(BitcoinAccessor)) OrElse accessor.GetType().IsSubclassOf(GetType(BitcoinAccessor))
    End Function

    Public Shared Function IsEthLikeNetwork(network As String) As Boolean
        Dim accessor = ResolveChainAccessor(network)

        Return accessor.GetType().IsAssignableFrom(GetType(EthAccessor)) OrElse accessor.GetType().IsSubclassOf(GetType(EthAccessor))
    End Function

    Public Shared Function GetReliablleConfirmationCount(coin As CryptoCoin) As Integer
        Dim accessor = ResolveChainAccessor(coin, Nothing)
        Return accessor.GetReliableConfirmationCount()
    End Function

End Class

<Serializable>
Public Class ChainAccessorNotFoundException
    Inherits Exception

    Public Sub New(Optional network As String = Nothing)
        MyBase.New($"Chain accessor not found{If(String.IsNullOrEmpty(network), "", $" for network {network})")}")
    End Sub

    Public Sub New(message As String, innerException As Exception)
        MyBase.New(message, innerException)
    End Sub

    Protected Sub New(info As SerializationInfo, context As StreamingContext)
        MyBase.New(info, context)
    End Sub
End Class

<Serializable>
Public Class NewWallet
    Public Property address As String
    Public Property privateKey As String
    Public Property signerKey As String
    Public Property walletData As String
    Public Property network As String
End Class

'Public Class Wrap1(Of T1 As System.ServiceModel.ClientBase(Of TChannel), TChannel As Class)
'    Implements IDisposable

'    Private disposedValue As Boolean

'    Protected Overridable Sub Dispose(disposing As Boolean)
'        If Not disposedValue Then
'            If disposing Then
'                ' TODO: dispose managed state (managed objects)
'            End If

'            ' TODO: free unmanaged resources (unmanaged objects) and override finalizer
'            ' TODO: set large fields to null
'            disposedValue = True
'        End If
'    End Sub

'    ' ' TODO: override finalizer only if 'Dispose(disposing As Boolean)' has code to free unmanaged resources
'    ' Protected Overrides Sub Finalize()
'    '     ' Do not change this code. Put cleanup code in 'Dispose(disposing As Boolean)' method
'    '     Dispose(disposing:=False)
'    '     MyBase.Finalize()
'    ' End Sub

'    Public Sub Dispose() Implements IDisposable.Dispose
'        ' Do not change this code. Put cleanup code in 'Dispose(disposing As Boolean)' method
'        Dispose(disposing:=True)
'        GC.SuppressFinalize(Me)
'    End Sub
'End Class