
Imports System.Data.SqlClient
Imports GlobalStaffingCrypto

<WorkingPeriod(60)>
Public Class InvoicePaymentMapper
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            'Return
            Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetInvoiceForProcess", Nothing).ConfigureAwait(False)
            DS.Tables(0).TableName = "Invoice"
            DS.Tables(1).TableName = "Incoming"
            DS.Tables(2).TableName = "Transaction"
            DS.Relations.Add(New DataRelation("Incoming", DS.Tables("Invoice").Columns("id"), DS.Tables("Incoming").Columns("invoiceID")))
            DS.Relations.Add(New DataRelation("Transaction", DS.Tables("Invoice").Columns("id"), DS.Tables("Transaction").Columns("invoiceID")))

            'through exchange
            Await ProcessTESTasks(DS).ConfigureAwait(False)

            'straight
            For Each rinvoice As DataRow In DS.Tables("Invoice").Rows
                Dim rows = rinvoice.GetChildRows("Transaction")
                If rows.Count = 0 Then
                    Continue For
                End If

                Dim amountFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(rows(0)("toCoinCode"), rinvoice("fiatCode"), rows(0)("toAmount")).ConfigureAwait(False)

                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@invoiceID", rinvoice("id")))
                params.Add(New SqlParameter("@toWallet", rinvoice("toWallet")))
                params.Add(New SqlParameter("@txID", rows(0)("txID")))
                params.Add(New SqlParameter("@amountFiat", amountFiat))

                Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvoicePaymentMapping", params.ToArray).ConfigureAwait(False)

                If DT.Rows(0)("foundID") > 0 AndAlso rinvoice("emailAddress").ToString <> "" Then
                    Dim themeURL = rinvoice("url").ToString
                    Dim theme = Global.GlobalStaffing.SessionBasket.CurrentTheme(themeURL)
                    theme.SendEmail(rinvoice("emailAddress").ToString, "Payment Received", $"<p>We successfully received payment in the amount of {FormatCurrency(amountFiat)}.</p>Thank you for your business", "")
                End If
            Next

        Catch ex As Exception
            Logger.Log("InvoicePaymentMapper.RunAsync", ex)
        End Try
    End Function

    Private Async Function ProcessTESTasks(DS As DataSet) As Task
        Dim taskIDs = DS.Tables("Invoice").Select.Select(Function(x) CInt(x("taskID"))).Distinct.ToArray
        If Not taskIDs.Any() Then Return

        Dim r As New ExchangeService.GetTaskStatusListRequest With {.TaskIds = taskIDs}
        Dim client As New ExchangeService.TokensExchangeServiceClient()
        Dim rr = Await client.GetExchangeTaskStatusesAsync(r).ConfigureAwait(False)
        For Each result In rr.Result
            If result.State = ExchangeService.ExchangeTaskState.Completed Then
                Dim rInvoice = DS.Tables(0).Select("taskID=" & result.ExchangeTaskId)(0)

                Dim coin = (Await GetCoinList.ConfigureAwait(False)).FirstOrDefault(Function(x) x.CoinCode = rInvoice("toCoinCode") AndAlso x.Network = rInvoice("toNetwork"))
                Dim amountFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(coin.CoinCode, "USDC", result.Withdrawals(0).Amount).ConfigureAwait(False)

                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@invoiceID", rInvoice("id")))
                params.Add(New SqlParameter("@toWallet", rInvoice("toWallet")))
                params.Add(New SqlParameter("@txID", result.Withdrawals(0).TxId))
                params.Add(New SqlParameter("@amountFiat", amountFiat))

                Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvoicePaymentMapping", params.ToArray).ConfigureAwait(False)

                If DT.Rows(0)("foundID") > 0 AndAlso rInvoice("emailAddress").ToString <> "" Then
                    Dim themeURL = rInvoice("url").ToString
                    Dim theme = Global.GlobalStaffing.SessionBasket.CurrentTheme(themeURL)
                    theme.SendEmail(rInvoice("emailAddress").ToString, $"Payment Confirmation. Invoice: {rInvoice("accountingDocId")}", $"<p>Thank you for submitting a payment of {FormatCurrency(amountFiat)}.</p><p>We appreciate your business and thank you for being a loyal customer of {rInvoice("fromCompany").ToString}.</p><p>Sincerely,<br/>{rInvoice("fromCompany").ToString} Team</p>", "")
                End If
            End If
        Next
    End Function
End Class
