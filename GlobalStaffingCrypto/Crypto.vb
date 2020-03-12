Imports System.Numerics
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.ExchangeService

Public Class Crypto
    Public Shared Async Function GetTransactionHistoryAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, endDate As Date) As Task(Of List(Of TransferEvent))
        If True Then 'replace with check for ethereum blockchain
            Return Await Eth.GetTransactionHistoryAsync(incomingAddress, coins, startDate, endDate).ConfigureAwait(False)
        End If
        Return Nothing
    End Function
    Public Shared Async Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent))
        If True Then 'replace with check for ethereum blockchain
            Return Await Eth.GetNewTransactionsAsync(incomingAddress, coins, startDate, startBlock).ConfigureAwait(False)
        End If
        Return Nothing
    End Function

    Public Shared Async Function SendAsync(fromAddress As String, privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String) As Task(Of TransferEvent)
        If True Then 'replace with check for ethereum blockchain
            Dim txID As String
            Try
                txID = Await Eth.SendAsync(fromAddress, privateKey, toAddress, coin, amount, gasSpeed).ConfigureAwait(False)
                Dim te = New TransferEvent(coin, txID)
                te.From = fromAddress
                te.To = toAddress
                te.Amount = amount
                Return te
            Catch ex As Exception
                Return New TransferEvent(ex)
            End Try

        End If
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

    Public Shared Async Function GetTransactionStatusAsync(txID As String, coin As CryptoCoin) As Task(Of Integer)
        If True Then
            Return Await Eth.GetTransactionStatusAsync(txID, coin).ConfigureAwait(False)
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
                                          useIntermediate As Boolean, replenishmentAddress As String, replenishmentPrivateKey As String,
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
        Dim accountToUse As ExchangeService.ExchangeAccountUseType = If(useIntermediate, ExchangeService.ExchangeAccountUseType.UseCarousel, If(Not String.IsNullOrEmpty(ExchangeApiKey), ExchangeService.ExchangeAccountUseType.UseSpecified, ExchangeService.ExchangeAccountUseType.UseCarousel))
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
            .Exchange = If(exchangeID = ExchangeService.Exchange.SendWyreExternal, ExchangeService.Exchange.SendWyre, exchangeID),
            .ExchangeApiKey = If(useIntermediate, Nothing, ExchangeApiKey),
            .ExchangeApiSecret = If(useIntermediate, Nothing, ExchangeApiSecret),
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
            .BankAccountId = If(bankExchange <> ExchangeService.Exchange.SendWyreExternal AndAlso bankAccountID <> "", bankAccountID, Nothing),
            .ExchangeAccountToUse = accountToUse,
            .InputCoin = inputCoin,
            .OutputCoin = outputCoin,
            .ReplenishmentWallet = ReplenishmentWallet,
            .WithdrawToBankProxy = proxyAccount,
            .BankExchange = If(bankExchange = ExchangeService.Exchange.SendWyreExternal, ExchangeService.Exchange.SendWyre, bankExchange),
            .EthReplenishmentVolume = replenishAmountFiat,
            .SendWyreBankPaymentMethod = If(bankExchange = ExchangeService.Exchange.SendWyreExternal OrElse exchangeID = ExchangeService.Exchange.SendWyreExternal, BankSettings, Nothing),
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

    Public Shared Async Function WaitReceipt(coin As CryptoCoin, txID As String) As Task(Of Boolean)
        Dim receipt = Await Eth.GetTransactionReceiptAsync(coin, txID).ConfigureAwait(False)
        While receipt Is Nothing
            Await Task.Delay(2000).ConfigureAwait(False)
            receipt = Await Eth.GetTransactionReceiptAsync(coin, txID).ConfigureAwait(False)
        End While
        Return receipt.Status.Value.IsOne
    End Function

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

    Public Shared Async Function GetLastBlockAsync(coin As CryptoCoin) As Task(Of Decimal)
        If coin.CoinCode.ToLower <> "btc" Then
            Return Await Eth.GetLastBlockAsync().ConfigureAwait(False)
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

    Public Shared Function CreateWallet() As NewWallet
        Return CreateWallet("usdc")
    End Function

    Public Shared Function CreateWallet(coinCode As String) As NewWallet
        Dim wallet As NewWallet
        If coinCode.ToLower = "btc" Then
            wallet = Bitcoin.CreateWallet()
        Else
            wallet = Eth.CreateWallet()
        End If
        Return wallet
    End Function

    Public Shared Async Function SendWyre(apiKey As String, apiSecret As String, fromAddress As String, toAddress As String, coin As CryptoCoin, outputAmount As Decimal, exchangeProxy As String, taskID As String) As Task(Of ExchangeTaskResult)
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
            .Exchange = ExchangeService.Exchange.SendWyre,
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

    Public Shared Async Function GetTransactionDetailsAsync(txID As String, coin As CryptoCoin) As Task(Of TransactionDetails)
        If coin.CoinCode.ToLower = "btc" Then
            Return Nothing
        Else
            Return Await Eth.GetTransactionDetailsAsync(txID, coin).ConfigureAwait(False)
        End If
    End Function

    Public Shared Async Function ExchangeV2(fromWallet As WalletAccount, toWallet As String, amount As Decimal, outputAmount As Decimal, ClientID As Integer, fromCoin As CryptoCoin, toCoin As CryptoCoin, nominatedCoin As CryptoCoin, sendAnonymously As Boolean, ExchangeApiKey As String, ExchangeApiSecret As String, exchangeID As Integer, ExchangeProxy As String, ExchangeAccountToUse As ExchangeService.ExchangeAccountUseType, taskID As String, splitCount As Integer, interWallets As IEnumerable(Of WalletAccount), reservesAddress As String, reserveWallets As IEnumerable(Of WalletAccount), taskDestination As TaskDestination, urgency As ExchangeUrgency, withdrawToBank As Boolean, withdrawDelay As TimeSpan, bankAccountId As String, withdrawApiKey As String, withdrawApiSecret As String, withdrawExchangeID As Integer, withdrawAccountToUse As ExchangeService.ExchangeAccountUseType, withdrawProxy As String, SendWyreBankPaymentMethod As BankSettings, replenishmentWallet As WalletAccount) As Task(Of ExchangeTaskResult)
        Dim client As New ExchangeService.TokensExchangeServiceClient()
        Dim Addresses As New List(Of ExchangeService.AddressInfo)
        Dim exchangeProxyAccount = If(String.IsNullOrEmpty(ExchangeProxy), Nothing, New ExchangeService.ProxyAccount With {.RawData = ExchangeProxy})
        Dim ExchangeInfo As New ExchangeService.ExchangeAccountAuth With {
            .Credentials = New ExchangeService.ExchangeApi() With {
                .ApiKey = If(sendAnonymously, Nothing, ExchangeApiKey),
                .ApiSecret = If(sendAnonymously, Nothing, ExchangeApiSecret)
                },
            .Exchange = exchangeID,
            .ExchangeAccountToUse = ExchangeAccountToUse,
            .Proxy = exchangeProxyAccount
        }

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
                .Asset = CreateAssetInfo(If(nominatedCoin IsNot Nothing, nominatedCoin, toCoin))
                },
            .NominatedIn = CreateAssetInfo(toCoin), ' switched with output asset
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

        Dim source As New ExchangeService.WalletAccount With {
            .Address = fromWallet.address,
            .PrivateKey = fromWallet.privateKey
            }
        Addresses.Add(New AddressInfo With {.Address = fromWallet.address, .Tag = fromWallet.Tag})

        Dim withdrawToBankExchangeInfo As New WithdrawToBankInfo With {
            .BankAccountId = bankAccountId,
            .ExchangeInfo = New ExchangeAccountAuth With {
                .Credentials = New ExchangeApi With {
                    .ApiKey = withdrawApiKey,
                    .ApiSecret = withdrawApiSecret
                    },
                .Exchange = withdrawExchangeID,
                .ExchangeAccountToUse = withdrawAccountToUse,
                .Proxy = If(String.IsNullOrEmpty(withdrawProxy), Nothing, New ExchangeService.ProxyAccount With {.RawData = withdrawProxy})
                },
                .SendWyreBankPaymentMethod = SendWyreBankPaymentMethod
            }

        Dim req As New ExchangeService.CreateExchangeTaskRequestV2 With {
            .Addresses = If(Addresses?.Count > 0, Addresses.ToArray, Nothing),
            .ClientId = If(ClientID > 0, ClientID, Nothing),
            .ExchangeInfo = ExchangeInfo,
            .ExternalTaskId = taskID,
            .Input = inputAmount,
            .IntermediateWallets = If(IntermediateWallets?.Count > 0, IntermediateWallets.ToArray, Nothing),
            .Output = output,
            .ReservesAddress = reservesAddress,
            .ReserveWallets = If(rWallets?.Count > 0, rWallets.ToArray, Nothing),
            .SendAnonymously = sendAnonymously,
            .TaskDestination = taskDestination,
            .Urgency = urgency,
            .WalletFundsSource = source,
            .WithdrawDelay = withdrawDelay,
            .WithdrawToBank = withdrawToBank,
            .WithdrawToBankExchangeInfo = If(withdrawToBank, withdrawToBankExchangeInfo, Nothing)
        }
        'Newtonsoft.Json.JsonConvert.SerializeObject(req)
        Dim res = Await client.CreateExchangeTaskV2Async(req).ConfigureAwait(False)
        Dim ret As New ExchangeTaskResult
        ret.TaskID = res.ExchangeTaskId
        ret.EstimatedFinishDate = res.EstimatedFinishDate
        ret.State = ExchangeTaskState.New
        Return ret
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
            Case Else
                ret.Asset = Asset.ERC20Token
                ret.ContractAddress = coin.ContractAddress
        End Select
        Return ret
    End Function
End Class

Public Class NewWallet
    Public Property address As String
    Public Property privateKey As String
    Public Property signerKey As String
End Class
