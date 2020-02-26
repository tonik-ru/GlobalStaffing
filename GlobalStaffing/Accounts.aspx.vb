Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports VaultClient
Imports GlobalStaffingCrypto

Public Class Accounts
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

            ' if no accounts
            If SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Count = 0 Then
                noAccountsMsg.Visible = True
                noAccountsSrchMsg.Visible = False
            End If

            'if no apps
            If SessionBasket.Apps.Select("isnull(exchangeID,0)>0").Count = 0 Then
                noAppsMsg.Visible = True
                noAppsSrchMsg.Visible = False
            End If

            ' if no wallets
            If SessionBasket.Apps.Select("isnull(exchangeID,0)=0 and isnull(plaidID,0)=0").Count = 0 Then
                noWalletsMsg.Visible = True
                noWalletsSrchMsg.Visible = False
            End If

            'if no debit cards
            If SessionBasket.Apps.Select("isnull(cardExternalID,'') <> ''").Count = 0 Then
                noDebitMsg.Visible = True
            End If

            'if no banks
            If SessionBasket.Plaids.Tables("Plaid").Rows.Count = 0 Then
                noBanksMsg.Visible = True
            End If


            If Page.IsPostBack = False Then
                If SessionBasket.Apps.Rows.Count > 0 Then
                    hTabActive.Value = "Accounts"
                Else
                    hTabActive.Value = "App"
                End If
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try

    End Sub

    Private Sub Accounts_Init(sender As Object, e As EventArgs) Handles Me.Init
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
                        ElseIf id.StartsWith("app") Then
                            Response.Write(BuildEditApp(id.Replace("app", "")))
                        ElseIf id.StartsWith("debit") Then
                            Response.Write(BuildEditDebit(id.Replace("debit", "")))
                        ElseIf id.StartsWith("wallet") Then
                            Response.Write(BuildEditWalletPopup(id.Replace("wallet", "")))
                        ElseIf id.StartsWith("accountW") Then
                            Response.Write(BuildEditAccountPopup(id))
                        ElseIf id.StartsWith("accountC") Then
                            Response.Write(BuildEditAccountPopup(id))
                        ElseIf id.StartsWith("accountD") Then
                            Response.Write(BuildEditAccountPopup(id))
                        ElseIf id.StartsWith("accountB") Then
                            Response.Write(BuildEditAccountPopup(id))
                        End If
                        Response.End()
                    Case "save"
                        Response.Clear()
                        Dim id As String = Request.Params("id")
                        If id.StartsWith("link") Then
                            SaveLinkName(False, id.Replace("link", ""))
                        ElseIf id.StartsWith("debit") Then
                            SaveApp(False, id)
                        ElseIf id.StartsWith("app") Then
                            SaveApp(False, id)
                        ElseIf id.StartsWith("wallet") Then
                            SaveApp(False, id)
                        ElseIf id.StartsWith("accountW") Then
                            SaveAccount(False, id)
                        ElseIf id.StartsWith("accountC") Then
                            SaveAccount(False, id)
                        ElseIf id.StartsWith("accountD") Then
                            SaveAccount(False, id)
                        ElseIf id.StartsWith("accountB") Then
                            SaveAccount(False, id)
                        End If
                        Response.End()
                    Case "sort"
                        Response.Clear()
                        SortAccounts
                        Response.End()
                    Case "remove"
                        Response.Clear()
                        Dim id As String = Request.Params("id")
                        If id.StartsWith("link") Then
                            SaveLinkName(True, id.Replace("link", ""))
                        ElseIf id.StartsWith("wallet") OrElse id.StartsWith("app") Then
                            SaveApp(True, id)
                        ElseIf id.StartsWith("accountW") Then
                            SaveAccount(True, id)
                        ElseIf id.StartsWith("accountC") OrElse id.StartsWith("accountD") OrElse id.StartsWith("accountW") OrElse id.StartsWith("accountB") Then
                            SaveAccount(True, id)
                        End If
                        Response.End()
                    Case "bankAccount"
                        Response.Clear()
                        Response.Write(GetBankAccountsString(Val(Request.Params("cboExchange")), Request.Params("txtAPIkey"), Request.Params("txtSecretKey"), Request.Params("txtProxy"), Request.Params("id").Replace("app", ""), ""))
                        Response.End()
                    Case "wyreBank"
                        Response.Clear()
                        CreateNewWireBank()
                        Response.End()
                    Case "checkProxy"
                        Dim ret As Boolean = SessionBasket.ProxyCheck(Request.Params("value"))
                        Response.Clear()
                        Response.Write(ret.ToString)
                        Response.End()
                    Case "getWallet"
                        Dim key As String = Request.Params("key")
                        Response.Clear()
                        Dim address As String = ""
                        Try
                            address = GlobalStaffingCrypto.Eth.GetWalletAddress(key)
                        Catch
                        End Try
                        If address = "" Then
                            Response.StatusCode = 300
                        End If
                        Response.Write(address)
                        Response.End()
                    Case "export"

                        If SessionBasket.IsAuthenticated(Request, Response) Then
                            Dim ID As String = Request.Params("id")
                            Dim vault As New VaultClient.DataManager(Nothing) With {
                                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                            Dim R As DataRow = SessionBasket.Apps.Select("id = " & ID)(0)
                            Dim output As String = "<p>Wallet: " & R("bankID").ToString & "</p><p>Private Key: " & vault.GetString(0, New VaultClient.StorageKey(R("secretKeyID"))) & "</p>"
                            Response.Write(output)
                            Response.End()
                        End If
                    Case "getBitPayCode"
                        Response.Clear()
                        Dim client As New ExchangeService.TokensExchangeServiceClient
                        Dim res As ExchangeService.LinkBitPayCardResponse = client.LinkBitpayCard(Request.Params("key"))
                        Response.Write(res.RawData)
                        Response.End()
                End Select

                Context.Items("ajaxProcessed") = 1
                Exit Sub
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Public Function BuildGrid(Type As Integer) As String
        Dim html As New StringBuilder

        Select Case Type
            Case 1 'Accounts
                html.Append(
                        "    <Table id='appsTable' Class=""cell-valignMiddle"">" &
                        "        <thead>" &
                        "           <th Class=""d-none d-sm-table-cell"" style='width:20px;'>Sort</th>" &
                        "            <th Class=""d-none d-sm-table-cell"" style='width:40%;'>Name</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">Type</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">Transfers</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">Balances</th>" &
                        "            <th Class=""d-none d-sm-table-cell text-center"" style='width:80px;'>Pinned</th>" &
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
                html.Append(
                        "    <Table id='walletsTable' Class=""cell-valignMiddle"">" &
                        "        <thead>" &
                        "            <th Class=""d-none d-sm-table-cell"">Name</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">Coin</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">Address</th>" &
                        "            <th Class=""d-none d-sm-table-cell"" style='width:130px;'>Usage</th>" &
                        "            <th Class=""action""></th>" &
                        "        </thead>" &
                        "        <tbody>")

                Dim DT As DataTable = SessionBasket.Apps
                For Each R As DataRow In DT.Select("isnull(exchangeID,0)=0 and isnull(plaidID,0)=0 and isnull(cardExternalID,'') = ''")
                    html.Append(BuildWalletRow(R, True))
                Next

                html.Append(
                        "        </tbody>" &
                        "    </table>")
            Case 2 'Apps
                html.Append(
                        "    <Table id='appsTable2' Class=""cell-valignMiddle tlf"">" &
                        "        <thead>" &
                        "            <th Class=""d-none d-sm-table-cell"">Name</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">Type</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">API Key</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">Usage</th>" &
                        "            <th Class=""action""></th>" &
                        "        </thead>" &
                        "        <tbody>")

                Dim DT As DataTable = SessionBasket.Apps
                For Each R As DataRow In DT.Select("isnull(exchangeID,0)>0")
                    html.Append(BuildAppRow(R, True))
                Next

                html.Append(
                        "        </tbody>" &
                        "    </table>")
            Case 3 'Plaid banks
                html.Append(
                        "    <Table id='linksTable' Class=""cell-valignMiddle tlf"">" &
                        "        <thead>" &
                        "            <th>Name</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">API Key</th>" &
                        "            <th Class=""d-none d-sm-table-cell text-center"" style='width:100px;'>Banks</th>" &
                        "            <th Class=""action""></th>" &
                        "        </thead>" &
                        "        <tbody>")

                Dim DS As DataSet = SessionBasket.Plaids
                For Each R As DataRow In DS.Tables("Plaid").Rows
                    html.Append(BuildPlaidGridRow(R, True))
                Next

                html.Append(
                        "        </tbody>" &
                        "    </table>")
            Case 5 'Bitpay Debit Card
                html.Append(
                        "    <Table id='appsTable2' Class=""cell-valignMiddle tlf"">" &
                        "        <thead>" &
                        "            <th Class=""d-none d-sm-table-cell"">Name</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">Type</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">Number</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">Usage</th>" &
                        "            <th Class=""action""></th>" &
                        "        </thead>" &
                        "        <tbody>")

                Dim DT As DataTable = SessionBasket.Apps
                For Each R As DataRow In DT.Select("cardExternalID is not null")
                    html.Append(BuildDebitRow(R, True))
                Next

                html.Append(
                        "        </tbody>" &
                        "    </table>")
        End Select

        Return html.ToString
    End Function

    Private Function BuildAccountGridRow(A As Account, IncludeRow As Boolean) As String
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
        Select Case A.Type
            Case eAccountType.Exchange, eAccountType.Bank
                balances = If(A.CheckBalance, "activated", "disabled")
            Case eAccountType.IncomeWallet, eAccountType.InterestWalet, eAccountType.StorageWallet, eAccountType.DebitCard
                balances = "activated"
        End Select
        Return _
            If(IncludeRow, "<tr data-rowid=""" & A.ID & """ Class=""gridRow"" data-id='" & A.ID & "'  onclick=""gridToggleRow(this)"">", "") &
            "                <td class='nowrap text-center'><div class='app_sort_hndl'><svg class='icon-braille'><use xlink:href='/content/icons/icons.svg#icon-braille'></use></svg></div></td>" &
            "                <td class='nowrap'>" & A.DisplayName & "</td>" &
            "                <td class='nowrap'>" & A.TypeName & "</td>" &
            "                <td class='nowrap'>" & If(A.IsTransferAllowed, "allowed", "restricted") & "</td>" &
            "                <td class='nowrap'>" & balances & "</td>" &
            "                <td class='nowrap text-center'>" & If(A.Favorite OrElse A.Type = eAccountType.IncomeWallet OrElse A.Type = eAccountType.InterestWalet, "<b>X</b>", "") & "</td>" &
            "                <td Class=""action"">" &
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn animated-fast'>
                                        <span class='gs_cm_title'>ID: " & A.ID & "</span>
                                        <a id='lnkAccountEdit" & A.ID & "' class='gs_cm_item' href = ""javascript:void(0)"" onclick=""walletEdit(this, '" & aID & "')"">Edit</a>" &
            If(A.Type <> eAccountType.IncomeWallet AndAlso A.Type <> eAccountType.InterestWalet, "                            <a class='gs_cm_item text-danger' href=""javascript:void(0)"" onclick=""walletRemovePre(this, '" & aID & "')"">Remove</a>", "") &
            "                        </div>
                                 </div>" &
            "                </td>" &
            If(IncludeRow, "</tr>", "")
    End Function

    Private Function BuildPlaidGridRow(R As DataRow, IncludeRow As Boolean) As String
        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td class='nowrap'>" & R("name").ToString & "</td>" &
            "                <td class='nowrap'>" & R("institutionName") & "</td>" &
            "                <td class='nowrap text-center'>" & R.GetChildRows("Account").Count & "</td>" &
            "                <td Class=""action"">" &
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn animated-fast'>
                                        <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                        <a class='gs_cm_item' id='lnkLinkEdit" & R("id") & "' href = ""javascript:void(0)"" onclick=""gridEditRow(this, 'link" & R("id") & "', 0, 600)"">Edit</a>
                                        <a class='gs_cm_item text-danger' href = ""javascript:void(0)"" onclick=""gridRowRemove(this, 'link" & R("id") & "')"">Remove</a>
                                    </div>
                                 </div>" &
            "                </td>" &
            If(IncludeRow, "</tr>", "")
    End Function

    Private Function BuildAppRow(R As DataRow, IncludeRow As Boolean) As String
        Dim ExchangeID As ExchangeService.Exchange = Val(R("exchangeID").ToString)

        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td class='wrap'>" & R("name").ToString & "</td>" &
            "                <td class='nowrap'>" & ExchangeID.ToString & "</td>" &
            "                <td class='wrap'>" & R("apiKey").ToString & "</td>" &
            "                <td class='nowrap'>Profiles: " & R("profileCount").ToString & "<br>Accounts: " & R("accountCount").ToString & "<br>Deposits: " & R("depositCount").ToString & "</td>" &
            "                <td Class=""action"">" &
            If(Common.ConvertBoolean(R("locked")) = False,
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn animated-fast'>
                                        <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                        <a class='gs_cm_item' id='lnkAppEdit" & R("id") & "' href = ""javascript:void(0)"" onclick=""gridEditRow(this, 'app" & R("id") & "', 0, 700)"" data-load='accountsEditProp()'>Edit</a>
                                        <a class='gs_cm_item' id='lnkAppClone" & R("id") & "' href = ""javascript:void(0)"" onclick=""gridEditRow(this, 'app-1', " & R("id") & ", 700, '', 'Add App')"" data-load='accountsEditProp()'>Clone</a>
                                        <a class='gs_cm_item text-danger' href = ""javascript:void(0)"" onclick=""gridRowRemove(this, 'app" & R("id") & "')"">Remove</a>
                                    </div>
                                 </div>", "") &
            "                </td>" &
            If(IncludeRow, "</tr>", "")
    End Function

    Private Function BuildDebitRow(R As DataRow, IncludeRow As Boolean) As String
        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td class='wrap'>" & R("name").ToString & "</td>" &
            "                <td class='nowrap'>Debit Card " & R("bankName").ToString & "</td>" &
            "                <td class='wrap'>" & R("bankID").ToString & "</td>" &
            "                <td class='nowrap'>Profiles: " & R("profileCount").ToString & "<br>Accounts: " & R("accountCount").ToString & "<br>Deposits: " & R("depositCount").ToString & "</td>" &
            "                <td Class=""action"">" &
            If(Common.ConvertBoolean(R("locked")) = False,
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn animated-fast'>
                                        <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                        <a class='gs_cm_item' id='lnkAppEdit" & R("id") & "' href = ""javascript:void(0)"" onclick=""gridEditRow(this, 'debit" & R("id") & "', 0, 600)"" data-load='accountsEditProp()'>Edit</a>
                                        <a class='gs_cm_item text-danger' href = ""javascript:void(0)"" onclick=""gridRowRemove(this, 'app" & R("id") & "')"">Remove</a>
                                    </div>
                                 </div>", "") &
            "                </td>" &
            If(IncludeRow, "</tr>", "")
    End Function
    Private Function BuildWalletRow(R As DataRow, IncludeRow As Boolean) As String
        Dim ExchangeID As ExchangeService.Exchange = Val(R("exchangeID").ToString)
        Dim url As String = If(R("bankName").ToString.ToLower = "btc", "https://www.blockchain.com/btc/address/", "https://etherscan.io/address/") & R("bankID")
        Dim allowExport As Boolean = Common.ConvertBoolean(R("locked")) = False AndAlso SessionBasket.CurrentVisitor.User.SuperUser OrElse SessionBasket.CurrentVisitor.ActiveCustomer.MasterUserID = SessionBasket.CurrentVisitor.User.ID

        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td class='wrap'>" & R("name").ToString & "</td>" &
            "                <td class='nowrap'>" & If(R("bankName").ToString <> "", R("bankName"), "USDC") & "</td>" &
            "                <td class='nowrap'><a href='" & url & "' target='_blank'>" & R("bankID") & "</a></td>" &
            "                <td class='nowrap'>Profiles: " & R("profileCount").ToString & "<br>Accounts: " & R("accountCount").ToString & "<br>Deposits: " & R("depositCount").ToString & "</td>" &
            "                <td Class=""action"">" &
            If(Common.ConvertBoolean(R("locked")) = False,
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn animated-fast'>
                                        <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                        <a class='gs_cm_item' id='lnkAppEdit" & R("id") & "' href = ""javascript:void(0)"" onclick=""gridEditRow(this, 'wallet" & R("id") & "', 0, 700)"" data-load='accountsEditProp()'>Edit</a>
                                        " & If(allowExport, "<a class='gs_cm_item' id='lnkExport" & R("id") & "' href = ""javascript:void(0)"" data-2fa='" & SessionBasket.CurrentVisitor.User.SecurityType & "' data-2farun='exportWallet('" & R("id") & "', ~token~)' onclick='show2fa(this)'>Export</a>", "") & "
                                        <a class='gs_cm_item text-danger' href = ""javascript:void(0)"" onclick=""gridRowRemove(this, 'wallet" & R("id") & "')"">Remove</a>
                                    </div>
                                 </div>", "") &
            "                </td>" &
            If(IncludeRow, "</tr>", "")
    End Function


    Private Function BuildEditWalletPopup(ID As String)
        Dim secretKey As String = ""
        Dim newRow As Boolean = False

        Dim DT As DataTable = SessionBasket.Apps
        Dim R As DataRow = Nothing
        If ID <> "-1" AndAlso ID <> "" Then
            R = DT.Select("id=" & ID)(0)
            secretKey = R("secretKeyID").ToString
        ElseIf Val(Request.Params("clonefromid")) > 0 Then
            R = DT.Select("id=" & Request.Params("clonefromid"))(0)
        End If
        If R Is Nothing Then
            R = DT.NewRow
            R("id") = -1
            R("bankName") = "USDC"
            newRow = True
        End If

        Dim wallet As String = ""
        Dim walletButton As String = ""
        If Len(R("bankID").ToString) > 10 Then
            wallet = Left(R("bankID"), 5) & " ... " & Right(R("bankID"), 5)
            walletButton = "<button id='butPrivateToken' data-tooltip='Copy' type='button' onclick='copyTextToClipboard(this,""" & R("bankID") & """)' class='btn btn-default'><svg class='icon-files'><use xlink:href='/content/icons/icons.svg#icon-files'></use></svg></button>"
        ElseIf R("bankID").ToString = "" Then
            walletButton = "<button id='butPrivateToken' data-tooltip='Create New Wallet' type='button' onclick='markNewWallet(this)' class='btn btn-default ml-1'><svg class='icon-add-plus'><use xlink:href='/content/icons/icons.svg#icon-add-plus'></use></svg></button>" &
                "<button id='butPrivateToken' data-tooltip='Import Existing Wallet' type='button' onclick='markExistingWallet(this)' class='btn btn-default ml-1'><svg class='icon-wallet-money'><use xlink:href='/content/icons/icons.svg#icon-wallet-money'></use></svg></button>"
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

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Name:</label><div class='col-sm-9'> <input id='txtAppName' name='txtAppName' class='form-control' placeholder='Wallet Name' value='" & R("Name").ToString & "' /> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Wallet:</label><div class='col-sm-9'> <div class='d-flex'><div class='input_extrabtn'>" & If(wallet.Contains("..."), "<a href='https://etherscan.io/address/" & R("bankID") & "' target='_blank'><svg class='icon-eye'><use xlink:href='/content/icons/icons.svg#icon-eye'></use></svg>View</a>", "") & "<input type='text' id='cboBank' name='cboBank' placeholder='Wallet Address...' class='form-control" & If(wallet.Contains("..."), " mr-1", "") & "' value='" & wallet & "' " & If(wallet.Contains("..."), " readonly='readonly' ", "") & "/></div>" & walletButton & "</div> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Private Key:</label><div class='col-sm-9'><input type='text' id='txtSecretKey' name='txtSecretKey' class='form-control' value='' " & If(ID = -1, "readonly='readonly'", "") & " " & If(R("secretKeyID").ToString <> "", "placeholder='< hidden >'", "") & " /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Coin:</label><div class='col-sm-9'><select id='cboCoin' name='cboCoin' onchange='accountsEditProp()' class='form-control'><option value=''>Select One</option>")
        For Each coin As KeyValuePair(Of String, DataItem) In SessionBasket.CurrentVisitor.ActiveCustomer.Coins
            html.Append("<option value='" & coin.Key & "' " & If(R("bankName").ToString = coin.Key, " selected='selected' ", "") & ">" & coin.Key & "</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row autpRepRow disabled' style='margin-top:8px; margin-bottom:0;'><Label Class='col-3 col-form-label'>Replenish Gas: <a href='javascript:void(0)' class='gridEdit-infoBtn' onclick=""overlayBoxInnerPopup('Gas refers to the fee, or pricing value, required to successfully conduct a transaction. <br><br>This feature will make sure payee wallet has at least $1 USD in ETH for gas, and refill automatically up to $7 USD in ETH once balance drops below $1 USD.', 'Replenish Gas', false)"" data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='/content/icons/icons.svg#icon-help-circled'></use></svg></a></label>")
        html.Append("<div class='col-9 modCheckBoxesWrp'>")
        html.Append("   <div class='modCheckBox'><input type='checkbox' id='chkReplenish' name='chkReplenish' value='1' " & If(Common.ConvertBoolean(R("autoReplinish")), " checked='checked' ", "") & "/><label for='chkReplenish'></label></div>")
        html.Append("</div></div>")
        If newRow Then
            html.Append("<div class='form-group row'><Label Class='col-3 col-form-label'>Create a New Account:</label>")
            html.Append("<div class='col-9'>")
            html.Append("   <div class='modCheckBox mt-1 fl cn'><input type='checkbox' id='chkNewAcc' name='chkNewAcc' value='0' data-runafter='bridgeNewAccount()'/><label for='chkNewAcc'></label></div>")
            html.Append("</div></div>")
        End If
        html.Append("</div>") 'end col-lg-6 col-sm-12
        'html.Append("<div class='col-lg-6 col-sm-12'>")
        'html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>"
    End Function

    Private Function BuildEditAccountPopup(ID As String)
        Dim W As Account
        Dim mode As String = ""
        Dim readOnlyMode As String = ""
        Dim whereClause As String = ""
        Dim appName As String = ""

        If ID.StartsWith("accountW") Then
            mode = "accountW"
            ID = ID.Replace("accountW", "")
            whereClause = "exchangeID is null and plaidID is null"
            appName = "Wallet"
        ElseIf ID.StartsWith("accountC") Then
            mode = "accountC"
            ID = ID.Replace("accountC", "")
            whereClause = "exchangeID is not null and exchangeID <> 5"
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
            W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = ID)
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
        End Select

        Dim errors As String = ""
        Dim html As New StringBuilder

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        'html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Type:</label><div class='col-sm-9'> <input id='txtType' name='txtType' class='form-control' placeholder='Account Type' value='" & W.TypeName & "' disabled readonly /> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & appName & ":</label><div class='col-sm-9'><select id='cboApp' name='cboApp' class='form-control' onchange='cboAppChange()' " & readOnlyMode & "><option value=''>None</option>")
        For Each aR In SessionBasket.Apps.Select(whereClause)
            If mode = "accountW" AndAlso Len(aR("name")) > 7 Then
                html.Append("<option value='" & aR("id") & "' " & If(aR("id").ToString = W.AppID, " selected='selected' ", "") & " data-name='" & Left(aR("name"), Len(aR("name")) - 6) & "' data-transfer='" & If(aR("secretKeyID").ToString <> "", "allow", "restrict") & "'>" & aR("name") & "</Option>")
            Else
                html.Append("<option value='" & aR("id") & "' " & If(aR("id").ToString = W.AppID, " selected='selected' ", "") & " data-name='" & aR("name") & "' data-transfer='" & If(aR("secretKeyID").ToString <> "", "allow", "restrict") & "'>" & aR("name") & "</Option>")
            End If
        Next
        html.Append("</select></div></div>")
        'If W.Type = eAccountType.Exchange Then
        '    html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Bank:</label><div class='col-sm-9'><select id='cboBank' name='cboBank' class='form-control' " & readOnlyMode & "><option value=''>None</option>")
        '    For Each aR In SessionBasket.Plaids.Tables("Plaid").Rows
        '        html.Append("<option value='" & aR("id") & "' " & If(aR("id").ToString = W.PlaidID, " selected='selected' ", "") & ">" & aR("name") & "</Option>")
        '    Next
        '    html.Append("</select></div></div>")
        'End If
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Name:</label><div class='col-sm-9'> <input id='txtWalletName' name='txtWalletName' class='form-control' placeholder='Account Name' value='" & W.Name & "' /> </div></div>")
        If W.Type = eAccountType.StorageWallet AndAlso (W.ID <= 0 OrElse W.PrivateKeyID <> "") Then
            html.Append("<input type='hidden' id='chkBalance' name='chkBalance' value='1'/>")
            html.Append("<div class='form-group row rowEarnIntr'><Label Class='col-sm-3 col-form-label'>Earn Interest:</label>")
            html.Append("<div class='col-sm-9'>")
            'html.Append("   <div class='modCheckBox mt-1 fl cn'><input type='checkbox' id='chkInvest' onChange='walletAutoEarn()' name='chkInvest' value='1'" & If(W.AutoInvest, " checked='checked' ", "") & "/><label for='chkInvest'></label></div>")
            html.Append("   <select id='cboInterest' name='cboInterest' class='form-control' onchange='walletAutoEarn()'>")
            html.Append("       <option value ='' disabled " & If(W.ID = -1, " selected ", "") & ">Earn interest?</option>")
            html.Append("       <option value ='0'" & If(W.ID > 0 AndAlso Not W.AutoInvest, " selected ", "") & ">No</option>")
            html.Append("       <option value ='1'" & If(W.ID > 0 AndAlso W.AutoInvest, " selected ", "") & ">Yes</option></select>")
            html.Append("   <span class='w_editAutoInvest infoEditRowTxt fl cn'>* In Accordance With <a href='javascript:void(0)' onclick='walletAutoEarn(true)'>Terms Of Contract</a></span>")
            html.Append("</div></div>")
        ElseIf W.Type = eAccountType.DebitCard Then
            html.Append("<input type='hidden' id='chkBalance' name='chkBalance' value='1'/>")
        End If
        If W.Type <> eAccountType.IncomeWallet AndAlso W.Type <> eAccountType.InterestWalet Then
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Pin on Dashbard:</label>")
            html.Append("<div class='col-sm-9'>")
            html.Append("   <div class='modCheckBox mt-1 fl cn'><input type='checkbox' id='chkPinned' name='chkPinned' value='1'" & If(W.Favorite, " checked='checked' ", "") & "/><label for='chkPinned'></label></div>")
            html.Append("</div></div>")
        End If
        If W.Type = eAccountType.Exchange OrElse W.Type = eAccountType.Bank Then
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Track Balances:</label>")
            html.Append("<div class='col-sm-9'>")
            html.Append("   <div class='modCheckBox mt-1 fl cn'><input type='checkbox' id='chkBalance' name='chkBalance' value='1'" & If(W.CheckBalance, " checked='checked' ", "") & "/><label for='chkBalance'></label></div>")
            html.Append("</div></div>")
        End If



        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>"
    End Function

    Private Function BuildEditDebit(ID As String) As String
        Dim newRow As Boolean = False
        Dim errors As String = ""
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

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If

        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        If newRow Then
            html.Append("<input type='hidden' id='txtAPIkey' name='txtAPIkey' value='" & Request.Params("cloneFromId") & "'/>")
            Dim client As New ExchangeService.TokensExchangeServiceClient
            Dim res As ExchangeService.ListBitPayCardsResponse = client.ListBitpayCards(Request.Params("cloneFromId"))

            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Card:</label><div class='col-sm-9'><select id='cboBank' name='cboBank' class='form-control'><option value=''>Select One</option>")
            For Each card As ExchangeService.DebitCardInfo In res.Cards
                html.Append("<option value='" & card.Id & "~" & card.LastFourDigits & "~" & "USD' >Visa ****-****-****- " & card.LastFourDigits & "</Option>")
            Next
            html.Append("</select></div></div>")
        Else
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Card:</label><div class='col-sm-9'> <input id='txtCard' name='txtCard' class='form-control' readonly='readonly' disabled value='" & R("bankID") & "' /> </div></div>")
        End If

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Name:</label><div class='col-sm-9'> <input id='txtAppName' name='txtAppName' class='form-control' placeholder='Card Name' value='" & R("name") & "' /> </div></div>")
        If newRow Then
            html.Append("<div class='form-group row'><Label Class='col-3 col-form-label'>Create a New Account:</label>")
            html.Append("<div class='col-9'>")
            html.Append("   <div class='modCheckBox mt-1 fl cn'><input type='checkbox' id='chkNewAcc' name='chkNewAcc' value='0' data-runafter='bridgeNewAccount()'/><label for='chkNewAcc'></label></div>")
            html.Append("</div></div>")
        End If
        html.Append("</div>") 'end col-lg-6 col-sm-12
        'html.Append("<div class='col-lg-6 col-sm-12'>")
        'html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>"
    End Function

    Private Function BuildEditApp(ID As String) As String
        Dim secretKey As String = ""
        Dim secretKeyText As String = ""

        Dim DT As DataTable = SessionBasket.Apps
        Dim R As DataRow = Nothing
        If ID <> "-1" AndAlso ID <> "" Then
            R = DT.Select("id=" & ID)(0)
            secretKey = R("secretKeyID").ToString
        ElseIf Val(Request.Params("clonefromid")) > 0 Then
            R = DT.Select("id=" & Request.Params("clonefromid"))(0)
            If R("secretKeyID").ToString <> "" Then
                Dim vault As New VaultClient.DataManager(Nothing) With {
                                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                Dim rows As DataRow() = SessionBasket.Profiles.Select("id = " & Request.Params("clonefromid"))

                secretKey = R("secretKeyID").ToString
                secretKeyText = vault.GetString(0, New VaultClient.StorageKey(R("secretKeyID")))
            End If
        End If
        If R Is Nothing Then
            R = DT.NewRow
            R("id") = -1
        End If
        Dim html As New StringBuilder

        Dim errors As String = ""
        Dim banks As String = ""

        Try
            banks = GetBankAccountsString(Common.ConvertInteger(R("ExchangeID")), R("apiKey").ToString, secretKey, R("Proxy").ToString, R("id").ToString, If(Val(Request.Params("clonefromid")) > 0, "", R("BankID").ToString))
        Catch ex As Exception
            errors = ex.Message
        End Try

        Dim html2 As New StringBuilder
        html2.Append("<div class='d-none profileAddBankForm'>")
        html2.Append("<div class='profileAddBankFormInr'>")

        'html2.Append("<div class='row gEditPopMainRow'>")
        'html2.Append("<div class='col-lg-6 col-sm-12'>")

        html2.Append("<div id='popupError' class='popupError' style='display:none'></div>")

        html2.Append("<div class='row'>")

        html2.Append("<div class='col col-lg-6'>")
        html2.Append("<h4>Beneficiary</h4>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Name:</label><div class='col-sm-8'><input type='text' id='txtWireName' name='txtWireName' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Company:</label><div class='col-sm-8'><input type='text' id='txtWireCompany' name='txtWireCompany' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Country:</label><div class='col-sm-8'><select id='cboWireCountry' name='cboWireCountry' class='form-control'>")
        html2.Append("<option value='US'>US</Option>")
        html2.Append("<option value='UA'>UA</Option>")
        html2.Append("<option value='EE'>EE</Option>")
        html2.Append("</select></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Address:</label><div class='col-sm-8'><input type='text' id='txtWireAddress' name='txtWireAddress' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Address 2:</label><div class='col-sm-8'><input type='text' id='txtWireAddress2' name='txtWireAddress2' class='form-control' value='' /></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>City:</label><div class='col-sm-8'><input type='text' id='txtWireCity' name='txtWireCity' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>EIN / TIN:</label><div class='col-sm-8'><input type='text' id='txtWireEIN' name='txtWireEIN' class='form-control' value='' data-tooltip='Look it up at eintaxid.com'/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Phone:</label><div class='col-sm-8'><input type='text' id='txtWirePhone' name='txtWirePhone' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Landline Phone:</label><div class='col-sm-8'><input type='text' id='txtWireLandPhone' name='txtWireLandPhone' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Email:</label><div class='col-sm-8'><input type='text' id='txtWireEmail' name='txtWireEmail' class='form-control' value=''/></div></div>")
        html2.Append("</div>") 'end lg-6

        'html.Append("</div>") 'end col-lg-6 col-sm-12
        'html.Append("<div class='col-lg-6 col-sm-12'>")

        html2.Append("<div class='col col-lg-6'>")
        html2.Append("<h4>Account</h4>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Type:</label><div class='col-sm-8'><select id='cboWireType' name='cboWireType' class='form-control'>")
        html2.Append("<option value='0'>Individual</Option>")
        html2.Append("<option value='1'>Corporate</Option>")
        html2.Append("</select></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Currency:</label><div class='col-sm-8'><select id='cboWireCurrency' name='cboWireCurrency' class='form-control'>")
        html2.Append("<option value=''>Choose one</Option>")
        html2.Append("<option value='EUR'>EUR</Option>")
        html2.Append("<option value='USD'>USD</Option>")
        html2.Append("</select></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>First Name:</label><div class='col-sm-8'><input type='text' id='txtWireFirst' name='txtWireFirst' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Last Name:</label><div class='col-sm-8'><input type='text' id='txtWireLast' name='txtWireLast' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Account #:</label><div class='col-sm-8'><input type='text' id='txtWireAccount' name='txtWireAccount' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Routing #:</label><div class='col-sm-8'><input type='text' id='txtWireRouting' name='txtWireRouting' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Swift #:</label><div class='col-sm-8'><input type='text' id='txtWireSwift' name='txtWireSwift' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Account Type:</label><div class='col-sm-8'><select id='cboWireAccount' name='cboWireAccount' class='form-control'>")
        html2.Append("<option value='0'>Checking</Option>")
        html2.Append("<option value='1'>Saving</Option>")
        html2.Append("</select></div></div>")
        html2.Append("</div>") 'end lg-6

        html2.Append("</div>") 'end row

        'html2.Append("</div>") 'end col-lg-6 col-sm-12
        'html2.Append("</div>") 'end gEditPopMainRow

        html2.Append("</div>") 'end profileAddBankFormInr
        html2.Append("</div>") 'end profileAddBankForm

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Connector:</label><div class='col-sm-9'><select id='cboExchange' name='cboExchange' onChange='getProfileBankAccounts(""" & Request.Params("id") & """); cboExchangeChange()' class='form-control'><option value=''>None</option>")
        html.Append("<option value='1' " & If(R("exchangeID").ToString = "1", " selected='selected' ", "") & ">Binance</Option>")
        html.Append("<option value='2' " & If(R("exchangeID").ToString = "2", " selected='selected' ", "") & ">Coinbase</Option>")
        html.Append("<option value='3' " & If(R("exchangeID").ToString = "3", " selected='selected' ", "") & ">SendWyre</Option>")
        html.Append("<option value='5' " & If(R("exchangeID").ToString = "5", " selected='selected' ", "") & ">SendWyre External</Option>")
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Name</label><div class='col-sm-9'> <input id='txtAppName' name='txtAppName' class='form-control' placeholder='' value='" & R("name").ToString & "' /> </div></div>")
        Dim onChange As String = If(R("exchangeID").ToString = "5", " onChange='getProfileBankAccounts(""" & Request.Params("id") & """)' ", "")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Proxy:</label><div class='col-sm-9'><div class='input_extrabtn'><a href='javascript:void(0)' onclick='profTestProxy(this,""txtProxy"")' " & onChange & " data-icon=""<svg class='icon-exchange' style='height:14px;'><use xlink:href='/content/icons/icons.svg#icon-exchange'></use></svg>""><span><svg class='icon-exchange' style='height:14px;'><use xlink:href='/content/icons/icons.svg#icon-exchange'></use></svg>Test</span></a><input type='text' id='txtProxy' name='txtProxy' class='form-control' value='" & R("Proxy").ToString & "' onkeyup='disableCboBank()' onChange='getProfileBankAccounts(""" & Request.Params("id") & """)' /></div> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>API Key:</label><div class='col-sm-9'><input type='text' id='txtAPIkey' name='txtAPIkey' class='form-control' value='" & R("apiKey").ToString & "' " & onChange & " onChange='getProfileBankAccounts(""" & Request.Params("id") & """)' onpaste='getProfileBankAccounts(""" & Request.Params("id") & """' onkeyup='disableCboBank()'  /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Secret Key:</label><div class='col-sm-9'><input type='text' id='txtSecretKey' name='txtSecretKey' class='form-control' onChange='getProfileBankAccounts(""" & Request.Params("id") & """)' onpaste='getProfileBankAccounts(""" & Request.Params("id") & """)' onkeyup='disableCboBank()' value='" & If(secretKeyText <> "", secretKeyText, "") & "' " & onChange & " " & If(secretKey <> "" AndAlso secretKeyText = "", "placeholder='< hidden >'", "") & " /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Bank Account:</label><div class='col-sm-9'> <div class='d-flex'>")
        html.Append("<div class='input_extrabtn short'>")
        html.Append("   <a href='javascript:void(0)' class='bankAccountDetails mr-2'><svg class='icon-eye'><use xlink:href='/content/icons/icons.svg#icon-eye'></use></svg></a>")
        html.Append("   <select id='cboBank'" & IIf(banks.Contains(">none<") OrElse banks.Contains("couldn't"), " disabled='disabled' ", "") & " name='cboBank' class='form-control mr-1' onChange='showDescriptor()'>")
        html.Append(banks)
        html.Append("   </select>")
        html.Append("</div>")
        html.Append("<button id='btnAddBank' type='button' onclick='profileAddBank(this, " & R("id").ToString & ")' class='btn btn-secondary d-none ml-1'>Add New</button></div> </div></div>")

        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        If Val(Request.Params("clonefromid")) > 0 Then
            html.Append("<script>getProfileBankAccounts(""" & Request.Params("id") & """);</script>")
        End If


        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & html2.ToString & "<div class='profileBankAccWrp'></div></form>"
    End Function

    Private Sub CreateNewWireBank()
        Dim errors As New List(Of DataItem)

        If Request.Params("cboWireType") = "0" Then 'individual
            If String.IsNullOrEmpty(Request.Params("txtWireFirst")) Then errors.Add(New DataItem With {.ID = "txtWireFirst", .Value = "First Name is required"})
            If String.IsNullOrEmpty(Request.Params("txtWireLast")) Then errors.Add(New DataItem With {.ID = "txtWireLast", .Value = "Last Name is required"})
            If String.IsNullOrEmpty(Request.Params("txtWirePhone")) Then errors.Add(New DataItem With {.ID = "txtWirePhone", .Value = "Phone is required"})
        Else ' corporate
            If String.IsNullOrEmpty(Request.Params("txtWireCompany")) Then errors.Add(New DataItem With {.ID = "txtWireCompany", .Value = "Company is required"})
            If String.IsNullOrEmpty(Request.Params("txtWireEIN")) Then errors.Add(New DataItem With {.ID = "txtWireEIN", .Value = "EIN is required"})
            If String.IsNullOrEmpty(Request.Params("txtWireLandPhone")) Then errors.Add(New DataItem With {.ID = "txtWireLandPhone", .Value = "Landline is required"})
            If String.IsNullOrEmpty(Request.Params("txtWireEmail")) Then errors.Add(New DataItem With {.ID = "txtWireEmail", .Value = "Email is required"})
        End If

        If String.IsNullOrEmpty(Request.Params("txtWireAccount")) Then errors.Add(New DataItem With {.ID = "txtWireAccount", .Value = "Account # is required"})
        If String.IsNullOrEmpty(Request.Params("txtWireRouting")) Then errors.Add(New DataItem With {.ID = "txtWireRouting", .Value = "Routing # is required"})

        If errors.Count = 0 Then
            If Val(Request.Params("cboWithdrawalExchange")) = ExchangeService.Exchange.SendWyreExternal Then
                Dim list As New List(Of SqlParameter)

                list.Add(New SqlParameter("@profileID", Request.Params("id")))
                list.Add(New SqlParameter("@BeneficiaryType", Request.Params("cboWireType")))
                list.Add(New SqlParameter("@FirstNameOnAccount", Request.Params("txtWireFirst")))
                list.Add(New SqlParameter("@LastNameOnAccount", Request.Params("txtWireLast")))
                list.Add(New SqlParameter("@BeneficiaryCompanyName", Request.Params("txtWireCompany")))
                list.Add(New SqlParameter("@Country", Request.Params("cboWireCountry")))
                list.Add(New SqlParameter("@BeneficiaryName", Request.Params("txtWireName")))
                list.Add(New SqlParameter("@BeneficiaryAddress", Request.Params("txtWireAddress")))
                list.Add(New SqlParameter("@BeneficiaryAddress2", Request.Params("txtWireAddress2")))
                list.Add(New SqlParameter("@BeneficiaryCity", Request.Params("txtWireCity")))
                list.Add(New SqlParameter("@BeneficiaryEinTin", Request.Params("txtWireEIN")))
                list.Add(New SqlParameter("@BeneficiaryPhoneNumber", Request.Params("txtWirePhone")))
                list.Add(New SqlParameter("@BeneficiaryLandlineNumber", Request.Params("txtWireLandPhone")))
                list.Add(New SqlParameter("@BeneficiaryEmailAddress", Request.Params("txtWireEmail")))
                list.Add(New SqlParameter("@Currency", Request.Params("cboWireCurrency")))
                list.Add(New SqlParameter("@AccountNumber", Request.Params("txtWireAccount")))
                list.Add(New SqlParameter("@RoutingNumber", Request.Params("txtWireRouting")))
                list.Add(New SqlParameter("@AccountType", Request.Params("cboWireAccount")))
                list.Add(New SqlParameter("@SwiftBic", Request.Params("txtWireSwift")))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveWithdrawBank", list.ToArray)
                SessionBasket.ResetExchangeBankAccounts(Request.Params("id"))
            Else 'sendwyre internal
                Dim secretKey As String
                If Request.Params("txtSecretKey") <> "" Then
                    secretKey = Request.Params("txtSecretKey")
                Else
                    Dim vault As New VaultClient.DataManager(Nothing) With {
                                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                    Dim rows As DataRow() = SessionBasket.Profiles.Select("id = " & Request.Params("id"))
                    secretKey = vault.GetString(0, New VaultClient.StorageKey(rows(0)("withdrawSecretKeyID")))
                End If

                Dim client As New ExchangeService.TokensExchangeServiceClient
                Dim req As New ExchangeService.CreatePaymentMethodRequest
                Dim p As New ExchangeService.BankPaymentMethodInfo
                req.PaymentMethod = p
                p.BeneficiaryType = Request.Params("cboWireType")
                p.FirstNameOnAccount = Request.Params("txtWireFirst")
                p.LastNameOnAccount = Request.Params("txtWireLast")
                p.BeneficiaryCompanyName = Request.Params("txtWireCompany")
                p.Country = Request.Params("cboWireCountry")
                p.BeneficiaryName = Request.Params("txtWireName")
                p.BeneficiaryAddress = Request.Params("txtWireAddress")
                p.BeneficiaryAddress2 = Request.Params("txtWireAddress2")
                p.BeneficiaryCity = Request.Params("txtWireCity")

                p.BeneficiaryEinTin = Request.Params("txtWireEIN")
                p.BeneficiaryPhoneNumber = Request.Params("txtWirePhone")
                p.BeneficiaryLandlineNumber = Request.Params("txtWireLandPhone")
                p.BeneficiaryEmailAddress = Request.Params("txtWireEmail")
                p.Currency = Request.Params("cboWireCurrency")
                p.AccountNumber = Request.Params("txtWireAccount")
                p.RoutingNumber = Request.Params("txtWireRouting")
                p.AccountType = Request.Params("cboWireAccount")
                p.SwiftBic = Request.Params("txtWireSwift")

                req.Proxy = New ExchangeService.ProxyAccount With {.RawData = Request.Params("txtProxy")}
                req.ExchangeAccount = New ExchangeService.ExchangeApi With {.ApiKey = Request.Params("txtAPIkey"), .ApiSecret = secretKey}

                client.CreateSendWyrePaymentMethod(req)
                SessionBasket.ResetExchangeBankAccounts(Request.Params("txtAPIkey"))
            End If
        Else
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 300
        End If

    End Sub

    Private Function SaveApp(Delete As Boolean, ID As String) As String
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


        Dim ExchangeID As ExchangeService.Exchange = Val(Request.Params("cboExchange"))
        Dim txtAPIkey = Common.ConvertString(Request.Params("txtAPIkey"))
        Dim txtSecretKey = Common.ConvertString(Request.Params("txtSecretKey"))
        Dim cboBank = Common.ConvertString(Request.Params("cboBank"))
        Dim cboCoin = Common.ConvertString(Request.Params("cboCoin"))
        Dim txtProxy = Common.ConvertString(Request.Params("txtProxy"))
        Dim txtAppName = Common.ConvertString(Request.Params("txtAppName"))
        Dim autoReplenish = Val(Request.Form("chkReplenish"))
        Dim cardExternalID As String = ""

        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = ID = -1

        If Not Delete Then
            If String.IsNullOrEmpty(txtAppName) Then errors.Add(New DataItem With {.ID = "txtAppName", .Value = "App Name is required"})

            If mode = "wallet" Then
                If newRow AndAlso cboBank.Trim = "" Then errors.Add(New DataItem With {.ID = "cboBank", .Value = "Wallet Address is required"})
                If newRow AndAlso cboBank.Trim <> "< NEW >" AndAlso Common.isValidCoinAddress(cboCoin, cboBank) = False Then errors.Add(New DataItem With {.ID = "cboBank", .Value = "Wallet Address is not valid"})
                If newRow AndAlso txtSecretKey <> "" AndAlso SessionBasket.Apps.Select("bankID = '" & cboBank.Trim & "' and id <> " & ID).Count > 0 Then
                    errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = "This Wallet already exists"})
                ElseIf newRow AndAlso SessionBasket.Apps.Select("bankID = '" & cboBank.Trim & "' and id <> " & ID & " and bankname = '" & cboCoin & "'").Count > 0 Then
                    errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = "This Wallet already exists"})
                End If
                'If newRow AndAlso txtSecretKey.Trim = "" Then errors.Add(New DataItem With {.ID = "txtSecretKey", .Value = "Secret Key is required"})
                If cboCoin.Trim = "" Then errors.Add(New DataItem With {.ID = "cboCoin", .Value = "Coin is required"})

                If errors.Count = 0 Then
                    If String.IsNullOrEmpty(cboBank) Then
                        cboBank = ""
                    ElseIf cboBank.Contains("...") Then
                        cboBank = ""
                    ElseIf cboBank = "< NEW >" Then
                        Dim newWallet As GlobalStaffingCrypto.NewWallet = GlobalStaffingCrypto.Crypto.CreateWallet

                        cboBank = newWallet.address
                        txtSecretKey = newWallet.privateKey
                    ElseIf cboBank.Length > 10 AndAlso newRow = True Then
                        cboBank = cboBank.Trim
                    End If
                End If

                If newRow Then
                    txtAppName &= " " & Right(cboBank, 5)
                End If
            ElseIf mode = "app" Then
                If SessionBasket.Apps.Select("exchangeID =" & ExchangeID & " and id <> " & ID & " and apiKey = '" & txtAPIkey & "'").Count > 0 Then
                    errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = "Another App with this API key already exists"})
                End If
            ElseIf mode = "debit" Then
                If newRow AndAlso cboBank.Trim = "" Then errors.Add(New DataItem With {.ID = "cboBank", .Value = "Card is required"})
            End If

        End If

        If errors.Count = 0 Then
            Dim extKey As String = ""
            If Delete = False AndAlso String.IsNullOrEmpty(txtSecretKey) = False Then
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
            End If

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
                End If
            ElseIf mode = "wallet" Then
                BankName = cboCoin
            End If


            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@customerID", If(Delete, 0, SessionBasket.CurrentVisitor.ActiveCustomer.ID)))
            params.Add(New SqlParameter("@name", txtAppName))
            params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
            If ExchangeID > 0 Then params.Add(New SqlParameter("@ExchangeID", Val(ExchangeID)))
            If txtAPIkey <> "" Then params.Add(New SqlParameter("@APIKey", txtAPIkey))
            If String.IsNullOrEmpty(txtSecretKey) = False Then params.Add(New SqlParameter("@SecretKeyID", txtSecretKey))
            If cboBank <> "" Then params.Add(New SqlParameter("@BankID", cboBank))
            params.Add(New SqlParameter("@BankName", BankName))
            If cardExternalID <> "" Then params.Add(New SqlParameter("@cardExternalID", cardExternalID))
            params.Add(New SqlParameter("@Proxy", txtProxy))
            If mode = "wallet" Then params.Add(New SqlParameter("@autoReplenish", autoReplenish))


            Dim DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
            ID = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.Apps = Nothing

            If Not Delete Then 'not delete
                DT = SessionBasket.Apps
                Dim rows = DT.Select("id=" & ID)
                If rows.Count > 0 Then
                    If mode = "app" Then
                        Response.Write(BuildAppRow(rows(0), True))
                    ElseIf mode = "debit" Then
                        Response.Write(BuildAppRow(rows(0), True))
                    Else
                        Response.Write(BuildWalletRow(rows(0), True))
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

            Return True
        Else
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 300
            Return False
        End If
    End Function


    Private Function BuildEditLink(ID As String) As String
        Dim DT As DataTable = SessionBasket.Plaids.Tables("Plaid")
        Dim R As DataRow = Nothing
        If ID <> "-1" AndAlso ID <> "" Then
            R = DT.Select("id=" & ID)(0)
        ElseIf Val(Request.Params("clonefromid")) > 0 Then
            R = DT.Select("id=" & Request.Params("clonefromid"))(0)
        End If
        If R Is Nothing Then
            R = DT.NewRow
        End If
        Dim html As New StringBuilder

        Dim errors As String = ""


        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        html.Append("<div class='form-group row'><Label Class='col-sm-5 col-form-label'>Name</label><div class='col-sm-7'> <input id='txtPlaidName' name='txtPlaidName' class='form-control' placeholder='Name' value='" & R("name").ToString & "' /> </div></div>")
        html.Append("<hr/>")
        For Each aR In R.GetChildRows("Account")
            html.Append("<div class='form-group row'><Label Class='col-sm-5 col-form-label'>" & aR("name").ToString & " " & aR("mask").ToString & "</label><div class='col-sm-7'> <input id='txtPlaidAccount" & aR("id") & "' name='txtPlaidAccount" & aR("id") & "' class='form-control' placeholder='SendWyre Mask' value='" & aR("maskCustom").ToString & "' /> </div></div>")
        Next

        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow


        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>"

    End Function

    Private Function SaveLinkName(Delete As Boolean, ID As String) As String
        Dim newRow As Boolean = ID = -1
        Dim errors As New List(Of DataItem)

        If Not Delete Then
            If String.IsNullOrEmpty(Request.Params("txtPlaidName")) Then errors.Add(New DataItem With {.ID = "txtPlaidName", .Value = "Name is required"})
        End If

        If errors.Count = 0 Then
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
            params.Add(New SqlParameter("@name", Request.Params("txtPlaidName")))
            params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
            Dim dtNew = DB.ExecuteDT(CN, "spSavePlaidToken", params.ToArray)

            If Not Delete Then
                For Each aR In R.GetChildRows("Account")
                    Dim newMask As String = Request.Params("txtPlaidAccount" & aR("id")).ToString.Trim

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

            If Delete = False Then 'not delete
                DT = SessionBasket.Plaids.Tables("Plaid")
                Dim rows = DT.Select("id=" & ID)
                If rows.Count > 0 Then
                    Response.Write(BuildPlaidGridRow(rows(0), True))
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

    Private Function SaveAccount(Delete As Boolean, ID As String) As Boolean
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
            W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = ID)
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

        Dim txtWalletName = Common.ConvertString(Request.Params("txtWalletName"))
        Dim cboApp = Common.ConvertString(Request.Params("cboApp"))
        Dim cboBank = Common.ConvertString(Request.Params("cboBank"))
        Dim chkInvest = Common.ConvertString(Request.Params("cboInterest"))
        Dim chkPinned = Common.ConvertString(Request.Params("chkPinned"))
        Dim chkBalance = Common.ConvertString(Request.Params("chkBalance"))

        If Delete = False Then
            If txtWalletName.Trim = "" Then errors.Add(New DataItem With {.ID = "txtWalletName", .Value = "Account Name is required"})
            If cboApp = "" Then errors.Add(New DataItem With {.ID = "cboApp", .Value = "App is required"})
            'If W.Type = eAccountType.Exchange AndAlso cboBank = "" Then errors.Add(New DataItem With {.ID = "cboBank", .Value = "Bank is required"})
            If mode = "accountW" AndAlso cboApp <> "" AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID <> ID AndAlso x.AppID = cboApp) IsNot Nothing Then
                errors.Add(New DataItem With {.ID = "cboApp", .Value = "Another Account already mapped to this wallet"})
            End If
            If W.Type = eAccountType.StorageWallet AndAlso W.PrivateKeyID <> "" AndAlso chkInvest = "" Then errors.Add(New DataItem With {.ID = "cboInterest", .Value = "Earn Intrest selection is required"})
        End If

        If errors.Count = 0 Then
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
                Dim rows As DataRow() = SessionBasket.Apps.Select("id = " & cboApp)
                W.ID = ID
                W.Name = txtWalletName
                W.Address = rows(0)("bankID").ToString
                W.AutoInvest = If(chkInvest = "1", True, False)
                W.AppID = cboApp
                W.CoinCode = rows(0)("bankName").ToString
                W.PrivateKeyID = rows(0)("secretKeyID").ToString
                If cboBank <> "" Then W.PlaidID = cboBank
                W.Favorite = chkPinned = "1"
                W.CheckBalance = chkBalance = "1"
                If W.CoinCode = "" Then W.CoinCode = "USDC"

                If newRecord Then
                    SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Add(W)
                    If mode = "accountW" Then
                        Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.Coins.FirstOrDefault(Function(x) x.Key = W.CoinCode).Value
                        Dim C = New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = W.CoinCode, .Decimals = Val(coin.Value2), .ContractAddress = coin.Value3}
                        Dim temp As Decimal = CDec(Threading.Tasks.Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(W.Address, C)).GetAwaiter.GetResult())
                        Dim usdcAmount As Decimal = temp / CDec(Math.Pow(10, C.Decimals))
                        SessionBasket.SetAvailableFunds(SessionBasket.CurrentVisitor.ActiveCustomer.ID, ID, W.Address, W.CoinCode, usdcAmount)
                    End If
                End If
            Else
                SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Remove(W)
            End If


            SessionBasket.Visitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.Visitor

            If Not Delete Then
                Response.Write(BuildAccountGridRow(W, True))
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

    Private Sub SortAccounts()
        Dim changed As Boolean = False
        Dim prevOrder As Integer = 0
        Dim idOrder As String() = Split(Request.Params("ids"), ",")

        Try
            With SessionBasket.CurrentVisitor.ActiveCustomer
                For counter As Integer = 0 To idOrder.Count - 1
                    Dim W As Account = .Accounts(counter)
                    If W.ID <> idOrder(counter) Then
                        Dim z As Integer = counter
                        W = .Accounts.FirstOrDefault(Function(x) x.ID = idOrder(z))
                        W.DisplayOrder = prevOrder + 1
                        changed = True

                        Dim params As List(Of SqlParameter)
                        params = New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", W.ID))
                        params.Add(New SqlParameter("@customerID", .ID))
                        params.Add(New SqlParameter("@displayOrder", W.DisplayOrder))
                        DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)
                    End If
                    prevOrder = W.DisplayOrder
                Next

                If changed Then
                    .Accounts.Sort()
                    SessionBasket.Visitor.IsDirty = True
                    SessionBasket.Visitor = SessionBasket.Visitor
                End If
            End With
        Catch ex As Exception
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(ex.ToString))
            Response.StatusCode = 300
        End Try


    End Sub

    Private Function GetBankAccountsString(ExchangeID As ExchangeService.Exchange, apiK As String, secretK As String, Proxy As String, ID As String, SelectedValue As String) As String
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
        If ExchangeID = ExchangeService.Exchange.SendWyreExternal Then
            apiK = ID
        End If
        If secretKey <> "" AndAlso apiK <> "" Then
            Try
                list = SessionBasket.ExchangeBankAccounts(ExchangeID, apiK, secretKey, Proxy)
            Catch ex As Exception
                If ex.InnerException IsNot Nothing Then
                    Throw New Exception("Bank can't be retrieved - " & ex.InnerException.Message, ex)
                Else
                    Throw New Exception("Bank can't be retrieved", ex)
                End If
            End Try
            If list Is Nothing Then
                output = "<option value='' " & If(list Is Nothing OrElse SelectedValue = "", "selected", "") & ">< couldn't retrieve ></option>"
            End If
        Else
            output = "<option value='' " & If(list Is Nothing OrElse SelectedValue = "", "selected", "") & ">none</option>"
        End If
        If list IsNot Nothing Then
            For Each a As DataItem In list
                output &= "<option value='" & a.ID & "~" & a.Value & "' " & If(SelectedValue = a.ID, "selected", "") & " data-description='" & a.Value2.Replace("'", """") & "'>" & a.Value & "</option>"
            Next
        End If
        Return output
    End Function
End Class