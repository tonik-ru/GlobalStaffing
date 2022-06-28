Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports GlobalStaffingCrypto

Public Class Transactions
    Inherits PageBase

    Public availableFunds As String = ""
    Public walletFunds As String = ""
    Public targetWalletAddress As String = ""
    Public targetWallet As Account
    Public entryWallet As String
    Public qbExists As Boolean = False
    Public isMobile As Boolean = False


    Private Sub Transactions_Load(sender As Object, e As EventArgs) Handles Me.Load

    End Sub


    Private Function CSVReady(Text As String) As String
        If String.IsNullOrEmpty(Text) Then Return """"""
        Return """" & Text.Replace("""", """""").Replace(vbCr, " ").Replace(vbLf, " ") & """"
    End Function

    Private Sub Download(Type As Integer)
        Dim output As New StringBuilder
        Dim filename As String = ""

        Select Case Type
            Case 1 'schedule
                filename = "schedule.csv"

                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                If Request.Params(FindKey("txtScheduleFromDate")) <> "" Then params.Add(New SqlParameter("@fromDt", Request.Params(FindKey("txtScheduleFromDate"))))
                If Request.Params(FindKey("txtScheduleToDate")) <> "" Then params.Add(New SqlParameter("@toDt", Request.Params(FindKey("txtScheduleToDate"))))
                If Request.Params(FindKey("choScheduleProfile")) <> "" Then params.Add(New SqlParameter("@profileID", Request.Params(FindKey("choScheduleProfile"))))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetSchedules", params.ToArray)
                output.AppendLine("Recipient,Type,Next Payment,Amount,Coin,Last Payment")
                For Each R As DataRow In DT.Rows
                    output.AppendLine(
                        CSVReady(SessionBasket.Profiles.Select("id=" & R("destinationProfileID").ToString)(0)("name")) & "," &
                        CSVReady(CType(R("type"), eTransactionType).ToString) & "," &
                        CSVReady(R("nextTransaction")) & "," &
                        CSVReady(R("amount")) & "," &
                        CSVReady(R("coinCode").ToString) & "," &
                        CSVReady(R("lastTransaction").ToString)
                    )
                Next

            Case 2 'transactions
                filename = "transactions.csv"

                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@type", If(cboType.SelectedValue <> "", Request.Params("cboType"), -1)))
                params.Add(New SqlParameter("@walletAddress", targetWalletAddress))
                If Request.Params("txtFromDate") <> "" Then params.Add(New SqlParameter("@fromDt", Request.Params("txtFromDate")))
                If Request.Params("txtToDate") <> "" Then params.Add(New SqlParameter("@toDt", Request.Params("txtToDate")))
                If Request.Params("cboProfile") <> "" Then params.Add(New SqlParameter("@profileID", Request.Params("cboProfile")))
                If Request.Params("cboStatus") <> "" Then params.Add(New SqlParameter("@status", Request.Params("cboStatus")))
                If Request.Params("cboInvoice") <> "" Then params.Add(New SqlParameter("@invoice", Request.Params("cboInvoice")))
                If isMobile Then
                    If Request.Params("txtIDMobile") <> "" Then params.Add(New SqlParameter("@id", Request.Params("txtIDMobile")))
                Else
                    If Request.Params("txtID") <> "" Then params.Add(New SqlParameter("@id", Request.Params("txtID")))
                End If


                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactions", params.ToArray)
                Dim qbPrivate As List(Of DataItem) = SessionBasket.QBcategories(1)
                Dim qbPublic As List(Of DataItem) = SessionBasket.QBcategories(2)

                output.AppendLine("Date,Type,Invoice,PO,Receipient,Descriptor,Agreement,Status,From,To,Coin,Note,QB Public Sync,QB Public,QB Private Sync,QB Private,TxID,FromWallet,ToWallet")
                For Each R As DataRow In DT.Rows
                    Dim publicCat As String = ""
                    Dim privateCat As String = ""
                    If qbPublic IsNot Nothing AndAlso R("publicQBcat").ToString <> "" Then
                        publicCat = qbPublic.FirstOrDefault(Function(x) x.ID = R("publicQBcat").ToString)?.Value
                    End If
                    If qbPrivate IsNot Nothing AndAlso R("privateQBcat").ToString <> "" Then
                        privateCat = qbPrivate.FirstOrDefault(Function(x) x.ID = R("privateQBcat").ToString)?.Value
                    End If
                    output.AppendLine(
                                CSVReady(R("createDate").ToString) & "," &
                                CSVReady(CType(R("type"), eTransactionType).ToString) & "," &
                                CSVReady(R("invoice").ToString) & "," &
                                CSVReady(R("PO").ToString) & "," &
                                CSVReady(R("name").ToString) & "," &
                                CSVReady(R("description").ToString) & "," &
                                CSVReady(R("agreement").ToString) & "," &
                                CSVReady(SessionBasket.TransactionStatuses.FirstOrDefault(Function(x) x.Key = Common.ConvertInteger(R("confirmStatus"))).Value) & "," &
                                CSVReady(Val(R("fromAmountFiat").ToString)) & "," &
                                CSVReady(Val(R("toAmountFiat").ToString)) & "," &
                                CSVReady(R("toAmount").ToString & " " & R("toCoinCode").ToString) & "," &
                                CSVReady(R("notes").ToString) & "," &
                                CSVReady(R("publicInvoiceStatus").ToString) & "," &
                                CSVReady(publicCat) & "," &
                                CSVReady(R("privateInvoiceStatus").ToString) & "," &
                                CSVReady(privateCat) & "," &
                                CSVReady(R("txID").ToString) & "," &
                                CSVReady(R("fromWallet").ToString) & "," &
                                CSVReady(R("toWallet").ToString)
                            )

                Next
        End Select

        Response.Clear()
        If output.Length > 0 Then
            Response.Buffer = True
            Response.AddHeader("Content-Length", output.Length)
            Response.AddHeader("content-disposition", "attachment;filename=" & filename)
            Response.Charset = ""
            Response.ContentType = "text/csv" '"application/text"
            Response.Output.Write(output.ToString)
            Response.Flush()
            Response.End()
        End If
    End Sub

    Private Sub Transactions_Init(sender As Object, e As EventArgs) Handles Me.Init
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If


            entryWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.EntryWallet.Address
            targetWalletAddress = Request.Params("w")
            If targetWalletAddress = "" AndAlso Request.Params(FindKey("hWallet")) <> "" Then
                targetWalletAddress = Request.Params(FindKey("hWallet"))
            End If
            If targetWalletAddress = "" Then targetWalletAddress = entryWallet
            targetWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.Accounts.FirstOrDefault(Function(x) String.Compare(x.Address, targetWalletAddress) = 0)

            If Request.Params("action") <> "" Then
                'ajax logic

                Select Case Request.Params("action")
                    Case "download"
                        Download(Request.Params("type"))
                End Select

                Context.Items("ajaxProcessed") = 1
                Exit Sub
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub
End Class