Imports System.Data.SqlClient

Public Class Transactions
    Inherits PageBase

    Private Sub Transactions_Load(sender As Object, e As EventArgs) Handles Me.Load
        Try
            Master.ClearErrors()

            Dim DT As DataTable = Nothing
            If IsPostBack Then
                DT = SessionBasket.LastTransactionReport
            End If

            If IsPostBack = False Then
                cboDebitsProfile.Items.Add(New ListItem("< any >", ""))
                choScheduleProfile.Items.Add(New ListItem("< any >", ""))
                For Each R As DataRow In SessionBasket.Profiles.Rows
                    cboDebitsProfile.Items.Add(New ListItem(R("name"), R("id")))
                    choScheduleProfile.Items.Add(New ListItem(R("name"), R("id")))
                Next

                cboDebitsType.Items.Add(New ListItem("< any >", ""))
                For Each type As KeyValuePair(Of Integer, String) In SessionBasket.TransactionTypes.Where(Function(x) x.Key > 1).ToList
                    cboDebitsType.Items.Add(New ListItem(type.Value, type.Key))
                Next

                cboDebitsStatus.Items.Add(New ListItem("< any >", ""))
                For Each type As KeyValuePair(Of Integer, String) In SessionBasket.TransactionStatuses
                    cboDebitsStatus.Items.Add(New ListItem(type.Value, type.Key))
                Next

                cboDebitInvoice.Items.Add(New ListItem("< any >", ""))
                cboDebitInvoice.Items.Add(New ListItem("Attached All", "1"))
                cboDebitInvoice.Items.Add(New ListItem("Attached Internal", "2"))
                cboDebitInvoice.Items.Add(New ListItem("Attached External", "3"))
                cboDebitInvoice.Items.Add(New ListItem("Pending Internal", "4"))
                cboDebitInvoice.Items.Add(New ListItem("Pending External", "2"))


                cboCreditsInvoice.Items.Add(New ListItem("< any >", ""))
                cboCreditsInvoice.Items.Add(New ListItem("Attached All", "1"))
                cboCreditsInvoice.Items.Add(New ListItem("Attached Internal", "2"))
                cboCreditsInvoice.Items.Add(New ListItem("Attached External", "3"))
                cboCreditsInvoice.Items.Add(New ListItem("Pending Internal", "4"))
                cboCreditsInvoice.Items.Add(New ListItem("Pending External", "2"))

                hTabActive.Value = "Schedule"

                SessionBasket.LastTransactionReport = Nothing


                cboAddress.Items.Add(New ListItem("< choose one >", ""))
                For Each rowA As DataRow In SessionBasket.Addresses.Select("type=1")
                    cboDebitsStatus.Items.Add(New ListItem(rowA("name"), rowA("id")))
                Next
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

    Private Sub butSearchCredits_Click(sender As Object, e As EventArgs) Handles butSearchCredits.Click
        Try
            hTabActive.Value = "Credit"

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
            params.Add(New SqlParameter("@type", 1))
            If txtCreditsFromDate.Text <> "" Then params.Add(New SqlParameter("@fromDt", txtCreditsFromDate.Text))
            If txtCreditsToDate.Text <> "" Then params.Add(New SqlParameter("@toDt", txtCreditsToDate.Text))
            If cboCreditsInvoice.SelectedValue <> "" Then params.Add(New SqlParameter("@invoice", cboCreditsInvoice.SelectedValue))

            Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactions", params.ToArray)

            SessionBasket.LastTransactionReport = DT

            BuildReport(DT)
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try

    End Sub

    Private Sub butSearchDebits_Click(sender As Object, e As EventArgs) Handles butSearchDebits.Click
        Try
            hTabActive.Value = "Debit"

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
            params.Add(New SqlParameter("@type", If(cboDebitsType.SelectedValue <> "", cboDebitsType.SelectedValue, -1)))
            If txtDebitsFromDate.Text <> "" Then params.Add(New SqlParameter("@fromDt", txtDebitsFromDate.Text))
            If txtDebitsToDate.Text <> "" Then params.Add(New SqlParameter("@toDt", txtDebitsToDate.Text))
            If cboDebitsProfile.SelectedValue <> "" Then params.Add(New SqlParameter("@profileID", cboDebitsProfile.SelectedValue))
            If cboDebitsStatus.SelectedValue <> "" Then params.Add(New SqlParameter("@status", cboDebitsStatus.SelectedValue))
            If cboDebitInvoice.SelectedValue <> "" Then params.Add(New SqlParameter("@invoice", cboDebitInvoice.SelectedValue))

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
                    butSearchDebits_Click(Me, EventArgs.Empty)
                    Exit Sub
                End If

                outputContainer = divSchedule

                output.AppendLine("<div Class='ct_thead'>")
                output.Append("<div Class='ct_col'>Receipient</div>")
                output.Append("<div Class='ct_col'>Type</div>")
                output.Append("<div Class='ct_col'>Next Payment</div>")
                output.Append("<div Class='ct_col'>Amount</div>")
                output.Append("<div Class='ct_col'>Coin</div>")
                output.Append("<div Class='ct_col'>Last Payment</div>")
                output.AppendLine("</div>")

                For Each R As DataRow In DT.Rows
                    output.AppendLine("<div Class='ct_row'>")
                    output.Append("<div class='ct_col'>" & SessionBasket.Profiles.Select("id=" & R("destinationProfileID").ToString)(0)("name") & "</div>")
                    output.Append("<div class='ct_col'>" & SessionBasket.TransactionTypes.FirstOrDefault(Function(x) x.Key = R("Type").ToString).Value & "</div>")
                    output.Append("<div class='ct_col'>" & R("nextTransaction") & "</div>")
                    output.Append("<div class='ct_col'>" & R("amount") & "</div>")
                    output.Append("<div class='ct_col'>" & R("coinCode") & "</div>")
                    output.Append("<div class='ct_col'>" & R("lastTransaction") & "</div>")

                    output.AppendLine("</div>")

                    totalTransactions += 1
                Next

            Case "Debit"
                If DT Is Nothing Then
                    butSearchDebits_Click(Me, EventArgs.Empty)
                    Exit Sub
                End If

                outputContainer = divDebits

                output.AppendLine("<div Class='ct_thead'>")
                output.Append("<div Class='ct_col'>Date</div>")
                output.Append("<div Class='ct_col'>Type</div>")
                output.Append("<div Class='ct_col'>Status</div>")
                output.Append("<div Class='ct_col'>Receipient</div>")
                output.Append("<div Class='ct_col'>Amount</div>")
                output.Append("<div Class='ct_col'>Coin</div>")
                output.Append("<div Class='ct_col'>Note</div>")
                output.Append("<div Class='ct_col'>TxID</div>")
                output.Append("<div Class='ct_col'>USD</div>")
                output.AppendLine("</div>")

                For Each R As DataRow In DT.Rows
                    output.AppendLine("<div Class='ct_row'>")
                    output.Append("<div class='ct_col'>" & R("createDate") & "</div>")
                    output.Append("<div class='ct_col'>" & SessionBasket.TransactionTypes.FirstOrDefault(Function(x) x.Key = R("Type").ToString).Value & "</div>")
                    output.Append("<div class='ct_col'>" & SessionBasket.TransactionStatuses.FirstOrDefault(Function(x) x.Key = Common.ConvertInteger(R("confirmStatus").ToString)).Value & "</div>")
                    output.Append("<div class='ct_col'>" & SessionBasket.Profiles.Select("id=" & R("destinationProfileID").ToString)(0)("name") & "</div>")
                    output.Append("<div class='ct_col'>" & R("toAmount") & "</div>")
                    output.Append("<div class='ct_col'>" & R("toCoinCode") & "</div>")
                    output.Append("<div class='ct_col'>" & R("notes") & "</div>")
                    output.Append("<div class='ct_col'>" & R("txID") & "</div>")
                    output.Append("<div class='ct_col'>" & R("toAmountFiat") & "</div>")

                    output.Append("<div class='ct_col tools'>" &
                            "<div class='ct_tools_a'><a href='javascript:void(0)' onclick='attachInvoice(1," & R("ID") & ")' class='ct_edit' data-tooltip='Attach Internal Invoice'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a></div> " &
                            "<div class='ct_tools_a'><a href='javascript:void(0)' onclick='attachInvoice(2," & R("ID") & ")' class='ct_edit' data-tooltip='Attach External Invoice'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a></div> " &
                            "<div class='ct_tools_a'><a href='javascript:void(0)' onclick='viewInvoice(1," & R("ID") & ")' class='ct_edit' data-tooltip='View Internal Invoice'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a></div> " &
                            "<div class='ct_tools_a'><a href='javascript:void(0)' onclick='viewInvoice(2," & R("ID") & ")' class='ct_edit' data-tooltip='View External Invoice'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a></div> " &
                            "<div class='ct_tools_a'><a href='javascript:void(0)' onclick='editNote(""" & R("notes").ToString.Replace("'", "\'").Replace("""", "\""") & """, " & R("ID") & ")' class='ct_edit' data-tooltip='Edit Note'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a></div> " &
                            "</div>")

                    output.AppendLine("</div>")

                    totalTransactions += 1
                    totalMoney += If(R.IsNull("toAmountFiat"), 0D, R("toAmountFiat"))
                Next
            Case "Credit"
                If DT Is Nothing Then
                    butSearchCredits_Click(Me, EventArgs.Empty)
                    Exit Sub
                End If

                outputContainer = divCredits

                output.AppendLine("<div Class='ct_thead'>")
                output.Append("<div Class='ct_col'>Date</div>")
                output.Append("<div Class='ct_col'>Amount</div>")
                output.Append("<div Class='ct_col'>Coin</div>")
                output.Append("<div Class='ct_col'>Note</div>")
                output.Append("<div Class='ct_col'>TxID</div>")
                output.Append("<div Class='ct_col'>USD</div>")
                output.AppendLine("</div>")

                For Each R As DataRow In DT.Rows
                    output.AppendLine("<div Class='ct_row'>")
                    output.Append("<div class='ct_col'>" & R("createDate") & "</div>")
                    output.Append("<div class='ct_col'>" & R("toAmount") & "</div>")
                    output.Append("<div class='ct_col'>" & R("toCoinCode") & "</div>")
                    output.Append("<div class='ct_col'>" & R("notes") & "</div>")
                    output.Append("<div class='ct_col'>" & R("txID") & "</div>")
                    output.Append("<div class='ct_col'>" & R("toAmountFiat") & "</div>")

                    output.Append("<div class='ct_col tools'>" &
                            "<div class='ct_tools_a'><a href='javascript:void(0)' onclick='attachInvoice(1," & R("ID") & ")' class='ct_edit' data-tooltip='Attach Internal Invoice'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a></div> " &
                            "<div class='ct_tools_a'><a href='javascript:void(0)' onclick='attachInvoice(2," & R("ID") & ")' class='ct_edit' data-tooltip='Attach External Invoice'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a></div> " &
                            "<div class='ct_tools_a'><a href='javascript:void(0)' onclick='viewInvoice(1," & R("ID") & ")' class='ct_edit' data-tooltip='View Internal Invoice'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a></div> " &
                            "<div class='ct_tools_a'><a href='javascript:void(0)' onclick='viewInvoice(2," & R("ID") & ")' class='ct_edit' data-tooltip='View External Invoice'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a></div> " &
                            "<div class='ct_tools_a'><a href='javascript:void(0)' onclick='editNote(""" & R("notes").ToString.Replace("'", "\'").Replace("""", "\""") & """, " & R("ID") & ")' class='ct_edit' data-tooltip='Edit Note'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a></div> " &
                            "</div>")

                    output.AppendLine("</div>")

                    totalTransactions += 1
                    totalMoney += If(R.IsNull("toAmountFiat"), 0D, R("toAmountFiat"))
                Next

        End Select

        output.AppendLine("</div>")

        outputContainer.Controls.Add(New LiteralControl(output.ToString.Replace("~totalTransactions~", totalTransactions).Replace("~totalMoney~", totalMoney)))
    End Sub

End Class