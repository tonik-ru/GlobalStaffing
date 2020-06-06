Imports System.Data.SqlClient

Public Class blockedIPs
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            hTabActive.Value = "userBlock"

            Dim html As New StringBuilder
            html.Append("<table>
                        <tr>
                            <td>IP</td>
                            <td>Attempts</td>
                        </tr>")
            For Each item As DataItem In SessionBasket.GetAllLoginAttempts
                html.Append("<tr>
                                <td>" & item.ID & "</td>
                                <td>" & item.Value & "</td>
                            </tr>")
            Next
            html.Append("</table>")

            html.Append("<table>
                        <tr>
                            <td>IP</td>
                            <td>Date</td>
                        </tr>")
            For Each item As DataItem In SessionBasket.GetAllBlockedIps
                html.Append("<tr>
                                <td>" & item.ID & "</td>
                                <td>" & item.Value & "</td>
                            </tr>")
            Next
            html.Append("</table>")
            divResultTempBlock.InnerHtml = html.ToString



            html.Clear()
            Dim DT As DataTable = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@blockedOnly", 1), New SqlParameter("@customerID", 0)})
            html.Append(
                    "<div class='grid_regular borderRadius shadow-normal'>" &
                    "    <Table Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th Class=""d-none d-sm-table-cell"">Username</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Name</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Company</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Block</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Blocked</th>" &
                    "            <th Class=""d-none d-lg-table-cell"">Reason</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")

            For Each R As DataRow In DT.Rows
                html.Append(
                    "<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">
                        <td>" & R("username") & "</td>
                        <td Class=""text-center d-none d-lg-table-cell"">" & R("fname").ToString & " " & R("lname").ToString & "</td>
                        <td Class=""text-center d-none d-lg-table-cell"">" & Left(R("customers").ToString, 70) & If(Len(R("customers").ToString) > 70, "...", "") & "</td>
                        <td Class=""text-center d-none d-lg-table-cell"">" & If(R("blockLevel") = 1, "Soft", "Hard") & "</td>
                        <td Class=""text-center d-none d-lg-table-cell"">" & CDate(R("blockDate")).ToShortDateString & "</td>
                        <td>" & R("blockReason").ToString & "</td>
                        <td Class=""action"">
                            <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                <div Class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                    <span Class='gs_cm_title'>ID: " & R("id") & "</span>
                                    <a href="" javascript:void(0)"" class='gs_cm_item' onclick=""unblockUser(this," & R("id") & ")"">Un-block</a>
                                </div>
                            </div>  
                        </td>
                    </tr>")
            Next
            html.Append(
                    "        </tbody>
                    </table>
                    </div>")
            divResultUser.InnerHtml = html.ToString

        Catch ex As Exception
            Master.ShowError(ex.ToString)
        End Try

    End Sub

End Class