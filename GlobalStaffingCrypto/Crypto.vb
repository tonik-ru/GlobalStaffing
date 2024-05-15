Imports System.CodeDom
Imports System.Numerics
Imports System.Runtime.Serialization
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.BlockchainAccess
Imports GlobalStaffingCrypto.BlockchainAccess.Kadena
Imports GlobalStaffingCrypto.ExchangeService
Imports GlobalStaffingCrypto.Models
Imports GlobalStaffingCrypto.Services
Imports Nethereum.Hex.HexTypes

Public Class Crypto
    Public Const DefaultKDAChain = 2

    Protected Shared _Eth As New EthBase
    Protected Shared _bbEth As New bbEth
    Protected Shared EthMultiSig As New EthMultiSig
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

    Public Shared ReadOnly Property Eth As EthBase
        Get
            Return _Eth
        End Get
    End Property
    Public Shared ReadOnly Property bbEth As EthBase
        Get
            Return _bbEth
        End Get
    End Property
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
        Dim cList As List(Of CryptoCoin)
        cList = New List(Of CryptoCoin)(coins.Where(Function(x) x.CoinCode.ToLower = "btc"))
        If cList.Count > 0 Then
            'TODO add Bitcoin code if need
        End If
        cList = New List(Of CryptoCoin)(coins.Where(Function(x) x.isbbEthBlockchain))
        If cList.Count > 0 Then
            Dim lst = Await bbEth.GetTransactionHistoryAsync({incomingAddress}.ToList, cList, startDate, endDate).ConfigureAwait(False)
            If lst?.Count > 0 Then
                teList.AddRange(lst)
            End If
        End If
        cList = New List(Of CryptoCoin)(coins.Where(Function(x) x.isEthBlockchain))
        If cList.Count > 0 Then
            Dim lst = Await Eth.GetTransactionHistoryAsync({incomingAddress}.ToList, cList, startDate, endDate).ConfigureAwait(False)
            If lst?.Count > 0 Then
                teList.AddRange(lst)
            End If
        End If

        Return teList
    End Function
    Public Shared Async Function GetTransactionByHash(coin As CryptoCoin, txID As String, Optional extData As ExtData = Nothing) As Task(Of TransferEvent)
        Dim accessor = ResolveChainAccessor(coin, extData)
        If accessor IsNot Nothing Then
            Return Await accessor.GetTransactionByHash(coin, txID).ConfigureAwait(False)
        ElseIf coin.isBtcBlockchain Then
            Dim bD = Await Bitcoin.GetTransactionDetailsAsync(txID, coin).ConfigureAwait(False)
            If bD IsNot Nothing Then
                Dim te = New TransferEvent(coin, txID) With {
                                                .Amount = bD.amount,
                                                .From = bD.From,
                                                .GasLimit = bD.gasLimit,
                                                .GasPrice = bD.gasPrice,
                                                .Nonce = bD.Nonce,
                                                .RawBtcTx = Nothing,
                                                .[To] = bD.To,
                                                .BlockNumber = bD.blockNum
                }
                Return te
            Else
                Return Nothing
            End If
        ElseIf coin.isbbEthBlockchain Then
            Dim T = Await bbEth.GetTransactionByHash(txID).ConfigureAwait(False)
            If T IsNot Nothing Then
                Return New TransferEvent(coin, T)
            Else
                Return Nothing
            End If
        ElseIf coin.isEthBlockchain Then
            Dim T = Await Eth.GetTransactionByHash(txID).ConfigureAwait(False)
            If T IsNot Nothing Then
                Return New TransferEvent(coin, T)
            Else
                Return Nothing
            End If
        End If
        Throw New ChainAccessorNotFoundException()
    End Function

    Public Shared Async Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent))
        Dim teList As New List(Of TransferEvent)
        Dim cList As List(Of CryptoCoin)
        cList = New List(Of CryptoCoin)(coins.Where(Function(x) x.isBtcBlockchain))
        If cList.Count > 0 Then
            Dim lst = Await Bitcoin.GetNewTransactionsAsync(incomingAddress, cList, startDate, startBlock).ConfigureAwait(False)
            If lst?.Count > 0 Then
                teList.AddRange(lst)
            End If
        End If
        cList = New List(Of CryptoCoin)(coins.Where(Function(x) x.isbbEthBlockchain))
        If cList.Count > 0 Then
            Dim lst = Await bbEth.GetNewTransactionsAsync(incomingAddress, cList, startDate, startBlock).ConfigureAwait(False)
            If lst?.Count > 0 Then
                teList.AddRange(lst)
            End If
        End If
        cList = New List(Of CryptoCoin)(coins.Where(Function(x) x.isEthBlockchain))
        If cList.Count > 0 Then
            Dim lst = Await Eth.GetNewTransactionsAsync(incomingAddress, cList, startDate, startBlock).ConfigureAwait(False)
            If lst?.Count > 0 Then
                teList.AddRange(lst)
            End If
        End If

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
        If accessor IsNot Nothing Then
            Return Await accessor.FindStartBlock(dt, BigInteger.Zero).ConfigureAwait(False)
        ElseIf coin.isBtcBlockchain Then
            Return Await Bitcoin.FindStartBlock(dt, BigInteger.Zero).ConfigureAwait(False)
        ElseIf coin.isbbEthBlockchain Then
            Return Await bbEth.FindStartBlock(dt, BigInteger.Zero).ConfigureAwait(False)
        ElseIf coin.isEthBlockchain Then
            Return Await Eth.FindStartBlock(dt, BigInteger.Zero).ConfigureAwait(False)
        End If
        Throw New ChainAccessorNotFoundException()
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
        If accessor IsNot Nothing Then
            Return Await accessor.GetBlockTransactionsAsync(coins, startBlock, endBlock, getIncoming, getOutgoing).ConfigureAwait(False)
        ElseIf fCoin.isBtcBlockchain Then
            Return Await Bitcoin.GetBlockTransactionsAsync(startBlock, endBlock, getIncoming, getOutgoing).ConfigureAwait(False)
        ElseIf fCoin.isbbEthBlockchain Then
            Return Await bbEth.GetBlockTransactionsAsync(coins, startBlock, endBlock, getIncoming, getOutgoing).ConfigureAwait(False)
        ElseIf fCoin.isEthBlockchain Then
            Return Await Eth.GetBlockTransactionsAsync(coins, startBlock, endBlock, getIncoming, getOutgoing).ConfigureAwait(False)
        End If
        Throw New ChainAccessorNotFoundException()
    End Function

    Public Shared Async Function GetAllTransactionsAsync(AddressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True, Optional extData As ExtData = Nothing) As Task(Of List(Of TransferEvent))
        For i As Integer = 1 To 3
            Try
                Dim teList As New List(Of TransferEvent)
                Dim cList As List(Of CryptoCoin)
                cList = New List(Of CryptoCoin)(coins.Where(Function(x) x.isBtcBlockchain))
                If cList.Count > 0 Then
                    Dim lst = Await Bitcoin.GetAllTransactionsAsync(AddressList, coins, startDate, startBlock, endBlock, getIncoming, getOutgoing).ConfigureAwait(False)
                    If lst?.Count > 0 Then
                        teList.AddRange(lst)
                    End If
                End If
                cList = New List(Of CryptoCoin)(coins.Where(Function(x) x.isbbEthBlockchain))
                If cList.Count > 0 Then
                    Dim lst = Await bbEth.GetAllTransactionsAsync(AddressList, cList, startDate, startBlock, endBlock, getIncoming, getOutgoing).ConfigureAwait(False) ' TODO: add GetAllTransactionsAsync code for bbEth to get bb specific transactions
                    If lst?.Count > 0 Then
                        teList.AddRange(lst)
                    End If
                End If
                cList = New List(Of CryptoCoin)(coins.Where(Function(x) x.isEthBlockchain))
                If cList.Count > 0 Then
                    Dim lst = Await Eth.GetAllTransactionsAsync(AddressList, cList, startDate, startBlock, endBlock, getIncoming, getOutgoing).ConfigureAwait(False)
                    If lst?.Count > 0 Then
                        teList.AddRange(lst)
                    End If
                End If

                For Each ba In GetAccessorsForCoins(coins, extData)
                    Dim baCoins = coins.Where(Function(x) ba.IsValidCoin(x)).ToList()
                    If Not baCoins.Any() Then
                        Continue For
                    End If
                    Dim lst = Await ba.GetAllTransactionsAsync(AddressList, baCoins, startDate, startBlock, endBlock, getIncoming, getOutgoing).ConfigureAwait(False)
                    teList.AddRange(lst)
                Next

                Return teList
            Catch ex As Net.WebException When (i < 3 AndAlso ex.ToString.Contains("Unable to connect to the remote server"))
            End Try
        Next
        Return Nothing
    End Function

    Public Shared Function GetWaitAdjustCancelled(coin As CryptoCoin, Optional extData As ExtData = Nothing) As Boolean
        Dim accessor = ResolveChainAccessor(coin, extData)
        If accessor IsNot Nothing Then
            Return accessor.GetWaitAdjustCancelled()
        End If
        Return True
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
        Return Await Eth.GetActiveWalletsAsync(incomingAddresses, startBlock, endBlock).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetActiveWalletsAsync(coin As CryptoCoin, incomingAddresses As List(Of String), startBlock As ULong, endBlock As ULong) As Task(Of List(Of String))
        Dim accessor = ResolveChainAccessor(coin)
        If accessor IsNot Nothing Then
            Return Await accessor.GetActiveWalletsAsync(incomingAddresses, startBlock, endBlock).ConfigureAwait(False)
        ElseIf coin.isEthBlockchain Then
            Return Await Eth.GetActiveWalletsAsync(incomingAddresses, startBlock, endBlock).ConfigureAwait(False)
        ElseIf coin.isBtcBlockchain Then
            Return Await Bitcoin.GetActiveWalletsAsync(incomingAddresses, startBlock, endBlock).ConfigureAwait(False)
        End If
        Throw New ChainAccessorNotFoundException()
    End Function

    Public Shared Async Function SendTransaction(coin As CryptoCoin, privateKey As String, TE As TransferEvent, Optional extData As ExtData = Nothing) As Task(Of TransferEvent)
        Dim accessor = ResolveChainAccessor(coin, extData)
        If accessor IsNot Nothing Then
            Return Await accessor.SendTransaction(privateKey, TE).ConfigureAwait(False)
        ElseIf coin.isBtcBlockchain Then
            Return Await Bitcoin.SendTransaction(TE).ConfigureAwait(False)
        ElseIf coin.isbbEthBlockchain Then
            Return Await bbEth.SendTransaction(privateKey, TE).ConfigureAwait(False)
        Else
            Return Await Eth.SendTransaction(privateKey, TE).ConfigureAwait(False)
        End If
        Throw New ChainAccessorNotFoundException()
    End Function

    Public Shared Async Function PrepareSendAsync(fromAddress As String, privateKey As String, signerKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, possibleTxID As String, Optional Nonce As HexBigInteger = Nothing, Optional gasLimit As HexBigInteger = Nothing, Optional extData As ExtData = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent)
        Dim accessor = ResolveChainAccessor(coin, extData)
        If accessor IsNot Nothing Then
            Try
                Dim te = Await accessor.PrepareSendAsync(fromAddress, privateKey, signerKey, toAddress, coin, amount, gasSpeed, possibleTxID, Nonce?.Value, gasLimit?.Value, allowDecreaseAmount).ConfigureAwait(False)
                Return te
            Catch ex As Exception
                If ex.Message = "Error while building transaction" Then
                    Return New TransferEvent(ex.InnerException)
                End If
                Return New TransferEvent(ex)
            End Try
        ElseIf coin.isBtcBlockchain Then
            Try
                Dim te = Await Bitcoin.PrepareSend2Async(fromAddress, privateKey, toAddress, coin, amount, gasSpeed, fee:=gasLimit, allowDecreaseAmount:=allowDecreaseAmount).ConfigureAwait(False)
                Return te
            Catch ex As Exception
                If ex.Message = "Error while building transaction" Then
                    Return New TransferEvent(ex.InnerException)
                End If
                Return New TransferEvent(ex)
            End Try
        ElseIf coin.isEthBlockchain Then
            Try
                If Not String.IsNullOrEmpty(possibleTxID) Then
                    Dim details = Await Eth.GetTransactionDetailsAsync(possibleTxID, coin).ConfigureAwait(False)
                    If details IsNot Nothing Then
                        Dim te1 = New TransferEvent(coin, possibleTxID)
                        te1.From = fromAddress
                        te1.To = toAddress
                        te1.Amount = amount
                        Return te1
                    End If
                End If
                Dim te As TransferEvent
                If Not String.IsNullOrEmpty(signerKey) Then
                    te = Await EthMultiSig.SendMultisigAsync(fromAddress, privateKey, signerKey, toAddress, coin, amount, gasSpeed, Nonce:=Nonce, gasLimit:=gasLimit).ConfigureAwait(False)
                Else
                    te = Await Eth.PrepareSendAsync(fromAddress, privateKey, toAddress, coin, amount, gasSpeed, Nonce:=Nonce, gasLimit:=gasLimit).ConfigureAwait(False)
                End If
                Return te
            Catch ex As Exception
                If ex.Message = "Error while building transaction" Then
                    Return New TransferEvent(ex.InnerException)
                End If
                Return New TransferEvent(ex)
            End Try
        ElseIf coin.isbbEthBlockchain Then
            Try
                Dim bbcoin = coin
                'If bbcoin.CoinCode.ToLower = "bbeth" Then
                '    bbcoin = bbEth.bbethcoin
                'End If
                If Not String.IsNullOrEmpty(possibleTxID) Then
                    Dim details = Await bbEth.GetTransactionDetailsAsync(possibleTxID, bbcoin).ConfigureAwait(False)
                    If details IsNot Nothing Then
                        Dim te1 = New TransferEvent(bbcoin, possibleTxID)
                        te1.From = fromAddress
                        te1.To = toAddress
                        te1.Amount = amount
                        Return te1
                    End If
                End If
                Return Await bbEth.PrepareSendAsync(fromAddress, privateKey, toAddress, bbcoin, amount, gasSpeed, Nonce:=Nonce, gasLimit:=gasLimit).ConfigureAwait(False)
            Catch ex As Exception
                If ex.Message = "Error while building transaction" Then
                    Return New TransferEvent(ex.InnerException)
                End If
                Return New TransferEvent(ex)
            End Try
        End If

        Throw New ChainAccessorNotFoundException()
    End Function

    Public Shared Async Function PeriodicMaintenance() As Task
        Await Eth.PeriodicMaintenance
        Await bbEth.PeriodicMaintenance
    End Function

    Public Shared Async Function GetBalanceAsync(incomingAddress As String, coin As CryptoCoin, Optional blockNumber As ULong = 0, Optional extData As ExtData = Nothing) As Task(Of BigInteger)
        Dim accessor = ResolveChainAccessor(coin, extData)
        If accessor IsNot Nothing Then
            Return Await accessor.GetBalanceAsync(incomingAddress, coin).ConfigureAwait(False)
        ElseIf coin.isBtcBlockchain Then
            Return Await Bitcoin.GetBalanceAsync(incomingAddress, coin).ConfigureAwait(False)
        ElseIf coin.isEthBlockchain Then
            Return Await Eth.GetBalanceAsync(incomingAddress, coin).ConfigureAwait(False)
        Else
            'If coin.CoinCode.ToLower = "bbeth" Then
            '    Return Await bbEth.GetBalanceAsync(incomingAddress, bbEth.bbethcoin).ConfigureAwait(False)
            'End If
            Return Await bbEth.GetBalanceAsync(incomingAddress, coin).ConfigureAwait(False)
        End If
        Throw New ChainAccessorNotFoundException()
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
        If accessor IsNot Nothing Then
            Await accessor.PopulateCoinDecimalsAsync(coin).ConfigureAwait(False)
        ElseIf coin.isEthBlockchain Then
            Await Eth.GetDecimalsAsync(coin).ConfigureAwait(False)
        ElseIf coin.isbbEthBlockchain Then
            Await bbEth.GetDecimalsAsync(coin).ConfigureAwait(False)
        End If
        Throw New ChainAccessorNotFoundException()
    End Function

    Public Shared Async Function GetEstimateTransactionFeeAsync(privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, speed As String, Optional extData As ExtData = Nothing) As Task(Of BigInteger)
        Dim accessor = ResolveChainAccessor(coin, extData)
        If accessor IsNot Nothing Then
            Return Await accessor.GetEstimateTransactionFeeAsync(privateKey, toAddress, coin, amount, speed).ConfigureAwait(False)
        ElseIf coin.isEthBlockchain Then
            Return Await Eth.EstimateFeeAsync(privateKey, toAddress, coin, amount, speed).ConfigureAwait(False)
        ElseIf coin.isbbEthBlockchain Then
            Return Await bbEth.EstimateFeeAsync(privateKey, toAddress, coin, amount, speed).ConfigureAwait(False)
        ElseIf coin.isBtcBlockchain Then
            Return Await Bitcoin.EstimateFeeAsync(privateKey, toAddress, amount, speed).ConfigureAwait(False)
        End If
        Throw New ChainAccessorNotFoundException()
    End Function

    Public Shared Async Function GetTransactionStatusAsync(TE As TransferEvent, pk As String, coin As CryptoCoin, Optional ConfirmationsNeeded As Integer = -1, Optional extData As ExtData = Nothing) As Task(Of TransactionStatusResult)
        Dim accessor = ResolveChainAccessor(coin, extData)
        If accessor IsNot Nothing Then
            Return Await accessor.GetTransactionStatusAsync(TE, pk, coin, ConfirmationsNeeded).ConfigureAwait(False)
        ElseIf coin.isBtcBlockchain Then
            Return Await Bitcoin.GetTransactionStatusAsync(TE, pk, coin, ConfirmationsNeeded).ConfigureAwait(False)
        ElseIf coin.isbbEthBlockchain Then
            Return Await bbEth.GetTransactionStatusAsync(TE, pk, coin, 0).ConfigureAwait(False)
        Else
            Return Await Eth.GetTransactionStatusAsync(TE, pk, coin, ConfirmationsNeeded).ConfigureAwait(False)
        End If
        Throw New ChainAccessorNotFoundException()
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
                acc.Address = Eth.GetWalletAddress(W.privateKey)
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
            .SendWyreBankPaymentMethod = If(bankExchange = ExchangeService.Exchange.SendWyre OrElse exchangeID = ExchangeService.Exchange.SendWyre, BankSettings, Nothing),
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
        If coin.isEthBlockchain Then
            Dim receipt = Await Eth.GetTransactionReceiptAsync(coin, txID).ConfigureAwait(False)
            If receipt Is Nothing Then Return Nothing
            Return receipt.Status.Value.IsOne
        ElseIf coin.isbbEthBlockchain Then
            Dim receipt = Await bbEth.GetTransactionReceiptAsync(coin, txID).ConfigureAwait(False)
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

    Public Shared Async Function GetExchangeStatusAsync(exchangeTaskID As Integer, chargeNetworkFee As Boolean, Optional waitTime As Integer = 0) As Task(Of ExchangeTaskResult)
        Dim ec As New ExchangeService.TokensExchangeServiceClient()
        Dim req = New ExchangeService.GetExchangeTaskStatusRequest With {.ExchangeTaskId = exchangeTaskID, .MaxWaitSeconds = waitTime}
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
                    .TxId = T.TxId
                    }
                ret.Transactions.Add(tt)
            Next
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

    Public Shared Async Function GetLastBlockAsync(coin As CryptoCoin, Optional extData As ExtData = Nothing) As Task(Of ULong)
        Dim accessor = ResolveChainAccessor(coin, extData)
        If accessor IsNot Nothing Then
            Return Await accessor.GetLastBlockAsync().ConfigureAwait(False)
        ElseIf coin.isEthBlockchain Then
            Return Await Eth.GetParityLastBlockAsync().ConfigureAwait(False)
        ElseIf coin.isbbEthBlockchain Then
            Return Await bbEth.GetParityLastBlockAsync().ConfigureAwait(False)
        ElseIf coin.isBtcBlockchain Then
            Return Await Bitcoin.GetBitcoreLastBlockAsync().ConfigureAwait(False)
        End If
        Throw New ChainAccessorNotFoundException()
    End Function

    Public Shared Async Function FindTransactionAsync(blockAfter As Decimal, fromAddress As String, destAddress As String, coin As CryptoCoin, amount As Decimal) As Task(Of String)
        If coin.isEthBlockchain Then
            Dim T = Await Eth.FindTransactionAsync(blockAfter, fromAddress, destAddress, coin, amount).ConfigureAwait(False)
            Return T?.TxID
        ElseIf coin.isbbEthBlockchain Then
            Dim T = Await bbEth.FindTransactionAsync(blockAfter, fromAddress, destAddress, coin, amount).ConfigureAwait(False)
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
    Public Shared Function CreateWallet(coinCode As String) As NewWallet
        Dim wallet As NewWallet
        If coinCode.ToLower = "btc" Then
            wallet = Bitcoin.CreateWallet()
        ElseIf coinCode.ToLower.StartsWith("bb") Then
            wallet = bbEth.CreateWallet()
        ElseIf coinCode.ToLower() = CryptoCoin.NetworkEth.ToLower() Then
            wallet = Eth.CreateWallet()
        Else
            Throw New ApplicationException($"Not supported coin: {coinCode}")
        End If
        Return wallet
    End Function

    'we have createWalletS, because Wyre creates addresses for all available networks
    'and we take FirstOrDefault()
    Public Shared Async Function CreateWallet(coin As CryptoCoin, Optional name As String = Nothing, Optional extData As ExtData = Nothing) As Task(Of NewWallet)
        Dim accessor = ResolveChainAccessor(coin, extData)
        If accessor IsNot Nothing Then
            Dim res = Await CreateWallets(coin, name).ConfigureAwait(False)
            If res Is Nothing Then Return Nothing
            Return res.FirstOrDefault()
        Else
            Return CreateWallet(coin.Network)
        End If
    End Function

    'we have createWalletS, because Wyre creates addresses for all available networks
    'so we use it for Wyre, but it can work with any accessor
    Public Shared Async Function CreateWallets(coin As CryptoCoin, Optional name As String = Nothing, Optional extData As ExtData = Nothing) As Task(Of List(Of NewWallet))
        Dim accessor = ResolveChainAccessor(coin, extData)
        If accessor IsNot Nothing Then
            Return Await accessor.CreateWallets(coin, name).ConfigureAwait(False)
        Else
            Throw New ChainAccessorNotFoundException()
        End If
    End Function

    Public Shared Async Function CreateMultisigWalletAsync(privateKey As String, signer2 As String, coinCode As String, Optional gasSpeed As String = Nothing) As Task(Of String)
        If coinCode.ToLower = "btc" OrElse coinCode.ToLower.StartsWith("bb") Then
            Return Nothing
        Else
            Return Await EthMultiSig.CreateMultisigWalletAsync(privateKey, signer2, gasSpeed).ConfigureAwait(False)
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
        If accessor IsNot Nothing Then
            Return Await accessor.GetTransactionDetailsAsync(txID, coin).ConfigureAwait(False)
        ElseIf coin.isBtcBlockchain Then
            Return Await Bitcoin.GetTransactionDetailsAsync(txID, coin).ConfigureAwait(False)
        ElseIf coin.isbbEthBlockchain Then
            Dim retval = Await bbEth.GetTransactionDetailsAsync(txID, coin).ConfigureAwait(False)
            If retval IsNot Nothing AndAlso retval.ConfirmStatus = 4 AndAlso Not retval.blockNum.IsZero Then
                retval.ConfirmStatus = 2
            End If
            Return retval
        ElseIf coin.isEthBlockchain Then
            Return Await Eth.GetTransactionDetailsAsync(txID, coin).ConfigureAwait(False)
        End If
        Throw New ChainAccessorNotFoundException()
    End Function

    Public Shared Function GetAdjustInterval(coin As CryptoCoin, Optional extData As ExtData = Nothing) As TimeSpan
        Dim accessor = ResolveChainAccessor(coin, extData)
        If accessor IsNot Nothing Then
            Return accessor.GetAdjustInterval()
        ElseIf coin.isBtcBlockchain Then
            Return Bitcoin.GetAdjustInterval()
        ElseIf coin.isbbEthBlockchain Then
            Return bbEth.GetAdjustInterval()
        ElseIf coin.isEthBlockchain Then
            Return Eth.GetAdjustInterval()
        End If
        Throw New ChainAccessorNotFoundException()
    End Function

    Public Shared Async Function AdjustGasPriceAsync(TE As TransferEvent, privateKey As String, signerKey As String, coin As CryptoCoin, Optional maxGasSpeed As String = Nothing, Optional extData As ExtData = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent)
        Dim accessor = ResolveChainAccessor(coin, extData)
        If accessor IsNot Nothing Then
            Return Await accessor.AdjustGasPriceAsync(TE, privateKey, signerKey, coin, maxGasSpeed, allowDecreaseAmount).ConfigureAwait(False)
        ElseIf coin.isBtcBlockchain Then
            Return Await Bitcoin.AdjustGasPriceAsync(TE, privateKey, maxGasSpeed, allowDecreaseAmount).ConfigureAwait(False)
        ElseIf coin.isbbEthBlockchain Then
            Return Await bbEth.AdjustGasPriceAsync(TE, privateKey, signerKey, coin, maxGasSpeed).ConfigureAwait(False)
        ElseIf coin.isEthBlockchain Then
            Return Await Eth.AdjustGasPriceAsync(TE, privateKey, signerKey, coin, maxGasSpeed).ConfigureAwait(False)
        End If
        Throw New ChainAccessorNotFoundException()
    End Function

    Public Shared Async Function ExchangeV2(fromWallet As WalletAccount, toWallet As String, amount As Decimal, outputAmount As Decimal, ClientID As Integer, fromCoin As CryptoCoin, toCoin As CryptoCoin, outputMemo As String, nominatedCoin As CryptoCoin, Anonymous As Integer, ExchangeInfo As ExchangeService.ExchangeAccountAuth, taskID As String, splitCount As Integer, interWallets As IEnumerable(Of WalletAccount), reservesAddress As String, reserveWallets As IEnumerable(Of WalletAccount), taskDestination As TaskDestination, urgency As ExchangeUrgency, withdrawToBank As Boolean, useSecondExchange As Boolean, withdrawDelay As TimeSpan, secondExchange As ExchangeAccountAuth, withdrawToBankExchangeInfo As WithdrawToBankInfo, replenishmentWallet As WalletAccount, AnonymousExchangeInfo As ExchangeService.ExchangeAccountAuth, RefundAddress As String, RefundAmount As Decimal, BlockchainNetwork As String, cardProvider As ExchangeService.CardProvider, iwa As IntermediateWyreAccount, systemFee As Decimal, MaxSlippagePercent As Decimal, DeFiAllowedRetries As Integer, MaxAmountOverride As Boolean, minAmountCoin As Decimal) As Task(Of ExchangeTaskResult)
        Dim client As New ExchangeService.TokensExchangeServiceClient()
        Dim Addresses As New List(Of ExchangeService.AddressInfo)

        Dim inputAmount As New AssetAmount With {
            .Amount = amount,
            .Asset = CreateAssetInfo(fromCoin)
            }

        Dim IntermediateWallets As List(Of ExchangeService.WalletAccount) = Nothing
        If interWallets IsNot Nothing Then
            IntermediateWallets = New List(Of ExchangeService.WalletAccount)()
            For Each W In interWallets
                Dim acc As New ExchangeService.WalletAccount
                acc.PrivateKey = W.privateKey
                acc.Address = Crypto.GetWalletAddress(W.privateKey, toCoin)
                'acc.AddressTag = W.Tag
                IntermediateWallets.Add(acc)
                Addresses.Add(New AddressInfo With {.Address = acc.Address, .Tag = W.Tag})
            Next
            splitCount = IntermediateWallets.Count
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
            .MinAmountCoin = minAmountCoin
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
            .Blockchain = GetTesBlockchain(fromWallet.coin)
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
            .FundsSourceInput = New FundsSourceInput With {.FundsSource = FundsSource, .Blockchain = GetTesBlockchain(fromCoin)},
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
            Case Else
                ret.Asset = Asset.ERC20Token
                ret.ContractAddress = coin.ContractAddress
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
        'If isStellarBlockchain() Then Return ExchangeService.Blockchain.Stellar 
        Return Blockchain.None
    End Function

    Public Shared Async Function CancelTask(taskID As Integer) As Task
        Dim client As New ExchangeService.TokensExchangeServiceClient()
        Await client.CancelTaskAsync(taskID).ConfigureAwait(False)
    End Function

    Public Shared Function GetWalletAddress(pk As String, coin As CryptoCoin, Optional extData As ExtData = Nothing) As String
        Dim accessor = ResolveChainAccessor(coin, extData)
        If accessor IsNot Nothing Then
            Return accessor.GetWalletAddress(pk, coin).GetAwaiter().GetResult()
        ElseIf coin.isEthBlockchain Then
            Return Eth.GetWalletAddress(pk)
        ElseIf coin.isbbEthBlockchain Then
            Return bbEth.GetWalletAddress(pk)
        ElseIf coin.isBtcBlockchain Then
            Return Bitcoin.GetWalletAddress(pk)
        End If
        Throw New ChainAccessorNotFoundException()
    End Function
    Public Shared Property RecommendedGasPrice(gasSpeed As String) As BigInteger
        Get
            Dim accessor As BlockchainAccess.Ethereum.EthAccessor = ResolveChainAccessor("ETH")
            Return accessor.GetEth.RecommendedGasPrice(gasSpeed)
        End Get
        Set(value As BigInteger)
            Dim accessor As BlockchainAccess.Ethereum.EthAccessor = ResolveChainAccessor("ETH")
            accessor.GetEth.RecommendedGasPrice(gasSpeed) = value
        End Set
    End Property
    Public Shared Property RecommendedFeeRate(gasSpeed As String) As BigInteger
        Get
            Dim accessor As BlockchainAccess.Bitcoin.BitcoinAccessor = ResolveChainAccessor("BTC")
            Return accessor.GetRecommendedFeeRates(gasSpeed)
        End Get
        Set(value As BigInteger)
            Dim accessor As BlockchainAccess.Bitcoin.BitcoinAccessor = ResolveChainAccessor("BTC")
            accessor.GetRecommendedFeeRates(gasSpeed) = value
        End Set
    End Property
    Public Shared Async Function GetGasPrices() As Task(Of Dictionary(Of String, BigInteger))
        Dim accessor As BlockchainAccess.Ethereum.EthAccessor = ResolveChainAccessor("ETH")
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
        If accessor Is Nothing Then Throw New ChainAccessorNotFoundException()
        Return accessor.GetFeeRates()
    End Function

    Public Shared Function GetRecommendedFeeRates(coin As CryptoCoin, Optional extData As ExtData = Nothing) As IDictionary(Of String, Decimal)
        Dim accessor = ResolveChainAccessor(coin, extData)
        If accessor Is Nothing Then Throw New ChainAccessorNotFoundException()
        Return accessor.GetRecommendedFeeRates()
    End Function

    Public Shared Function GetGasMultiplier(coinCode As String, network As String, Optional extData As ExtData = Nothing) As Decimal
        Dim accessor = ResolveChainAccessor(network, extData)
        If accessor IsNot Nothing Then
            Return accessor.GetGasMultiplier(coinCode)
        End If

        Select Case coinCode.ToLower
            Case "usdc", "usdt", "dai", "wbtc"
                Return 75000
            Case "eth"
                Return 21000
            Case "btc"
                Return 400
            Case Else
                Return 75000
        End Select
        Return 0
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
        If accessor Is Nothing Then Return toAddress

        Return accessor.NormalizeToAddress(toAddress, toCoin)
    End Function

    Public Shared Function GetAddressVariants(coin As CryptoCoin, address As String, Optional extData As ExtData = Nothing) As List(Of String)
        Dim avp = TryCast(ResolveChainAccessor(coin, extData), IAddressVariants)
        If avp Is Nothing Then Return New List(Of String) From {address}
        Return avp.GetAddressVariants(address)
    End Function

    Public Shared Function GetWyreMasterAcc(extData As ExtData) As Task(Of WyreApi.Model.AccountInfo)
        Dim accessor = DirectCast(ResolveChainAccessor(CryptoCoin.NetworkWyre, extData), Wyre.WyreAccessor)
        If accessor Is Nothing Then
            Throw New ApplicationException("WYRE accessor not resolved")
        End If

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
        If accessor IsNot Nothing Then
            Return Await accessor.SignTransaction(coin, privateKey, te).ConfigureAwait(False)
        ElseIf coin.isBtcBlockchain Then
            Return Await Bitcoin.SignTransaction(coin, privateKey, te).ConfigureAwait(False)
        ElseIf coin.isEthBlockchain Then
            Return Await Eth.SignTransaction(coin, privateKey, te).ConfigureAwait(False)
        ElseIf coin.isbbEthBlockchain Then
            Return Await bbEth.SignTransaction(coin, privateKey, te).ConfigureAwait(False)
        End If
        Return Nothing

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