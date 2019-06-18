Imports System.Data.SqlClient

Public Class Transactions
    Inherits PageBase

    Private Sub Transactions_Load(sender As Object, e As EventArgs) Handles Me.Load
        Try
            'ajax logic
            Select Case Request.Params("action")
                Case "renderInvoice"
                    Dim invoice As New Invoice
                    invoice.Load(CN, Request.Params("id"), 0)
                    Response.Clear()
                    Response.Write(invoice.RenderHTML(Request.Params("type")))
                    Response.End()
                    Exit Sub
            End Select


            Master.ClearErrors()

            Dim DT As DataTable = Nothing
            If IsPostBack Then
                DT = SessionBasket.LastTransactionReport
            End If

            If IsPostBack = False Then
                cboProfile.Items.Add(New ListItem("< any >", ""))
                choScheduleProfile.Items.Add(New ListItem("< any >", ""))
                For Each R As DataRow In SessionBasket.Profiles.Rows
                    cboProfile.Items.Add(New ListItem(R("name"), R("id")))
                    choScheduleProfile.Items.Add(New ListItem(R("name"), R("id")))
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


                hTabActive.Value = "Schedule"

                SessionBasket.LastTransactionReport = Nothing


            Else
                Select Case hAction.Value
                    Case "note"
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", hTransactionID.Value))
                        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
                        params.Add(New SqlParameter("@notes", hActionValue.Value))

                        DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)

                        Master.ShowInfo("Save Successful")

                        BuildReport(Nothing)
                    Case "invoice"
                        'TODO: save invoice

                        BuildReport(Nothing)
                    Case Else
                        If DT IsNot Nothing Then
                            BuildReport(DT)
                        End If
                End Select
            End If

            hAction.Value = ""
            hActionValue.Value = ""
            hTransactionID.Value = ""
            hInvoiceType.Value = ""
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try

    End Sub

    Private Sub butSearchTransactions_Click(sender As Object, e As EventArgs) Handles butSearchTransactions.Click
        Try
            hTabActive.Value = "Debit"

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
            params.Add(New SqlParameter("@type", If(cboType.SelectedValue <> "", cboType.SelectedValue, -1)))
            If txtFromDate.Text <> "" Then params.Add(New SqlParameter("@fromDt", txtFromDate.Text))
            If txtToDate.Text <> "" Then params.Add(New SqlParameter("@toDt", txtToDate.Text))
            If cboProfile.SelectedValue <> "" Then params.Add(New SqlParameter("@profileID", cboProfile.SelectedValue))
            If cboStatus.SelectedValue <> "" Then params.Add(New SqlParameter("@status", cboStatus.SelectedValue))
            If cboInvoice.SelectedValue <> "" Then params.Add(New SqlParameter("@invoice", cboInvoice.SelectedValue))

            Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactions", params.ToArray)

            SessionBasket.LastTransactionReport = DT

            BuildReport(DT)
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try


    End Sub

    Private Sub butSearchSchedule_Click(sender As Object, e As EventArgs) Handles butSearchSchedule.Click
        Try
            hTabActive.Value = "Schedule"

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
            If txtScheduleFromDate.Text <> "" Then params.Add(New SqlParameter("@fromDt", txtScheduleFromDate.Text))
            If txtScheduleToDate.Text <> "" Then params.Add(New SqlParameter("@toDt", txtScheduleToDate.Text))
            If choScheduleProfile.SelectedValue <> "" Then params.Add(New SqlParameter("@profileID", choScheduleProfile.SelectedValue))

            Dim DT As DataTable = DB.ExecuteDT(CN, "spGetSchedules", params.ToArray)

            SessionBasket.LastTransactionReport = DT

            BuildReport(DT)
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try
    End Sub

    Private Sub BuildReport(DT As DataTable)
        Dim output As New StringBuilder
        Dim outputContainer As HtmlGenericControl = Nothing
        Dim totalMoney As Decimal
        Dim totalTransactions As Integer

        output.AppendLine("<div class='customTable'>")

        output.AppendLine("<div Class='ct_row'>")
        output.Append("<div class='ct_col'>Total: ~totalMoney~</div>")
        output.Append("<div class='ct_col'>Transactions: ~totalTransactions~</div>")
        output.Append("<div class='ct_col'><a href='javascript:void(alert(""not ready""))'>Export</a></div>")
        output.AppendLine("</div>")

        Select Case hTabActive.Value
            Case "Schedule"
                If DT Is Nothing Then
                    butSearchSchedule_Click(Me, EventArgs.Empty)
                    Exit Sub
                End If

                outputContainer = divSchedule


                output.Append(
                    "    <Table Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th Class=""d-none d-sm-table-cell"">Receipient</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Type</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Next Payment</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Amount</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Coin</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Last Payment</th>" &
                    "        </thead>" &
                    "        <tbody>")


                For Each R As DataRow In DT.Rows
                    output.Append("<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">" &
                    "                <td>" & SessionBasket.Profiles.Select("id=" & R("destinationProfileID").ToString)(0)("name") & "</td>" &
                    "                <td class='text-center d-none d-lg-table-cell'>" & SessionBasket.TransactionTypes.FirstOrDefault(Function(x) x.Key = R("Type").ToString).Value & "</td>" &
                    "                <td class='text-center d-none d-lg-table-cell'>" & R("nextTransaction") & "</td>" &
                    "                <td class='text-center d-none d-lg-table-cell'>" & R("amount") & "</td>" &
                    "                <td class='text-center d-none d-lg-table-cell'>" & R("coinCode") & "</td>" &
                    "                <td class='text-center d-none d-lg-table-cell'>" & R("lastTransaction") & "</td>" &
                    "           </tr>")

                    totalTransactions += 1
                Next

                output.Append(
                    "        </tbody>" &
                    "    </table>")



            Case "Debit"
                If DT Is Nothing Then
                    butSearchTransactions_Click(Me, EventArgs.Empty)
                    Exit Sub
                End If
                Dim U As User = SessionBasket.CurrentVisitor.Customer.User

                outputContainer = divTransactions

                output.Append(
                    "    <Table Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th Class=""d-none d-sm-table-cell"">Date</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Type</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Invoice</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">PO</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Receipient</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Status</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Amount</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Coin</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Note</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">TxID</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">USD</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")


                For Each R As DataRow In DT.Rows
                    output.Append("<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">" &
                    "                <td>" & R("createDate") & "</td>" &
                    "                <td class='text-center d-none d-lg-table-cell'>" & SessionBasket.TransactionTypes.FirstOrDefault(Function(x) x.Key = R("Type")).Value & "</td>" &
                    "                <td>" & R("invoice").ToString & "</td>" &
                    "                <td>" & R("PO").ToString & "</td>" &
                    "                <td>" & R("name").ToString & "</td>" &
                    "                <td class='text-center d-none d-lg-table-cell'>" & SessionBasket.TransactionStatuses.FirstOrDefault(Function(x) x.Key = Common.ConvertInteger(R("confirmStatus"))).Value & "</td>" &
                    "                <td class='text-center d-none d-lg-table-cell'>" & R("toAmount").ToString & "</td>" &
                    "                <td class='text-center d-none d-lg-table-cell'>" & R("toCoinCode").ToString & "</td>" &
                    "                <td class='multiline d-none d-sm-table-cell'>" & R("notes").ToString & "</td>" &
                    "                <td>" & R("txID").ToString & "</td>" &
                    "                <td class='text-center d-none d-lg-table-cell'>" & FormatCurrency(Val(R("toAmountFiat").ToString)) & "</td>" &
                    "                <td Class=""action"">" &
                    "                    <div Class=""grid_tbl_actions"" onclick=""toggleActive(this,'',true)"">" &
                    "                        <svg class=""icon-caret-down""><use xlink:href=""/content/icons/icons.svg#icon-caret-down""></use></svg>" &
                    "                        <div class=""tbl_actMega borderRadius shadow-popup"">" &
                    "                            <a href = ""javascript:void(0)"" onclick='editNote(""" & R("notes").ToString.Replace("'", "\'").Replace("""", "\""") & """, " & R("ID") & ")'>Edit Note</a>" &
                    If(U.AllowInvoices, "<a href = ""javascript:void(0)"" onclick=""showInvoice(1," & Val(R("externalPrivateInvoiceID").ToString) & ")"" Class=""remove"">Private Invoice</a>", "") &
                    If(U.AllowInvoices, "<a href = ""javascript:void(0)"" onclick=""showInvoice(2," & Val(R("externalPublicInvoiceID").ToString) & ")"" Class=""remove"">Public Invoice</a>", "") &
                    If(U.AllowInternalInvoices, "<a href = ""javascript:void(0)"" onclick=""showInvoice(3," & Val(R("internalInvoiceID").ToString) & ")"" Class=""remove"">Internal Invoice</a>", "") &
                    "                        </div>" &
                    "                    </div>" &
                    "                </td>" &
                    "           </tr>")

                    totalTransactions += 1
                    totalMoney += If(R.IsNull("toAmountFiat"), 0D, R("toAmountFiat"))
                Next

                output.Append(
                    "        </tbody>" &
                    "    </table>")
        End Select



        outputContainer.Controls.Add(New LiteralControl(output.ToString.Replace("~totalTransactions~", totalTransactions).Replace("~totalMoney~", totalMoney)))
    End Sub

End Class