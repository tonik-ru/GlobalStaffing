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
                For Each type As KeyValuePair(Of Integer, String) In SessionBasket.TransactionTypes.Where(Function(x) x.Key > 0).ToList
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
                        Debug.Print(hTransactionID.Value)
                        Debug.Print(hActionValue.Value)
                        BuildReport(Nothing)
                    Case "invoice"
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

            Dim CM As New SqlCommand("select * from transactions where customerID = " & SessionBasket.CurrentVisitor.Customer.ID, CN)
            Dim DA As New SqlDataAdapter(CM)
            Dim DT As New DataTable
            DA.Fill(DT)

            SessionBasket.LastTransactionReport = DT

            BuildReport(DT)
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try

    End Sub

    Private Sub butSearchDebits_Click(sender As Object, e As EventArgs) Handles butSearchDebits.Click
        Try
            hTabActive.Value = "Debit"

            Dim CM As New SqlCommand("select * from transactions where customerID = " & SessionBasket.CurrentVisitor.Customer.ID, CN)
            Dim DA As New SqlDataAdapter(CM)
            Dim DT As New DataTable
            DA.Fill(DT)

            SessionBasket.LastTransactionReport = DT

            BuildReport(DT)
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try


    End Sub

    Private Sub butSearchSchedule_Click(sender As Object, e As EventArgs) Handles butSearchSchedule.Click
        Try
            hTabActive.Value = "Schedule"

            Dim CM As New SqlCommand("select *, 'nextTransaction' = '6/1/2019', 'lastTransaction' = '1/1/2019' from transactionSchedule where customerID = " & SessionBasket.CurrentVisitor.Customer.ID, CN)
            Dim DA As New SqlDataAdapter(CM)
            Dim DT As New DataTable
            DA.Fill(DT)

            SessionBasket.LastTransactionReport = DT

            BuildReport(DT)
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try
    End Sub

    Private Sub BuildReport(DT As DataTable)
        Dim output As New StringBuilder
        Dim outputContainer As HtmlGenericControl

        output.AppendLine("<div class='customTable'>")

        output.AppendLine("<div Class='ct_row'>")
        output.Append("<div class='ct_col'>Total: $0</div>")
        output.Append("<div class='ct_col'>Transactions: 5</div>")
        output.Append("<div class='ct_col'><a href='#'>Export</a></div>")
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
                Next

            Case "Debit"
                If DT Is Nothing Then
                    butSearchSchedule_Click(Me, EventArgs.Empty)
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
                Next

        End Select

        output.AppendLine("</div>")

        outputContainer.Controls.Add(New LiteralControl(output.ToString))
    End Sub

End Class