Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports VaultClient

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
                        ElseIf id.StartsWith("accountW") Then
                            Response.Write(BuildEditWalletPopup(id.Replace("accountW", "")))
                        ElseIf id.StartsWith("accountC") Then
                            Response.Write(BuildEditConnectorPopup(id.Replace("accountC", "")))
                        End If
                        Response.End()
                    Case "save"
                        Response.Clear()
                        Dim id As String = Request.Params("id")
                        If id.StartsWith("link") Then
                            SaveLinkName(False, id.Replace("link", ""))
                        ElseIf id.StartsWith("app") Then
                            SaveApp(False, id.Replace("app", ""))
                        End If
                        Response.End()
                    Case "remove"
                        Response.Clear()
                        Dim id As String = Request.Params("id")
                        If id.StartsWith("link") Then
                            SaveLinkName(True, id.Replace("link", ""))
                        End If
                        Response.End()
                    Case "bankAccount"
                        Response.Clear()
                        Response.Write(GetBankAccountsString(Val(Request.Params("cboExchange")), Request.Params("txtAPIkey"), Request.Params("txtSecretKey"), Request.Params("txtProxy"), Request.Params("id").Replace("app", ""), ""))
                        Response.End()
                    Case "checkProxy"
                        Dim ret As Boolean = SessionBasket.ProxyCheck(Request.Params("value"))
                        Response.Clear()
                        Response.Write(ret.ToString)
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
            Case 2 'Apps
                html.Append(
                        "    <Table id='appsTable' Class=""cell-valignMiddle tlf"">" &
                        "        <thead>" &
                        "            <th Class=""d-none d-sm-table-cell"">Name</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">Type</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">API Key</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">Usage</th>" &
                        "            <th Class=""action""></th>" &
                        "        </thead>" &
                        "        <tbody>")

                Dim DT As DataTable = SessionBasket.Apps
                For Each R As DataRow In DT.Rows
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

                Dim DS As DataSet = SessionBasket.Plaids(SessionBasket.CurrentVisitor.ActiveCustomer.ID)
                For Each R As DataRow In DS.Tables("Plaid").Rows
                    html.Append(BuildPlaidGridRow(R, True))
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
            Case eAccountType.Exchange, eAccountType.Bank
                aID = "accountC" & A.ID
        End Select

        Return _
            If(IncludeRow, "<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td class='nowrap'>" & A.DisplayName & "</td>" &
            "                <td class='nowrap'>" & A.TypeName & "</td>" &
            "                <td class='nowrap'>" & If(A.IsTransferAllowed, "allowed", "restricted") & "</td>" &
            "                <td class='nowrap'>" & If(A.CheckBalance, "activated", "disabled") & "</td>" &
            "                <td class='nowrap text-center'>" & If(A.Favorite OrElse A.Type = eAccountType.IncomeWallet OrElse A.Type = eAccountType.InterestWalet, "<b>X</b>", "") & "</td>" &
            "                <td Class=""action"">" &
            "                    <div Class=""grid_tbl_actions"" onclick=""toggleActive(this,'',true)"">" &
            "                        <svg class=""icon-caret-down""><use xlink:href=""/content/icons/icons.svg#icon-caret-down""></use></svg>" &
            "                        <div class=""tbl_actMega borderRadius shadow-popup"">" &
            "                            <a id='lnkAccountEdit" & A.ID & "' href = ""javascript:void(0)"" onclick=""walletEdit(this, '" & aID & "')"">Edit</a>" &
            If(A.Type <> eAccountType.IncomeWallet AndAlso A.Type <> eAccountType.InterestWalet, "                            <a href = ""javascript:void(0)"" onclick=""walletRemovePre(this, '" & aID & "')"" Class=""remove"">Remove</a>", "") &
            "                        </div>" &
            "                    </div>" &
            "                </td>" &
            If(IncludeRow, "</tr>", "")
    End Function

    Private Function BuildPlaidGridRow(R As DataRow, IncludeRow As Boolean) As String
        Return _
            If(IncludeRow, "<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td class='nowrap'>" & R("name").ToString & "</td>" &
            "                <td class='nowrap'>" & R("institutionName") & "</td>" &
            "                <td class='nowrap text-center'>" & R.GetChildRows("Account").Count & "</td>" &
            "                <td Class=""action"">" &
            "                    <div Class=""grid_tbl_actions"" onclick=""toggleActive(this,'',true)"">" &
            "                        <svg class=""icon-caret-down""><use xlink:href=""/content/icons/icons.svg#icon-caret-down""></use></svg>" &
            "                        <div class=""tbl_actMega borderRadius shadow-popup"">" &
            "                            <a id='lnkLinkEdit" & R("id") & "' href = ""javascript:void(0)"" onclick=""gridEditRow(this, 'link" & R("id") & "', 0, 600)"">Edit</a>" &
            "                            <a href = ""javascript:void(0)"" onclick=""gridRowRemove(this, 'link" & R("id") & "')"" Class=""remove"">Remove</a>" &
            "                        </div>" &
            "                    </div>" &
            "                </td>" &
            If(IncludeRow, "</tr>", "")
    End Function

    Private Function BuildAppRow(R As DataRow, IncludeRow As Boolean) As String
        Dim ExchangeID As ExchangeService.Exchange = Val(R("exchangeID").ToString)

        Return _
            If(IncludeRow, "<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td class=''>" & R("name").ToString & "</td>" &
            "                <td class='nowrap'>" & ExchangeID.ToString & "</td>" &
            "                <td class=''>" & R("apiKey").ToString & "</td>" &
            "                <td class='nowrap'>Profiles: " & R("profileCount").ToString & "<br>Accounts: " & R("accountCount").ToString & "<br>Deposits: " & R("depositCount").ToString & "</td>" &
            "                <td Class=""action"">" &
            If(Common.ConvertBoolean(R("locked")) = False,
            "                    <div Class=""grid_tbl_actions"" onclick=""toggleActive(this,'',true)"">" &
            "                        <svg class=""icon-caret-down""><use xlink:href=""/content/icons/icons.svg#icon-caret-down""></use></svg>" &
            "                        <div class=""tbl_actMega borderRadius shadow-popup"">" &
            "                            <a id='lnkAppEdit" & R("id") & "' href = ""javascript:void(0)"" onclick=""gridEditRow(this, 'app" & R("id") & "', 0, 600)"" data-load='accountsEditProp()'>Edit</a>" &
            "                            <a href = ""javascript:void(0)"" onclick=""gridRowRemove(this, 'app" & R("id") & "')"" Class=""remove"">Remove</a>" &
            "                        </div>" &
            "                    </div>", "") &
            "                </td>" &
            If(IncludeRow, "</tr>", "")
    End Function

    Private Function BuildEditWalletPopup(ID As String)
        Dim W As Account
        Dim readOnlyMark As String = ""

        If ID <> "-1" AndAlso ID <> "" Then
            W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = ID)
        Else
            W = New Account
            W.ID = -1
            W.Type = eAccountType.StorageWallet
        End If

        If W.Type <> eAccountType.StorageWallet Then
            readOnlyMark = " readonly disabled "
        End If

        Dim wallet As String = ""
        Dim walletButton As String = ""
        If Len(W.Address) > 10 Then
            wallet = Left(W.Address, 5) & " ... " & Right(W.Address, 5)
            walletButton = "<button id='butPrivateToken' data-tooltip='Copy' type='button' onclick='copyTextToClipboard(this,""" & W.Address & """)' class='btn btn-default'><svg class='icon-files'><use xlink:href='/content/icons/icons.svg#icon-files'></use></svg></button>"
        ElseIf W.Address = "" Then
            walletButton = "<button id='butPrivateToken' data-tooltip='Create' type='button' onclick='markNewWallet(this)' class='btn btn-primary ml-1'>NEW</button>"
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

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Type:</label><div class='col-sm-9'> <input id='txtType' name='txtType' class='form-control' placeholder='Wallet Type' value='" & W.TypeName & "' disabled readonly /> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Name:</label><div class='col-sm-9'> <input id='txtWalletName' name='txtWalletName' class='form-control' placeholder='Wallet Name' value='" & W.Name & "' /> </div></div>")
        If W.Type = eAccountType.StorageWallet Then
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Wallet:</label><div class='col-sm-9'> <div class='d-flex'><div class='input_extrabtn'>" & If(wallet.Contains("..."), "<a href='https://etherscan.io/address/" & W.Address & "' target='_blank'><svg class='icon-eye'><use xlink:href='/content/icons/icons.svg#icon-eye'></use></svg>View</a>", "") & "<input type='text' id='txtWallet' name='txtWallet' placeholder='Wallet Address...' class='form-control" & If(wallet.Contains("..."), " mr-1", "") & "' value='" & wallet & "' " & If(wallet.Contains("...") OrElse readOnlyMark <> "", " readonly='readonly' ", "") & "/></div>" & walletButton & "</div> </div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Secret Key:</label><div class='col-sm-9'><input type='text' id='txtSecretKey' name='txtSecretKey' class='form-control' value='' " & readOnlyMark & If(W.PrivateKeyID <> "", "placeholder='< hidden >'", "") & " /></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Earn Intrest:</label>")
            html.Append("<div class='col-sm-9'>")
            html.Append("   <div class='modCheckBox mt-1 fl cn'><input type='checkbox' id='chkInvest' onChange='walletAutoEarn()' name='chkInvest' value='1'" & If(W.AutoInvest, " checked='checked' ", "") & "/><label for='chkInvest'></label></div>")
            html.Append("   <span class='w_editAutoInvest infoEditRowTxt fl cn'>* In Accordance With <a href='javascript:void(0)' onclick='walletAutoEarn(true)'>Terms Of Contract</a></span>")
            html.Append("</div></div>")
        End If
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Pinned on Dashbard:</label>")
        html.Append("<div class='col-sm-9'>")
        html.Append("   <div class='modCheckBox mt-1 fl cn'><input type='checkbox' id='chkPinned' name='chkPinned' value='1'" & If(W.Favorite, " checked='checked' ", "") & "/><label for='chkPinned'></label></div>")
        html.Append("</div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Track Balances:</label>")
        html.Append("<div class='col-sm-9'>")
        html.Append("   <div class='modCheckBox mt-1 fl cn'><input type='checkbox' id='chkBalance' name='chkBalance' value='1'" & If(W.CheckBalance, " checked='checked' ", "") & "/><label for='chkBalance'></label></div>")
        html.Append("</div></div>")

        html.Append("</div>") 'end col-lg-6 col-sm-12
        'html.Append("<div class='col-lg-6 col-sm-12'>")
        'html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>"
    End Function
    Private Function BuildEditConnectorPopup(ID As String)
        Dim W As Account

        If ID <> "-1" AndAlso ID <> "" Then
            W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = ID)
        Else
            W = New Account
            W.ID = -1
            W.Type = eAccountType.Exchange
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

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Type:</label><div class='col-sm-9'> <input id='txtType' name='txtType' class='form-control' placeholder='Wallet Type' value='" & W.TypeName & "' disabled readonly /> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Name:</label><div class='col-sm-9'> <input id='txtWalletName' name='txtWalletName' class='form-control' placeholder='Wallet Name' value='" & W.Name & "' /> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>App:</label><div class='col-sm-9'><select id='cboApp' name='cboApp' class='form-control'><option value=''>None</option>")
        For Each aR In SessionBasket.Apps.Rows
            html.Append("<option value='" & aR("id") & "' " & If(aR("id").ToString = W.AppID, " selected='selected' ", "") & ">" & aR("name") & "</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Bank:</label><div class='col-sm-9'><select id='cboBank' name='cboBank' class='form-control'><option value=''>None</option>")
        For Each aR In SessionBasket.Plaids(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Tables("Plaid").Rows
            html.Append("<option value='" & aR("id") & "' " & If(aR("id").ToString = W.PlaidID, " selected='selected' ", "") & ">" & aR("name") & "</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Pinned on Dashbard:</label>")
        html.Append("<div class='col-sm-9'>")
        html.Append("   <div class='modCheckBox mt-1 fl cn'><input type='checkbox' id='chkPinned' name='chkPinned' value='1'" & If(W.Favorite, " checked='checked' ", "") & "/><label for='chkPinned'></label></div>")
        html.Append("</div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Track Balances:</label>")
        html.Append("<div class='col-sm-9'>")
        html.Append("   <div class='modCheckBox mt-1 fl cn'><input type='checkbox' id='chkBalance' name='chkBalance' value='1'" & If(W.CheckBalance, " checked='checked' ", "") & "/><label for='chkBalance'></label></div>")
        html.Append("</div></div>")


        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>"
    End Function


    Private Function BuildEditApp(ID As String) As String
        Dim secretKey As String = ""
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
        End If
        Dim html As New StringBuilder

        Dim errors As String = ""
        Dim banks As String = ""

        Try
            banks = GetBankAccountsString(Common.ConvertInteger(R("ExchangeID")), R("apiKey").ToString, secretKey, R("Proxy").ToString, R("id").ToString, If(Val(Request.Params("clonefromid")) > 0, "", R("BankID").ToString))
        Catch ex As Exception
            errors = ex.Message
        End Try

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Name</label><div class='col-sm-9'> <input id='txtAppName' name='txtAppName' class='form-control' placeholder='' value='" & R("name").ToString & "' /> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Withdrawal:</label><div class='col-sm-9'><select id='cboExchange' name='cboExchange' onChange='getProfileBankAccounts(""" & Request.Params("id") & """)' class='form-control'><option value=''>None</option>")
        html.Append("<option value='2' " & If(R("exchangeID").ToString = "2", " selected='selected' ", "") & ">Coinbase</Option>")
        html.Append("<option value='3' " & If(R("exchangeID").ToString = "3", " selected='selected' ", "") & ">SendWyre</Option>")
        html.Append("<option value='5' " & If(R("exchangeID").ToString = "5", " selected='selected' ", "") & ">SendWyre External</Option>")
        html.Append("</select></div></div>")
        Dim onChange As String = If(R("exchangeID").ToString = "5", " onChange='getProfileBankAccounts(""" & Request.Params("id") & """)' ", "")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Proxy:</label><div class='col-sm-9'><div class='input_extrabtn'><a href='javascript:void(0)' onclick='profTestProxy(this,""txtProxy"")' " & onChange & " data-icon=""<svg class='icon-exchange' style='height:14px;'><use xlink:href='/content/icons/icons.svg#icon-exchange'></use></svg>""><span><svg class='icon-exchange' style='height:14px;'><use xlink:href='/content/icons/icons.svg#icon-exchange'></use></svg>Test</span></a><input type='text' id='txtProxy' name='txtProxy' class='form-control' value='" & R("Proxy").ToString & "' onkeyup='disableCboBank()' onChange='getProfileBankAccounts(""" & Request.Params("id") & """)' /></div> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>API Key:</label><div class='col-sm-9'><input type='text' id='txtAPIkey' name='txtAPIkey' class='form-control' value='" & R("apiKey").ToString & "' " & onChange & " onChange='getProfileBankAccounts(""" & Request.Params("id") & """)' onkeyup='disableCboBank()' /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Secret Key:</label><div class='col-sm-9'><input type='text' id='txtSecretKey' name='txtSecretKey' class='form-control' onChange='getProfileBankAccounts(""" & Request.Params("id") & """)' onkeyup='disableCboBank()' value='' " & onChange & " " & If(secretKey <> "", "placeholder='< hidden >'", "") & " /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Bank Account:</label><div class='col-sm-9'> <div class='d-flex'>")
        html.Append("<div class='input_extrabtn short'>")
        html.Append("   <a href='javascript:void(0)' class='bankAccountDetails mr-2'><svg class='icon-eye'><use xlink:href='/content/icons/icons.svg#icon-eye'></use></svg></a>")
        html.Append("   <select id='cboBank'" & IIf(banks.Contains(">none<") OrElse banks.Contains("couldn't"), " disabled='disabled' ", "") & " name='cboBank' class='form-control mr-1' onChange='showDescriptor()'>")
        html.Append(banks)
        html.Append("   </select>")
        html.Append("</div>")
        html.Append("<button id='btnAddBank' type='button' onclick='profileAddBank(this, " & R("id").ToString & ")' class='btn btn-primary d-none'>Add New</button></div> </div></div>")

        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow


        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>"
    End Function
    Private Function SaveApp(Delete As Boolean, ID As String) As String
        Dim ExchangeID As ExchangeService.Exchange = Request.Params("cboExchange")
        Dim txtAPIkey = Common.ConvertString(Request.Params("txtAPIkey"))
        Dim txtSecretKey = Common.ConvertString(Request.Params("txtSecretKey"))
        Dim cboBank = Common.ConvertString(Request.Params("cboBank"))
        Dim txtProxy = Common.ConvertString(Request.Params("txtProxy"))
        Dim txtAppName = Common.ConvertString(Request.Params("txtAppName"))

        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = ID = -1

        If Not Delete Then
            If SessionBasket.Apps.Select("exchangeID =" & ExchangeID & " and id <> " & ID & " and apiKey = '" & txtAPIkey & "'").Count > 0 Then
                errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = "Another App with this API key already exists"})
            End If

            If String.IsNullOrEmpty(txtAppName) Then errors.Add(New DataItem With {.ID = "txtAppName", .Value = "App Name is required"})
        End If

        If errors.Count = 0 Then
            If String.IsNullOrEmpty(txtSecretKey) = False Then
                Dim vault As New DataManager(Nothing) With {
                        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                If ID > 0 Then
                    Dim R As DataRow = SessionBasket.Profiles.Select("id = " & ID)(0)
                    Dim extKey As String = R("withdrawSecretKeyID").ToString
                    If String.IsNullOrEmpty(extKey) = False Then
                        vault.RemoveData(New StorageKey(extKey))
                    End If
                End If

                Dim temp As IStorageKey = vault.AddString(txtSecretKey)
                txtSecretKey = temp.EncodedKey
            End If

            Dim BankName As String = ""
            If cboBank <> "" AndAlso cboBank.Contains("~") Then
                Dim parts As String() = Split(cboBank, "~")
                cboBank = parts(0)
                BankName = parts(1)
            End If


            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@customerID", If(Delete, 0, SessionBasket.CurrentVisitor.ActiveCustomer.ID)))
            params.Add(New SqlParameter("@name", txtAppName))
            params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@ExchangeID", Val(ExchangeID)))
            params.Add(New SqlParameter("@APIKey", txtAPIkey))
            If String.IsNullOrEmpty(txtSecretKey) = False Then params.Add(New SqlParameter("@SecretKeyID", txtSecretKey))
            params.Add(New SqlParameter("@BankID", cboBank))
            params.Add(New SqlParameter("@BankName", BankName))
            params.Add(New SqlParameter("@Proxy", txtProxy))


            Dim DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
            ID = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.Apps = Nothing

            If Not Delete Then 'not delete
                DT = SessionBasket.Apps
                Dim rows = DT.Select("id=" & ID)
                If rows.Count > 0 Then
                    Response.Write(BuildAppRow(rows(0), newRow))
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
        Dim DT As DataTable = SessionBasket.Plaids(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Tables("Plaid")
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

        html.Append("<div class='form-group row'><Label Class='col-sm-5 col-form-label'>Name</label><div class='col-sm-7'> <input id='txtPlaidName' name='txtPlaidName' class='form-control' placeholder='SendWyre Mask' value='" & R("name").ToString & "' /> </div></div>")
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
            Dim DT As DataTable = SessionBasket.Plaids(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Tables("Plaid")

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

            SessionBasket.Plaids(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing

            If Delete = False Then 'not delete
                DT = SessionBasket.Plaids(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Tables("Plaid")
                Dim rows = DT.Select("id=" & ID)
                If rows.Count > 0 Then
                    Response.Write(BuildPlaidGridRow(rows(0), newRow))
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