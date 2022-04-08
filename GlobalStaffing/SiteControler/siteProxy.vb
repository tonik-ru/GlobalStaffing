Imports System.Data.SqlClient
Imports System.Net.Http

Public Class siteProxy
    Private Shared Function FindKey(ID As String) As String
        Return Web.HttpContext.Current.Request.Params.AllKeys.FirstOrDefault(Function(x) x.ToLower.EndsWith(ID.ToLower))
    End Function

    Public Shared Function Search(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim html As String = Search()

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(html)
        Return res
    End Function

    Private Shared Function Search() As String
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim html As New StringBuilder
        Dim html1 As New StringBuilder
        Dim htmlSearch As New StringBuilder

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        htmlSearch.Append("<div class='recSearchWrp mt-4'>
                                <span data-icon='<svg class=""icon-search-find""><use xlink:href=""/ui/public/content/icons/icons.svg#icon-search-find""></use></svg>'><svg class='icon-search-find'><use xlink:href='/ui/public/content/icons/icons.svg#icon-search-find'></use></svg></span>
                                <input type='text' id='recSearch' Class='recSearch form-control' onkeyup='searchTable(""cashflowEarnings"")' onpaste='searchTable(""cashflowEarnings"")' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "pSearch") & "' autocomplete='off'>
                            </div>")

        Select Case ReqParams("type")
            Case 1 'proxy status
                Dim params As New List(Of SqlParameter)
                If Val(ReqParams(FindKey("cboStatus"))) > 0 Then params.Add(New SqlParameter("@status", ReqParams(FindKey("cboStatus"))))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetProxyZone", params.ToArray)

                If DT.Rows.Count = 0 Then
                    html.Append(
                            "<Table Class=""cell-valignMiddle tlf"">
                                <thead>
                                <tbody>
                                    <th>No records were found</th>
                                </tbody>
                            </table>")
                Else
                    html.Append("<Table id='cashflowEarnings' Class=""cell-valignMiddle modv2 noAction"">
                                <thead>
                                    <th Class=""d-none d-sm-table-cell"">Proxy</th>
                                </thead>
                                <tbody>")

                    For Each R As DataRow In DT.Rows
                        Dim status As String = ""

                        Select Case Val(R("status").ToString)
                            Case 0 : status = "<span class='statusBadge'>None</span>"
                            Case 1 : status = "<span class='statusBadge'><svg class='icon-circle text-success'><use xlink:href='/ui/public/content/icons/icons.svg#icon-circle'></use></svg>Good</span>"
                            Case 2 : status = "<span class='statusBadge'><svg class='icon-circle text-warning'><use xlink:href='/ui/public/content/icons/icons.svg#icon-circle'></use></svg>Warning</span>"
                            Case 3 : status = "<span class='statusBadge'><svg class='icon-circle text-danger'><use xlink:href='/ui/public/content/icons/icons.svg#icon-circle'></use></svg>Bad</span>"
                        End Select

                        html.Append("
                            <tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">
                                <td>
                                    <span class='fl cn db me-4 minW5'><span class='muted db fl cb fs80'>Zone</span><span class='db fl cb'>" & R("zone") & "</span></span>")
                        If R("customers").ToString <> "" Then
                            html.Append("<span class='fl cn db me-4'><span class='muted db fl cb fs80'>Customer</span><span class='db fl cb'>" & R("customers") & "</span></span>")
                        End If
                        html.Append("<span class='fr cn db'><span class='muted db fl cb fs80'>Status</span><span class='db fl cb'>" & status & "</span></span>
                                    <span class='fr cn db me-4'><span class='muted db fl cb fs80'>Checked</span><span class='db fl cb'>" & Common.ConvertDate(R("lastCheckDate")).ToShortDateString & "</span></span>")
                        If R("apps").ToString <> "" Then
                            Dim appsDisplay As String = ""
                            Dim cApps As Integer = R("apps").Split("<br/>").length
                            appsDisplay = "<span class='dgrid_usage_rel' data-tooltip=""" & R("apps") & """ data-tfixed='false'>" & cApps & "</span>"
                            html.Append("<span class='fr cn db me-4'><span class='db fl cb'>" & appsDisplay & "</span></span>")
                        End If
                        html.Append("
                                    <div class='input-group mb-3 proxies_actions fl cb mt-2'>
                                        <a href=""javascript:void(0)"" onclick=""testProxy(this, " & R("id") & ")"" class='proxies_check' data-tooltip='Test check proxy' data-icon=""<svg class='icon-exchange'><use xlink:href='/ui/public/content/icons/icons.svg#icon-exchange'></use></svg>""><svg class='icon-exchange'><use xlink:href='/ui/public/content/icons/icons.svg#icon-exchange'></use></svg></a>
                                        <input type='text' class='form-control' style='font-size:12px !important;' value='" & R("proxy").ToString & "' id='txtProxy" & R("id") & "' oninput='resetProxyTest(this)'/>
                                        <div class='input-group-append'>
                                            <input type='hidden' id='hName" & R("id") & "' value='" & R("name") & "'/>
                                            <a class='btn btn-default btn-icon proxy_save' href=""javascript:void(0)"" onclick=""saveProxy(this, " & R("id") & ")""><span>Save</span></a>
                                        </div>
                                    </div>
                                </td>
                            </tr>")
                    Next


                    html.Append(
                      "  </tbody>" &
                      "</table>")
                End If


                Return "<div Class='grid_regular borderRadius shadow-normal'>" &
                    htmlSearch.ToString &
                    html.ToString &
                "</div>"

            Case 2 'assignment
                Dim params As New List(Of SqlParameter)
                Dim DS As DataSet = Nothing
                Dim customerID As Integer = Val(ReqParams(FindKey("hCustomerID")))
                If customerID > 0 Then
                    params.Add(New SqlParameter("@customerID", ReqParams(FindKey("hCustomerID"))))
                    params.Add(New SqlParameter("@details", 1))

                    DS = DB.ExecuteDS(CN, "spGetProxyZone", params.ToArray)
                    DS.Relations.Add("Items", DS.Tables(0).Columns("zoneID"), DS.Tables(1).Columns("proxyZoneID"))
                End If

                If DS IsNot Nothing Then
                    html1.Append("<a href='javascript:void(0)' onclick='addZone(" & customerID & ","""")' class='btn btn-primary wire round fr cb mb-3'><svg class='icon-add-plus svg-14'><use xlink:href='/ui/public/content/icons/icons.svg#icon-add-plus'></use></svg> Create New Zone</a>")
                End If

                If DS Is Nothing OrElse DS.Tables(0).Rows.Count = 0 Then
                    html.Append(
                        "    <Table Class=""cell-valignMiddle tlf"">
                                <thead>
                                <tbody>
                                    <th>No records were found</th>
                                </tbody>
                            </table>")
                Else
                    html.Append("<Table id='cashflowEarnings' Class=""cell-valignMiddle tlf modv2 noAction collapsible"">
                                <thead>
                                    <th>Zone</th>
                                    <th class='text-center'>Proxies</th>
                                    <th></th>
                                </thead>
                                <tbody>")
                    For Each row As DataRow In DS.Tables(0).Rows
                        html.Append(ZoneRow(customerID, row("zoneID"), row("zoneName"), row.GetChildRows("Items").Count))

                        html.Append("<tr class='animated slideDown animated-fast'>
                                    <td colspan='3'>
                                       <Table Class=""cell-valignMiddle tlf"">
                                           <thead>
                                               <th>Name</th>
                                               <th class=""text-center d-none d-lg-table-cell"">Proxy</th>
                                               <th>Used By</th>
                                               <th></th>
                                           </thead>
                                           <tbody>")

                        For Each row2 As DataRow In row.GetChildRows("Items")
                            Dim usedBy As String = ""
                            If row2("apps").ToString <> "" Then
                                usedBy = "Apps: " & row2("apps").ToString
                            End If
                            If row2("profiles").ToString <> "" Then
                                usedBy &= "Profiles: " & row2("profiles").ToString
                            End If
                            If usedBy = "" Then
                                usedBy = "--"
                            End If

                            html.Append(ItemRow(customerID, row2("id"), row2("name"), row2("proxy"), usedBy))
                        Next

                        html.Append("      </tbody>
                                       </table>
                                   </td></tr>")
                    Next
                    html.Append(
                          "  </tbody>" &
                          "</table>")

                End If


                Return html1.ToString & "<div Class='grid_regular borderRadius shadow-normal'>" &
                html.ToString &
                "</div>"
            Case Else
                Return ""
        End Select
    End Function

    Private Shared Function ZoneRow(CustomerID As Integer, ID As Integer, Name As String, Count As Integer) As String
        Return "<tr Class=""gridRow"" data-rowid=""" & ID & """ onclick=""tableCollapseRow(this,'next')"">
                                        <td>" & Name & "</td>
                                        <td class='text-center'>" & Count & "</td>
                                        <td><a href='javascript:void(0)' class='btn btn-xxs btn-primary round fr cb' onclick='addProxy(" & ID & ", this, " & CustomerID & ")'>Add proxy</a></td>
                                   </tr>"
    End Function
    Private Shared Function ItemRow(CustomerID As Integer, ID As Integer, Name As String, Proxy As String, UsedBy As String) As String
        Return "<tr Class=""gridRow"" data-rowid=""" & ID & """ onclick=""gridToggleRow(this)"">
                                        <td>" & Name & "</td>
                                        <td Class=""text-center d-none d-lg-table-cell"">" & Proxy & "</td>
                                        <td>" & UsedBy & "</td>
                                        <td class='text-right'><a href='javascript:void(0)' class='text-danger' onclick='proxyRemovePre(" & ID & "," & CustomerID & ")'>Remove</a></td>
                                   </tr>"
    End Function

    Public Shared Function SaveItem(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        If ReqParams("type") = 6 Then 'external
            Dim ec As New ExchangeService.TokensExchangeServiceClient()


            Dim req As New ExchangeService.UpdateCarouselAccountsRequest
            req.Accounts = New ExchangeService.ExchangeAccountInfo() {New ExchangeService.ExchangeAccountInfo}
            req.Accounts(0).Id = ReqParams("id")
            req.Accounts(0).Proxy = New ExchangeService.ProxyAccount With {.RawData = ReqParams("value")}
        End If

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveProxy", New SqlClient.SqlParameter() {
                                           New SqlClient.SqlParameter("@id", ReqParams("id")),
                                           New SqlClient.SqlParameter("@name", ReqParams("name")),
                                           New SqlClient.SqlParameter("@proxy", ReqParams("value"))})

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function CheckProxy(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim ret As Boolean = SessionBasket.ProxyCheck(ReqParams("proxy"))
        If ret Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            DB.ExecuteDT(CN, "spSaveProxyStatus", New SqlClient.SqlParameter() {
                         New SqlClient.SqlParameter("@proxy", ReqParams("proxy")),
                         New SqlClient.SqlParameter("@name", ReqParams("name")),
                         New SqlClient.SqlParameter("@status", 0),
                         New SqlClient.SqlParameter("@id", ReqParams("id"))})
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(ret.ToString)
        Return res
    End Function

    Public Shared Function Remove(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim ID As Integer = ReqParams("id")

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        DB.ExecuteDT(CN, "spSaveProxy", New SqlClient.SqlParameter() {New SqlClient.SqlParameter("@id", ReqParams("id")), New SqlClient.SqlParameter("@proxy", "")})

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function CreateZone(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CustomerID As Integer = ReqParams("customerID"),
            Name As String = ReqParams("name")


        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveProxyZone", New SqlClient.SqlParameter() {New SqlClient.SqlParameter("@id", -1), New SqlClient.SqlParameter("@customerID", CustomerID), New SqlClient.SqlParameter("@name", Name)})

        SessionBasket.ProxyZones(CustomerID) = Nothing

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(ZoneRow(CustomerID, DT.Rows(0)("id"), Name, 0) &
                               "<tr class='animated slideDown animated-fast'>
                                    <td colspan='3'>
                                       <Table Class=""cell-valignMiddle tlf"">
                                           <thead>
                                               <th>Name</th>
                                               <th class=""text-center d-none d-lg-table-cell"">Proxy</th>
                                               <th></th>
                                           </thead>
                                           <tbody></tbody>
                                       </table>
                                   </td></tr>")
        Return res
    End Function

    Public Shared Function CreateProxy(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim ZoneID As Integer = ReqParams("zoneID"),
            Name As String = ReqParams("name"),
            Url As String = ReqParams("bpurl"),
            CustomerID As Integer = ReqParams("customerID")


        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", -1))
        params.Add(New SqlParameter("@zoneID", ZoneID))
        params.Add(New SqlParameter("@name", Name))
        params.Add(New SqlParameter("@proxy", Url))

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveProxy", params.ToArray)

        SessionBasket.ProxyZones(CustomerID) = Nothing

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(ItemRow(CustomerID, DT.Rows(0)("id"), Name, Url, ""))
        Return res
    End Function

End Class
