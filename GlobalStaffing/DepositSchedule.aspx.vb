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
                ElseIf SessionBasket.DepositSchedule.Rows.Count > 0 Then
                    hTabActive.Value = "Deposits"
                Else
                    hTabActive.Value = "Links"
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
                        Dim id As String = Request.Params("id")
                        If id.StartsWith("link") Then
                            Response.Write(BuildEditLink(id.Replace("link", "")))
                        ElseIf id.StartsWith("depositB") Then
                            Response.Write(BuildEditDepositB(id.Replace("depositB", "")))
                        ElseIf id.StartsWith("depositW") Then
                            Response.Write(BuildEditDepositW(id.Replace("depositW", "")))
                        ElseIf id.StartsWith("plaidEdit") Then
                            Dim parts As String() = Split(id.Replace("plaidEdit", ""), "-")
                            Response.Write(BuildEditLinkName(parts(0), parts(1)))
                        End If
                        Response.End()
                    Case "save"
                        Response.Clear()
                        Dim id As String = Request.Params("id")
                        If id.StartsWith("link") Then
                            id = id.Replace("link", "")
                            SaveSendWyre(False, id, Request.Params("txtCompany"), Request.Params("txtProxy"), Request.Params("txtAPIkey"), Request.Params("txtSecretKey"))
                        ElseIf id.StartsWith("depositB") Then
                            id = id.Replace("depositB", "")
                            Dim destination As String = ""
                            Dim type As String = ""
                            Select Case Request.Params("DepositsTo")
                                Case "bank"
                                    destination = Request.Params("cboTo")
                                    type = 3
                                Case "wallet"
                                    destination = Request.Params("txtWallet")
                                    type = 2
                                Case "sendwyre"
                                    destination = ""
                                    type = 1
                                Case Else
                                    type = 0
                                    destination = ""
                            End Select
                            SaveDepositBank(id, Request.Params("cboSendWyre"), Request.Params("cboFrom"), type, destination, Request.Params("txtMinBalance"), Request.Params("txtTransferAmount"), Request.Params("txtFrequency"))
                        ElseIf id.StartsWith("depositW") Then
                            id = id.Replace("depositW", "")
                            SaveDepositWallet(id, Request.Params("txtWalletFrom"), Request.Params("cboCoinFrom"), Request.Params("txtPrivateKey"), Request.Params("txtMinBalance"))
                        ElseIf id.StartsWith("plaidEdit") Then
                            Dim parts As String() = Split(id.Replace("plaidEdit", ""), "-")
                            SaveLinkName(parts(0), parts(1))
                        End If
                        Response.End()
                    Case "remove"
                        Response.Clear()
                        Dim id As String = Request.Params("id")
                        If id.StartsWith("link") Then
                            id = id.Replace("link", "")
                            SaveSendWyre(True, id, Request.Params("txtCompany"), Request.Params("txtProxy"), Request.Params("txtAPIkey"), Request.Params("txtSecretKey"))
                        ElseIf id.StartsWith("depositB") Then
                            id = id.Replace("depositB", "")
                            SaveDepositBank(id, 0, Request.Params("cboFrom"), Request.Params("DepositsTo"), Request.Params("cboTo"), Request.Params("txtMinBalance"), Request.Params("txtTransferAmount"), Request.Params("txtFrequency"))
                        ElseIf id.StartsWith("depositW") Then
                            id = id.Replace("depositW", "")
                            SaveDepositWallet(id, "", Request.Params("cboCoinFrom"), Request.Params("txtPrivateKey"), Request.Params("txtMinBalance"))
                        ElseIf id.StartsWith("plaid") Then
                            id = id.Replace("plaid", "")
                            DB.ExecuteDT(CN, "spSavePlaidToken", New SqlParameter() {New SqlParameter("@id", id), New SqlParameter("@sendWyreID", 0)})
                        End If
                        Response.End()
                    Case "checkProxy"
                        Dim ret As Boolean = SessionBasket.ProxyCheck(Request.Params("value"))
                        Response.Clear()
                        Response.Write(ret.ToString)
                        Response.End()
                    Case "bankAccount"
                        Response.Clear()
                        If Val(Request.Params("id")) > 0 Then
                            Dim R As DataRow = SessionBasket.DepositSendWyre(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Tables("SendWyre").Select("id=" & Request.Params("id"))(0)
                            Response.Write(BanksHTML(R, ""))
                        End If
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

    Private Function SaveLinkName(ID As String, PlaidID As String) As String
        Dim errors As String = ""
        Dim html As New StringBuilder

        Dim R As DataRow = Nothing
        Dim RP As DataRow = Nothing
        Dim DT As DataTable = SessionBasket.DepositSendWyre(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Tables("SendWyre")

        R = DT.Select("id=" & ID)(0)
        RP = R.GetChildRows("Plaid").FirstOrDefault(Function(x) x("id") = PlaidID)

        For Each aR In RP.GetChildRows("Account")
            Dim newMask As String = Request.Params("txtPlaidAccount" & aR("id")).ToString.Trim

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", aR("id")))
            params.Add(New SqlParameter("@tokenID", PlaidID))
            If newMask <> "" Then params.Add(New SqlParameter("@maskCustom", newMask))

            DB.ExecuteDT(CN, "spSavePlaidAccount", params.ToArray)
        Next
        SessionBasket.DepositSendWyre(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing

        Return True
    End Function

    Private Function SaveDepositWallet(ID As String, fromBankID As String, fromBankName As String, SecretKey As String, minBalance As String) As Boolean
        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = ID = -1
        Dim deleteRow As Boolean = fromBankID = ""

        If errors.Count = 0 Then
            Dim keyID As String = ""
            If SecretKey <> "" Then
                Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                If Val(ID) > 0 Then
                    Dim R As DataRow = SessionBasket.DepositSchedule.Select("id=" & ID)(0)
                    If R("fromSecretKeyID").ToString <> "" Then
                        vault.RemoveData(New StorageKey(R("fromSecretKeyID").ToString))
                    End If
                End If

                Dim temp As IStorageKey = vault.AddString(SecretKey)
                keyID = temp.EncodedKey
            End If

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@fromBankID", fromBankID))
            params.Add(New SqlParameter("@fromBankName", fromBankName))
            If keyID <> "" Then
                params.Add(New SqlParameter("@fromSecretKeyID", keyID))
            End If
            params.Add(New SqlParameter("@toType", 2))
            params.Add(New SqlParameter("@toBankID", SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.Address))
            params.Add(New SqlParameter("@toBankName", "USDC"))
            If deleteRow Then
                params.Add(New SqlParameter("@sendWyreID", 0))
            End If
            params.Add(New SqlParameter("@minBalance", minBalance))

            Dim DT = DB.ExecuteDT(CN, "spSaveDepositSchedule", params.ToArray)
            ID = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.DepositSchedule = Nothing

            If deleteRow = False Then 'not delete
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
    Private Function SaveDepositBank(ID As String, sendWyreID As String, fromBankID As String, toType As String, toBankID As String, minBalance As String, transferAmount As String, frequency As String) As Boolean
        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = ID = -1

        If sendWyreID <> "0" Then
            If String.IsNullOrEmpty(sendWyreID) Then errors.Add(New DataItem With {.ID = "cboSendWyre", .Value = "SendWyre is required"})
            If String.IsNullOrEmpty(fromBankID) Then errors.Add(New DataItem With {.ID = "cboFrom", .Value = "From Bank is required"})
            If String.IsNullOrEmpty(toBankID) AndAlso toType <> "1" Then errors.Add(New DataItem With {.ID = "cboTo", .Value = "To Bank is required"})  'not kept in sendwyre
            If String.IsNullOrEmpty(frequency) Then errors.Add(New DataItem With {.ID = "txtFrequency", .Value = "Frequency is required"})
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

            Dim toBankName As String = ""
            If toBankID <> "" AndAlso toBankID.Contains("~") Then
                Dim parts As String() = Split(toBankID, "~")
                toBankID = parts(0)
                toBankName = parts(1)
            End If

            If toType = "2" Then 'wallet
                toBankName = "USDC"
            End If

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@sendWyreID", sendWyreID))
            params.Add(New SqlParameter("@fromPlaidTokenID", fromPlaidID))
            params.Add(New SqlParameter("@fromBankID", fromBankID))
            params.Add(New SqlParameter("@fromBankName", fromBankName))
            params.Add(New SqlParameter("@toType", toType))
            params.Add(New SqlParameter("@toBankID", toBankID))
            params.Add(New SqlParameter("@toBankName", toBankName))
            params.Add(New SqlParameter("@minBalance", minBalance))
            params.Add(New SqlParameter("@transferAmount", transferAmount))
            params.Add(New SqlParameter("@frequency", frequency))

            Dim DT = DB.ExecuteDT(CN, "spSaveDepositSchedule", params.ToArray)
            ID = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.DepositSchedule = Nothing

            If sendWyreID <> "0" Then 'not delete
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

    Private Function SaveSendWyre(Delete As Boolean, Id As Integer, Company As String, Proxy As String, APIkey As String, SecretKey As String) As Boolean
        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = Id = -1

        If Not Delete Then
            If String.IsNullOrEmpty(Company) Then errors.Add(New DataItem With {.ID = "txtCompany", .Value = "Company is required"})
            If String.IsNullOrEmpty(APIkey) Then errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = "API Key is required"})
        End If


        If errors.Count = 0 Then
            If String.IsNullOrEmpty(SecretKey) = False Then
                Dim vault As New DataManager(Nothing) With {
                        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                If Id > 0 Then
                    Dim R As DataRow = SessionBasket.DepositSendWyre(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Tables("SendWyre").Select("id = " & Id)(0)
                    Dim extKey As String = R("sendWyreSecretKeyID").ToString
                    If String.IsNullOrEmpty(extKey) = False Then
                        vault.RemoveData(New StorageKey(extKey))
                    End If
                End If

                Dim temp As IStorageKey = vault.AddString(SecretKey.Trim)
                SecretKey = temp.EncodedKey
            End If

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", Id))
            If Not Delete Then
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            Else
                params.Add(New SqlParameter("@customerID", 0))
            End If
            If String.IsNullOrEmpty(APIkey) = False Then params.Add(New SqlParameter("@sendWyreApiKey", APIkey.Trim))
            If String.IsNullOrEmpty(SecretKey) = False Then params.Add(New SqlParameter("@sendWyreSecretKeyID", SecretKey))
            If String.IsNullOrEmpty(Proxy) = False Then params.Add(New SqlParameter("@sendWyreProxy", Proxy.Trim))
            If String.IsNullOrEmpty(Company) = False Then params.Add(New SqlParameter("@company", Company.Trim))


            Dim DT = DB.ExecuteDT(CN, "spSaveDepositSendWyre", params.ToArray)
            Id = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.DepositSendWyre(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing

            If Delete = False Then 'not delete
                DT = SessionBasket.DepositSendWyre(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Tables("SendWyre")
                Dim rows = DT.Select("id=" & Id)
                If rows.Count > 0 Then
                    Response.Write(BuildLinkGridRow(rows(0), newRow))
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
                    "            <th Class=""text-center d-none d-sm-table-cell"">Last Check</th>" &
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

        ElseIf Type = 2 Then 'sendwyre links
            html.Append(
                    "    <Table id='linksTable' Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th>Company</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">API Key</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">Banks</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")

            Dim DS As DataSet = SessionBasket.DepositSendWyre(SessionBasket.CurrentVisitor.ActiveCustomer.ID)
            For Each R As DataRow In DS.Tables("SendWyre").Rows
                html.Append(BuildLinkGridRow(R, True))
            Next

            html.Append(
                    "        </tbody>" &
                    "    </table>")
        ElseIf Type = 3 Then 'transfers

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
                If Val(R("exchangeTicketid")) > 0 Then
                    Dim res = ec.GetExchangeTaskStatus(R("exchangeTicketid"))
                    status &= "<br/><a href='https://dash.sendwyre.com/track/" & res.Withdrawal.TxId & "' target='_blank'>Status</a>"
                End If
            Case 5
                status = "processing"
        End Select

        Return _
            If(IncludeRow, "<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td class='nowrap'>" & CDate(R("createDate")).ToShortDateString & "</td>" &
            "                <td class='nowrap'>" & R("company").ToString & "</td>" &
            "                <td class='nowrap'>" & R("fromBankName") & "</td>" &
            "                <td class='nowrap'>" & status & "</td>" &
            "                <td class='nowrap'>" & FormatCurrency(R("transferAmount")) & "</td>" &
            "                <td class='nowrap'>" & FormatCurrency(R("startingBalance") - R("transferAmount")) & "</td>" &
            If(IncludeRow, "</tr>", "")
    End Function
    Private Function BuildLinkGridRow(R As DataRow, IncludeRow As Boolean) As String
        Return _
            If(IncludeRow, "<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td class='nowrap'>" & R("company").ToString & "</td>" &
            "                <td class='nowrap'>" & R("sendWyreApiKey") & "</td>" &
            "                <td class='nowrap'>" & R.GetChildRows("Plaid").Count & "</td>" &
            "                <td Class=""action"">" &
            "                    <div Class=""grid_tbl_actions"" onclick=""toggleActive(this,'',true)"">" &
            "                        <svg class=""icon-caret-down""><use xlink:href=""/content/icons/icons.svg#icon-caret-down""></use></svg>" &
            "                        <div class=""tbl_actMega borderRadius shadow-popup"">" &
            "                            <a id='lnkLinkEdit" & R("id") & "' href = ""javascript:void(0)"" onclick=""gridEditRow(this, 'link" & R("id") & "', 0, 980)"">Edit</a>" &
            "                            <a href = ""javascript:void(0)"" onclick=""gridRowRemove(this, 'link" & R("id") & "')"" Class=""remove"">Remove</a>" &
            "                        </div>" &
            "                    </div>" &
            "                </td>" &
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

        If Common.ConvertInteger(R("sendWyreID")) > 0 Then
            Return _
                If(IncludeRow, "<tr Class=""gridRow " & If(Common.ConvertBoolean(R("active")), "", "deactive") & """ onclick=""gridToggleRow(this)"">", "") &
                "                <td class='nowrap'>" & R("company").ToString & "</td>" &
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
                "                            <a href = ""javascript:void(0)"" onclick=""gridEditRow(this, 'depositB" & R("id") & "', 0, 600)"" data-load=""profilesEditXtra()"">Edit</a>" &
                "                            <a href = ""javascript:void(0)"" onclick=""gridEditRow(document.getElementById('butAddNew'), 'depositB-1'," & R("id") & ", 600)"" data-load=""profilesEditXtra()"">Clone</a>" &
                "                            <a href = ""javascript:void(0)"" onclick=""gridRowRemove(this, 'depositB" & R("id") & "')"" Class=""remove"">Remove</a>" &
                "                            <a href = ""javascript:void(0)"" onclick=""changeActive(this, " & R("id") & "," & If(Common.ConvertBoolean(R("active")), "0", "1") & ")"">" & If(Common.ConvertBoolean(R("active")), "Deactivate", "Activate") & "</a>" &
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
                "                <td class=""text-center d-none d-lg-table-cell"">--</td>" &
                "                <td Class=""text-center d-none d-lg-table-cell"">--</td>" &
                "                <td Class=""text-center d-none d-sm-table-cell"">" & lastCheck & "</td>" &
                "                <td Class=""text-center d-none d-lg-table-cell"">--</td>" &
                "                <td Class=""action"">" &
                "                    <div Class=""grid_tbl_actions"" onclick=""toggleActive(this,'',true)"">" &
                "                        <svg class=""icon-caret-down""><use xlink:href=""/content/icons/icons.svg#icon-caret-down""></use></svg>" &
                "                        <div class=""tbl_actMega borderRadius shadow-popup"">" &
                "                            <a href = ""javascript:void(0)"" onclick=""gridEditRow(this, 'depositW" & R("id") & "', 0, 600)"" data-load=""profilesEditXtra()"">Edit</a>" &
                "                            <a href = ""javascript:void(0)"" onclick=""gridEditRow(document.getElementById('butAddNew'), 'depositW-1'," & R("id") & ", 600)"" data-load=""profilesEditXtra()"">Clone</a>" &
                "                            <a href = ""javascript:void(0)"" onclick=""gridRowRemove(this, 'depositW" & R("id") & "')"" Class=""remove"">Remove</a>" &
                "                            <a href = ""javascript:void(0)"" onclick=""changeActive(this, " & R("id") & "," & If(Common.ConvertBoolean(R("active")), "0", "1") & ")"">" & If(Common.ConvertBoolean(R("active")), "Deactivate", "Activate") & "</a>" &
                "                        </div>" &
                "                    </div>" &
                "                </td>" &
                If(IncludeRow, "</tr>", "")
        End If
    End Function

    Private Function BanksHTML(selectedSendWyre As DataRow, SelectedBankID As String) As String
        Dim output As New StringBuilder

        Dim banks As List(Of DataItem) = Nothing
        banks = SessionBasket.ExchangeBankAccounts(ExchangeService.Exchange.SendWyre, selectedSendWyre("sendWyreApiKey").ToString, selectedSendWyre("sendWyreSecretKeyID").ToString, selectedSendWyre("sendWyreProxy").ToString)

        output.Append("<option value=''>Select One</option>")

        For Each item As DataItem In banks
            Dim foundPlaid As DataRow = Nothing
            For Each rP As DataRow In selectedSendWyre.GetChildRows("Plaid")
                foundPlaid = rP.GetChildRows("Account").FirstOrDefault(Function(x) (x("mask").ToString <> "" AndAlso item.Value.Contains(x("mask").ToString)) OrElse (x("maskCustom").ToString <> "" AndAlso item.Value.Contains(x("maskCustom").ToString)))
                If foundPlaid IsNot Nothing Then
                    Exit For
                End If
            Next

            If foundPlaid IsNot Nothing Then
                output.Append("<option value='" & item.ID & "~" & item.Value & "~" & foundPlaid.GetParentRow("Account")("id") & "' " & If(SelectedBankID = item.ID, "selected", "") & " >" & item.Value & " (" & foundPlaid("name").ToString & ")</Option>")
            Else
                output.Append("<option class='dataUnusable' value='' " & If(SelectedBankID = item.ID, "selected", "") & " >**PLAID MISSING** " & item.Value & "</Option>")
            End If
        Next

        Return output.ToString
    End Function

    Private Function BuildEditDepositW(ID As String) As String
        Dim DT As DataTable = SessionBasket.DepositSchedule()
        Dim R As DataRow = Nothing
        If ID <> "-1" AndAlso ID <> "" Then
            R = DT.Select("id=" & ID)(0)
        ElseIf Val(Request.Params("clonefromid")) > 0 Then
            R = DT.Select("id=" & Request.Params("clonefromid"))(0)
        End If
        If R Is Nothing Then
            R = DT.NewRow
        End If

        Dim errors As String = ""
        Dim html As New StringBuilder

        Dim tempWallet As String
        Dim wallet As String
        If SessionBasket.CurrentVisitor?.ActiveCustomer?.IsAgreementNeeded Then
            tempWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.TempWallet
        Else
            tempWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.EntryWallet.Address
        End If
        If String.IsNullOrEmpty(tempWallet) Then
            tempWallet = "< not available >"
            wallet = ""
        Else
            wallet = Left(tempWallet, 5) & " ... " & Right(tempWallet, 5)
        End If


        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Coin:</label><div class='col-sm-9'>")
        html.Append("<select id='cboCoinFrom' name='cboCoinFrom' class='form-control mr-1'><option value=''>Select One</option>")
        For Each coin As KeyValuePair(Of String, DataItem) In SessionBasket.CurrentVisitor.ActiveCustomer.Coins
            html.Append("<option value='" & coin.Key & "' " & If(R("fromBankName").ToString = coin.Key, " selected='selected' ", "") & ">" & coin.Key & "</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>To Wallet:</label><div class='col-sm-9'> <div class='d-flex'><div class='input_extrabtn'><a href='https://etherscan.io/address/" & tempWallet & "' target='_blank'><svg class='icon-eye'><use xlink:href='/content/icons/icons.svg#icon-eye'></use></svg>View</a><input type='text' id='txtWallet' name='txtWallet' placeholder='Wallet Address...' class='form-control mr-1' value='" & wallet & "' readonly='readonly'/></div></div></div></div>")
        If Val(ID) > 0 Then
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Frow Wallet:</label><div class='col-sm-9'> <div class='d-flex'><div class='input_extrabtn'><a href='https://etherscan.io/address/" & R("fromBankID").ToString & "' target='_blank'><svg class='icon-eye'><use xlink:href='/content/icons/icons.svg#icon-eye'></use></svg>View</a><input type='text' id='txtWallet' name='txtWallet' placeholder='Wallet Address...' class='form-control mr-1' value='" & Left(R("fromBankID").ToString, 5) & " ... " & Right(R("fromBankID").ToString, 5) & "' readonly='readonly'/></div></div></div></div>")
        Else
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Frow Wallet:</label><div class='col-sm-9'> <input id='txtWalletFrom' name='txtWalletFrom' class='form-control' placeholder='Wallet Address' value='" & R("fromBankID").ToString & "' /> </div></div>")
        End If
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Private Key:</label><div class='col-sm-9'><input type='text' id='txtPrivateKey' name='txtPrivateKey' class='form-control' value='' " & If(R("fromSecretKeyID").ToString <> "", " placeholder='<hidden>'", "") & " /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Withdraw Threshold:</label><div class='col-sm-9'> <div class='input_extrabtn short-1char front'><a>$</a><input type='number' id='txtMinBalance' name='txtMinBalance' class='form-control' value='" & R("minBalance").ToString & "' placeholder='<optional>' data-tooltip='Minimum Balance to keep in the account'/></div> </div></div>")


        html.Append("</div>") 'end col-lg-6 col-sm-12
        'html.Append("<div class='col-lg-6 col-sm-12'>")
        'html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>"
    End Function

    Private Function BuildEditDepositB(ID As String) As String
        Dim DT As DataTable = SessionBasket.DepositSchedule()
        Dim R As DataRow = Nothing
        If ID <> "-1" AndAlso ID <> "" Then
            R = DT.Select("id=" & ID)(0)
        ElseIf Val(Request.Params("clonefromid")) > 0 Then
            R = DT.Select("id=" & Request.Params("clonefromid"))(0)
        End If
        If R Is Nothing Then
            R = DT.NewRow
        End If

        Dim errors As String = ""
        Dim html As New StringBuilder

        Dim sendWyres As String = ""
        Dim fromBanks As String = ""
        Dim toBanks As String = ""
        Dim selectedSendWyreID As Integer = Val(R("sendWyreID").ToString)
        Dim selectedSendWyre As DataRow = Nothing

        For Each X As DataRow In SessionBasket.DepositSendWyre(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Tables("SendWyre").Rows
            If selectedSendWyreID = X("id") Then
                sendWyres &= "<option value='" & X("id") & "' selected>" & X("company") & "</Option>"
                selectedSendWyre = X
            Else
                sendWyres &= "<option value='" & X("id") & "'>" & X("company") & "</Option>"
            End If
        Next

        If selectedSendWyre IsNot Nothing Then
            Try
                fromBanks = BanksHTML(selectedSendWyre, R("fromBankID").ToString)
                toBanks = BanksHTML(selectedSendWyre, R("toBankID").ToString)
            Catch ex As Exception
                errors = ex.Message
            End Try
        End If

        Dim tempWallet As String
        If SessionBasket.CurrentVisitor?.ActiveCustomer?.IsAgreementNeeded Then
            tempWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.TempWallet
        Else
            tempWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.EntryWallet.Address
        End If

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>SendWyre:</label><div class='col-sm-9'>")
        html.Append("<select id='cboSendWyre' name='cboSendWyre' class='form-control mr-1' onChange='getBankAccounts(this)'><option value=''>Select One</option>")
        html.Append(sendWyres)
        html.Append("</select></div></div>")

        html.Append("<div class='dynamicContentLoader'><div class='inlineLoader-small'></div></div>")
        html.Append("<div class='dynamicLoad'>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>From:</label><div class='col-sm-9'>")
        html.Append("<select id='cboFrom' name='cboFrom' class='form-control mr-1' " & If(fromBanks = "", "disabled", "") & ">")
        html.Append(fromBanks)
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>To:</label><div class='col-sm-9'>")
        html.Append("   <div class='form-check form-check-inline'>")
        html.Append("       <input class='form-check-input gs-radio depo_to_choice' onchange='depositsTo()' type='radio' name='DepositsTo' id='DepositsToSendWyre' value='sendwyre' " & If(R("toType").ToString = "1", "checked", "") & "><label class='form-check-label' for='DepositsToSendWyre'>Keep in SendWyre</label>")
        html.Append("   </div>")
        html.Append("   <div class='form-check form-check-inline'>")
        html.Append("       <input class='form-check-input gs-radio depo_to_choice' onchange='depositsTo()' type='radio' name='DepositsTo' id='DepositsToWallet' value='wallet' " & If(R("toType").ToString = "2", "checked", "") & "><label class='form-check-label' for='DepositsToWallet'>Wallet</label>")
        html.Append("   </div>")
        html.Append("   <div class='form-check form-check-inline'>")
        html.Append("       <input class='form-check-input gs-radio depo_to_choice' onchange='depositsTo()' type='radio' name='DepositsTo' id='DepositsToBank' value='bank' " & If(R("toType").ToString = "3", "checked", "") & "><label class='form-check-label' for='DepositsToBank'>Bank Account</label>")
        html.Append("   </div>")
        html.Append("</div>")
        html.Append("</div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'></label><div class='col-sm-9'>")
        html.Append("<select id='cboTo' name='cboTo' class='form-control mr-1' " & If(R("toType").ToString <> "3", "disabled style='display:none;'", "") & ">")
        html.Append(toBanks)
        html.Append("</select>")
        html.Append("<input id='txtWallet' name='txtWallet' value='" & tempWallet & "' class='form-control' readonly placeholder='Wallet Address' " & If(R("toType").ToString <> "2", "disabled style='display:none;' ", "") & "/>")
        html.Append("</div></div>")
        html.Append("</div>") 'end dynamicLoad

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Min Balance:</label><div class='col-sm-9'> <div class='input_extrabtn short-1char front'><a>$</a><input type='number' id='txtMinBalance' name='txtMinBalance' class='form-control' value='" & R("minBalance").ToString & "' placeholder='<optional>' data-tooltip='Minimum Balance to keep in the account'/></div> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Transfer Amount:</label><div class='col-sm-9'> <div class='input_extrabtn short-1char front'><a>$</a><input type='number' min='1' step='1' id='txtTransferAmount' name='txtTransferAmount' class='form-control' value='" & R("transferAmount").ToString & "' placeholder='<optional>' data-tooltip='Fixed Amount to transfer'/></div> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Every:</label><div class='col-sm-9'> <div class='input_extrabtn short'><input type='number' id='txtFrequency' name='txtFrequency' class='form-control' value='" & R("frequency").ToString & "'/> <a>days</a></div> </div></div>")

        html.Append("</div>") 'end col-lg-6 col-sm-12
        'html.Append("<div class='col-lg-6 col-sm-12'>")
        'html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>"
    End Function

    Private Function BuildEditLinkName(ID As String, PlaidID As String) As String
        Dim errors As String = ""
        Dim html As New StringBuilder

        Dim R As DataRow = Nothing
        Dim RP As DataRow = Nothing
        Dim DT As DataTable = SessionBasket.DepositSendWyre(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Tables("SendWyre")

        R = DT.Select("id=" & ID)(0)
        RP = R.GetChildRows("Plaid").FirstOrDefault(Function(x) x("id") = PlaidID)


        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If


        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")


        For Each aR In RP.GetChildRows("Account")
            html.Append("<div class='form-group row'><Label Class='col-sm-5 col-form-label'>" & aR("name").ToString & " " & aR("mask").ToString & "</label><div class='col-sm-7'> <input id='txtPlaidAccount" & aR("id") & "' name='txtPlaidAccount" & aR("id") & "' class='form-control' placeholder='SendWyre Mask' value='" & aR("maskCustom").ToString & "' /> </div></div>")
        Next

        html.Append("</div>") 'end col-lg-6 col-sm-12
        'html.Append("<div class='col-lg-6 col-sm-12'>")
        'html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>"


    End Function

    Private Function BuildEditLink(ID As String) As String
        Dim secretKey As String = ""
        Dim DT As DataTable = SessionBasket.DepositSendWyre(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Tables("SendWyre")
        Dim R As DataRow = Nothing
        If ID <> "-1" AndAlso ID <> "" Then
            R = DT.Select("id=" & ID)(0)
            secretKey = R("sendWyreSecretKeyID").ToString
        ElseIf Val(Request.Params("clonefromid")) > 0 Then
            R = DT.Select("id=" & Request.Params("clonefromid"))(0)
        End If
        If R Is Nothing Then
            R = DT.NewRow
        End If
        Dim html As New StringBuilder

        Dim errors As String = ""
        Dim banks As String = ""
        Try
            banks = GetBankAccountsString(R("sendWyreApiKey").ToString, secretKey, R("sendWyreProxy").ToString, "", "")
            If banks.Contains(">none<") = False Then
                banks = "<option value='' selected>connection successful</option>"
            End If
        Catch ex As Exception
            errors = ex.Message
        End Try


        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-6 col-sm-12'>")

        html.Append("<div class='form-group row rowSeparatorTitle'><span>SendWyre Info</span></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Company:</label><div class='col-sm-9'><input type='text' id='txtCompany' name='txtCompany' class='form-control' value='" & R("company").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Proxy:</label><div class='col-sm-9'><div class='input_extrabtn'><a href='javascript:void(0)' onclick='profTestProxy(this,""txtProxy"")' data-icon=""<svg class='icon-exchange' style='height:14px;'><use xlink:href='/content/icons/icons.svg#icon-exchange'></use></svg>""><span><svg class='icon-exchange' style='height:14px;'><use xlink:href='/content/icons/icons.svg#icon-exchange'></use></svg>Test</span></a><input type='text' id='txtProxy' name='txtProxy' class='form-control' value='" & R("sendWyreProxy").ToString & "' /></div> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>API Key:</label><div class='col-sm-9'><input type='text' id='txtAPIkey' name='txtAPIkey' class='form-control' value='" & R("sendWyreApiKey").ToString & "' onkeyup='disableCboBank()' /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Secret Key:</label><div class='col-sm-9'><input type='text' id='txtSecretKey' name='txtSecretKey' class='form-control' onkeyup='disableCboBank()' value='' " & If(secretKey <> "", "placeholder='< hidden >'", "") & " /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Bank Account:</label><div class='col-sm-9'>")
        html.Append("<select id='cboBank'" & IIf(banks.Contains(">none<") OrElse banks.Contains("couldn't"), " disabled='disabled' ", "") & " name='cboBank' class='form-control mr-1'>")
        html.Append(banks)
        html.Append("</select></div></div>")


        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("<div class='col-lg-6 col-sm-12'>")

        Dim parentID As String = "lnkLinkEdit" & ID
        Dim chainFunctionCall As String = "gridEditRow(document.getElementById(~" & parentID & "~), ~link" & ID & "~, 0, 980)"

        html.Append("<div class='form-group row rowSeparatorTitle'><span>Bank Connections</span></div>")
        If R.GetChildRows("Plaid") IsNot Nothing AndAlso R.GetChildRows("Plaid").Length > 0 Then
            html.Append(
                    "    <table id='linksTable' Class=""Institution cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th>Institution</th>" &
                    "            <th>Accounts</th>" &
                    "            <th colspan='2'></th>" &
                    "        </thead>" &
                    "        <tbody>")

            For Each rP As DataRow In R.GetChildRows("Plaid")
                Dim accounts As String = ""
                For Each aR In rP.GetChildRows("Account")
                    If aR("maskCustom").ToString <> "" Then
                        accounts &= If(accounts.Length = 0, "", " / ") & aR("maskCustom").ToString
                    Else
                        accounts &= If(accounts.Length = 0, "", " / ") & aR("mask").ToString
                    End If
                    If accounts.Length > 25 Then
                        accounts = Left(accounts, 25) & "..."
                    End If
                Next

                html.Append("<tr Class=""gridRow"">" &
                "                <td class='nowrap'>" & rP("institutionName").ToString & "</td>" &
                "                <td class='nowrap'>" & accounts & "</td>" &
                "                <td class='nowrap text-right' style='padding-right:0;'><a href='javascript:void(0)' class='text-default' onclick=""gridEditRow(this, 'plaidEdit" & ID & "-" & rP("id") & "',0,600,'" & chainFunctionCall & "')""><svg class='icon-pencil-square-o' style='width:20px; height:20px;'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a></td>" &
                "                <td class='nowrap text-right'><a href='javascript:void(0)' onclick=""gridRowRemove(this, 'plaid" & rP("id") & "')""><svg class='icon-trash-o text-danger' style='width:20px; height:20px;'><use xlink:href='/content/icons/icons.svg#icon-trash-o'></use></svg></a></td>" &
                "           </tr>")
            Next

            html.Append(
                    "        </tbody>" &
                    "    </table>")

        End If

        html.Append("<input type='button' id='link-button' class='btn btn-primary btn-glow gridAddRowBtn' value='Link New Account' onclick=""newAccount(" & ID & ",'" & chainFunctionCall & "')"" " & If(Val(ID) < 1, " disabled ", "") & " />")

        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow




        'Dim banks As List(Of DataItem) = Nothing
        'Dim plaidBanks As List(Of DataItem) = Nothing
        'Try
        '    banks = SessionBasket.ExchangeBankAccounts(TokensExchangeService.Exchange.SendWyre, SessionBasket.CurrentVisitor.ActiveCustomer.SendWyreApiKey, SessionBasket.CurrentVisitor.ActiveCustomer.SendWyreSecretKeyID, SessionBasket.CurrentVisitor.ActiveCustomer.SendWyreProxy)
        'Catch ex As Exception
        '    errors = ex.Message
        'End Try
        'Try
        '    plaidBanks = SessionBasket.PlaidBankAccounts()
        'Catch ex As Exception
        '    errors = ex.Message
        'End Try


        'html.Append("<div class='form-group row rowSeparatorTitle'><span>Bank Info</span></div>")
        'html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>From:</label><div class='col-sm-9'><select id='cboFrom' name='cboFrom' class='form-control'><option value=''>Select One</option>")
        'If banks IsNot Nothing Then
        '    For Each a As DataItem In banks
        '        html.Append("<option value='" & a.ID & "~" & a.Value & "' " & If(R("fromBankID").ToString = a.ID, "selected", "") & ">" & a.Value & "</option>")
        '    Next
        'End If
        'html.Append("</select></div></div>")
        'html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>To:</label><div class='col-sm-9'><select id='cboTo' name='cboTo' class='form-control'><option value=''>Select One</option>")
        'If banks IsNot Nothing Then
        '    For Each a As DataItem In banks
        '        html.Append("<option value='" & a.ID & "~" & a.Value & "' " & If(R("toBankID").ToString = a.ID, "selected", "") & ">" & a.Value & "</option>")
        '    Next
        'End If
        'html.Append("</select></div></div>")






        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>"

    End Function

    Private Function GetBankAccountsString(apiK As String, secretK As String, Proxy As String, ID As String, SelectedValue As String) As String
        Dim output As String = ""
        Dim secretKey As String = ""
        Dim list As List(Of DataItem) = Nothing
        If secretK <> "" Then
            secretKey = secretK
        ElseIf ID <> "" Then
            Dim rows As DataRow() = SessionBasket.Profiles.Select("id = " & ID)
            If rows.Count > 0 Then
                secretKey = rows(0)("withdrawsecretKeyID").ToString
            End If
        End If
        If secretKey <> "" AndAlso apiK <> "" Then
            Try
                list = SessionBasket.ExchangeBankAccounts(ExchangeService.Exchange.SendWyre, apiK, secretKey, Proxy)
            Catch ex As Exception
                Throw New Exception("Bank can't be retrieved", ex)
            End Try
            If list Is Nothing Then
                output = "<option value='' " & If(list Is Nothing OrElse SelectedValue = "", "selected", "") & ">< couldn't retrieve ></option>"
            End If
        Else
            output = "<option value='' " & If(list Is Nothing OrElse SelectedValue = "", "selected", "") & ">none</option>"
        End If
        If list IsNot Nothing Then
            For Each a As DataItem In list
                output &= "<option value='" & a.ID & "~" & a.Value & "' " & If(SelectedValue = a.ID, "selected", "") & ">" & a.Value & "</option>"
            Next
        End If
        Return output
    End Function
End Class