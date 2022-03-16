Imports System.Data.SqlClient

Public Class ReportAdhoc
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

    End Sub

    Private Sub cboReport_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboReport.SelectedIndexChanged
        Try
            mvReport.ActiveViewIndex = cboReport.SelectedValue

            Dim DS As DataSet = Nothing
            Dim params As New List(Of SqlParameter)
            Select Case Val(cboReport.SelectedValue)
                Case 1 'ledger vs blockchain
                    params.Add(New SqlParameter("@type", 1))
                Case 2 'gas station balances
                    params.Add(New SqlParameter("@type", 2))
                Case 3 'NFT Distribution
                    params.Add(New SqlParameter("@type", 3))
            End Select

            If params.Count = 0 Then
                Exit Sub
            End If

            DS = DB.ExecuteDS(CN, "spGetReport", params.ToArray)

            Dim html As New StringBuilder

            For Each Tbl As DataTable In DS.Tables
                html.Append("<Table Class=""cell-valignMiddle tlf modv2 noAction"">
                                <thead>")
                For Each C As DataColumn In Tbl.Columns
                    html.Append("<th Class=""text-center d-none d-lg-table-cell"">" & C.ColumnName & "</th>")
                Next
                html.Append("   </thead>
                                <tbody>")

                For Each R As DataRow In Tbl.Rows
                    html.Append("<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">")
                    For Each C As DataColumn In Tbl.Columns
                        Select Case C.DataType.Name
                            Case "Byte", "SByte", "Boolean"
                                html.Append("<td Class=""text-center d-none d-lg-table-cell"">" & R(C).ToString & "</td>")
                            Case "Decimal", "Double", "Int16", "Int32", "Int64", "Single", "UInt16", "UInt32", "UInt64"
                                html.Append("<td Class=""text-center d-none d-lg-table-cell"">" & R(C).ToString & "</td>")
                            Case "DateTime"
                                html.Append("<td Class=""text-center d-none d-lg-table-cell"">" & R(C).ToString & "</td>")
                            Case Else 'Char,String,TimeSpan
                                html.Append("<td Class=""d-none d-lg-table-cell"">" & R(C).ToString & "</td>")
                        End Select
                    Next
                    html.Append("</tr>")
                Next
                html.Append("   </tbody>
                            </table></br>")
            Next

            phResult.Controls.Add(New LiteralControl(html.ToString))

        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub
End Class