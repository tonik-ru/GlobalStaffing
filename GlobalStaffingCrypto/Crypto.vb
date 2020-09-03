Imports System.Numerics
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.ExchangeService
Imports Nethereum.Hex.HexTypes

Public Class Crypto
    Public Shared Async Function GetTransactionHistoryAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, endDate As Date) As Task(Of List(Of TransferEvent))
        If True Then 'replace with check for ethereum blockchain
            Return Await Eth.GetTransactionHistoryAsync(incomingAddress, coins, startDate, endDate).ConfigureAwait(False)
        End If
        Return Nothing
    End Function
    Public Shared Async Function GetTransactionByHash(coin As CryptoCoin, txID As String) As Task(Of TransferEvent)
        If coin.CoinCode.ToLower = "btc" Then
            Dim bD = Await Bitcoin.GetTransactionDetailsAsync(txID, coin).ConfigureAwait(False)
            If bD IsNot Nothing Then
                Dim te = New TransferEvent(coin, txID) With {
                                                .Amount = bD.amount,
                                                .From = bD.From,
                                                .GasLimit = bD.gasLimit,
                                                .GasPrice = bD.gasPrice,
                                                .Nonce = bD.Nonce,
                                                .RawBtcTx = Nothing,
                                                .[To] = bD.To
                }
                Return te
            Else
                Return Nothing
            End If
        Else
            Dim T = Await Eth.GetTransactionByHash(txID).ConfigureAwait(False)
            If T IsNot Nothing Then
                Return New TransferEvent(coin, T)
            Else
                Return Nothing
            End If
        End If
    End Function
    Public Shared Async Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent))
        If coins.Exists(Function(x) x.CoinCode.ToLower = "btc") Then
            Return Await Bitcoin.GetNewTransactionsAsync(incomingAddress, coins, startDate, startBlock).ConfigureAwait(False)
        End If
        Dim ethcoins As List(Of CryptoCoin) = coins.Where(Function(x) x.CoinCode.ToLower <> "btc").ToList()
        Return Await Eth.GetNewTransactionsAsync(incomingAddress, ethcoins, startDate, startBlock).ConfigureAwait(False)
    End Function
    Public Shared Async Function GetAllTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent))
        If coins.Exists(Function(x) x.CoinCode.ToLower = "btc") Then
            Return Await Bitcoin.GetAllTransactionsAsync(incomingAddress, coins, startDate, startBlock).ConfigureAwait(False)
        End If
        Dim ethcoins As List(Of CryptoCoin) = coins.Where(Function(x) x.CoinCode.ToLower <> "btc").ToList()
        Return Await Eth.GetAllTransactionsAsync(incomingAddress, ethcoins, startDate, startBlock).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetActiveWalletsAsync(incomingAddresses As List(Of String), startBlock As ULong, endBlock As ULong) As Task(Of List(Of String))
        Return Await Eth.GetActiveWalletsAsync(incomingAddresses, startBlock, endBlock).ConfigureAwait(False)
    End Function

    Public Shared Async Function SendTransaction(coin As CryptoCoin, privateKey As String, TE As TransferEvent) As Task(Of TransferEvent)
        If coin.CoinCode.ToLower = "btc" Then
            Return Await Bitcoin.SendTransaction(TE).ConfigureAwait(False)
        Else
            Return Await Eth.SendTransaction(privateKey, TE).ConfigureAwait(False)
        End If
    End Function

    Public Shared Async Function PrepareSendAsync(fromAddress As String, privateKey As String, signerKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, possibleTxID As String, Optional Nonce As HexBigInteger = Nothing) As Task(Of TransferEvent)
        If coin.CoinCode.ToLower = "btc" Then
            Try
                Dim te = Await Bitcoin.PrepareSendAsync(fromAddress, privateKey, toAddress, coin, amount, gasSpeed).ConfigureAwait(False)
                Return te
            Catch ex As Exception
                Return New TransferEvent(ex)
            End Try
        End If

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
                te = Await EthMultiSig.SendMultisigAsync(fromAddress, privateKey, signerKey, toAddress, coin, amount, gasSpeed, Nonce:=Nonce).ConfigureAwait(False)
            Else
                te = Await Eth.PrepareSendAsync(fromAddress, privateKey, toAddress, coin, amount, gasSpeed, Nonce:=Nonce).ConfigureAwait(False)
            End If
            Return te
        Catch ex As Exception
            Return New TransferEvent(ex)
        End Try

        Return Nothing
    End Function

    Public Shared Async Function PeriodicMaintenance() As Task
        Await Eth.PeriodicMaintenance
    End Function

    Public Shared Async Function GetBalanceAsync(incomingAddress As String, coin As CryptoCoin) As Task(Of BigInteger)
        If coin.CoinCode.ToLower = "btc" Then
            Return Await Bitcoin.GetBalanceAsync(incomingAddress, coin).ConfigureAwait(False)
        ElseIf coin.CoinCode.ToLower = "eth" OrElse Not String.IsNullOrEmpty(coin.ContractAddress) Then
            Return Await Eth.GetBalanceAsync(incomingAddress, coin).ConfigureAwait(False)
        End If
        Return Nothing
    End Function

    Public Shared Async Function GetCoinDecimalsAsync(coin As CryptoCoin) As Task
        If True Then 'replace with check for ethereum blockchain
            Await Eth.GetDecimalsAsync(coin).ConfigureAwait(False)
        End If
    End Function

    Public Shared Async Function GetEstimateTransactionFeeAsync(toAddress As String, coin As CryptoCoin, amount As Decimal) As Task(Of BigInteger)
        If True Then 'replace with check for ethereum blockchain
            Return Await Eth.GetEstimateTransactionFeeAsync(toAddress, coin, amount).ConfigureAwait(False)
        End If
        Return Nothing
    End Function

    Public Shared Async Function GetTransactionStatusAsync(txID As String, coin As CryptoCoin, Optional ConfirmationsNeeded As Integer = 7) As Task(Of Integer)
        If coin.CoinCode.ToLower = "btc" Then
            Return Await Bitcoin.GetTransactionStatusAsync(txID, coin, ConfirmationsNeeded).ConfigureAwait(False)
        Else
            Return Await Eth.GetTransactionStatusAsync(txID, coin, ConfirmationsNeeded).ConfigureAwait(False)
        End If
        Return Nothing
    End Function

    Public Shared Async Function Transfer(toAddress As String, tocoin As CryptoCoin, amountFiat As Decimal, amount As Decimal, exchange As ExchangeService.Exchange, apiKey As String, apiSecretKey As String, urgency As ExchangeService.ExchangeUrgency, proxy As String) As Task(Of ExchangeTaskResult)
        Dim ec As New ExchangeService.TokensExchangeServiceClient()
        Dim req As New ExchangeService.CreateExchangeTaskRequest With {
            .Amount = amountFiat,
            .OutputAmount = amount,
            .Exchange = exchange,
            .ExchangeApiKey = apiKey,
            .ExchangeApiSecret = apiSecretKey,
            .OutputContractAddress = tocoin.ContractAddress,
            .ToAddress = toAddress,
            .Urgency = urgency,
            .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
            .WithdrawToBankProxy = If(String.IsNullOrEmpty(proxy), Nothing, New ExchangeService.ProxyAccount With {.RawData = proxy})
            }
        Dim res = Await ec.CreateExchangeTaskAsync(req).ConfigureAwait(False)
        Dim ret As New ExchangeTaskResult
        ret.TaskID = res.ExchangeTaskId
        ret.EstimatedFinishDate = res.EstimatedFinishDate
        ret.State = ExchangeTaskState.New
        Return ret
    End Function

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
        Dim res = Await ec.CreateExchangeTaskAsync(req).ConfigureAwait(False)

        Dim ret As New ExchangeTaskResult
        ret.TaskID = res.ExchangeTaskId
        ret.EstimatedFinishDate = res.EstimatedFinishDate
        ret.State = ExchangeTaskState.New
        Return ret
    End Function

    'Public Shared Async Function WaitReceipt(coin As CryptoCoin, privateKey As String, txID As String, Optional maxGasSpeed As String = Nothing) As Task(Of Boolean)
    '    Dim start = Now
    '    Dim receipt = Await Eth.GetTransactionStatusAsync(txID, coin, 2).ConfigureAwait(False)
    '    While receipt = 4
    '        If (Now - start).TotalMinutes < 2 Then
    '            Await Task.Delay(2000).ConfigureAwait(False)
    '        Else
    '            txID = Await Eth.AdjustGasPriceAsync(txID, privateKey, coin, maxGasSpeed).ConfigureAwait(False)
    '            start = Now
    '        End If
    '        receipt = Await Eth.GetTransactionStatusAsync(txID, coin, 2).ConfigureAwait(False)
    '    End While
    '    Return (receipt = 2)
    'End Function

    Public Shared Async Function GetTransactionReceiptAsync(coin As CryptoCoin, txID As String) As Task(Of Boolean?)
        Dim receipt = Await Eth.GetTransactionReceiptAsync(coin, txID).ConfigureAwait(False)
        If receipt Is Nothing Then Return Nothing
        Return receipt.Status.Value.IsOne
    End Function

    Public Shared Async Function FindTicketIDByTxID(txID As String) As Task(Of Integer)
        Dim ec As New ExchangeService.TokensExchangeServiceClient()
        Dim res = Await ec.FindTaskByRefundTransactionIdAsync(txID).ConfigureAwait(False)
        If res.HasValue Then Return res
        Return -1
    End Function

    Public Shared Async Function GetExchangeStatusAsync(exchangeTaskID As Integer) As Task(Of ExchangeTaskResult)
        Dim ec As New ExchangeService.TokensExchangeServiceClient()
        Dim status = Await ec.GetExchangeTaskStatusAsync(exchangeTaskID).ConfigureAwait(False)
        Dim ret As New ExchangeTaskResult
        ret.TaskID = status.ExchangeTaskId
        ret.EstimatedFinishDate = status.EstimatedFinishDate
        ret.PercentDone = status.DonePercent
        ret.Amount = status.Amount
        ret.SentAmount = status.SentAmount
        ret.LeftAmount = status.LeftAmount
        ret.LockedAmount = status.LockedAmount
        ret.ProcessedAmount = status.ProcessedAmount
        ret.outTxID = status.WalletTxId
        ret.Fees = status.Fees
        ret.PurchasedGiftCard = status.PurchasedGiftCard
        ret.SentToDestination = status.CoinsSentToDestination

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
                    .TxId = W.TxId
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

    Public Shared Async Function GetLastBlockAsync(coin As CryptoCoin) As Task(Of ULong)
        If coin.CoinCode.ToLower <> "btc" Then
            Return Await Eth.GetParityLastBlockAsync().ConfigureAwait(False)
        End If
        Return 0
    End Function

    Public Shared Async Function FindTransactionAsync(blockAfter As Decimal, fromAddress As String, destAddress As String, coin As CryptoCoin, amount As Decimal) As Task(Of String)
        If coin.CoinCode.ToLower <> "btc" Then
            Dim T = Await Eth.FindTransactionAsync(blockAfter, fromAddress, destAddress, coin, amount).ConfigureAwait(False)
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

    'Public Shared Function CreateWallet() As NewWallet
    '    Return CreateWallet("usdc")
    'End Function

    Public Shared Function CreateWallet(coinCode As String) As NewWallet
        Dim wallet As NewWallet
        If coinCode.ToLower = "btc" Then
            wallet = Bitcoin.CreateWallet()
        Else
            wallet = Eth.CreateWallet()
        End If
        Return wallet
    End Function

    Public Shared Async Function CreateMultisigWalletAsync(privateKey As String, signer2 As String, coinCode As String, Optional gasSpeed As String = Nothing) As Task(Of String)
        If coinCode.ToLower = "btc" Then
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

    Public Shared Async Function GetTransactionDetailsAsync(txID As String, coin As CryptoCoin) As Task(Of BlockchainDetail)
        If coin.CoinCode.ToLower = "btc" Then
            Return Await Bitcoin.GetTransactionDetailsAsync(txID, coin).ConfigureAwait(False)
        Else
            Return Await Eth.GetTransactionDetailsAsync(txID, coin).ConfigureAwait(False)
        End If
    End Function

    Public Shared Async Function ExchangeV2(fromWallet As WalletAccount, toWallet As String, amount As Decimal, outputAmount As Decimal, ClientID As Integer, fromCoin As CryptoCoin, toCoin As CryptoCoin, nominatedCoin As CryptoCoin, Anonymous As Integer, ExchangeInfo As ExchangeService.ExchangeAccountAuth, taskID As String, splitCount As Integer, interWallets As IEnumerable(Of WalletAccount), reservesAddress As String, reserveWallets As IEnumerable(Of WalletAccount), taskDestination As TaskDestination, urgency As ExchangeUrgency, withdrawToBank As Boolean, useSecondExchange As Boolean, withdrawDelay As TimeSpan, secondExchange As ExchangeAccountAuth, withdrawToBankExchangeInfo As WithdrawToBankInfo, replenishmentWallet As WalletAccount, AnonymousExchangeInfo As ExchangeService.ExchangeAccountAuth, RefundAddress As String, RefundAmount As Decimal) As Task(Of ExchangeTaskResult)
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
                acc.Address = Eth.GetWalletAddress(W.privateKey)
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
            .OutputAddress = toWallet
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
        Dim source As ExchangeService.WalletAccount
        If fromWallet IsNot Nothing Then
            source = New ExchangeService.WalletAccount With {
            .Address = fromWallet.address,
            .PrivateKey = fromWallet.privateKey
            }
            Addresses.Add(New AddressInfo With {.Address = fromWallet.address, .Tag = fromWallet.Tag})
            FundsSource = FundsSource.Wallet
        Else
            FundsSource = FundsSource.AwaitDeposit
            source = Nothing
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
            .FundsSource = FundsSource
        }
        'Newtonsoft.Json.JsonConvert.SerializeObject(req,Newtonsoft.Json.Formatting.Indented)
        Dim res = Await client.CreateExchangeTaskV2Async(req).ConfigureAwait(False)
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

    Private Shared Function CreateAssetInfo(coin As CryptoCoin) As AssetInfo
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
            Case Else
                ret.Asset = Asset.ERC20Token
                ret.ContractAddress = coin.ContractAddress
        End Select
        Return ret
    End Function

    Public Shared Async Function CancelTask(taskID As Integer) As Task
        Dim client As New ExchangeService.TokensExchangeServiceClient()
        Await client.CancelTaskAsync(taskID).ConfigureAwait(False)
    End Function

    Public Shared Function GetWalletAddress(pk As String, coin As CryptoCoin) As String
        If coin.isEthBlockchain Then
            Return Eth.GetWalletAddress(pk)
        Else
            Return Bitcoin.GetWalletAddress(pk)
        End If
    End Function
End Class

<Serializable>
Public Class NewWallet
    Public Property address As String
    Public Property privateKey As String
    Public Property signerKey As String
End Class
