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
    End Sub

    Shared Property ethcoin As New CryptoCoin With {.CoinCode = "eth", .Decimals = 18, .ContractAddress = ""}

    Shared Property EthReplenishment As New EthReplenishment

    Private Property Profiles As List(Of DestinationProfile)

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
                If EthReplenishment.AmountFiat > 0 AndAlso EthReplenishment.LowLimit > 0 AndAlso Not String.IsNullOrEmpty(EthReplenishment.FromAddress) AndAlso Not String.IsNullOrEmpty(EthReplenishment.PrivateKey) Then
                    ' check eth balance for gas source
                    Dim ethBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(IncomingAddress, ethcoin).ConfigureAwait(False)) / CDec(Math.Pow(10, ethcoin.Decimals))
                    Dim fiatAmount = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(ethcoin.CoinCode, FiatCode, ethBalance).ConfigureAwait(False)
                    If fiatAmount < EthReplenishment.LowLimit Then
                        Dim amount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(ethcoin.CoinCode, FiatCode, fiatAmount).ConfigureAwait(False)
                        Dim result = Await GlobalStaffingCrypto.Crypto.SendAsync(EthReplenishment.FromAddress, EthReplenishment.PrivateKey, IncomingAddress, ethcoin, amount).ConfigureAwait(False)
                        If result Is Nothing OrElse String.IsNullOrEmpty(result.TxID) Then
                            Throw New Exception("Got error on gas replenishment attempt")
                        End If
                    End If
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
                pList.Add(New SqlParameter("@lastError", "Unexpected error: " & lastException.Message))
                Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray())
            Catch ex As Exception
                Logger.Log("PendingTransactionHandler.RunAsync.ExceptionHandler", ex)
            End Try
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
        Dim inv As GlobalStaffing.Invoice = Nothing
        If externalPrivateInvoiceID > 0 Then
            inv = New GlobalStaffing.Invoice()
            inv.Load(CN, externalPrivateInvoiceID, 0)
        End If
        If String.IsNullOrEmpty(txID) Then
            If fromCoinCode = toCoinCode AndAlso ProfileType = 1 Then 'Wallet to wallet
                Dim coin As CryptoCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = fromCoinCode)
                If coin IsNot Nothing Then
                    Dim amount As Decimal = fromAmount * CDec(Math.Pow(10, coin.Decimals))
                    If type > 3 Then
                        amount = (Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(fromCoinCode, FiatCode, fromAmountFiat).ConfigureAwait(False)) * CDec(Math.Pow(10, coin.Decimals))
                    Else
                        fromAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(fromCoinCode, FiatCode, fromAmount).ConfigureAwait(False)
                    End If
                    Dim t = Await Crypto.SendAsync(fromAddress, PrivateKey, toAddress, coin, amount).ConfigureAwait(False)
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
                    amount = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(fromCoinCode, FiatCode, fromAmountFiat).ConfigureAwait(False), fromCoin.Decimals)
                Else
                    fromAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(fromCoinCode, FiatCode, fromAmount).ConfigureAwait(False)
                End If
                Dim outputAmount As Decimal = inv.TotalNoFees
                Dim result = Await Crypto.Exchange(fromAddress, PrivateKey, toAddress, fromCoin, toCoin, Now.AddDays(7), transactionSpeed, amount, outputAmount, P.withdrawApiKey, P.withdrawSecretKeyID, True, P.withdrawBankID).ConfigureAwait(False)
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

        If Not String.IsNullOrEmpty(txID) Then
            Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode = fromCoinCode)
            If coin IsNot Nothing Then
                Dim newConfirmStatus As Integer = Await Crypto.GetTransactionStatusAsync(txID, coin).ConfigureAwait(False)
                If newConfirmStatus <> confirmStatus Then
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                    pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                    Dim transactionID As Integer = DT.Rows(0)("id")
                    Dim P = Profiles.FirstOrDefault(Function(x) x.ID = profileID)
                    If newConfirmStatus = 2 AndAlso (type = 2 OrElse type = 3) Then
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
                End If
            End If
        ElseIf exchangeTicketID > 0 AndAlso confirmDate.AddMinutes(1) < Now Then
            Dim result = Await Crypto.GetExchangeStatusAsync(exchangeTicketID).ConfigureAwait(False)
            Dim newConfirmStatus As Integer = 4
            Dim pList As New List(Of SqlParameter)
            If result.Status = ExchangeTaskStatus.StatusCancelled Then
                newConfirmStatus = 3
            ElseIf Not String.IsNullOrEmpty(result.txID) Then
                newConfirmStatus = 2
                pList.Add(New SqlParameter("@toAmount", result.Amount))
                toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(toCoinCode, FiatCode, result.Amount).ConfigureAwait(False)
                pList.Add(New SqlParameter("@toAmountFiat", toAmountFiat))
                pList.Add(New SqlParameter("@txID", result.txID))
            End If
            pList.Add(New SqlParameter("@id", id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
            pList.Add(New SqlParameter("@confirmDate", Now))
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
