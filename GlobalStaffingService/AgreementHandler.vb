
Imports System.Data.SqlClient

<WorkingPeriod(10.0)>
Public Class AgreementHandler
    Inherits HandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@status", 2))
            Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetAgreements", pList.ToArray()).ConfigureAwait(False)
            If dt.Rows.Count > 0 Then
                For Each R As DataRow In dt.Rows
                    Dim result = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(R("exchangeTask")).ConfigureAwait(False)
                    If Not String.IsNullOrEmpty(result.txID) Then
                        pList.Clear()
                        pList.Add(New SqlParameter("@id", R("id")))
                        pList.Add(New SqlParameter("@status", 3))
                        Dim dtA = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", pList.ToArray()).ConfigureAwait(False)
                        GlobalStaffing.SessionBasket.ResetExchangeBalances(apiKey)
                    End If
                Next
            End If

            pList.Clear()

            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@status", 1))
            dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetAgreements", pList.ToArray()).ConfigureAwait(False)
            Dim toCoin = Coins.FirstOrDefault()
            If dt.Rows.Count > 0 Then
                For Each R As DataRow In dt.Rows
                    Dim source = GlobalStaffing.Common.ConvertBoolean(R("source"))
                    Dim amount = GlobalStaffing.Common.ConvertDecimal(R("amount"))
                    Dim amountFiat As Decimal = 0
                    If source Then amountFiat = amount
                    Dim result = Await GlobalStaffingCrypto.Crypto.Transfer(IncomingAddress, toCoin, amountFiat, amount, GlobalStaffingCrypto.ExchangeService.Exchange.Coinbase, apiKey, apiSecretKey, GlobalStaffingCrypto.ExchangeService.ExchangeUrgency.Level1).ConfigureAwait(False)

                    pList.Clear()
                    pList.Add(New SqlParameter("@id", R("id")))
                    pList.Add(New SqlParameter("@exchangeTask", result.TaskID))
                    pList.Add(New SqlParameter("@status", 2))
                    Dim dtA = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", pList.ToArray()).ConfigureAwait(False)
                Next
            End If


        Catch ex As Exception
            Logger.Log("AgreementHandler.RunAsync", ex)
        End Try
    End Function
End Class
