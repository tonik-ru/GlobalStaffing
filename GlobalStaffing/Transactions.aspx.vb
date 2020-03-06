Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports GlobalStaffingCrypto

Public Class Transactions
    Inherits PageBase

    Public availableFunds As String = ""
    Public walletFunds As String = ""
    Public targetWalletAddress As String = ""
    Public targetWallet As Account


    Private Sub Transactions_Load(sender As Object, e As EventArgs) Handles Me.Load
        Try
            If Context.Items("ajaxProcessed") = 1 Then
                Exit Sub
            End If

            Dim html As New StringBuilder
            For Each X As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
                Select Case X.Type
                    Case eAccountType.StorageWallet, eAccountType.IncomeWallet
                        html.Append("<option " & If(targetWalletAddress = X.Address, " selected ", "") & " value='" & X.Address & "'>" & X.DisplayName & "&nbsp;&nbsp;&nbsp;&nbsp;{ " & X.TypeName & " }</Option>")
                End Select
            Next
            divAccounts.Controls.Add(New LiteralControl(html.ToString))

            availableFunds = FormatCurrency(SessionBasket.AvailableFunds(targetWalletAddress, targetWallet.CoinCode))

            If targetWallet.Type = eAccountType.IncomeWallet Then
                Dim inWallet As String = FormatCurrency(SessionBasket.ExchangeBalances().FirstOrDefault(Function(x) x.ID = "usdcWallet" & targetWalletAddress)?.Value)
                walletFunds = "<a href='https://etherscan.io/address/" & targetWalletAddress & "' target='_blank'><span style='color:#767c8c' >" & inWallet & "</span></a>"
                lnkMissingRecords.Visible = availableFunds <> inWallet
            Else
                lnkMissingRecords.Visible = False
            End If
            Master.ClearErrors()


            Dim DT As DataTable = Nothing

            If IsPostBack = False Then
                cboProfile.Items.Add(New ListItem("< any >", ""))
                choScheduleProfile.Items.Add(New ListItem("< any >", ""))
                For Each R As DataRow In SessionBasket.Profiles.Rows
                    cboProfile.Items.Add(New ListItem(R("name") & If(R("description").ToString <> "", " (" & R("description").ToString & ")", ""), R("id")))
                    choScheduleProfile.Items.Add(New ListItem(R("name") & If(R("description").ToString <> "", " (" & R("description").ToString & ")", ""), R("id")))
                Next

                cboType.Items.Add(New ListItem("< any >", ""))
                For Each type As KeyValuePair(Of Integer, String) In SessionBasket.TransactionTypes.Where(Function(x) x.Key > 0).ToList
                    cboType.Items.Add(New ListItem(type.Value, type.Key))
                Next

                cboStatus.Items.Add(New ListItem("< any >", ""))
                For Each type As KeyValuePair(Of Byte, String) In SessionBasket.TransactionStatuses
                    cboStatus.Items.Add(New ListItem(type.Value, type.Key))
                Next

                cboInvoice.Items.Add(New ListItem("< any >", ""))
                cboInvoice.Items.Add(New ListItem("Attached All", "1"))
                cboInvoice.Items.Add(New ListItem("Attached Internal", "2"))
                cboInvoice.Items.Add(New ListItem("Attached Public", "3"))
                cboInvoice.Items.Add(New ListItem("Attached Private", "4"))
                cboInvoice.Items.Add(New ListItem("Pending Internal", "5"))
                cboInvoice.Items.Add(New ListItem("Pending Public", "6"))
                cboInvoice.Items.Add(New ListItem("Pending Private", "7"))

                txtFromDate.Text = Today.AddDays(-3)

                hTabActive.Value = "Debit"
                hWallet.Value = targetWalletAddress
                hAccount.Value = Request.Params("aid")
            End If

            hAction.Value = ""
            hActionValue.Value = ""
            hTransactionID.Value = ""
            hInvoiceType.Value = ""
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try

    End Sub

    Private Function SaveInvoice() As List(Of DataItem)
        Dim invoice As New Invoice
        Dim errors As New List(Of DataItem)

        Dim startTotal As Decimal = Val(Request.Params("hAmount"))
        Dim type As eInvoiceType = Val(Request.Params("hType"))
        Dim transactionID As Integer = Val(Request.Params("hTransaction"))

        Dim ID As Integer = type

        invoice.ID = Request.Params(FindKey("hInvoiceID" & ID))
        invoice.Memo = Request.Params(FindKey("txtMemo" & ID))
        invoice.ExchangeFee = Request.Params(FindKey("txtExchange" & ID))
        invoice.NetworkFee = Request.Params(FindKey("txtNetword" & ID))
        invoice.Discount = Request.Params(FindKey("txtDiscount" & ID))
        invoice.Shipping = Request.Params(FindKey("txtShipping" & ID))
        invoice.Tax = Request.Params(FindKey("txtTax" & ID))

        invoice.Items = New List(Of InvoiceItem)
        For i As Integer = 1 To Request.Params(FindKey("hrows" & ID))
            Dim newItem As New InvoiceItem
            newItem.Item = Request.Params(FindKey("txtItemName" & ID & "." & i))

            If newItem.Item = "" Then
                Continue For
            End If

            newItem.Price = Request.Params(FindKey("txtItemPrice" & ID & "." & i))
            newItem.Qty = Request.Params(FindKey("txtItemQty" & ID & "." & i))
            newItem.Description = Request.Params(FindKey("txtItemNote" & ID & "." & i))

            invoice.Items.Add(newItem)
        Next


        If startTotal = invoice.Total Then
            invoice.Save(CN, type, transactionID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)

            Return Nothing
        Else
            errors.Add(New DataItem With {.ID = "txtItemPrice1.1", .Value = "Invoice Amount should equal Transfer Amount (" & FormatCurrency(startTotal) & ")"})

            Return errors
        End If
    End Function

    Private Function CSVReady(Text As String) As String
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
                        CSVReady(SessionBasket.TransactionTypes.FirstOrDefault(Function(x) x.Key = R("Type").ToString).Value) & "," &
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
                If Request.Params("txtID") <> "" Then params.Add(New SqlParameter("@id", Request.Params("txtID")))


                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactions", params.ToArray)
                Dim qbPrivate As List(Of DataItem) = SessionBasket.QBcategories(1)
                Dim qbPublic As List(Of DataItem) = SessionBasket.QBcategories(2)

                output.AppendLine("Date,Type,Invoice,PO,Receipient,Status,From,To,Coin,Note,QB Public Sync,QB Public,QB Private Sync,QB Private,TxID")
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
                                CSVReady(SessionBasket.TransactionTypes.FirstOrDefault(Function(x) x.Key = R("Type")).Value) & "," &
                                CSVReady(R("invoice").ToString) & "," &
                                CSVReady(R("PO").ToString) & "," &
                                CSVReady(R("name").ToString) & "," &
                                CSVReady(SessionBasket.TransactionStatuses.FirstOrDefault(Function(x) x.Key = Common.ConvertInteger(R("confirmStatus"))).Value) & "," &
                                CSVReady(Val(R("fromAmountFiat").ToString)) & "," &
                                CSVReady(Val(R("toAmountFiat").ToString)) & "," &
                                CSVReady(R("toAmount").ToString & " " & R("toCoinCode").ToString) & "," &
                                CSVReady(R("notes").ToString) & "," &
                                CSVReady(R("publicInvoiceStatus").ToString) & "," &
                                CSVReady(publicCat) & "," &
                                CSVReady(R("privateInvoiceStatus").ToString) & "," &
                                CSVReady(privateCat) & "," &
                                CSVReady(R("txID").ToString)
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

    Private Function Search() As String
        Dim html As New StringBuilder
        Dim totalMoney As Decimal
        Dim totalMoney2 As Decimal
        Dim totalTransactions As Integer
        Dim pendingRefund As Decimal

        Try
            pendingRefund = SessionBasket.PendingRefunds.FirstOrDefault(Function(x) x.Key = SessionBasket.CurrentVisitor.ActiveCustomer.RefundWallet).Value
        Catch
        End Try


        html.AppendLine("<div class='trans_resultsHead'>")
        html.Append("<div class='trans_resLine left'><span><span class='muted'>Transactions</span> ~totalTransactions~</span></div>")
        Select Case Request.Params("type")
            Case 1 'schedule 
                html.Append("<div class='trans_resLine left'><span><span class='muted'>Total</span> ~totalMoney~</span></div>")
            Case 2 'transactions
                html.Append("<div class='trans_resLine left'><span><span class='muted'>Credits</span> ~totalCredits~</span></div><div class='trans_resLine left'><span><span class='muted'>Debits</span> ~totalDebits~</span><span></div>")
                html.Append("<div class='trans_resLine left'><span><span class='muted'>Pending Refund</span>" & FormatCurrency(pendingRefund) & "</span></div>")
        End Select
        html.Append("<div class='trans_resLine right'><a href=""javascript:void(download('" & Request.Params("type") & "'))"" class='btn btn-secondary btn-sm black wire downloadCSV'>Download</a></div>")
        html.AppendLine("</div>")

        Select Case Request.Params("type")
            Case 1 'schedule
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                If Request.Params(FindKey("txtScheduleFromDate")) <> "" Then params.Add(New SqlParameter("@fromDt", Request.Params(FindKey("txtScheduleFromDate"))))
                If Request.Params(FindKey("txtScheduleToDate")) <> "" Then params.Add(New SqlParameter("@toDt", Request.Params(FindKey("txtScheduleToDate"))))
                If Request.Params(FindKey("choScheduleProfile")) <> "" Then params.Add(New SqlParameter("@profileID", Request.Params(FindKey("choScheduleProfile"))))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetSchedules", params.ToArray)

                html.Append(
                    "    <Table Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th Class=""d-none d-sm-table-cell"">Receipient</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Type</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Next Payment</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Amount</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Coin</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Last Payment</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")


                For Each R As DataRow In DT.Rows
                    Dim Profile As DataRow = SessionBasket.Profiles.Select("id=" & R("destinationProfileID").ToString)(0)
                    Dim receipient As String
                    If Profile("description").ToString <> "" Then
                        receipient = Profile("name") & "<br/><span class='muted smaller'>" & Left(Profile("description").ToString & "</span>", 20)
                    Else
                        receipient = Profile("name")
                    End If
                    html.Append("<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">" &
                    "                <td>" & receipient & "</td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell"">" & SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = R("Type").ToString).Value & "</td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell"">" & R("nextTransaction") & "</td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell nowrap"">" & R("amount") & "</td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell"">" & R("coinCode") & "</td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell"">" & R("lastTransaction") & "</td>" &
                    "                <td Class=""action"">" &
                    "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                            <div class='gs_cmw animated fadeIn animated-fast'>
                                                <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                                <a href=""javascript:void(0)"" class='gs_cm_item text-danger' onclick=""gridRowRemove(this, " & R("id") & ")"">Remove</a>
                                            </div>
                                         </div>" &
                    "                </td>" &
                    "           </tr>")

                    totalTransactions += 1
                    totalMoney += R("amount")
                Next

                html.Append(
                    "        </tbody>" &
                    "    </table>")

                Return "<div Class='grid_regular borderRadius shadow-normal'>" &
                html.ToString.Replace("~totalTransactions~", totalTransactions).Replace("~totalMoney~", FormatCurrency(totalMoney)) &
                "</div>"

            Case 2 'transactions
                Dim U As UserPermission = SessionBasket.CurrentVisitor.ActiveCustomer.Permission

                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@type", If(Request.Params(FindKey("cboType")) <> "", Request.Params(FindKey("cboType")), -1)))
                params.Add(New SqlParameter("@walletAddress", targetWalletAddress))
                If Request.Params(FindKey("txtFromDate")) <> "" Then params.Add(New SqlParameter("@fromDt", Request.Params(FindKey("txtFromDate"))))
                If Request.Params(FindKey("txtToDate")) <> "" Then params.Add(New SqlParameter("@toDt", Request.Params(FindKey("txtToDate"))))
                If Request.Params(FindKey("cboProfile")) <> "" Then params.Add(New SqlParameter("@profileID", Request.Params(FindKey("cboProfile"))))
                If Request.Params(FindKey("cboStatus")) <> "" Then params.Add(New SqlParameter("@status", Request.Params(FindKey("cboStatus"))))
                If Request.Params(FindKey("cboInvoice")) <> "" Then params.Add(New SqlParameter("@invoice", Request.Params(FindKey("cboInvoice"))))
                If Request.Params(FindKey("txtID")) <> "" Then params.Add(New SqlParameter("@id", Request.Params(FindKey("txtID"))))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactions", params.ToArray)

                If DT.Rows.Count = 0 Then
                    html.Append(
                        "    <Table Class=""cell-valignMiddle"">
                                <thead>
                                <tbody>
                                    <th>No records were found</th>
                                </tbody>
                            </table>")
                Else
                    html.Append(
                        "    <Table Class=""cell-valignMiddle"">" &
                        "        <thead>" &
                        "            <th Class=""d-none d-sm-table-cell"">Date</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">Type</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">Invoice</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">PO</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">Recipient</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">Status</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">Sent</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">Received</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">Fees</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">Coin</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">Balance</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">Note</th>" &
                        "            <th Class=""action""></th>" &
                        "        </thead>" &
                        "        <tbody>")


                    For Each R As DataRow In DT.Rows
                        Dim status As String

                        Dim inputNeeded As Boolean = False
                        Dim inputResetNeeded As Boolean = False

                        If Common.ConvertInteger(R("confirmStatus")) <> 3 Then 'not cancelled
                            inputNeeded = R("profileType") = 4 AndAlso Val(R("exchangePauseReason").ToString) <> 0 AndAlso R("withdrawInvoiceID").ToString = ""
                            inputResetNeeded = R("profileType") = 4 AndAlso Val(R("exchangePauseReason").ToString) <> 0 AndAlso R("withdrawInvoiceID").ToString <> "" AndAlso R("lastError").ToString <> ""
                        End If

                        If CDate(R("createDate")) > Now Then
                            status = "Scheduled - " & Common.DateText(CDate(R("createDate")), 2)
                            inputNeeded = True
                        ElseIf inputNeeded Then
                            status = "<a href='javascript:void(0)' class='trans_statusLnk' onclick='transStatusPop(" & R("id") & "," & R("exchangeTicketID") & ")' style=""display:block;"">Enter Bitpay URL</a>"
                        ElseIf (Common.ConvertInteger(R("confirmStatus")) = 4 _
                                    OrElse Common.ConvertInteger(R("confirmStatus")) = 5 _
                                     OrElse Common.ConvertInteger(R("confirmStatus")) = 6 _
                                      OrElse Common.ConvertInteger(R("confirmStatus")) = 7) AndAlso R("exchangeState").ToString <> "" Then 'processing
                            status = SessionBasket.ProcessingState(Val(R("exchangeState").ToString))
                        Else
                            status = SessionBasket.TransactionStatuses.FirstOrDefault(Function(x) x.Key = Common.ConvertInteger(R("confirmStatus"))).Value
                        End If
                        If inputNeeded OrElse inputResetNeeded Then
                            status &= "<a href='javascript:void(0)' class='trans_statusLnk' onclick='transStatusCancel(" & R("exchangeTicketID") & ")' style=""display:block;"">Cancel Invoice</a>"
                        End If
                        If inputResetNeeded Then '
                            status &= "<a href='javascript:void(0)' class='trans_statusLnk' onclick='transStatusReset(" & R("id") & ")' style=""display:block;"">Reset Invoice</a>"
                        End If
                        If R("lastError").ToString <> "" Then
                            status &= "<span class='gridErrorSymb' data-tooltip='" & Left(R("lastError").ToString, 200) & "'><svg class='icon-exclamation-triangle'><use xlink:href='/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span>"
                        End If


                        If Common.ConvertInteger(R("confirmStatus")) = 2 Then 'complete
                            If R("publicInvoiceStatus").ToString = "error" OrElse R("salesInvoiceStatus").ToString = "error" OrElse R("privateInvoiceStatus").ToString = "error" Then
                                status &= "<span class='gridErrorSymb' data-tooltip='QBO Sync Error'><svg class='icon-exclamation-triangle'><use xlink:href='/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span>"
                            ElseIf R("withdrawBankName").ToString <> "" AndAlso R("type") <> 8 Then
                                status &= "<span class='icon-exclamation-triangle' style='height:13px' data-tooltip='" & R("withdrawBankName").ToString & "'><svg class='icon-exclamation-triangle' style='height:13px' ><use xlink:href='/content/icons/icons.svg#icon-usd'></use></svg></span>"
                            ElseIf R("profileType") = 4 Then 'wallet / bitpay
                                If R("exchangeData").ToString <> "" Then
                                    status &= "<a href='javascript:void(0)' class='copyClipSmall' onclick='copyTextToClipboard(this,""" & R("exchangeData").ToString & """)'><svg class='icon-files'><use xlink:href='/content/icons/icons.svg#icon-files'></use></svg>Card To Clipoard</a>"
                                End If
                            End If
                        End If

                        Dim ExchangeID As ExchangeService.Exchange = Common.ConvertInteger(R("withdrawExchangeID"))
                        Dim openSendWyre As String = ""

                        If inputNeeded = False AndAlso Val(R("timeToComplete").ToString) > 0 Then
                            Select Case Common.ConvertInteger(R("confirmStatus"))
                                Case 2, 3  'cancelled complete
                                Case Else
                                    If Val(R("exchangeState").ToString) = GlobalStaffingCrypto.ExchangeTaskState.WithdrawalToBankCreated Then
                                        Dim span As New TimeSpan(Now.Ticks)
                                        span = span.Subtract(New TimeSpan(CDate(R("createDate")).Ticks))
                                        If span.TotalDays >= 1 Then
                                            status &= "<br/>Started:" & Math.Floor(span.TotalDays) & " days " & Math.Floor(span.TotalHours - Math.Floor(span.TotalDays) * 24) & " hr ago"
                                        ElseIf span.TotalHours >= 1 Then
                                            status &= "<br/>Started:" & Math.Floor(span.TotalHours) & " hr " & Math.Floor(span.TotalMinutes - Math.Floor(span.TotalHours) * 60) & " min ago"
                                        ElseIf span.TotalMinutes >= 0 Then
                                            status &= "<br/>Started:" & Math.Floor(span.TotalMinutes) & " min"
                                        Else
                                            status &= "<br/>Just started"
                                        End If
                                    Else
                                        Dim span As New TimeSpan(CLng(R("timeToComplete").ToString))
                                        Dim d As DateTime = CDate(R("createDate")).Add(span)
                                        span = d.Subtract(Now)
                                        If span.TotalDays >= 1 Then
                                            status &= "<br/>ETA:" & Math.Floor(span.TotalDays) & " days " & Math.Floor(span.TotalHours - Math.Floor(span.TotalDays) * 24) & " hours"
                                        ElseIf span.TotalHours >= 1 Then
                                            status &= "<br/>ETA:" & Math.Floor(span.TotalHours) & " hours " & Math.Floor(span.TotalMinutes - Math.Floor(span.TotalHours) * 60) & " minutes"
                                        ElseIf span.TotalMinutes >= 0 Then
                                            status &= "<br/>ETA:" & Math.Floor(span.TotalMinutes) & " minutes"
                                        Else
                                            status &= "<br/>ETA: EXPIRED"
                                        End If
                                    End If

                                    If (ExchangeID = ExchangeService.Exchange.SendWyre OrElse ExchangeID = ExchangeService.Exchange.SendWyreExternal) Then
                                        openSendWyre = R("exchangeTicketID").ToString
                                    End If
                            End Select
                        End If

                        Dim type As String = SessionBasket.TransactionTypes.FirstOrDefault(Function(x) x.Key = R("Type")).Value
                        If R("Type") <> 9 AndAlso R("toWallet").ToString <> "" AndAlso R("toWallet").ToString.StartsWith("card:") = False AndAlso R("toWallet").ToString.StartsWith("DebitCard:") = False Then
                            type &= "<br/>( " & Right(R("toWallet"), 4) & " )"
                        End If

                        Dim HasPublicInvoice As Boolean = SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice
                        html.Append("<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">" &
                        "                <td>" & CDate(R("createDate")).ToShortDateString & "<br/>" & CDate(R("createDate")).ToShortTimeString & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell"">" & type & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell"">" & R("invoice").ToString & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell"">" & R("PO").ToString & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell"">" & R("name").ToString & If(R("description").ToString <> "", "<br/><span class='muted smaller'>" & R("description").ToString & "</span>", "") & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell"">" & status & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell nowrap"">" & FormatCurrency(Val(R("fromAmountFiat").ToString)) & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell nowrap"">" & FormatCurrency(Val(R("subTotal").ToString)) & "</td>" &
                        "                <td Class=""d-none d-lg-table-cell nowrap"">T: " & FormatCurrency(Val(R("networkFee").ToString)) & "<br/>E: " & FormatCurrency(Math.Floor(Val(R("exchangeFee").ToString) / 100 * Val(R("subTotal").ToString) * 100) / 100) & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell nowrap"">" & Math.Floor(Val(R("toAmount").ToString) * 10000) / 10000 & " " & R("toCoinCode").ToString & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell tdTransBalance"">" & FormatCurrency(Val(R("runningBalance").ToString)) & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell tdTransNote"">" & R("notes").ToString & "</td>" &
                        "                <td Class=""action"">" &
                        "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                            <div class='gs_cmw animated fadeIn animated-fast'>
                                                <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                                <a href = ""javascript:void(0)"" class='gs_cm_item' onclick='editNote(""" & R("notes").ToString.Replace("'", "\'").Replace("""", "\""") & """, " & R("ID") & ", this)'>Edit Note</a>" &
                        If(U.AllowInvoices, "<hr/><a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""showInvoice(1," & Val(R("externalPrivateInvoiceID").ToString) & "," & R("fromAmountFiat") & ", " & R("ID") & ", this)"">Receipt" & If(HasPublicInvoice, " (private)", "") & "</a>", "") &
                        If(U.AllowInvoices AndAlso HasPublicInvoice, "<a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""showInvoice(2," & Val(R("externalPublicInvoiceID").ToString) & "," & R("fromAmountFiat") & ", " & R("ID") & ", this)"">Receipt" & If(HasPublicInvoice, " (public)", "") & "</a>", "") &
                        If(U.AllowInvoices AndAlso HasPublicInvoice, "<a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""showInvoice(3," & Val(R("externalSalesInvoiceID").ToString) & "," & R("fromAmountFiat") & ", " & R("ID") & ", this)"">Sales Invoice</a>", "") &
                        If(U.AllowInternalInvoices, "<a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""showInvoice(4," & Val(R("internalInvoiceID").ToString) & "," & R("fromAmountFiat") & ", " & R("ID") & ", this)"">Internal Invoice</a>", "") &
                        "                            <hr/>" &
                        If(R("txID").ToString <> "", "<a class='gs_cm_item' href = """ & If(R("toCoinCode").ToString = "BTC", "https://www.blockchain.com/btc/tx/", "https://etherscan.io/tx/") & R("txID").ToString & """ target=""_blank"">Transaction Details</a>", "") &
                        "                            <a class='gs_cm_item' href = 'https://etherscan.io/address/" & R("fromWallet") & "' target='_blank'>Source Wallet</a>" &
                        If((R("toCoinCode").ToString = "BTC" OrElse R("toCoinCode").ToString = "ETH") AndAlso R("toWallet").ToString.StartsWith("card:") = False AndAlso R("toWallet").ToString.StartsWith("DebitCard:") = False, " <a class='gs_cm_item' href = '" & If(R("toCoinCode").ToString.ToLower = "btc", "https://www.blockchain.com/btc/address/", "https://etherscan.io/address/") & R("toWallet") & "' target='_blank'>Destination Wallet</a>", "") &
                        If(openSendWyre <> "", "     <a class='gs_cm_item' href = ""javascript:void(0)"" onclick='transferStatus(""" & openSendWyre & """, " & R("ID") & ", this)'>SendWyre Status</a>", "") &
                        "                            <hr/>" &
                        If(R("exchangeTicketID").ToString <> "", "<a class='gs_cm_item'>Exchange ID: " & R("exchangeTicketID") & "</a>", "") &
                        If(R("createByName").ToString <> "", "<a class='gs_cm_item'>Created by: " & R("createByName").ToString & "</a>", "") &
                        "                       </div>
                                         </div>" &
                        "                </td>" &
                        "           </tr>")

                        totalTransactions += 1
                        If R("Type") = 1 Then
                            totalMoney += If(R.IsNull("toAmountFiat"), 0D, R("toAmountFiat"))
                        Else
                            totalMoney2 += If(R.IsNull("toAmountFiat"), 0D, R("toAmountFiat"))
                        End If
                    Next

                    html.Append(
                          "        </tbody>" &
                          "    </table>")
                End If



                Return "<div Class='grid_regular borderRadius shadow-normal'>" &
                html.ToString.Replace("~totalTransactions~", totalTransactions).Replace("~totalCredits~", FormatCurrency(totalMoney)).Replace("~totalDebits~", FormatCurrency(totalMoney2)) &
                "</div>"
            Case Else
                Return ""
        End Select
    End Function

    Function BankTransaction(account As Account) As String
        Dim fromDate As DateTime
        Dim toDate As DateTime
        If DateTime.TryParse(Request.Params(FindKey("txtFromDate")), fromDate) = False Then
            fromDate = Today.AddMonths(-1)
        End If
        If DateTime.TryParse(Request.Params(FindKey("txtToDate")), toDate) = False Then
            toDate = Today
        End If

        Dim app As CustomerApp = SessionBasket.Apps.Select("id = " & account.AppID).Select(Function(x) New CustomerApp(x))(0)
        Dim Plaid As PlaidToken = SessionBasket.Plaids.Tables(0).Select("id = " & app.plaidID).Select(Function(x) New PlaidToken(x, Nothing))(0)

        Dim client As New PlaidApiClient.ApiClient(GlobalStaffing.PlaidTokenController.PlaidEnv, GlobalStaffing.PlaidTokenController.client_id, GlobalStaffing.PlaidTokenController.Secret, GlobalStaffing.PlaidTokenController.PLAID_PUBLIC_KEY)
        Dim res As PlaidApiClient.Models.ListTransactionsResponse = client.ListTransactions(Plaid.accessToken, fromDate, toDate)

        Dim html As New StringBuilder
        If res.Transactions.Count = 0 Then
            html.Append(
                        "    <Table Class=""cell-valignMiddle"">
                                <thead>
                                <tbody>
                                    <th>No records were found</th>
                                </tbody>
                            </table>")
        Else
            html.Append(
                    "    <Table Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th Class=""d-none d-sm-table-cell"">Date</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Type</th>" &
                    "            <th Class=""d-none d-lg-table-cell"">Description</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Amount</th>" &
                    "        </thead>" &
                    "        <tbody>")

            For Each x As PlaidApiClient.Models.Transaction In res.Transactions
                Dim dt As DateTime = x.Date
                Dim type As String = If(Val(x.Amount) > 0, "Debit", "Credit")
                Dim amount As String = FormatCurrency(Math.Abs(Val(x.Amount)))
                If x.Amount < 0 Then
                    amount = "<span class='text-primary'>" & amount & "</span>"
                End If
                html.Append("<tr Class=""gridRow"">" &
                    "                <td>" & dt.ToShortDateString & "</td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell"">" & type & "</td>" &
                    "                <td Class=""d-none d-lg-table-cell"">" & x.Name & "<br/><span class='muted'>" & Join(x.Category.ToArray, " / ") & "</span></td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell"">" & amount & "</td>" &
                    "           </tr>")
            Next

            html.Append(
         "        </tbody>" &
         "    </table>")
        End If

        Return "<div Class='grid_regular borderRadius shadow-normal'>" &
            html.ToString &
            "</div>"
    End Function
    Function DebitCardTransaction(account As Account) As String
        Dim fromDate As DateTime
        Dim toDate As DateTime
        If DateTime.TryParse(Request.Params(FindKey("txtFromDate")), fromDate) = False Then
            fromDate = Today.AddMonths(-1)
        End If
        If DateTime.TryParse(Request.Params(FindKey("txtToDate")), toDate) = False Then
            toDate = Today
        End If

        Dim app As CustomerApp = SessionBasket.Apps.Select("id = " & account.AppID).Select(Function(x) New CustomerApp(x))(0)
        Dim ec As New ExchangeService.TokensExchangeServiceClient()
        Dim res As ExchangeService.GetTransactionHistoryResponse = ec.GetBitPayCardTransactionHistory(New ExchangeService.GetBitPayCardTransactionHistoryRequest _
                                                                With {.Id = app.cardExternalID,
                                                                        .RawData = app.apiKey,
                                                                        .StartDate = fromDate,
                                                                        .EndDate = toDate})

        Dim html As New StringBuilder

        If res.Data.TransactionList.Count = 0 Then
            html.Append(
                        "    <Table Class=""cell-valignMiddle"">
                                <thead>
                                <tbody>
                                    <th>No records were found</th>
                                </tbody>
                            </table>")
        Else
            html.Append(
                    "    <Table Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th Class=""d-none d-sm-table-cell"">Date</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Type</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Status</th>" &
                    "            <th Class=""d-none d-lg-table-cell"">Description</th>" &
                    "            <th Class=""d-none d-lg-table-cell"">Marchant</th>" &
                    "            <th Class=""d-none d-lg-table-cell"">Amount</th>" &
                    "        </thead>" &
                    "        <tbody>")

            For Each x As ExchangeService.TransactionInfo1 In res.Data.TransactionList
                Dim dt As DateTime = x.Timestamp.DateTime.AddHours(3)
                Dim type As String = If(Val(x.Amount) < 0, "Debit", "Credit")
                Dim amount As String = FormatCurrency(Math.Abs(Val(x.Amount)))
                Dim status As String = x.Status
                If x.Amount > 0 Then
                    amount = "<span class='text-primary'>" & amount & "</span>"
                End If
                If status = "PENDING" Then
                    status = "<span class='muted'>" & status & "</span>"
                End If
                html.Append("<tr Class=""gridRow " & If(x.Status = "PENDING", "pending", "") & """>" &
                    "                <td>" & dt.ToShortDateString & "<br/>" & dt.ToShortTimeString & "</td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell"">" & type & "</td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell"">" & status & "</td>" &
                    "                <td Class=""d-none d-lg-table-cell"">" & x.Description(0) & "</td>" &
                    "                <td Class=""d-none d-lg-table-cell"">" & x.Merchant.Name & "<br/><span class='muted'>" & x.Merchant.City & " " & x.Merchant.State & "</span></td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell"" style='font-weight:600'>" & amount & "</td>" &
                    "           </tr>")
            Next
            html.Append(
             "        </tbody>" &
             "    </table>")
        End If

        Return "<div Class='grid_regular w_recenttbl borderRadius shadow-normal'>" &
            html.ToString &
            "</div>"
    End Function

    Private Function GetMissingTransactions() As String
        Dim fromDt As DateTime = Now.AddMonths(-1)
        Dim toDt As DateTime = Now
        Dim html As New StringBuilder

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@fromDt", fromDt))
        params.Add(New SqlParameter("@toDt", toDt))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactionsForAudit", params.ToArray)

        Dim coin As DataItem = SessionBasket.CurrentVisitor.ActiveCustomer.Coins.FirstOrDefault(Function(x) x.Key = "USDC").Value
        Dim coins As New List(Of GlobalStaffingCrypto.CryptoCoin)
        coins.Add(New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = coin.ID, .ContractAddress = coin.Value3, .Decimals = If(coin.Value2 = "", -1, CDec(coin.Value2))})

        Dim Events As List(Of GlobalStaffingCrypto.TransferEvent) = Nothing
        Events = GlobalStaffingCrypto.Crypto.GetTransactionHistoryAsync(targetWalletAddress, coins, fromDt.Date, toDt.AddDays(1).Date).GetAwaiter().GetResult()


        html.Append(
                    "    <Table Class=""cell-valignMiddle dTable"">" &
                    "        <thead>" &
                    "            <th Class=""d-none d-sm-table-cell"">Date</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Amount</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">To</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">TxID</th>" &
                    "            <th Class=""action"">Profile</th>" &
                    "        </thead>" &
                    "        <tbody>")

        Dim profiles As String = "<option value=''>Choose Profile To Import</option>" &
            Join(SessionBasket.Profiles.Select("active=1").Select(Function(x)
                                                                      Dim desc As String = Left(x("description").ToString, 25)
                                                                      If desc = "" Then
                                                                          desc = SessionBasket.ProfileTypes.FirstOrDefault(Function(z) z.Key = x("type")).Value
                                                                      End If

                                                                      Return "<option value='" & x("id") & "'>" & x("name") & " (" & desc & ")</option>"
                                                                  End Function).ToArray, " ")
        Dim counter As Integer = 0
        For Each ev In Events
            If ev.From.Equals(targetWalletAddress, StringComparison.OrdinalIgnoreCase) Then
                Dim rows As DataRow() = DT.Select("txID = '" & ev.TxID & "'")
                If rows.Count = 0 Then
                    rows = DT.Select("networkTxId = '" & ev.TxID & "'")

                    If rows.Count = 0 Then
                        counter += 1
                        Dim amount As Decimal = ev.Amount / CDec(Math.Pow(10, coins(0).Decimals))
                        html.Append("<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">" &
                        "                <td>" & ev.BlockDate & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell"">" & amount & " " & ev.Coin.CoinCode & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell nowrap""><a target='_blank' href='https://etherscan.io/address/" & ev.To & "'>" & Left(ev.To, 4) & "..." & Right(ev.To, 4) & "</a></td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell nowrap""><a target='_blank' href='https://etherscan.io/tx/" & ev.TxID & "'>" & Left(ev.TxID, 4) & "..." & Right(ev.TxID, 4) & "</a></td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell nowrap""><input type='hidden' name='hMapping" & counter & "' id='hMapping" & counter & "' value='" & ev.TxID & "~" & amount & "~" & ev.From & "~" & ev.BlockDate & "'/><select name='cboMapping" & counter & "' id='cboMapping" & counter & "' class='form-control'>" & profiles & "</select></td>" &
                        "           </tr>")
                    End If
                End If
            End If
        Next

        html.Append(
                      "        </tbody>" &
                      "    </table>")

        Return html.ToString
    End Function

    Private Function MapMissingTransactions()
        Dim keys As String() = Request.Params.AllKeys.Where(Function(x) x.StartsWith("cboMapping")).ToArray
        For Each key As String In keys
            If Request.Params(key) <> "" Then
                Dim parts As String() = Split(Request.Params(key.Replace("cbo", "h")), "~")

                Dim plist = New List(Of SqlParameter)
                plist.Add(New SqlParameter("@id", -1))
                plist.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                plist.Add(New SqlParameter("@fromWallet", targetWalletAddress))
                plist.Add(New SqlParameter("@toWallet", parts(2)))
                plist.Add(New SqlParameter("@fromCoinCode", "USDC"))
                plist.Add(New SqlParameter("@toCoinCode", "USDC"))
                plist.Add(New SqlParameter("@fromAmount", parts(1)))
                plist.Add(New SqlParameter("@toAmount", parts(1)))
                plist.Add(New SqlParameter("@fromAmountFiat", parts(1)))
                plist.Add(New SqlParameter("@toAmountFiat", parts(1)))
                plist.Add(New SqlParameter("@txID", parts(0)))
                plist.Add(New SqlParameter("@type", 5))
                plist.Add(New SqlParameter("@confirmStatus", 2))
                plist.Add(New SqlParameter("@confirmDate", Now))
                plist.Add(New SqlParameter("@destinationProfileID", Request.Params(key)))
                plist.Add(New SqlParameter("@createBy", DBNull.Value))
                DB.ExecuteDT(CN, "spSaveTransaction", plist.ToArray())
            End If
        Next

        Return True
    End Function

    Private Sub Transactions_Init(sender As Object, e As EventArgs) Handles Me.Init
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If


            Dim entryWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.EntryWallet.Address
            targetWalletAddress = Request.Params("w")
            If targetWalletAddress = "" AndAlso Request.Params(FindKey("hWallet")) <> "" Then
                targetWalletAddress = Request.Params(FindKey("hWallet"))
            End If
            If targetWalletAddress = "" Then targetWalletAddress = entryWallet
            targetWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.Accounts.FirstOrDefault(Function(x) String.Compare(x.Address, targetWalletAddress) = 0)

            If Request.Params("action") <> "" Then
                'ajax logic

                Select Case Request.Params("action")
                    Case "search"
                        Dim html As String = ""
                        If Request.Params(FindKey("hAccount")) <> "" Then
                            Dim account As Account = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = Request.Params(FindKey("hAccount")))
                            If account.Type = eAccountType.DebitCard Then
                                html = DebitCardTransaction(account)
                            ElseIf account.Type = eAccountType.Bank Then
                                Try
                                    html = BankTransaction(account)
                                Catch ex As Exception
                                    If ex.ToString.Contains("PRODUCT_NOT_READY") Then
                                        Master.ShowError("Connection with your bank being prepared.  Please try again in few min")
                                    Else
                                        Throw
                                    End If
                                End Try
                            End If
                        Else
                            html = Search()
                        End If
                        Controls.Clear()
                        Response.Clear()
                        Response.Write(html)
                    Case "renderInvoice"
                        Controls.Clear()
                        Response.Clear()
                        Dim DS As DataSet = Invoice.LoadData(CN, SessionBasket.CurrentVisitor?.ActiveCustomer?.ID, Request.Params("id")).GetAwaiter().GetResult()
                        If DS IsNot Nothing Then
                            Dim inv As New Invoice
                            Response.Write(inv.RenderPDF(DS.Tables(0).Rows(0), Request.PhysicalApplicationPath, False))
                        Else
                            Response.Write("Invoice was not found.  ID: " & Request.Params("id"))
                        End If
                        ' Dim invoice As New Invoice
                        'Invoice.Load(CN, Request.Params("id"), 0)
                        'If invoice.Items Is Nothing Then
                        'Invoice.Items = New List(Of InvoiceItem)
                        'Invoice.Items.Add(New InvoiceItem)
                        'End If
                        'Response.Write("<input type='hidden' name='hExchangeFee' id='hExchangeFee' value='" & Invoice.ExchangeFee & "'>")
                        'Response.Write("<input type='hidden' name='hNetworkFee' id='hNetworkFee' value='" & invoice.NetworkFee & "'>")
                        'Response.Write(Invoice.RenderHTML(Request.Params("type"), 0))
                    Case "savenote"
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", Request.Params(FindKey("hTransactionID"))))
                        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                        params.Add(New SqlParameter("@notes", Request.Params(FindKey("hActionValue"))))
                        params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))


                        DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)

                        Controls.Clear()
                        Response.Clear()
                    Case "saveInvoice"
                        Dim errors As List(Of DataItem) = SaveInvoice()

                        Controls.Clear()
                        Response.Clear()
                        If errors IsNot Nothing Then
                            Dim js As New JavaScriptSerializer()
                            js.RecursionLimit = 500
                            Response.Write(js.Serialize(errors))
                            Response.StatusCode = 300
                        End If
                    Case "download"
                        Download(Request.Params("type"))
                    Case "invoiceID"
                        GlobalStaffingCrypto.Crypto.ResumeExchange(Request.Params("ticketID"), Request.Params("inputID")).GetAwaiter().GetResult()

                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", Request.Params("tID")))
                        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                        params.Add(New SqlParameter("@withdrawInvoiceID", Request.Params("inputID")))
                        params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                        params.Add(New SqlParameter("@exchangePauseReason", 0))

                        DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)

                        Controls.Clear()
                        Response.Clear()
                    Case "resetInvoiceID"
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", Request.Params("tID")))
                        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                        params.Add(New SqlParameter("@withdrawInvoiceID", ""))
                        params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))

                        DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)

                        Controls.Clear()
                        Response.Clear()
                    Case "cancelInvoiceID"
                        Controls.Clear()
                        Response.Clear()
                        Dim ec As New ExchangeService.TokensExchangeServiceClient()
                        ec.CancelTask(Request.Params("ticketID"))
                    Case "missingTransactions"
                        Controls.Clear()
                        Response.Clear()
                        Response.Write(GetMissingTransactions)
                    Case "mapMissingTransactions"
                        Controls.Clear()
                        Response.Clear()

                        MapMissingTransactions()
                    Case "transferStatus"
                        Controls.Clear()
                        Response.Clear()

                        If String.IsNullOrEmpty(Request.Params("transferID")) Then
                            Throw New Exception("ID is required")
                        End If

                        Dim ec As New ExchangeService.TokensExchangeServiceClient()
                        Dim status = ec.GetExchangeTaskStatus(Request.Params("transferID"))
                        Dim ID As String = status.WithdrawalToBank.ExchangeWithdrawId

                        If String.IsNullOrEmpty(ID) Then
                            Throw New Exception("ID was not available")
                        End If

                        Response.Write("https://dash.sendwyre.com/track/" & ID)
                End Select

                Context.Items("ajaxProcessed") = 1
                Exit Sub
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub
End Class