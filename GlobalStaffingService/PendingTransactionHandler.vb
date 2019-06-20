Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffingCrypto

Public Class PendingTransactionHandler
    Inherits HandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@status", 4)}).ConfigureAwait(False)
            If DT.Rows.Count > 0 Then
                For Each R As DataRow In DT.Rows
                    Await CheckProcessingStatusTransaction(R)
                Next
            End If
            DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@status", 1)}).ConfigureAwait(False)
            If DT.Rows.Count > 0 Then
                For Each R As DataRow In DT.Rows
                    Await ProcessTransaction(R)
                Next

                'Dim tasks = DT.Select.Select(Function(x) ProcessTransaction(x))
                'Await Task.WhenAll(tasks).ConfigureAwait(False)
            End If
        Catch ex As Exception
            Logger.Log("PendingTransactionHandler.RunAsync", ex)
        End Try
    End Function

    Private Async Function ProcessTransaction(R As DataRow) As Task
        Dim id As Integer = GlobalStaffing.Common.ConvertInteger(R("id"))
        Dim ScheduleID As Integer = GlobalStaffing.Common.ConvertInteger(R("scheduleID"))
        Dim ParentTxID As Integer = GlobalStaffing.Common.ConvertInteger(R("parentTransactionID"))
        Dim profileID As Integer = GlobalStaffing.Common.ConvertInteger(R("destinationProfileID"))
        Dim fromAddress As Decimal = GlobalStaffing.Common.ConvertString(R("fromWallet"))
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
        Dim internalInvoiceID As Integer = GlobalStaffing.Common.ConvertInteger(R("internalInvoiceID"))
        Dim name As String = GlobalStaffing.Common.ConvertString(R("name"))
        Dim invoice As String = GlobalStaffing.Common.ConvertString(R("invoice"))
        Dim po As String = GlobalStaffing.Common.ConvertString(R("po"))
        Dim transactionSpeed As Integer = GlobalStaffing.Common.ConvertInteger(R("transactionSpeed"))
        Dim ProfileType As Integer = GlobalStaffing.Common.ConvertInteger(R("profileType"))
        If String.IsNullOrEmpty(txID) Then
            If fromCoinCode = toCoinCode AndAlso ProfileType = 1 Then 'Wallet to wallet
                Dim coin As CryptoCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = fromCoinCode)
                If coin IsNot Nothing Then
                    Dim amount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(fromCoinCode, FiatCode, fromAmountFiat).ConfigureAwait(False)
                    Dim t = Await Crypto.SendAsync(fromAddress, PrivateKey, toAddress, coin, amount).ConfigureAwait(False)
                    txID = t.TxID
                    fromAmount = amount
                    toAmount = amount
                    toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(fromCoinCode, FiatCode, amount).ConfigureAwait(False)
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    'pList.Add(New SqlParameter("@createBy", 0))
                    pList.Add(New SqlParameter("@txID", txID))
                    pList.Add(New SqlParameter("@confirmStatus", 4))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    pList.Add(New SqlParameter("@fromAmount", fromAmount))
                    pList.Add(New SqlParameter("@toAmount", toAmount))
                    pList.Add(New SqlParameter("@toAmountFiat", toAmountFiat))
                    Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray).ConfigureAwait(False)
                End If
            Else ' Wallet to binance
                Dim fromCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = fromCoinCode)
                Dim toCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = toCoinCode)
                Dim amount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(fromCoinCode, FiatCode, fromAmountFiat).ConfigureAwait(False)
                Dim result = Await Crypto.Exchange(fromAddress, PrivateKey, toAddress, fromCoin, toCoin, Now.AddDays(7), transactionSpeed, amount).ConfigureAwait(False)
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", id))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                'pList.Add(New SqlParameter("@createBy", 0))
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
        Dim fromAddress As Decimal = GlobalStaffing.Common.ConvertString(R("fromWallet"))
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
        Dim internalInvoiceID As Integer = GlobalStaffing.Common.ConvertInteger(R("internalInvoiceID"))
        Dim name As String = GlobalStaffing.Common.ConvertString(R("name"))
        Dim invoice As String = GlobalStaffing.Common.ConvertString(R("invoice"))
        Dim po As String = GlobalStaffing.Common.ConvertString(R("po"))
        Dim transactionSpeed As Integer = GlobalStaffing.Common.ConvertInteger(R("transactionSpeed"))
        Dim ProfileType As Integer = GlobalStaffing.Common.ConvertInteger(R("profileType"))
        Dim exchangeTicketID As Integer = GlobalStaffing.Common.ConvertInteger(R("exchangeTicketID"))

        If Not String.IsNullOrEmpty(txID) Then
            Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode = fromCoinCode)
            If coin IsNot Nothing Then
                Dim newConfirmStatus As Integer = Await Crypto.GetTransactionStatusAsync(txID, coin)
                If newConfirmStatus <> confirmStatus Then
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    'pList.Add(New SqlParameter("@createBy", 0))
                    pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray)
                End If
            End If
        ElseIf exchangeTicketID > 0 AndAlso confirmDate.AddMinutes(5) < Now Then
            Dim result = Await Crypto.GetExchangeStatusAsync(exchangeTicketID).ConfigureAwait(False)
            Dim newConfirmStatus As Integer = 4
            Dim pList As New List(Of SqlParameter)
            If result.PercentDone = 100 AndAlso result.LeftAmount = 0 AndAlso Not String.IsNullOrEmpty(result.txID) Then
                newConfirmStatus = 2
                pList.Add(New SqlParameter("@toAmount", result.Amount))
                toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(toCoinCode, FiatCode, result.Amount).ConfigureAwait(False)
                pList.Add(New SqlParameter("@toAmountFiat", toAmountFiat))
                pList.Add(New SqlParameter("@txID", result.txID))
            End If
            pList.Add(New SqlParameter("@id", id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            ' pList.Add(New SqlParameter("@createBy", 0))
            pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
            pList.Add(New SqlParameter("@confirmDate", Now))
            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray)
        End If
    End Function

End Class
