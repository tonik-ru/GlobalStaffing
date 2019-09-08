Imports System.Data.SqlClient

Public Class reportfile
    Inherits PageBase

    Private Function CSVReady(Text As String) As String
        Return """" & Text.Replace("""", """""").Replace(vbCr, " ").Replace(vbLf, " ") & """"
    End Function

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            Dim fromDt As DateTime
            Dim toDt As DateTime
            Dim filename As String

            Response.Clear()

            If Request.QueryString("a") <> "1cUE6kjEzD4nTOL8qyw1Rwrv7rv9yjVdYVcGpCFDZ" Then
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
            Dim DT As DataTable = DB.ExecuteDT(CN, "spAccountingReport", params.ToArray)

            output.AppendLine("Date,Type,Invoice,Sender,Sender Wallet,Profile,Receipient,Receipient Wallet,From,To,Fees,Note,TxID,Agreement,Agreement Name")

            For Each R As DataRow In DT.Rows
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

            If output.Length > 0 Then
                Response.Buffer = True
                Response.AddHeader("Content-Length", output.Length)
                Response.AddHeader("content-disposition", "attachment;filename=" & filename)
                Response.Charset = ""
                Response.ContentType = "text/csv" '"application/text"
                Response.Output.Write(output.ToString)
                Response.Flush()
                Response.End()
            Else
                Response.Write("nothing to show")
            End If

        Catch ex As Exception
            Response.Write("ERROR")
        End Try

    End Sub

End Class