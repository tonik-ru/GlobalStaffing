Imports System.Data.SqlClient

Public Class reportfile
    Inherits PageBase

    Private Function CSVReady(Text As String) As String
        If String.IsNullOrEmpty(Text) Then
            Return """" & """"
        Else
            Return """" & Text.Replace("""", """""").Replace(vbCr, " ").Replace(vbLf, " ") & """"
        End If
    End Function

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            Response.Clear()
            Response.ClearHeaders()
            Response.ClearContent()
            Response.Write("data locked")
            Response.End()

            Dim fromDt As DateTime
            Dim toDt As DateTime
            Dim filename As String

            Response.Clear()
            Response.ClearHeaders()
            Response.ClearContent()

            If Request.QueryString("a") <> "1cUE6kjEzD4nTOL8qyw1Rwrv7rv9yjVdYVcGpCFDZ" AndAlso Request.QueryString("a") <> "0cUE6kjEzD4nTOL8qyw1Rwrv7rv9yjVdYVcGpCFDZ" Then
                Response.Write("something wrong")
                Exit Sub
            End If
            If DateTime.TryParse(Request.QueryString("fd"), fromDt) = False Then
                Response.Write("something wrong")
                Exit Sub
            End If
            If DateTime.TryParse(Request.QueryString("td"), toDt) = False Then
                Response.Write("something wrong")
                Exit Sub
            End If

            filename = "transactions.csv"
            Dim output As New StringBuilder
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@fromDt", fromDt))
            params.Add(New SqlParameter("@toDt", toDt))

            If Request.QueryString("a") = "0cUE6kjEzD4nTOL8qyw1Rwrv7rv9yjVdYVcGpCFDZ" Then
                params.Add(New SqlParameter("@reportID", 2))
                Dim DS As DataSet = DB.ExecuteDS(CN, "spAccountingReport", params.ToArray)
                ReportDifferences(output, DS, fromDt, toDt)
            Else
                params.Add(New SqlParameter("@reportID", 1))
                Dim DS As DataSet = DB.ExecuteDS(CN, "spAccountingReport", params.ToArray)
                output.AppendLine("Date,Type,Invoice,Sender,Sender Wallet,Profile,Receipient,Receipient Wallet,From,To,Fees,Note,TxID,Agreement,Agreement Name")

                For Each R As DataRow In DS.Tables(0).Rows
                    output.AppendLine(
                    CSVReady(R("createDate").ToString) & "," &
                    CSVReady(R("type").ToString) & "," &
                    CSVReady(R("invoice").ToString) & "," &
                    CSVReady(R("client").ToString) & "," &
                    CSVReady(R("fromWallet").ToString) & "," &
                    CSVReady(R("profile").ToString) & "," &
                    CSVReady(R("receipient").ToString) & "," &
                    CSVReady(R("toWallet").ToString) & "," &
                    CSVReady(R("fromAmount").ToString) & "," &
                    CSVReady(R("toAmount").ToString) & "," &
                    CSVReady(R("fees").ToString) & "," &
                    CSVReady(R("notes").ToString) & "," &
                    CSVReady(R("txID").ToString) & "," &
                    CSVReady(R("agreement").ToString) & "," &
                    CSVReady(R("filename").ToString)
                )
                Next
            End If

            If output.Length > 0 Then
                Response.Buffer = True
                Response.AddHeader("Content-Length", output.Length)
                Response.AddHeader("content-disposition", "attachment; filename=" & filename)
                Response.AddHeader("Pragma", "public")
                Response.Charset = ""
                Response.ContentType = "text/csv" '"application/text"
                Response.Output.Write(output.ToString)
                Response.Flush()
                HttpContext.Current.ApplicationInstance.CompleteRequest()
            Else
                Response.Write("nothing to show")
            End If

        Catch ex As Exception
            Response.Write(ex.ToString)
            Response.Write("ERROR")
        End Try

    End Sub

    Private Sub ReportDifferences(output As StringBuilder, DS As DataSet, fromDt As Date, toDt As Date)
        Dim entryWallet As String = DS.Tables(1).Rows(0)("entryWallet").ToString
        Dim coins = DS.Tables(2).Select.Select(Function(Row) New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals"))), .Network = Row("network").ToString}).ToList()
        Dim Events As List(Of GlobalStaffingCrypto.TransferEvent) = Nothing
        If fromDt <= toDt Then
            Events = GlobalStaffingCrypto.Crypto.GetTransactionHistoryAsync(entryWallet, coins, fromDt.Date, toDt.AddDays(1).Date).GetAwaiter().GetResult()
        Else
            Events = GlobalStaffingCrypto.Crypto.GetTransactionHistoryAsync(entryWallet, coins, toDt.Date, fromDt.AddDays(1).Date).GetAwaiter().GetResult()
        End If

        output.AppendLine("Date,Type,Invoice,Sender,Sender Wallet,Profile,Receipient,Receipient Wallet,From,To,Amount,Fees,Note,Block,TxID,matched TxID,possible TxID,Agreement,Agreement Name")

        For Each R As DataRow In DS.Tables(0).Select
            Dim txID As String = R("txID").ToString
            Dim ev = Events.FirstOrDefault(Function(x) x.TxID = txID)
            Dim dt As Date = Common.ConvertDate(R("createDate"))
            Dim fromAmount = Math.Abs(Common.ConvertDecimal(R("fromAmount")))
            Dim matchDT = TimeZoneInfo.ConvertTimeToUtc(dt).AddMinutes(15)
            Dim possibleDT = TimeZoneInfo.ConvertTimeToUtc(dt).AddHours(2)
            If ev Is Nothing Then
                Dim matches = Events.Where(Function(x) (x.Amount / CDec(Math.Pow(10, x.Coin.Decimals))) = fromAmount AndAlso matchDT >= x.BlockDate)
                If matches.Count = 1 Then
                    ev = matches.First
                End If
            End If
            Dim possible = String.Join(" ", Events.Where(Function(x) Not x.Equals(ev) AndAlso x.Coin IsNot Nothing AndAlso (x.Amount / CDec(Math.Pow(10, x.Coin.Decimals))) = fromAmount AndAlso possibleDT >= x.BlockDate).Select(Function(y) y.TxID))
            output.AppendLine(
                    CSVReady(R("createDate").ToString) & " ," &
                    CSVReady(R("type").ToString) & " ," &
                    CSVReady(R("invoice").ToString) & " ," &
                    CSVReady(R("client").ToString) & " ," &
                    CSVReady(R("fromWallet").ToString) & " ," &
                    CSVReady(R("profile").ToString) & " ," &
                    CSVReady(R("receipient").ToString) & " ," &
                    CSVReady(R("toWallet").ToString) & " ," &
                    CSVReady(R("fromAmount").ToString) & " ," &
                    CSVReady(R("toAmount").ToString) & " ," &
                    CSVReady(If(ev Is Nothing, "", (ev.Amount / CDec(Math.Pow(10, ev.Coin.Decimals))).ToString)) & " ," &
                    CSVReady(R("fees").ToString) & " ," &
                    CSVReady(R("notes").ToString) & " ," &
                    CSVReady(ev?.BlockNumber.ToString) & " ," &
                    CSVReady(R("txID").ToString) & " ," &
                    CSVReady(ev?.TxID) & " ," &
                    CSVReady(possible) & " ," &
                    CSVReady(R("agreement").ToString) & " ," &
                    CSVReady(R("filename").ToString)
                )
            Events.Remove(ev)
        Next

        For Each ev In Events
            If ev.Amount = 0 Then Continue For
            output.AppendLine(
                     " ," &
                    " ," &
                    " ," &
                    " ," &
                    CSVReady(ev.From) & " ," &
                    " ," &
                    " ," &
                    CSVReady(ev.To) & " ," &
                    CSVReady((ev.Amount / CDec(Math.Pow(10, ev.Coin.Decimals))).ToString) & " ," &
                    CSVReady((ev.Amount / CDec(Math.Pow(10, ev.Coin.Decimals))).ToString) & " ," &
                    CSVReady((ev.Amount / CDec(Math.Pow(10, ev.Coin.Decimals))).ToString) & " ," &
                    " ," &
                    " ," &
                    CSVReady(ev.BlockNumber.ToString) & " ," &
                    CSVReady(ev.TxID) & " ," &
                    CSVReady(ev.TxID) & " ," &
                    " ," &
                    " ,"
                )
        Next

    End Sub
End Class