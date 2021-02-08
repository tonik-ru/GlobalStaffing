Public Class Billing
    Inherits PageBase

    Public AllowUsers As Boolean = False
    Public AllowCustomerProfile As Boolean = False
    Public AllowNotifications As Boolean = False

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Request.QueryString("date") <> "" Then
                Download()
                Exit Sub
            End If

            Dim U As User = SessionBasket.CurrentVisitor.User
            AllowUsers = SessionBasket.CurrentVisitor?.ActiveCustomer?.Permission?.AllowUsers OrElse U.SuperUser
            AllowNotifications = SessionBasket.CurrentVisitor.ActiveCustomer?.MasterUserID = U.ID OrElse U.SuperUser
            AllowCustomerProfile = SessionBasket.CurrentVisitor.ActiveCustomer?.MasterUserID = U.ID OrElse U.SuperUser


            If Not Page.IsPostBack Then
                Dim bal As DataItem = SessionBasket.AvailableFeeFunds(SessionBasket.CurrentVisitor.ActiveCustomer.ID)
                Dim balance As Decimal = bal.Value
                Dim formattedBalance As String
                If balance >= 0 Then
                    formattedBalance = FormatCurrency(balance)
                Else
                    formattedBalance = "<span style='color:red'> -" & FormatCurrency(Math.Abs(balance)) & "</span>"
                End If
                If Val(bal.Value2) > 0 Then
                    phBalance.Visible = True
                    lblAvailBalance.Text = FormatCurrency(balance - Val(bal.Value2))
                    lblPendingBalance.Text = FormatCurrency(Val(bal.Value2))
                Else
                    phBalance.Visible = False
                End If

                lblCurrentBalance.Text = formattedBalance

                Dim C = SessionBasket.CurrentVisitor.ActiveCustomer

                cboAutoReplenish.Items.Add(New ListItem(GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Off"), "0"))
                For Each x In New Integer() {5, 10, 20, 50, 100}
                    cboAutoReplenish.Items.Add(New ListItem(FormatCurrency(x), x))
                    If x = C.feeReplenishAmount Then
                        cboAutoReplenish.SelectedValue = x.ToString
                    End If
                Next

                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactionFees", New SqlClient.SqlParameter() {
                                                            New SqlClient.SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID),
                                                            New SqlClient.SqlParameter("@fromDt", Today.AddMonths(-10))})

                Dim html As New StringBuilder
                html.Append("<table class='styled cell-valignMiddle tlf modv2 collapsible noAction'>
                    <thead><tr>
                        <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Date") & "</th>
                        <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "ID") & "</th>
                        <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & "</th>
                        <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Recipient") & "</th>
                        <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Amount") & "</th>
                        <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Fee") & "</th>
                        </tr>
                        </thead>")
                Dim count As Integer = 0
                If DT.Rows.Count = 0 Then
                    html.Append("<tr><td colspan=5>" & LabelMgr.GetText(LabelMgr.eType.Label, "No records were found") & "</td></tr>")
                Else
                    For Each R As DataRow In DT.Rows
                        count += 1
                        If count > 40 Then
                            Exit For
                        End If
                        Dim type As String = CType(R("type"), eTransactionType).ToString
                        Dim amount As String
                        Dim name As String
                        Dim transactionAmount As String


                        If R("amount") > 0 Then
                            amount = "<b>" & FormatCurrency(R("amount")) & "</b>"
                            type = LabelMgr.GetText(LabelMgr.eType.Label, "Credit")
                            name = LabelMgr.GetText(LabelMgr.eType.Label, "Fee Replenishment")
                            transactionAmount = ""
                        ElseIf R("type") = 9 AndAlso Val(R("fromAmountFiat").ToString) = 0 Then
                            amount = FormatCurrency(R("amount"))
                            type = LabelMgr.GetText(LabelMgr.eType.Label, "Archive")
                            name = R("description").ToString
                            transactionAmount = ""
                        Else
                            amount = FormatCurrency(R("amount"))
                            If R("Type") <> 9 AndAlso R("toWallet").ToString <> "" AndAlso R("toWallet").ToString.StartsWith("card:") = False AndAlso R("toWallet").ToString.StartsWith("DebitCard:") = False Then
                                type &= " ( " & Right(R("toWallet"), 4) & " )"
                            End If

                            name = R("name").ToString & If(R("description").ToString <> "", " <span class='muted smaller'>" & R("description").ToString & "</span>", "")
                            transactionAmount = FormatCurrency(Val(R("fromAmountFiat").ToString))

                            amount = "<a href='#' onclick='feeDetails(" & R("transactionID") & ")'>" & amount & "</a>"
                        End If

                        html.Append("<tr onclick='feeDetails(this, " & R("transactionID") & ")'>
                        <td>" & CDate(R("createDate")).ToShortDateString & "</td>
                        <td Class=""d-none d-lg-table-cell"">" & R("transactionID") & "</td>
                        <td Class=""d-none d-lg-table-cell"">" & type & "</td>
                        <td Class=""d-none d-lg-table-cell"">" & name & "</td>
                        <td>" & transactionAmount & "</td>
                        <td>" & amount & "</td>
                    </tr>")
                    Next
                End If
                html.Append("</table>")

                phTransactions.Controls.Add(New LiteralControl(html.ToString))

                html.Clear()
                html.Append("<table class='cell-valignMiddle noAction'>
                    <tr>
                        <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & "</th>
                        <th>Fee</th>
                    </tr>
                    <tr>
                        <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Base Transaction Fee") & "</td>
                        <td>" & C.ExchangeFee & "%</td>
                    </tr>
                    <tr>
                        <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Wallet To Wallet in same currency") & "</td>
                        <td>" & FeeDescription(C.feeWalletType, C.feeWallet, C.feeWalletMin, C.feeWalletMax) & "</td>
                    </tr>
                    <tr>
                        <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Other Exchange Operations") & "</td>
                        <td>" & FeeDescription(C.feeExchangeType, C.feeExchange, C.feeExchangeMin, C.feeExchangeMax) & "</td>
                    </tr>
                    <tr>
                        <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Anonymous") & "</td>
                        <td>" & FeeDescription(C.feeAnonymousType, C.feeAnonymous, C.feeAnonymousMin, C.feeAnonymousMax) & "</td>
                    </tr>
                    <tr>
                        <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Debit / Gift Cards") & "</td>
                        <td>" & FeeDescription(C.feeCardType, C.feeCard, 0, 0) & "</td>
                    </tr>
                    <tr>
                        <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "FIAT Withdrawal Coinbase") & "</td>
                        <td>" & FeeDescription(C.feeWithdrawCBType, C.feeWithdrawCB, C.feeWithdrawCBMin, C.feeWithdrawCBMax) & "</td>
                    </tr>
                    <tr>
                        <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "FIAT Withdrawal SendWyre (USD)") & "</td>
                        <td>" & FeeDescription(C.feeWithdrawSWusdcType, C.feeWithdrawSWusdc, C.feeWithdrawSWusdcMin, C.feeWithdrawSWusdcMax) & "</td>
                    </tr>
                    <tr>
                        <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "FIAT Withdrawal SendWyre (USD)") & "</td>
                        <td>" & FeeDescription(C.feeWithdrawSWothType, C.feeWithdrawSWoth, C.feeWithdrawSWothMin, C.feeWithdrawSWothMax) & "</td>
                    </tr>
                    </table>
                ")
                phFees.Controls.Add(New LiteralControl(html.ToString))
            End If

        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Function FeeDescription(Type As eFeeType, Amount As Decimal, Min As Decimal, Max As Decimal) As String
        Dim output As String = ""
        Select Case Type
            Case eFeeType.None
                output = LabelMgr.GetText(LabelMgr.eType.Label, "Gas Price")
            Case eFeeType.Free
                output = LabelMgr.GetText(LabelMgr.eType.Label, "Free")
            Case eFeeType.GlossBased
                output = Amount & LabelMgr.GetText(LabelMgr.eType.Label, "% from transaction amount")
            Case eFeeType.Flat
                output = FormatCurrency(Amount) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "per transaction")
            Case eFeeType.CostBased
                output = LabelMgr.GetText(LabelMgr.eType.Label, "Blockchain cost")
        End Select
        If Min > 0 AndAlso Max > 0 Then
            output &= " " & LabelMgr.GetText(LabelMgr.eType.Label, "with minimum of") & " " & FormatCurrency(Min) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "and capped at") & " " & FormatCurrency(Max)
        ElseIf Min > 0 Then
            output &= " " & LabelMgr.GetText(LabelMgr.eType.Label, "with minimum of") & " " & FormatCurrency(Min)
        ElseIf Max > 0 Then
            output &= " " & LabelMgr.GetText(LabelMgr.eType.Label, "with cap of") & " " & FormatCurrency(Max)
        End If

        Return output
    End Function

    Private Sub Download()
        Dim parts As String() = Split(HttpUtility.UrlDecode(Request.QueryString("Date")), "-")
        Dim fromDt As DateTime
        Dim toDt As DateTime

        If DateTime.TryParse(parts(0), fromDt) = False OrElse DateTime.TryParse(parts(1), toDt) = False Then
            Response.Write("Invalid Date Range")
            Response.End()
            Exit Sub
        End If

        Dim output As New StringBuilder
        Dim filename As String = ""

        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactionFees", New SqlClient.SqlParameter() {
                                                            New SqlClient.SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID),
                                                            New SqlClient.SqlParameter("@fromDt", fromDt),
                                                            New SqlClient.SqlParameter("@toDt", toDt.AddDays(1))})


        filename = "transactions.csv"
        output.AppendLine("Date,Type,Recipient,Transaction Amount,Fee,ID")

        For Each R As DataRow In DT.Rows
            Dim type As String = CType(R("type"), eTransactionType).ToString
            Dim amount As String
            Dim name As String
            Dim transactionAmount As String

            If R("amount") > 0 Then
                amount = R("amount")
                type = "Credit"
                name = "Fee Replenishment"
                transactionAmount = ""
            Else
                amount = R("amount")
                If R("Type") <> 9 AndAlso R("toWallet").ToString <> "" AndAlso R("toWallet").ToString.StartsWith("card:") = False AndAlso R("toWallet").ToString.StartsWith("DebitCard:") = False Then
                    type &= " ( " & Right(R("toWallet"), 4) & " )"
                End If
                name = R("name").ToString & If(R("description").ToString <> "", " <span class='muted smaller'>" & R("description").ToString & "</span>", "")
                transactionAmount = FormatCurrency(Val(R("fromAmountFiat").ToString))
            End If

            output.AppendLine(
                CSVReady(CDate(R("createDate")).ToShortDateString) & "," &
                CSVReady(type) & "," &
                CSVReady(name) & "," &
                CSVReady(transactionAmount) & "," &
                CSVReady(amount) & "," &
                CSVReady(R("transactionid"))
            )
        Next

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

    Private Function CSVReady(Text As String) As String
        Return """" & Text.Replace("""", """""").Replace(vbCr, " ").Replace(vbLf, " ") & """"
    End Function
End Class