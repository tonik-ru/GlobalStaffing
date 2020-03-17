Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto

Imports GlobalStaffingService
Imports Soss.Client
Imports System.Linq

<WorkingPeriod(15.0)>
Public Class PendingTransactionHandler
    Inherits HandlerBase
    Shared Sub New()
        Dim reader = New AppSettingsReader()
        EthReplenishment.AmountFiat = reader.GetValue("EthReplenishmentAmount", GetType(Decimal))
        EthReplenishment.LowLimit = reader.GetValue("EthReplenishmentLowLimit", GetType(Decimal))
        EthReplenishment.FromAddress = reader.GetValue("EthReplenishmentFromAddress", GetType(String))
        EthReplenishment.PrivateKey = reader.GetValue("EthReplenishmentPrivateKey", GetType(String))
        IntermediateReplenishment.AmountFiat = reader.GetValue("IntermediateReplenishmentAmount", GetType(Decimal))
        IntermediateReplenishment.LowLimit = reader.GetValue("IntermediateReplenishmentLowLimit", GetType(Decimal))
        IntermediateReplenishment.FromAddress = reader.GetValue("IntermediateReplenishmentFromAddress", GetType(String))
        IntermediateReplenishment.PrivateKey = reader.GetValue("IntermediateReplenishmentPrivateKey", GetType(String))
        RefundReplenishment.AmountFiat = reader.GetValue("RefundReplenishmentAmount", GetType(Decimal))
        RefundReplenishment.LowLimit = reader.GetValue("RefundReplenishmentLowLimit", GetType(Decimal))
        RefundReplenishment.FromAddress = reader.GetValue("RefundReplenishmentFromAddress", GetType(String))
        RefundReplenishment.PrivateKey = reader.GetValue("RefundReplenishmentPrivateKey", GetType(String))
        Rnd = New Random
        Rnd.Next()
        Rnd.Next()
    End Sub

    Const AnonymousReserve As Decimal = 0.005
    Const OutputReserve As Decimal = 0.04
    Const OutputReserveMin As Decimal = 0.02
    Const ReplenismentReserve As Decimal = 0.0015

    Shared Property Rnd As Random

    Shared Property ethcoin As New CryptoCoin With {.CoinCode = "ETH", .Decimals = 18, .ContractAddress = ""}

    Public Shared Property EthReplenishment As New EthReplenishment
    Public Shared Property IntermediateReplenishment As New EthReplenishment
    Public Shared Property RefundReplenishment As New EthReplenishment

    Private Property Profiles As List(Of DestinationProfile)

    Public Shared ReadOnly Property isEthReplenishmentAvailable As Boolean
        Get
            Return EthReplenishment.AmountFiat > 0 AndAlso EthReplenishment.LowLimit > 0 AndAlso Not String.IsNullOrEmpty(EthReplenishment.FromAddress) AndAlso Not String.IsNullOrEmpty(EthReplenishment.PrivateKey)
        End Get
    End Property

    Public Shared ReadOnly Property isIntermediateReplenishmentAvailable As Boolean
        Get
            Return IntermediateReplenishment.AmountFiat > 0 AndAlso IntermediateReplenishment.LowLimit > 0 AndAlso Not String.IsNullOrEmpty(IntermediateReplenishment.FromAddress) AndAlso Not String.IsNullOrEmpty(IntermediateReplenishment.PrivateKey)
        End Get
    End Property

    Protected Overrides Async Function RunAsync() As Task
        Dim currentTransaction As Transaction = Nothing
        Dim lastException As Exception = Nothing
        'If CustomerID <> 4 Then Return
        Try
            Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)
            Profiles = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).ToList

            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", -1), New SqlParameter("@status", eTransactionStatus.SentToDestination)}).ConfigureAwait(False)
            If DT.Rows.Count > 0 Then
                For Each R As DataRow In DT.Rows
                    currentTransaction = New Transaction(CN, R)
                    If currentTransaction.type <> eTransactionType.Refund Then
                        Await ProcessStep8(currentTransaction).ConfigureAwait(False)
                    End If
                Next
                currentTransaction = Nothing
            End If

            DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", -1), New SqlParameter("@status", eTransactionStatus.Step7)}).ConfigureAwait(False)
            If DT.Rows.Count > 0 Then
                For Each R As DataRow In DT.Rows
                    currentTransaction = New Transaction(CN, R)
                    If currentTransaction.type <> eTransactionType.Refund Then
                        Await ProcessStep7(currentTransaction).ConfigureAwait(False)
                    End If
                Next
                currentTransaction = Nothing
            End If

            DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", -1), New SqlParameter("@status", eTransactionStatus.Step6)}).ConfigureAwait(False)
            If DT.Rows.Count > 0 Then
                For Each R As DataRow In DT.Rows
                    currentTransaction = New Transaction(CN, R)
                    If currentTransaction.type <> eTransactionType.Refund Then
                        Await ProcessStep6(currentTransaction).ConfigureAwait(False)
                    End If
                Next
                currentTransaction = Nothing
            End If

            DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", -1), New SqlParameter("@status", eTransactionStatus.ProcessingInt)}).ConfigureAwait(False)
            If DT.Rows.Count > 0 Then
                For Each R As DataRow In DT.Rows
                    currentTransaction = New Transaction(CN, R)
                    If currentTransaction.type <> eTransactionType.Refund Then
                        If reserveID > 0 Then
                            Await ProcessStep5(currentTransaction).ConfigureAwait(False)
                        Else
                            Await ProcessIntermediateStep(currentTransaction).ConfigureAwait(False)
                        End If
                    End If
                Next
                currentTransaction = Nothing
            End If

            DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", -1), New SqlParameter("@status", eTransactionStatus.Processing)}).ConfigureAwait(False)
            If DT.Rows.Count > 0 Then
                For Each R As DataRow In DT.Rows
                    currentTransaction = New Transaction(CN, R)
                    If currentTransaction.type <> eTransactionType.Refund Then
                        If reserveID > 0 Then
                            Await ProcessStep4(currentTransaction).ConfigureAwait(False)
                        Else
                            Await CheckProcessingStatusTransaction(currentTransaction).ConfigureAwait(False)
                        End If
                    End If
                Next
                currentTransaction = Nothing
            End If

            DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", -1), New SqlParameter("@status", 1)}).ConfigureAwait(False)
            If DT.Rows.Count > 0 Then
                Dim reserve As Decimal = 0
                Dim transactions = DT.Select("type<>8").Select(Function(x) New Transaction(CN, x))

                For Each T As Transaction In transactions
                    currentTransaction = T
                    If reserveID > 0 Then
                        Await ProcessStep1(T).ConfigureAwait(False)
                    Else
                        Await ProcessTransaction(T).ConfigureAwait(False)
                    End If
                Next
                currentTransaction = Nothing
            End If
        Catch ex As Exception
            Logger.Log("PendingTransactionHandler.RunAsync", New Exception("error on processing transaction " & currentTransaction?.id, ex))
            lastException = ex
        End Try
        If lastException IsNot Nothing AndAlso currentTransaction IsNot Nothing Then
            Dim pList As New List(Of SqlParameter)

            If lastException.ToString.Contains("TES: Validation errors") Then 'crypto.exchange can throw validation error
                pList.Add(New SqlParameter("@exchangeTicketID", -2)) 'treat as cancel, because Exchange rejected to accept
                pList.Add(New SqlParameter("@lastError", lastException.Message))
            Else
                pList.Add(New SqlParameter("@lastError", "Unexpected error: " & lastException.Message))
            End If

            Try
                pList.Add(New SqlParameter("@id", currentTransaction.id))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)
            Catch ex As Exception
                Logger.Log("PendingTransactionHandler.RunAsync.ExceptionHandler", ex)
            End Try
        End If
    End Function

    Public Shared Async Function ReplenishGasIfNeeded(replenishment As EthReplenishment, toAddress As String, FiatCode As String, reserve As Numerics.BigInteger, coinCode As String) As Task(Of String)
        If coinCode.ToLower = "btc" Then Return "N/A"
        Dim fiatAmount As Decimal = 0
        If replenishment.LowLimit > 0 Then
            Dim ethBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(toAddress, ethcoin).ConfigureAwait(False) - reserve) / CDec(Math.Pow(10, ethcoin.Decimals))
            fiatAmount = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(ethcoin.CoinCode, FiatCode, ethBalance).ConfigureAwait(False)
        End If
        If replenishment.LowLimit <= 0 OrElse fiatAmount < replenishment.LowLimit Then
            Dim amount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(ethcoin.CoinCode, FiatCode, replenishment.AmountFiat).ConfigureAwait(False)
            Dim replBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(replenishment.FromAddress, ethcoin).ConfigureAwait(False)) / CDec(Math.Pow(10, ethcoin.Decimals))
            If replBalance < (amount * 2 + Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(ethcoin.CoinCode, FiatCode, 1).ConfigureAwait(False)) Then
                'Await Logger.SendEmailNotificationAsync("Insufficient Gas", $"Need to replenish eth for replenishment source {replenishment.FromAddress}")
                Throw New Exception($"Need to replenish eth for replenishment source {replenishment.FromAddress}")
            End If
            Dim result = Await GlobalStaffingCrypto.Crypto.SendAsync(replenishment.FromAddress, replenishment.PrivateKey, toAddress, ethcoin, amount * CDec(Math.Pow(10, ethcoin.Decimals)), Nothing).ConfigureAwait(False)
            If result Is Nothing OrElse result.LastError IsNot Nothing OrElse String.IsNullOrEmpty(result.TxID) Then
                Throw New Exception("Got error on gas replenishment attempt", result?.LastError)
            End If
            Dim receipt = Await GlobalStaffingCrypto.Crypto.WaitReceipt(ethcoin, result.TxID).ConfigureAwait(False)
            If receipt Then Return result.TxID
        End If
        Return Nothing
    End Function

    Private Async Function ProcessStep1(T As Transaction) As Task
        'starting of transaction through reserves

        Dim pList As New List(Of SqlParameter)
        Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
        Dim fromCoin As CryptoCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = T.fromCoinCode)
        Dim toCoin As CryptoCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = T.toCoinCode)
        Dim newConfirmStatus As eTransactionStatus = eTransactionStatus.Pending

        'Calculate amount
        Dim amount As Decimal = T.fromAmount ' especially if fromAmountFixed is true
        If T.toAmountFixed Then
            T.fromAmountFiat = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.toCoinCode, FiatCode, T.toAmount).ConfigureAwait(False), 2)
        End If
        If Not T.fromAmountFixed AndAlso (T.toAmountFixed OrElse T.type > eTransactionType.ExchangeFee) Then
            amount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(T.fromCoinCode, FiatCode, T.fromAmountFiat).ConfigureAwait(False)
            If fromCoin.isStableCoin Then amount = Math.Ceiling(amount * 100) / 100
        Else
            T.fromAmountFiat = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.fromAmount).ConfigureAwait(False), 2)
        End If
        If amount <= 0 Then Return
        Dim amountFiat As Decimal = 0 '  amount is already part of waitingTransactions sum '' If(T.fromAddress = IncomingAddress, T.fromAmountFiat, 0)
        Dim cf = SessionBasket.CheckFeeFunds(Customer, T.estimateFee, amountFiat)
        Select Case cf("result")
            Case "fail"
                newConfirmStatus = eTransactionStatus.Cancelled
            Case "confirm", "success"
                If CDec(cf("needed")) > 0 Then
                    Await SendFee(T, CDec(cf("needed"))).ConfigureAwait(False)
                End If
        End Select
        If newConfirmStatus <> eTransactionStatus.Cancelled Then

            'Replenish source wallet with eth for gas if needed before sending coins
            If fromCoin.isEthBlockchain AndAlso isEthReplenishmentAvailable Then
                Dim ethamount As Decimal = If(fromCoin.CoinCode.ToLower = "eth", amount, 0)
                Await ReplenishGasIfNeeded(EthReplenishment, T.fromAddress, FiatCode, New Numerics.BigInteger(ethamount * CDec(Math.Pow(10, ethcoin.Decimals))), fromCoin.CoinCode).ConfigureAwait(False)
            End If

            Dim Wfrom = Wallets.FirstOrDefault(Function(x)
                                                   If T.fromAddress.StartsWith("accID:") Then
                                                       Return x.ID = T.fromAddress.Replace("accID:", "")
                                                   Else
                                                       Return x.address.ToLower = T.fromAddress.ToLower
                                                   End If
                                               End Function)
            Dim Wto = Wallets.FirstOrDefault(Function(x)
                                                 If T.toAddress.StartsWith("accID:") Then
                                                     Return x.ID = T.toAddress.Replace("accID:", "")
                                                 Else
                                                     Return x.address.ToLower = T.toAddress.ToLower
                                                 End If
                                             End Function)

            If T.type = eTransactionType.Transfer Then 'account transfer
                If Wfrom.typeID = GlobalStaffing.eAccountType.InterestWalet Then
                    Dim forceTransfer = False
                    If Wto.typeID <> GlobalStaffing.eAccountType.IncomeWallet AndAlso Wto.typeID <> GlobalStaffing.eAccountType.StorageWallet Then
                        pList.Add(New SqlParameter("@lastError", "Transfer Destination must be Checking or Saving Wallet."))
                        pList.Add(New SqlParameter("@confirmDate", Now))
                        newConfirmStatus = eTransactionStatus.Cancelled
                    Else
                        If Wfrom.App.InvestTypeID = eInvestAccountType.Unknown Then
                            pList.Add(New SqlParameter("@lastError", "Interest account not found."))
                            pList.Add(New SqlParameter("@confirmDate", Now))
                            newConfirmStatus = eTransactionStatus.Cancelled
                        Else
                            Dim pl As New List(Of SqlParameter)
                            pl.Add(New SqlParameter("@customerID", CustomerID))
                            pl.Add(New SqlParameter("@type", eInvestTransactionType.Withdrawal)) ' from interestWallet to IncomeWallet
                            pl.Add(New SqlParameter("@parentTransactionID", T.id))
                            Dim iaDT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetInvestTransaction", pl.ToArray).ConfigureAwait(False)
                            If iaDT.Rows.Count > 0 Then
                                If iaDT.Rows(0)("confirmStatus") = eTransactionStatus.Complete Then
                                    forceTransfer = True ' coins now got from interest market into our interest account and ready to transfer. continue with transfer
                                ElseIf iaDT.Rows(0)("confirmStatus") = eTransactionStatus.Cancelled Then
                                    pList.Add(New SqlParameter("@lastError", "Interest transaction cancelled."))
                                    pList.Add(New SqlParameter("@confirmDate", Now))
                                    newConfirmStatus = eTransactionStatus.Cancelled
                                End If
                            Else
                                Await InsertInvestTransaction(T, Wfrom, eInvestTransactionType.Withdrawal).ConfigureAwait(False) ' withdrawal
                            End If
                        End If
                    End If
                    If Not forceTransfer Then Return
                End If
            End If
            If T.fromCoinCode = T.toCoinCode AndAlso Not P.useIntermediate AndAlso P.Type = eDestinationProfileType.Wallet AndAlso P.exchangeSplit <= 1 Then
                'Send coins to destination wallet
                Dim te = Await Crypto.SendAsync(T.fromAddress, Wfrom.PrivateKey, T.toAddress, fromCoin, amount * CDec(Math.Pow(10, fromCoin.Decimals)), Nothing).ConfigureAwait(False)
                If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on process transaction wallet/wallet in SendAsync", te?.LastError)
                T.txID = te.TxID
                If T.toAmountFixed OrElse T.type > eTransactionType.ExchangeFee Then
                    T.fromAmount = amount
                End If
                If Not T.toAmountFixed Then
                    T.toAmount = T.fromAmount
                End If
                T.toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.toAmount).ConfigureAwait(False)
                pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
                pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
                pList.Add(New SqlParameter("@toAmount", T.toAmount))
                pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))
                pList.Add(New SqlParameter("@txID", T.txID))

                newConfirmStatus = eTransactionStatus.Processing
            ElseIf T.inv IsNot Nothing OrElse T.type = eTransactionType.Transfer Then
                'Prepare intermediate wallet
                Dim ip As IntermediateProfile = Await PrepareIntermediate(T.id, T.toCoinCode, P, amount).ConfigureAwait(False)
                newConfirmStatus = eTransactionStatus.ProcessingInt

                'Send coins to intermediate wallet
                Dim te = Await Crypto.SendAsync(T.fromAddress, Wfrom.PrivateKey, ip.entryWallet, fromCoin, amount * CDec(Math.Pow(10, fromCoin.Decimals)), Nothing).ConfigureAwait(False)
                If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on process transaction wallet/binance in SendAsync", te?.LastError)
                T.txID = te.TxID
                pList.Add(New SqlParameter("@fromAmount", amount))
                pList.Add(New SqlParameter("@txID", T.txID))

            End If
        End If

        'update transaction in db
        pList.Add(New SqlParameter("@id", T.id))
        pList.Add(New SqlParameter("@customerID", CustomerID))
        pList.Add(New SqlParameter("@createBy", DBNull.Value))
        pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
        pList.Add(New SqlParameter("@confirmDate", Now))

        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)

    End Function

    Private Async Function ProcessTransaction(T As Transaction) As Task
        Dim destAddress As String
        Dim newConfirmStatus As eTransactionStatus
        Dim outputAmount As Decimal = T.toAmount
        If T.inv IsNot Nothing Then outputAmount = T.inv.TotalNoFees()

        If String.IsNullOrEmpty(T.txID) AndAlso T.createDate < Now Then
            If T.type = eTransactionType.Transfer Then 'account transfer
                Dim fromCoin As CryptoCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = T.fromCoinCode)
                Dim toCoin As CryptoCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = T.toCoinCode)
                newConfirmStatus = eTransactionStatus.Processing
                If fromCoin IsNot Nothing Then
                    Dim forceTransfer As Boolean = False
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", T.id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                    Dim Wfrom = Wallets.FirstOrDefault(Function(x)
                                                           If T.fromAddress.StartsWith("accID:") Then
                                                               Return x.ID = T.fromAddress.Replace("accID:", "")
                                                           Else
                                                               Return x.address.ToLower = T.fromAddress.ToLower
                                                           End If
                                                       End Function)
                    Dim Wto = Wallets.FirstOrDefault(Function(x)
                                                         If T.toAddress.StartsWith("accID:") Then
                                                             Return x.ID = T.toAddress.Replace("accID:", "")
                                                         Else
                                                             Return x.address.ToLower = T.toAddress.ToLower
                                                         End If
                                                     End Function)
                    If Wfrom Is Nothing Then
                        pList.Add(New SqlParameter("@lastError", "Source wallet is unknown. Need private key to complete transaction."))
                        pList.Add(New SqlParameter("@confirmDate", Now))
                        newConfirmStatus = eTransactionStatus.Cancelled
                    ElseIf Wto Is Nothing Then
                        pList.Add(New SqlParameter("@lastError", "Destination wallet is unknown. Need private key to complete transaction."))
                        pList.Add(New SqlParameter("@confirmDate", Now))
                        newConfirmStatus = eTransactionStatus.Cancelled
                    ElseIf Wto.typeID = GlobalStaffing.eAccountType.Exchange Then
                        'wallet to exchange
                        If Wfrom.typeID = GlobalStaffing.eAccountType.IncomeWallet OrElse Wfrom.typeID = GlobalStaffing.eAccountType.StorageWallet Then
                            Dim taskDestination As Integer = 0 'auto
                            If Wto.App.exchangeID = GlobalStaffingCrypto.ExchangeService.Exchange.Binance Then
                                taskDestination = 4 'exchange1
                            End If

                            Dim amount = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(T.fromCoinCode, FiatCode, T.fromAmountFiat).ConfigureAwait(False), 2)
                            Dim res = Await Crypto.Exchange(Wfrom.address, Wfrom.PrivateKey, Nothing, fromCoin, toCoin, Now.AddHours(4), 0, amount, 0, Nothing, Nothing, False, "", False, "", "", "", 0, Wto.App.apiKey, Wto.App.SecretKey, Wto.App.proxy, 0, Nothing, 0, Nothing, TimeSpan.Zero, 0, "", Wto.App.exchangeID, "T" + T.id.ToString(), taskDestination).ConfigureAwait(False)
                            If res IsNot Nothing Then
                                If Not String.IsNullOrEmpty(res.LastError) Then
                                    Throw New Exception(res.LastError)
                                End If
                                pList.Add(New SqlParameter("@exchangeTicketID", res.TaskID))
                                pList.Add(New SqlParameter("@exchangeState", res.State))
                                pList.Add(New SqlParameter("@fromAmount", amount))
                            End If
                        Else
                            pList.Add(New SqlParameter("@lastError", "Transfer Source must be Checking or Saving Wallet."))
                            pList.Add(New SqlParameter("@confirmDate", Now))
                            newConfirmStatus = eTransactionStatus.Cancelled
                        End If

                    ElseIf Wfrom.typeID = GlobalStaffing.eAccountType.Exchange Then
                        'exchange to wallet
                        If Wto.typeID = GlobalStaffing.eAccountType.IncomeWallet OrElse Wto.typeID = GlobalStaffing.eAccountType.StorageWallet Then
                            Dim amount = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(T.fromCoinCode, FiatCode, T.fromAmountFiat).ConfigureAwait(False), 2)
                            Dim res = Await Crypto.Exchange(Nothing, Nothing, Wto.address, fromCoin, toCoin, Now.AddHours(4), 0, 0, amount, Nothing, Nothing, False, "", False, "", "", "", 0, Wfrom.App.apiKey, Wfrom.App.SecretKey, Wfrom.App.proxy, 0, Nothing, 0, Nothing, TimeSpan.Zero, 0, "", Wfrom.App.exchangeID, "T" + T.id.ToString(), 0).ConfigureAwait(False)
                            If res IsNot Nothing Then
                                If Not String.IsNullOrEmpty(res.LastError) Then
                                    Throw New Exception(res.LastError)
                                End If
                                pList.Add(New SqlParameter("@exchangeTicketID", res.TaskID))
                                pList.Add(New SqlParameter("@exchangeState", res.State))
                                pList.Add(New SqlParameter("@fromAmount", amount))
                            End If
                        Else
                            pList.Add(New SqlParameter("@lastError", "Transfer Destination must be Checking or Saving Wallet."))
                            pList.Add(New SqlParameter("@confirmDate", Now))
                            newConfirmStatus = eTransactionStatus.Cancelled
                        End If
                    ElseIf (Wfrom.typeID = GlobalStaffing.eAccountType.IncomeWallet OrElse Wfrom.typeID = GlobalStaffing.eAccountType.StorageWallet) AndAlso (Wto.typeID = GlobalStaffing.eAccountType.IncomeWallet OrElse Wto.typeID = GlobalStaffing.eAccountType.StorageWallet OrElse Wto.typeID = GlobalStaffing.eAccountType.InterestWalet) Then
                        'wallet to wallet
                        forceTransfer = True
                    ElseIf Wfrom.typeID = GlobalStaffing.eAccountType.InterestWalet Then
                        If Wto.typeID <> GlobalStaffing.eAccountType.IncomeWallet AndAlso Wto.typeID <> GlobalStaffing.eAccountType.StorageWallet Then
                            pList.Add(New SqlParameter("@lastError", "Transfer Destination must be Checking or Saving Wallet."))
                            pList.Add(New SqlParameter("@confirmDate", Now))
                            newConfirmStatus = eTransactionStatus.Cancelled
                        Else
                            If Wfrom.App.InvestTypeID = eInvestAccountType.Unknown Then
                                pList.Add(New SqlParameter("@lastError", "Interest account not found."))
                                pList.Add(New SqlParameter("@confirmDate", Now))
                                newConfirmStatus = eTransactionStatus.Cancelled
                            Else
                                Dim pl As New List(Of SqlParameter)
                                pl.Add(New SqlParameter("@customerID", CustomerID))
                                pl.Add(New SqlParameter("@type", eInvestTransactionType.Withdrawal)) ' from interestWallet to IncomeWallet
                                pl.Add(New SqlParameter("@parentTransactionID", T.id))
                                Dim iaDT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetInvestTransaction", pl.ToArray).ConfigureAwait(False)
                                If iaDT.Rows.Count > 0 Then
                                    If iaDT.Rows(0)("confirmStatus") = eTransactionStatus.Complete Then
                                        forceTransfer = True ' coins now got from interest market into our interest account and ready to transfer. continue with transfer
                                    ElseIf iaDT.Rows(0)("confirmStatus") = eTransactionStatus.Cancelled Then
                                        pList.Add(New SqlParameter("@lastError", "Interest transaction cancelled."))
                                        pList.Add(New SqlParameter("@confirmDate", Now))
                                        newConfirmStatus = eTransactionStatus.Cancelled
                                    End If
                                Else
                                    Await InsertInvestTransaction(T, Wfrom, eInvestTransactionType.Withdrawal).ConfigureAwait(False) ' withdrawal
                                End If
                            End If
                        End If
                    End If

                    If Wfrom IsNot Nothing AndAlso
                            (Wfrom.typeID <> GlobalStaffing.eAccountType.Exchange AndAlso Wto.typeID <> GlobalStaffing.eAccountType.Exchange AndAlso Wfrom.typeID = GlobalStaffing.eAccountType.InterestWalet) OrElse
                            forceTransfer Then

                        Dim amount = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(T.fromCoinCode, FiatCode, T.fromAmountFiat).ConfigureAwait(False), 2)
                        If isEthReplenishmentAvailable Then
                            Dim ethamount As Decimal = If(fromCoin.CoinCode.ToLower = "eth", amount, 0)
                            Await ReplenishGasIfNeeded(If(Wfrom.address = IncomingAddress, EthReplenishment, IntermediateReplenishment), Wfrom.address, FiatCode, New Numerics.BigInteger(ethamount * CDec(Math.Pow(10, ethcoin.Decimals))), T.fromCoinCode).ConfigureAwait(False)
                        End If
                        If fromCoin.CoinCode <> toCoin.CoinCode OrElse fromCoin.CoinCode.ToLower = "btc" Then
                            Dim taskDestination As Integer = 0 'auto
                            If Wto.App.exchangeID = GlobalStaffingCrypto.ExchangeService.Exchange.Binance Then
                                taskDestination = 4 'exchange1
                            End If
                            Dim res = Await Crypto.Exchange(Wfrom.address, Wfrom.PrivateKey, Wto.address, fromCoin, toCoin, Now.AddHours(4), 0, amount, -1, Nothing, Nothing, False, "", False, PendingTransactionHandler.EthReplenishment.FromAddress, PendingTransactionHandler.EthReplenishment.PrivateKey, "", 0, ExchangeApiKey, ExchangeSecretKey, ExchangeProxy, 0, Nothing, 0, Nothing, TimeSpan.Zero, 0, "", 1, "T" + T.id.ToString(), taskDestination).ConfigureAwait(False)
                            If res IsNot Nothing Then
                                If Not String.IsNullOrEmpty(res.LastError) Then
                                    Throw New Exception(res.LastError)
                                End If
                                pList.Add(New SqlParameter("@exchangeTicketID", res.TaskID))
                                pList.Add(New SqlParameter("@exchangeState", res.State))
                            End If
                        Else
                            Dim te = Await Crypto.SendAsync(Wfrom.address, Wfrom.PrivateKey, T.toAddress, fromCoin, amount * CDec(Math.Pow(10, fromCoin.Decimals)), Nothing).ConfigureAwait(False)
                            If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on process internal transaction in SendAsync", te?.LastError)
                            T.txID = te.TxID
                            T.fromAmount = amount
                            T.toAmount = T.fromAmount
                            T.toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.toAmount).ConfigureAwait(False)
                        End If
                        pList.Add(New SqlParameter("@txID", T.txID))
                        pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
                        pList.Add(New SqlParameter("@toAmount", T.toAmount))
                        pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
                        pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))
                    End If

                    pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                    pList.Add(New SqlParameter("@confirmDate", Now))

                    Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                    If String.IsNullOrEmpty(T.txID) = False Then
                        GlobalStaffing.SessionBasket.ResetAvailableFunds(T.toAddress, T.fromCoinCode)
                    End If

                    If newConfirmStatus = eTransactionStatus.Cancelled Then
                        'write refunded transaction with confirmstatus=2 
                        Await FakeRefund(T).ConfigureAwait(False)
                        'pList.Clear()
                        'pList.Add(New SqlParameter("@id", -1))
                        'pList.Add(New SqlParameter("@customerID", CustomerID))
                        'pList.Add(New SqlParameter("@createBy", DBNull.Value)) 
                        'pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete)) 
                        'pList.Add(New SqlParameter("@confirmDate", Now)) 
                        'pList.Add(New SqlParameter("@fromWallet", T.toAddress)) 
                        'pList.Add(New SqlParameter("@toWallet", T.fromAddress)) 
                        'pList.Add(New SqlParameter("@fromCoinCode", T.fromCoinCode))
                        'pList.Add(New SqlParameter("@toCoinCode", T.fromCoinCode))
                        'pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
                        'pList.Add(New SqlParameter("@toAmount", T.fromAmount))
                        'pList.Add(New SqlParameter("@txID", "N/A"))
                        'pList.Add(New SqlParameter("@type", 8))
                        'pList.Add(New SqlParameter("@parentTransactionID", T.id))
                        'pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
                        'pList.Add(New SqlParameter("@toAmountFiat", T.fromAmountFiat))

                        'Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                    End If
                End If
            ElseIf T.fromCoinCode = T.toCoinCode AndAlso T.ProfileType = 1 Then 'Wallet to wallet
                Dim coin As CryptoCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = T.fromCoinCode)
                If coin IsNot Nothing Then
                    Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
                    Dim amount As Decimal = T.fromAmount
                    If T.type > eTransactionType.ExchangeFee Then
                        amount = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(T.fromCoinCode, FiatCode, T.fromAmountFiat).ConfigureAwait(False), 2)
                    Else 'Incoming, service fee or tax fee
                        outputAmount = amount
                        T.fromAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.fromAmount).ConfigureAwait(False)
                    End If
                    If outputAmount <= 0 Then Return
                    If P.useIntermediate AndAlso coin.CoinCode.ToLower <> "btc" Then
                        Dim ip As IntermediateProfile = Await PrepareIntermediate(T.id, T.toCoinCode, P, outputAmount).ConfigureAwait(False)
                        destAddress = ip.entryWallet
                        newConfirmStatus = eTransactionStatus.ProcessingInt
                    Else
                        destAddress = T.toAddress
                        newConfirmStatus = eTransactionStatus.Processing
                    End If
                    If isEthReplenishmentAvailable Then
                        Dim ethamount As Decimal = If(coin.CoinCode.ToLower = "eth", outputAmount, 0)
                        Await ReplenishGasIfNeeded(EthReplenishment, IncomingAddress, FiatCode, New Numerics.BigInteger(ethamount * CDec(Math.Pow(10, ethcoin.Decimals))), coin.CoinCode).ConfigureAwait(False)
                    End If
                    Dim te = Await Crypto.SendAsync(T.fromAddress, PrivateKey, destAddress, coin, outputAmount * CDec(Math.Pow(10, coin.Decimals)), Nothing).ConfigureAwait(False)
                    If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on process transaction wallet/wallet in SendAsync", te?.LastError)
                    T.txID = te.TxID
                    If T.type > eTransactionType.ExchangeFee Then
                        T.fromAmount = amount
                    End If
                    T.toAmount = T.fromAmount
                    T.toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.toAmount).ConfigureAwait(False)
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", T.id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                    pList.Add(New SqlParameter("@txID", T.txID))
                    pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
                    pList.Add(New SqlParameter("@toAmount", T.toAmount))
                    pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
                    pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))
                    Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                End If
            ElseIf T.inv IsNot Nothing Then ' Wallet to binance
                Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
                Dim fromCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = T.fromCoinCode)
                Dim toCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = T.toCoinCode)
                Dim amount As Decimal = T.fromAmount
                If T.type > eTransactionType.ExchangeFee Then
                    amount = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(T.fromCoinCode, FiatCode, T.fromAmountFiat).ConfigureAwait(False), 2)
                Else
                    T.fromAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.fromAmount).ConfigureAwait(False)
                End If
                If amount <= 0 Then Return
                Dim pList As New List(Of SqlParameter)
                If P.useIntermediate AndAlso fromCoin.CoinCode.ToLower <> "btc" Then
                    If P.Type = eDestinationProfileType.Withdraw Then
                        amount = amount - T.inv.NetworkFee
                    End If

                    Dim ip As IntermediateProfile = Await PrepareIntermediate(T.id, T.fromCoinCode, P, amount).ConfigureAwait(False)
                    newConfirmStatus = eTransactionStatus.ProcessingInt
                    If isEthReplenishmentAvailable Then
                        Dim ethamount As Decimal = If(fromCoin.CoinCode.ToLower = "eth", amount, 0)
                        Await ReplenishGasIfNeeded(EthReplenishment, IncomingAddress, FiatCode, New Numerics.BigInteger(ethamount * CDec(Math.Pow(10, ethcoin.Decimals))), fromCoin.CoinCode).ConfigureAwait(False)
                    End If
                    Dim te = Await Crypto.SendAsync(T.fromAddress, PrivateKey, ip.entryWallet, fromCoin, amount * CDec(Math.Pow(10, fromCoin.Decimals)), Nothing).ConfigureAwait(False)
                    If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on process transaction wallet/binance in SendAsync", te?.LastError)
                    T.txID = te.TxID
                    pList.Add(New SqlParameter("@txID", T.txID))
                Else
                    newConfirmStatus = eTransactionStatus.Processing
                    Dim rAddress As String, rPrivateKey As String
                    If P.useIntermediate Then
                        rAddress = IntermediateReplenishment.FromAddress
                        rPrivateKey = IntermediateReplenishment.PrivateKey
                    Else
                        rAddress = EthReplenishment.FromAddress
                        rPrivateKey = EthReplenishment.PrivateKey
                    End If
                    Dim interWallets As List(Of GlobalStaffingCrypto.WalletAccount) = Nothing
                    If P.exchangeSplit > 1 Then
                        interWallets = New List(Of GlobalStaffingCrypto.WalletAccount)
                        Await PrepareIntermediateForExchangeAsync(interWallets, P.exchangeSplit, T.toCoinCode, Nothing).ConfigureAwait(False)
                    End If
                    Dim withdrawBankID As String = If(CType(P.withdrawExchangeID, ExchangeService.Exchange) = ExchangeService.Exchange.BitPay, T.WithdrawInvoiceID, P.withdrawBankID)
                    Dim exchangeID As Integer = 1 'Binance
                    Dim withdrawExchangeID As Integer = P.withdrawExchangeID
                    Dim WithdrawToBank As Boolean = True
                    Dim exchangeSecret = ExchangeSecretKey
                    Dim ExchangeApiKeyLocal = ExchangeApiKey
                    Dim ExchangeProxyLocal = ExchangeProxy
                    Dim TaskDestination As Integer = 0 'auto
                    If P.Type = eDestinationProfileType.Withdraw Then
                        amount = amount - T.inv.NetworkFee
                        outputAmount = T.inv.TotalNoFees
                        exchangeID = withdrawExchangeID
                        withdrawExchangeID = 0
                        WithdrawToBank = False
                        destAddress = Nothing

                        ExchangeApiKeyLocal = P.withdrawApiKey
                        exchangeSecret = P.withdrawSecretKey
                        ExchangeProxyLocal = P.withdrawProxy
                    End If

                    If P.Type = eDestinationProfileType.BitPay AndAlso fromCoin.CoinCode.ToLower = toCoin.CoinCode.ToLower Then
                        exchangeID = 0 'none
                    End If

                    'only send intermidiate wallets if binance is used
                    If interWallets Is Nothing AndAlso exchangeID > 0 AndAlso P.Type = eDestinationProfileType.BitPay AndAlso (toCoin.CoinCode.ToLower = "eth" OrElse toCoin.CoinCode.ToLower = "usdc") Then
                        interWallets = New List(Of GlobalStaffingCrypto.WalletAccount)
                        Await PrepareIntermediateForExchangeAsync(interWallets, 1, toCoin.CoinCode, Nothing).ConfigureAwait(False)
                    End If

                    If T.toAddress.StartsWith("DebitCard:") Then
                        TaskDestination = 7 'debit cards
                    End If
                    If isEthReplenishmentAvailable Then
                        Dim ethamount As Decimal = If(fromCoin.CoinCode.ToLower = "eth", amount, 0)
                        Await ReplenishGasIfNeeded(EthReplenishment, IncomingAddress, FiatCode, New Numerics.BigInteger(ethamount * CDec(Math.Pow(10, ethcoin.Decimals))), fromCoin.CoinCode).ConfigureAwait(False)
                    End If
                    Dim result = Await Crypto.Exchange(T.fromAddress, PrivateKey, T.toAddress, fromCoin, toCoin, Now.AddDays(7), T.transactionSpeed, amount, outputAmount, P.withdrawApiKey, P.withdrawSecretKey, WithdrawToBank, withdrawBankID, P.useIntermediate, rAddress, rPrivateKey, P.withdrawProxy, withdrawExchangeID, ExchangeApiKeyLocal, exchangeSecret, ExchangeProxyLocal, T.replenishAmountFiat, P.BankSettings, IntermediateSegmentID, interWallets, P.exchangeDelay, P.exchangeSplit, RefundWallet, exchangeID, "T" + T.id.ToString(), TaskDestination).ConfigureAwait(False)
                    pList.Add(New SqlParameter("@exchangeTicketID", result.TaskID))
                End If

                pList.Add(New SqlParameter("@id", T.id))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                pList.Add(New SqlParameter("@confirmDate", Now))
                pList.Add(New SqlParameter("@fromAmount", amount))
                Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
            End If
        End If

    End Function

    Private Async Function PrepareIntermediateForExchangeAsync(interWallets As List(Of GlobalStaffingCrypto.WalletAccount), exchangeSplit As Integer, toCoinCode As String, existingProfile As IntermediateProfile) As Task
        For i As Integer = 0 To exchangeSplit - 1
            Dim ip = Await SelectIntermediate().ConfigureAwait(False)
            While existingProfile IsNot Nothing AndAlso ip.entryWallet = existingProfile.entryWallet
                ip = Await SelectIntermediate().ConfigureAwait(False)
            End While
            If String.IsNullOrEmpty(ip.entryWallet) Then
                Await CreateWallet(ip, toCoinCode).ConfigureAwait(False)
            End If

            Await ReplenishGasIfNeeded(IntermediateReplenishment, ip.entryWallet, FiatCode, 0, toCoinCode).ConfigureAwait(False)
            interWallets.Add(New WalletAccount() With {.privateKey = ip.privateKey, .Tag = ip.ID.ToString})
        Next
    End Function

    Private Async Function CreateWallet(ip As IntermediateProfile, coinCode As String) As Task
        ip.CreateWallet(coinCode)
        If String.IsNullOrEmpty(ip.entryWallet) Then
            Throw New Exception("Cannot to create a wallet on intermediate profile")
        End If

        Dim pLst As New List(Of SqlParameter)
        pLst.Add(New SqlParameter("@id", ip.ID))
        pLst.Add(New SqlParameter("@entryWallet", ip.entryWallet))
        pLst.Add(New SqlParameter("@privateKeyID", ip.privateKeyID))
        Dim dtIP = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateIntermediateProfile", pLst.ToArray).ConfigureAwait(False)
        If dtIP.Rows.Count = 0 Then
            Throw New Exception("Cannot update intermediate profile")
        End If
    End Function

    Private Async Function PrepareIntermediate(id As Integer, fromCoinCode As String, P As DestinationProfile, outputAmount As Decimal) As Task(Of IntermediateProfile)
        Dim ip As IntermediateProfile = Nothing
        Dim dtit = Await GetIntermediateTransaction(id).ConfigureAwait(False)
        If dtit.Rows.Count > 0 Then
            Dim dtip = Await GetIntermediateProfile(GlobalStaffing.Common.ConvertInteger(dtit.Rows(0)("intermediateProfileID"))).ConfigureAwait(False)
            If dtip.Rows.Count > 0 Then
                ip = New IntermediateProfile(dtip.Rows(0))
            End If
        End If
        If ip Is Nothing Then ip = Await SelectIntermediate().ConfigureAwait(False)
        Dim pLst As New List(Of SqlParameter)
        pLst.Add(New SqlParameter("@id", id))
        pLst.Add(New SqlParameter("@exchangeState", ExchangeTaskState.PreparingIntermediate))
        pLst.Add(New SqlParameter("@customerID", CustomerID))
        pLst.Add(New SqlParameter("@createBy", DBNull.Value))
        pLst.Add(New SqlParameter("@confirmStatus", 1))
        pLst.Add(New SqlParameter("@confirmDate", Now))
        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pLst.ToArray).ConfigureAwait(False)
        If String.IsNullOrEmpty(ip.entryWallet) Then
            Await CreateWallet(ip, fromCoinCode)
        End If
        Dim reserve As Decimal = 0
        If fromCoinCode.ToLower = "eth" Then
            reserve = outputAmount
        End If
        Await ReplenishGasIfNeeded(IntermediateReplenishment, ip.entryWallet, FiatCode, reserve * Math.Pow(10, ethcoin.Decimals), fromCoinCode).ConfigureAwait(False)
        If dtit.Rows.Count = 0 Then
            pLst.Clear()
            pLst.Add(New SqlParameter("@id", -1))
            pLst.Add(New SqlParameter("@customerID", CustomerID))
            pLst.Add(New SqlParameter("@destinationProfileID", P.ID))
            pLst.Add(New SqlParameter("@intermediateProfileID", ip.ID))
            pLst.Add(New SqlParameter("@parentTransactionID", id))
            pLst.Add(New SqlParameter("@dt", Now))
            pLst.Add(New SqlParameter("@amount", outputAmount))
            pLst.Add(New SqlParameter("@confirmStatus", 1)) 'pending transaction status
            dtit = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", pLst.ToArray).ConfigureAwait(False)
            If dtit.Rows.Count = 0 Then
                Throw New Exception(" Cannot save intermediate transaction")
            End If
        End If
        pLst.Clear()
        pLst.Add(New SqlParameter("@id", id))
        pLst.Add(New SqlParameter("@exchangeState", 7))
        pLst.Add(New SqlParameter("@customerID", CustomerID))
        pLst.Add(New SqlParameter("@createBy", DBNull.Value))
        pLst.Add(New SqlParameter("@confirmStatus", 1))
        pLst.Add(New SqlParameter("@confirmDate", Now))
        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pLst.ToArray).ConfigureAwait(False)
        Return ip
    End Function

    Private Async Function SelectIntermediate() As Task(Of IntermediateProfile)
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetRandomIntermediateProfile", New SqlParameter() {New SqlParameter("@customerID", CustomerID)})
        If DT.Rows.Count = 0 Then
            Throw New Exception("There is no intermediate profile available")
        End If
        Return New IntermediateProfile(DT.Rows(0))
    End Function

    Private Async Function ProcessStep4(T As Transaction) As Task
        'check wallet/wallet completion

        Dim resetCache As Boolean = False
        Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
        Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode = T.fromCoinCode)
        Dim newConfirmStatus As eTransactionStatus = Await Crypto.GetTransactionStatusAsync(T.txID, coin).ConfigureAwait(False)
        Dim pList As New List(Of SqlParameter)
        If T.fromCoinCode = T.toCoinCode Then
            If newConfirmStatus = eTransactionStatus.Complete AndAlso T.confirmStatus <> eTransactionStatus.Complete Then
                If T.type <> eTransactionType.ServiceFee AndAlso T.type <> eTransactionType.ServiceTax Then
                    Dim details = Await Crypto.GetTransactionDetailsAsync(T.txID, coin).ConfigureAwait(False)
                    Dim gasUsedFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("eth", FiatCode, details.gasUsedEth).ConfigureAwait(False)
                    Await InsertTransactionFeeAsync(T.id, 0, -gasUsedFiat, Customer.TotalFee(Customer.eFee.Wallet, gasUsedFiat, T.fromAmountFiat) * -1, 1, T.txID, 0).ConfigureAwait(False)
                    resetCache = True
                ElseIf T.type = eTransactionType.ServiceFee Then
                    resetCache = True
                End If
            End If
            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
            pList.Add(New SqlParameter("@confirmDate", Now))
            If newConfirmStatus = eTransactionStatus.Unknown Then
                pList.Add(New SqlParameter("@lastError", "Unknown status. Transaction aborted"))
            End If
            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
            If newConfirmStatus = eTransactionStatus.Cancelled AndAlso T.confirmStatus <> eTransactionStatus.Cancelled Then
                pList.Clear()
                Await FakeRefund(T)
            End If
        Else
            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Unknown))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@lastError", "Unreachable code location"))
            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
        End If

        If resetCache Then
            GlobalStaffing.SessionBasket.ResetAvailableFunds(T.fromAddress, T.fromCoinCode)
            If String.IsNullOrEmpty(T.toAddress) = False Then
                GlobalStaffing.SessionBasket.ResetAvailableFunds(T.toAddress, T.toCoinCode)
            End If
            If T.type = eTransactionType.ServiceFee Then
                GlobalStaffing.SessionBasket.AvailableFeeFunds(CustomerID) = Nothing
            End If
        End If

    End Function

    Private Async Function CheckProcessingStatusTransaction(T As Transaction) As Task
        Dim resetCache As Boolean = False
        Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode = T.fromCoinCode)
        Dim errText As String = ""
        Dim newConfirmStatus As eTransactionStatus
        If T.fromCoinCode = T.toCoinCode AndAlso T.ProfileType = 1 AndAlso T.txID <> "" Then  'same coin, wallet to wallet, and NOT wallet to exchange
            If coin IsNot Nothing Then
                Dim pList As New List(Of SqlParameter)
                newConfirmStatus = Await Crypto.GetTransactionStatusAsync(T.txID, coin).ConfigureAwait(False)
                Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
                If newConfirmStatus = eTransactionStatus.Complete AndAlso T.confirmStatus <> eTransactionStatus.Complete AndAlso T.type > eTransactionType.ExchangeFee AndAlso T.type <> eTransactionType.Transfer Then
                    Dim outputAmount As Decimal = T.toAmount
                    If T.inv IsNot Nothing Then
                        outputAmount = T.inv.TotalNoFees()
                        If T.inv.TotalFees > 0 AndAlso T.NetworkTransactionID = 0 Then
                            Await SendNetworkFee(T.fromAddress, PrivateKey, ServiceAddress, coin, T.inv.TotalFees, T.id, Nothing, T.fromAmount, 1, T.replenishAmountFiat, T.toAddress).ConfigureAwait(False)
                        End If
                    End If
                End If
                If P?.useIntermediate AndAlso coin.CoinCode.ToLower <> "btc" AndAlso newConfirmStatus <> eTransactionStatus.Cancelled Then
                    Dim dtit = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateTransaction", New SqlParameter() {New SqlParameter("@customerID", CustomerID), New SqlParameter("@parentTransactionID", T.id)}).ConfigureAwait(False)
                    Dim it As IntermediateTransaction = Nothing
                    Dim dtip As DataTable = Nothing
                    Dim ip As IntermediateProfile = Nothing
                    Dim pLst As New List(Of SqlParameter)
                    If dtit.Rows.Count > 0 Then
                        it = New IntermediateTransaction(dtit.Rows(0))
                        dtip = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateProfile", New SqlParameter() {New SqlParameter("@id", it.intermediateProfileID)}).ConfigureAwait(False)
                        If dtip.Rows.Count > 0 Then
                            ip = New IntermediateProfile(dtip.Rows(0))
                        Else
                            it.confirmStatus = eTransactionStatus.Cancelled
                        End If
                    End If
                    If it Is Nothing OrElse ip Is Nothing Then
                        'Await Refund(T, it).ConfigureAwait(False) 'Can't refund. no private key if ip is nothing
                        newConfirmStatus = eTransactionStatus.Cancelled
                        errText = "Unexpected error: Intermediate Profile/Transaction not found"
                    End If
                End If
                If newConfirmStatus <> T.confirmStatus Then
                    If T.type = eTransactionType.Transfer AndAlso T.confirmStatus <> eTransactionStatus.Complete AndAlso newConfirmStatus = eTransactionStatus.Complete Then
                        Dim toWallet = Wallets.FirstOrDefault(Function(x) x.address.ToLower = T.toAddress.ToLower AndAlso x.typeID = GlobalStaffing.eAccountType.InterestWalet)
                        If toWallet IsNot Nothing Then
                            Await InsertInvestTransaction(T, toWallet, eInvestTransactionType.Deposit).ConfigureAwait(False) ' deposit
                        End If
                    End If

                    pList.Clear()
                    pList.Add(New SqlParameter("@id", T.id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                    pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                    Dim transactionID As Integer = DT.Rows(0)("id")
                    If T.type <> eTransactionType.Transfer Then
                        If newConfirmStatus = eTransactionStatus.Complete Then
                            If T.type = eTransactionType.ServiceFee OrElse T.type = eTransactionType.ServiceTax Then

                                Dim newInvoice As New Invoice() With {
                                    .ID = -1,
                                    .Items = New List(Of InvoiceItem),
                                    .Discount = 0,
                                    .ExchangeFee = 0,
                                    .NetworkFee = 0,
                                    .Tax = 0,
                                    .Shipping = 0,
                                    .Memo = ""}
                                newInvoice.Items.Add(New GlobalStaffing.InvoiceItem() With {
                                    .ID = -1,
                                    .Item = If(T.type = eTransactionType.ServiceFee, "Transfer fee", "Service fee"),
                                    .Description = "",
                                    .Price = T.fromAmountFiat,
                                    .Qty = 1})
                                Await newInvoice.SaveAsync(CN, CustomerID, 1, transactionID).ConfigureAwait(False)
                                If P IsNot Nothing AndAlso P.publicAddressID <> 0 Then
                                    newInvoice.ID = -1
                                    newInvoice.Items(0).ID = -1
                                    newInvoice.AddressID = P.publicAddressID
                                    Await newInvoice.SaveAsync(CN, CustomerID, 2, transactionID).ConfigureAwait(False)
                                End If
                            End If
                            If T.agreementID <> 0 Then
                                pList.Clear()
                                pList.Add(New SqlParameter("@id", T.agreementID))
                                pList.Add(New SqlParameter("@entryWalletTxID", T.txID))
                                pList.Add(New SqlParameter("@status", 4))
                                Dim DTa = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", pList.ToArray).ConfigureAwait(False)
                            End If
                            resetCache = True
                        End If
                    End If
                    If newConfirmStatus = eTransactionStatus.Cancelled Then
                        If P?.useIntermediate Then
                            Dim dtit = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateTransaction", New SqlParameter() {New SqlParameter("@customerID", CustomerID), New SqlParameter("@parentTransactionID", T.id)}).ConfigureAwait(False)
                            Dim it As IntermediateTransaction = Nothing
                            Dim dtip As DataTable = Nothing
                            Dim ip As IntermediateProfile = Nothing
                            Dim pLst As New List(Of SqlParameter)
                            If dtit.Rows.Count > 0 Then
                                it = New IntermediateTransaction(dtit.Rows(0))
                                dtip = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateProfile", New SqlParameter() {New SqlParameter("@id", it.intermediateProfileID)}).ConfigureAwait(False)
                                If dtip.Rows.Count > 0 Then
                                    ip = New IntermediateProfile(dtip.Rows(0))
                                Else
                                    it.confirmStatus = eTransactionStatus.Cancelled
                                End If
                            End If
                            If ip IsNot Nothing Then
                                Await Refund(T, coin, ip).ConfigureAwait(False)
                            End If
                        Else
                            'write refunded transaction with confirmstatus=2 
                            Await FakeRefund(T).ConfigureAwait(False)
                            'pList.Clear()
                            'pList.Add(New SqlParameter("@id", -1))
                            'pList.Add(New SqlParameter("@customerID", CustomerID))
                            'pList.Add(New SqlParameter("@createBy", DBNull.Value))
                            'pList.Add(New SqlParameter("@confirmStatus", 2))
                            'pList.Add(New SqlParameter("@confirmDate", Now))
                            'pList.Add(New SqlParameter("@fromWallet", T.toAddress))
                            'pList.Add(New SqlParameter("@toWallet", T.fromAddress))
                            'pList.Add(New SqlParameter("@fromCoinCode", T.fromCoinCode))
                            'pList.Add(New SqlParameter("@toCoinCode", T.fromCoinCode))
                            'pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
                            'pList.Add(New SqlParameter("@toAmount", T.fromAmount))
                            'pList.Add(New SqlParameter("@txID", "N/A"))
                            'pList.Add(New SqlParameter("@type", 8))
                            'pList.Add(New SqlParameter("@parentTransactionID", T.id))
                            'pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
                            'pList.Add(New SqlParameter("@toAmountFiat", T.fromAmountFiat))

                            'Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                            resetCache = True
                        End If
                    End If
                End If
            End If
        ElseIf (T.exchangeTicketID > 0 OrElse T.exchangeTicketID = -2) AndAlso T.confirmDate.AddMinutes(1) < Now Then
            Dim result As ExchangeTaskResult
            If T.exchangeTicketID = -2 Then 'must be cancelled due to validation error during submit
                result = New ExchangeTaskResult With {.Status = ExchangeTaskStatus.StatusCancelled, .State = ExchangeTaskState.Cancelled}
            Else
                result = Await Crypto.GetExchangeStatusAsync(T.exchangeTicketID).ConfigureAwait(False)
            End If
            newConfirmStatus = eTransactionStatus.Processing
            Dim pList As New List(Of SqlParameter)
            Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
            If result.Status = ExchangeTaskStatus.StatusInProgress Then
                If result.ResumeWaitFor = 1 AndAlso T.exchangePauseReason <> 1 AndAlso String.IsNullOrEmpty(T.WithdrawInvoiceID) Then
                    pList.Add(New SqlParameter("@exchangePauseReason", result.ResumeWaitFor))
                ElseIf result.ResumeWaitFor = 1 AndAlso T.exchangePauseReason = 1 AndAlso Not String.IsNullOrEmpty(T.WithdrawInvoiceID) Then
                    Await GlobalStaffingCrypto.Crypto.ResumeExchange(T.exchangeTicketID, T.WithdrawInvoiceID).ConfigureAwait(False)
                ElseIf result.ResumeWaitFor = 0 AndAlso T.exchangePauseReason = 1 AndAlso Not String.IsNullOrEmpty(T.WithdrawInvoiceID) Then
                    pList.Add(New SqlParameter("@exchangePauseReason", 0))
                End If
            End If
            If P.useIntermediate AndAlso T.toCoinCode.ToLower <> "btc" Then
                Dim dtit = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateTransaction", New SqlParameter() {New SqlParameter("@customerID", CustomerID), New SqlParameter("@parentTransactionID", T.id)}).ConfigureAwait(False)
                Dim it As IntermediateTransaction = Nothing
                Dim dtip As DataTable = Nothing
                Dim ip As IntermediateProfile = Nothing

                If dtit.Rows.Count > 0 Then
                    it = New IntermediateTransaction(dtit.Rows(0))
                    dtip = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateProfile", New SqlParameter() {New SqlParameter("@id", it.intermediateProfileID)}).ConfigureAwait(False)
                    If dtip.Rows.Count > 0 Then
                        ip = New IntermediateProfile(dtip.Rows(0))
                    End If
                End If
                If ip Is Nothing OrElse result.Status = ExchangeTaskStatus.StatusCancelled Then
                    ' this state by Anton means exchange service did not get any coins from source and real refund required if we are using intermediate wallet
                    newConfirmStatus = eTransactionStatus.Cancelled
                    If ip IsNot Nothing Then
                        'check if anton didn't really take coins
                        If String.IsNullOrEmpty(result.txID) AndAlso result.Transactions IsNot Nothing AndAlso result.Transactions.FirstOrDefault(Function(x) x.FromAddress.ToLower = ip.entryWallet.ToLower AndAlso String.IsNullOrEmpty(x.TxId) = False) Is Nothing Then
                            Await Refund(T, coin, ip)
                        End If
                    End If
                Else
                    If result.Status = ExchangeTaskStatus.StatusCompleted AndAlso Not String.IsNullOrEmpty(result.txID) Then
                        newConfirmStatus = eTransactionStatus.Complete
                        Dim pLst As New List(Of SqlParameter)
                        pLst.Add(New SqlParameter("@customerID", CustomerID))
                        pLst.Add(New SqlParameter("@id", it.ID))
                        pLst.Add(New SqlParameter("@confirmStatus", 2))
                        pLst.Add(New SqlParameter("@txID", T.txID))  'exchange txIDs
                        Dim dtsave = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", pLst.ToArray).ConfigureAwait(False)
                        If dtsave.Rows.Count = 0 Then
                            Throw New Exception(" Cannot save intermediate transaction")
                        End If
                        pList.Add(New SqlParameter("@txID", result.txID))  'exchange txIDs

                        pList.Add(New SqlParameter("@toAmount", result.ExchangeAmount))
                        pList.Add(New SqlParameter("@withdrawAmount", result.SentAmount))
                        pList.Add(New SqlParameter("@withdrawCurrency", result.WithdrawCurrency))
                        T.toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.toCoinCode, FiatCode, result.ExchangeAmount).ConfigureAwait(False)
                        pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))
                        resetCache = True
                    End If
                End If
            Else
                If result.Status = ExchangeTaskStatus.StatusCancelled Then
                    ' this state by Anton means exchange service did not get any coins from source and real refund required if we are using intermediate wallet
                    newConfirmStatus = eTransactionStatus.Cancelled
                    ' check if Anton really didn't get coins
                    If String.IsNullOrEmpty(result.txID) Then

                        ' write refund transaction with confirmStatus=2
                        Await FakeRefund(T).ConfigureAwait(False)
                        'pList.Add(New SqlParameter("@id", -1))
                        'pList.Add(New SqlParameter("@customerID", CustomerID))
                        'pList.Add(New SqlParameter("@createBy", DBNull.Value))
                        'pList.Add(New SqlParameter("@confirmStatus", 2))
                        'pList.Add(New SqlParameter("@confirmDate", Now))
                        'pList.Add(New SqlParameter("@fromWallet", T.toAddress))
                        'pList.Add(New SqlParameter("@toWallet", T.fromAddress))
                        'pList.Add(New SqlParameter("@fromCoinCode", T.fromCoinCode))
                        'pList.Add(New SqlParameter("@toCoinCode", T.fromCoinCode))
                        'pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
                        'pList.Add(New SqlParameter("@toAmount", T.fromAmount))
                        'pList.Add(New SqlParameter("@txID", "N/A"))
                        'pList.Add(New SqlParameter("@type", 8))
                        'pList.Add(New SqlParameter("@parentTransactionID", T.id))

                        'If T.ProfileType = eDestinationProfileType.Withdraw Then
                        '    pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmount))
                        '    pList.Add(New SqlParameter("@toAmountFiat", T.fromAmount))
                        '    If T.NetworkTransactionID > 0 Then
                        '        Await Refund(T, T.inv.NetworkFee).ConfigureAwait(False)
                        '    End If
                        'Else
                        '    pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
                        '    pList.Add(New SqlParameter("@toAmountFiat", T.fromAmountFiat))
                        'End If

                        'Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                        pList.Clear()
                        resetCache = True
                    End If
                ElseIf result.Status = ExchangeTaskStatus.StatusCompleted AndAlso Not String.IsNullOrEmpty(result.txID) Then
                    newConfirmStatus = eTransactionStatus.Complete
                    pList.Add(New SqlParameter("@toAmount", result.ExchangeAmount))
                    T.toAmount = result.ExchangeAmount
                    pList.Add(New SqlParameter("@withdrawAmount", result.SentAmount))
                    pList.Add(New SqlParameter("@withdrawCurrency", result.WithdrawCurrency))
                    T.toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.toCoinCode, FiatCode, result.ExchangeAmount).ConfigureAwait(False)
                    pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))
                    pList.Add(New SqlParameter("@txID", result.txID))
                    resetCache = True
                End If
                If T.type <> eTransactionType.Transfer AndAlso (result.Withdrawals?.Count > 0 OrElse result.Transactions?.Count > 0) Then
                    Dim dtit = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateTransaction", New SqlParameter() {New SqlParameter("@customerID", CustomerID), New SqlParameter("@parentTransactionID", T.id), New SqlParameter("@getAll", 1)}).ConfigureAwait(False)
                    Dim trList = dtit.Select.Select(Function(x) x("txID").ToString())
                    'If result.Withdrawals IsNot Nothing Then
                    '    For Each W In result.Withdrawals
                    '        If trList.FirstOrDefault(Function(x) x = W.TxId) Is Nothing Then
                    '            Dim pl As New List(Of SqlParameter)
                    '            pl.Add(New SqlParameter("@id", -1))
                    '            pl.Add(New SqlParameter("@transactionType", IntermediateTransaction.eIntermediateTransactionType.Withdrawal))
                    '            pl.Add(New SqlParameter("@customerID", CustomerID))
                    '            pl.Add(New SqlParameter("@destinationProfileID", T.profileID))
                    '            pl.Add(New SqlParameter("@intermediateProfileID", Val(W.AddressTag)))
                    '            pl.Add(New SqlParameter("@parentTransactionID", T.id))
                    '            pl.Add(New SqlParameter("@intermediateWallet", tr.FromAddress))
                    '            pl.Add(New SqlParameter("@dt", W.Date))
                    '            pl.Add(New SqlParameter("@amount", W.Amount))
                    '            pl.Add(New SqlParameter("@confirmStatus", 2))
                    '            pl.Add(New SqlParameter("@txID", W.TxId))
                    '            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", pl.ToArray).ConfigureAwait(False)
                    '        End If
                    '    Next
                    'End If
                    If result.Transactions IsNot Nothing Then
                        For Each tr In result.Transactions
                            If tr.FromAddress = IncomingAddress Then
                                Continue For
                            End If
                            If Val(tr.FromAddressTag) = 0 Then
                                Continue For
                            End If

                            If trList.FirstOrDefault(Function(x) x = tr.TxId) Is Nothing Then
                                Dim pl As New List(Of SqlParameter)
                                pl.Add(New SqlParameter("@id", -1))
                                pl.Add(New SqlParameter("@transactionType", IntermediateTransaction.eIntermediateTransactionType.Destination))
                                pl.Add(New SqlParameter("@customerID", CustomerID))
                                pl.Add(New SqlParameter("@destinationProfileID", T.profileID))
                                pl.Add(New SqlParameter("@intermediateProfileID", Val(tr.FromAddressTag)))
                                pl.Add(New SqlParameter("@parentTransactionID", T.id))
                                pl.Add(New SqlParameter("@intermediateWallet", tr.FromAddress))
                                pl.Add(New SqlParameter("@dt", tr.Date))
                                pl.Add(New SqlParameter("@amount", tr.Amount))
                                pl.Add(New SqlParameter("@confirmStatus", 2))
                                pl.Add(New SqlParameter("@txID", tr.TxId))
                                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", pl.ToArray).ConfigureAwait(False)
                            End If
                        Next
                    End If
                End If
            End If

            If T.type <> eTransactionType.Transfer AndAlso (newConfirmStatus = eTransactionStatus.Processing OrElse newConfirmStatus = eTransactionStatus.Complete) AndAlso result.State <> ExchangeTaskState.Cancelled AndAlso T.ProfileType = 5 Then
                If T.inv IsNot Nothing Then
                    If T.inv.NetworkFee > 0 AndAlso T.NetworkTransactionID = 0 Then
                        Await SendNetworkFee(T.fromAddress, PrivateKey, ServiceAddress, coin, T.inv.NetworkFee, T.id, Nothing, T.fromAmount, 1, T.replenishAmountFiat, T.toAddress).ConfigureAwait(False)
                    End If
                End If
            End If

            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@exchangeState", result.State))
            If Not String.IsNullOrEmpty(result.PurchasedGiftCard) Then
                pList.Add(New SqlParameter("@exchangeData", result.PurchasedGiftCard))
            ElseIf Not String.IsNullOrEmpty(result.WithdrawData) Then
                pList.Add(New SqlParameter("@exchangeData", result.WithdrawData))
            End If
            If Not String.IsNullOrEmpty(result.outTxID) Then
                pList.Add(New SqlParameter("@outTxID", result.outTxID))
            End If
            If Not String.IsNullOrEmpty(errText) Then
                pList.Add(New SqlParameter("@lastError", errText))
            End If


            If T.type = eTransactionType.Transfer AndAlso T.confirmStatus <> eTransactionStatus.Complete AndAlso newConfirmStatus = eTransactionStatus.Complete Then
                Dim toWallet = Wallets.FirstOrDefault(Function(x) x.address.ToLower = T.toAddress.ToLower AndAlso x.typeID = GlobalStaffing.eAccountType.InterestWalet)
                If toWallet IsNot Nothing Then
                    Await InsertInvestTransaction(T, toWallet, eInvestTransactionType.Deposit).ConfigureAwait(False) ' deposit
                End If
            End If

            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)

            If resetCache Then
                GlobalStaffing.SessionBasket.ResetAvailableFunds(T.fromAddress, T.fromCoinCode)
                If String.IsNullOrEmpty(T.toAddress) = False Then
                    GlobalStaffing.SessionBasket.ResetAvailableFunds(T.toAddress, T.toCoinCode)
                End If
            End If
        End If
    End Function

    Private Async Function GetIntermediateTransaction(transactionID As Integer) As Task(Of DataTable)
        Return Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateTransaction", New SqlParameter() {New SqlParameter("@customerID", CustomerID), New SqlParameter("@parentTransactionID", transactionID)}).ConfigureAwait(False)
    End Function

    Private Async Function GetIntermediateProfile(profileID As Integer) As Task(Of DataTable)
        Return Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateProfile", New SqlParameter() {New SqlParameter("@id", profileID)}).ConfigureAwait(False)
    End Function

    Private Async Function ProcessStep5(T As Transaction) As Task
        'intermidiate ready.  start collecting reserves

        Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = T.fromCoinCode.ToLower)
        Dim pList As New List(Of SqlParameter)
        Dim newConfirmStatus As eTransactionStatus = Await Crypto.GetTransactionStatusAsync(T.txID, coin).ConfigureAwait(False)
        Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
        If newConfirmStatus = eTransactionStatus.Processing Then
            newConfirmStatus = eTransactionStatus.ProcessingInt
        ElseIf newConfirmStatus = eTransactionStatus.Cancelled Then
            Await FakeRefund(T).ConfigureAwait(False)
        ElseIf newConfirmStatus = eTransactionStatus.Complete Then
            Dim details = Await Crypto.GetTransactionDetailsAsync(T.txID, coin).ConfigureAwait(False)
            Dim gasUsedFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("eth", FiatCode, details.gasUsedEth).ConfigureAwait(False)
            Dim typeID As Integer = 1 'TODO check with Nick if we need to change type for this transaction fee
            Await InsertTransactionFeeAsync(T.id, 0, -gasUsedFiat, Customer.TotalFee(Customer.eFee.Wallet, gasUsedFiat, T.fromAmountFiat) * -1, 1, T.txID, 0).ConfigureAwait(False)
            Dim info = Await FindIntermediateProfile(T).ConfigureAwait(False)
            If info?.it IsNot Nothing AndAlso info?.ip IsNot Nothing Then

                Dim withdrawToBank As Boolean = False
                If P.withdrawExchangeID > 0 Then
                    withdrawToBank = True
                End If
                'If P.Type = eDestinationProfileType.Withdraw Then
                '    withdrawToBank = False
                'End If

                Dim isSkipReserve As Boolean = (P.Type = eDestinationProfileType.BitPay OrElse T.toAddress.StartsWith("card:") OrElse T.toAddress.StartsWith("DebitCard:")) AndAlso String.Compare(T.fromCoinCode, T.toCoinCode, True) = 0 AndAlso Not P.useIntermediate

                If Not isSkipReserve AndAlso (P.useIntermediate OrElse T.type = eTransactionType.Transfer OrElse withdrawToBank OrElse T.toCoinCode.ToLower = "btc") Then
                    'input reserve
                    Dim balance = CDec(Await Crypto.GetBalanceAsync(info.ip.entryWallet, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                    Dim balanceFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, balance).ConfigureAwait(False)
                    Dim fromW = Me.Wallets.FirstOrDefault(Function(x) x.address = T.fromAddress)
                    Dim toW = Me.Wallets.FirstOrDefault(Function(x) x.address = T.toAddress)
                    Dim fromAccount As New Account With {.Type = fromW.typeID}
                    Dim toAccount As Account = Nothing
                    If toW IsNot Nothing Then
                        toAccount = New Account With {.AppID = toW.appID, .Type = toW.typeID}
                    End If
                    Dim outputAmount As Decimal
                    Dim currency As CryptoCoin
                    Dim toCoin As CryptoCoin = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = T.toCoinCode.ToLower)
                    Dim amountFiat As Decimal
                    If T.fromAmountFixed Then
                        amountFiat = Await CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.fromAmount)
                        outputAmount = T.fromAmount
                        currency = coin
                    ElseIf T.toAmountFixed Then
                        amountFiat = Await CoinRates.GetAmountFromCoinAsync(T.toCoinCode, FiatCode, T.toAmount)
                        outputAmount = T.toAmount
                        currency = toCoin
                    Else
                        amountFiat = T.fromAmountFiat
                        outputAmount = amountFiat
                        currency = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = "usdc")
                    End If
                    Dim estimatedFee = SessionBasket.GetTransferFee(Customer, fromAccount, toAccount, T.profileID, coin, outputAmount, currency, toCoin, amountFiat, False)
                    amountFiat = T.fromAmountFiat * (1 + AnonymousReserve) + estimatedFee
                    Dim reserveAmount = amountFiat - balanceFiat
                    If reserveAmount < 10 Then reserveAmount = 10
                    reserveAmount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(T.fromCoinCode, FiatCode, reserveAmount).ConfigureAwait(False)
                    If coin.isStableCoin Then
                        reserveAmount = Math.Ceiling(reserveAmount)
                    End If
                    Dim wallets = SelectReserveWallets(T.fromCoinCode, reserveAmount, T.id)
                    If wallets IsNot Nothing Then
                        For Each W In wallets
                            Dim amnt As Decimal
                            If W.Balance <= reserveAmount Then
                                amnt = W.Balance
                            Else
                                amnt = reserveAmount
                            End If
                            reserveAmount -= amnt
                            W.Balance -= amnt
                            Dim te = Await Crypto.SendAsync(W.address, W.PrivateKey, info.ip.entryWallet, coin, amnt * CDec(Math.Pow(10, coin.Decimals)), Nothing).ConfigureAwait(False)
                            W.LockedFor = 0 ' unlock wallet for another transactions
                            If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on process reserve transaction in SendAsync", te?.LastError)
                            Dim rt As New ReserveTransaction
                            rt.customerID = CustomerID
                            rt.parentTransactionID = T.id
                            rt.fromWallet = W.address
                            rt.toWallet = info.ip.entryWallet
                            rt.coinCode = T.fromCoinCode
                            rt.amount = amnt
                            rt.txID = te.TxID
                            rt.confirmStatus = eTransactionStatus.Processing
                            Await rt.SaveAsync(CN).ConfigureAwait(False)
                            If reserveAmount <= 0 Then Exit For
                        Next
                        newConfirmStatus = eTransactionStatus.Step6
                    Else
                        newConfirmStatus = eTransactionStatus.Cancelled
                        Await Refund(T, coin, info.ip).ConfigureAwait(False)
                        Await SendChangeToReserve(info.ip, coin).ConfigureAwait(False) 'TODO найти или создать новый резервный кошелек и послать туда весь остаток валюты
                    End If
                ElseIf Not isSkipReserve Then
                    'output reserve
                    Dim outputAmount As Decimal = T.toAmount
                    If T.inv IsNot Nothing Then outputAmount = T.inv.TotalNoFees()
                    Dim fromW = Me.Wallets.FirstOrDefault(Function(x) x.address = T.fromAddress)
                    Dim toW = Me.Wallets.FirstOrDefault(Function(x) x.address = T.toAddress)
                    Dim fromAccount As New Account With {.Type = fromW.typeID}
                    Dim toAccount As Account = Nothing
                    If toW IsNot Nothing Then
                        toAccount = New Account With {.AppID = toW.appID, .Type = toW.typeID}
                    End If
                    Dim currency As CryptoCoin
                    Dim toCoin As CryptoCoin = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = T.toCoinCode.ToLower)
                    Dim amountFiat As Decimal
                    If T.fromAmountFixed Then
                        amountFiat = Await CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.fromAmount)
                        currency = coin
                    ElseIf T.toAmountFixed Then
                        amountFiat = Await CoinRates.GetAmountFromCoinAsync(T.toCoinCode, FiatCode, T.toAmount)
                        currency = toCoin
                    Else
                        amountFiat = T.fromAmountFiat
                        currency = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = "usdc")
                    End If
                    Dim estimatedFee = SessionBasket.GetTransferFee(Customer, fromAccount, toAccount, T.profileID, coin, outputAmount, coin, toCoin, outputAmount, False)
                    amountFiat = outputAmount + estimatedFee * (1 + OutputReserve)
                    Dim reserveAmount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(T.toCoinCode, FiatCode, amountFiat).ConfigureAwait(False)
                    Dim wallets = SelectReserveWallets(T.toCoinCode, reserveAmount, T.id)
                    If wallets Is Nothing Then
                        amountFiat = outputAmount * OutputReserveMin
                        reserveAmount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(T.toCoinCode, FiatCode, amountFiat).ConfigureAwait(False)
                        If reserveAmount < 7 Then
                            reserveAmount = 7
                        End If
                        wallets = SelectReserveWallets(T.toCoinCode, reserveAmount, T.id)
                    End If
                    reserveAmount = If(T.toCoinCode.ToLower = "usdc", Math.Round(reserveAmount, 6), Math.Round(reserveAmount, 8))
                    If wallets Is Nothing Then
                        newConfirmStatus = eTransactionStatus.Cancelled
                        Await Refund(T, coin, info.ip).ConfigureAwait(False)
                        Await SendChangeToReserve(info.ip, coin).ConfigureAwait(False) 'TODO найти или создать новый резервный кошелек и послать туда весь остаток валюты
                    Else
                        Dim ip As IntermediateProfile = Nothing
                        If T.reserveProfileID = 0 Then
                            ip = Await SelectIntermediate().ConfigureAwait(False)
                            pList.Add(New SqlParameter("@id", T.id))
                            pList.Add(New SqlParameter("@customerID", CustomerID))
                            pList.Add(New SqlParameter("@createBy", DBNull.Value))
                            pList.Add(New SqlParameter("@reserveProfileID", ip.ID))
                            pList.Add(New SqlParameter("@reserveAmount", reserveAmount))
                            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                            pList.Clear()
                        Else
                            Dim dtip = Await GetIntermediateProfile(T.reserveProfileID).ConfigureAwait(False)
                            If dtip.Rows.Count > 0 Then
                                ip = New IntermediateProfile(dtip.Rows(0))
                            End If
                        End If
                        If String.IsNullOrEmpty(ip.entryWallet) Then
                            Await CreateWallet(ip, T.toCoinCode)
                        End If
                        Await ReplenishGasIfNeeded(IntermediateReplenishment, ip.entryWallet, FiatCode, 0, T.toCoinCode).ConfigureAwait(False)

                        'Dim toCoin = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = T.toCoinCode.ToLower)
                        For Each W In wallets
                            Await ReplenishGasIfNeeded(IntermediateReplenishment, W.address, FiatCode, 0, toCoin.CoinCode).ConfigureAwait(False)

                            Dim amnt As Decimal
                            If W.Balance <= reserveAmount Then
                                amnt = W.Balance
                            Else
                                amnt = reserveAmount
                            End If
                            reserveAmount -= amnt
                            W.Balance -= amnt
                            Dim te = Await Crypto.SendAsync(W.address, W.PrivateKey, ip.entryWallet, toCoin, amnt * CDec(Math.Pow(10, toCoin.Decimals)), Nothing).ConfigureAwait(False)
                            W.LockedFor = 0 ' unlock wallet for another transactions
                            If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on process reserve transaction in SendAsync", te?.LastError)
                            Dim rt As New ReserveTransaction
                            rt.customerID = CustomerID
                            rt.parentTransactionID = T.id
                            rt.fromWallet = W.address
                            rt.toWallet = ip.entryWallet
                            rt.coinCode = T.toCoinCode
                            rt.amount = amnt
                            rt.txID = te.TxID
                            rt.confirmStatus = eTransactionStatus.Processing
                            Await rt.SaveAsync(CN).ConfigureAwait(False)
                            If reserveAmount <= 0 Then Exit For
                        Next
                        newConfirmStatus = eTransactionStatus.Step6
                    End If
                Else
                    newConfirmStatus = eTransactionStatus.Step6
                End If
            Else
                'Await Refund(T, it).ConfigureAwait(False) 'Can't refund. no private key if ip is nothing
                newConfirmStatus = eTransactionStatus.Cancelled
            End If
        End If
        pList.Add(New SqlParameter("@id", T.id))
        pList.Add(New SqlParameter("@customerID", CustomerID))
        pList.Add(New SqlParameter("@createBy", DBNull.Value))
        pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
        pList.Add(New SqlParameter("@confirmDate", Now))
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
        If newConfirmStatus = eTransactionStatus.Cancelled Then
            Await FakeRefund(T).ConfigureAwait(False)
        End If
    End Function

    Private Async Function ProcessIntermediateStep(T As Transaction) As Task
        Dim externalException As Exception = Nothing
        Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode = T.fromCoinCode)
        Dim pList As New List(Of SqlParameter)
        Dim newConfirmStatus As eTransactionStatus = Await Crypto.GetTransactionStatusAsync(T.txID, coin).ConfigureAwait(False)
        Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
        If newConfirmStatus = eTransactionStatus.Processing Then
            newConfirmStatus = eTransactionStatus.ProcessingInt
        ElseIf newConfirmStatus = eTransactionStatus.Cancelled Then
            ' transaction from IncomingAddress to intermediate wallet was cancelled. Need to add confirmed already refunded transaction to keep balance
            ' write refund transaction with confirmStatus=2
            Await FakeRefund(T).ConfigureAwait(False)
            'pList.Add(New SqlParameter("@id", -1))
            'pList.Add(New SqlParameter("@customerID", CustomerID))
            'pList.Add(New SqlParameter("@createBy", DBNull.Value))
            'pList.Add(New SqlParameter("@confirmStatus", 2))
            'pList.Add(New SqlParameter("@confirmDate", Now))
            'pList.Add(New SqlParameter("@fromWallet", T.toAddress))
            'pList.Add(New SqlParameter("@toWallet", T.fromAddress))
            'pList.Add(New SqlParameter("@fromCoinCode", T.fromCoinCode))
            'pList.Add(New SqlParameter("@toCoinCode", T.fromCoinCode))
            'pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
            'pList.Add(New SqlParameter("@toAmount", T.fromAmount))
            'pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
            'pList.Add(New SqlParameter("@toAmountFiat", T.fromAmountFiat))
            'pList.Add(New SqlParameter("@txID", "N/A"))
            'pList.Add(New SqlParameter("@type", 8))
            'pList.Add(New SqlParameter("@parentTransactionID", T.id))
            'Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
            pList.Clear()
        ElseIf newConfirmStatus = eTransactionStatus.Complete Then
            Dim dtit = Await GetIntermediateTransaction(T.id).ConfigureAwait(False)
            Dim it As IntermediateTransaction = Nothing
            Dim dtip As DataTable = Nothing
            Dim ip As IntermediateProfile = Nothing
            If dtit.Rows.Count > 0 Then
                it = New IntermediateTransaction(dtit.Rows(0))
                dtip = Await GetIntermediateProfile(it.intermediateProfileID).ConfigureAwait(False)
                If dtip.Rows.Count > 0 Then
                    ip = New IntermediateProfile(dtip.Rows(0))
                Else
                    it.confirmStatus = eTransactionStatus.Cancelled
                End If
            End If
            If it Is Nothing OrElse ip Is Nothing Then
                'Await Refund(T, it).ConfigureAwait(False) 'Can't refund. no private key if ip is nothing
                newConfirmStatus = eTransactionStatus.Cancelled
            Else
                If T.confirmStatus <> eTransactionStatus.Complete AndAlso T.type > eTransactionType.ExchangeFee Then
                    Dim outputAmount As Decimal = T.toAmount
                    If T.inv IsNot Nothing Then
                        outputAmount = T.inv.TotalNoFees()
                        If T.inv.TotalFees > 0 AndAlso T.NetworkTransactionID = 0 Then
                            If T.ProfileType = 5 Then
                                'take only network fee from wallet/withdrawal
                                If T.inv.NetworkFee > 0 Then
                                    Await SendNetworkFee(T.fromAddress, PrivateKey, ServiceAddress, coin, T.inv.NetworkFee, T.id, Nothing, T.fromAmount, 1, T.replenishAmountFiat, T.toAddress).ConfigureAwait(False)
                                End If
                            ElseIf T.ProfileType > 1 Then
                                'send all fees to Exchange
                                'Await SendNetworkFee(T.fromAddress, PrivateKey, ServiceAddress, coin, T.inv.NetworkFee, T.id, Nothing, T.fromAmount, 1, T.replenishAmountFiat, T.toAddress).ConfigureAwait(False)
                            Else 'wallet/wallet
                                Await SendNetworkFee(T.fromAddress, PrivateKey, ServiceAddress, coin, T.inv.TotalFees, T.id, Nothing, T.fromAmount, 1, T.replenishAmountFiat, T.toAddress).ConfigureAwait(False)
                            End If
                        End If
                    End If
                End If
                Dim toCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = T.toCoinCode)
                Dim pLst As New List(Of SqlParameter)
                If it.confirmStatus = eTransactionStatus.Pending Then
                    newConfirmStatus = eTransactionStatus.ProcessingInt
                    it.confirmStatus = eTransactionStatus.Processing
                    it.dt = Now.AddSeconds(5) 'Rnd.Next(120, 1800))
                    pList.Add(New SqlParameter("@exchangeState", ExchangeTaskState.PreparingIntermediate))
                    pLst.Add(New SqlParameter("@dt", it.dt))
                ElseIf it.confirmStatus = eTransactionStatus.Processing Then
                    If String.IsNullOrEmpty(it.txID) Then
                        newConfirmStatus = eTransactionStatus.ProcessingInt
                        If it.dt < Now Then
                            it.confirmStatus = eTransactionStatus.Complete
                            it.txID = T.txID
                            newConfirmStatus = eTransactionStatus.Processing
                            If T.fromCoinCode = T.toCoinCode AndAlso T.ProfileType = 1 Then
                                Dim te = Await GlobalStaffingCrypto.Crypto.SendAsync(ip.entryWallet, ip.privateKey, P.toAddress, toCoin, it.amount * Math.Pow(10, toCoin.Decimals), Nothing).ConfigureAwait(False)
                                If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on send to destination in SendAsync", te?.LastError)
                                it.txID = te.TxID
                                it.dt = Now
                            Else
                                Dim destAddress As String = T.toAddress
                                Dim rAddress As String, rPrivateKey As String
                                If P.useIntermediate Then
                                    rAddress = IntermediateReplenishment.FromAddress
                                    rPrivateKey = IntermediateReplenishment.PrivateKey
                                Else
                                    rAddress = EthReplenishment.FromAddress
                                    rPrivateKey = EthReplenishment.PrivateKey
                                End If

                                Dim amount As Decimal = T.fromAmount

                                If T.type > 4 Then
                                    If P.Type = eDestinationProfileType.Withdraw Then
                                        amount = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(T.fromCoinCode, FiatCode, T.fromAmountFiat - T.inv.NetworkFee).ConfigureAwait(False), 2)
                                    Else
                                        amount = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(T.fromCoinCode, FiatCode, T.fromAmountFiat).ConfigureAwait(False), 2)
                                    End If
                                Else
                                    T.fromAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.fromAmount).ConfigureAwait(False)
                                End If
                                Dim outputAmount As Decimal = T.inv.TotalNoFees

                                Dim interWallets As List(Of WalletAccount) = Nothing
                                If P.exchangeSplit > 1 Then
                                    interWallets = New List(Of WalletAccount)
                                    Await PrepareIntermediateForExchangeAsync(interWallets, P.exchangeSplit, T.toCoinCode, ip).ConfigureAwait(False)
                                End If

                                Dim withdrawBankID As String = If(CType(P.withdrawExchangeID, ExchangeService.Exchange) = ExchangeService.Exchange.BitPay, T.WithdrawInvoiceID, P.withdrawBankID)
                                Dim exchangeID As Integer = 1 'Binance
                                Dim withdrawExchangeID As Integer = P.withdrawExchangeID
                                Dim WithdrawToBank As Boolean = True
                                Dim exchangeSecret = ExchangeSecretKey
                                Dim TaskDestination As Integer = 0
                                If P.Type = eDestinationProfileType.Withdraw Then
                                    outputAmount = amount
                                    exchangeID = withdrawExchangeID
                                    withdrawExchangeID = 0
                                    WithdrawToBank = False
                                    destAddress = Nothing

                                    ExchangeApiKey = P.withdrawApiKey
                                    exchangeSecret = P.withdrawSecretKey
                                    ExchangeProxy = P.withdrawProxy
                                ElseIf P.Type = eDestinationProfileType.BitPay AndAlso (toCoin.CoinCode.ToLower = "eth" OrElse toCoin.CoinCode.ToLower = "usdc") Then
                                    interWallets = New List(Of GlobalStaffingCrypto.WalletAccount)
                                    Await PrepareIntermediateForExchangeAsync(interWallets, 1, toCoin.CoinCode, Nothing).ConfigureAwait(False)
                                End If
                                Dim result As ExchangeTaskResult = Nothing
                                Try
                                    If T.toAddress.StartsWith("DebitCard:") Then
                                        TaskDestination = 7 'debit cards
                                    End If
                                    result = Await Crypto.Exchange(ip.entryWallet, ip.privateKey, destAddress, coin, toCoin, Now.AddDays(7), T.transactionSpeed, amount, outputAmount, P.withdrawApiKey, P.withdrawSecretKey, WithdrawToBank, withdrawBankID, P.useIntermediate, rAddress, rPrivateKey, P.withdrawProxy, withdrawExchangeID, ExchangeApiKey, exchangeSecret, ExchangeProxy, T.replenishAmountFiat, P.BankSettings, IntermediateSegmentID, interWallets, P.exchangeDelay, P.exchangeSplit, RefundWallet, exchangeID, "T" + T.id.ToString(), TaskDestination).ConfigureAwait(False)
                                    pList.Add(New SqlParameter("@exchangeTicketID", result.TaskID))
                                Catch ex As Exception
                                    If ex.ToString.Contains("TES: Validation errors") = False Then
                                        it.confirmStatus = eTransactionStatus.Processing
                                        newConfirmStatus = eTransactionStatus.ProcessingInt
                                        externalException = ex
                                    Else
                                        pList.Add(New SqlParameter("@exchangeTicketID", -2)) 'treat as cancel, because Exchange rejected to accept
                                        pList.Add(New SqlParameter("@lastError", ex.Message))
                                        externalException = Nothing
                                    End If
                                End Try
                                pList.Add(New SqlParameter("@fromAmount", amount))
                            End If
                            pLst.Add(New SqlParameter("@txID", it.txID))
                            pLst.Add(New SqlParameter("@dt", Now))

                        End If
                    End If
                End If

                pLst.Add(New SqlParameter("@customerID", CustomerID))
                pLst.Add(New SqlParameter("@id", it.ID))
                pLst.Add(New SqlParameter("@confirmStatus", it.confirmStatus)) 'in progress transaction status

                Dim dtsave = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", pLst.ToArray).ConfigureAwait(False)
                If dtsave.Rows.Count = 0 Then
                    Throw New Exception(" Cannot save intermediate transaction")
                End If
            End If
        End If
        pList.Add(New SqlParameter("@id", T.id))
        pList.Add(New SqlParameter("@customerID", CustomerID))
        pList.Add(New SqlParameter("@createBy", DBNull.Value))
        pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
        pList.Add(New SqlParameter("@confirmDate", Now))
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
        If externalException IsNot Nothing Then Throw New Exception("Error on Exchange", externalException)
    End Function

    Private Async Function SendNetworkFee(fromAddress As String, privateKey As String, serviceAddress As String, coin As CryptoCoin, networkFee As Decimal, transactionID As Integer, interTransactionID As Integer, amount As Decimal, type As Integer, ReplenishAmountFiat As Decimal, destAddress As String) As Task
        Dim txID As String = Nothing
        Dim status As Byte = 1
        If networkFee > 0 AndAlso serviceAddress <> fromAddress AndAlso GlobalStaffing.Common.isValidCoinAddress(coin.CoinCode, serviceAddress) Then
            Dim coinAmount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(coin.CoinCode, FiatCode, networkFee).ConfigureAwait(False)
            Dim te = Await Crypto.SendAsync(fromAddress, privateKey, serviceAddress, coin, coinAmount * CDec(Math.Pow(10, coin.Decimals)), "average").ConfigureAwait(False)
            If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on sending Network Fee in SendAsync", te?.LastError)
            txID = te.TxID
            status = 4
            If ReplenishAmountFiat > 0 Then
                Dim replenishment As New EthReplenishment With {
                    .AmountFiat = ReplenishAmountFiat,
                    .FromAddress = IntermediateReplenishment.FromAddress,
                    .LowLimit = -1,
                    .PrivateKey = IntermediateReplenishment.PrivateKey
                    }
                Await ReplenishGasIfNeeded(replenishment, destAddress, FiatCode, 0, coin.CoinCode).ConfigureAwait(False)
            End If
        End If
        If networkFee > 0 Then
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@transactionID", transactionID))
            If interTransactionID > 0 Then pList.Add(New SqlParameter("@interTransactionID", interTransactionID))
            pList.Add(New SqlParameter("@dt", Now))
            pList.Add(New SqlParameter("@networkFee", networkFee))
            pList.Add(New SqlParameter("@amount", amount))
            pList.Add(New SqlParameter("@confirmStatus", status))
            pList.Add(New SqlParameter("@type", type))
            If Not String.IsNullOrEmpty(txID) Then pList.Add(New SqlParameter("@txID", txID))
            pList.Add(New SqlParameter("@toWallet", serviceAddress))
            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveNetworkTransaction", pList.ToArray()).ConfigureAwait(False)
        End If
    End Function

    Public Async Function Refund(T As Transaction, Amount As Decimal) As Task
        If Not String.IsNullOrEmpty(RefundWallet) AndAlso GlobalStaffing.Common.isValidCoinAddress(T.fromCoinCode, RefundWallet) Then
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@fromWallet", ServiceAddress))
            pList.Add(New SqlParameter("@toWallet", RefundWallet))
            pList.Add(New SqlParameter("@fromCoinCode", T.fromCoinCode))
            pList.Add(New SqlParameter("@toCoinCode", T.fromCoinCode))
            pList.Add(New SqlParameter("@fromAmount", Amount))
            pList.Add(New SqlParameter("@toAmount", Amount))
            pList.Add(New SqlParameter("@fromAmountFiat", Amount))
            pList.Add(New SqlParameter("@toAmountFiat", Amount))
            'pList.Add(New SqlParameter("@txID", t.TxID))
            pList.Add(New SqlParameter("@type", 8))
            pList.Add(New SqlParameter("@confirmStatus", 0))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@parentTransactionID", T.id))
            pList.Add(New SqlParameter("@destinationProfileID", T.profileID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            Dim dt As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)

            Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode = T.fromCoinCode)
            Dim te = Await Crypto.SendAsync(ServiceAddress, ServiceKey, RefundWallet, coin, Amount * CDec(Math.Pow(10, coin.Decimals)), Nothing).ConfigureAwait(False)
            If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on Refund in SendAsync", te?.LastError)
            If Not String.IsNullOrEmpty(te.TxID) Then
                pList.Clear()
                pList.Add(New SqlParameter("@id", dt.Rows(0).Item("id")))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@txID", te.TxID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@confirmStatus", 0))
                pList.Add(New SqlParameter("@confirmDate", Now))

                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)
            End If
        End If
    End Function

    Public Async Function Refund(T As Transaction, coin As CryptoCoin, ip As IntermediateProfile) As Task
        If ip IsNot Nothing AndAlso Not String.IsNullOrEmpty(RefundWallet) AndAlso GlobalStaffing.Common.isValidCoinAddress(coin.CoinCode, RefundWallet) Then
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@fromWallet", ip.entryWallet))
            pList.Add(New SqlParameter("@toWallet", RefundWallet))
            pList.Add(New SqlParameter("@fromCoinCode", coin.CoinCode))
            pList.Add(New SqlParameter("@toCoinCode", coin.CoinCode))
            pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
            pList.Add(New SqlParameter("@toAmount", T.fromAmount))
            pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
            pList.Add(New SqlParameter("@toAmountFiat", T.fromAmountFiat))
            'pList.Add(New SqlParameter("@txID", t.TxID))
            pList.Add(New SqlParameter("@type", 8))
            pList.Add(New SqlParameter("@confirmStatus", 0))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@parentTransactionID", T.id))
            pList.Add(New SqlParameter("@destinationProfileID", T.profileID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            Dim dt As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)

            Dim te = Await Crypto.SendAsync(ip.entryWallet, ip.privateKey, RefundWallet, coin, T.fromAmount * CDec(Math.Pow(10, coin.Decimals)), Nothing).ConfigureAwait(False)
            If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on Refund in SendAsync", te?.LastError)
            If Not String.IsNullOrEmpty(te.TxID) Then
                pList.Clear()
                pList.Add(New SqlParameter("@id", dt.Rows(0).Item("id")))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@txID", te.TxID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@confirmStatus", 0))
                pList.Add(New SqlParameter("@confirmDate", Now))

                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)
            End If
        End If
    End Function

    Private Async Function InsertInvestTransaction(T As Transaction, Wallet As CustomerAccount, typeID As eInvestTransactionType) As Task
        Dim pList As New List(Of SqlParameter)

        pList.Add(New SqlParameter("@id", -1))
        pList.Add(New SqlParameter("@customerID", CustomerID))
        pList.Add(New SqlParameter("@appID", Wallet.appID))
        pList.Add(New SqlParameter("@accountID", Wallet.ID))
        pList.Add(New SqlParameter("@parentTransactionID", T.id))
        pList.Add(New SqlParameter("@confirmStatus", 1))
        pList.Add(New SqlParameter("@confirmDate", Now))

        pList.Add(New SqlParameter("@typeID", typeID)) ' 1 = deposit to interest account, 2 = withdraw from interest account
        pList.Add(New SqlParameter("@userID", DBNull.Value))
        If typeID = 1 Then
            pList.Add(New SqlParameter("@coinCode", T.toCoinCode))
            pList.Add(New SqlParameter("@amount", T.toAmount))
            pList.Add(New SqlParameter("@amountFiat", T.toAmountFiat))
            pList.Add(New SqlParameter("@fromWallet", Wallet.address))
        ElseIf typeID = 2 Then
            pList.Add(New SqlParameter("@amount", T.fromAmount))
            pList.Add(New SqlParameter("@amountFiat", T.fromAmountFiat))
            pList.Add(New SqlParameter("@coinCode", T.fromCoinCode))
            pList.Add(New SqlParameter("@toWallet", Wallet.address))
        End If
        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray()).ConfigureAwait(False)
    End Function

    Private Async Function InsertTransactionFeeAsync(transactionID As Integer, userID As Integer, realAmount As Decimal, filedAmount As Decimal, typeID As Integer, txID As String, taskID As Integer) As Task
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@transactionID", transactionID))
        pList.Add(New SqlParameter("@customerID", CustomerID))
        If userID > 0 Then pList.Add(New SqlParameter("@userID", userID))
        pList.Add(New SqlParameter("@amount", filedAmount))
        pList.Add(New SqlParameter("@spent", realAmount))
        pList.Add(New SqlParameter("@typeID", typeID))
        If Not String.IsNullOrEmpty(txID) Then pList.Add(New SqlParameter("@txID", txID))
        If taskID > 0 Then pList.Add(New SqlParameter("@taskID", taskID))
        Await GlobalStaffing.DB.ExecuteAsync(CN, "spInsertTransactionFee", pList.ToArray).ConfigureAwait(False)

        GlobalStaffing.SessionBasket.AvailableFeeFunds(CustomerID) = Nothing
    End Function

    Private Async Function FakeRefund(T As Transaction) As Task
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@id", -1))
        pList.Add(New SqlParameter("@customerID", CustomerID))
        pList.Add(New SqlParameter("@createBy", DBNull.Value))
        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
        pList.Add(New SqlParameter("@confirmDate", Now))
        pList.Add(New SqlParameter("@fromWallet", T.toAddress))
        pList.Add(New SqlParameter("@toWallet", T.fromAddress))
        pList.Add(New SqlParameter("@fromCoinCode", T.fromCoinCode))
        pList.Add(New SqlParameter("@toCoinCode", T.fromCoinCode))
        pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
        pList.Add(New SqlParameter("@toAmount", T.fromAmount))
        pList.Add(New SqlParameter("@txID", "N/A"))
        pList.Add(New SqlParameter("@type", eTransactionType.Refund))
        pList.Add(New SqlParameter("@parentTransactionID", T.id))
        If T.ProfileType = eDestinationProfileType.Withdraw Then
            pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmount))
            pList.Add(New SqlParameter("@toAmountFiat", T.fromAmount))
            If T.NetworkTransactionID > 0 Then
                'TODO find transaction fee and discard it
                'Await Refund(T, T.inv.NetworkFee).ConfigureAwait(False)
            End If
        Else
            pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
            pList.Add(New SqlParameter("@toAmountFiat", T.fromAmountFiat))
        End If

        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
    End Function

    Private Function SelectReserveWallets(fromCoinCode As String, reserveAmount As Decimal, transactionID As Integer) As IEnumerable(Of ReserveWallet)
        Dim pool = ReserveHandler.ReservePools.FirstOrDefault(Function(x) x.ID = reserveID)
        If pool Is Nothing Then Return Nothing
        SyncLock pool
            Dim w = pool.Wallets.FirstOrDefault(Function(x) x.coinCode.ToLower = fromCoinCode.ToLower AndAlso x.Balance = reserveAmount AndAlso (x.LockedFor = 0 OrElse x.LockedFor = transactionID))
            If w IsNot Nothing Then
                w.LockedFor = transactionID
                Return New ReserveWallet() {w}
            End If
            Dim list As New List(Of ReserveWallet)
            Dim amount As Decimal = 0
            For Each w In pool.Wallets.Where(Function(x) x.coinCode.ToLower = fromCoinCode.ToLower AndAlso (x.LockedFor = 0 OrElse x.LockedFor = transactionID) AndAlso x.Balance > 0).OrderBy(Function(x) x.Balance)
                w.LockedFor = transactionID
                list.Add(w)
                amount += w.Balance
                If amount >= reserveAmount Then Return list
            Next
        End SyncLock
        Return Nothing
    End Function

    'TODO find and replace code 
    Private Async Function FindIntermediateProfile(T As Transaction) As Task(Of IntermediateInfo)
        Dim ret As New IntermediateInfo
        Dim dtit = Await GetIntermediateTransaction(T.id).ConfigureAwait(False)
        ret.it = Nothing
        Dim dtip As DataTable = Nothing
        ret.ip = Nothing
        If dtit.Rows.Count > 0 Then
            ret.it = New IntermediateTransaction(dtit.Rows(0))
            dtip = Await GetIntermediateProfile(ret.it.intermediateProfileID).ConfigureAwait(False)
            If dtip.Rows.Count > 0 Then
                ret.ip = New IntermediateProfile(dtip.Rows(0))
            Else
                ret.it.confirmStatus = eTransactionStatus.Cancelled
            End If
        End If
        Return ret
    End Function

    Private Async Function ProcessStep6(T As Transaction) As Task
        'collect all reserves. need to send to exchange

        Dim newConfirmStatus As eTransactionStatus = eTransactionStatus.Step6
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@customerID", CustomerID))
        pList.Add(New SqlParameter("@parentTransactionID", T.id))
        Dim dt = Await DB.ExecuteDTAsync(CN, "spGetReserveTransaction", pList.ToArray).ConfigureAwait(False)
        pList.Clear()
        Dim txList = dt.Select.Select(Function(x) New ReserveTransaction(x)).ToList

        Dim needReserve = False

        For Each rt In txList.Where(Function(x) x.confirmStatus = eTransactionStatus.Processing)
            Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = rt.coinCode.ToLower)
            rt.confirmStatus = Await Crypto.GetTransactionStatusAsync(rt.txID, coin).ConfigureAwait(False)
            If rt.confirmStatus = eTransactionStatus.Cancelled Then needReserve = True
            Await rt.SaveAsync(CN).ConfigureAwait(False)
            If rt.confirmStatus = eTransactionStatus.Complete Then
                Dim details = Await Crypto.GetTransactionDetailsAsync(rt.txID, coin).ConfigureAwait(False)
                Dim gasUsedFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("eth", FiatCode, details.gasUsedEth).ConfigureAwait(False)
                Dim outputAmount = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(rt.coinCode, FiatCode, rt.amount).ConfigureAwait(False)
                Await InsertTransactionFeeAsync(T.id, 0, -gasUsedFiat, Customer.TotalFee(Customer.eFee.Wallet, gasUsedFiat, outputAmount) * -1, 1, rt.txID, 0).ConfigureAwait(False)
            End If
        Next
        If txList.Where(Function(x) x.confirmStatus = eTransactionStatus.Processing).Count = 0 Then
            Dim info = Await FindIntermediateProfile(T).ConfigureAwait(False)
            If needReserve Then
                If txList.Where(Function(x) x.confirmStatus = eTransactionStatus.Cancelled).Count > 4 Then
                    'too much cancelled reserve transactions. something is wrong. Need to cancel current transaction, refund coins and send change to reserve
                    newConfirmStatus = eTransactionStatus.Cancelled
                    If info.it IsNot Nothing AndAlso info.ip IsNot Nothing Then
                        Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = T.fromCoinCode.ToLower)
                        Await Refund(T, coin, info.ip).ConfigureAwait(False)
                        Await SendChangeToReserve(info.ip, coin).ConfigureAwait(False)
                    End If
                Else
                    'step back since some of reserve transactions were cancelled
                    newConfirmStatus = eTransactionStatus.ProcessingInt
                End If
            Else
                'TODO All is ready to send coins to Anton
                Dim fromAmount = T.fromAmount + txList.Where(Function(x) x.toWallet = info.ip.entryWallet AndAlso x.coinCode.ToLower = T.fromCoinCode.ToLower AndAlso x.confirmStatus = eTransactionStatus.Complete).Sum(Function(x) x.amount)
                Dim fromCoin = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = T.fromCoinCode.ToLower)
                Dim toCoin = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = T.toCoinCode.ToLower)
                Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)

                Dim fromWallet As New WalletAccount With {
                    .address = info.ip.entryWallet,
                    .coin = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = T.fromCoinCode.ToLower),
                    .amount = T.fromAmount,
                    .privateKey = info.ip.privateKey,
                    .Tag = "fromWallet"
                    }
                Dim outputAmount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(toCoin.CoinCode, FiatCode, If(T.type = eTransactionType.Transfer, T.fromAmountFiat, T.inv.TotalNoFees)).ConfigureAwait(False)
                outputAmount = If(toCoin.CoinCode.ToLower = "usdc", Math.Round(outputAmount, 6), Math.Round(outputAmount, 8))
                Dim exchangeID = eExchangeType.Binance

                Dim withdrawExchangeID As ExchangeService.Exchange = P.withdrawExchangeID

                Dim ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified
                If P.useIntermediate OrElse String.IsNullOrEmpty(ExchangeApiKey) Then
                    ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseCarousel
                End If

                Dim useSecondExchange As Boolean = False
                Dim withdrawToBank As Boolean = False
                If String.IsNullOrEmpty(P.withdrawApiKey) = False Then
                    withdrawToBank = True
                    useSecondExchange = True
                End If

                If P.Type = eDestinationProfileType.Withdraw Then
                    exchangeID = P.withdrawExchangeID
                    useSecondExchange = False
                End If
                If P.useIntermediate = False AndAlso P.Type = eDestinationProfileType.BitPay AndAlso fromCoin.CoinCode.ToLower = toCoin.CoinCode.ToLower Then
                    exchangeID = eExchangeType.None
                End If
                Dim interWallets As List(Of GlobalStaffingCrypto.WalletAccount) = Nothing
                If P.exchangeSplit > 1 Then
                    interWallets = New List(Of GlobalStaffingCrypto.WalletAccount)
                    Await PrepareIntermediateForExchangeAsync(interWallets, P.exchangeSplit, T.toCoinCode, Nothing).ConfigureAwait(False)
                End If
                'only send intermediate wallets if binance is used
                If interWallets Is Nothing AndAlso exchangeID > eExchangeType.None AndAlso P.Type = eDestinationProfileType.BitPay AndAlso (toCoin.isEthBlockchain) Then
                    interWallets = New List(Of GlobalStaffingCrypto.WalletAccount)
                    Await PrepareIntermediateForExchangeAsync(interWallets, 1, toCoin.CoinCode, Nothing).ConfigureAwait(False)
                End If
                Dim reservesAddress As String = FindReserveForChange(toCoin) 'TODO Create new or find existing reserve wallet for transfer change 
                Dim reserveWallets As List(Of WalletAccount) = Nothing
                Dim replenishmentReserveAmountFiat = T.fromAmountFiat * ReplenismentReserve ' 0.0015
                If replenishmentReserveAmountFiat < 10 Then replenishmentReserveAmountFiat = 10

                Dim rWallet As New WalletAccount With {
                    .address = IntermediateReplenishment.FromAddress,
                    .privateKey = IntermediateReplenishment.PrivateKey,
                    .coin = ethcoin,
                    .Tag = "replenisment",
                    .amount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync("eth", FiatCode, replenishmentReserveAmountFiat).ConfigureAwait(False)}

                Dim isSkipReserve As Boolean = (P.Type = eDestinationProfileType.BitPay OrElse T.toAddress.StartsWith("card:") OrElse T.toAddress.StartsWith("DebitCard:")) AndAlso String.Compare(T.fromCoinCode, T.toCoinCode, True) = 0 AndAlso Not P.useIntermediate

                If P.useIntermediate OrElse T.type = eTransactionType.Transfer OrElse withdrawToBank OrElse isSkipReserve Then
                Else
                    Dim ip As IntermediateProfile = Nothing
                    Dim dtip = Await GetIntermediateProfile(T.reserveProfileID).ConfigureAwait(False)
                    If dtip.Rows.Count > 0 Then
                        ip = New IntermediateProfile(dtip.Rows(0))
                    End If
                    reserveWallets = New List(Of WalletAccount)
                    Dim wa As New WalletAccount With {
                        .address = ip.entryWallet,
                        .amount = T.reserveAmount,
                        .coin = toCoin,
                        .privateKey = ip.privateKey,
                        .Tag = "reserve " & ip.ID.ToString
                        }
                    reserveWallets.Add(wa)
                End If
                Dim taskDestination As ExchangeService.TaskDestination = ExchangeService.TaskDestination.Auto
                If T.toAddress.StartsWith("DebitCard:") Then
                    taskDestination = ExchangeService.TaskDestination.DebitCard
                End If
                Dim withdrawDelay As TimeSpan = P.exchangeDelay
                Dim accountID As String = If(CType(P.withdrawExchangeID, ExchangeService.Exchange) = ExchangeService.Exchange.BitPay, T.WithdrawInvoiceID, If(Not String.IsNullOrEmpty(P.withdrawBankID), P.withdrawBankID, Nothing))
                If withdrawExchangeID = ExchangeService.Exchange.SendWyreExternal Then
                    accountID = Nothing
                End If

                Dim ExchangeInfo1 As ExchangeService.ExchangeAccountAuth = Nothing
                Dim ExchangeInfo2 As ExchangeService.ExchangeAccountAuth = Nothing
                Dim withdrawToBankExchangeInfo As ExchangeService.WithdrawToBankInfo = Nothing

                If withdrawExchangeID > ExchangeService.Exchange.None Then
                    withdrawToBank = True
                    If Not String.IsNullOrEmpty(P.withdrawApiKey) Then

                        ExchangeInfo2 = New ExchangeService.ExchangeAccountAuth With {
                            .Credentials = New ExchangeService.ExchangeApi With {
                                .ApiKey = P.withdrawApiKey,
                                .ApiSecret = P.withdrawSecretKey
                            },
                            .Exchange = withdrawExchangeID,
                            .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
                            .Proxy = If(String.IsNullOrEmpty(P.withdrawProxy), Nothing, New ExchangeService.ProxyAccount With {.RawData = P.withdrawProxy})
                        }
                    End If

                    withdrawToBankExchangeInfo = New ExchangeService.WithdrawToBankInfo With {
                        .BankAccountId = accountID,
                        .SendWyreBankPaymentMethod = P.BankSettings
                    }
                End If

                If Not String.IsNullOrEmpty(ExchangeApiKey) Then
                    ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                        .Credentials = New ExchangeService.ExchangeApi() With {
                            .ApiKey = If(P.useIntermediate, Nothing, ExchangeApiKey),
                            .ApiSecret = If(P.useIntermediate, Nothing, ExchangeSecretKey)
                        },
                        .Exchange = exchangeID,
                        .ExchangeAccountToUse = ExchangeAccountToUse,
                        .Proxy = If(Not String.IsNullOrEmpty(ExchangeProxy), New ExchangeService.ProxyAccount With {.RawData = ExchangeProxy}, Nothing)
                    }
                End If

                If P.Type = eDestinationProfileType.Withdraw Then
                    ExchangeInfo1 = ExchangeInfo2
                    ExchangeInfo2 = Nothing
                ElseIf P.Type = eDestinationProfileType.BitPay AndAlso fromCoin.CoinCode.ToLower = toCoin.CoinCode.ToLower Then
                    ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                        .Exchange = ExchangeService.Exchange.None
                    }
                End If

                If ExchangeInfo1 Is Nothing OrElse P.useIntermediate Then
                    ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                        .Exchange = ExchangeService.Exchange.Binance,
                        .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseCarousel
                    }
                End If


                Dim res = Await Crypto.ExchangeV2(fromWallet, T.toAddress, fromAmount, outputAmount, CustomerID, fromCoin, toCoin, toCoin, P.useIntermediate,
                        ExchangeInfo1, "T" + T.id.ToString(), P.exchangeSplit, interWallets, reservesAddress, reserveWallets, taskDestination,
                        T.transactionSpeed + 1, withdrawToBank, useSecondExchange, withdrawDelay, ExchangeInfo2, withdrawToBankExchangeInfo, rWallet).ConfigureAwait(False)
                pList.Add(New SqlParameter("@exchangeTicketID", res.TaskID))

                If T.toAmountFixed = False Then
                    Dim fiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.toCoinCode, FiatCode, outputAmount).ConfigureAwait(False)
                    pList.Add(New SqlParameter("@toAmount", outputAmount))
                    pList.Add(New SqlParameter("@toAmountFiat", fiat))
                End If

                newConfirmStatus = eTransactionStatus.Step7
            End If
        End If
        If newConfirmStatus <> eTransactionStatus.Step6 Then
            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
            pList.Add(New SqlParameter("@confirmDate", Now))
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
        End If
    End Function

    Private Async Function ProcessStep7(T As Transaction) As Task
        'waiting for sending coins to destination
        If T.confirmDate.AddMinutes(1) < Now Then
            Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = T.fromCoinCode.ToLower)

            Dim result As ExchangeTaskResult
            If T.exchangeTicketID = -2 Then 'must be cancelled due to validation error during submit
                result = New ExchangeTaskResult With {.State = ExchangeTaskState.Cancelled}
            Else
                result = Await Crypto.GetExchangeStatusAsync(T.exchangeTicketID).ConfigureAwait(False)
            End If
            Dim newConfirmStatus = eTransactionStatus.Step7
            Dim pList As New List(Of SqlParameter)
            Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
            If result.Status = ExchangeTaskStatus.StatusInProgress Then
                If result.ResumeWaitFor = 1 AndAlso T.exchangePauseReason <> 1 AndAlso String.IsNullOrEmpty(T.WithdrawInvoiceID) Then
                    pList.Add(New SqlParameter("@exchangePauseReason", result.ResumeWaitFor))
                ElseIf result.ResumeWaitFor = 1 AndAlso T.exchangePauseReason = 1 AndAlso Not String.IsNullOrEmpty(T.WithdrawInvoiceID) Then
                    Await GlobalStaffingCrypto.Crypto.ResumeExchange(T.exchangeTicketID, T.WithdrawInvoiceID).ConfigureAwait(False)
                ElseIf result.ResumeWaitFor = 0 AndAlso T.exchangePauseReason = 1 AndAlso Not String.IsNullOrEmpty(T.WithdrawInvoiceID) Then
                    pList.Add(New SqlParameter("@exchangePauseReason", 0))
                End If
            End If
            If P.useIntermediate AndAlso T.toCoinCode.ToLower <> "btc" Then
                Dim info = Await FindIntermediateProfile(T).ConfigureAwait(False)

                If info.ip Is Nothing OrElse result.Status = ExchangeTaskStatus.StatusCancelled Then
                    ' this state by Anton means exchange service did not get any coins from source and real refund required if we are using intermediate wallet
                    newConfirmStatus = eTransactionStatus.Cancelled
                    If info.ip IsNot Nothing Then
                        'check if anton didn't really take coins
                        If String.IsNullOrEmpty(result.txID()) AndAlso result.Transactions IsNot Nothing AndAlso result.Transactions.FirstOrDefault(Function(x) x.FromAddress.ToLower = info.ip.entryWallet.ToLower AndAlso String.IsNullOrEmpty(x.TxId) = False) Is Nothing Then
                            Await Refund(T, coin, info.ip)
                        End If
                    End If
                Else
                    If result.SentToDestination AndAlso Not String.IsNullOrEmpty(result.txID) Then
                        newConfirmStatus = eTransactionStatus.SentToDestination
                    End If
                End If
            Else
                If result.Status = ExchangeTaskStatus.StatusCancelled Then
                    ' this state by Anton means exchange service did not get any coins from source and real refund required if we are using intermediate wallet
                    newConfirmStatus = eTransactionStatus.Cancelled
                    ' check if Anton really didn't get coins
                    If String.IsNullOrEmpty(result.txID) Then

                        ' write refund transaction with confirmStatus=2
                        Await FakeRefund(T).ConfigureAwait(False)
                    End If
                ElseIf result.SentToDestination AndAlso Not String.IsNullOrEmpty(result.txID) Then
                    newConfirmStatus = eTransactionStatus.SentToDestination
                End If
            End If


            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@exchangeState", result.State))


            If T.type = eTransactionType.Transfer AndAlso newConfirmStatus = eTransactionStatus.SentToDestination Then
                Dim toWallet = Wallets.FirstOrDefault(Function(x) x.address.ToLower = T.toAddress.ToLower AndAlso x.typeID = GlobalStaffing.eAccountType.InterestWalet)
                If toWallet IsNot Nothing Then
                    Await InsertInvestTransaction(T, toWallet, eInvestTransactionType.Deposit).ConfigureAwait(False) ' deposit
                End If
            End If

            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)

        End If

    End Function

    Private Async Function ProcessStep8(T As Transaction) As Task
        'waiting for results from exchange

        If T.confirmDate.AddMinutes(1) < Now Then
            Dim errText As String = Nothing
            Dim resetCache = False
            Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = T.fromCoinCode.ToLower)

            Dim result As ExchangeTaskResult
            If T.exchangeTicketID = -2 Then 'must be cancelled due to validation error during submit
                result = New ExchangeTaskResult With {.State = ExchangeTaskState.Cancelled}
            Else
                result = Await Crypto.GetExchangeStatusAsync(T.exchangeTicketID).ConfigureAwait(False)
            End If
            Dim newConfirmStatus = eTransactionStatus.SentToDestination
            Dim pList As New List(Of SqlParameter)
            Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
            If result.Status = ExchangeTaskStatus.StatusInProgress Then
                If result.ResumeWaitFor = 1 AndAlso T.exchangePauseReason <> 1 AndAlso String.IsNullOrEmpty(T.WithdrawInvoiceID) Then
                    pList.Add(New SqlParameter("@exchangePauseReason", result.ResumeWaitFor))
                ElseIf result.ResumeWaitFor = 1 AndAlso T.exchangePauseReason = 1 AndAlso Not String.IsNullOrEmpty(T.WithdrawInvoiceID) Then
                    Await GlobalStaffingCrypto.Crypto.ResumeExchange(T.exchangeTicketID, T.WithdrawInvoiceID).ConfigureAwait(False)
                ElseIf result.ResumeWaitFor = 0 AndAlso T.exchangePauseReason = 1 AndAlso Not String.IsNullOrEmpty(T.WithdrawInvoiceID) Then
                    pList.Add(New SqlParameter("@exchangePauseReason", 0))
                End If
            End If
            If P.useIntermediate AndAlso T.toCoinCode.ToLower <> "btc" Then
                Dim info = Await FindIntermediateProfile(T).ConfigureAwait(False)

                If info.ip Is Nothing OrElse result.Status = ExchangeTaskStatus.StatusCancelled Then
                    ' this state by Anton means exchange service did not get any coins from source and real refund required if we are using intermediate wallet
                    newConfirmStatus = eTransactionStatus.Cancelled
                    If info.ip IsNot Nothing Then
                        'check if anton didn't really take coins
                        If String.IsNullOrEmpty(result.txID()) AndAlso result.Transactions IsNot Nothing AndAlso result.Transactions.FirstOrDefault(Function(x) x.FromAddress.ToLower = info.ip.entryWallet.ToLower AndAlso String.IsNullOrEmpty(x.TxId) = False) Is Nothing Then
                            Await Refund(T, coin, info.ip)
                        End If
                    End If
                Else
                    If result.Status = ExchangeTaskStatus.StatusCompleted AndAlso Not String.IsNullOrEmpty(result.txID) Then
                        newConfirmStatus = eTransactionStatus.Complete
                        Dim pLst As New List(Of SqlParameter)
                        pLst.Add(New SqlParameter("@customerID", CustomerID))
                        pLst.Add(New SqlParameter("@id", info.it.ID))
                        pLst.Add(New SqlParameter("@confirmStatus", 2))
                        pLst.Add(New SqlParameter("@txID", T.txID))  'exchange txIDs
                        Dim dtsave = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", pLst.ToArray).ConfigureAwait(False)
                        If dtsave.Rows.Count = 0 Then
                            Throw New Exception(" Cannot save intermediate transaction")
                        End If
                        pList.Add(New SqlParameter("@txID", result.txID))  'exchange txIDs

                        If result.ExchangeAmount > 0 Then
                            T.toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.toCoinCode, FiatCode, result.ExchangeAmount).ConfigureAwait(False)
                            pList.Add(New SqlParameter("@toAmount", result.ExchangeAmount))
                            pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))
                        End If
                        pList.Add(New SqlParameter("@withdrawAmount", result.SentAmount))
                        pList.Add(New SqlParameter("@withdrawCurrency", result.WithdrawCurrency))
                        Dim isDebitCard As Boolean = T.toAddress.StartsWith("DebitCard:") OrElse T.toAddress.StartsWith("card:")
                        Dim reserveFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.additionalReserve).ConfigureAwait(False)
                        Dim realFee = SessionBasket.GetTransferFeeWithProfit(Customer, result.Fees, 0, reserveFiat, P.useIntermediate, isDebitCard)
                        Dim filedFee = SessionBasket.GetTransferFeeWithProfit(Customer, result.Fees, T.fromAmountFiat, reserveFiat, P.useIntermediate, isDebitCard)
                        Await InsertTransactionFeeAsync(T.id, 0, -realFee, -filedFee, 2, Nothing, T.exchangeTicketID).ConfigureAwait(False)
                        'If result.Fees IsNot Nothing Then
                        '    For Each F In result.Fees
                        '        Await InsertTransactionFeeAsync(T.id, 0, -F.AmountUSD, F.FeeType + 1000, Nothing, T.exchangeTicketID).ConfigureAwait(False)
                        '    Next
                        'End If
                        resetCache = True
                    End If
                End If
            Else
                If result.Status = ExchangeTaskStatus.StatusCancelled Then
                    ' this state by Anton means exchange service did not get any coins from source and real refund required if we are using intermediate wallet
                    newConfirmStatus = eTransactionStatus.Cancelled
                    ' check if Anton really didn't get coins
                    If String.IsNullOrEmpty(result.txID) Then

                        ' write refund transaction with confirmStatus=2
                        Await FakeRefund(T).ConfigureAwait(False)

                        pList.Clear()
                        resetCache = True
                    End If
                ElseIf result.Status = ExchangeTaskStatus.StatusCompleted AndAlso Not String.IsNullOrEmpty(result.txID) Then
                    newConfirmStatus = eTransactionStatus.Complete
                    If result.ExchangeAmount > 0 Then
                        T.toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.toCoinCode, FiatCode, result.ExchangeAmount).ConfigureAwait(False)
                        pList.Add(New SqlParameter("@toAmount", result.ExchangeAmount))
                        pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))
                    End If

                    pList.Add(New SqlParameter("@withdrawAmount", result.SentAmount))
                    pList.Add(New SqlParameter("@withdrawCurrency", result.WithdrawCurrency))
                    pList.Add(New SqlParameter("@txID", result.txID))

                    Dim isDebitCard As Boolean = T.toAddress.StartsWith("DebitCard:") OrElse T.toAddress.StartsWith("card:")
                    Dim reserveFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.additionalReserve).ConfigureAwait(False)
                    Dim realFee = SessionBasket.GetTransferFeeWithProfit(Customer, result.Fees, 0, reserveFiat, P.useIntermediate, isDebitCard)
                    Dim filedFee = SessionBasket.GetTransferFeeWithProfit(Customer, result.Fees, T.fromAmountFiat, reserveFiat, P.useIntermediate, isDebitCard)
                    Await InsertTransactionFeeAsync(T.id, 0, -realFee, -filedFee, 2, Nothing, T.exchangeTicketID).ConfigureAwait(False)

                    resetCache = True
                End If
                If T.type <> eTransactionType.Transfer AndAlso (result.Withdrawals?.Count > 0 OrElse result.Transactions?.Count > 0) Then
                    Dim dtit = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateTransaction", New SqlParameter() {New SqlParameter("@customerID", CustomerID), New SqlParameter("@parentTransactionID", T.id), New SqlParameter("@getAll", 1)}).ConfigureAwait(False)
                    Dim trList = dtit.Select.Select(Function(x) x("txID").ToString())
                    If result.Transactions IsNot Nothing Then
                        For Each tr In result.Transactions
                            If tr.FromAddress = IncomingAddress Then
                                Continue For
                            End If
                            If Val(tr.FromAddressTag) = 0 Then
                                Continue For
                            End If

                            If trList.FirstOrDefault(Function(x) x = tr.TxId) Is Nothing Then
                                Dim pl As New List(Of SqlParameter)
                                pl.Add(New SqlParameter("@id", -1))
                                pl.Add(New SqlParameter("@transactionType", IntermediateTransaction.eIntermediateTransactionType.Destination))
                                pl.Add(New SqlParameter("@customerID", CustomerID))
                                pl.Add(New SqlParameter("@destinationProfileID", T.profileID))
                                pl.Add(New SqlParameter("@intermediateProfileID", Val(tr.FromAddressTag)))
                                pl.Add(New SqlParameter("@parentTransactionID", T.id))
                                pl.Add(New SqlParameter("@intermediateWallet", tr.FromAddress))
                                pl.Add(New SqlParameter("@dt", tr.Date))
                                pl.Add(New SqlParameter("@amount", tr.Amount))
                                pl.Add(New SqlParameter("@confirmStatus", 2))
                                pl.Add(New SqlParameter("@txID", tr.TxId))
                                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", pl.ToArray).ConfigureAwait(False)
                            End If
                        Next
                    End If
                End If
            End If


            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@exchangeState", result.State))
            If Not String.IsNullOrEmpty(result.PurchasedGiftCard) Then
                pList.Add(New SqlParameter("@exchangeData", result.PurchasedGiftCard))
            ElseIf Not String.IsNullOrEmpty(result.WithdrawData) Then
                pList.Add(New SqlParameter("@exchangeData", result.WithdrawData))
            End If
            If Not String.IsNullOrEmpty(result.outTxID) Then
                pList.Add(New SqlParameter("@outTxID", result.outTxID))
            End If
            If Not String.IsNullOrEmpty(errText) Then
                pList.Add(New SqlParameter("@lastError", errText))
            End If


            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)

            If resetCache Then
                GlobalStaffing.SessionBasket.ResetAvailableFunds(T.fromAddress, T.fromCoinCode)
                If String.IsNullOrEmpty(T.toAddress) = False Then
                    GlobalStaffing.SessionBasket.ResetAvailableFunds(T.toAddress, T.toCoinCode)
                End If
            End If
        End If
    End Function

    Private Async Function SendChangeToReserve(ip As IntermediateProfile, coin As CryptoCoin) As Task
        Dim reservesAddress As String = FindReserveForChange(coin)
        Dim balance = CDec(Await Crypto.GetBalanceAsync(ip.entryWallet, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
        Dim te = Await Crypto.SendAsync(ip.entryWallet, ip.privateKey, reservesAddress, coin, balance, Nothing).ConfigureAwait(False)
        If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on process change to reserve transaction in SendAsync", te?.LastError)
    End Function

    Private Function FindReserveForChange(coin As CryptoCoin) As String
        Dim pool = ReserveHandler.ReservePools.FirstOrDefault(Function(x) x.ID = reserveID)
        If pool IsNot Nothing Then
            SyncLock pool
                Dim wallets = pool.Wallets.Where(Function(x) x.coinCode.ToLower = coin.CoinCode.ToLower)
                Dim w = wallets.FirstOrDefault(Function(x) x.Balance = 0 AndAlso x.LockedFor = 0)
                If w Is Nothing Then
                    If wallets.Count < 10 Then
                        Dim newW = Crypto.CreateWallet(coin.CoinCode)
                        Dim signerKeyID As String = If(newW.signerKey IsNot Nothing, Common.SaveVaultString(newW.signerKey).EncodedKey, Nothing)

                        w = New ReserveWallet With {
                            .address = newW.address,
                            .Balance = 0,
                            .coinCode = coin.CoinCode,
                            .LockedFor = 0,
                            .privateKeyID = Common.SaveVaultString(newW.privateKey).EncodedKey,
                            .reserveID = reserveID,
                            .signerKeyID = signerKeyID,
                            .ID = -1
                            }
                        Dim pList As New List(Of SqlParameter)
                        pList.Add(New SqlParameter("@id", w.ID))
                        pList.Add(New SqlParameter("@reserveID", reserveID))
                        pList.Add(New SqlParameter("@address", w.address))
                        pList.Add(New SqlParameter("@privateKeyID", w.privateKeyID))
                        pList.Add(New SqlParameter("@signerKeyID", w.signerKeyID))
                        pList.Add(New SqlParameter("@coinCode", w.coinCode))
                        Dim dt = DB.ExecuteDT(CN, "spSaveCustomerReserveWallet", pList.ToArray)
                        If dt.Rows.Count > 0 Then
                            w.ID = CInt(dt.Rows(0)("id"))
                            pool.Wallets.Add(w)
                        Else
                            w = Nothing
                        End If
                    Else
                        Return wallets.FirstOrDefault(Function(x) x.LockedFor = 0)?.address
                    End If
                End If
                Return w?.address
            End SyncLock
        End If
        Throw New Exception($"Reserve pool not found for customerID={CustomerID.ToString()}")
    End Function

    Private Async Function SendFee(T As Transaction, amountFiat As Decimal) As Task
        Dim coin As CryptoCoin = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = CheckingWallet.CoinCode.ToLower)
        Dim amount = Await CoinRates.GetAmountFromFiatAsync(coin.CoinCode, FiatCode, amountFiat).ConfigureAwait(False)
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@id", -1))
        pList.Add(New SqlParameter("@customerID", CustomerID))
        pList.Add(New SqlParameter("@fromWallet", IncomingAddress))
        pList.Add(New SqlParameter("@toWallet", ServiceAddress))
        pList.Add(New SqlParameter("@fromCoinCode", coin.CoinCode))
        pList.Add(New SqlParameter("@toCoinCode", coin.CoinCode))
        pList.Add(New SqlParameter("@fromAmount", amount))
        pList.Add(New SqlParameter("@toAmount", amount))
        pList.Add(New SqlParameter("@fromAmountFiat", amountFiat))
        pList.Add(New SqlParameter("@toAmountFiat", amountFiat))
        'pList.Add(New SqlParameter("@txID", t.TxID))
        pList.Add(New SqlParameter("@type", eTransactionType.ServiceFee))
        pList.Add(New SqlParameter("@confirmStatus", 0))
        pList.Add(New SqlParameter("@confirmDate", Now))
        pList.Add(New SqlParameter("@parentTransactionID", T.id))
        pList.Add(New SqlParameter("@destinationProfileID", T.profileID))
        pList.Add(New SqlParameter("@createBy", DBNull.Value))
        Dim dt As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)
        Dim tID = CInt(dt.Rows(0)("id"))
        If tID > 0 Then
            Dim te = Await Crypto.SendAsync(IncomingAddress, PrivateKey, ServiceAddress, coin, amount * Math.Pow(10, coin.Decimals), Nothing).ConfigureAwait(False)
            If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                pList.Clear()
                pList.Add(New SqlParameter("@id", tID))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Cancelled))
                pList.Add(New SqlParameter("@confirmDate", Now))
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                Throw New Exception("Error on process fee replenisment transaction in SendAsync", te?.LastError)
            End If
            pList.Clear()
            Dim success = Await Crypto.WaitReceipt(coin, te.TxID).ConfigureAwait(False)
            If success Then
                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
            Else
                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Cancelled))
            End If
            pList.Add(New SqlParameter("@id", tID))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@txID", te.TxID))
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)
            If success Then
                Await InsertTransactionFeeAsync(tID, 0, amountFiat, amountFiat, 3, te.TxID, 0).ConfigureAwait(False)
            Else
                Throw New Exception("Fee replenisment transaction cancelled on blockchain")
            End If
        End If
    End Function

End Class

Public Class EthReplenishment
    Public Property AmountFiat As Decimal
    Public Property LowLimit As Decimal
    Public Property FromAddress As String
    Public Property PrivateKey As String
End Class
