Imports System.Numerics
Imports GlobalStaffingCrypto

Public Class Crypto
    Public Shared Async Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent))
        If True Then 'replace with check for ethereum blockchain
            Return Await Eth.GetNewTransactionsAsync(incomingAddress, coins, startDate, startBlock)
        End If
        Return Nothing
    End Function

    Public Shared Async Function SendAsync(fromAddress As String, privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal) As Task(Of TransferEvent)
        If True Then 'replace with check for ethereum blockchain
            Return Await Eth.SendAsync(fromAddress, privateKey, toAddress, coin, amount)
        End If
        Return Nothing
    End Function

    Public Shared Async Function PeriodicMaintenance() As Task
        Await Eth.PeriodicMaintenance
    End Function

    Public Shared Async Function GetBalanceAsync(incomingAddress As String, coin As CryptoCoin) As Task(Of BigInteger)
        If True Then 'replace with check for ethereum blockchain
            Return Await Eth.GetBalanceAsync(incomingAddress, coin)
        End If
        Return Nothing
    End Function

    Public Shared Async Function GetCoinDecimalsAsync(coin As CryptoCoin) As Task
        If True Then 'replace with check for ethereum blockchain
            Await Eth.GetDecimalsAsync(coin)
        End If
    End Function

    Public Shared Async Function GetEstimateTransactionFeeAsync(toAddress As String, coin As CryptoCoin, amount As Decimal) As Task(Of BigInteger)
        If True Then 'replace with check for ethereum blockchain
            Return Await Eth.GetEstimateTransactionFeeAsync(toAddress, coin, amount)
        End If
        Return Nothing
    End Function

    Public Shared Async Function GetTransactionStatusAsync(txID As String, coin As CryptoCoin) As Task(Of Integer)
        If True Then
            Return Await Eth.GetTransactionStatusAsync(txID, coin)
        End If
        Return Nothing
    End Function

    Private Shared _apiKey As String
    Private Shared ReadOnly Property BinanceApiKey As String
        Get
            If String.IsNullOrEmpty(_apiKey) Then
                Dim reader = New System.Configuration.AppSettingsReader
                _apiKey = reader.GetValue("BinanceApiKey", GetType(String))
            End If
            Return _apiKey
        End Get
    End Property
    Private Shared _apiSecret As String
    Private Shared ReadOnly Property BinanceApiSecret As String
        Get
            If String.IsNullOrEmpty(_apiSecret) Then
                Dim reader = New System.Configuration.AppSettingsReader
                _apiSecret = reader.GetValue("BinanceApiSecret", GetType(String))
            End If
            Return _apiSecret
        End Get
    End Property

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

    Public Shared Async Function Exchange(fromAddress As String, privateKey As String, toAddress As String, fromCoin As CryptoCoin, toCoin As CryptoCoin, deadline As Date, urgency As Integer, amount As Decimal, outputAmount As Decimal, Optional coinBaseApi As String = Nothing, Optional coinBaseSecret As String = Nothing, Optional withdrawToBank As Boolean = False, Optional coinBaseAccountID As String = Nothing, Optional useIntermediate As Boolean = False, Optional replenishmentAddress As String = Nothing, Optional replenishmentPrivateKey As String = Nothing, Optional withdrawProxy As String = Nothing, Optional bankExchange As Integer = 2) As Task(Of ExchangeTaskResult)
        Dim ec As New ExchangeService.TokensExchangeServiceClient()
        Dim bankInfo As ExchangeService.ExchangeApi = Nothing
        If withdrawToBank AndAlso Not String.IsNullOrEmpty(coinBaseApi) Then
            bankInfo = New ExchangeService.ExchangeApi With {
                .ApiKey = coinBaseApi,
                .ApiSecret = coinBaseSecret
            }
        End If
        Dim accountToUse As ExchangeService.ExchangeAccountUseType = If(useIntermediate, ExchangeService.ExchangeAccountUseType.UseCarousel, ExchangeService.ExchangeAccountUseType.UseSpecified)
        Dim outputCoin As ExchangeService.Asset
        Select Case (toCoin.CoinCode.ToLower)
            Case "btc"
                outputCoin = ExchangeService.Asset.BTC
            Case Else
                outputCoin = ExchangeService.Asset.ERC20Token
        End Select

        Dim ReplenishmentWallet As New ExchangeService.WalletAccount With {
            .PrivateKey = replenishmentPrivateKey,
            .Address = replenishmentAddress
            }

        Dim proxyAccount = If(withdrawProxy Is Nothing, Nothing, New ExchangeService.ProxyAccount With {
            .RawData = withdrawProxy
            })


        Dim req As New ExchangeService.CreateExchangeTaskRequest With {
            .Amount = amount,
            .OutputAmount = outputAmount,
            .Deadline = deadline,
            .Exchange = ExchangeService.Exchange.Binance,
            .ExchangeApiKey = If(useIntermediate, Nothing, BinanceApiKey),
            .ExchangeApiSecret = If(useIntermediate, Nothing, BinanceApiSecret),
            .ExtensionData = Nothing,
            .FromAddress = fromAddress,
            .InputContractAddress = fromCoin.ContractAddress,
            .OutputContractAddress = toCoin.ContractAddress,
            .ToAddress = If(bankInfo IsNot Nothing AndAlso withdrawToBank, Nothing, toAddress),
            .Urgency = urgency + 1,
            .WalletPrivateKey = privateKey,
            .BankExchangeInfo = bankInfo,
            .WithdrawToBank = bankInfo IsNot Nothing AndAlso withdrawToBank,
            .BankAccountId = coinBaseAccountID,
            .ExchangeAccountToUse = accountToUse,
            .InputCoin = ExchangeService.Asset.ERC20Token,
            .OutputCoin = outputCoin,
            .ReplenishmentWallet = ReplenishmentWallet,
            .WithdrawToBankProxy = proxyAccount,
            .BankExchange = bankExchange
            }

        Dim res = Await ec.CreateExchangeTaskAsync(req).ConfigureAwait(False)
        Dim ret As New ExchangeTaskResult
        ret.TaskID = res.ExchangeTaskId
        ret.EstimatedFinishDate = res.EstimatedFinishDate
        ret.State = ExchangeTaskState.New
        Return ret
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
        If status.Withdrawal IsNot Nothing Then
            ret.txID = status.Withdrawal.TxId
            ret.ExchangeAmount = status.Withdrawal.Amount
            ret.WithdrawDate = status.Withdrawal.Date
        End If
        Select Case status.State
            Case ExchangeService.ExchangeTaskState.New
                ret.Status = ExchangeTaskStatus.StatusNew
                ret.State = ExchangeTaskState.New
            Case ExchangeService.ExchangeTaskState.ReadyForWalletTransfer
                ret.Status = ExchangeTaskStatus.StatusInProgress
                ret.State = ExchangeTaskState.ReadyForWalletTransfer
            Case ExchangeService.ExchangeTaskState.MoneySentFromWallet
                ret.State = ExchangeTaskState.MoneySentFromWallet
                ret.Status = ExchangeTaskStatus.StatusInProgress
            Case ExchangeService.ExchangeTaskState.MoneySentFromWalletNetConfirmed
                ret.State = ExchangeTaskState.MoneySentFromWalletNetConfirmed
                ret.Status = ExchangeTaskStatus.StatusInProgress
            Case ExchangeService.ExchangeTaskState.MoneyArrivedToExchange
                ret.State = ExchangeTaskState.MoneyArrivedToExchange
                ret.Status = ExchangeTaskStatus.StatusInProgress
            Case ExchangeService.ExchangeTaskState.ExchangeDone
                ret.State = ExchangeTaskState.ExchangeDone
                ret.Status = ExchangeTaskStatus.StatusInProgress
            Case ExchangeService.ExchangeTaskState.WitdrawnFromExchange
                ret.State = ExchangeTaskState.WitdrawnFromExchange
                ret.Status = ExchangeTaskStatus.StatusInProgress
            Case ExchangeService.ExchangeTaskState.MoneyArrivedToBankWithdrawalExchange
                ret.State = ExchangeTaskState.MoneyArrivedToBankWithdrawalExchange
                ret.Status = ExchangeTaskStatus.StatusInProgress
            Case ExchangeService.ExchangeTaskState.WithdrawalToBankCreated
                ret.State = ExchangeTaskState.WithdrawalToBankCreated
                ret.Status = ExchangeTaskStatus.StatusInProgress
            Case ExchangeService.ExchangeTaskState.Complete
                ret.State = ExchangeTaskState.Complete
                ret.Status = ExchangeTaskStatus.StatusCompleted
            Case ExchangeService.ExchangeTaskState.Cancelled
                ret.State = ExchangeTaskState.Cancelled
                ret.Status = ExchangeTaskStatus.StatusCancelled
        End Select
        Return ret
    End Function

    Public Shared Function CreateWallet() As NewWallet
        Dim key = Nethereum.Signer.EthECKey.GenerateKey()
        Dim wallet As New NewWallet
        wallet.privateKey = key.GetPrivateKey()
        wallet.address = key.GetPublicAddress()
        Return wallet
    End Function
End Class

Public Class NewWallet
    Public Property address As String
    Public Property privateKey As String
End Class
