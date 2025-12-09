Imports System.Data.SqlClient
Imports System.Net.Sockets
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.EthDTO
Imports Nethereum.ABI.Util
Imports Org.BouncyCastle.Asn1
Imports Org.BouncyCastle.Crypto.Signers
Imports Org.BouncyCastle.Ocsp

Partial Class PendingTransactionHandler
    Private Function isInvestTransaction(T As Transaction) As Boolean
        Return T.fromAddress.StartsWith("invest:") OrElse T.toAddress.StartsWith("invest:") OrElse T.investID > 0
    End Function

    Private Async Function DispatchInvestTransaction(T As Transaction, stp As eTransactionStatus) As Task(Of Boolean)
        Dim result As Boolean = True
        Dim st = ExecutionTimeLogger.Start()
        Select Case stp
            Case 4
                Await InvestStep4(T).ConfigureAwait(False)
            Case 1
                result = Await InvestStep1(T).ConfigureAwait(False)
            Case Else
                result = False
        End Select
        Await ExecutionTimeLogger.Stop($"TransactionProcessor.InvestStep{CInt(stp)}({T.id}){If(T.confirmStatus <> stp, " next step:" & T.confirmStatus, "")}", st)
        Return result
    End Function

    Private Async Function InvestStep1(T As Transaction) As Task(Of Boolean)
        Dim stStep1 = ExecutionTimeLogger.Start()
        Dim pList As New List(Of SqlParameter)
        Dim st As Long
        If T.fromAddress.StartsWith("invest:") Then
            Return Await CloseInvestStep1(T).ConfigureAwait(False)
        End If
        ' check if exchangeTicketID already assigned and move to next step(4) if so
        If T.exchangeTicketID > 0 Then
            ' move to step(4) after signing next transaction detail
            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
            pList.Add(New SqlParameter("@confirmDate", Now))
            st = ExecutionTimeLogger.Start()
            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop($"TransactionProcessor.InvestStep1.spSaveTransaction1({T.id})", st).ConfigureAwait(False)
            Return True
        End If

        ' prepare/find wallets, coins, amounts
        Dim tPath = Await GetTransactionPath(T, Customer).ConfigureAwait(False)
        Dim wFrom = FindWallet(T.fromAddress, T.fromCoinCode, T.fromNetwork)
        Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
        Dim fromCoin = tPath.fromCoin
        Dim wal = Await WalletPoolMgr.bbWallet(T.toAddress, T.toCoinCode).ConfigureAwait(False)
        Dim toCoin = GetToCoin(T, wal)
        Await ExecutionTimeLogger.Stop($"TransactionProcessor.InvestStep1.SearchWallets({T.id})", stStep1).ConfigureAwait(False)
        If wFrom Is Nothing Then
            Throw New Exception("Customer: " & CustomerID & ". From Wallet not found - " & T.fromAddress)
        End If
        ' perform checks if amount is available, wallets and reserves are enabled, etc
        If Await CheckAllowances(T, tPath, wFrom, Nothing, P).ConfigureAwait(False) = False Then Return False
        If wFrom.appID > 0 AndAlso Not String.IsNullOrEmpty(wFrom.bbAddress) AndAlso Await CheckBalanceIssues(wFrom).ConfigureAwait(False) Then
            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, $"Balance error").ConfigureAwait(False)
            Return False
        End If
        If T.cancelBy > 0 And T.type <> eTransactionType.VendorAutoPay Then
            Await CancelPendingTransaction(T, Nothing, wFrom, Nothing, "cancelled by user", True).ConfigureAwait(False)
            Return False
        End If
        If Not String.IsNullOrEmpty(wFrom.bbAddress) Then
            Await CancelPendingTransaction(T, P, wFrom, Nothing, "Layer 2 wallets don't support Staking", True).ConfigureAwait(False)
            Return True
        End If
        Dim amount As Decimal = Await CalcAmount(T, fromCoin, toCoin).ConfigureAwait(False)

        If amount < -100 OrElse amount = 0 Then
            Await CancelPendingTransaction(T, P, wFrom, Nothing, "Zero amount transactions cannot be processed", True).ConfigureAwait(False)
            Return True
        End If
        If T.ScheduleID > 0 Then
            Dim availableBalance As Decimal
            availableBalance = CDec(Await GetBalanceAsync(wFrom, fromCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, fromCoin.Decimals))
            If amount > availableBalance Then
                Await CancelPendingTransaction(T, P, wFrom, Nothing, "Not enough balance to complete the transaction").ConfigureAwait(False)
                Return False
            End If
        End If


        ' call PrepareInvest
        Dim req As New InvestPrepare
        Dim Svc As New Invest
        req.PoolKey = T.toAddress.Trim ' "invest:<poolKey>"
        Dim inv = Await InvestHandler.FindInvest(T.CustomerID, req.PoolKey).ConfigureAwait(False)
        Dim offer As InvestOffer = Nothing
        If inv Is Nothing Then
            offer = Await InvestHandler.FindOffer(req.PoolKey.Substring(7)).ConfigureAwait(False)
            If offer Is Nothing Then
                Throw New Exception("Invest offer not found")
            End If
        End If
        req.Coin = Coins.FindCoin(T.fromCoinCode, T.fromNetwork)
        If req.Coin Is Nothing Then
            Throw New Exception("Invest coin not found")
        End If
        req.Amount = T.fromAmount
        req.FromAddress = T.fromAddress
        req.MaxSlippagePercent = T.allowedSlippage
        req.TaskId = T.id.ToString
        Dim detail = Await Svc.PrepareInvestAsync(If(inv Is Nothing, offer.ProviderID, inv.ProviderID), req).ConfigureAwait(False)
        Await ExecutionTimeLogger.Stop($"TransactionProcessor.InvestStep1.PrepareInvestAsync({T.id})(task:{detail.ExchangeTaskId})", stStep1).ConfigureAwait(False)
        If detail.ExchangeTaskId = 0 Then
            T.LastError = detail.lastError
            If String.IsNullOrEmpty(T.LastError) Then
                T.LastError = "Got unknown error while preparing investment"
            End If
            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, T.LastError, ExchangeTaskState.ExchangeTaskCreate).ConfigureAwait(False)
            Throw New Exception(T.LastError)
        End If
        If inv Is Nothing Then
            ' create invest record
            inv = New Investment
            inv.ProviderID = offer.ProviderID
            inv.AppID = wFrom.App.ID
            inv.ID = 0
            inv.CustomerID = T.CustomerID
            inv.OfferID = offer.ID
            inv.Status = 1
            inv.TransactionID = T.id
            inv.CreateBy = T.createBy
            Dim DT = Await Biz.Services.ServiceFactory.GetInvestService().SaveInvestmentAsync(inv).ConfigureAwait(False)
            inv = New Investment(DT.Select()(0))
            Await ExecutionTimeLogger.Stop($"TransactionProcessor.InvestStep1.SaveInvestment({T.id})(ID:{inv.ID})", stStep1).ConfigureAwait(False)
        End If

        ' save investTaskID into DB
        T.exchangeTicketID = detail.ExchangeTaskId
        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionExchangeStateAsync(T, ExchangeTaskState.GotExchangeTask, T.exchangeTicketID).ConfigureAwait(False)
        Await ExecutionTimeLogger.Stop($"TransactionProcessor.InvestStep1.TaskSaved({T.id})(task:{detail.ExchangeTaskId})", stStep1).ConfigureAwait(False)
        ' save investID into DB and move to next step (4)
        T.investID = inv.ID
        T.confirmStatus = eTransactionStatus.Processing
        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionInvestIDAsync(T).ConfigureAwait(False)
        Await ExecutionTimeLogger.Stop($"TransactionProcessor.InvestStep1.EndSuccess({T.id})", stStep1).ConfigureAwait(False)
        Return True
    End Function

    Private Async Function CloseInvestStep1(T As Transaction) As Task(Of Boolean)
        Dim pList As New List(Of SqlParameter)
        Dim st As Long = ExecutionTimeLogger.Start()
        ' check if investID already assigned and move to next step(4) if so
        If T.exchangeTicketID > 0 Then
            ' move to step(4) after signing next transaction detail
            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
            pList.Add(New SqlParameter("@confirmDate", Now))
            st = ExecutionTimeLogger.Start()
            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop($"TransactionProcessor.CloseInvestStep1.spSaveTransaction1({T.id})", st).ConfigureAwait(False)
            Return True
        End If
        Dim toCoin = Coins.FindCoin(T.toCoinCode, T.Network)
        Dim DB = Biz.Services.ServiceFactory.GetInvestService()
        Dim dtInvest = Await DB.GetInvestmentAsync(T.CustomerID, T.investID).ConfigureAwait(False)
        If dtInvest.Rows.Count = 0 Then Throw New Exception($"Investment {T.investID} not found")
        Dim rows = dtInvest.Select($"providerAccountID='{T.fromAddress}'")
        If rows.Count() = 0 Then Throw New Exception($"Investment with accountID: {T.fromAddress} not found")
        Dim inv = New Investment(rows(0))
        If T.cancelBy > 0 And T.type <> eTransactionType.VendorAutoPay Then
            Await CancelPendingTransaction(T, Nothing, Nothing, Nothing, "cancelled by user", True).ConfigureAwait(False)
            Return False
        End If
        Dim Svc = New Invest()
        Dim req As New InvestWithdrawalPrepare With {
            .Amount = T.fromAmount,
            .Coin = toCoin,
            .ProviderAccountID = inv.ProviderAccountID,
            .TaskID = T.id,
            .ToWallet = T.toAddress,
            .FromWallet = T.toAddress
            }
        Dim detail = Await Svc.PrepareWithdrawal(inv.ProviderID, req).ConfigureAwait(False)
        If detail.ExchangeTaskId = 0 Then
            T.LastError = detail.lastError
            If String.IsNullOrEmpty(T.LastError) Then
                T.LastError = "Got unknown error while preparing investment"
            End If
            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, T.LastError, ExchangeTaskState.ExchangeTaskCreate).ConfigureAwait(False)
            Throw New Exception(T.LastError)
        End If
        T.exchangeTicketID = detail.ExchangeTaskId
        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionExchangeStateAsync(T, ExchangeTaskState.GotExchangeTask, T.exchangeTicketID).ConfigureAwait(False)
        Await ExecutionTimeLogger.Stop($"TransactionProcessor.CloseInvestStep1.TaskSaved({T.id})(task:{detail.ExchangeTaskId})", st).ConfigureAwait(False)
        T.investID = inv.ID
        T.confirmStatus = eTransactionStatus.Processing
        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionInvestIDAsync(T).ConfigureAwait(False)
        Await ExecutionTimeLogger.Stop($"TransactionProcessor.CloseInvestStep1.EndSuccess({T.id})", st).ConfigureAwait(False)
        Return True
    End Function

    Private Sub PopulateMPCDetailsForSigning(transactionId As Integer, irt As InvestRawTransactions)
        Dim ctd = New ChildTxDetails With {.ExpectedTransactionsCount = irt.ExpectedTransactionsCount}
        Dim dDescr = New Dictionary(Of String, String)()
        If irt.ExpectedActions IsNot Nothing Then
            ctd.Descriptions = irt.ExpectedActions.Select(Function(x) New SignTxInfo With {.Key = x.TxKey, .Description = x.InfoDataStr}).ToList()

            Dim mrs = ServiceFactory.GetMpcRequestsService()
            mrs.RegisterTxSigningRequestChildDetails(transactionId, ctd)
        End If

        ' now we use ExpectedActions instead of transactions

        'If irt.Transactions IsNot Nothing Then
        '    irt.Transactions.ToList().ForEach(Sub(x) dDescr($"{x.Nonce}") = x.Description)
        '    ctd.Descriptions = dDescr.Select(Function(k) New SignTxInfo With {.Key = k.Key, .Description = k.Value}).ToList()

        '    Dim mrs = ServiceFactory.GetMpcRequestsService()
        '    mrs.RegisterTxSigningRequestChildDetails(transactionId, ctd)
        'End If
    End Sub

    Private Sub MarkMPCDetailsAsFinished(transactionId As Integer, irt As InvestRawTransactions)
        Dim mrs = ServiceFactory.GetMpcRequestsService()
        Dim sr = New MpcSignatureData With {.TransactionId = transactionId, .LastError = irt?.lastError, .IsFinished = True, .IsSuccess = (irt IsNot Nothing AndAlso irt.Status = ExchangeService.ExchangeTaskState.Completed), .MessagesToSign = New List(Of MsgToSign)()}
        mrs.RegisterTxSigningRequest(sr)
    End Sub

    Private Async Function InvestStep4(T As Transaction) As Task
        Dim wFrom As CustomerAccount
        Dim modeWithdrawal = T.fromAddress.StartsWith("invest:")
        If modeWithdrawal Then
            wFrom = FindWallet(T.toAddress, T.toCoinCode, T.Network)
        Else
            wFrom = FindWallet(T.fromAddress, T.fromCoinCode, T.fromNetwork)
        End If
        If wFrom IsNot Nothing Then T.fromWallet = wFrom
        ' check status and get list of details
        Dim DB = Biz.Services.ServiceFactory.GetInvestService()
        Dim dtInvest = Await DB.GetInvestmentAsync(T.CustomerID, T.investID).ConfigureAwait(False)
        If dtInvest.Rows.Count = 0 Then Throw New Exception($"Investment {T.investID} not found")
        Dim inv = New Investment(dtInvest.Rows(0))
        Dim Svc = New Invest()
        Dim mrs = ServiceFactory.GetMpcRequestsService()
        Dim sr = mrs.GetTxSigningRequest(T.id)
        Dim signingInProgress = sr IsNot Nothing AndAlso sr.ClientStartedSigning AndAlso Not sr.ClientFinishedSigning AndAlso (Now - sr.ClientSigningStartedAt).TotalMinutes < 1 AndAlso T.Details.FirstOrDefault(Function(x) x.Status Is Nothing AndAlso x.SignStatus = 1 AndAlso x.groupID = sr.GroupID) IsNot Nothing
        Dim isCancelRequested As Boolean = isCancelRequestedAndAvailable(T)
        If isCancelRequested OrElse T.Details.Count = 0 OrElse (Now - T.ExchangeStateDate >= TimeSpan.FromSeconds(10) AndAlso Not signingInProgress) Then

            Dim rslt As InvestRawTransactions = Nothing
            If Not isCancelRequested Then

                rslt = Await Svc.GetRawTransactions(inv.ProviderID, T.exchangeTicketID, mrs.IsClientSignerOnline(T.id)).ConfigureAwait(False)
                If Not String.IsNullOrEmpty(rslt.lastError) AndAlso rslt.Status <> ExchangeService.ExchangeTaskState.Completed AndAlso rslt.Status <> ExchangeService.ExchangeTaskState.Cancelled Then
                    Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, rslt.lastError, rslt.Status, T.exchangeTicketID).ConfigureAwait(False)
                    Return
                End If
                If inv.ExpectedTransactionsCount <> rslt.ExpectedTransactionsCount OrElse inv.ProviderAccountID <> rslt.InvestId OrElse rslt.Status = ExchangeService.ExchangeTaskState.Completed Then
                    If inv.ProviderAccountID <> rslt.InvestId Then inv.ProviderAccountID = rslt.InvestId
                    If inv.ExpectedTransactionsCount <> rslt.ExpectedTransactionsCount Then inv.ExpectedTransactionsCount = rslt.ExpectedTransactionsCount
                    If rslt.Status = ExchangeService.ExchangeTaskState.Completed Then
                        inv.Status = 2 ' status: Invested
                        'ElseIf rslt.Status = ExchangeService.ExchangeTaskState.Closed Then
                        '    inv.Status = 3 ' status: Closed
                        If modeWithdrawal AndAlso T.fromAmount = -100 Then
                            inv.Status = 3 ' status: Closed
                        End If
                    End If
                    Await DB.SaveInvestmentAsync(inv).ConfigureAwait(False)
                End If
            End If
            If isCancelRequested OrElse rslt?.Status = ExchangeService.ExchangeTaskState.Cancelled Then
                MarkMPCDetailsAsFinished(T.id, rslt)
                'TODO добавить рефанды и комиссии, если применимо
                If rslt?.Fees IsNot Nothing Then
                    Dim dir = If(modeWithdrawal, eTransferDirection.Receiving, eTransferDirection.Sending)
                    Dim realFee = SessionBasket.GetTransferFeeWithProfit(Customer, rslt.Fees, 0, 0, eAnonymousType.None, False, 0, 0, T.toCoinCode, dir, False).Amount
                    Dim filedFee = SessionBasket.GetTransferFeeWithProfit(Customer, rslt.Fees, T.fromAmountFiat, 0, eAnonymousType.None, False, T.id, 0, T.toCoinCode, dir, False).Amount
                    Dim filedGasAmount = rslt.Fees.Where(Function(x) x.FeeType = ExchangeService.FeeType.Network).Select(Function(x) x.AmountUSD).DefaultIfEmpty(0).Sum
                    Dim feeId As Integer = Await InsertTransactionFeeAsync(T.id, 0, -realFee, -filedFee, eTransactrionFeeType.Exchange, Nothing, T.exchangeTicketID).ConfigureAwait(False)
                    Await InsertTransactionFeeDetailsAsync(feeId, T, Customer.ReserveID, T.fromAmountFiat, rslt.Fees).ConfigureAwait(False)
                End If

                Await CancelPendingTransaction(T, Nothing, wFrom, Nothing, If(T.cancelBy > 0, "canceled by user", "canceled by exchange service"), True).ConfigureAwait(False)

                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.fromAddress, T.fromCoinCode)
                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.toAddress, T.fromCoinCode)

                If inv.Status <> Investment.eStatus.Closed AndAlso Not modeWithdrawal AndAlso inv.Status = Investment.eStatus.NotInvested Then
                    inv.Status = Investment.eStatus.Closed
                    Await DB.SaveInvestmentAsync(inv).ConfigureAwait(False)
                End If

                Return
            ElseIf rslt?.Status = ExchangeService.ExchangeTaskState.Completed Then
                MarkMPCDetailsAsFinished(T.id, rslt)
                Dim book As New InvestTransfer() With {
                    .ID = 0,
                    .InvestID = inv.ID,
                    .TransactionID = T.id,
                    .Dt = Now,
                    .Direction = If(modeWithdrawal, eInvestDirection.Withdrowal, eInvestDirection.Deposit),
                    .CoinCode = If(modeWithdrawal, T.toCoinCode, T.fromCoinCode),
                    .Network = If(modeWithdrawal, T.Network, T.fromNetwork),
                    .Amount = If(modeWithdrawal, rslt.ToAmount, rslt.FromAmount),
                    .AmountFiat = Await CoinRates.ConvertAmountAsync(T.fromCoinCode, FiatCode, If(modeWithdrawal, rslt.ToAmount, rslt.FromAmount)).ConfigureAwait(False)
                    }
                Await DB.SaveInvestBookAsync(book).ConfigureAwait(False)

                Await InvestHandler.UpdateBalances(inv).ConfigureAwait(False)
                If inv.ProviderID = 2 OrElse inv.ProviderID = 3 Then ' update position using latest totals
                    Await InvestHandler.UpdateBalances(inv).ConfigureAwait(False)
                End If

                Dim pList As New List(Of SqlParameter) From {
                    New SqlParameter("@id", T.id),
                    New SqlParameter("@customerID", T.CustomerID),
                    New SqlParameter("@createBy", DBNull.Value),
                    New SqlParameter("@confirmStatus", eTransactionStatus.Complete),
                    New SqlParameter("@confirmDate", Now)
                    }
                If rslt.FromAmount > 0 Then
                    T.fromAmount = rslt.FromAmount
                    T.fromAmountFiat = Await CoinRates.ConvertAmountAsync(book.CoinCode, FiatCode, T.fromAmount).ConfigureAwait(False)
                    pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
                    pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
                ElseIf modeWithdrawal AndAlso rslt.ToAmount > 0 Then
                    T.fromAmount = rslt.ToAmount
                    T.fromAmountFiat = Await CoinRates.ConvertAmountAsync(book.CoinCode, FiatCode, T.fromAmount).ConfigureAwait(False)
                    pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
                    pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
                End If
                If rslt.ToAmount > 0 Then
                    T.toAmount = rslt.ToAmount
                    T.toAmountFiat = Await CoinRates.ConvertAmountAsync(T.toCoinCode, FiatCode, T.fromAmount).ConfigureAwait(False)
                    pList.Add(New SqlParameter("@toAmount", T.toAmount))
                    pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))
                End If

                Dim dir = If(modeWithdrawal, eTransferDirection.Receiving, eTransferDirection.Sending)
                Dim realFee = SessionBasket.GetTransferFeeWithProfit(Customer, rslt.Fees, 0, 0, eAnonymousType.None, False, 0, 0, T.toCoinCode, dir, False).Amount
                Dim filedFee = SessionBasket.GetTransferFeeWithProfit(Customer, rslt.Fees, T.fromAmountFiat, 0, eAnonymousType.None, False, T.id, 0, T.toCoinCode, dir, False).Amount
                Dim filedGasAmount = rslt.Fees.Where(Function(x) x.FeeType = ExchangeService.FeeType.Network).Select(Function(x) x.AmountUSD).DefaultIfEmpty(0).Sum
                Dim feeId As Integer = Await InsertTransactionFeeAsync(T.id, 0, -realFee, -filedFee, eTransactrionFeeType.Exchange, Nothing, T.exchangeTicketID).ConfigureAwait(False)
                Await InsertTransactionFeeDetailsAsync(feeId, T, Customer.ReserveID, T.fromAmountFiat, rslt.Fees).ConfigureAwait(False)

                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.fromAddress, T.fromCoinCode)
                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.toAddress, T.fromCoinCode)


                T.confirmStatus = eTransactionStatus.Complete
                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)
                Return
            End If

            For Each tx As ExchangeTaskResult.TransactionInfo In rslt.Transactions
                Dim D = T.Details.FirstOrDefault(Function(x) x.groupID = tx.GroupID)
                If D Is Nothing Then
                    Dim fromCoin = Coins.FindCoin(tx.FromCoinCode, tx.Network)
                    D = New TransactionDetail With {
                        .id = If(D IsNot Nothing AndAlso tx.RawTx <> D.rawTx, D.id, 0),
                        .transactionID = T.id,
                        .rawTx = tx.RawTx,
                        .fromWallet = tx.FromAddress,
                        .toWallet = tx.ToAddress,
                        .fromCoinCode = tx.FromCoinCode,
                        .fromAmount = tx.Amount * Math.Pow(10, fromCoin.Decimals),
                        .gasLimit = tx.GasLimit,
                        .gasPrice = tx.GasPrice,
                        .nonce = tx.Nonce,
                        .isGas = 0,
                        .groupID = tx.GroupID,
                        .privateKeyID = wFrom.PrivateKeyID,
                        .signerKeyID = wFrom.SignerKeyID,
                        .lastError = tx.Description,
                        .Network = tx.Network,
                        .SignStatus = eSignTransactionStatus.NotSigned,
                        .FiatCode = FiatCode
                        }
                    Dim DT = Await SaveTransactionDetail(D).ConfigureAwait(False)
                    D.id = CInt(DT.Rows(0)("id"))
                    T.Details.Add(D)
                End If
            Next

            rslt.ExpectedTransactionsCount = T.Details.Where(Function(x) x.SignStatus = eSignTransactionStatus.FullSigned).Count
            rslt.ExpectedTransactionsCount += T.Details.Where(Function(x) x.SignStatus <> eSignTransactionStatus.FullSigned).Select(Function(x) x.nonce).Distinct.Count

            PopulateMPCDetailsForSigning(T.id, rslt)


            T.ExchangeStateDate = Now
        End If

        For Each D In T.Details
            Dim coin = Coins.FindCoin(D.fromCoinCode, D.Network)
            If Not String.IsNullOrEmpty(D.txID) AndAlso Not D.isGas AndAlso String.IsNullOrEmpty(D.groupID) = False AndAlso Not D.Status.HasValue() Then
                Dim TE As New TransferEvent With {
                    .TxID = D.txID,
                    .RawTx = D.rawTx
                    }
                Dim status = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(TE, Nothing, coin, 1).ConfigureAwait(False)
                If status.Status = eTransactionStatus.Complete Then
                    Await Svc.NotifyTransaction(inv.ProviderID, T.exchangeTicketID, D.groupID, D.txID, TE.RawTx, Nothing).ConfigureAwait(False)
                    Await SaveTransactionDetailStatus(CN, status.Status, D).ConfigureAwait(False)
                ElseIf status.Status = eTransactionStatus.Cancelled Then
                    Await Svc.NotifyTransaction(inv.ProviderID, T.exchangeTicketID, D.groupID, D.txID, TE.RawTx, "Transaction Failed").ConfigureAwait(False)
                    Await SaveTransactionDetailStatus(CN, status.Status, D).ConfigureAwait(False)
                End If
            End If
        Next
        For Each N In T.Details.Select(Function(x) x.nonce).Distinct.OrderBy(Function(y) y)
            Dim D = T.Details.Where(Function(x) x.nonce = N AndAlso Not x.isGas AndAlso Val(x.groupID) > 0).OrderByDescending(Function(y) CInt(y.groupID)).FirstOrDefault()
            If D IsNot Nothing AndAlso String.IsNullOrEmpty(D.txID) AndAlso D.Status Is Nothing Then
                Dim coin = Coins.FindCoin(D.fromCoinCode, D.Network)
                Dim PK = Await GlobalStaffing.Common.GetVaultStringAsync(D.privateKeyID).ConfigureAwait(False)
                Dim SK = Nothing
                If Not String.IsNullOrEmpty(D.signerKeyID) Then
                    SK = Await GlobalStaffing.Common.GetVaultStringAsync(D.signerKeyID).ConfigureAwait(False)
                End If
                If coin.IsNative = False Then
                    Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(Customer.themeURL, T, 0, 0, 0, GetReplenishmentConfig(eReplenishmentType.Regular, wFrom), D.fromWallet, FiatCode, 0, coin, T.toAddress, True).ConfigureAwait(False)
                End If

                Dim te = Await SendAsync(CN, T, D.intermediateID, D.reserveID, D.investID, D.fromWallet, PK, SK, D.privateKeyID, D.signerKeyID, D.toWallet, coin, D.fromAmount, Nothing, Nothing, D.isGas, False, D.groupID, Nothing, False, dontSend:=False).ConfigureAwait(False)
                Await Svc.NotifyTransaction(inv.ProviderID, T.exchangeTicketID, D.groupID, te?.TxID, te?.RawTx, te?.LastError?.Message).ConfigureAwait(False)
                If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                    Dim bal = CDec(Await GetBalanceAsync(wFrom, coin).ConfigureAwait(False))
                    If bal < D.fromAmount OrElse (te?.LastError IsNot Nothing AndAlso te.LastError.ToString().IndexOf("Not enough funds") >= 0) Then
                        T.LastError = $"Not enough balance to complete transaction. Required: {D.fromAmount / CDec(Math.Pow(10, coin.Decimals))}, Awailable: {CDec(bal) / CDec(Math.Pow(10, coin.Decimals))}"
                        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, T.LastError, exchangeTicketId:=T.exchangeTicketID).ConfigureAwait(False)
                        Return
                    End If
                    If te?.LastError IsNot Nothing AndAlso te.LastError.Message.IndexOf("toAddress") >= 0 Then
                        T.LastError = te.LastError.Message
                        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, T.LastError, exchangeTicketId:=T.exchangeTicketID).ConfigureAwait(False)
                        Return
                    End If
                    Throw New Exception("Error on process invest transaction in SendAsync", te?.LastError)
                End If
            End If
        Next

    End Function

    Private Function isCancelRequestedAndAvailable(T As Transaction) As Boolean
        If T.cancelBy = 0 Then Return False
        If T.Details.Exists(Function(x) x.BlockNumber > 0 AndAlso x.isGas = 0) Then Return False
        Return True
    End Function

    Private Async Function SaveTransactionDetail(D As TransactionDetail) As Task(Of DataTable)
        Dim pDetail As New List(Of SqlParameter)
        If D.id > 0 Then
            pDetail.Add(New SqlParameter("@id", D.id))
        End If
        pDetail.Add(New SqlParameter("@transactionID", D.transactionID))
        If D.intermediateID > 0 Then pDetail.Add(New SqlParameter("@intermediateID", D.intermediateID))
        If D.reserveID > 0 Then pDetail.Add(New SqlParameter("@reserveID", D.reserveID))
        If D.investID > 0 Then pDetail.Add(New SqlParameter("@investID", D.investID))
        If Not String.IsNullOrEmpty(D.txID) Then
            pDetail.Add(New SqlParameter("@txID", D.txID))
        End If
        If String.IsNullOrEmpty(D.rawTx) = False Then
            pDetail.Add(New SqlParameter("@rawTx", D.rawTx))
        End If
        pDetail.Add(New SqlParameter("@fromWallet", D.fromWallet))
        pDetail.Add(New SqlParameter("@toWallet", D.toWallet))
        pDetail.Add(New SqlParameter("@fromCoinCode", D.fromCoinCode))
        pDetail.Add(New SqlParameter("@fromAmount", D.fromAmount))
        pDetail.Add(New SqlParameter("@gasLimit", CDec(D.gasLimit)))
        pDetail.Add(New SqlParameter("@gasPrice", CDec(D.gasPrice)))
        pDetail.Add(New SqlParameter("@nonce", CDec(D.nonce)))
        pDetail.Add(New SqlParameter("@isGas", D.isGas))
        If D.Status.HasValue Then
            pDetail.Add(New SqlParameter("@status", D.Status))
        End If
        If String.IsNullOrEmpty(D.groupID) = False Then
            pDetail.Add(New SqlParameter("@groupID", D.groupID))
        End If
        pDetail.Add(New SqlParameter("@pkID", D.privateKeyID))
        pDetail.Add(New SqlParameter("@skID", D.signerKeyID))
        If Not String.IsNullOrEmpty(D.lastError) Then
            pDetail.Add(New SqlParameter("@lastError", D.lastError))
        End If
        pDetail.Add(New SqlParameter("@network", D.Network))
        If D.BlockNumber <> 0 Then
            pDetail.Add(New SqlParameter("@blockNumber", CDec(D.BlockNumber)))
        End If
        If D.id > 0 Then
            pDetail.Add(New SqlParameter("@updateOnly", 1))
        End If
        pDetail.Add(New SqlParameter("@allowDecrease", D.AllowDecrease))
        pDetail.Add(New SqlParameter("@signStatus", D.SignStatus))
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransactionDetail", pDetail.ToArray).ConfigureAwait(False)
        Return DT
    End Function


End Class