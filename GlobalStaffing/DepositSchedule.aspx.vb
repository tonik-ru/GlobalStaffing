Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports VaultClient

Public Class DepositSchedule
    Inherits PageBase



    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If
            If Context.Items("ajaxProcessed") = 1 Then
                Exit Sub
            End If
            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If


            If Page.IsPostBack = False Then
                If SessionBasket.DepositSchedule.Select("active=1").Length > 0 Then
                    hTabActive.Value = "Transfers"
                Else
                    hTabActive.Value = "Deposits"
                End If

                txtTransferFromDate.Text = Today.AddMonths(-3)
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try

    End Sub

    Private Sub DepositSchedule_Init(sender As Object, e As EventArgs) Handles Me.Init
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            If Request.Params("action") <> "" Then
                'ajax logic

                Select Case Request.Params("action")
                    Case "search"
                        Dim html As String = BuildGrid(Request.Params("type"))
                        Controls.Clear()
                        Response.Clear()
                        Response.Write(html)
                    Case "edit"
                        Response.Clear()
                        Response.Write(BuildEditDeposit(Request.Params("id")))
                        Response.End()
                    Case "save"
                        Response.Clear()
                        Dim id As String = Request.Params("id")
                        SaveDeposit(id, Request.Params("cboFrom"), Request.Params("cboPlaid"), Request.Params("cboTo"), Request.Params("txtMinBalance"), Request.Params("txtTransferAmount"), Request.Params("txtFrequency"))
                        Response.End()
                    Case "remove"
                        Response.Clear()
                        Dim id As String = Request.Params("id")
                        SaveDeposit(id, 0, Request.Params("cboPlaid"), Request.Params("cboTo"), Request.Params("txtMinBalance"), Request.Params("txtTransferAmount"), Request.Params("txtFrequency"))
                        Response.End()
                    Case "checkProxy"
                        Dim ret As Boolean = SessionBasket.ProxyCheck(Request.Params("value"))
                        Response.Clear()
                        Response.Write(ret.ToString)
                        Response.End()
                    Case "activeFlag"
                        Response.Clear()
                        SaveDepositActiveFlag(Request.Params("id"), Request.Params("flag"))
                        Response.End()
                    Case "download"
                        download
                End Select

                Context.Items("ajaxProcessed") = 1
                Exit Sub
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Sub Download()
        Dim output As New StringBuilder
        Dim filename As String = ""

        filename = "transfers.csv"

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        If txtTransferFromDate.Text <> "" Then params.Add(New SqlParameter("@fromDt", txtTransferFromDate.Text))
        If txtTransferToDate.Text <> "" Then params.Add(New SqlParameter("@toDt", txtTransferToDate.Text))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetDepositTransactions", params.ToArray)

        output.AppendLine("Date,Company,From,Satus,Amount,Balance")
        For Each R As DataRow In DT.Rows
            Dim status As String = ""
            Select Case R("confirmStatus")
                Case 1
                    status = "pending"
                Case 2
                    status = "complete"
                Case 4
                    status = "withdrawing"
                Case 5
                    status = "processing"
            End Select

            output.AppendLine(
                                CSVReady(R("createDate").ToString) & "," &
                                CSVReady(R("company").ToString) & "," &
                                CSVReady(R("fromBankName")) & "," &
                                CSVReady(status) & "," &
                                CSVReady(R("transferAmount")) & "," &
                                CSVReady(R("startingBalance") - R("transferAmount"))
                            )

        Next

        Response.Clear()
        If output.Length > 0 Then
            Response.Buffer = True
            Response.AddHeader("Content-Length", output.Length)
            Response.AddHeader("content-disposition", "attachment;filename=" & filename)
            Response.Charset = ""
            Response.ContentType = "text/csv" '"application/text"
            Response.Output.Write(output.ToString)
            Response.Flush()
            Response.End()
        End If
    End Sub

    Private Function CSVReady(Text As String) As String
        Return """" & Text.Replace("""", """""").Replace(vbCr, " ").Replace(vbLf, " ") & """"
    End Function

    Private Function SaveDepositActiveFlag(ID As Integer, Flag As Integer) As Boolean
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", ID))
        params.Add(New SqlParameter("@active", Flag))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))

        Dim DT = DB.ExecuteDT(CN, "spSaveDepositSchedule", params.ToArray)
        SessionBasket.DepositSchedule = Nothing

        Return True
    End Function

    Private Function SaveDeposit(ID As String, fromAppID As String, fromBankID As String, toAppID As String, minBalance As String, transferAmount As String, frequency As String) As Boolean
        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = ID = -1

        If fromAppID <> "0" Then
            If String.IsNullOrEmpty(fromAppID) Then errors.Add(New DataItem With {.ID = "cboFrom", .Value = "From is required"})
            'If String.IsNullOrEmpty(toAppID) AndAlso toType <> "1" Then errors.Add(New DataItem With {.ID = "cboTo", .Value = "To Bank is required"})  'not kept in sendwyre
            If Val(frequency) < 1 Then errors.Add(New DataItem With {.ID = "txtFrequency", .Value = "Frequency is required"})
            If Val(minBalance) < 1 AndAlso Val(transferAmount) < 11 Then errors.Add(New DataItem With {.ID = "txtTransferAmount", .Value = "Transfer Amount must be greater than 10 or Minimum Balance must be defined"})

            Dim app As DataRow = Nothing
            If errors.Count = 0 Then
                app = SessionBasket.Apps.Select("id = " & fromAppID)(0)
                Select Case Val(app("exchangeID").ToString)
                    Case ExchangeService.Exchange.SendWyre, ExchangeService.Exchange.SendWyreExternal
                        If String.IsNullOrEmpty(fromBankID) Then
                            Dim match = System.Text.RegularExpressions.Regex.Match(app("bankName"), "^(.*)(?'mask'\d\d\d\d)$")
                            If match.Success Then
                                Dim rows As DataRow() = SessionBasket.Plaids.Tables("Account").Select("isnull(maskCustom,mask) = '" & match.Groups("mask").Value & "'")
                                If rows.Count > 0 Then
                                    fromBankID = rows(0)("tokenID")
                                End If
                            End If
                        End If

                        If String.IsNullOrEmpty(fromBankID) Then errors.Add(New DataItem With {.ID = "cboPlaid", .Value = "From Bank is required. No matching bank found"})
                End Select
            End If

            If errors.Count = 0 AndAlso fromBankID <> "" Then
                Dim plaid As DataRow = SessionBasket.Plaids.Tables("Plaid").Select("id = " & fromBankID)(0)

                Dim banks As List(Of DataItem) = Nothing
                banks = SessionBasket.ExchangeBankAccounts(ExchangeService.Exchange.SendWyre, app("apiKey").ToString, app("secretKeyID").ToString, app("proxy").ToString)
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
                    errors.Add(New DataItem With {.ID = "cboPlaid", .Value = "Bank Acount wasn't found"})
                End If
            End If
        End If


        If errors.Count = 0 Then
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
            params.Add(New SqlParameter("@fromAppID", fromAppID))
            If fromBankID <> "" Then params.Add(New SqlParameter("@fromPlaidTokenID", fromBankID))
            If toAppID <> "" Then params.Add(New SqlParameter("@toAppID", toAppID))
            params.Add(New SqlParameter("@minBalance", minBalance))
            params.Add(New SqlParameter("@transferAmount", transferAmount))
            params.Add(New SqlParameter("@frequency", frequency))


            Dim DT = DB.ExecuteDT(CN, "spSaveDepositSchedule", params.ToArray)
            ID = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.DepositSchedule = Nothing

            If fromAppID <> "0" Then 'not delete
                DT = SessionBasket.DepositSchedule
                Dim rows = DT.Select("id=" & ID)
                If rows.Count > 0 Then
                    Response.Write(BuildDepositGridRow(rows(0), newRow))
                End If
            End If

            Return True
        Else
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 300
            Return False
        End If
    End Function

    'Private Function SaveSendWyre(Delete As Boolean, Id As Integer, Company As String, Proxy As String, APIkey As String, SecretKey As String) As Boolean
    '    Dim errors As New List(Of DataItem)
    '    Dim newRow As Boolean = Id = -1

    '    If Not Delete Then
    '        If String.IsNullOrEmpty(Company) Then errors.Add(New DataItem With {.ID = "txtCompany", .Value = "Company is required"})
    '        If String.IsNullOrEmpty(APIkey) Then errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = "API Key is required"})
    '    End If


    '    If errors.Count = 0 Then
    '        If String.IsNullOrEmpty(SecretKey) = False Then
    '            Dim vault As New DataManager(Nothing) With {
    '                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
    '                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
    '                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

    '            If Id > 0 Then
    '                Dim R As DataRow = SessionBasket.DepositSendWyre(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Tables("SendWyre").Select("id = " & Id)(0)
    '                Dim extKey As String = R("sendWyreSecretKeyID").ToString
    '                If String.IsNullOrEmpty(extKey) = False Then
    '                    vault.RemoveData(New StorageKey(extKey))
    '                End If
    '            End If

    '            Dim temp As IStorageKey = vault.AddString(SecretKey.Trim)
    '            SecretKey = temp.EncodedKey
    '        End If

    '        Dim params As New List(Of SqlParameter)
    '        params.Add(New SqlParameter("@id", Id))
    '        If Not Delete Then
    '            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
    '        Else
    '            params.Add(New SqlParameter("@customerID", 0))
    '        End If
    '        If String.IsNullOrEmpty(APIkey) = False Then params.Add(New SqlParameter("@sendWyreApiKey", APIkey.Trim))
    '        If String.IsNullOrEmpty(SecretKey) = False Then params.Add(New SqlParameter("@sendWyreSecretKeyID", SecretKey))
    '        If String.IsNullOrEmpty(Proxy) = False Then params.Add(New SqlParameter("@sendWyreProxy", Proxy.Trim))
    '        If String.IsNullOrEmpty(Company) = False Then params.Add(New SqlParameter("@company", Company.Trim))


    '        Dim DT = DB.ExecuteDT(CN, "spSaveDepositSendWyre", params.ToArray)
    '        Id = DT.Rows(0).Item("id") 'refresh if new record

    '        SessionBasket.DepositSendWyre(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing

    '        If Delete = False Then 'not delete
    '            DT = SessionBasket.DepositSendWyre(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Tables("SendWyre")
    '            Dim rows = DT.Select("id=" & Id)
    '            If rows.Count > 0 Then
    '                Response.Write(BuildLinkGridRow(rows(0), newRow))
    '            End If
    '        End If

    '        Return True
    '    Else
    '        Dim js As New JavaScriptSerializer()
    '        js.RecursionLimit = 500
    '        Response.Write(js.Serialize(errors))
    '        Response.StatusCode = 300
    '        Return False
    '    End If


    'End Function

    Public Function BuildGrid(Type As Integer) As String
        Dim html As New StringBuilder

        If Type = 1 Then 'deposit schedule
            html.Append(
                    "    <Table id='depositTable' Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th>Company</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">From</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">To</th>" &
                    "            <th Class=""text-center d-none d-sm-table-cell"">Last Run</th>" &
                    "            <th Class=""text-center d-none d-sm-table-cell"">Min Balance</th>" &
                    "            <th Class=""text-center d-none d-sm-table-cell"">Amount</th>" &
                    "            <th Class=""text-center d-none d-sm-table-cell"">Frequency</th>" &
                    "            <th Class=""text-center d-none d-sm-table-cell"">Balance Check</th>" &
                    "            <th Class=""text-center d-none d-sm-table-cell"">Last Balance</th>" &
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

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            If Request.Params("txtTransferFromDate") <> "" Then params.Add(New SqlParameter("@fromDt", Request.Params("txtTransferFromDate")))
            If Request.Params("txtTransferToDate") <> "" Then params.Add(New SqlParameter("@toDt", Request.Params("txtTransferToDate")))
            Dim DT As DataTable = DB.ExecuteDT(CN, "spGetDepositTransactions", params.ToArray)

            Dim sumAll = DT.Compute("Sum(transferAmount)", String.Empty)
            Dim sumPending = DT.Compute("Sum(transferAmount)", "confirmStatus = 1 or confirmStatus = 4")
            If sumAll Is DBNull.Value Then sumAll = 0
            If sumPending Is DBNull.Value Then sumPending = 0

            html.Append("<div Class='grid_regular borderRadius shadow-normal'>")
            html.AppendLine("<div class='trans_resultsHead'>")
            html.Append("<div class='trans_resLine left'><span><span class='muted'>Transactions</span> " & DT.Rows.Count & "</span></div>")
            html.Append("<div class='trans_resLine left'><span><span class='muted'>Total</span> " & FormatCurrency(Val(sumAll)) & "</span></div>")
            html.Append("<div class='trans_resLine left'><span><span class='muted'>Pending</span> " & FormatCurrency(Val(sumPending)) & "</span></div>")
            html.Append("<div class='trans_resLine right'><a href=""javascript:void(download())"" class='btn btn-secondary btn-sm black wire downloadCSV'>Download</a></div>")
            html.AppendLine("</div>")

            html.Append("<div class='recSearchWrp partofTblStyl'>")
            html.Append("<span data-icon='<svg class=""icon-search-find""><use xlink:href=""/content/icons/icons.svg#icon-search-find""></use></svg>'><svg class='icon-search-find'><use xlink:href='/content/icons/icons.svg#icon-search-find'></use></svg></span>")
            html.Append("<input type='text' id='recSearch' class='recSearch form-control' onkeyup=""searchTable('scheduleDepositTable')"" onpaste=""searchTable('scheduleDepositTable')"" placeholder='Search...'/>")
            html.Append("</div>")

            html.Append(
                    "    <Table id='scheduleDepositTable' Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th>Date</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">Company</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">From</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">Status</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">Amount</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">Balance</th>" &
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

        Return html.ToString
    End Function

    Private Function BuildTransferGridRow(R As DataRow, IncludeRow As Boolean) As String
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

    Private Function BuildDepositGridRow(R As DataRow, IncludeRow As Boolean) As String
        Dim lastRun As String = ""
        Dim lastCheck As String = ""
        If R("lastRun").ToString <> "" Then
            lastRun = CDate(R("lastRun")).ToShortDateString
        Else
            lastRun = "--"
        End If
        If R("lastCheck").ToString <> "" Then
            lastCheck = CDate(R("lastCheck")).ToShortDateString
        Else
            lastCheck = "--"
        End If
        If R("lastError").ToString <> "" Then
            lastRun &= "<span class='gridErrorSymb' data-tooltip='" & Left(R("lastError").ToString, 200) & "'><svg class='icon-exclamation-triangle'><use xlink:href='/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span>"
        End If

        If Common.ConvertInteger(R("fromExchange")) > 0 Then
            Return _
                If(IncludeRow, "<tr Class=""gridRow " & If(Common.ConvertBoolean(R("active")), "", "deactive") & """ onclick=""gridToggleRow(this)"">", "") &
                "                <td class='nowrap'>" & R("fromName").ToString & "</td>" &
                "                <td class='nowrap'>" & R("fromBankName") & "</td>" &
                "                <td class='nowrap'>" & R("toBankName") & "</td>" &
                "                <td class=""text-center d-none d-sm-table-cell"">" & lastRun & "</td>" &
                "                <td class=""text-center d-none d-sm-table-cell"">" & FormatCurrency(Common.ConvertDecimal(R("minBalance"))) & "</td>" &
                "                <td class=""text-center d-none d-sm-table-cell"">" & If(R("transferAmount").ToString <> "", FormatCurrency(R("transferAmount")), "any") & "</td>" &
                "                <td Class=""text-center d-none d-sm-table-cell"">" & R("frequency") & " days</td>" &
                "                <td Class=""text-center d-none d-sm-table-cell"">" & lastCheck & "</td>" &
                "                <td Class=""text-center d-none d-sm-table-cell"">" & If(R("fromBankBalance") Is DBNull.Value, "--", FormatCurrency(R("fromBankBalance"))) & "</td>" &
                "                <td Class=""action"">" &
                "                    <div Class=""grid_tbl_actions"" onclick=""toggleActive(this,'',true)"">" &
                "                        <svg class=""icon-caret-down""><use xlink:href=""/content/icons/icons.svg#icon-caret-down""></use></svg>" &
                "                        <div class=""tbl_actMega borderRadius shadow-popup"">" &
                "                            <a href = ""javascript:void(0)"" onclick=""gridEditRow(this, '" & R("id") & "', 0, 600)"" data-load=""scheduleDepSet()"">Edit</a>" &
                "                            <a href = ""javascript:void(0)"" onclick=""gridEditRow(document.getElementById('butAddNew'), '-1'," & R("id") & ", 600)"">Clone</a>" &
                "                            <a href = ""javascript:void(0)"" onclick=""gridRowRemove(this, '" & R("id") & "')"" Class=""remove"">Remove</a>" &
                "                            <a href = ""javascript:void(0)"" onclick=""changeActive(this, " & R("id") & "," & If(Common.ConvertBoolean(R("active")), "0", "1") & ")"">" & If(Common.ConvertBoolean(R("active")), "Deactivate", "Activate") & "</a>" &
                "                            <hr/>ID: " & R("id") &
                "                        </div>" &
                "                    </div>" &
                "                </td>" &
                If(IncludeRow, "</tr>", "")
        Else
            Return _
                If(IncludeRow, "<tr Class=""gridRow " & If(Common.ConvertBoolean(R("active")), "", "deactive") & """ onclick=""gridToggleRow(this)"">", "") &
                "                <td class='nowrap'>Wallet</td>" &
                "                <td class='nowrap'>" & R("fromBankName") & " " & Right(R("fromBankID"), 4) & "</td>" &
                "                <td class='nowrap'>USDC</td>" &
                "                <td class=""text-center d-none d-sm-table-cell"">" & If(R("lastRun").ToString <> "", CDate(R("lastRun")).ToShortDateString, "--") & "</td>" &
                "                <td class=""text-center d-none d-lg-table-cell"">" & FormatCurrency(Common.ConvertDecimal(R("minBalance"))) & "</td>" &
                "                <td class=""text-center d-none d-lg-table-cell"">" & If(R("transferAmount").ToString <> "", FormatCurrency(R("transferAmount")), "any") & "</td>" &
                "                <td Class=""text-center d-none d-lg-table-cell"">" & R("frequency") & " days</td>" &
                "                <td Class=""text-center d-none d-sm-table-cell"">" & lastCheck & "</td>" &
                "                <td Class=""text-center d-none d-lg-table-cell"">--</td>" &
                "                <td Class=""action"">" &
                "                    <div Class=""grid_tbl_actions"" onclick=""toggleActive(this,'',true)"">" &
                "                        <svg class=""icon-caret-down""><use xlink:href=""/content/icons/icons.svg#icon-caret-down""></use></svg>" &
                "                        <div class=""tbl_actMega borderRadius shadow-popup"">" &
                "                            <a href = ""javascript:void(0)"" onclick=""gridEditRow(this, '" & R("id") & "', 0, 600)"" data-load=""scheduleDepSet()"">Edit</a>" &
                "                            <a href = ""javascript:void(0)"" onclick=""gridEditRow(document.getElementById('butAddNew'), '-1'," & R("id") & ", 600)"">Clone</a>" &
                "                            <a href = ""javascript:void(0)"" onclick=""gridRowRemove(this, '" & R("id") & "')"" Class=""remove"">Remove</a>" &
                "                            <a href = ""javascript:void(0)"" onclick=""changeActive(this, " & R("id") & "," & If(Common.ConvertBoolean(R("active")), "0", "1") & ")"">" & If(Common.ConvertBoolean(R("active")), "Deactivate", "Activate") & "</a>" &
                "                            <hr/>ID: " & R("id") &
                "                        </div>" &
                "                    </div>" &
                "                </td>" &
                If(IncludeRow, "</tr>", "")
        End If
    End Function

    Private Function BuildEditDeposit(ID As String) As String
        Dim DT As DataTable = SessionBasket.DepositSchedule()
        Dim R As DataRow = Nothing
        If ID <> "-1" AndAlso ID <> "" Then
            R = DT.Select("id=" & ID)(0)
        ElseIf Val(Request.Params("clonefromid")) > 0 Then
            R = DT.Select("id=" & Request.Params("clonefromid"))(0)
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
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>From:</label><div class='col-sm-9'>")
        html.Append("<select id='cboFrom' name='cboFrom' class='form-control mr-1' onchange='scheduleDepSet()'><option value=''>Select One</option>")
        For Each X As DataRow In SessionBasket.Apps.Select("exchangeID > 0")
            Dim exchange As String = "0"
            Select Case Val(X("exchangeID").ToString)
                Case ExchangeService.Exchange.SendWyre, ExchangeService.Exchange.SendWyreExternal
                    exchange = 3
            End Select
            html.Append("<option value='" & X("id") & "'" & If(X("id").ToString = R("fromAppID").ToString, " selected ", "") & " data-id='" & exchange & "'>" & X("name") & "</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Bank:</label><div class='col-sm-9'>")
        html.Append("<select id='cboPlaid' name='cboPlaid' class='form-control mr-1'><option value=''>< Auto Select ></option>")
        For Each aR In SessionBasket.Plaids.Tables("Plaid").Rows
            html.Append("<option value='" & aR("id") & "' " & If(aR("id").ToString = R("fromPlaidTokenID").ToString, " selected='selected' ", "") & ">" & aR("name") & "</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>To:</label><div class='col-sm-9'>")
        html.Append("<select id='cboTo' name='cboTo' class='form-control mr-1'><option value=''>" & SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.DisplayName & "</option>")
        html.Append("</select></div></div>")

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Min Balance:</label><div class='col-sm-9'> <div class='input_extrabtn short-1char front'><a>$</a><input type='number' id='txtMinBalance' name='txtMinBalance' class='form-control' value='" & R("minBalance").ToString & "' placeholder='<optional>' data-tooltip='Minimum Balance to keep in the account'/></div> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Transfer Amount:</label><div class='col-sm-9'> <div class='input_extrabtn short-1char front'><a>$</a><input type='number' min='1' step='1' id='txtTransferAmount' name='txtTransferAmount' class='form-control' value='" & R("transferAmount").ToString & "' placeholder='<optional>' data-tooltip='Fixed Amount to transfer'/></div> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Every:</label><div class='col-sm-9'> <div class='input_extrabtn short'><input type='number' id='txtFrequency' name='txtFrequency' class='form-control' value='" & R("frequency").ToString & "'/> <a>days</a></div> </div></div>")


        html.Append("</div>") 'end col-lg-6 col-sm-12
        'html.Append("<div class='col-lg-6 col-sm-12'>")
        'html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>"

    End Function

End Class