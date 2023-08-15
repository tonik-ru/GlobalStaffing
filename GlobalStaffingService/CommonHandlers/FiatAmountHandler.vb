Imports System.Data.SqlClient

<WorkingPeriod(300)>
Public Class FiatAmountHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactionsWithBadFiat", Nothing).ConfigureAwait(False)
        Dim lastId As Integer
        Dim pLst As New List(Of SqlParameter)
        For Each R As DataRow In DT.Rows
            pLst = New List(Of SqlParameter)
            Dim createDate = If(R.IsNull("createDate"), GlobalStaffing.Common.ConvertDate(R("createDateParent")), GlobalStaffing.Common.ConvertDate(R("createDate")))
            Dim fromCoinCode = GlobalStaffing.Common.ConvertString(R("fromCoinCode"))
            Dim fromAmount = GlobalStaffing.Common.ConvertDecimal(R("fromAmount"))
            Dim fromAmountFiat = GlobalStaffing.Common.ConvertDecimal(R("fromAmountFiat"))
            Dim toCoinCode = GlobalStaffing.Common.ConvertString(R("toCoinCode"))
            Dim toAmount = GlobalStaffing.Common.ConvertDecimal(R("toAmount"))
            Dim toAmountFiat = GlobalStaffing.Common.ConvertDecimal(R("toAmountFiat"))
            Dim fiatCode = GlobalStaffing.Common.ConvertString(R("FiatCode"))
            If (fromAmountFiat = 0 AndAlso fromAmount > 0) OrElse (Math.Abs(fromAmount - fromAmountFiat) < 0.001 AndAlso
                    Not fromCoinCode.Equals("usdc", StringComparison.InvariantCultureIgnoreCase) AndAlso
                    Not fromCoinCode.Equals("usdt", StringComparison.InvariantCultureIgnoreCase)) Then
                Dim newValue = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(fromCoinCode, fiatCode, fromAmount, createDate).ConfigureAwait(False)
                If newValue <> fromAmountFiat OrElse newValue = 0 Then
                    pLst.Add(New SqlParameter("@fromAmountFiat", newValue))
                End If
            End If
            If (toAmountFiat = 0 AndAlso toAmount > 0) OrElse (Math.Abs(toAmount - toAmountFiat) < 0.001 AndAlso
                    Not toCoinCode.Equals("usdc", StringComparison.InvariantCultureIgnoreCase) AndAlso
                    Not toCoinCode.Equals("usdt", StringComparison.InvariantCultureIgnoreCase)) Then
                Dim newValue = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(toCoinCode, fiatCode, toAmount, createDate).ConfigureAwait(False)
                If newValue <> toAmountFiat OrElse newValue = 0 Then
                    pLst.Add(New SqlParameter("@toAmountFiat", newValue))
                End If
            End If
            If pLst.Count > 0 Then
                pLst.Add(New SqlParameter("@id", R("id")))
                pLst.Add(New SqlParameter("@customerID", R("customerID")))
                pLst.Add(New SqlParameter("@createBy", DBNull.Value))
                Await GlobalStaffing.Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pLst).ConfigureAwait(False)
            End If

            If lastId < R("id") Then
                lastId = R("id")
            End If
        Next

        If lastId > 0 Then
            pLst = New List(Of SqlParameter)
            pLst.Add(New SqlParameter("@id", lastId))
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveFiatCheckLastID", pLst.ToArray).ConfigureAwait(False)
        End If
    End Function
End Class
