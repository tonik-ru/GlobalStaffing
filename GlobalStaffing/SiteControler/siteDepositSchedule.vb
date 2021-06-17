Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization

Public Class siteDepositSchedule
    Public Shared Function Search(Request As HttpRequestMessage) As HttpResponseMessage
        Dim html As New StringBuilder
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim Type As String = ReqParams("type")

        If Type = 1 Then 'deposit schedule
            html.Append(
                    "    <Table id='depositTable' Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th>App</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Source") & "</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "To") & "</th>" &
                    "            <th Class=""text-center d-none d-sm-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Processed") & "</th>" &
                    "            <th Class=""text-center d-none d-sm-table-cell nowrap"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Min Balance") & "</th>" &
                    "            <th Class=""text-center d-none d-sm-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Amount") & "</th>" &
                    "            <th Class=""text-center d-none d-sm-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Frequency") & "</th>" &
                    "            <th Class=""text-center d-none d-sm-table-cell nowrap"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Bank Balance") & "</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")

            Dim DT As DataTable = SessionBasket.DepositSchedule
            For Each R As DataRow In DT.Rows
                html.Append(BuildDepositGridRow(R, True))
            Next
            html.Append(
                    "        </tbody>" &
                    "    </table>")


        ElseIf Type = 2 Then 'transfers
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            If ReqParams("txtTransferFromDate") <> "" Then params.Add(New SqlParameter("@fromDt", ReqParams("txtTransferFromDate")))
            If ReqParams("txtTransferToDate") <> "" Then params.Add(New SqlParameter("@toDt", ReqParams("txtTransferToDate")))
            Dim DT As DataTable = DB.ExecuteDT(CN, "spGetDepositTransactions", params.ToArray)

            Dim sumAll = DT.Compute("Sum(transferAmount)", String.Empty)
            Dim sumPending = DT.Compute("Sum(transferAmount)", "confirmStatus = 1 or confirmStatus = 4")
            If sumAll Is DBNull.Value Then sumAll = 0
            If sumPending Is DBNull.Value Then sumPending = 0

            html.Append("<div Class='grid_regular borderRadius shadow-normal'>")
            html.AppendLine("<div class='trans_resultsHead'>")
            html.Append("<div class='trans_resLine left'><span><span class='muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Transactions") & "</span> " & DT.Rows.Count & "</span></div>")
            html.Append("<div class='trans_resLine left'><span><span class='muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Total") & "</span> " & FormatCurrency(Val(sumAll)) & "</span></div>")
            html.Append("<div class='trans_resLine left'><span><span class='muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Pending") & "</span> " & FormatCurrency(Val(sumPending)) & "</span></div>")
            html.Append("<div class='trans_resLine right'><a href=""javascript:void(download())"" class='btn btn-secondary btn-sm black wire downloadCSV'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Download") & "</a></div>")
            html.AppendLine("</div>")

            html.Append("<div class='recSearchWrp partofTblStyl'>")
            html.Append("<span data-icon='<svg class=""icon-search-find""><use xlink:href=""/content/icons/icons.svg#icon-search-find""></use></svg>'><svg class='icon-search-find'><use xlink:href='/content/icons/icons.svg#icon-search-find'></use></svg></span>")
            html.Append("<input type='text' id='recSearch' class='recSearch form-control' onkeyup=""searchTable('scheduleDepositTable')"" onpaste=""searchTable('scheduleDepositTable')"" placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "pSearch") & "' autocomplete='off'/>")
            html.Append("</div>")

            html.Append(
                    "    <Table id='scheduleDepositTable' Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th>Date</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "App") & "</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Source") & "</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Status") & "</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Amount") & "</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Balance") & "</th>" &
                    "        </thead>" &
                    "        <tbody>")

            For Each R As DataRow In DT.Rows
                html.Append(BuildTransferGridRow(R, True))
            Next
            html.Append(
                    "        </tbody>" &
                    "    </table>")
            html.Append("</div>") 'end grid_regular

        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(html.ToString)
        Return res
    End Function
    Private Shared Function BuildDepositGridRow(R As DataRow, IncludeRow As Boolean) As String
        Dim lastRun As String = ""
        Dim lastCheck As String = ""
        If R("lastRun").ToString <> "" Then
            lastRun = CDate(R("lastRun")).ToShortDateString
        Else
            lastRun = "--"
        End If
        If R("lastCheck").ToString <> "" Then
            If R("fromBankBalance").ToString <> "" Then
                lastCheck = FormatCurrency(R("fromBankBalance")) & "<br/><span class='muted'>" & CDate(R("lastCheck")).ToShortDateString & "</span>"
            Else
                lastCheck = "--"
            End If
        Else
            lastCheck = "--"
        End If
        If Val(R("transferAmount").ToString) = 0 AndAlso Val(R("transferAmount")) = 0 Then
            lastRun = LabelMgr.GetText(LabelMgr.eType.Label, "Not Active - Amount needed") & "<br/><a href='javascript:void(0)' onclick='showSingleTransfer(" & R("id") & ")'>" & LabelMgr.GetText(LabelMgr.eType.Label, "One time Transfer") & "</a>"
        ElseIf R("lastError").ToString <> "" Then
            lastRun &= "<span class='gridErrorSymb' data-tooltip='" & Left(R("lastError").ToString, 200) & "'><svg class='icon-exclamation-triangle'><use xlink:href='/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span>"
        End If

        If Common.ConvertInteger(R("fromExchange")) > 0 Then
            Return _
                If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow " & If(Common.ConvertBoolean(R("active")), "", "deactive") & """ onclick=""gridToggleRow(this)"">", "") &
                "                <td class='nowrap'>" & R("fromName").ToString & "</td>" &
                "                <td class='nowrap'>" & R("fromBankName") & "</td>" &
                "                <td class='nowrap'>" & R("toBankName") & "</td>" &
                "                <td class=""text-center d-none d-sm-table-cell nowrap"">" & lastRun & "</td>" &
                "                <td class=""text-center d-none d-sm-table-cell"">" & FormatCurrency(Common.ConvertDecimal(R("minBalance"))) & "</td>" &
                "                <td class=""text-center d-none d-sm-table-cell"">" & If(R("transferAmount").ToString <> "", FormatCurrency(R("transferAmount")), "any") & "</td>" &
                "                <td Class=""text-center d-none d-sm-table-cell"">" & R("frequency") & " days</td>" &
                "                <td Class=""text-center d-none d-sm-table-cell"">" & lastCheck & "</td>" &
                "                <td Class=""action"">" &
                "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                        <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                            <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                            <a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditRow(this, '" & R("id") & "', 0, 600)"" data-load=""scheduleDepSet()"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Edit") & "</a>
                                            <a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditRow(this, '-1'," & R("id") & ", 600, '', '" & LabelMgr.GetText(LabelMgr.eType.Label, "Add New Deposit") & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Clone") & "</a>
                                            <a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""changeActive(this, 'd', " & R("id") & "," & If(Common.ConvertBoolean(R("active")), "0", "1") & ")"">" & If(Common.ConvertBoolean(R("active")), LabelMgr.GetText(LabelMgr.eType.Label, "Deactivate"), LabelMgr.GetText(LabelMgr.eType.Label, "Activate")) & "</a>
                                            <a href = ""javascript:void(0)"" class='gs_cm_item text-danger' data-name='" & R("fromName").ToString & "' onclick=""gridRowRemove(this, '" & R("id") & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Remove") & "</a>
                                        </div>
                                     </div>" &
                "                </td>" &
                If(IncludeRow, "</tr>", "")
        Else
            Return _
                If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow " & If(Common.ConvertBoolean(R("active")), "", "deactive") & """ onclick=""gridToggleRow(this)"">", "") &
                "                <td class='nowrap'>Wallet</td>" &
                "                <td class='nowrap'>" & R("fromBankName") & " " & Right(R("fromBankID"), 4) & "</td>" &
                "                <td class='nowrap'>USDC</td>" &
                "                <td class=""text-center d-none d-sm-table-cell"">" & If(R("lastRun").ToString <> "", CDate(R("lastRun")).ToShortDateString, "--") & "</td>" &
                "                <td class=""text-center d-none d-lg-table-cell"">" & FormatCurrency(Common.ConvertDecimal(R("minBalance"))) & "</td>" &
                "                <td class=""text-center d-none d-lg-table-cell nowrap"">" & If(R("transferAmount").ToString <> "", FormatCurrency(R("transferAmount")), "any") & "</td>" &
                "                <td Class=""text-center d-none d-lg-table-cell"">" & R("frequency") & " days</td>" &
                "                <td Class=""text-center d-none d-sm-table-cell"">" & lastCheck & "</td>" &
                "                <td Class=""action"">" &
                "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                        <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                            <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                            <a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditRow(this, '" & R("id") & "', 0, 600)"" data-load=""scheduleDepSet()"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Edit") & "</a>
                                            <a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditRow(this, '-1'," & R("id") & ", 600, '', '" & LabelMgr.GetText(LabelMgr.eType.Label, "Add New Deposit") & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Clone") & "</a>
                                            <a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""changeActive(this, 'd'," & R("id") & "," & If(Common.ConvertBoolean(R("active")), "0", "1") & ")"">" & If(Common.ConvertBoolean(R("active")), LabelMgr.GetText(LabelMgr.eType.Label, "Deactivate"), LabelMgr.GetText(LabelMgr.eType.Label, "Activate")) & "</a>
                                            <a href = ""javascript:void(0)"" class='gs_cm_item text-danger' data-name='" & R("fromBankName").ToString & "' onclick=""gridRowRemove(this, '" & R("id") & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Remove") & "</a>
                                        </div>
                                     </div>" &
                "                </td>" &
                If(IncludeRow, "</tr>", "")
        End If
    End Function

    Public Shared Function Edit(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim ID As String = ReqParams("id")

        Dim DT As DataTable = SessionBasket.DepositSchedule()
        Dim R As DataRow = Nothing
        If ID <> "-1" AndAlso ID <> "" Then
            R = DT.Select("id=" & ID)(0)
        ElseIf Val(ReqParams("clonefromid")) > 0 Then
            R = DT.Select("id=" & ReqParams("clonefromid"))(0)
        End If
        If R Is Nothing Then
            R = DT.NewRow
            R("frequency") = 1
        End If

        Dim errors As String = ""
        Dim html As New StringBuilder

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='" & LabelMgr.GetText(LabelMgr.eType.Label, "Close") & "'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>From:</label><div class='col-sm-9'>")
        html.Append("<select id='cboFrom' name='cboFrom' class='form-control mr-1' onchange='scheduleDepSet()'><option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose one") & "</option>")
        For Each X As DataRow In SessionBasket.Apps.Select("isnull(locked,0)=0 and secretKeyId is not null")
            Dim exchange As String = "0"
            Select Case Val(X("exchangeID").ToString)
                Case ExchangeService.Exchange.SendWyre
                    exchange = ExchangeService.Exchange.SendWyre
                Case ExchangeService.Exchange.Coinbase
                    exchange = ExchangeService.Exchange.Coinbase
            End Select
            html.Append("<option value='" & X("id") & "'" & If(X("id").ToString = R("fromAppID").ToString, " selected ", "") & " data-id='" & exchange & "'>" & X("name") & "</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Bank") & ":</label><div class='col-sm-9'>")
        html.Append("<select id='cboPlaid' name='cboPlaid' class='form-control mr-1'><option value=''>< " & LabelMgr.GetText(LabelMgr.eType.Label, "Auto Select") & " ></option>")
        For Each aR In SessionBasket.Plaids.Tables("Plaid").Rows
            html.Append("<option value='" & aR("id") & "' " & If(aR("id").ToString = R("fromPlaidTokenID").ToString, " selected='selected' ", "") & ">" & aR("name") & "</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "To") & ":</label><div class='col-sm-9'>")
        html.Append("<select id='cboTo' name='cboTo' class='form-control mr-1'><option value=''>" & SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.DisplayName & "</option>")
        html.Append("</select></div></div>")

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Min Balance") & ":</label><div class='col-sm-9'> <div class='input_extrabtn short-1char front'><a>$</a><input type='number' inputmode='decimal' id='txtMinBalance' name='txtMinBalance' class='form-control' value='" & R("minBalance").ToString & "' placeholder='<" & LabelMgr.GetText(LabelMgr.eType.Label, "pOptional") & ">' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Help, "depositMinBalance") & "'/></div> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Transfer Amount") & ":</label><div class='col-sm-9'> <div class='input_extrabtn short-1char front'><a>$</a><input inputmode='decimal' type='number' min='1' step='1' id='txtTransferAmount' name='txtTransferAmount' class='form-control' value='" & R("transferAmount").ToString & "' placeholder='<" & LabelMgr.GetText(LabelMgr.eType.Label, "pOptional") & ">' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Help, "depositFixedAmount") & "'/></div> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Every") & ":</label><div class='col-sm-9'> <div class='input_extrabtn short'><input inputmode='decimal' type='number' id='txtFrequency' name='txtFrequency' class='form-control' value='" & R("frequency").ToString & "'/> <a>" & LabelMgr.GetText(LabelMgr.eType.Label, "days") & "</a></div> </div></div>")


        html.Append("</div>") 'end col-lg-6 col-sm-12
        'html.Append("<div class='col-lg-6 col-sm-12'>")
        'html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent("<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>")
        Return res
    End Function
    Private Shared Function BuildTransferGridRow(R As DataRow, IncludeRow As Boolean) As String
        Dim status As String = ""
        Select Case R("confirmStatus")
            Case 1
                status = "pending"
            Case 2
                status = "complete"
            Case 3
                status = "cancelled"
            Case 4
                status = "withdrawing"
                Dim ec As New ExchangeService.TokensExchangeServiceClient()
                If Val(R("exchangeTicketid").ToString) > 0 Then
                    Dim res = ec.GetExchangeTaskStatus(R("exchangeTicketid"))
                    If res IsNot Nothing AndAlso res.Withdrawal IsNot Nothing Then
                        status &= "<br/><a href='https://dash.sendwyre.com/track/" & res.Withdrawal.TxId & "' target='_blank'>Status</a>"
                    End If
                End If
            Case 5
                status = "processing"
        End Select

        Return _
            If(IncludeRow, "<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td class='nowrap'>" & CDate(R("createDate")).ToShortDateString & "</td>" &
            "                <td class='nowrap'>" & R("name").ToString & "</td>" &
            "                <td class='nowrap'>" & R("bankName") & "</td>" &
            "                <td class='nowrap'>" & status & "</td>" &
            "                <td class='nowrap'>" & FormatCurrency(R("transferAmount")) & "</td>" &
            "                <td class='nowrap'>" & FormatCurrency(R("startingBalance") - R("transferAmount")) & "</td>" &
            If(IncludeRow, "</tr>", "")
    End Function

    Public Shared Function Save(Request As HttpRequestMessage, Delete As Boolean) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim errors As New List(Of DataItem)
        Dim ID As String = ReqParams("id"),
            fromAppID As String = ReqParams("cboFrom"),
            fromBankID As String = ReqParams("cboPlaid"),
            toAppID As String = ReqParams("cboTo"),
            minBalance As String = ReqParams("txtMinBalance"),
            transferAmount As String = ReqParams("txtTransferAmount"),
            frequency As String = ReqParams("txtFrequency")

        Dim newRow As Boolean = ID = -1

        If fromAppID <> "0" Then
            If String.IsNullOrEmpty(fromAppID) Then errors.Add(New DataItem With {.ID = "cboFrom", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "fromRequired")})
            'If String.IsNullOrEmpty(toAppID) AndAlso toType <> "1" Then errors.Add(New DataItem With {.ID = "cboTo", .Value = "To Bank is required"})  'not kept in sendwyre
            If Val(frequency) < 1 Then errors.Add(New DataItem With {.ID = "txtFrequency", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "frequencyRequired")})
            If Val(transferAmount) > 0 AndAlso Val(transferAmount) <= 15 Then errors.Add(New DataItem With {.ID = "txtTransferAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountMustBeMin2")})

            Dim app As DataRow = Nothing
            If errors.Count = 0 Then
                app = SessionBasket.Apps.Select("id = " & fromAppID)(0)
                Select Case Val(app("exchangeID").ToString)
                    Case ExchangeService.Exchange.SendWyre
                        If String.IsNullOrEmpty(fromBankID) Then
                            Dim match = System.Text.RegularExpressions.Regex.Match(app("bankName"), "^(.*)(?'mask'\d\d\d\d)$")
                            If match.Success Then
                                Dim rows As DataRow() = SessionBasket.Plaids.Tables("Account").Select("isnull(maskCustom,mask) = '" & match.Groups("mask").Value & "'")
                                If rows.Count > 0 Then
                                    fromBankID = rows(0)("tokenID")
                                End If
                            End If
                        End If

                        If String.IsNullOrEmpty(fromBankID) Then errors.Add(New DataItem With {.ID = "cboPlaid", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "bankRequired")})
                End Select
            End If

            If errors.Count = 0 AndAlso fromBankID <> "" Then
                Dim plaid As DataRow = SessionBasket.Plaids.Tables("Plaid").Select("id = " & fromBankID)(0)

                Dim banks As List(Of DataItem) = Nothing
                Dim proxy As String = SessionBasket.GetProxy(SessionBasket.CurrentVisitor.ActiveCustomer.ID, Val(app("proxyID").ToString), True)
                banks = SessionBasket.ExchangeBankAccounts(ExchangeService.Exchange.SendWyre, app("apiKey").ToString, app("secretKeyID").ToString, proxy)
                Dim foundPlaid As DataRow = Nothing
                If banks IsNot Nothing Then
                    For Each item As DataItem In banks
                        foundPlaid = plaid.GetChildRows("Account").FirstOrDefault(Function(x) (x("mask").ToString <> "" AndAlso item.Value.Contains(x("mask").ToString)) OrElse (x("maskCustom").ToString <> "" AndAlso item.Value.Contains(x("maskCustom").ToString)))
                        If foundPlaid IsNot Nothing Then
                            Exit For
                        End If
                    Next
                End If
                If foundPlaid Is Nothing Then
                    errors.Add(New DataItem With {.ID = "cboPlaid", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "bankMissing")})
                End If
            End If
        End If


        If errors.Count = 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim fromBankName As String = ""
            Dim fromPlaidID As String = ""
            If fromBankID <> "" AndAlso fromBankID.Contains("~") Then
                Dim parts As String() = Split(fromBankID, "~")
                fromBankID = parts(0)
                fromBankName = parts(1)
                fromPlaidID = parts(2)
            End If

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@fromAppID", If(Delete, "0", fromAppID)))
            If fromBankID <> "" Then params.Add(New SqlParameter("@fromPlaidTokenID", fromBankID))
            If toAppID <> "" Then params.Add(New SqlParameter("@toAppID", toAppID))
            params.Add(New SqlParameter("@minBalance", minBalance))
            params.Add(New SqlParameter("@transferAmount", transferAmount))
            params.Add(New SqlParameter("@frequency", frequency))


            Dim DT = DB.ExecuteDT(CN, "spSaveDepositSchedule", params.ToArray)
            ID = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.DepositSchedule = Nothing

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            If Not Delete Then 'not delete
                DT = SessionBasket.DepositSchedule
                Dim rows = DT.Select("id=" & ID)
                If rows.Count > 0 Then
                    res.Content = New StringContent(BuildDepositGridRow(rows(0), True))
                End If
            End If
            Return res
        Else
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If
    End Function

    Public Shared Function ActiveFlag(Request As HttpRequestMessage) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", ReqParams("id")))
        params.Add(New SqlParameter("@active", ReqParams("flag")))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))

        Dim DT = DB.ExecuteDT(CN, "spSaveDepositSchedule", params.ToArray)
        SessionBasket.DepositSchedule = Nothing

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function ScheduleSingleTransfer(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim errors As New List(Of DataItem)

        If Val(ReqParams("amount")) <= 15 Then
            errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountMustBeMin")})
        End If

        If errors.Count = 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@scheduleID", ReqParams("id")))
            pList.Add(New SqlParameter("@createDate", Now))
            pList.Add(New SqlParameter("@startingBalance", 0))
            pList.Add(New SqlParameter("@transferAmount", Val(ReqParams("amount"))))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
            Dim dtSave = DB.ExecuteDTAsync(CN, "spSaveDepositTransaction", pList.ToArray())


            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            Return res
        Else
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If
    End Function

End Class
