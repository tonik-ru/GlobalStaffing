Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization
Imports VaultClient


Public Class siteAccounts
    Public Shared Function Search(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim type As String = ReqParams("type")

        Dim html As New StringBuilder

        Select Case type
            Case 1 'Accounts
                html.Append(
                        "    <Table id='appsTable' Class=""cell-valignMiddle"">" &
                        "        <thead>" &
                        "            <th class='w40 mw100'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Name") & "</th>" &
                        "            <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & "</th>" &
                        "            <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Transfers") & "</th>" &
                        "            <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Balances") & "</th>" &
                        "            <th Class=""action""></th>" &
                        "        </thead>" &
                        "        <tbody>")
                For Each A As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
                    html.Append(BuildAccountGridRow(A, True))
                Next

                html.Append(
                        "        </tbody>" &
                        "    </table>")
            Case 4 'Wallets
                Dim DT As DataTable = SessionBasket.Apps
                Dim rows As DataRow() = DT.Select("isnull(exchangeID,0)=0 and isnull(plaidID,0)=0 and isnull(cardExternalID,'') = '' and archiveDate is null")
                html.Append(
                        "    <Table id='walletsTable' Class=""cell-valignMiddle " & If(rows.Count = 0, "d-none", "") & """>" &
                        "        <thead>" &
                        "            <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Name") & "</th>" &
                        "            <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Coin") & "</th>" &
                        "            <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Address") & "</th>" &
                        "            <th Class=""d-none d-lg-table-cell text-center"" style='width:85px;'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Usage") & "</th>" &
                        "            <th Class=""action""></th>" &
                        "        </thead>" &
                        "        <tbody>")
                If rows.Count > 0 Then
                    For Each R As DataRow In rows
                        html.Append(BuildWalletRow(R, True))
                    Next
                End If
                html.Append(
                        "        </tbody>" &
                        "    </table>")
            Case 2 'Apps
                Dim DT As DataTable = SessionBasket.Apps
                Dim rows As DataRow() = DT.Select("isnull(exchangeID,0)>0")
                html.Append(
                        "    <Table id='appsTable2' Class=""cell-valignMiddle dtlf" & If(rows.Count = 0, "d-none", "") & """>" &
                        "        <thead>" &
                        "            <th class='mw100'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Name") & "</th>" &
                        "            <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & "</th>" &
                        "            <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "API Key") & "</th>" &
                        "            <th Class=""d-none d-lg-table-cell text-center"" style='width:85px;'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Usage") & "</th>" &
                        "            <th Class=""action""></th>" &
                        "        </thead>" &
                        "        <tbody>")

                If rows.Count > 0 Then
                    Dim U As User = SessionBasket.CurrentVisitor.User
                    For Each R As DataRow In rows
                        If Common.ConvertBoolean(R("locked")) = False OrElse U.SuperUser Then
                            html.Append(BuildAppRow(R, True))
                        End If
                    Next
                End If

                html.Append(
                        "        </tbody>" &
                        "    </table>")
            Case 3 'Plaid banks
                Dim DS As DataSet = SessionBasket.Plaids
                Dim rows As DataRow() = DS.Tables("Plaid").Select("")
                html.Append(
                        "    <Table id='linksTable' Class=""cell-valignMiddle tlf " & If(rows.Count = 0, "d-none", "") & """>" &
                        "        <thead>" &
                        "            <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Name") & "</th>" &
                        "            <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "API Key") & "</th>" &
                        "            <th Class=""d-none d-lg-table-cell text-center"" style='width:100px;'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Banks") & "</th>" &
                        "            <th Class=""action""></th>" &
                        "        </thead>" &
                        "        <tbody>")
                If rows.Count > 0 Then
                    For Each R As DataRow In rows
                        html.Append(BuildPlaidGridRow(R, True))
                    Next
                End If
                html.Append(
                        "        </tbody>" &
                        "    </table>")
            Case 5 'Bitpay Debit Card
                Dim DT As DataTable = SessionBasket.Apps
                Dim rows As DataRow() = DT.Select("cardExternalID is not null")
                html.Append(
                        "    <Table id='appsTable2' Class=""cell-valignMiddle dtlf " & If(rows.Count = 0, "d-none", "") & """>" &
                        "        <thead>" &
                        "            <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Name") & "</th>" &
                        "            <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & "</th>" &
                        "            <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Number") & "</th>" &
                        "            <th Class=""d-none d-lg-table-cell text-center"" style='width:85px;'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Usage") & "</th>" &
                        "            <th Class=""action""></th>" &
                        "        </thead>" &
                        "        <tbody>")
                If rows.Count > 0 Then
                    For Each R As DataRow In rows
                        html.Append(BuildDebitRow(R, True))
                    Next
                End If
                html.Append(
                        "        </tbody>" &
                        "    </table>")
        End Select

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(html.ToString)
        Return res
    End Function

    Public Shared Function Edit(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim id As String = ReqParams("id")
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)

        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500

        If id.StartsWith("link") Then
            res.Content = New StringContent(js.Serialize(BuildEditLink(id.Replace("link", ""))), Encoding.UTF8, "application/json")
        ElseIf id.StartsWith("app") Then
            res.Content = New StringContent(js.Serialize(BuildEditApp(id.Replace("app", ""))), Encoding.UTF8, "application/json")
        ElseIf id.StartsWith("debit") Then
            res.Content = New StringContent(js.Serialize(BuildEditDebit(id.Replace("debit", ""))), Encoding.UTF8, "application/json")
        ElseIf id.StartsWith("wallet") Then
            res.Content = New StringContent(js.Serialize(BuildEditWalletPopup(id.Replace("wallet", ""))), Encoding.UTF8, "application/json")
        ElseIf id.StartsWith("accountW") Then
            res.Content = New StringContent(js.Serialize(BuildEditAccountPopup(id)), Encoding.UTF8, "application/json")
        ElseIf id.StartsWith("accountC") Then
            res.Content = New StringContent(js.Serialize(BuildEditAccountPopup(id)), Encoding.UTF8, "application/json")
        ElseIf id.StartsWith("accountD") Then
            res.Content = New StringContent(js.Serialize(BuildEditAccountPopup(id)), Encoding.UTF8, "application/json")
        ElseIf id.StartsWith("accountB") Then
            res.Content = New StringContent(js.Serialize(BuildEditAccountPopup(id)), Encoding.UTF8, "application/json")
        End If

        Return res
    End Function

    Private Shared Function BuildAccountGridRow(A As Account, IncludeRow As Boolean) As String
        Dim aID As String = ""
        Select Case A.Type
            Case eAccountType.IncomeWallet, eAccountType.InterestWalet, eAccountType.StorageWallet
                aID = "accountW" & A.ID
            Case eAccountType.Exchange
                aID = "accountC" & A.ID
            Case eAccountType.DebitCard
                aID = "accountD" & A.ID
            Case eAccountType.Bank
                aID = "accountB" & A.ID
        End Select

        Dim balances = ""
        Dim address As String = ""
        If A.Address IsNot Nothing Then
            address = A.Address
        End If
        Select Case A.Type
            Case eAccountType.Exchange, eAccountType.Bank
                balances = If(A.CheckBalance, "activated", "disabled")
            Case eAccountType.IncomeWallet, eAccountType.InterestWalet, eAccountType.StorageWallet, eAccountType.DebitCard
                balances = "activated"
        End Select
        Return _
            If(IncludeRow, "<tr data-rowid=""" & A.ID & """ Class=""gridRow"" data-id='" & A.ID & "'  onclick=""gridToggleRow(this)"">", "") &
            "                <td class='wrap' data-name='" & A.Name & "'>" & A.DisplayName & "</td>" &
            "                <td class='nowrap'>" & A.TypeName & "</td>" &
            "                <td class='nowrap d-none d-lg-table-cell'>" & If(A.IsTransferAllowed, "allowed", "restricted") & "</td>" &
            "                <td class='nowrap d-none d-lg-table-cell'>" & balances & "</td>" &
            "                <td class='d-none'>" & address & "</td>" &
            "                <td Class=""action"">" &
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                        <span class='gs_cm_title'>ID: " & A.ID & "</span>
                                        <a id='lnkAccountEdit" & A.ID & "' class='gs_cm_item' href = ""javascript:void(0)"" onclick=""walletEdit(this, '" & aID & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Edit") & "</a>" &
            If(A.Type <> eAccountType.IncomeWallet AndAlso A.Type <> eAccountType.InterestWalet AndAlso A.nftStorage = False AndAlso A.subAccount = False, "                            <a class='gs_cm_item text-danger' href=""javascript:void(0)"" data-name='" & A.DisplayName & "' onclick=""walletRemovePre(this, '" & aID & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Remove") & "</a>", "") &
            "                        </div>
                                 </div>" &
            "                </td>" &
            If(IncludeRow, "</tr>", "")
    End Function

    Private Shared Function DependancyText(R As DataRow, Type As Integer) As String
        Dim rows As DataRow() = R.GetChildRows("Relation").Where(Function(z) z("type") = Type).ToArray
        Dim label As String = LabelMgr.GetText(LabelMgr.eType.Label, "Profiles")
        If Type = 2 Then
            label = LabelMgr.GetText(LabelMgr.eType.Label, "Accounts")
        ElseIf Type = 3 Then
            label = LabelMgr.GetText(LabelMgr.eType.Label, "Deposits")
        End If
        If rows.Count = 0 Then
            Return ""
        Else
            Dim profiles As New StringBuilder
            profiles.Append("<span class='db t-6 fs100 mb-1'>" & label & ": " & rows.Count.ToString & "</span>")
            For Each x As DataRow In rows
                profiles.Append("<span class='smaller p2 pl-2 pr-2 bg-lightgrey dib fl cb mb-1'>" & x("name") & "</span>")
            Next
            'Return "<span data-tooltip=""" & profiles.ToString & """>" & rows.Count & "</span>"
            Return "<div class='dt w100 mb-2'>" & profiles.ToString & "</div>"
        End If
    End Function
    Private Shared Function BuildWalletRow(R As DataRow, IncludeRow As Boolean) As String
        Dim ExchangeID As ExchangeService.Exchange = Val(R("exchangeID").ToString)
        Dim url As String = If(R("bankName").ToString.ToLower = "btc", "https://www.blockchain.com/btc/address/", "https://etherscan.io/address/") & R("bankID")
        Dim allowExport As Boolean = Common.ConvertBoolean(R("locked")) = False AndAlso SessionBasket.CurrentVisitor.User.SuperUser OrElse SessionBasket.CurrentVisitor.ActiveCustomer.MasterUserID = SessionBasket.CurrentVisitor.User.ID
        Dim primaryAccount As Boolean = R("id") = SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.AppID

        Dim nakedName As String = R("name").ToString & If(R("name").ToString.EndsWith(Right(R("bankID").ToString, 5)), "", " " & Right(R("bankID").ToString, 5))
        Dim name As String = "<span class='dib dt_cl_name'>" & nakedName & "</span>"
        If R.Table.DataSet.Tables("Archives").Select("groupID = " & Val(R("groupID").ToString)).Count > 0 Then
            nakedName = R("name").ToString & If(R("name").ToString.EndsWith(Right(R("bankID").ToString, 5)), "", " " & Right(R("bankID").ToString, 5))
            name = "<span class='dib dt_cl_name w_arch_incl p-r'>" & nakedName & "<a href='javascript:void(0)' onclick='showArchive(" & R("id") & ", """ & R("name").ToString & """)' class='dib dt_cl_name_a btn btn-default btn-xs minWa p-a' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Label, "Wallet Address Archive") & "'><svg class='icon-wallet-money svg-14'><use xlink:href='/ui/public/content/icons/icons.svg#icon-wallet-money'></use></svg></a></span>"
        End If
        Dim network As String = ""

        If R("bbWallet").ToString <> "" Then
            network = "<span class='db w100 cb fs80'>Powered by Blockchain Bank</span>"
        End If
        If R("secretKeyExposedDate").ToString <> "" Then
            network = "Private key exposed"
        End If

        Dim cRelations As Integer = R.GetChildRows("Relation").Count
        Dim relationDisplay As String = "--"
        Dim relationTable As String

        relationTable = "<div class='db'>"
        relationTable &= "<div>"
        relationTable &= DependancyText(R, 1)
        relationTable &= DependancyText(R, 2)
        relationTable &= DependancyText(R, 3)
        relationTable &= "</div></div>"

        If cRelations > 0 Then
            relationDisplay = "<span class='dgrid_usage_rel' data-tooltip=""" & relationTable & """ data-tfixed='false'>" & cRelations.ToString & "</span>"
        End If

        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ data-rowname=""" & R("name").ToString & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td class='wrap'>" & name & "</td>" &
            "                <td class='nowrap'>" & R("bankName").ToString & "</td>" &
            "                <td class='nowrap d-none d-lg-table-cell'><a href='" & url & "' target='_blank'>" & R("bankID") & "</a>" & network & "</td>" &
            "                <td class='nowrap d-none d-lg-table-cell text-center'>" &
                                    relationDisplay &
            "                <td Class=""action"">" &
            If(Common.ConvertBoolean(R("locked")) = False OrElse primaryAccount,
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                        <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                        <a class='gs_cm_item' id='lnkAppEdit" & R("id") & "' href = ""javascript:void(0)"" onclick=""gridEditRow(this, 'wallet" & R("id") & "', 0, 700)"" data-load='accountsEditProp()'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Edit") & "</a>
                                        " & If(allowExport AndAlso Not primaryAccount, "<a class='gs_cm_item' id='lnkExport" & R("id") & "' href = ""javascript:void(0)"" onclick='pa(""accountsexport"", " & R("id") & ")'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Export") & "</a>", "") & "
                                        " & If(Common.ConvertBoolean(R("locked")) = False, "<a class='gs_cm_item text-danger' href = ""javascript:void(0)"" data-name='" & nakedName & "' onclick=""gridRowRemove(this, 'wallet" & R("id") & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Remove") & "</a>", "") & "
                                    </div>
                                 </div>", "") &
            "                </td>" &
            If(IncludeRow, "</tr>", "")
    End Function
    Private Shared Function BuildAppRow(R As DataRow, IncludeRow As Boolean) As String
        Dim ExchangeID As String = CType(Val(R("exchangeID").ToString), ExchangeService.Exchange).ToString
        If Common.ConvertBoolean(R("locked")) AndAlso R("lockedtype").ToString = "1" Then
            ExchangeID &= " (" & LabelMgr.GetText(LabelMgr.eType.Label, "coin-exchange") & ")"
        ElseIf Common.ConvertBoolean(R("locked")) AndAlso R("lockedtype").ToString = "2" Then
            ExchangeID &= " (" & LabelMgr.GetText(LabelMgr.eType.Label, "anonymous-exchange") & ")"
        End If

        Dim cRelations As Integer = R.GetChildRows("Relation").Count
        Dim relationDisplay As String = "--"
        Dim relationTable As String

        relationTable = "<div class='db'>"
        relationTable &= "<div>"
        relationTable &= DependancyText(R, 1)
        relationTable &= DependancyText(R, 2)
        relationTable &= DependancyText(R, 3)
        relationTable &= "</div></div>"

        If cRelations > 0 Then
            relationDisplay = "<span class='dgrid_usage_rel' data-tooltip=""" & relationTable & """ data-tfixed='false'>" & cRelations.ToString & "</span>"
        End If

        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ data-rowname=""" & R("name").ToString & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td class='wrap'>" & R("name").ToString & "</td>" &
            "                <td class='nowrap'>" & ExchangeID.ToString & "</td>" &
            "                <td class='wrap d-none d-lg-table-cell'>" & R("apiKey").ToString & "</td>" &
            "                <td class='nowrap d-none d-lg-table-cell text-center'>" &
                                relationDisplay &
            "                <td Class=""action"">" &
            If(Common.ConvertBoolean(R("locked")) = False,
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                        <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                        <a class='gs_cm_item' id='lnkAppEdit" & R("id") & "' href = ""javascript:void(0)"" onclick=""gridEditRow(this, 'app" & R("id") & "', 0, 700)"" data-load='accountsEditProp()'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Edit") & "</a>
                                        <a class='gs_cm_item' id='lnkAppClone" & R("id") & "' href = ""javascript:void(0)"" onclick=""gridEditRow(this, 'app-1', " & R("id") & ", 700, '', 'Add App')"" data-load='accountsEditProp()'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Clone") & "</a>
                                        <a class='gs_cm_item text-danger' href = ""javascript:void(0)"" data-name='" & R("name").ToString & "' onclick=""gridRowRemove(this, 'app" & R("id") & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Remove") & "</a>
                                    </div>
                                 </div>",
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                        <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                    </div>
                                 </div>") &
            "                </td>" &
            If(IncludeRow, "</tr>", "")
    End Function
    Private Shared Function BuildPlaidGridRow(R As DataRow, IncludeRow As Boolean) As String
        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td class='wrap'>" & R("name").ToString & "</td>" &
            "                <td class='nowrap d-none d-lg-table-cell'>" & R("institutionName") & "</td>" &
            "                <td class='nowrap text-center d-none d-lg-table-cell'>" & R.GetChildRows("Account").Count & "</td>" &
            "                <td Class=""action"">" &
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                        <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                        <a class='gs_cm_item' id='lnkLinkEdit" & R("id") & "' href = ""javascript:void(0)"" onclick=""gridEditRow(this, 'link" & R("id") & "', 0, 600)"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Edit") & "</a>
                                        <a class='gs_cm_item' id='lnkLinkReplace" & R("id") & "' href = ""javascript:void(0)"" onclick=""newPlaidAccount('link-replace" & R("id") & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Replace") & "</a>
                                        <a class='gs_cm_item text-danger' href = ""javascript:void(0)"" data-name='" & R("name").ToString & "' onclick=""gridRowRemove(this, 'link" & R("id") & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Remove") & "</a>
                                    </div>
                                 </div>" &
            "                </td>" &
            If(IncludeRow, "</tr>", "")
    End Function
    Private Shared Function BuildDebitRow(R As DataRow, IncludeRow As Boolean) As String

        Dim cRelations As Integer = R.GetChildRows("Relation").Count
        Dim relationDisplay As String = "--"
        Dim relationTable As String

        relationTable = "<div class='db'>"
        relationTable &= "<div>"
        relationTable &= DependancyText(R, 1)
        relationTable &= DependancyText(R, 2)
        relationTable &= DependancyText(R, 3)
        relationTable &= "</div></div>"

        If cRelations > 0 Then
            relationDisplay = "<span class='dgrid_usage_rel' data-tooltip=""" & relationTable & """ data-tfixed='false'>" & cRelations.ToString & "</span>"
        End If

        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td class='wrap'>" & R("name").ToString & "</td>" &
            "                <td class='nowrap'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Debit Card") & " " & R("bankName").ToString & "</td>" &
            "                <td class='wrap'>" & R("bankID").ToString & "</td>" &
            "                <td class='nowrap d-none d-lg-table-cell text-center'>" &
                                relationDisplay &
            "                <td Class=""action"">" &
            If(Common.ConvertBoolean(R("locked")) = False,
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                        <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                        <a class='gs_cm_item' id='lnkAppEdit" & R("id") & "' href = ""javascript:void(0)"" onclick=""gridEditRow(this, 'debit" & R("id") & "', 0, 600)"" data-load='accountsEditProp()'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Edit") & "</a>
                                        <a class='gs_cm_item text-danger' href = ""javascript:void(0)"" data-name='" & R("name").ToString & "' onclick=""gridRowRemove(this, 'app" & R("id") & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Remove") & "</a>
                                    </div>
                                 </div>", "") &
            "                </td>" &
            If(IncludeRow, "</tr>", "")
    End Function

    Private Shared Function GetBankAccountsString(ExchangeID As ExchangeService.Exchange, apiK As String, secretK As String, Proxy As String, ID As String, SelectedValue As String) As String
        Dim output As String = ""
        Dim secretKey As String = ""
        Dim list As List(Of DataItem) = Nothing
        If secretK <> "" Then
            secretKey = secretK
        ElseIf ID <> "" Then
            Dim rows As DataRow() = SessionBasket.Apps.Select("id = " & ID)
            If rows.Count > 0 Then
                secretKey = rows(0)("secretKeyID").ToString
            End If
        End If
        'If ExchangeID = ExchangeService.Exchange.SendWyreExternal Then
        '    apiK = ID
        'End If
        If secretKey <> "" AndAlso apiK <> "" AndAlso (ExchangeID = ExchangeService.Exchange.Coinbase OrElse ExchangeID = ExchangeService.Exchange.SendWyre) Then
            Try
                list = SessionBasket.ExchangeBankAccounts(ExchangeID, apiK, secretKey, Proxy)
            Catch ex As Exception
                If ex.InnerException IsNot Nothing Then
                    If ex.ToString.Contains("Invalid API key") Then
                        Throw New gsException("Bank can't be retrieved. Please re-enter the API key to your bank account.")
                    Else
                        Throw New Exception("Bank can't be retrieved", ex)
                    End If
                Else
                    Throw New gsException("Bank can't be retrieved")
                End If
            End Try
            If list Is Nothing Then
                output = "<option value='' " & If(list Is Nothing OrElse SelectedValue = "", "selected", "") & ">< " & LabelMgr.GetText(LabelMgr.eType.Label, "couldn't retrieve") & " ></option>"
            End If
        Else
            output = "<option value='' " & If(list Is Nothing OrElse SelectedValue = "", "selected", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "none") & "</option>"
        End If

        If ExchangeID = eExchangeType.SendWyre AndAlso output.Contains(">none<") = False AndAlso output.Contains("couldn't") = False Then
            output = "<option value='profile' " & If(SelectedValue = "", "selected", "") & " data-description='" & LabelMgr.GetText(LabelMgr.eType.Help, "profileDynInfo") & "'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Profile defined") & "</option>"
        End If

        If list IsNot Nothing Then
            Dim found As Boolean = False
            For Each a As DataItem In list
                If SelectedValue = a.ID Then
                    output &= "<option value='" & a.ID & "~" & a.Value & "' selected data-description='" & a.Value2.Replace("'", """") & "'>" & a.Value & "</option>"
                    found = True
                Else
                    output &= "<option value='" & a.ID & "~" & a.Value & "' data-description='" & a.Value2.Replace("'", """") & "'>" & a.Value & "</option>"
                End If
            Next
            If list.Count > 0 AndAlso (SelectedValue = "" OrElse found = False) Then
                output = "<option value='' selected>" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose one") & "</option>" & output
            End If
        End If
        Return output
    End Function
    Private Shared Function BuildEditLink(ID As String) As Dictionary(Of String, String)
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim DT As DataTable = SessionBasket.Plaids.Tables("Plaid")
        Dim R As DataRow = Nothing
        If ID <> "-1" AndAlso ID <> "" Then
            R = DT.Select("id=" & ID)(0)
        ElseIf Val(ReqParams("clonefromid")) > 0 Then
            R = DT.Select("id=" & ReqParams("clonefromid"))(0)
        End If
        If R Is Nothing Then
            R = DT.NewRow
        End If
        Dim html As New StringBuilder

        Dim out As New Dictionary(Of String, String)
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-5 col-form-label'>Name</label><div class='col-sm-7'> <input id='txtPlaidName' name='txtPlaidName' class='form-control req' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "Name") & "' value='" & R("name").ToString & "' /> </div></div>")
        html.Append("<hr/>")
        For Each aR In R.GetChildRows("Account")
            html.Append("<div class='fg mb-3 row'><Label Class='col-sm-5 col-form-label'>" & aR("name").ToString & " " & aR("mask").ToString & "</label><div class='col-sm-7'> <input id='txtPlaidAccount" & aR("id") & "' name='txtPlaidAccount" & aR("id") & "' class='form-control' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "pSendWyre Mask") & "' value='" & aR("maskCustom").ToString & "' /> </div></div>")
        Next

        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        out.Add("errors", "")
        out.Add("content", "<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>")

        Return out

    End Function
    Private Shared Function BuildEditApp(ID As String) As Dictionary(Of String, String)
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim secretKey As String = ""
        Dim secretKeyText As String = ""

        Dim DT As DataTable = SessionBasket.Apps
        Dim R As DataRow = Nothing
        If ID <> "-1" AndAlso ID <> "" Then
            R = DT.Select("id=" & ID)(0)
            secretKey = R("secretKeyID").ToString
        ElseIf Val(ReqParams("clonefromid")) > 0 Then
            R = DT.Select("id=" & ReqParams("clonefromid"))(0)
            If R("secretKeyID").ToString <> "" Then
                Dim vault As New VaultClient.DataManager(Nothing) With {
                                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                Dim rows As DataRow() = SessionBasket.Profiles.Select("id = " & ReqParams("clonefromid"))

                secretKey = R("secretKeyID").ToString
                secretKeyText = vault.GetString(0, New VaultClient.StorageKey(R("secretKeyID")))
            End If
        End If
        If R Is Nothing Then
            R = DT.NewRow
            R("id") = -1
        End If
        Dim html As New StringBuilder
        Dim exchangeID As eExchangeType = Common.ConvertInteger(R("ExchangeID"))
        Dim errors As String = ""
        Dim banks As String = ""

        Try
            Dim proxy As String = SessionBasket.GetProxy(SessionBasket.CurrentVisitor.ActiveCustomer.ID, Val(R("proxyID").ToString), True)
            banks = GetBankAccountsString(exchangeID, R("apiKey").ToString, secretKey, proxy, R("id").ToString, If(Val(ReqParams("clonefromid")) > 0, "", R("BankID").ToString))
        Catch ex As Exception
            errors = ex.Message
        End Try

        Dim proxyDD As New StringBuilder
        proxyDD.Append("<Select id='cboProxy' name='cboProxy' class='form-select' onChange='getProfileBankAccounts(""" & ReqParams("id") & """)'><option value='-1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Default") & "</option>")
        For Each pR As DataRow In SessionBasket.ProxyZones(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Select("proxyZoneId <> 1")
            If Val(R("proxyID").ToString) = pR("id") Then
                proxyDD.Append("<option selected value='" & pR("id") & "'>" & pR("name") & "</option>")
            Else
                proxyDD.Append("<option value='" & pR("id") & "'>" & pR("name") & "</option>")
            End If
        Next
        proxyDD.Append("</select>")

        Dim html2 As New StringBuilder
        html2.Append("<div class='d-none profileAddBankForm'>")
        html2.Append("<div class='profileAddBankFormInr'>")

        'html2.Append("<div class='row gEditPopMainRow'>")
        'html2.Append("<div class='col-lg-6 col-sm-12'>")

        html2.Append("<div id='popupError' class='popupError' style='display:none'></div>")

        html2.Append("<div class='row'>")

        html2.Append("<div class='col col-lg-6'>")
        html2.Append("<h4>" & LabelMgr.GetText(LabelMgr.eType.Label, "Beneficiary") & "</h4>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Name") & ":</label><div class='col-sm-8'><input type='text' id='txtWireName' name='txtWireName' class='form-control' value=''/></div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Company") & ":</label><div class='col-sm-8'><input type='text' id='txtWireCompany' name='txtWireCompany' class='form-control' value=''/></div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Country") & ":</label><div class='col-sm-8'><select id='cboWireCountry' name='cboWireCountry' class='form-select'>")
        html2.Append("<option value='US'>US</Option>")
        html2.Append("<option value='UA'>UA</Option>")
        html2.Append("<option value='EE'>EE</Option>")
        html2.Append("</select></div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Address") & ":</label><div class='col-sm-8'><input type='text' id='txtWireAddress' name='txtWireAddress' class='form-control' value=''/></div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Address 2") & ":</label><div class='col-sm-8'><input type='text' id='txtWireAddress2' name='txtWireAddress2' class='form-control' value='' /></div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "City") & ":</label><div class='col-sm-8'><input type='text' id='txtWireCity' name='txtWireCity' class='form-control' value=''/></div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "EIN / TIN") & ":</label><div class='col-sm-8'><input type='text' id='txtWireEIN' name='txtWireEIN' class='form-control' value='' data-tooltip='Look it up at eintaxid.com'/></div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Phone") & ":</label><div class='col-sm-8'><input type='text' id='txtWirePhone' name='txtWirePhone' class='form-control' value=''/></div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Landline Phone") & ":</label><div class='col-sm-8'><input type='text' id='txtWireLandPhone' name='txtWireLandPhone' class='form-control' value=''/></div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Email") & ":</label><div class='col-sm-8'><input type='text' id='txtWireEmail' name='txtWireEmail' class='form-control' value=''/></div></div>")
        html2.Append("</div>") 'end lg-6

        'html.Append("</div>") 'end col-lg-6 col-sm-12
        'html.Append("<div class='col-lg-6 col-sm-12'>")

        html2.Append("<div class='col col-lg-6'>")
        html2.Append("<h4>" & LabelMgr.GetText(LabelMgr.eType.Label, "Account") & "</h4>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & ":</label><div class='col-sm-8'><select id='cboWireType' name='cboWireType' class='form-select'>")
        html2.Append("<option value='0'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Individual") & "</Option>")
        html2.Append("<option value='1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Corporate") & "</Option>")
        html2.Append("</select></div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Currency") & ":</label><div class='col-sm-8'><select id='cboWireCurrency' name='cboWireCurrency' class='form-select'>")
        html2.Append("<option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose one") & "</Option>")
        html2.Append("<option value='EUR'>EUR</Option>")
        html2.Append("<option value='USD'>USD</Option>")
        html2.Append("</select></div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "First Name") & ":</label><div class='col-sm-8'><input type='text' id='txtWireFirst' name='txtWireFirst' class='form-control' value=''/></div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Last Name") & ":</label><div class='col-sm-8'><input type='text' id='txtWireLast' name='txtWireLast' class='form-control' value=''/></div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Account #") & ":</label><div class='col-sm-8'><input type='text' id='txtWireAccount' name='txtWireAccount' class='form-control' value=''/></div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Routing #") & ":</label><div class='col-sm-8'><input type='text' id='txtWireRouting' name='txtWireRouting' class='form-control' value=''/></div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Swift #") & ":</label><div class='col-sm-8'><input type='text' id='txtWireSwift' name='txtWireSwift' class='form-control' value=''/></div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Account Type") & ":</label><div class='col-sm-8'><select id='cboWireAccount' name='cboWireAccount' class='form-select'>")
        html2.Append("<option value='0'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Checking") & "</Option>")
        html2.Append("<option value='1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Saving") & "</Option>")
        html2.Append("</select></div></div>")
        html2.Append("</div>") 'end lg-6

        html2.Append("</div>") 'end row

        'html2.Append("</div>") 'end col-lg-6 col-sm-12
        'html2.Append("</div>") 'end gEditPopMainRow

        html2.Append("</div>") 'end profileAddBankFormInr
        html2.Append("</div>") 'end profileAddBankForm

        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Connector") & ":</label><div class='col-sm-9'><select id='cboExchange' name='cboExchange' onChange='getProfileBankAccounts(""" & ReqParams("id") & """); cboExchangeChange(); accountsEditProp()' class='form-select req'><option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "none") & "</option>")
        html.Append("<option value='1' " & If(exchangeID = eExchangeType.Binance, " selected='selected' ", "") & ">Binance</Option>")
        html.Append("<option value='7' " & If(exchangeID = eExchangeType.BinanceJE, " selected='selected' ", "") & ">Binance Jersey</Option>")
        html.Append("<option value='2' " & If(exchangeID = eExchangeType.Coinbase, " selected='selected' ", "") & ">Coinbase</Option>")
        html.Append("<option value='3' " & If(exchangeID = eExchangeType.SendWyre, " selected='selected' ", "") & ">SendWyre</Option>")
        'html.Append("<option value='5' " & If(R("exchangeID").ToString = "5", " selected='selected' ", "") & ">SendWyre External</Option>")
        html.Append("</select></div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Name") & "</label><div class='col-sm-9'> <input id='txtAppName' name='txtAppName' class='form-control req' placeholder='' value='" & If(Val(ReqParams("clonefromid")) > 0, "", R("name").ToString) & "' /> </div></div>")
        Dim onChange As String = If(R("exchangeID").ToString = "5", " onChange='getProfileBankAccounts(""" & ReqParams("id") & """)' ", "")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Proxy") & ":</label><div class='col-sm-9'><div class='input_extrabtn'><a href='javascript:void(0)' class='me-4' onclick='profTestProxy(this,""cboProxy"")' " & onChange & " data-icon=""<svg class='icon-exchange' style='height:14px;'><use xlink:href='/ui/public/content/icons/icons.svg#icon-exchange'></use></svg>""><span><svg class='icon-exchange' style='height:14px;'><use xlink:href='/ui/public/content/icons/icons.svg#icon-exchange'></use></svg>" & LabelMgr.GetText(LabelMgr.eType.Label, "Test") & "</span></a>" & proxyDD.ToString & "</div> </div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "API Key") & ":</label><div class='col-sm-9'>
                    <div class='input_extrabtn'><a href='javascript:void(0)' class='me-2' onclick='profTestAppApi(this,""" & ReqParams("id") & """,""frmEdit"")' " & onChange & " data-icon=""<svg class='icon-exchange' style='height:14px;'><use xlink:href='/ui/public/content/icons/icons.svg#icon-exchange'></use></svg>""><span><svg class='icon-exchange' style='height:14px;'><use xlink:href='/ui/public/content/icons/icons.svg#icon-exchange'></use></svg>" & LabelMgr.GetText(LabelMgr.eType.Label, "Test") & "</span></a></span></a>
                    <input type='text' id='txtAPIkey' name='txtAPIkey' class='form-control' value='" & R("apiKey").ToString & "' " & onChange & " onChange='getProfileBankAccounts(""" & ReqParams("id") & """)' onpaste='getProfileBankAccounts(""" & ReqParams("id") & """)' onkeyup='disableCboBank()'  />
                    </div></div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Secret Key") & ":</label><div class='col-sm-9'><input type='text' id='txtSecretKey' name='txtSecretKey' autocomplete='off' class='form-control' onChange='getProfileBankAccounts(""" & ReqParams("id") & """)' onpaste='getProfileBankAccounts(""" & ReqParams("id") & """)' onkeyup='disableCboBank()' value='" & If(secretKeyText <> "", secretKeyText, "") & "' " & onChange & " " & If(secretKey <> "" AndAlso secretKeyText = "", "placeholder='< hidden >'", "") & " /></div></div>")
        html.Append("<div class='fg mb-3 row " & If(exchangeID = eExchangeType.Binance, "d-none", "") & "'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Bank Account") & ":</label><div class='col-sm-9'> <div class='d-flex'>")
        html.Append("<div class='input_extrabtn short  " & If(exchangeID = eExchangeType.Binance, "d-none", "") & "'>")
        html.Append("   <a href='javascript:void(0)' class='bankAccountDetails me-4'><svg class='icon-eye'><use xlink:href='/ui/public/content/icons/icons.svg#icon-eye'></use></svg></a>")
        html.Append("   <select id='cboBank'" & IIf(banks.Contains(">none<") OrElse banks.Contains("couldn't"), " disabled='disabled' ", "") & " name='cboBank' class='form-select me-1' onChange='showDescriptor()'>")
        html.Append(banks)
        html.Append("   </select>")
        html.Append("</div>")
        html.Append("<button id='btnAddBank' type='button' onclick='profileAddBank(this, " & R("id").ToString & ")' class='btn btn-secondary d-none ms-1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Add New") & "</button></div> </div></div>")
        html2.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Tag") & ":</label><div class='col-sm-9'><input type='text' id='txtTag' name='txtTag' class='form-control' value='" & R("tag").ToString & "'/></div></div>")

        If SessionBasket.CurrentVisitor.User.SuperUser Then
            html.Append("<div class='fg mb-3 row cboLocked " & If(exchangeID <> eExchangeType.Binance, "d-none", "") & "'><Label Class='col-sm-3 col-form-label'>Coin Exchange:</label>
                            <div class='col-sm-9'>
                            <select id='cboLocked' name='cboLocked' class='form-select'>
                                <option value='0' " & If(Common.ConvertBoolean(R("locked")) = False OrElse R("lockedtype").ToString = "", " selected", "") & ">Not Used</option>
                                <option value='1' " & If(Common.ConvertBoolean(R("locked")) AndAlso R("lockedtype").ToString = "1", " selected", "") & ">Coin Exchange</option>
                                <option value='2' " & If(Common.ConvertBoolean(R("locked")) AndAlso R("lockedtype").ToString = "2", " selected", "") & ">Anonymous Exchange</option>
                            </select>
                        </div></div>")
        End If

        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        If Val(ReqParams("clonefromid")) > 0 Then
            html.Append("<script>getProfileBankAccounts(""" & ReqParams("id") & """);</script>")
        End If

        Dim out As New Dictionary(Of String, String)
        out.Add("errors", errors)
        out.Add("content", "<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & html2.ToString & "<div class='profileBankAccWrp'></div></form><script>showDescriptor();</script>")

        Return out
    End Function
    Private Shared Function BuildEditDebit(ID As String) As Dictionary(Of String, String)
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim newRow As Boolean = False
        Dim html As New StringBuilder

        Dim DT As DataTable = SessionBasket.Apps
        Dim R As DataRow = Nothing
        If ID <> "-1" AndAlso ID <> "" Then
            R = DT.Select("id=" & ID)(0)
        End If
        If R Is Nothing Then
            R = DT.NewRow
            R("id") = -1
            newRow = True
        End If

        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        If newRow Then
            html.Append("<input type='hidden' id='txtAPIkey' name='txtAPIkey' autocomplete='off' value='" & ReqParams("cloneFromId") & "'/>")

            html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Card") & ":</label><div class='col-sm-9'><select id='cboBank' name='cboBank' class='form-select'><option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose one") & "</option>")

            If ReqParams("cloneFromId") = "test" Then
                html.Append("<option value='1~1111~USD' >Visa ****-****-****-1111</Option>")
                html.Append("<option value='2~2222~USD' >Visa ****-****-****-2222</Option>")
            Else
                Dim client As New ExchangeService.TokensExchangeServiceClient
                Dim hash As String = ReqParams("cloneFromId")
                Dim res As ExchangeService.ListBitPayCardsResponse = client.ListBitpayCards(hash)
                For Each card As ExchangeService.DebitCardInfo In res.Cards.Where(Function(x) x.Provider = "galileo" AndAlso x.CardType = "virtual")
                    html.Append("<option value='" & card.Id & "~" & card.LastFourDigits & "~" & "USD' >MasterCard ****-****-****-" & card.LastFourDigits & "</Option>")
                Next
            End If

            html.Append("</select></div></div>")
        Else
            html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Card") & ":</label><div class='col-sm-9'> <input id='txtCard' name='txtCard' class='form-control' readonly='readonly' disabled value='" & R("bankID") & "' /> </div></div>")
        End If

        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Name") & ":</label><div class='col-sm-9'> <input id='txtAppName' name='txtAppName' class='form-control' placeholder='Card Name' value='" & R("name") & "' /> </div></div>")
        If newRow Then
            html.Append("<div class='fg mb-3 row'><Label Class='col-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Create a New Account") & ":</label>")
            html.Append("<div class='col-9'>")
            html.Append("   <div class='modCheckBox mt-1 fl cn'><input type='checkbox' id='chkNewAcc' name='chkNewAcc' value='0' data-runafter='bridgeNewAccount()'/><label for='chkNewAcc' class='form-label'></label></div>")
            html.Append("</div></div>")
        End If

        html.Append("<div class='fg mb-3 row rowSeparatorTitle'><span>" & LabelMgr.GetText(LabelMgr.eType.Label, "Card Auto Replenish Settings") & "</span></div>")

        html.Append("<div class='fg mb-3 row autpRepRow' style='margin-top:8px; margin-bottom:0;'><Label Class='col-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Auto Replenish") & ": <a href='javascript:void(0)' class='gridEdit-infoBtn' onclick=""overlayBoxInnerPopup('" & LabelMgr.GetText(LabelMgr.eType.Help, "cardAutoReplenish") & "', '" & LabelMgr.GetText(LabelMgr.eType.Label, "Auto Replenish") & "', false)"" data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='/ui/public/content/icons/icons.svg#icon-help-circled'></use></svg></a></label>")
        html.Append("<div class='col-9 modCheckBoxesWrp'>")
        html.Append("   <div class='modCheckBox'><input type='checkbox' id='chkReplenish' onchange='accountsEditProp()' name='chkReplenish' value='1' " & If(Common.ConvertBoolean(R("autoReplinish")), " checked='checked' ", "") & "/><label for='chkReplenish' class='form-label'></label></div>")
        html.Append("</div></div>")

        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Minimal Balance") & ":</label><div class='col-sm-9'> <input type='text' data-format='currency' id='txtReplenishMin' name='txtReplenishMin' class='form-control maxW_1' value='" & Common.ConvertDecimal(R("autoReplinishMinTrigger")) & "'/> </div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Replenish Amount") & ":</label><div class='col-sm-9'> <input type='text' data-format='currency' id='txtReplenishAmount' name='txtReplenishAmount' class='form-control maxW_1' value='" & Common.ConvertDecimal(R("autoReplinishAmount")) & "'/> </div></div>")

        html.Append("</div>") 'end col-lg-6 col-sm-12
        'html.Append("<div class='col-lg-6 col-sm-12'>")
        'html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Dim out As New Dictionary(Of String, String)
        out.Add("errors", "")
        out.Add("content", "<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "<div class='profileBankAccWrp'></div></form><script>showDescriptor();</script>")

        Return out
    End Function
    Private Shared Function BuildEditWalletPopup(ID As String) As Dictionary(Of String, String)
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim secretKey As String = ""
        Dim newRow As Boolean = False

        Dim DT As DataTable = SessionBasket.Apps
        Dim R As DataRow = Nothing
        If ID <> "-1" AndAlso ID <> "" Then
            R = DT.Select("id=" & ID)(0)
            secretKey = R("secretKeyID").ToString
        ElseIf Val(ReqParams("clonefromid")) > 0 Then
            R = DT.Select("id=" & ReqParams("clonefromid"))(0)
        End If
        If R Is Nothing Then
            R = DT.NewRow
            R("id") = -1
            R("bankName") = SessionBasket.CurrentVisitor.ActiveCustomer.coinCode
            R("useIntermediate") = 2
            R("clearGas") = 2
            newRow = True
        End If

        Dim wallet As String = ""
        Dim walletButton As String = ""
        If Len(R("bankID").ToString) > 10 Then
            wallet = Left(R("bankID"), 5) & " ... " & Right(R("bankID"), 5)
            walletButton = "<button id='butPrivateToken' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Label, "Copy") & "' type='button' onclick='copyTextToClipboard(this,""" & R("bankID") & """)' class='btn btn-default'><svg class='icon-files'><use xlink:href='/ui/public/content/icons/icons.svg#icon-files'></use></svg></button>"
        ElseIf R("bankID").ToString = "" Then
            walletButton = "<button id='butPrivateToken' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Label, "Create a New Wallet") & "' type='button' onclick='markNewWallet(this, ""new"")' class='btn btn-secondary ms-1 btn-xs'><svg class='icon-add-plus'><use xlink:href='/ui/public/content/icons/icons.svg#icon-add-plus'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "New") & "</button>" &
                "<button id='butClearNew' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Label, "Enter Wallet Address") & "' type='button' onclick='markNewWallet(this, ""manual"")' style='display:none;' class='btn btn-secondary ms-1 btn-xs'><svg class='icon-trash-o'><use xlink:href='/ui/public/content/icons/icons.svg#icon-trash-o'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "Clear") & "</button>" &
                "<button id='butImportWallet' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Label, "Import Existing Wallet") & "' type='button' onclick='markExistingWallet(this)' class='btn btn-secondary ms-1 btn-xs'><svg class='icon-wallet-money'><use xlink:href='/ui/public/content/icons/icons.svg#icon-wallet-money'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "Import") & "</button>"
        End If
        Dim primaryAccount As Boolean = R("id") = SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.AppID

        Dim html As New StringBuilder
        Dim regenerateDays As Integer() = {1, 3, 7, 30, 60, 90}

        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>Name:</label><div class='col-sm-9'> <input id='txtAppName' name='txtAppName' class='form-control req' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "Wallet Name") & "' value='" & R("Name").ToString & "' /> </div></div>")

        If Not primaryAccount Then

            Dim coins As String = ""
            Dim aCoin As String = "Select a Coin"
            html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Coin") & ":</label><div class='col-sm-9'>
            <select id='cboCoin' name='cboCoin' class='form-select d-none req' onchange='accountsEditProp(); profileNetworkGet(this)'><option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose one") & "</option>")
            For Each coin As GlobalStaffingCrypto.CryptoCoin In SessionBasket.CurrentVisitor.ActiveCustomer.PublicCoins.Where(Function(x) x.isTronBlockchain = False)
                html.Append("<option value='" & coin.CoinCode & "' " & If(newRow = False AndAlso R("bankName").ToString = coin.CoinCode, " selected='selected' ", "") & ">" & coin.CoinCode & "</Option>")
                coins &= "<span class='gs_cm_item " & If(newRow = False AndAlso R("bankName").ToString = coin.CoinCode, "active", "") & "' value='" & coin.CoinCode & "' " & If(newRow = False AndAlso R("bankName").ToString = coin.CoinCode, " selected='selected' ", "") & "> <span class='p-r' style='top:-2px;'><img style='width:21px; height:21px;' src='/ui/public/content/icons/crypto/" & coin.CoinCode.ToLower & ".svg' /><span class='p-r ms-1' style='top:2px;'>" & coin.CoinCode & "</span></span> </span>"
                If newRow = False AndAlso R("bankName").ToString = coin.CoinCode Then
                    aCoin = coin.CoinCode
                End If
            Next
            html.Append("</select>")
            html.Append("       <div class='gsContextMenu tiny w100' onclick='gsContextMenu(this,event)' data-dropdown data-update='cboCoin'>
                                <span>" & aCoin & "</span>
                                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                    " & coins & "
                                </div>
                            </div>")
            html.Append("</div></div>")

            'html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Coin") & ":</label><div class='col-sm-9'><select id='cboCoin' name='cboCoin' onchange='accountsEditProp(); profileNetworkGet(this)' class='form-control'><option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose one") & "</option>")
            'For Each coin As KeyValuePair(Of String, GlobalStaffingCrypto.CryptoCoin) In SessionBasket.CurrentVisitor.ActiveCustomer.Coins
            '    html.Append("<option value='" & coin.Key & "' " & If(newRow, "", If(R("bankName").ToString = coin.Key, " selected='selected' ", "")) & " >" & coin.Key & "</Option>") ' " & If(R("bankName").ToString = coin.Key, " selected='selected' ", "") &
            'Next
            'html.Append("</select></div></div>")

            html.Append("<div class='fg mb-3 row cboNetworkRow'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Network") & ":</label><div class='col-sm-9'>
                <select id='cboNetwork' name='cboNetwork' class='form-select d-none req'>")
            If R("network").ToString <> "" Then
                Dim N = SessionBasket.AvailableNetworks(R("bankName").ToString).FirstOrDefault(Function(x) x.ID = R("network").ToString)
                html.Append("<option value='" & N.ID & "' selected>" & N.Value & "</option>")
            End If
            html.Append("</select>")
            html.Append("       <div class='gsContextMenu tiny w100' onclick='gsContextMenu(this,event)' data-dropdown data-update='cboNetwork'>
                                <span></span>
                                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>")
            html.Append("           </div>
                            </div>")
            html.Append("</div></div>")


            html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>Wallet:</label><div class='col-sm-9'>" &
            "<div class='d-flex mdb'>" &
            If(wallet.Contains("..."), "<div class='input_extrabtn'>", "") &
            If(wallet.Contains("..."), "<a href='https://etherscan.io/address/" & R("bankID") & "' target='_blank'><svg class='icon-eye'><use xlink:href='/ui/public/content/icons/icons.svg#icon-eye'></use></svg>" & LabelMgr.GetText(LabelMgr.eType.Label, "View") & "</a>", "") &
            "<input type='text' id='cboBank' name='cboBank' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "pWalletAddress") & "' class='form-control me-1" & If(wallet.Contains("..."), " me-1", "") & " mmb-1' value='" & wallet & "' " & If(wallet.Contains("..."), " readonly='readonly' ", "") & "/>" &
            If(wallet.Contains("..."), "</div>", "") & "<div class='nowrap text-right'>" & walletButton & "</div>" & "</div></div></div>")


            html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Private Key") & ":</label><div class='col-sm-9'><input type='text' id='txtSecretKey' name='txtSecretKey' autocomplete='off' class='form-control' value='' " & If(ID = -1, "readonly='readonly'", "") & " " & If(R("secretKeyID").ToString <> "", "placeholder='< " & LabelMgr.GetText(LabelMgr.eType.Label, "hidden") & " >'", "") & " /> <small class='muted'>*" & LabelMgr.GetText(LabelMgr.eType.Help, "readonlyWalletNote") & "</small> </div></div>")

        Else
            html.Append("<input type='hidden' id='cboCoin' name='cboCoin' value='" & R("bankName").ToString & "' />")
            html.Append("<input type='hidden' id='cboNetwork' name='cboNetwork' value='" & R("network").ToString & "' />")
        End If

        html.Append("<div class='fg mb-3 row' style='margin-top:8px; margin-bottom:0;'><Label Class='col-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Floating Wallet") & ": <a href='javascript:void(0)' class='gridEdit-infoBtn' onclick=""overlayBoxInnerPopup('" & LabelMgr.GetText(LabelMgr.eType.Help, "floatingWalletNote") & "', '" & LabelMgr.GetText(LabelMgr.eType.Label, "Floating Wallet") & "', false)"" data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='/ui/public/content/icons/icons.svg#icon-help-circled'></use></svg></a></label>")
        html.Append("<div class='col-sm-9'><select id='cboRecreate' name='cboRecreate' class='form-select' onchange='accountsEditProp()'><option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "Off") & "</option>")
        For Each d In regenerateDays
            html.Append("<option value='" & d & "' " & If(R("recreateInterval").ToString = d.ToString, " selected='selected' ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Every XXX days").Replace("XXX", d) & "</Option>")
        Next
        html.Append("</select>")
        If primaryAccount AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.TempWallet = "" Then
            html.Append("<span id='floatWarning' class='d-none p15 db mt-3 shadow_m borderRadius b-2 b-light'>" & LabelMgr.GetText(LabelMgr.eType.Help, "floatWarning") & "</span>")
        End If
        html.Append("</div></div>")

        If Not primaryAccount AndAlso R("secretKeyID").ToString = "" Then
            html.Append("<div class='fg mb-3 row autpRepRow disabled' style='margin-top:8px; margin-bottom:0;'><Label Class='col-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Replenish Gas") & ": <a href='javascript:void(0)' class='gridEdit-infoBtn' onclick=""overlayBoxInnerPopup('" & LabelMgr.GetText(LabelMgr.eType.Help, "replenishWalletNote") & "', '" & LabelMgr.GetText(LabelMgr.eType.Label, "Replenish Gas") & "', false)"" data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='/ui/public/content/icons/icons.svg#icon-help-circled'></use></svg></a></label>")
            html.Append("<div class='col-9 modCheckBoxesWrp'>")
            html.Append("   <div class='modCheckBox'><input type='checkbox' id='chkReplenish' name='chkReplenish' value='1' " & If(Common.ConvertBoolean(R("autoReplinish")), " checked='checked' ", "") & "/><label for='chkReplenish' class='form-label'></label></div>")
            html.Append("</div></div>")

        End If

        'If primaryAccount Then
        html.Append("<div class='fg mb-3 row' style='margin-top:8px; margin-bottom:0;'><Label Class='col-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Proxy Wallet") & ": <a href='javascript:void(0)' class='gridEdit-infoBtn' onclick=""overlayBoxInnerPopup('" & LabelMgr.GetText(LabelMgr.eType.Help, "proxyWalletNote") & "', '" & LabelMgr.GetText(LabelMgr.eType.Label, "Proxy Wallet") & "', false)"" data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='/ui/public/content/icons/icons.svg#icon-help-circled'></use></svg></a></label>")
        html.Append("<div class='col-sm-9'>
                    <select id='cboRecreate' name='cboUseIntermediate' class='form-select' onchange='accountsEditProp()'>
                        <option value='0' " & If(Val(R("useIntermediate").ToString) = eChoice.Auto, " selected='selected' ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Auto") & "</option>
                        <option value='1' " & If(Val(R("useIntermediate").ToString) = eChoice.Yes, " selected='selected' ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "On") & "</option>
                        <option value='2' " & If(Val(R("useIntermediate").ToString) = eChoice.No, " selected='selected' ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Off") & "</option>
                    </select>
                    </div></div>")

        html.Append("<div class='fg mb-3 row' style='margin-top:8px; margin-bottom:0;'><Label Class='col-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Threat Monitor") & ": <a href='javascript:void(0)' class='gridEdit-infoBtn' onclick=""overlayBoxInnerPopup('" & LabelMgr.GetText(LabelMgr.eType.Help, "threatNote") & "', '" & LabelMgr.GetText(LabelMgr.eType.Label, "Threat Monitor") & "', false)"" data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='/ui/public/content/icons/icons.svg#icon-help-circled'></use></svg></a></label>")
        html.Append("<div class='col-sm-9'>
                    <select id='cboRecreate' name='cboClearGas' class='form-select' onchange='accountsEditProp()'>
                        <option value='0' " & If(Val(R("clearGas").ToString) = eChoice.Auto, " selected='selected' ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Auto") & "</option>
                        <option value='1' " & If(Val(R("clearGas").ToString) = eChoice.Yes, " selected='selected' ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "On") & "</option>
                        <option value='2' " & If(Val(R("clearGas").ToString) = eChoice.No, " selected='selected' ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Off") & "</option>
                    </select>
                    </div></div>")

        'End If

        If Not primaryAccount Then
            html.Append("<div class='fg mb-3 row' style='margin-top:8px; margin-bottom:0;'><Label Class='col-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Forward To") & ": <a href='javascript:void(0)' class='gridEdit-infoBtn' onclick=""overlayBoxInnerPopup('" & LabelMgr.GetText(LabelMgr.eType.Help, "forwardNote") & "', '" & LabelMgr.GetText(LabelMgr.eType.Label, "Forward To") & "', false)"" data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='/ui/public/content/icons/icons.svg#icon-help-circled'></use></svg></a></label>")
            html.Append("<div class='col-sm-9'>
                    <select id='cboforwardToGroupID' name='cboforwardToGroupID' class='form-select' onchange='accountsEditProp()'>
                        <option value='0'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Off") & "</option>")
            For Each A In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
                If A.AppID <> R("id") AndAlso (A.Type = eAccountType.StorageWallet OrElse A.Type = eAccountType.IncomeWallet) AndAlso A.IsTransferAllowed Then
                    html.Append("<option value='" & A.GroupID & "' " & If(Val(R("forwardToGroupID").ToString) = A.GroupID, " selected='selected' ", "") & ">" & A.DisplayName & "</option>")
                End If
            Next
            html.Append("</select>
                    </div></div>")
        End If

        html.Append("</div>") 'end col-lg-6 col-sm-12
        'html.Append("<div class='col-lg-6 col-sm-12'>")
        'html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Dim out As New Dictionary(Of String, String)
        out.Add("errors", "")
        out.Add("content", "<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>")

        Return out
    End Function
    Private Shared Function BuildEditAccountPopup(ID As String) As Dictionary(Of String, String)
        Dim W As Account
        Dim mode As String = ""
        Dim readOnlyMode As String = ""
        Dim whereClause As String = ""
        Dim appName As String = ""

        If ID.StartsWith("accountW") Then
            mode = "accountW"
            ID = ID.Replace("accountW", "")
            whereClause = "exchangeID is null and plaidID is null and archiveDate is null"
            appName = "Wallet"
        ElseIf ID.StartsWith("accountC") Then
            mode = "accountC"
            ID = ID.Replace("accountC", "")
            whereClause = "exchangeID is not null and exchangeID <> 5 and isnull(locked,0) = 0 and archiveDate is null"
            appName = "Connector"
        ElseIf ID.StartsWith("accountD") Then
            mode = "accountD"
            ID = ID.Replace("accountD", "")
            whereClause = "cardExternalID is not null"
            appName = "Debit Card"
        ElseIf ID.StartsWith("accountB") Then
            mode = "accountB"
            ID = ID.Replace("accountB", "")
            whereClause = "plaidID is not null"
            appName = "Bank"
        End If

        If ID <> "-1" AndAlso ID <> "" Then
            W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FindAccount(ID)
        Else
            W = New Account
            W.ID = -1
            If mode = "accountW" Then
                W.Type = eAccountType.StorageWallet
                W.Favorite = True
            ElseIf mode = "accountB" Then
                W.Type = eAccountType.Bank
            ElseIf mode = "accountD" Then
                W.Type = eAccountType.DebitCard
                W.Favorite = True
            Else
                W.Type = eAccountType.Exchange
            End If
        End If

        Select Case W.Type
            Case eAccountType.IncomeWallet, eAccountType.InterestWalet
                readOnlyMode = " disabled readonly "
            Case eAccountType.StorageWallet
                If W.nftStorage OrElse W.subAccount Then
                    readOnlyMode = " disabled readonly "
                End If
        End Select

        Dim html As New StringBuilder

        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        'html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>Type:</label><div class='col-sm-9'> <input id='txtType' name='txtType' class='form-control' placeholder='Account Type' value='" & W.TypeName & "' disabled readonly /> </div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & appName & ":</label><div class='col-sm-9'>
            <div class='d-flex'>
            <select id='cboApp' name='cboApp' class='form-select req' onchange='cboAppChange()' " & readOnlyMode & "><option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "None") & "</option>")
        For Each aR In SessionBasket.Apps.Select(whereClause)
            Dim name As String = aR("name")
            Dim displayName As String = aR("name")

            If mode = "accountW" Then

                If Len(aR("name")) > 6 AndAlso aR("name").ToString.EndsWith(Right(aR("bankID"), 5)) Then
                    name = Left(aR("name"), Len(aR("name")) - 6)
                End If
                displayName = name & " " & Right(aR("bankID"), 5)
            End If

            html.Append("<option value='" & aR("id") & "' " & If(aR("id").ToString = W.AppID, " selected='selected' ", "") & " data-name='" & name & "' data-transfer='" & If(aR("secretKeyID").ToString <> "", "allow", "restrict") & "'>" & displayName & "</Option>")
        Next
        html.Append("</select>")

        If readOnlyMode = "" Then
            If mode = "accountW" Then
                html.Append("<a href='javascript:void(0)' onclick='accountsNew(""wallet-1"")' class='btn btn-secondary ms-2'><svg class='icon-add-plus me-0'><use xlink:href='/ui/public/content/icons/icons.svg#icon-add-plus'></use></svg></a>")
            ElseIf mode = "accountC" Then
                html.Append("<a href='javascript:void(0)' onclick='accountsNew(""app-1"")' class='btn btn-secondary ms-2'><svg class='icon-add-plus me-0'><use xlink:href='/ui/public/content/icons/icons.svg#icon-add-plus'></use></svg></a>")
            ElseIf mode = "accountD" Then
                html.Append("<a href='javascript:void(0)' onclick='accountsNew(""debit-1"")' class='btn btn-secondary ms-2'><svg class='icon-add-plus me-0'><use xlink:href='/ui/public/content/icons/icons.svg#icon-add-plus'></use></svg></a>")
            End If
        End If

        html.Append("</div>") 'end d-flex
        html.Append("</div></div>")
        'If W.Type = eAccountType.Exchange Then
        '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>Bank:</label><div class='col-sm-9'><select id='cboBank' name='cboBank' class='form-control' " & readOnlyMode & "><option value=''>None</option>")
        '    For Each aR In SessionBasket.Plaids.Tables("Plaid").Rows
        '        html.Append("<option value='" & aR("id") & "' " & If(aR("id").ToString = W.PlaidID, " selected='selected' ", "") & ">" & aR("name") & "</Option>")
        '    Next
        '    html.Append("</select></div></div>")
        'End If
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Name") & ":</label><div class='col-sm-9'> <input id='txtWalletName' name='txtWalletName' class='form-control req' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "pAccount Name") & "' value='" & W.Name & "' maxlength='100' /> </div></div>")
        If W.Type = eAccountType.StorageWallet AndAlso (W.ID <= 0 OrElse W.PrivateKeyID <> "") AndAlso W.nftStorage = False AndAlso W.subAccount = False Then
            html.Append("<input type='hidden' id='chkBalance' name='chkBalance' value='1'/>")
            html.Append("<div class='fg mb-3 row rowEarnIntr'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Earn Interest") & ":</label>")
            html.Append("<div class='col-sm-9'>")
            'html.Append("   <div class='modCheckBox mt-1 fl cn'><input type='checkbox' id='chkInvest' onChange='walletAutoEarn()' name='chkInvest' value='1'" & If(W.AutoInvest, " checked='checked' ", "") & "/><label for='chkInvest'></label></div>")
            html.Append("   <select id='cboInterest' name='cboInterest' class='form-select req' onchange='walletAutoEarn()'>")
            html.Append("       <option value ='' disabled " & If(W.ID = -1, " selected ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose one") & "</option>")
            html.Append("       <option value ='0'" & If(W.ID > 0 AndAlso Not W.AutoInvest, " selected ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "No") & "</option>")
            html.Append("       <option value ='1'" & If(W.ID > 0 AndAlso W.AutoInvest, " selected ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Yes") & "</option></select>")
            html.Append("   <span class='w_editAutoInvest infoEditRowTxt fl cn'>* " & LabelMgr.GetText(LabelMgr.eType.Label, "In Accordance With") & " <a href='javascript:void(0)' onclick='walletAutoEarn(true)'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Terms Of Contract") & "</a></span>")
            html.Append("</div></div>")
        ElseIf W.Type = eAccountType.DebitCard Then
            html.Append("<input type='hidden' id='chkBalance' name='chkBalance' value='1'/>")
        End If
        If W.Type <> eAccountType.IncomeWallet AndAlso W.Type <> eAccountType.InterestWalet Then
            html.Append("<div class='fg mb-3 row'><Label Class='col-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Pin on Dashboard") & ":</label>")
            html.Append("<div class='col-9 modCheckBoxesWrp'>")
            html.Append("   <div class='modCheckBox fl cn mfr'><input type='checkbox' id='chkPinned' name='chkPinned' value='1'" & If(W.Favorite, " checked='checked' ", "") & "/><label class='form-label' for='chkPinned'></label></div>")
            html.Append("</div></div>")
        End If
        If W.Type = eAccountType.Exchange OrElse W.Type = eAccountType.Bank Then
            html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Track Balances") & ":</label>")
            html.Append("<div class='col-sm-9'>")
            html.Append("   <div class='modCheckBox mt-1 fl cn'><input type='checkbox' id='chkBalance' name='chkBalance' value='1'" & If(W.CheckBalance, " checked='checked' ", "") & "/><label class='form-label' for='chkBalance'></label></div>")
            html.Append("</div></div>")
        End If



        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Dim out As New Dictionary(Of String, String)
        out.Add("errors", "")
        out.Add("content", "<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>")

        Return out
    End Function



    Public Shared Function Save(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim res As HttpResponseMessage = Nothing

        Dim id As String = ReqParams("id")
        If id.StartsWith("link") Then
            res = SaveLinkName(Request, False, id.Replace("link", ""))
        ElseIf id.StartsWith("debit") Then
            res = SaveApp(Request, False, id)
        ElseIf id.StartsWith("app") Then
            res = SaveApp(Request, False, id)
        ElseIf id.StartsWith("wallet") Then
            res = SaveApp(Request, False, id)
        ElseIf id.StartsWith("accountW") Then
            res = SaveAccount(Request, False, id)
        ElseIf id.StartsWith("accountC") Then
            res = SaveAccount(Request, False, id)
        ElseIf id.StartsWith("accountD") Then
            res = SaveAccount(Request, False, id)
        ElseIf id.StartsWith("accountB") Then
            res = SaveAccount(Request, False, id)
        ElseIf id.StartsWith("dash_account") Then
            res = SaveAccountDash(Request, id)
        End If

        Return res
    End Function
    Public Shared Function Remove(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim id As String = ReqParams("id")
        Dim res As HttpResponseMessage = Nothing

        If id.StartsWith("link") Then
            res = SaveLinkName(Request, True, id.Replace("link", ""))
        ElseIf id.StartsWith("wallet") OrElse id.StartsWith("app") Then
            res = SaveApp(Request, True, id)
        ElseIf id.StartsWith("accountW") Then
            res = SaveAccount(Request, True, id)
        ElseIf id.StartsWith("accountC") OrElse id.StartsWith("accountD") OrElse id.StartsWith("accountW") OrElse id.StartsWith("accountB") Then
            res = SaveAccount(Request, True, id)
        End If

        Return res
    End Function

    Private Shared Function SaveLinkName(Request As HttpRequestMessage, Delete As Boolean, ID As String) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim newRow As Boolean = (ID = -1)
        Dim errors As New List(Of DataItem)

        If Not Delete Then
            If String.IsNullOrEmpty(ReqParams("txtPlaidName")) Then errors.Add(New DataItem With {.ID = "txtPlaidName", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "NameRequired")})
        End If

        If errors.Count = 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim R As DataRow = Nothing
            Dim DT As DataTable = SessionBasket.Plaids.Tables("Plaid")

            R = DT.Select("id=" & ID)(0)

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", R("id")))
            If Not Delete Then
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            Else
                params.Add(New SqlParameter("@customerID", 0))
            End If
            params.Add(New SqlParameter("@name", ReqParams("txtPlaidName")))
            params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
            Dim dtNew = DB.ExecuteDT(CN, "spSavePlaidToken", params.ToArray)

            If Not Delete Then
                For Each aR In R.GetChildRows("Account")
                    Dim newMask As String = ReqParams("txtPlaidAccount" & aR("id")).ToString.Trim

                    params.Clear()
                    params.Add(New SqlParameter("@id", aR("id")))
                    params.Add(New SqlParameter("@tokenID", ID))
                    If newMask <> "" Then params.Add(New SqlParameter("@maskCustom", newMask))

                    DB.ExecuteDT(CN, "spSavePlaidAccount", params.ToArray)
                Next
            End If

            ID = dtNew.Rows(0).Item("id") 'refresh if new record

            SessionBasket.Plaids = Nothing
            SessionBasket.Apps = Nothing

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            If Delete = False Then 'not delete
                DT = SessionBasket.Plaids.Tables("Plaid")
                Dim rows = DT.Select("id=" & ID)
                If rows.Count > 0 Then
                    res.Content = New StringContent(BuildPlaidGridRow(rows(0), True))
                End If
            End If
            Return res
        Else
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If
    End Function
    Private Shared Function SaveAccountDash(Request As HttpRequestMessage, ID As String) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim mode As String = ""
        If ID.StartsWith("dash_accountW") Then
            mode = "accountW"
            ID = ID.Replace("dash_accountW", "")
        ElseIf ID.StartsWith("dash_accountC") Then
            mode = "accountC"
            ID = ID.Replace("dash_accountC", "")
        ElseIf ID.StartsWith("dash_accountD") Then
            mode = "accountD"
            ID = ID.Replace("dash_accountD", "")
        ElseIf ID.StartsWith("dash_accountB") Then
            mode = "accountB"
            ID = ID.Replace("dash_accountB", "")
        End If

        Dim errors As New List(Of DataItem)

        Dim DT As DataTable
        Dim W As Account
        Dim newRecord As Boolean = False
        Dim syncWallet As Boolean = False

        If ID > 0 Then
            W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FindAccount(ID)
        Else
            W = New Account
            W.ID = -1
            If mode = "accountW" Then
                W.Type = eAccountType.StorageWallet
                syncWallet = True
            ElseIf mode = "accountC" Then
                W.Type = eAccountType.Exchange
            ElseIf mode = "accountD" Then
                W.Type = eAccountType.DebitCard
            Else
                W.Type = eAccountType.Bank
            End If
            newRecord = True
        End If

        Dim chkPinned = Common.ConvertString(ReqParams("chkPinned"))
        Dim txtWalletName = Common.ConvertString(ReqParams("txtWalletName"))

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As List(Of SqlParameter)
        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", ID))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
        If W.Type <> eAccountType.InterestWalet AndAlso W.Type <> eAccountType.IncomeWallet Then params.Add(New SqlParameter("@favorite", chkPinned))
        If txtWalletName.Trim <> "" Then params.Add(New SqlParameter("@name", txtWalletName))

        DT = DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)
        ID = DT.Rows(0).Item("id") 'refresh if new record

        If txtWalletName.Trim <> "" Then
            W.Name = txtWalletName
        End If
        W.Favorite = (chkPinned = "1")

        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(BuildAccountGridRow(W, True))
        Return res

    End Function
    Private Shared Function SaveAccount(Request As HttpRequestMessage, Delete As Boolean, ID As String) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim mode As String = ""
        If ID.StartsWith("accountW") Then
            mode = "accountW"
            ID = ID.Replace("accountW", "")
        ElseIf ID.StartsWith("accountC") Then
            mode = "accountC"
            ID = ID.Replace("accountC", "")
        ElseIf ID.StartsWith("accountD") Then
            mode = "accountD"
            ID = ID.Replace("accountD", "")
        ElseIf ID.StartsWith("accountB") Then
            mode = "accountB"
            ID = ID.Replace("accountB", "")
        End If

        Dim errors As New List(Of DataItem)

        Dim DT As DataTable
        Dim W As Account
        Dim newRecord As Boolean = False
        Dim syncWallet As Boolean = False

        If ID > 0 Then
            W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FindAccount(ID)
        Else
            W = New Account
            W.ID = -1
            If mode = "accountW" Then
                W.Type = eAccountType.StorageWallet
                syncWallet = True
            ElseIf mode = "accountC" Then
                W.Type = eAccountType.Exchange
            ElseIf mode = "accountD" Then
                W.Type = eAccountType.DebitCard
            Else
                W.Type = eAccountType.Bank
            End If
            newRecord = True
        End If

        Dim txtWalletName = Common.ConvertString(ReqParams("txtWalletName"))
        Dim cboApp = Common.ConvertString(ReqParams("cboApp"))
        Dim cboBank = Common.ConvertString(ReqParams("cboBank"))
        Dim chkInvest = Common.ConvertString(ReqParams("cboInterest"))
        Dim chkPinned = Common.ConvertString(ReqParams("chkPinned"))
        Dim chkBalance = Common.ConvertString(ReqParams("chkBalance"))

        If Delete = False Then
            If txtWalletName.Trim = "" Then
                errors.Add(New DataItem With {.ID = "txtWalletName", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "accountNameRequired")})
            ElseIf Len(txtWalletName) > 100 Then
                errors.Add(New DataItem With {.ID = "txtWalletName", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "accountNameLength")})
            End If
            If W.Type <> eAccountType.IncomeWallet AndAlso cboApp = "" Then errors.Add(New DataItem With {.ID = "cboApp", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "appRequired")})
            'If W.Type = eAccountType.Exchange AndAlso cboBank = "" Then errors.Add(New DataItem With {.ID = "cboBank", .Value = "Bank is required"})
            If mode = "accountW" AndAlso cboApp <> "" AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID <> ID AndAlso x.AppID = cboApp) IsNot Nothing Then
                errors.Add(New DataItem With {.ID = "cboApp", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "anotherAccount")})
            End If
            If W.Type = eAccountType.StorageWallet AndAlso W.PrivateKeyID <> "" AndAlso chkInvest = "" Then errors.Add(New DataItem With {.ID = "cboInterest", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "earnInterestedRequired")})
        End If

        If errors.Count = 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim params As List(Of SqlParameter)
            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            If Delete = False Then params.Add(New SqlParameter("@typeID", W.Type)) Else params.Add(New SqlParameter("@typeID", 0))
            params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@name", txtWalletName))
            If cboApp <> "" Then params.Add(New SqlParameter("@appID", cboApp))
            If cboBank <> "" Then params.Add(New SqlParameter("@plaidID", cboBank))
            If chkInvest <> "" Then params.Add(New SqlParameter("@autoInvest", chkInvest))
            If W.Type <> eAccountType.InterestWalet AndAlso W.Type <> eAccountType.IncomeWallet Then params.Add(New SqlParameter("@favorite", chkPinned))
            If W.Type <> eAccountType.InterestWalet AndAlso W.Type <> eAccountType.IncomeWallet Then params.Add(New SqlParameter("@checkBalance", chkBalance))


            DT = DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)
            ID = DT.Rows(0).Item("id") 'refresh if new record

            If Delete = False Then
                Dim exchangeID As eExchangeType = eExchangeType.None
                If cboApp <> "" Then
                    Dim rows As DataRow() = SessionBasket.Apps.Select("id = " & cboApp)
                    W.Address = rows(0)("bankID").ToString
                    W.AutoInvest = If(chkInvest = "1", True, False)
                    W.AppID = cboApp
                    'W.CoinCode = rows(0)("bankName").ToString
                    W.PrivateKeyID = rows(0)("secretKeyID").ToString
                    'W.bbCoinCode = rows(0)("bbCoinCode").ToString
                    W.bbWallet = rows(0)("bbWallet").ToString
                    If cboBank <> "" Then W.PlaidID = cboBank
                    exchangeID = Common.ConvertInteger(rows(0)("exchangeID"))
                    If newRecord Then
                        Dim c = W.Coins.FirstOrDefault(Function(x) x.coinCode.ToUpper = rows(0)("bankName").ToString.ToUpper AndAlso x.network.ToUpper = rows(0)("network").ToString.ToUpper)
                        If c Is Nothing Then
                            W.Coins.Add(New AccountCoin With {.bbCoinCode = rows(0)("bbCoinCode").ToString.ToUpper, .coinCode = rows(0)("bankName").ToString.ToUpper, .network = rows(0)("network").ToString.ToUpper})
                        End If
                    End If
                End If
                W.ID = ID
                W.Name = txtWalletName
                W.Favorite = chkPinned = "1"
                W.CheckBalance = chkBalance = "1"
                If W.CoinCode = "" And exchangeID = eExchangeType.None Then
                    'W.CoinCode = "USDC"
                    Throw New Exception("Account CoinCode is missing")
                End If

                If newRecord Then
                    SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Add(W)
                    If mode = "accountW" Then
                        Dim C As CryptoCoin
                        If W.IsBB Then
                            C = SessionBasket.CurrentVisitor.ActiveCustomer.Coin(W.Coins(0).bbCoinCode, "BB")
                        Else
                            C = SessionBasket.CurrentVisitor.ActiveCustomer.Coin(W.Coins(0).coinCode, W.Coins(0).network)
                        End If

                        Dim temp As Decimal = CDec(Threading.Tasks.Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(If(W.IsBB, W.bbWallet, W.Address), C)).GetAwaiter.GetResult())
                        Dim coinAmount As Decimal = temp / CDec(Math.Pow(10, C.Decimals))
                        Dim fiatAmount As Decimal = CoinRates.GetAmountFromCoinAsync(W.CoinCode, SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode, coinAmount).GetAwaiter.GetResult
                        SessionBasket.SetAvailableFunds(SessionBasket.CurrentVisitor.ActiveCustomer.ID, ID, W.Address, W.CoinCode, fiatAmount, coinAmount)
                    End If
                End If
            Else
                SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Remove(W)
            End If

            If newRecord OrElse Delete Then
                SessionBasket.Apps = Nothing
            End If

            SessionBasket.Visitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.Visitor

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            If Not Delete Then
                res.Content = New StringContent(BuildAccountGridRow(W, True))
            End If
            Return res
        Else
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If

    End Function
    Private Shared Function SaveApp(Request As HttpRequestMessage, Delete As Boolean, ID As String) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim mode As String = ""
        If ID.StartsWith("app") Then
            mode = "app"
            ID = ID.Replace("app", "")
        ElseIf ID.StartsWith("wallet") Then
            mode = "wallet"
            ID = ID.Replace("wallet", "")
        ElseIf ID.StartsWith("debit") Then
            mode = "debit"
            ID = ID.Replace("debit", "")
        End If


        Dim ExchangeID As ExchangeService.Exchange = Val(ReqParams("cboExchange"))
        Dim txtAPIkey = Common.ConvertString(ReqParams("txtAPIkey"))
        Dim txtSecretKey = Common.ConvertString(ReqParams("txtSecretKey")).Trim
        Dim cboBank = Common.ConvertString(ReqParams("cboBank")).Trim
        Dim cboCoin = Common.ConvertString(ReqParams("cboCoin"))
        Dim network = Common.ConvertString(ReqParams("cboNetwork"))
        Dim cboProxy = Common.ConvertString(ReqParams("cboProxy"))
        Dim txtAppName = Common.ConvertString(ReqParams("txtAppName"))
        Dim autoReplenish = Val(ReqParams("chkReplenish"))
        Dim replenishMin = Common.TransformToMoney(ReqParams("txtReplenishMin"))
        Dim replenishAmount = Common.TransformToMoney(ReqParams("txtReplenishAmount"))

        Dim recreateInterval As Integer = Val(ReqParams("cboRecreate"))
        Dim cboLocked = Val(ReqParams("cboLocked"))
        Dim cboUseIntermediate = Val(ReqParams("cboUseIntermediate"))
        Dim cboforwardToGroupID = Val(ReqParams("cboforwardToGroupID"))
        Dim cboClearGas = Val(ReqParams("cboClearGas"))
        Dim txtTag As String = Common.ConvertString(ReqParams("txtTag"))
        Dim cardExternalID As String = ""
        Dim wyreUserID As String = ReqParams("wyreUserID")
        Dim groupID As Object = DBNull.Value
        Dim clearSecretKey As Boolean = False

        Dim bbWalletAddress As String = ""
        Dim bbWalletSecretKey As String = ""

        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = ID = -1
        Dim balanceAdjustment As Boolean = False
        Dim bbWallet As Boolean = False

        Dim BankName As String = ""
        If cboBank <> "" AndAlso cboBank.Contains("~") Then
            Dim parts As String() = Split(cboBank, "~")
            If mode = "debit" Then
                cardExternalID = parts(0)
                cboBank = parts(1)
                BankName = parts(2)
            Else 'exchange app
                cboBank = parts(0)
                BankName = parts(1)
                If newRow AndAlso txtAppName = "" Then
                    txtAppName = BankName
                End If
            End If
        ElseIf mode = "wallet" Then
            BankName = cboCoin
        End If

        If Not Delete Then
            If String.IsNullOrEmpty(txtAppName) Then errors.Add(New DataItem With {.ID = "txtAppName", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "appNameRequired")})

            If mode = "wallet" Then
                If newRow AndAlso cboBank = "" Then errors.Add(New DataItem With {.ID = "cboBank", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "walletRequired")})
                If newRow AndAlso cboBank <> "< NEW >" Then
                    If network <> "" Then
                        Dim n = SessionBasket.AvailableNetworks(cboCoin).FirstOrDefault(Function(x) x.ID = network)
                        If Regex.IsMatch(cboBank, n.Value2) = False Then
                            errors.Add(New DataItem With {.ID = "cboBank", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "walletInvalid")})
                        End If
                    ElseIf Common.isValidCoinAddress(cboCoin, cboBank) = False Then
                        errors.Add(New DataItem With {.ID = "cboBank", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "walletInvalid")})
                    End If
                End If

                If network <> "ETH" AndAlso network <> "BTC" Then
                    errors.Add(New DataItem With {.ID = "cboNetwork", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "walletInvalid")})
                End If

                If newRow AndAlso txtSecretKey <> "" AndAlso SessionBasket.Apps.Select("bankID = '" & cboBank & "' and id <> " & ID & " and bankName = '" & cboCoin & "'").Count > 0 Then
                    errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "walletExists")})
                ElseIf newRow AndAlso SessionBasket.Apps.Select("bankID = '" & cboBank & "' and id <> " & ID & " and bankname = '" & cboCoin & "'").Count > 0 Then
                    errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "walletExists")})
                End If
                'If newRow AndAlso txtSecretKey.Trim = "" Then errors.Add(New DataItem With {.ID = "txtSecretKey", .Value = "Secret Key is required"})
                If cboCoin.Trim = "" Then errors.Add(New DataItem With {.ID = "cboCoin", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "coinRequired")})
                If cboCoin.Trim.ToLower = "btc" AndAlso recreateInterval > 0 Then errors.Add(New DataItem With {.ID = "cboRecreate", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "floatingBTC")})

                If errors.Count = 0 Then
                    If String.IsNullOrEmpty(cboBank) Then
                        cboBank = ""
                    ElseIf cboBank.Contains("...") Then
                        cboBank = ""
                        If String.IsNullOrEmpty(txtSecretKey) = False Then
                            clearSecretKey = True
                        End If
                    ElseIf cboBank = "< NEW >" Then
                        Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.AllCoins.FirstOrDefault(Function(x) x.Value.CoinCode.ToLower = cboCoin.ToLower AndAlso ((String.IsNullOrEmpty(network) AndAlso x.Value.Network = "ETH") OrElse x.Value.Network = network)).Value
                        Dim newWallet As WalletBasket = WalletPoolMgr.GetWalletsAsync(coin).GetAwaiter.GetResult

                        cboBank = newWallet.Address
                        txtSecretKey = newWallet.EncodedKey

                        If SessionBasket.CurrentVisitor.ActiveCustomer.AllCoins.Exists(Function(x) x.Value.isBBNetwork = True) Then
                            bbWallet = True
                        End If
                    ElseIf cboBank.Length > 10 AndAlso newRow = True Then
                        cboBank = cboBank
                        If String.IsNullOrEmpty(txtSecretKey) = False Then
                            clearSecretKey = True
                        End If
                        balanceAdjustment = True
                    End If

                    If bbWallet Then
                        Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.AllCoins.FirstOrDefault(Function(x) x.Value.CoinCode.ToLower = "eth" AndAlso x.Value.Network = "ETH").Value
                        Dim newWallet As WalletBasket = WalletPoolMgr.GetWalletsAsync(coin).GetAwaiter.GetResult
                        bbWalletAddress = newWallet.Address
                        bbWalletSecretKey = newWallet.EncodedKey
                    End If
                End If

                'floating wallet name changing
                'If newRow Then
                '    txtAppName &= " " & Right(cboBank, 5)
                'End If
            ElseIf mode = "app" Then
                If String.IsNullOrEmpty(txtSecretKey) = False Then
                    clearSecretKey = True
                End If
                Select Case ExchangeID
                    Case ExchangeService.Exchange.SendWyre, ExchangeService.Exchange.Coinbase
                        If SessionBasket.Apps.Select("exchangeID =" & ExchangeID & " and id <> " & ID & " and apiKey = '" & txtAPIkey & "' and bankID = '" & cboBank.Replace("profile", "") & "'").Count > 0 Then
                            errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "appApiExists")})
                        End If
                    Case Else
                        If SessionBasket.Apps.Select("exchangeID =" & ExchangeID & " and id <> " & ID & " and apiKey = '" & txtAPIkey & "'").Count > 0 Then
                            errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "appApiExists")})
                        ElseIf cboLocked > 0 AndAlso SessionBasket.Apps.Select("exchangeID =" & ExchangeID & " and id <> " & ID & " and lockedType = " & cboLocked).Count > 0 Then
                            errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "appApiExists2")})
                        End If
                End Select
            ElseIf mode = "debit" Then
                If newRow AndAlso cboBank.Trim = "" Then errors.Add(New DataItem With {.ID = "cboBank", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "cardRequired")})
                If autoReplenish AndAlso (replenishAmount = 0 OrElse replenishMin = 0) Then
                    errors.Add(New DataItem With {.ID = "chkReplenish", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "replenishRequired")})
                ElseIf autoReplenish AndAlso replenishAmount < 10 Then
                    errors.Add(New DataItem With {.ID = "txtReplenishAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "replenishMin")})
                End If
            End If

        End If

        If errors.Count = 0 Then
            Dim extKey As String = ""
            If Delete = False AndAlso clearSecretKey Then
                Dim vault As New DataManager(Nothing) With {
                        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                If ID > 0 Then
                    Dim R As DataRow = SessionBasket.Apps.Select("id = " & ID)(0)
                    extKey = R("SecretKeyID").ToString
                    If String.IsNullOrEmpty(extKey) = False Then
                        vault.RemoveData(New StorageKey(extKey))
                    End If
                End If

                Dim temp As IStorageKey = vault.AddString(txtSecretKey)
                txtSecretKey = temp.EncodedKey
            ElseIf Delete Then
                Dim R As DataRow = SessionBasket.Apps.Select("id = " & ID)(0)
                extKey = R("SecretKeyID").ToString
                groupID = R("groupID").ToString
            End If

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)
            Dim DT As DataTable

            If mode = "wallet" AndAlso recreateInterval > 0 AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.TempWallet = "" Then
                Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.AllCoins.FirstOrDefault(Function(x) x.Value.CoinCode.ToLower = cboCoin.ToLower AndAlso ((String.IsNullOrEmpty(network) AndAlso x.Value.Network = "ETH") OrElse x.Value.Network = network)).Value
                Dim newWallet As WalletBasket = WalletPoolMgr.GetWalletsAsync(coin).GetAwaiter.GetResult

                params.Clear()
                params.Add(New SqlParameter("@id", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@tempWallet", newWallet.Address))  'TODO: validate wallet type
                params.Add(New SqlParameter("@tempWalletPrivateKeyID", newWallet.EncodedKey))

                params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@versionStamp", SessionBasket.CurrentVisitor.ActiveCustomer.TimeStamp))
                DT = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)
                SessionBasket.CurrentVisitor.ActiveCustomer.TempWallet = newWallet.Address
                SessionBasket.CurrentVisitor.ActiveCustomer.TempWalletPrivateKeyID = newWallet.EncodedKey
                SessionBasket.CurrentVisitor.ActiveCustomer.TimeStamp = DT.Rows(0).Item("timeStamp")
                SessionBasket.Visitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.Visitor
            End If

            params.Clear()
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@customerID", If(Delete, 0, SessionBasket.CurrentVisitor.ActiveCustomer.ID)))
            params.Add(New SqlParameter("@groupID", groupID))
            params.Add(New SqlParameter("@name", txtAppName))
            params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
            If ExchangeID > 0 Then params.Add(New SqlParameter("@ExchangeID", Val(ExchangeID)))
            If txtAPIkey <> "" Then params.Add(New SqlParameter("@APIKey", txtAPIkey))
            If String.IsNullOrEmpty(txtSecretKey) = False Then params.Add(New SqlParameter("@SecretKeyID", txtSecretKey))
            If cboBank = "profile" Then
                params.Add(New SqlParameter("@BankID", ""))
            ElseIf cboBank <> "" Then
                params.Add(New SqlParameter("@BankID", cboBank))
            End If
            If BankName.Trim <> "" Then params.Add(New SqlParameter("@BankName", BankName))
            If network <> "" Then params.Add(New SqlParameter("@network", network))
            If wyreUserID <> "" Then params.Add(New SqlParameter("@wyreUserID", wyreUserID))

            If mode = "debit" Then
                If cardExternalID <> "" Then params.Add(New SqlParameter("@cardExternalID", cardExternalID))
                params.Add(New SqlParameter("@autoReplenish", autoReplenish))
                params.Add(New SqlParameter("@autoReplinishMinTrigger", replenishMin))
                params.Add(New SqlParameter("@autoReplinishAmount", replenishAmount))
            ElseIf mode = "wallet" Then
                params.Add(New SqlParameter("@autoReplenish", autoReplenish))
                params.Add(New SqlParameter("@recreateInterval", recreateInterval))

                params.Add(New SqlParameter("@ClearGas", cboClearGas))
                params.Add(New SqlParameter("@UseIntermediate", cboUseIntermediate))
                params.Add(New SqlParameter("@forwardToGroupID", cboforwardToGroupID))

                If bbWalletAddress <> "" Then params.Add(New SqlParameter("@bbwallet", bbWalletAddress))
                If bbWalletSecretKey <> "" Then params.Add(New SqlParameter("@bbSecretKeyID", bbWalletSecretKey))

                If newRow AndAlso clearSecretKey Then
                    params.Add(New SqlParameter("@secretKeyExposedDate", Now))
                    params.Add(New SqlParameter("@secretKeyExposedBy", SessionBasket.CurrentVisitor.User.ID))
                End If

            ElseIf mode = "app" Then
                params.Add(New SqlParameter("@tag", txtTag))
            End If

            If Val(cboProxy) > 0 Then params.Add(New SqlParameter("@ProxyID", Val(cboProxy)))

            If cboLocked > 0 Then
                params.Add(New SqlParameter("@locked", 1))
                params.Add(New SqlParameter("@lockedType", cboLocked))
            ElseIf mode = "app" Then
                params.Add(New SqlParameter("@locked", 0))
                params.Add(New SqlParameter("@lockedType", 0))
            End If

            If balanceAdjustment Then
                Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.Coin(BankName.ToUpper, network)
                Dim Amount = CDec(GlobalStaffingCrypto.Crypto.GetBalanceAsync(cboBank, coin).GetAwaiter.GetResult) / CDec(Math.Pow(10, coin.Decimals))
                If coin.isStableCoin Then
                    Amount = Math.Round(Amount, 2)
                End If
                If Amount > 0 Then
                    Dim amountFiat As Decimal = GlobalStaffing.CoinRates.ConvertAmountAsync(coin.CoinCode, SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode, Amount).GetAwaiter.GetResult
                    params.Add(New SqlParameter("@adjustedBalanceCoin", Amount))
                    params.Add(New SqlParameter("@adjustedBalanceFiat", amountFiat))
                End If
            End If
            Try
                DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
            Catch ex As Exception
                If ex.ToString.Contains("Profile exists from selected app") Then
                    Throw New gsException("This record can't be deleted because a profile is connected to it")
                ElseIf ex.ToString.Contains("Account exists from selected app") Then
                    Throw New gsException("This record can't be deleted because a app is connected to it")
                ElseIf ex.ToString.Contains("Recurring Deposit exists from selected app") Then
                    Throw New gsException("This record can't be deleted because a recurring deposit is connected to it")
                Else
                    Throw
                End If
            End Try

            ID = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.Apps(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            If Not Delete Then 'not delete
                DT = SessionBasket.Apps
                Dim rows = DT.Select("id=" & ID)
                If rows.Count > 0 Then
                    If mode = "app" Then
                        res.Content = New StringContent(BuildAppRow(rows(0), True))
                    ElseIf mode = "debit" Then
                        res.Content = New StringContent(BuildDebitRow(rows(0), True))
                    Else
                        res.Content = New StringContent(BuildWalletRow(rows(0), True))
                    End If

                    SessionBasket.Profiles = Nothing
                    SessionBasket.DepositSchedule = Nothing
                End If
            End If

            If Delete AndAlso String.IsNullOrEmpty(extKey) = False Then
                Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                If ID > 0 Then
                    vault.RemoveData(New StorageKey(extKey))
                End If
            End If

            If newRow Then
                Dim Entity As String = ""
                If mode = "app" Then
                    Entity = "App"
                ElseIf mode = "wallet" Then
                    Entity = "Storage Wallet"
                ElseIf mode = "debit" Then
                    Entity = "Debit Card"
                Else
                    Entity = "unknown"
                End If
                Notifications.SendNewEntityNotification(Entity, txtAppName)
            ElseIf Not Delete Then
                If mode = "wallet" Then
                    For Each A In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Where(Function(x) x.AppID = ID)
                        If String.IsNullOrEmpty(txtSecretKey) = False AndAlso A.PrivateKeyID = "" Then
                            A.PrivateKeyID = txtSecretKey

                            SessionBasket.Visitor.IsDirty = True
                            SessionBasket.Visitor = SessionBasket.Visitor
                        End If
                    Next
                End If
            End If
            Return res
        Else
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If
    End Function



    Public Shared Function BankAccount(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim proxy As String = SessionBasket.GetProxy(SessionBasket.CurrentVisitor.ActiveCustomer.ID, Val(ReqParams("cboProxy")), True)
        Dim id As String = ReqParams("id")
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(GetBankAccountsString(Val(ReqParams("cboExchange")), ReqParams("txtAPIkey"), ReqParams("txtSecretKey"), proxy, ReqParams("id").Replace("app", ""), ""))
        Return res
    End Function

    Public Shared Function WyreBank(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim errors As New List(Of DataItem)

        If ReqParams("cboWireType") = "0" Then 'individual
            If String.IsNullOrEmpty(ReqParams("txtWireFirst")) Then errors.Add(New DataItem With {.ID = "txtWireFirst", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "firstRequired")})
            If String.IsNullOrEmpty(ReqParams("txtWireLast")) Then errors.Add(New DataItem With {.ID = "txtWireLast", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "lastRequired")})
            If String.IsNullOrEmpty(ReqParams("txtWirePhone")) Then errors.Add(New DataItem With {.ID = "txtWirePhone", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "phoneRequired")})
        Else ' corporate
            If String.IsNullOrEmpty(ReqParams("txtWireCompany")) Then errors.Add(New DataItem With {.ID = "txtWireCompany", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "companyRequired")})
            If String.IsNullOrEmpty(ReqParams("txtWireEIN")) Then errors.Add(New DataItem With {.ID = "txtWireEIN", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "einRequired")})
            If String.IsNullOrEmpty(ReqParams("txtWireLandPhone")) Then errors.Add(New DataItem With {.ID = "txtWireLandPhone", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "landlineRequired")})
            If String.IsNullOrEmpty(ReqParams("txtWireEmail")) Then errors.Add(New DataItem With {.ID = "txtWireEmail", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "emailRequired")})
        End If

        If String.IsNullOrEmpty(ReqParams("txtWireAccount")) Then errors.Add(New DataItem With {.ID = "txtWireAccount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "accountRequired")})
        If String.IsNullOrEmpty(ReqParams("txtWireRouting")) Then errors.Add(New DataItem With {.ID = "txtWireRouting", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "routingRequired")})

        If errors.Count = 0 Then
            Dim ExchangeID As ExchangeService.Exchange = Val(ReqParams("cboExchange"))

            'If ExchangeID = ExchangeService.Exchange.SendWyreExternal Then
            '    Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            '    Dim list As New List(Of SqlParameter)

            '    list.Add(New SqlParameter("@appID", ReqParams("id")))
            '    list.Add(New SqlParameter("@BeneficiaryType", ReqParams("cboWireType")))
            '    list.Add(New SqlParameter("@FirstNameOnAccount", ReqParams("txtWireFirst")))
            '    list.Add(New SqlParameter("@LastNameOnAccount", ReqParams("txtWireLast")))
            '    list.Add(New SqlParameter("@BeneficiaryCompanyName", ReqParams("txtWireCompany")))
            '    list.Add(New SqlParameter("@Country", ReqParams("cboWireCountry")))
            '    list.Add(New SqlParameter("@BeneficiaryName", ReqParams("txtWireName")))
            '    list.Add(New SqlParameter("@BeneficiaryAddress", ReqParams("txtWireAddress")))
            '    list.Add(New SqlParameter("@BeneficiaryAddress2", ReqParams("txtWireAddress2")))
            '    list.Add(New SqlParameter("@BeneficiaryCity", ReqParams("txtWireCity")))
            '    list.Add(New SqlParameter("@BeneficiaryEinTin", ReqParams("txtWireEIN")))
            '    list.Add(New SqlParameter("@BeneficiaryPhoneNumber", ReqParams("txtWirePhone")))
            '    list.Add(New SqlParameter("@BeneficiaryLandlineNumber", ReqParams("txtWireLandPhone")))
            '    list.Add(New SqlParameter("@BeneficiaryEmailAddress", ReqParams("txtWireEmail")))
            '    list.Add(New SqlParameter("@Currency", ReqParams("cboWireCurrency")))
            '    list.Add(New SqlParameter("@AccountNumber", ReqParams("txtWireAccount")))
            '    list.Add(New SqlParameter("@RoutingNumber", ReqParams("txtWireRouting")))
            '    list.Add(New SqlParameter("@AccountType", ReqParams("cboWireAccount")))
            '    list.Add(New SqlParameter("@SwiftBic", ReqParams("txtWireSwift")))

            '    Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveWithdrawBank", list.ToArray)
            '    SessionBasket.ResetExchangeBankAccounts(ReqParams("id"))
            'Else 'sendwyre internal
            Dim secretKey As String
            If ReqParams("txtSecretKey") <> "" Then
                secretKey = ReqParams("txtSecretKey")
            Else
                Dim vault As New VaultClient.DataManager(Nothing) With {
                                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                Dim rows As DataRow() = SessionBasket.Apps.Select("id = " & ReqParams("id"))
                secretKey = vault.GetString(0, New VaultClient.StorageKey(rows(0)("secretKeyID")))
            End If

            Dim client As New ExchangeService.TokensExchangeServiceClient
            Dim req As New ExchangeService.CreatePaymentMethodRequest
            Dim p As New ExchangeService.BankPaymentMethodInfo
            req.PaymentMethod = p
            p.BeneficiaryType = ReqParams("cboWireType")
            p.FirstNameOnAccount = ReqParams("txtWireFirst")
            p.LastNameOnAccount = ReqParams("txtWireLast")
            p.BeneficiaryCompanyName = ReqParams("txtWireCompany")
            p.Country = ReqParams("cboWireCountry")
            p.BeneficiaryName = ReqParams("txtWireName")
            p.BeneficiaryAddress = ReqParams("txtWireAddress")
            p.BeneficiaryAddress2 = ReqParams("txtWireAddress2")
            p.BeneficiaryCity = ReqParams("txtWireCity")

            p.BeneficiaryEinTin = ReqParams("txtWireEIN")
            p.BeneficiaryPhoneNumber = ReqParams("txtWirePhone")
            p.BeneficiaryLandlineNumber = ReqParams("txtWireLandPhone")
            p.BeneficiaryEmailAddress = ReqParams("txtWireEmail")
            p.Currency = ReqParams("cboWireCurrency")
            p.AccountNumber = ReqParams("txtWireAccount")
            p.RoutingNumber = ReqParams("txtWireRouting")
            p.AccountType = ReqParams("cboWireAccount")
            p.SwiftBic = ReqParams("txtWireSwift")

            Dim proxy As String = SessionBasket.GetProxy(SessionBasket.CurrentVisitor.ActiveCustomer.ID, Val(ReqParams("cboProxy")), True)

            req.Proxy = New ExchangeService.ProxyAccount With {.RawData = proxy}
            req.ExchangeAccount = New ExchangeService.ExchangeApi With {.ApiKey = ReqParams("txtAPIkey"), .ApiSecret = secretKey}

            client.CreateSendWyrePaymentMethod(req)
            SessionBasket.ResetExchangeBankAccounts(ReqParams("txtAPIkey"))
            ' End If

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            Return res
        Else
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If
    End Function

    Public Shared Function Export(Request As HttpRequestMessage) As HttpResponseMessage
        Dim errorResponse = siteCommon.IsAuthenticatedV2(Request, "walletExport", 0, LabelMgr.GetText(LabelMgr.eType.Label, "Wallet Export"), SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Force, Questions:=siteCommon.eAuthenticateRequest.Force)
        If errorResponse IsNot Nothing Then
            Return errorResponse
        End If

        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim ID As String = ReqParams("wid")
        Dim vault As New VaultClient.DataManager(Nothing) With {
                                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

        Dim R As DataRow = SessionBasket.Apps.Select("id = " & ID)(0)
        'Dim output As String = "<p>Wallet: " & R("bankID").ToString & "</p><p>Private Key: " & vault.GetString(0, New VaultClient.StorageKey(R("secretKeyID"))) & "</p>"

        Dim output As String = "<table class='styled w100 tiny text-left pl0 pr0'>
            <tr><td class='muted nowrap text-left'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Wallet") & ":</td><td>" & R("bankID").ToString & "</td></tr>
            <tr><td class='muted nowrap text-left'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Private Key") & ":</td><td>" & vault.GetString(0, New VaultClient.StorageKey(R("secretKeyID"))) & "</td></tr></table>"

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        Dim DT As DataTable
        params.Add(New SqlParameter("@createdBy", SessionBasket.CurrentVisitor.User.ID))
        params.Add(New SqlParameter("@typeID", 7))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@appID", R("id")))
        params.Add(New SqlParameter("@details", ""))
        params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
        params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))
        DT = DB.ExecuteDT(CN, "spSaveEventLog", params.ToArray)

        params.Clear()
        params.Add(New SqlParameter("@id", ID))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@groupID", 0))
        params.Add(New SqlParameter("@secretKeyExposedDate", Now))
        params.Add(New SqlParameter("@secretKeyExposedBy", SessionBasket.CurrentVisitor.User.ID))
        params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
        DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
        SessionBasket.Apps(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(output)
        Return res
    End Function

    Public Shared Function GetBitPayCode(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        If ReqParams("key") = "test" Then
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            res.Content = New StringContent("test")
            Return res
        Else
            Dim client As New ExchangeService.TokensExchangeServiceClient
            Dim response As ExchangeService.LinkBitPayCardResponse = client.LinkBitpayCard(ReqParams("key"))

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            res.Content = New StringContent(response.RawData)
            Return res
        End If

    End Function

    Public Shared Function GetArchiveWallets(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim DT As DataTable = SessionBasket.Apps
        Dim rows As DataRow() = DT.Select("id = " & ReqParams("id"))

        Dim html As New StringBuilder
        'html.Append(
        '        "    <Table id='walletsTable' Class=""cell-valignMiddle " & If(rows.Count = 0, "d-none", "") & """>" &
        '        "        <thead>" &
        '        "            <th Class=""d-none d-sm-table-cell"">Address</th>" &
        '        "            <th Class=""d-none d-sm-table-cell"">Created</th>" &
        '        "            <th Class=""d-none d-sm-table-cell"">Archived</th>" &
        '        "        </thead>" &
        '        "        <tbody>")
        html.Append("<div class='dt w100 maxH_4 p15 f_scroll'>")
        If rows.Count > 0 Then
            For Each R As DataRow In rows(0).Table.DataSet.Tables("Archives").Select("groupID = " & rows(0)("groupID"), "archiveDate desc")
                Dim blockChainURL
                If rows(0)("bankName").ToString.ToUpper = "BTC" Then
                    blockChainURL = "https://www.blockchain.com/btc/address/" & R("bankID") & "' target='_blank"
                Else
                    blockChainURL = "https://etherscan.io/address/" & R("bankID") & "' target='_blank"
                End If

                html.Append("<div class='w_arch_addr dt w100 p15 shadow-normal mb-3 text-left'>" &
                        "       <span class='w_arch_ad_id fl cl mcb mw100 mmb-2'><label class='db small t-6 mb-0 muted form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Address") & "</label><a href='" & blockChainURL & "' class='text-default td-u' target='_blank'>" & R("bankID") & "</a></span>" &
                        "       <span class='w_arch_ad_date fr cn mfl mcn'><label class='db small t-6 mb-0 muted form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Archived") & "</label>" & CDate(R("archiveDate")).ToShortDateString & "</span>" &
                        "       <span class='w_arch_ad_date fr cn me-3 ms-2 mfl mcn'><label class='db small t-6 mb-0 muted form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Created") & "</label>" & CDate(R("createDate")).ToShortDateString & "</span>" &
                        "   </div>")
            Next
        End If
        html.Append("</div>")
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(html.ToString)
        Return res

    End Function
End Class
