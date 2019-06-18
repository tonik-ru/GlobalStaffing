Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffingCrypto

Public Class PendingTransactionHandler
    Inherits HandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@status", 1)}).ConfigureAwait(False)
            If DT.Rows.Count > 0 Then
                Dim tasks = DT.Select.Select(Function(x) ProcessTransaction(x))
                Await Task.WhenAll(tasks).ConfigureAwait(False)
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
        Dim fromAddress As String = GlobalStaffing.Common.ConvertString(R("fromWallet"))
        Dim toAddress As String = GlobalStaffing.Common.ConvertString(R("toWallet"))
        Dim fromCoinCode As String = GlobalStaffing.Common.ConvertString(R("fromCoinCode"))
        Dim toCoinCode As String = GlobalStaffing.Common.ConvertString(R("toCoinCode"))
        Dim fromAmount As String = GlobalStaffing.Common.ConvertDecimal(R("fromAmount"))
        Dim fromAmountFiat As String = GlobalStaffing.Common.ConvertDecimal(R("fromAmountFiat"))
        Dim toAmount As String = GlobalStaffing.Common.ConvertDecimal(R("toAmount"))
        Dim toAmountFiat As String = GlobalStaffing.Common.ConvertDecimal(R("toAmountFiat"))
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


    End Function
End Class
