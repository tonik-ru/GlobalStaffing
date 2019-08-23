Public Class Proxies
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Not Page.IsPostBack Then
                PopulateList()
            End If
        Catch ex As Exception
            Master.ShowError(ex.ToString)
        End Try
    End Sub

    Private Sub butRefreshList_Click(sender As Object, e As EventArgs) Handles butRefreshList.Click
        Try
            SessionBasket.RefreshProxyList()
            PopulateList()
            Master.ShowInfo("Proxy list was refreshed")
        Catch ex As Exception
            Master.ShowError(ex.ToString)
        End Try
    End Sub

    Private Sub PopulateList()
        Dim html As New StringBuilder

        html.Append(
    "    <Table Class=""cell-valignMiddle"">" &
    "        <thead>" &
    "            <th>Type</th>" &
    "            <th>Status</th>" &
    "            <th Class=""d-none d-sm-table-cell"">Checked</th>" &
    "            <th Class=""text-center d-none d-lg-table-cell"">Proxy</th>" &
    "            <th Class=""action""></th>" &
    "        </thead>" &
    "        <tbody>")

        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetProxyList", Nothing)
        For Each R As DataRow In DT.Rows
            Dim type As String = ""
            Dim status As String = ""
            Select Case R("type")
                Case 1 : type = "QBO Private"
                Case 2 : type = "QBO Public"
                Case 3 : type = "Customer Exchange"
                Case 4 : type = "Sales QBO"
                Case 5 : type = "Profile Withdraw"
                Case 6 : type = "External List"
            End Select

            Select Case Val(R("status").ToString)
                Case 0 : status = "None"
                Case 1 : status = "Good"
                Case 2 : status = "Warning"
                Case 3 : status = "Bad"
            End Select

            html.Append(
                "<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">" &
    "                <td>" & type & "</td>" &
    "                <td>" & status & "</td>" &
    "                <td>" & Common.ConvertDate(R("lastCheckDate")).ToShortDateString & "</td>" &
    "                <td><input type='text' value='" & R("proxy").ToString & "' id='txtProxy" & R("id") & "/></td>" &
    "                <td Class=""action"">" &
    "                    <div Class=""grid_tbl_actions"" onclick=""toggleActive(this,'',true)"">" &
    "                        <svg class=""icon-checkmark-round""><use xlink:href=""#icon-checkmark-round""></use></svg>" &
    "                        <a href = ""javascript:void(0)"" onclick=""gridEditRow(this, " & R("id") & ", 0, 980)"" data-load=""profilesEditXtra()"">Edit</a>" &
    "                    </div>" &
    "                </td>" &
    "           </tr>")
        Next

        html.Append(
    "        </tbody>" &
    "    </table>")

        phList.Controls.Clear()
        phList.Controls.Add(New LiteralControl(html.ToString))
    End Sub
End Class