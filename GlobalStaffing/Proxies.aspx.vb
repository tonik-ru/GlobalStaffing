Public Class Proxies
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            hTabActive.Value = "Assignment"

            ''ajax logic
            'Select Case Request.Params("action")
            '    Case "saveProxy"
            '        Response.Clear()

            '        If Request.Params("type") = 6 Then 'external
            '            Dim ec As New ExchangeService.TokensExchangeServiceClient()


            '            Dim req As New ExchangeService.UpdateCarouselAccountsRequest
            '            req.Accounts = New ExchangeService.ExchangeAccountInfo() {New ExchangeService.ExchangeAccountInfo}
            '            req.Accounts(0).Id = Request.Params("id")
            '            req.Accounts(0).Proxy = New ExchangeService.ProxyAccount With {.RawData = Request.Params("value")}
            '        End If

            '        DB.ExecuteDT(CN, "spSaveProxy", New SqlClient.SqlParameter() {New SqlClient.SqlParameter("@id", Request.Params("id")), New SqlClient.SqlParameter("@proxy", Request.Params("value"))})
            '        Response.End()
            '    Case "checkProxy"
            '        Dim ret As Boolean = SessionBasket.ProxyCheck(Request.Params("proxy"))
            '        If ret Then
            '            DB.ExecuteDT(CN, "spSaveProxyStatus", New SqlClient.SqlParameter() {New SqlClient.SqlParameter("@proxy", Request.Params("proxy")), New SqlClient.SqlParameter("@status", 1)})
            '        End If
            '        Response.Clear()
            '        Response.Write(ret.ToString)
            '        Response.End()
            'End Select
            'If String.IsNullOrEmpty(Request.Params("action")) = False Then
            '    Exit Sub
            'End If


            'If Not Page.IsPostBack Then
            '    PopulateList()
            'End If
        Catch ex As Exception
            Master.ShowError(ex.ToString)
        End Try
    End Sub

    'Private Sub butRefreshList_Click(sender As Object, e As EventArgs) Handles butRefreshList.Click
    '    Try
    '        SessionBasket.RefreshProxyList()
    '        PopulateList()
    '        Master.ShowInfo("Proxy list was refreshed")
    '    Catch ex As Exception
    '        Master.ShowError(ex.ToString)
    '    End Try
    'End Sub

    'Private Sub PopulateList()
    '    Dim html As New StringBuilder

    '    html.Append(
    '"    <Table Class=""cell-valignMiddle"">" &
    '"        <thead>" &
    '"            <th style='width:150px;'>Zone</th>" &
    '"            <th style='width:150px;'>Customers</th>" &
    '"            <th style='width:120px;'>Status</th>" &
    '"            <th style='width:120px;'>Checked</th>" &
    '"            <th class=""d-none d-lg-table-cell"">Proxy</th>" &
    '"        </thead>" &
    '"        <tbody>")
    '    '"            <th Class=""action""></th>" &

    '    Dim DT As DataTable = DB.ExecuteDT(CN, "spGetProxyZone", Nothing)
    '    For Each R As DataRow In DT.Rows
    '        Dim status As String = ""

    '        Select Case Val(R("status").ToString)
    '            Case 0 : status = "<span class='statusBadge'>None</span>"
    '            Case 1 : status = "<span class='statusBadge'><svg class='icon-circle text-success'><use xlink:href='/ui/public/content/icons/icons.svg#icon-circle'></use></svg>Good</span>"
    '            Case 2 : status = "<span class='statusBadge'><svg class='icon-circle text-warning'><use xlink:href='/ui/public/content/icons/icons.svg#icon-circle'></use></svg>Warning</span>"
    '            Case 3 : status = "<span class='statusBadge'><svg class='icon-circle text-danger'><use xlink:href='/ui/public/content/icons/icons.svg#icon-circle'></use></svg>Bad</span>"
    '        End Select

    '        html.Append("
    '            <tr Class=""gridRow"" onclick=""gridToggleRow(this)"">
    '                <td>" & R("zone") & "</td>
    '                <td>" & R("customers") & "</td>
    '                <td>" & status & "</td>
    '                <td>" & Common.ConvertDate(R("lastCheckDate")).ToShortDateString & "</td>
    '                <td class='d-none d-lg-table-cell'>
    '                    <div class='input-group mb-3 proxies_actions'>
    '                        <a href=""javascript:void(0)"" onclick=""testProxy(this, " & R("id") & ")"" class='proxies_check' data-tooltip='Test check proxy' data-icon=""<svg class='icon-exchange'><use xlink:href='/ui/public/content/icons/icons.svg#icon-exchange'></use></svg>""><svg class='icon-exchange'><use xlink:href='/ui/public/content/icons/icons.svg#icon-exchange'></use></svg></a>
    '                        <input type='text' class='form-control'  value='" & R("proxy").ToString & "' id='txtProxy" & R("id") & "' oninput='resetProxyTest(this)'/>
    '                        <div class='input-group-append'>
    '                            <a class='btn btn-default btn-icon proxy_save' href=""javascript:void(0)"" onclick=""saveProxy(this, " & R("id") & ")""><span>Save</span></a>
    '                        </div>
    '                    </div>
    '                </td>
    '            </tr>")
    '    Next

    '    html.Append(
    '"        </tbody>" &
    '"    </table>")

    '    phList.Controls.Clear()
    '    phList.Controls.Add(New LiteralControl(html.ToString))
    'End Sub
End Class