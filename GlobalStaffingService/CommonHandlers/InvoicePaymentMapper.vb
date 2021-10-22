
Imports System.Data.SqlClient
Imports GlobalStaffingCrypto

<WorkingPeriod(60)>
Public Class InvoicePaymentMapper
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetInvoiceForProcess", Nothing).ConfigureAwait(False)
            DS.Tables(0).TableName = "Invoice"
            DS.Tables(1).TableName = "Incoming"
            DS.Relations.Add(New DataRelation("Incoming", DS.Tables("Invoice").Columns("id"), DS.Tables("Incoming").Columns("invoiceID")))

            Dim simpleTransfers As New List(Of DataRow)
            Dim convertTransfers As New List(Of DataRow)

            For Each rIncoming As DataRow In DS.Tables("Incoming").Rows
                Dim rInvoice = rIncoming.GetParentRow("Incoming")
                If rIncoming("coinCode") = rInvoice("toCoinCode") AndAlso rIncoming("network") = rInvoice("toNetwork") Then
                    'check blockchain for exact amount
                    simpleTransfers.Add(rIncoming)
                Else
                    'check tokenExchange task
                    convertTransfers.Add(rIncoming)
                End If
            Next

            If convertTransfers.Count > 0 Then
                Dim r As New ExchangeService.GetTaskStatusListRequest With {.TaskIds = convertTransfers.Select(Function(x) CInt(x.GetParentRow("Incoming")("taskID"))).Distinct.ToArray}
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

                        Await GlobalStaffing.DB.ExecuteAsync(CN, "spSaveInvoicePaymentMapping", params.ToArray).ConfigureAwait(False)
                    End If
                Next
            End If

            If simpleTransfers.Count > 0 Then
                For Each rIncoming In simpleTransfers
                    Dim rInvoice = rIncoming.GetParentRow("Incoming")
                    Dim trans As List(Of TransferEvent) = Nothing
                    Dim coins As New List(Of CryptoCoin)
                    coins.Add((Await GetCoinList.ConfigureAwait(False)).FirstOrDefault(Function(x) x.CoinCode = rInvoice("toCoinCode") AndAlso x.Network = rInvoice("toNetwork")))
                    Try
                        trans = Await GlobalStaffingCrypto.Crypto.GetAllTransactionsAsync(New String() {rInvoice("toWallet")}, coins, CDate(rInvoice("taskCreateDate")), 0, getOutgoing:=False).ConfigureAwait(False)

                        If trans IsNot Nothing AndAlso trans.Count > 0 Then
                            For Each T In trans
                                If T.Amount = rIncoming("amount") Then
                                    Dim amountFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.Coin.CoinCode, "USDC", CDec(T.Amount) / CDec(Math.Pow(10, T.Coin.Decimals))).ConfigureAwait(False)

                                    Dim params As New List(Of SqlParameter)
                                    params.Add(New SqlParameter("@invoiceID", rInvoice("id")))
                                    params.Add(New SqlParameter("@toWallet", rInvoice("toWallet")))
                                    params.Add(New SqlParameter("@txID", T.TxID))
                                    params.Add(New SqlParameter("@amountFiat", amountFiat))

                                    Await GlobalStaffing.DB.ExecuteAsync(CN, "spSaveInvoicePaymentMapping", params.ToArray).ConfigureAwait(False)
                                End If
                            Next
                        End If
                    Catch ex As GlobalStaffingCrypto.NodeNotReadyException
                        Return
                    End Try
                Next
            End If

        Catch ex As Exception
            Logger.Log("InvoicePaymentMapper.RunAsync", ex)
        End Try
    End Function
End Class
