Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffingCrypto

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
        Rnd = New Random
        Rnd.Next()
        Rnd.Next()
    End Sub

    Shared Property Rnd As Random

    Shared Property ethcoin As New CryptoCoin With {.CoinCode = "ETH", .Decimals = 18, .ContractAddress = ""}

    Public Shared Property EthReplenishment As New EthReplenishment
    Public Shared Property IntermediateReplenishment As New EthReplenishment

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
        Dim currentTransaction As DataRow = Nothing
        Dim lastException As Exception = Nothing
        Try
            Dim dtProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)
            'Dim dtProfiles = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetProfiles", {New SqlParameter("@customerID", CustomerID)}).ConfigureAwait(False)
            Profiles = dtProfiles.Select.Select(Function(x) New DestinationProfile(x)).ToList

            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", -1), New SqlParameter("@status", 4)}).ConfigureAwait(False)
            If DT.Rows.Count > 0 Then
                For Each R As DataRow In DT.Rows
                    currentTransaction = R
                    Await CheckProcessingStatusTransaction(R).ConfigureAwait(False)
                Next
                currentTransaction = Nothing
            End If
            DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", -1), New SqlParameter("@status", 1)}).ConfigureAwait(False)

            If DT.Rows.Count > 0 Then
                Dim reserve As Decimal = 0

                For Each R As DataRow In DT.Rows
                    Dim fromCoinCode As String = GlobalStaffing.Common.ConvertString(R("fromCoinCode"))
                    Dim txID As String = GlobalStaffing.Common.ConvertString(R("txID"))
                    Dim createDate As Date = GlobalStaffing.Common.ConvertDate(R("createDate"))
                    If fromCoinCode.ToLower = "eth" AndAlso String.IsNullOrEmpty(txID) AndAlso createDate < Now Then
                        Dim toCoinCode As String = GlobalStaffing.Common.ConvertString(R("toCoinCode"))
                        Dim type As Integer = GlobalStaffing.Common.ConvertInteger(R("type"))
                        Dim ProfileType As Integer = GlobalStaffing.Common.ConvertInteger(R("profileType"))
                        Dim fromAmount As Decimal = GlobalStaffing.Common.ConvertDecimal(R("fromAmount"))
                        Dim amount As Decimal = fromAmount
                        If type > 3 Then
                            Dim fromAmountFiat As Decimal = GlobalStaffing.Common.ConvertDecimal(R("fromAmountFiat"))
                            amount = (Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(fromCoinCode, FiatCode, fromAmountFiat).ConfigureAwait(False))
                        End If
                        reserve += amount
                    End If
                Next

                If isEthReplenishmentAvailable Then
                    Await ReplenishGasIfNeeded(EthReplenishment, IncomingAddress, FiatCode, New Numerics.BigInteger(reserve * CDec(Math.Pow(10, ethcoin.Decimals)))).ConfigureAwait(False)
                End If
                For Each R As DataRow In DT.Rows
                    currentTransaction = R
                    Await ProcessTransaction(R).ConfigureAwait(False)
                Next
                currentTransaction = Nothing
                'Dim tasks = DT.Select.Select(Function(x) ProcessTransaction(x))
                'Await Task.WhenAll(tasks).ConfigureAwait(False)
            End If
        Catch ex As Exception
            Logger.Log("PendingTransactionHandler.RunAsync", ex)
            lastException = ex
        End Try
        If lastException IsNot Nothing AndAlso currentTransaction IsNot Nothing Then
            Try
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", currentTransaction("id")))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@lastError", "Unexpected error: " & lastException.Message))
                Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)
            Catch ex As Exception
                Logger.Log("PendingTransactionHandler.RunAsync.ExceptionHandler", ex)
            End Try
        End If
    End Function

    Public Shared Async Function ReplenishGasIfNeeded(replenishment As EthReplenishment, toAddress As String, FiatCode As String, reserve As Numerics.BigInteger) As Task(Of String)
        Dim ethBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(toAddress, ethcoin).ConfigureAwait(False) - reserve) / CDec(Math.Pow(10, ethcoin.Decimals))
        Dim fiatAmount = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(ethcoin.CoinCode, FiatCode, ethBalance).ConfigureAwait(False)
        If fiatAmount < replenishment.LowLimit Then
            Dim amount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(ethcoin.CoinCode, FiatCode, replenishment.AmountFiat).ConfigureAwait(False)
            Dim replBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(replenishment.FromAddress, ethcoin).ConfigureAwait(False)) / CDec(Math.Pow(10, ethcoin.Decimals))
            If replBalance < (amount * 2 + Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(ethcoin.CoinCode, FiatCode, 1).ConfigureAwait(False)) Then
                Await Logger.SendEmailNotificationAsync("Insufficient Gas", $"Need to replenish eth for replenishment source {replenishment.FromAddress}")
            End If
            Dim result = Await GlobalStaffingCrypto.Crypto.SendAsync(replenishment.FromAddress, replenishment.PrivateKey, toAddress, ethcoin, amount * CDec(Math.Pow(10, ethcoin.Decimals))).ConfigureAwait(False)
            If result Is Nothing OrElse String.IsNullOrEmpty(result.TxID) Then
                Throw New Exception("Got error on gas replenishment attempt")
            End If
            Return result.TxID
        Else
            Return Nothing
        End If
    End Function

    Private Async Function ProcessTransaction(R As DataRow) As Task
        Dim id As Integer = GlobalStaffing.Common.ConvertInteger(R("id"))
        Dim ScheduleID As Integer = GlobalStaffing.Common.ConvertInteger(R("scheduleID"))
        Dim ParentTxID As Integer = GlobalStaffing.Common.ConvertInteger(R("parentTransactionID"))
        Dim profileID As Integer = GlobalStaffing.Common.ConvertInteger(R("destinationProfileID"))
        Dim fromAddress As String = GlobalStaffing.Common.ConvertString(R("fromWallet"))
        Dim toAddress As String = GlobalStaffing.Common.ConvertString(R("toWallet"))
        Dim fromCoinCode As String = GlobalStaffing.Common.ConvertString(R("fromCoinCode"))
        Dim toCoinCode As String = GlobalStaffing.Common.ConvertString(R("toCoinCode"))
        Dim fromAmount As Decimal = GlobalStaffing.Common.ConvertDecimal(R("fromAmount"))
        Dim fromAmountFiat As Decimal = GlobalStaffing.Common.ConvertDecimal(R("fromAmountFiat"))
        Dim toAmount As Decimal = GlobalStaffing.Common.ConvertDecimal(R("toAmount"))
        Dim toAmountFiat As Decimal = GlobalStaffing.Common.ConvertDecimal(R("toAmountFiat"))
        Dim txID As String = GlobalStaffing.Common.ConvertString(R("txID"))
        Dim confirmStatus As Integer = GlobalStaffing.Common.ConvertInteger(R("confirmStatus"))
        Dim confirmDate As Date = GlobalStaffing.Common.ConvertDate(R("confirmDate"))
        Dim type As Integer = GlobalStaffing.Common.ConvertInteger(R("type"))
        Dim createDate As Date = GlobalStaffing.Common.ConvertDate(R("createDate"))
        Dim notes As String = GlobalStaffing.Common.ConvertString(R("notes"))
        Dim externalPrivateInvoiceID As Integer = GlobalStaffing.Common.ConvertInteger(R("externalPrivateInvoiceID"))
        Dim externalPublicInvoiceID As Integer = GlobalStaffing.Common.ConvertInteger(R("externalPublicInvoiceID"))
        Dim externalSalesInvoiceID As Integer = GlobalStaffing.Common.ConvertInteger(R("externalSalesInvoiceID"))
        Dim internalInvoiceID As Integer = GlobalStaffing.Common.ConvertInteger(R("internalInvoiceID"))
        Dim name As String = GlobalStaffing.Common.ConvertString(R("name"))
        Dim invoice As String = GlobalStaffing.Common.ConvertString(R("invoice"))
        Dim po As String = GlobalStaffing.Common.ConvertString(R("po"))
        Dim transactionSpeed As Integer = GlobalStaffing.Common.ConvertInteger(R("transactionSpeeed"))
        Dim ProfileType As Integer = GlobalStaffing.Common.ConvertInteger(R("profileType"))
        Dim replenishAmountFiat As Decimal = GlobalStaffing.Common.ConvertDecimal(R("replenishAmountFiat"))
        Dim inv As GlobalStaffing.Invoice = Nothing
        If externalPrivateInvoiceID > 0 Then
            inv = New GlobalStaffing.Invoice()
            inv.Load(CN, externalPrivateInvoiceID, 0)
        End If
        Dim destAddress As String
        If String.IsNullOrEmpty(txID) AndAlso createDate < Now Then
            If fromCoinCode = toCoinCode AndAlso ProfileType = 1 Then 'Wallet to wallet
                Dim coin As CryptoCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = fromCoinCode)
                If coin IsNot Nothing Then
                    Dim P = Profiles.FirstOrDefault(Function(x) x.ID = profileID)
                    Dim amount As Decimal = fromAmount * CDec(Math.Pow(10, coin.Decimals))
                    If type > 3 Then
                        amount = (Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(fromCoinCode, FiatCode, fromAmountFiat).ConfigureAwait(False), 2)) * CDec(Math.Pow(10, coin.Decimals))
                    Else 'Incoming, service fee or tax fee
                        fromAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(fromCoinCode, FiatCode, fromAmount).ConfigureAwait(False)
                    End If
                    If P.useIntermediate AndAlso coin.CoinCode.ToLower <> "btc" Then
                        Dim ip As IntermediateProfile = Await PrepareIntermediate(id, toCoinCode, P, amount / CDec(Math.Pow(10, coin.Decimals)))
                        destAddress = ip.entryWallet
                    Else
                        destAddress = toAddress
                    End If
                    Dim t = Await Crypto.SendAsync(fromAddress, PrivateKey, destAddress, coin, amount).ConfigureAwait(False)
                    txID = t.TxID
                    If type > 3 Then
                        fromAmount = amount / CDec(Math.Pow(10, coin.Decimals))
                    End If
                    toAmount = fromAmount
                    toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(fromCoinCode, FiatCode, toAmount).ConfigureAwait(False)
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                    pList.Add(New SqlParameter("@txID", txID))
                    pList.Add(New SqlParameter("@confirmStatus", 4))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    pList.Add(New SqlParameter("@fromAmount", fromAmount))
                    pList.Add(New SqlParameter("@toAmount", toAmount))
                    pList.Add(New SqlParameter("@fromAmountFiat", fromAmountFiat))
                    pList.Add(New SqlParameter("@toAmountFiat", toAmountFiat))
                    Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                End If
            ElseIf inv IsNot Nothing Then ' Wallet to binance
                Dim P = Profiles.FirstOrDefault(Function(x) x.ID = profileID)
                Dim fromCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = fromCoinCode)
                Dim toCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = toCoinCode)
                Dim amount As Decimal = fromAmount
                If type > 3 Then
                    amount = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(fromCoinCode, FiatCode, fromAmountFiat).ConfigureAwait(False), 2)
                Else
                    fromAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(fromCoinCode, FiatCode, fromAmount).ConfigureAwait(False)
                End If
                Dim outputAmount As Decimal = inv.TotalNoFees
                If P.useIntermediate AndAlso toCoin.CoinCode.ToLower <> "btc" Then
                    Dim ip As IntermediateProfile = Await PrepareIntermediate(id, toCoinCode, P, outputAmount)
                    destAddress = ip.entryWallet
                Else
                    destAddress = toAddress
                End If

                Dim rAddress As String, rPrivateKey As String
                If P.useIntermediate Then
                    rAddress = IntermediateReplenishment.FromAddress
                    rPrivateKey = IntermediateReplenishment.PrivateKey
                Else
                    rAddress = EthReplenishment.FromAddress
                    rPrivateKey = EthReplenishment.PrivateKey
                End If

                Dim result = Await Crypto.Exchange(fromAddress, PrivateKey, destAddress, fromCoin, toCoin, Now.AddDays(7), transactionSpeed, amount, outputAmount, P.withdrawApiKey, P.withdrawSecretKeyID, True, P.withdrawBankID, P.useIntermediate, rAddress, rPrivateKey, P.withdrawProxy, P.withdrawExchangeID, ExchangeApiKey, ExchangeSecretKey, ExchangeProxy, replenishAmountFiat).ConfigureAwait(False)
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", id))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@confirmStatus", 4))
                pList.Add(New SqlParameter("@confirmDate", Now))
                pList.Add(New SqlParameter("@fromAmount", amount))
                pList.Add(New SqlParameter("@exchangeTicketID", result.TaskID))
                Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
            End If
        End If

    End Function

    Private Async Function PrepareIntermediate(id As Integer, toCoinCode As String, P As DestinationProfile, outputAmount As Decimal) As Task(Of IntermediateProfile)
        Dim ip = Await SelectIntermediate().ConfigureAwait(False)
        Dim pLst As New List(Of SqlParameter)
        pLst.Add(New SqlParameter("@id", id))
        pLst.Add(New SqlParameter("@exchangeState", ExchangeTaskState.PreparingIntermediate))
        pLst.Add(New SqlParameter("@customerID", CustomerID))
        pLst.Add(New SqlParameter("@createBy", DBNull.Value))
        pLst.Add(New SqlParameter("@confirmStatus", 1))
        pLst.Add(New SqlParameter("@confirmDate", Now))
        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pLst.ToArray).ConfigureAwait(False)
        If String.IsNullOrEmpty(ip.entryWallet) Then
            ip.CreateWallet()
            If String.IsNullOrEmpty(ip.entryWallet) Then
                Throw New Exception("Cannot to create a wallet on intermediate profile")
            End If

            pLst.Clear()
            pLst.Add(New SqlParameter("@id", ip.ID))
            pLst.Add(New SqlParameter("@entryWallet", ip.entryWallet))
            pLst.Add(New SqlParameter("@privateKeyID", ip.privateKeyID))
            Dim dtIP = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateIntermediateProfile", pLst.ToArray).ConfigureAwait(False)
            If dtIP.Rows.Count = 0 Then
                Throw New Exception("Cannot update intermediate profile")
            End If
        End If
        Dim reserve As Decimal = 0
        If toCoinCode.ToLower = "eth" Then
            reserve = outputAmount
        End If
        Await ReplenishGasIfNeeded(IntermediateReplenishment, ip.entryWallet, FiatCode, reserve * Math.Pow(10, ethcoin.Decimals)).ConfigureAwait(False)
        pLst.Clear()
        pLst.Add(New SqlParameter("@id", -1))
        pLst.Add(New SqlParameter("@customerID", CustomerID))
        pLst.Add(New SqlParameter("@destinationProfileID", P.ID))
        pLst.Add(New SqlParameter("@intermediateProfileID", ip.ID))
        pLst.Add(New SqlParameter("@parentTransactionID", id))
        pLst.Add(New SqlParameter("@dt", Now))
        pLst.Add(New SqlParameter("@amount", outputAmount))
        pLst.Add(New SqlParameter("@confirmStatus", 1)) 'pending transaction status
        Dim dtIT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", pLst.ToArray).ConfigureAwait(False)
        If dtIT.Rows.Count = 0 Then
            Throw New Exception(" Cannot save intermediate transaction")
        End If
        pLst.Clear()
        pLst.Add(New SqlParameter("@id", id))
        pLst.Add(New SqlParameter("@exchangeState", ExchangeTaskState.PreparingDone))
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

    Private Async Function CheckProcessingStatusTransaction(R As DataRow) As Task
        Dim id As Integer = GlobalStaffing.Common.ConvertInteger(R("id"))
        Dim ScheduleID As Integer = GlobalStaffing.Common.ConvertInteger(R("scheduleID"))
        Dim ParentTxID As Integer = GlobalStaffing.Common.ConvertInteger(R("parentTransactionID"))
        Dim profileID As Integer = GlobalStaffing.Common.ConvertInteger(R("destinationProfileID"))
        Dim fromAddress As String = GlobalStaffing.Common.ConvertString(R("fromWallet"))
        Dim toAddress As String = GlobalStaffing.Common.ConvertString(R("toWallet"))
        Dim fromCoinCode As String = GlobalStaffing.Common.ConvertString(R("fromCoinCode"))
        Dim toCoinCode As String = GlobalStaffing.Common.ConvertString(R("toCoinCode"))
        Dim fromAmount As Decimal = GlobalStaffing.Common.ConvertDecimal(R("fromAmount"))
        Dim fromAmountFiat As Decimal = GlobalStaffing.Common.ConvertDecimal(R("fromAmountFiat"))
        Dim toAmount As Decimal = GlobalStaffing.Common.ConvertDecimal(R("toAmount"))
        Dim toAmountFiat As Decimal = GlobalStaffing.Common.ConvertDecimal(R("toAmountFiat"))
        Dim txID As String = GlobalStaffing.Common.ConvertString(R("txID"))
        Dim confirmStatus As Integer = GlobalStaffing.Common.ConvertInteger(R("confirmStatus"))
        Dim confirmDate As Date = GlobalStaffing.Common.ConvertDate(R("confirmDate"))
        Dim type As Integer = GlobalStaffing.Common.ConvertInteger(R("type"))
        Dim createDate As Date = GlobalStaffing.Common.ConvertDate(R("createDate"))
        Dim notes As String = GlobalStaffing.Common.ConvertString(R("notes"))
        Dim externalPrivateInvoiceID As Integer = GlobalStaffing.Common.ConvertInteger(R("externalPrivateInvoiceID"))
        Dim externalPublicInvoiceID As Integer = GlobalStaffing.Common.ConvertInteger(R("externalPublicInvoiceID"))
        Dim externalSalesInvoiceID As Integer = GlobalStaffing.Common.ConvertInteger(R("externalSalesInvoiceID"))
        Dim internalInvoiceID As Integer = GlobalStaffing.Common.ConvertInteger(R("internalInvoiceID"))
        Dim name As String = GlobalStaffing.Common.ConvertString(R("name"))
        Dim invoice As String = GlobalStaffing.Common.ConvertString(R("invoice"))
        Dim po As String = GlobalStaffing.Common.ConvertString(R("po"))
        Dim transactionSpeed As Integer = GlobalStaffing.Common.ConvertInteger(R("transactionSpeeed"))
        Dim ProfileType As Integer = GlobalStaffing.Common.ConvertInteger(R("profileType"))
        Dim exchangeTicketID As Integer = GlobalStaffing.Common.ConvertInteger(R("exchangeTicketID"))
        Dim agreementID As Integer = GlobalStaffing.Common.ConvertInteger(R("agreementID"))


        If fromCoinCode = toCoinCode AndAlso ProfileType = 1 Then
            Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode = fromCoinCode)
            If coin IsNot Nothing Then
                Dim pList As New List(Of SqlParameter)
                Dim newConfirmStatus As Integer = Await Crypto.GetTransactionStatusAsync(txID, coin).ConfigureAwait(False)
                Dim P = Profiles.FirstOrDefault(Function(x) x.ID = profileID)
                If P.useIntermediate AndAlso coin.CoinCode.ToLower <> "btc" AndAlso newConfirmStatus <> 3 Then
                    Dim dtit = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateTransaction", New SqlParameter() {New SqlParameter("@customerID", CustomerID), New SqlParameter("@parentTransactionID", id)}).ConfigureAwait(False)
                    If dtit.Rows.Count = 0 Then
                        newConfirmStatus = 3
                    Else
                        Dim toCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = toCoinCode)
                        Dim it As New IntermediateTransaction(dtit.Rows(0))
                        Dim pLst As New List(Of SqlParameter)
                        If it.confirmStatus = 1 Then
                            newConfirmStatus = 4
                            it.confirmStatus = 4
                            it.dt = Now.AddSeconds(Rnd.Next(120, 1800))
                            pList.Add(New SqlParameter("@exchangeState", ExchangeTaskState.FinalSendingFromImmediate))
                            pLst.Add(New SqlParameter("@dt", it.dt))
                        ElseIf it.confirmStatus = 4 Then
                            If String.IsNullOrEmpty(it.txID) Then
                                newConfirmStatus = 4
                                If it.dt < Now Then
                                    Dim dtip = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateProfile", New SqlParameter() {New SqlParameter("@id", it.intermediateProfileID)}).ConfigureAwait(False)
                                    If dtip.Rows.Count = 0 Then
                                        newConfirmStatus = 3
                                        it.confirmStatus = 3
                                    Else
                                        Dim ip As New IntermediateProfile(dtip.Rows(0))
                                        'Dim P = Profiles.FirstOrDefault(Function(x) x.ID = profileID)
                                        Dim T = Await GlobalStaffingCrypto.Crypto.SendAsync(ip.entryWallet, ip.privateKey, P.toAddress, toCoin, it.amount * Math.Pow(10, toCoin.Decimals)).ConfigureAwait(False)
                                        it.txID = T.TxID
                                        it.dt = Now
                                        pLst.Add(New SqlParameter("@txID", it.txID))
                                        pLst.Add(New SqlParameter("@dt", it.dt))
                                    End If
                                End If
                            Else
                                it.confirmStatus = Await Crypto.GetTransactionStatusAsync(it.txID, toCoin).ConfigureAwait(False)
                                If it.confirmStatus = 3 Then
                                    newConfirmStatus = 3
                                ElseIf it.confirmStatus = 2 Then
                                    newConfirmStatus = 2
                                    pList.Add(New SqlParameter("@exchangeState", ExchangeTaskState.Complete))
                                    pList.Add(New SqlParameter("@toAmount", it.amount))
                                    toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(toCoinCode, FiatCode, it.amount).ConfigureAwait(False)
                                    pList.Add(New SqlParameter("@toAmountFiat", toAmountFiat))
                                    If agreementID <> 0 Then
                                        pLst.Add(New SqlParameter("@id", agreementID))
                                        pLst.Add(New SqlParameter("@entryWalletTxID", txID))
                                        pLst.Add(New SqlParameter("@status", 4))
                                        Dim DTa = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", pLst.ToArray).ConfigureAwait(False)
                                    End If

                                    GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID)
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
                    pList.Add(New SqlParameter("@id", id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                    pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)

                Else
                    If newConfirmStatus <> confirmStatus Then
                        pList.Add(New SqlParameter("@id", id))
                        pList.Add(New SqlParameter("@customerID", CustomerID))
                        pList.Add(New SqlParameter("@createBy", DBNull.Value))
                        pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                        pList.Add(New SqlParameter("@confirmDate", Now))
                        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                        Dim transactionID As Integer = DT.Rows(0)("id")
                        If newConfirmStatus = 2 Then
                            If type = 2 OrElse type = 3 Then

                                Dim newInvoice As New GlobalStaffing.Invoice() With {
                                    .ID = -1,
                                    .Items = New List(Of GlobalStaffing.InvoiceItem),
                                    .Discount = 0,
                                    .ExchangeFee = 0,
                                    .NetworkFee = 0,
                                    .Tax = 0,
                                    .Shipping = 0,
                                    .Memo = ""}
                                newInvoice.Items.Add(New GlobalStaffing.InvoiceItem() With {
                                    .ID = -1,
                                    .Item = If(type = 2, "Transfer fee", "Service fee"),
                                    .Description = "",
                                    .Price = fromAmountFiat,
                                    .Qty = 1})
                                Await newInvoice.SaveAsync(CN, CustomerID, 1, transactionID).ConfigureAwait(False)
                                If P IsNot Nothing AndAlso P.publicAddressID <> 0 Then
                                    newInvoice.ID = -1
                                    newInvoice.Items(0).ID = -1
                                    newInvoice.AddressID = P.publicAddressID
                                    Await newInvoice.SaveAsync(CN, CustomerID, 2, transactionID).ConfigureAwait(False)
                                End If
                            End If
                            If agreementID <> 0 Then
                                pList.Clear()
                                pList.Add(New SqlParameter("@id", agreementID))
                                pList.Add(New SqlParameter("@entryWalletTxID", txID))
                                pList.Add(New SqlParameter("@status", 4))
                                Dim DTa = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", pList.ToArray).ConfigureAwait(False)
                            End If
                            GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID)
                        End If
                    End If
                End If
            End If
        ElseIf exchangeTicketID > 0 AndAlso confirmDate.AddMinutes(1) < Now Then
            Dim result = Await Crypto.GetExchangeStatusAsync(exchangeTicketID).ConfigureAwait(False)
            Dim newConfirmStatus As Integer = 4
            Dim pList As New List(Of SqlParameter)
            Dim P = Profiles.FirstOrDefault(Function(x) x.ID = profileID)
            If P.useIntermediate AndAlso toCoinCode.ToLower <> "btc" AndAlso result.Status <> ExchangeTaskStatus.StatusCancelled AndAlso Not String.IsNullOrEmpty(result.txID) Then
                Dim dtit = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateTransaction", New SqlParameter() {New SqlParameter("@customerID", CustomerID), New SqlParameter("@parentTransactionID", id)}).ConfigureAwait(False)
                If dtit.Rows.Count = 0 Then
                    newConfirmStatus = 3
                Else
                    Dim toCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = toCoinCode)
                    Dim it As New IntermediateTransaction(dtit.Rows(0))
                    Dim pLst As New List(Of SqlParameter)
                    If it.confirmStatus = 1 Then
                        it.confirmStatus = 4
                        it.dt = Now.AddSeconds(Rnd.Next(120, 1800))
                        result.State = ExchangeTaskState.FinalSendingFromImmediate
                        pLst.Add(New SqlParameter("@dt", it.dt))
                    ElseIf it.confirmStatus = 4 Then
                        If String.IsNullOrEmpty(it.txID) Then
                            If it.dt < Now Then
                                Dim dtip = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateProfile", New SqlParameter() {New SqlParameter("@id", it.intermediateProfileID)}).ConfigureAwait(False)
                                If dtip.Rows.Count = 0 Then
                                    newConfirmStatus = 3
                                    it.confirmStatus = 3
                                Else
                                    Dim ip As New IntermediateProfile(dtip.Rows(0))
                                    'Dim P = Profiles.FirstOrDefault(Function(x) x.ID = profileID)
                                    Dim T = Await GlobalStaffingCrypto.Crypto.SendAsync(ip.entryWallet, ip.privateKey, P.toAddress, toCoin, it.amount * Math.Pow(10, toCoin.Decimals)).ConfigureAwait(False)
                                    it.txID = T.TxID
                                    it.dt = Now
                                    pLst.Add(New SqlParameter("@txID", it.txID))
                                    pLst.Add(New SqlParameter("@dt", it.dt))
                                End If
                            End If
                        Else
                            it.confirmStatus = Await Crypto.GetTransactionStatusAsync(it.txID, toCoin).ConfigureAwait(False)
                            If it.confirmStatus = 3 Then
                                newConfirmStatus = 3
                            ElseIf it.confirmStatus = 2 Then
                                newConfirmStatus = 2
                                pList.Add(New SqlParameter("@toAmount", result.SentAmount))
                                toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(toCoinCode, FiatCode, result.SentAmount).ConfigureAwait(False)
                                pList.Add(New SqlParameter("@toAmountFiat", toAmountFiat))
                                pList.Add(New SqlParameter("@txID", result.txID))
                                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID)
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
            Else
                If result.Status = ExchangeTaskStatus.StatusCancelled Then
                    newConfirmStatus = 3
                ElseIf result.Status = ExchangeTaskStatus.StatusCompleted AndAlso Not String.IsNullOrEmpty(result.txID) Then
                    newConfirmStatus = 2
                    pList.Add(New SqlParameter("@toAmount", result.SentAmount))
                    toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(toCoinCode, FiatCode, result.SentAmount).ConfigureAwait(False)
                    pList.Add(New SqlParameter("@toAmountFiat", toAmountFiat))
                    pList.Add(New SqlParameter("@txID", result.txID))
                    GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID)
                End If
            End If
            pList.Add(New SqlParameter("@id", id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@exchangeState", result.State))
            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
        End If
    End Function

End Class

Public Class EthReplenishment
    Public Property AmountFiat As Decimal
    Public Property LowLimit As Decimal
    Public Property FromAddress As String
    Public Property PrivateKey As String
End Class
