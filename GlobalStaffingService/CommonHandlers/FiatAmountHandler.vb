Imports System.Data.SqlClient

<WorkingPeriod(900)>
Public Class FiatAmountHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Dim DT = Await GlobalStaffing.DB.ExecuteTextDTAsync(CN,
"select t.*, c.FiatCode, tp.createDate createDateParent
From transactions t
	inner join customer c on t.customerID=c.id
	left join transactions tp on t.parentTransactionID = tp.id
where t.id>73000 AND t.fromAmount >= 0 and (((abs(t.fromamount-t.fromamountfiat)<0.001 and t.fromcoincode!='usdc' and t.fromCoinCode !='usdt' and t.fromAmount >0 and t.fromCoinCode !='bbwcr' and t.fromCoinCode !='bbwcp' AND t.fromAmountFiat > 0) or
	(t.toCoinCode !='usdc' and t.toCoinCode !='usdt' and t.toCoinCode !='bbwcr' and t.toCoinCode !='bbwcp' and  abs(t.toAmount-t.toAmountFiat)<0.001) and t.toAmount >0  AND t.toAmountFiat > 0) or 
	(t.fromAmountFiat is null and t.fromCoinCode !='usdc') or
	(t.toAmountFiat is null and t.toCoinCode !='usdc') or
	(t.fromAmountFiat =0 and t.fromAmount >0 and t.fromCoinCode not in ('USDC','USDT') and (t.fromCoinCode <>'TRX' or t.fromAmount >0.0001)) or
	(t.toAmountFiat =0 and t.toAmount >0 and t.fromCoinCode not in ('USDC','USDT') and (t.toCoinCode <>'TRX' or t.toAmount >0.0001)))",
    Nothing).ConfigureAwait(False)

        For Each R As DataRow In DT.Rows
            Dim pLst As New List(Of SqlParameter)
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
                Dim newValue = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(fromCoinCode, fiatCode, fromAmount, createDate).ConfigureAwait(False), 2)
                If newValue <> fromAmountFiat OrElse newValue = 0 Then
                    pLst.Add(New SqlParameter("@fromAmountFiat", newValue))
                End If
            End If
            If (toAmountFiat = 0 AndAlso toAmount > 0) OrElse (Math.Abs(toAmount - toAmountFiat) < 0.001 AndAlso
                    Not toCoinCode.Equals("usdc", StringComparison.InvariantCultureIgnoreCase) AndAlso
                    Not toCoinCode.Equals("usdt", StringComparison.InvariantCultureIgnoreCase)) Then
                Dim newValue = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(toCoinCode, fiatCode, toAmount, createDate).ConfigureAwait(False), 2)
                If newValue <> toAmountFiat OrElse newValue = 0 Then
                    pLst.Add(New SqlParameter("@toAmountFiat", newValue))
                End If
            End If
            If pLst.Count > 0 Then
                pLst.Add(New SqlParameter("@id", R("id")))
                pLst.Add(New SqlParameter("@customerID", R("customerID")))
                pLst.Add(New SqlParameter("@createBy", DBNull.Value))
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pLst.ToArray).ConfigureAwait(False)
            End If
        Next
    End Function
End Class
