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
        Dim ProfileType As Integer = 1 ' get from datarow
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
                    pList.Add(New SqlParameter("@createBy", 0))
                    pList.Add(New SqlParameter("@txID", txID))
                    pList.Add(New SqlParameter("@confirmStatus", 4))
                    Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray)
                End If
            Else ' Wallet to binance

            End If
        End If

    End Function

    Private Async Function CheckProcessingStatusTransaction(r As DataRow) As Task
        Dim id As Integer = GlobalStaffing.Common.ConvertInteger(r("id"))
        Dim ScheduleID As Integer = GlobalStaffing.Common.ConvertInteger(r("scheduleID"))
        Dim ParentTxID As Integer = GlobalStaffing.Common.ConvertInteger(r("parentTransactionID"))
        Dim profileID As Integer = GlobalStaffing.Common.ConvertInteger(r("destinationProfileID"))
        Dim fromAddress As Decimal = GlobalStaffing.Common.ConvertString(r("fromWallet"))
        Dim toAddress As String = GlobalStaffing.Common.ConvertString(r("toWallet"))
        Dim fromCoinCode As String = GlobalStaffing.Common.ConvertString(r("fromCoinCode"))
        Dim toCoinCode As String = GlobalStaffing.Common.ConvertString(r("toCoinCode"))
        Dim fromAmount As Decimal = GlobalStaffing.Common.ConvertDecimal(r("fromAmount"))
        Dim fromAmountFiat As Decimal = GlobalStaffing.Common.ConvertDecimal(r("fromAmountFiat"))
        Dim toAmount As Decimal = GlobalStaffing.Common.ConvertDecimal(r("toAmount"))
        Dim toAmountFiat As Decimal = GlobalStaffing.Common.ConvertDecimal(r("toAmountFiat"))
        Dim txID As String = GlobalStaffing.Common.ConvertString(r("txID"))
        Dim confirmStatus As Integer = GlobalStaffing.Common.ConvertInteger(r("confirmStatus"))
        Dim confirmDate As Date = GlobalStaffing.Common.ConvertDate(r("confirmDate"))
        Dim type As Integer = GlobalStaffing.Common.ConvertInteger(r("type"))
        Dim createDate As Date = GlobalStaffing.Common.ConvertDate(r("createDate"))
        Dim notes As String = GlobalStaffing.Common.ConvertString(r("notes"))
        Dim externalPrivateInvoiceID As Integer = GlobalStaffing.Common.ConvertInteger(r("externalPrivateInvoiceID"))
        Dim externalPublicInvoiceID As Integer = GlobalStaffing.Common.ConvertInteger(r("externalPublicInvoiceID"))
        Dim internalInvoiceID As Integer = GlobalStaffing.Common.ConvertInteger(r("internalInvoiceID"))
        Dim name As String = GlobalStaffing.Common.ConvertString(r("name"))
        Dim invoice As String = GlobalStaffing.Common.ConvertString(r("invoice"))
        Dim po As String = GlobalStaffing.Common.ConvertString(r("po"))
        Dim transactionSpeed As Integer = GlobalStaffing.Common.ConvertInteger(r("transactionSpeed"))
        Dim ProfileType As Integer = 1 ' get from datarow

        If Not String.IsNullOrEmpty(txID) Then
            Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode = fromCoinCode)
            If coin IsNot Nothing Then
                Dim newConfirmStatus As Integer = Await Crypto.GetTransactionStatusAsync(txID, coin)
                If newConfirmStatus <> confirmStatus Then
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@createBy", 0))
                    pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                    Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray)
                End If
            End If
        End If
    End Function

End Class
