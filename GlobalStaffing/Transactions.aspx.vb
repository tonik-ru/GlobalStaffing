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
                For Each R As DataRow In SessionBasket.Profiles.Rows
                    cboDebitsProfile.Items.Add(New ListItem(R("name"), R("id")))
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
                cboDebitInvoice.Items.Add(New ListItem("Attached", "1"))
                cboDebitInvoice.Items.Add(New ListItem("Pending", "2"))

                cboCreditsInvoice.Items.Add(New ListItem("< any >", ""))
                cboCreditsInvoice.Items.Add(New ListItem("Attached", "1"))
                cboCreditsInvoice.Items.Add(New ListItem("Pending", "2"))

                hTabActive.Value = "Schedule"

                SessionBasket.LastTransactionReport = Nothing


                cboAddress.Items.Add(New ListItem("< choose one >", ""))
                For Each rowA As DataRow In SessionBasket.Addresses.Select("type=1")
                    cboDebitsStatus.Items.Add(New ListItem(rowA("name"), rowA("id")))
                Next
            ElseIf DT IsNot Nothing Then
                BuildReport(DT)
            End If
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
        hTabActive.Value = "Debit"

    End Sub

    Private Sub butSearchSchedule_Click(sender As Object, e As EventArgs) Handles butSearchSchedule.Click
        hTabActive.Value = "Schedule"
    End Sub

    Private Sub BuildReport(DT As DataTable)
        Dim output As New StringBuilder

        Select Case hTabActive.Value
            Case "Schedule"
            Case "Debit"
            Case "Credit"

                output.AppendLine("<div class='customTable'>")

                output.AppendLine("<div Class='ct_row'>")
                output.Append("<div class='ct_col'>Total: $0</div>")
                output.Append("<div class='ct_col'>Transactions: 5</div>")
                output.Append("<div class='ct_col'><a href='#'>Export</a></div>")
                output.AppendLine("</div>")

                output.AppendLine("<div Class='ct_thead'>")
                output.AppendLine("<div Class='ct_col'>Date</div><div Class='ct_col'>Amount</div><div Class='ct_col'>Coin</div><div Class='ct_col'>Note</div><div Class='ct_col'>TxID</div><div Class='ct_col'>USD</div>")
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

                output.AppendLine("</div>")

                divCredits.Controls.Add(New LiteralControl(output.ToString))
        End Select
    End Sub

End Class