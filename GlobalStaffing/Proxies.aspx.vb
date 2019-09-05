Public Class Proxies
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            'ajax logic
            Select Case Request.Params("action")
                Case "saveProxy"
                    Response.Clear()

                    If Request.Params("type") = 6 Then 'external
                        Dim ec As New TokensExchangeService.TokensExchangeServiceClient()


                        Dim req As New TokensExchangeService.UpdateCarouselAccountsRequest
                        req.Accounts = New TokensExchangeService.ExchangeAccountInfo() {New TokensExchangeService.ExchangeAccountInfo}
                        req.Accounts(0).Id = Request.Params("id")
                        req.Accounts(0).Proxy = New TokensExchangeService.ProxyAccount With {.RawData = Request.Params("value")}
                    End If

                    DB.ExecuteDT(CN, "spSaveProxy", New SqlClient.SqlParameter() {New SqlClient.SqlParameter("@id", Request.Params("id")), New SqlClient.SqlParameter("@proxy", Request.Params("value")), New SqlClient.SqlParameter("@type", Request.Params("type"))})
                    If Request.Params("type") = 4 Or Request.Params("type") = 5 Then
                        SessionBasket.Profiles = Nothing
                    End If
                    Response.End()
                Case "checkProxy"
                    Dim ret As Boolean = SessionBasket.ProxyCheck(Request.Params("value"))
                    If ret Then
                        DB.ExecuteDT(CN, "spSaveProxy", New SqlClient.SqlParameter() {New SqlClient.SqlParameter("@id", Request.Params("id")), New SqlClient.SqlParameter("@status", 1), New SqlClient.SqlParameter("@lastCheckDate", Now)})
                    End If
                    Response.Clear()
                    Response.Write(ret.ToString)
                    Response.End()
            End Select
            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If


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
    "            <th style='width:150px;'>Type</th>" &
    "            <th style='width:120px;'>Status</th>" &
    "            <th style='width:120px;'>Checked</th>" &
    "            <th class=""d-none d-lg-table-cell"">Proxy</th>" &
    "        </thead>" &
    "        <tbody>")
        '"            <th Class=""action""></th>" &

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
                Case 7 : type = "Customer Binance"
            End Select

            If R("info").ToString <> "" Then
                type &= "<br/><ul><li style='margin-left: -26px'>" & R("info").ToString.Replace(",", "<li style='margin-left: -26px'>") & "</ul>"
            End If


            Select Case Val(R("status").ToString)
                Case 0 : status = "<span class='statusBadge'>None</span>"
                Case 1 : status = "<span class='statusBadge'><svg class='icon-circle text-success'><use xlink:href='/content/icons/icons.svg#icon-circle'></use></svg>Good</span>"
                Case 2 : status = "<span class='statusBadge'><svg class='icon-circle text-warning'><use xlink:href='/content/icons/icons.svg#icon-circle'></use></svg>Warning</span>"
                Case 3 : status = "<span class='statusBadge'><svg class='icon-circle text-danger'><use xlink:href='/content/icons/icons.svg#icon-circle'></use></svg>Bad</span>"
            End Select

            html.Append(
                "<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">" &
    "               <td>" & type & "</td>" &
    "               <td class='statusTD'>" & status & "</td>" &
    "               <td>" & Common.ConvertDate(R("lastCheckDate")).ToShortDateString & "</td>" &
    "               <td class='d-none d-lg-table-cell'>" &
    "                   <div class='input-group mb-3 proxies_actions'>" &
    "                       <a href=""javascript:void(0)"" onclick=""testProxy(this, " & R("id") & ")"" class='proxies_check' data-tooltip='Test check proxy' data-icon=""<svg class='icon-exchange'><use xlink:href='/content/icons/icons.svg#icon-exchange'></use></svg>""><svg class='icon-exchange'><use xlink:href='/content/icons/icons.svg#icon-exchange'></use></svg></a>" &
    "                       <input type='text' class='form-control'  value='" & R("proxy").ToString & "' id='txtProxy" & R("id") & "' oninput='resetProxyTest(this)'/>" &
    "                       <div class='input-group-append'>" &
    "                           <a class='btn btn-default btn-icon proxy_save' href=""javascript:void(0)"" onclick=""saveProxy(this, " & R("id") & ", '" & R("externalID").ToString & "', " & R("type").ToString & ")"" data-load=""profilesEditXtra()""><span>Save</span></a>" &
    "                       </div>" &
    "                   </div>" &
    "               </td>" &
    "           </tr>")
            '"                <td Class=""action"">" &
            '"                    <div Class=""grid_tbl_actions"" onclick=""toggleActive(this,'',true)"">" &
            '"                        <svg class=""icon-checkmark-round""><use xlink:href=""#icon-checkmark-round""></use></svg>" &
            '"                        <a href = ""javascript:void(0)"" onclick=""saveProxy(this, " & R("id") & ")"" data-load=""profilesEditXtra()"">Save</a>" &
            '"                    </div>" &
            '"                </td>" &
        Next

        html.Append(
    "        </tbody>" &
    "    </table>")

        phList.Controls.Clear()
        phList.Controls.Add(New LiteralControl(html.ToString))
    End Sub
End Class