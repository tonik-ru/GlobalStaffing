Imports System.Data.SqlClient

Public Class blockedIPs
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Not Page.IsPostBack Then
                hTabActive.Value = "userBlock"
            ElseIf hAction.value = "unblock" Then
                UnblockCF()
            End If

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
            Dim DT As DataTable = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@blockedOnly", 1), New SqlParameter("@customerID", 0), New SqlParameter("@themeID", SessionBasket.CurrentTheme("").ID)})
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

    Private Sub UnblockCF()
        Dim email As String = ConfigurationManager.AppSettings.Item("cloudFlareEmail") '"r0cket.null@gmail.com"
        Dim api As String = ConfigurationManager.AppSettings.Item("cloudFlareAPI") '"23043d3a42e51f17d315ff2faf75f98e6f8d6"
        Dim accountID As String = ConfigurationManager.AppSettings.Item("cloudFlareAccount") '"f40c7a53992248ea07ffe4bcb6d10a98"

        Dim ser As Web.Script.Serialization.JavaScriptSerializer = New Web.Script.Serialization.JavaScriptSerializer()
        Dim wc As Net.WebClient

        If accountID = "" Then
            wc = New Net.WebClient
            wc.Headers(Net.HttpRequestHeader.ContentType) = "application/json"
            wc.Headers.Add("X-Auth-Key", api)
            wc.Headers.Add("X-Auth-Email", email)
            wc.Headers.Add(Net.HttpRequestHeader.UserAgent, "BBA")

            Dim wresult As String = wc.DownloadString("https://api.cloudflare.com/client/v4/accounts")
            Dim o As Object = ser.DeserializeObject(wresult)
            If TypeOf o Is Generic.Dictionary(Of String, Object) Then
                If CType(o, Generic.Dictionary(Of String, Object))("success") = "true" Then
                    Dim result As Object() = CType(o, Generic.Dictionary(Of String, Object))("result")
                    If result.Count > 0 Then
                        accountID = result(0)("id")
                    End If
                End If
            End If
        End If

        wc = New Net.WebClient
        wc.Headers(Net.HttpRequestHeader.ContentType) = "application/json"
        wc.Headers.Add("X-Auth-Key", api)
        wc.Headers.Add("X-Auth-Email", email)
        wc.Headers.Add(Net.HttpRequestHeader.UserAgent, "BBA")
        Try
            wc.UploadString("https://api.cloudflare.com/client/v4/accounts/" & accountID & "/firewall/access_rules/rules/" & hActionValue.Value, "DELETE")
        Catch ex As Net.WebException
            Dim sr As New IO.StreamReader(ex.Response.GetResponseStream())
            Dim inner As String = sr.ReadToEnd
            Throw New Exception(ex.Message & " - " & inner)
        End Try

        butCfBlock_Click(Me, EventArgs.Empty)
    End Sub
    Private Sub butCfBlock_Click(sender As Object, e As EventArgs) Handles butCfBlock.Click
        Try
            Dim email As String = ConfigurationManager.AppSettings.Item("cloudFlareEmail") '"r0cket.null@gmail.com"
            Dim api As String = ConfigurationManager.AppSettings.Item("cloudFlareAPI") '"23043d3a42e51f17d315ff2faf75f98e6f8d6"
            Dim accountID As String = ConfigurationManager.AppSettings.Item("cloudFlareAccount") '"f40c7a53992248ea07ffe4bcb6d10a98"

            Dim ser As Web.Script.Serialization.JavaScriptSerializer = New Web.Script.Serialization.JavaScriptSerializer()
            Dim wc As Net.WebClient

            If accountID = "" Then
                wc = New Net.WebClient
                wc.Headers(Net.HttpRequestHeader.ContentType) = "application/json"
                wc.Headers.Add("X-Auth-Key", api)
                wc.Headers.Add("X-Auth-Email", email)
                wc.Headers.Add(Net.HttpRequestHeader.UserAgent, "BBA")

                Dim wresult As String = wc.DownloadString("https://api.cloudflare.com/client/v4/accounts")
                Dim o As Object = ser.DeserializeObject(wresult)
                If TypeOf o Is Generic.Dictionary(Of String, Object) Then
                    If CType(o, Generic.Dictionary(Of String, Object))("success") = "true" Then
                        Dim result As Object() = CType(o, Generic.Dictionary(Of String, Object))("result")
                        If result.Count > 0 Then
                            accountID = result(0)("id")
                        End If
                    End If
                End If
            End If

            wc = New Net.WebClient
            wc.Headers(Net.HttpRequestHeader.ContentType) = "application/json"
            wc.Headers.Add("X-Auth-Key", api)
            wc.Headers.Add("X-Auth-Email", email)
            wc.Headers.Add(Net.HttpRequestHeader.UserAgent, "BBA")
            Dim res = wc.DownloadString("https://api.cloudflare.com/client/v4/accounts/" & accountID & "/firewall/access_rules/rules?page=1&per_page=1000&configuration.target=ip&configuration.value=" & txtIPAddress.Text)
            Dim rules = CType(ser.DeserializeObject(res), Generic.Dictionary(Of String, Object))("result")

            Dim html As New StringBuilder
            html.Append(
                    "<div class='grid_regular borderRadius shadow-normal'>" &
                    "    <Table Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th Class=""d-none d-sm-table-cell"">Date</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">IP</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Rule</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Reason</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")

            For Each rule As Dictionary(Of String, Object) In rules
                Dim dt As DateTime
                DateTime.TryParse(rule("modified_on"), dt)
                Dim notes As String = rule("notes")
                If notes.Contains(",") Then
                    notes = Left(notes, InStr(notes, ",") - 1)
                End If

                html.Append(
                    "<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">
                        <td>" & dt.ToShortDateString & "</td>
                        <td Class=""text-center d-none d-lg-table-cell"">" & rule("configuration")("value") & "</td>
                        <td Class=""text-center d-none d-lg-table-cell"">" & rule("mode") & "</td>
                        <td Class=""text-center d-none d-lg-table-cell"">" & notes & "</td>
                        <td Class=""action"">
                            <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                <div Class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                    <a href="" javascript:void(0)"" class='gs_cm_item' onclick=""unblockCFip(this,'" & rule("id") & "')"">Un-block</a>
                                </div>
                            </div>  
                        </td>
                    </tr>")
            Next

            divResultCfBlock.Controls.Add(New LiteralControl(html.ToString))
        Catch ex As Exception
            Master.ShowError(ex.ToString)
        End Try
    End Sub
End Class