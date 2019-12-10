Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports VaultClient

Public Class Profiles
    Inherits PageBase

    Dim types As List(Of KeyValuePair(Of Integer, String))
    Dim dtAddresses As DataTable

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Dim html As New StringBuilder

            types = SessionBasket.ProfileTypes
            dtAddresses = SessionBasket.Addresses

            Select Case Request.Params("action")
                Case "edit"
                    Response.Clear()
                    Select Case Page.RouteData.Values("type").ToString.ToLower
                        Case "vendor"
                            Response.Write(BuildEditPopupVendor)
                        Case "income"
                            Response.Write(BuildEditPopupIncome)
                    End Select
                    Response.End()
                Case "save"
                    Response.Clear()

                    SaveProfile(Request.Params("id"), Request.Params("txtName"), Request.Params("txtDescription"), Request.Params("cboAddress") _
                                , Request.Params("cboPublicAddress"), Request.Params("cboType"), Request.Params("cboWithdrawalExchange"), Request.Params("txtAPIkey"), Request.Params("txtSecretKey"), Request.Params("cboBank"), Request.Params("txtProxy") _
                                , Request.Params("txtWallet"), Request.Params("cboCoin"), Request.Params("txtLimit7"), Request.Params("txtLimit30"), Request.Params("chkIntermediate"), Request.Params("chkReplenish"), Request.Params("txtSalesQB"), Request.Params("txtSalesQBproxy"), Request.Params("txtExchangeDelay"), Request.Params("txtExchangeSplit"))

                    Response.End()
                Case "remove"
                    Response.Clear()

                    SaveProfile(Request.Params("id"), Request.Params("txtName"), Request.Params("txtDescription"), Request.Params("cboAddress") _
                                , Request.Params("cboPublicAddress"), -1, Request.Params("cboWithdrawalExchange"), Request.Params("txtAPIkey"), Request.Params("txtSecretKey"), Request.Params("cboBank"), Request.Params("txtProxy") _
                                , Request.Params("txtWallet"), Request.Params("cboCoin"), Request.Params("txtLimit7"), Request.Params("txtLimit30"), Request.Params("chkIntermediate"), Request.Params("chkReplenish"), Request.Params("txtSalesQB"), Request.Params("txtSalesQBproxy"), Request.Params("txtExchangeDelay"), Request.Params("txtExchangeSplit"))

                    Response.End()
                Case "bankAccount"
                    Response.Clear()
                    Response.Write(GetBankAccountsString(Val(Request.Params("cboWithdrawalExchange")), Request.Params("txtAPIkey"), Request.Params("txtSecretKey"), Request.Params("txtProxy"), Request.Params("id"), ""))
                    Response.End()
                Case "qbURL"
                    Response.Clear()
                    If SaveProfile(Request.Params("id"), Request.Params("txtName"), Request.Params("txtDescription"), Request.Params("cboAddress") _
                                                    , Request.Params("cboPublicAddress"), Request.Params("cboType"), Request.Params("cboWithdrawalExchange"), Request.Params("txtAPIkey"), Request.Params("txtSecretKey"), Request.Params("cboBank"), Request.Params("txtProxy") _
                                                    , Request.Params("txtWallet"), Request.Params("cboCoin"), Request.Params("txtLimit7"), Request.Params("txtLimit30"), Request.Params("chkIntermediate"), Request.Params("chkReplenish"), Request.Params("txtSalesQB"), Request.Params("txtSalesQBproxy"), Request.Params("txtExchangeDelay"), Request.Params("txtExchangeSplit")) Then

                        Response.Clear()
                        GetQBToken()
                    End If
                    Response.End()
                Case "activeFlag"
                    Response.Clear()
                    SaveActiveFlag(Request.Params("id"), Request.Params("flag"))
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
            End Select
            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If


            If Page.IsPostBack = False Then
                html.Append(
                    "    <Table id='profilesTable' Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th>Name</th>" &
                    "            <th>Recipient</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">Description</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">Type</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">To Coin</th>" &
                    "            <th>Limit</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Bank</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Special</th>" &
                    "            <th style='display:none'>Wallet</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")
                Dim DT As DataTable = SessionBasket.Profiles
                Dim rows As DataRow() = Nothing
                If String.IsNullOrEmpty(Page.RouteData.Values("type")) = False Then
                    If Page.RouteData.Values("type").ToString.ToLower = "vendor" Then
                        rows = DT.Select("isnull(incomingTransfer,0)=0 and isnull(incomingWallet,'') = ''", "active desc,  name")
                    ElseIf Page.RouteData.Values("type").ToString.ToLower = "income" Then
                        rows = DT.Select("isnull(incomingTransfer,0) <> 0 or isnull(incomingWallet,'') <> ''", "active desc,  name")
                    End If
                End If
                If rows IsNot Nothing Then
                    For Each R As DataRow In rows
                        html.Append(BuildGridRow(R, True))
                    Next
                End If

                html.Append(
                    "        </tbody>" &
                    "    </table>")

                phList.Controls.Add(New LiteralControl(html.ToString))
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try

    End Sub

    Private Function GetBankAccountsString(ExchangeID As ExchangeService.Exchange, apiK As String, secretK As String, Proxy As String, ID As String, SelectedValue As String) As String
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


    Private Function BuildGridRow(R As DataRow, IncludeRow As Boolean) As String

        Dim address As String = "n/a"

        Dim rows As DataRow() = dtAddresses.Select("id=" & R("addressID"))
        If rows.Count > 0 Then
            If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
                address = rows(0)("name").ToString & If(rows(0)("type").ToString = "1", " (Private) ", "") & If(rows(0)("type").ToString = "2", " (Public) ", "") & If(rows(0)("type").ToString = "3", " (Internal) ", "")
            Else
                address = rows(0)("name").ToString
            End If
        End If
        If R("publicAddressID").ToString <> "" Then
            rows = dtAddresses.Select("id=" & R("publicAddressID"))
            If rows.Count > 0 Then
                address = address & "<br/>" & rows(0)("name").ToString & If(rows(0)("type").ToString = "1", " (Private) ", "") & If(rows(0)("type").ToString = "2", " (Public) ", "") & If(rows(0)("type").ToString = "3", " (Internal) ", "")
            End If
        End If

        Dim limit As String
        If Val(R("fiatLimit7day").ToString) > 0 OrElse Val(R("fiatLimit30day").ToString) > 0 Then
            limit = "7day: " & FormatCurrency(Val(R("fiatLimit7day").ToString)) & "<br/>30day: " & FormatCurrency(Val(R("fiatLimit30day").ToString))
        Else
            limit = "no limit"
        End If

        Dim bank As String = CType(Val(R("withdrawExchangeID").ToString), ExchangeService.Exchange).ToString
        If bank <> "" Then
            bank &= "<br/>" & R("withdrawBankName").ToString
        End If
        Return _
            If(IncludeRow, "<tr Class=""gridRow " & If(Common.ConvertBoolean(R("active")), "", "deactive") & """ onclick=""gridToggleRow(this)"">", "") &
            "                <td>" & R("name").ToString & "</td>" &
            "                <td>" & address & "</td>" &
            "                <td>" & Left(R("description").ToString, 20) & If(Len(R("description").ToString) > 20, "...", "") & "</td>" &
            "                <td>" & types.FirstOrDefault(Function(x) x.Key = R("type")).Value.Replace("/", "<br/>") & If(R("destinationWallet").ToString.StartsWith("card:"), "<br/>" & R("destinationWallet").ToString, "") & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & R("toCoinCode").ToString & "</td>" &
            "                <td class='nowrap'>" & limit & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & bank.ToString & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & If(Common.ConvertBoolean(R("useIntermediate")), "yes", "--") & "</td>" &
            "                <td style='display:none'>" & R("destinationWallet").ToString & "</td>" &
            If(Common.ConvertBoolean(R("locked")) = False,
            "                <td Class=""action"">" &
            "                    <div Class=""grid_tbl_actions"" onclick=""toggleActive(this,'',true)"">" &
            "                        <svg class=""icon-caret-down""><use xlink:href=""/content/icons/icons.svg#icon-caret-down""></use></svg>" &
            "                        <div class=""tbl_actMega borderRadius shadow-popup"">" &
            "                            <a href = ""javascript:void(0)"" onclick=""gridEditRow(this, " & R("id") & ", 0, 980)"" data-load=""profilesEditXtra()"">Edit</a>" &
            "                            <a href = ""javascript:void(0)"" onclick=""gridEditRow(document.getElementById('butAddNew'), -1," & R("id") & ", 980)"" data-load=""profilesEditXtra()"">Clone</a>" &
            "                            <a href = ""/Transfer?pid=" & R("id") & """>Pay Bill</a>" &
            "                            <a href = ""javascript:void(0)"" onclick=""gridRowRemove(this, " & R("id") & ")"" Class=""remove"">Remove</a>" &
            "                            <a href = ""javascript:void(0)"" onclick=""changeActive(this, " & R("id") & "," & If(Common.ConvertBoolean(R("active")), "0", "1") & ")"">" & If(Common.ConvertBoolean(R("active")), "Deactivate", "Activate") & "</a>" &
            "                            <hr/>" &
            "                            <a>ID: " & R("id") & "</a>" &
            "                        </div>" &
            "                    </div>" &
            "                </td>", "<td></td>") &
            If(IncludeRow, "</tr>", "")

    End Function

    Private Function BuildEditPopupIncome() As String
        Dim secretKey As String = ""
        Dim DT As DataTable = SessionBasket.Profiles
        Dim R As DataRow = Nothing
        If Request.Params("id") <> "-1" AndAlso Request.Params("id") <> "" Then
            R = DT.Select("id=" & Request.Params("id"))(0)
            secretKey = R("withdrawsecretKeyID").ToString
        ElseIf Val(Request.Params("clonefromid")) > 0 Then
            R = DT.Select("id=" & Request.Params("clonefromid"))(0)
            'If R("withdrawsecretKeyID").ToString <> "" Then
            '    Dim vault As New VaultClient.DataManager(Nothing) With {
            '    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
            '    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
            '    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

            '    Try
            '        secretKey = vault.GetString(0, New VaultClient.StorageKey(R("withdrawsecretKeyID").ToString))
            '    Catch ex As Exception
            '        secretKey = ""
            '    End Try
            'End If
        End If
        If R Is Nothing Then
            R = DT.NewRow
        End If
        Dim html As New StringBuilder

        Dim wallet As String = ""
        Dim walletButton As String = ""
        Dim errors As String = ""
        Dim amazonCardCls As String = ""

        If Val(Request.Params("clonefromid")) > 0 AndAlso Len(R("destinationWallet").ToString) > 10 Then
            wallet = R("destinationWallet").ToString
        ElseIf R("type").ToString = "5" Then  'wallet / withdraw
            wallet = "< not applicable >"
            walletButton = " "
        ElseIf R("type").ToString = "4" Then 'type 4 = wallet / bitpay
            wallet = R("destinationWallet").ToString
            amazonCardCls = "amazonCard"
            If R("destinationWallet").ToString.StartsWith("card:") Then
                walletButton = ""
                amazonCardCls = "amazonCard aCrdActive"
            Else
                wallet = "< not applicable >"
                walletButton = " "
            End If
        ElseIf Len(R("destinationWallet").ToString) > 10 Then
            wallet = Left(R("destinationWallet").ToString, 5) & " ... " & Right(R("destinationWallet").ToString, 5)
            walletButton = "<button id='butPrivateToken' data-tooltip='Copy' type='button' onclick='copyTextToClipboard(this,""" & R("destinationWallet").ToString & """)' class='btn btn-default'><svg class='icon-files'><use xlink:href='/content/icons/icons.svg#icon-files'></use></svg></button>"
        End If

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Private Recipient:</label><div class='col-sm-9'><select id='cboAddress' name='cboAddress' onChange='prefillName(this)' class='form-control'><option value=''>Select One</option>")
        For Each rowA As DataRow In dtAddresses.Select("type=1")
            html.Append("<option value='" & rowA("id") & "' " & If(Request.Params("id") <> "-1" AndAlso R("addressID").ToString = rowA("id").ToString, " selected='selected' ", "") & ">" & rowA("Name") & "</Option>") '& If(rowA("type").ToString = "1", " (Private) ", "") & If(rowA("type").ToString = "2", " (public) ", "") & If(rowA("type").ToString = "3", " (Internal) ", "")
        Next
        html.Append("</select></div></div>")
        If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Public Recipient:</label><div class='col-sm-9'><select id='cboPublicAddress' name='cboPublicAddress' onChange='prefillName(this)' class='form-control'><option value=''>Select One</option>")
            For Each rowA As DataRow In dtAddresses.Select("type=2")
                html.Append("<option value='" & rowA("id") & "' " & If(Request.Params("id") <> "-1" AndAlso R("publicAddressID").ToString = rowA("id").ToString, " selected='selected' ", "") & ">" & rowA("Name") & "</Option>") ' & If(rowA("type").ToString = "1", " (Private) ", "") & If(rowA("type").ToString = "2", " (public) ", "") & If(rowA("type").ToString = "3", " (Internal) ", "")
            Next
            html.Append("</select></div></div>")
        End If
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Name:</label><div class='col-sm-9'><input type='text' id='txtName' name='txtName' class='form-control' value='" & R("name").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Description:</label><div class='col-sm-9'><input type='text' id='txtDescription' name='txtDescription' maxlength='255' class='form-control' value='" & R("description").ToString & "'/></div></div>")

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Wallet:</label><div class='col-sm-9'>")
        html.Append("<div class='walletAddressField'>")
        html.Append("   <div class='d-flex'><div class='input_extrabtn'>" & If(walletButton.Trim <> "", "<a href='" & If(R("toCoinCode").ToString.ToLower = "btc", "https://www.blockchain.com/btc/address/", "https://etherscan.io/address/") & "" & R("destinationWallet").ToString & "' target='_blank'><svg class='icon-eye'><use xlink:href='/content/icons/icons.svg#icon-eye'></use></svg>View</a>", "") & "<input type='text' id='txtWallet' name='txtWallet' placeholder='Wallet Address...' class='form-control" & If(walletButton <> "", " mr-1", "") & "' value='" & wallet & "' " & If(walletButton <> "", " readonly='readonly' ", "") & "/></div>" & walletButton & "</div>")
        html.Append("</div>") 'end walletAddressField
        html.Append("</div></div>")

        html.Append("</div>") 'end col-lg-12 col-sm-12

        html.Append("</div>") 'end gEditPopMainRow




        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "<div class='profileBankAccWrp'></div></form><script>profilesEditXtra();</script>"

    End Function

    Private Function BuildEditPopupVendor() As String
        Dim secretKey As String = ""
        Dim DT As DataTable = SessionBasket.Profiles
        Dim R As DataRow = Nothing
        If Request.Params("id") <> "-1" AndAlso Request.Params("id") <> "" Then
            R = DT.Select("id=" & Request.Params("id"))(0)
            secretKey = R("withdrawsecretKeyID").ToString
        ElseIf Val(Request.Params("clonefromid")) > 0 Then
            R = DT.Select("id=" & Request.Params("clonefromid"))(0)
            'If R("withdrawsecretKeyID").ToString <> "" Then
            '    Dim vault As New VaultClient.DataManager(Nothing) With {
            '    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
            '    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
            '    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

            '    Try
            '        secretKey = vault.GetString(0, New VaultClient.StorageKey(R("withdrawsecretKeyID").ToString))
            '    Catch ex As Exception
            '        secretKey = ""
            '    End Try
            'End If
        End If
        If R Is Nothing Then
            R = DT.NewRow
        End If
        Dim html As New StringBuilder

        Dim wallet As String = ""
        Dim walletButton As String = ""
        Dim banks As String = ""
        Dim errors As String = ""
        Dim amazonCardCls As String = ""

        If Val(Request.Params("clonefromid")) > 0 AndAlso Len(R("destinationWallet").ToString) > 10 Then
            wallet = R("destinationWallet").ToString
        ElseIf R("type").ToString = "5" Then  'wallet / withdraw
            wallet = "< not applicable >"
            walletButton = " "
        ElseIf R("type").ToString = "4" Then 'type 4 = wallet / bitpay
            amazonCardCls = "amazonCard"
            If R("destinationWallet").ToString.StartsWith("card:") Then
                walletButton = ""
                amazonCardCls = "amazonCard aCrdActive"
            Else
                wallet = "< not applicable >"
                walletButton = " "
            End If
        ElseIf Len(R("destinationWallet").ToString) > 10 Then
            wallet = Left(R("destinationWallet").ToString, 5) & " ... " & Right(R("destinationWallet").ToString, 5)
            walletButton = "<button id='butPrivateToken' data-tooltip='Copy' type='button' onclick='copyTextToClipboard(this,""" & R("destinationWallet").ToString & """)' class='btn btn-default'><svg class='icon-files'><use xlink:href='/content/icons/icons.svg#icon-files'></use></svg></button>"
        End If

        Try
            banks = GetBankAccountsString(Common.ConvertInteger(R("withdrawExchangeID")), R("withdrawapiKey").ToString, secretKey, R("withdrawProxy").ToString, R("id").ToString, If(Val(Request.Params("clonefromid")) > 0, "", R("withdrawBankID").ToString))
        Catch ex As Exception
            errors = ex.Message
        End Try

        Dim cardOptions As New StringBuilder
        cardOptions.Append("<option>Select Gift Card</option>")
        For Each Card As BitPayCard In SessionBasket.BitPayGiftCards
            cardOptions.Append("<option value='card:" & Card.name & "' " & If(R("destinationWallet").ToString = "card:" & Card.name, "selected", "") & ">" & Card.name & "</option>")
        Next

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-6 col-sm-12'>")

        html.Append("<div class='form-group row rowSeparatorTitle'><span>Wallet</span></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & If(SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice, "Private ", "") & "Recipient:</label><div class='col-sm-9'><select id='cboAddress' name='cboAddress' onChange='prefillName(this)' class='form-control'><option value=''>Select One</option>" & If(Request.Params("id") = "-1" AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.OutgoingAgreements = False, "<option value='new'>< NEW ></option>", ""))
        For Each rowA As DataRow In dtAddresses.Select("type=1")
            html.Append("<option value='" & rowA("id") & "' " & If(Request.Params("id") <> "-1" AndAlso R("addressID").ToString = rowA("id").ToString, " selected='selected' ", "") & ">" & rowA("Name") & "</Option>") '& If(rowA("type").ToString = "1", " (Private) ", "") & If(rowA("type").ToString = "2", " (public) ", "") & If(rowA("type").ToString = "3", " (Internal) ", "")
        Next
        html.Append("</select></div></div>")
        If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Public Recipient:</label><div class='col-sm-9'><select id='cboPublicAddress' name='cboPublicAddress' onChange='prefillName(this)' class='form-control'><option value=''>Select One</option>" & If(Request.Params("id") = "-1" AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.OutgoingAgreements = False, "<option value='new'>< NEW ></option>", ""))
            For Each rowA As DataRow In dtAddresses.Select("type=2")
                html.Append("<Option value='" & rowA("id") & "' " & If(Request.Params("id") <> "-1" AndAlso R("publicAddressID").ToString = rowA("id").ToString, " selected='selected' ", "") & ">" & rowA("Name") & "</Option>") ' & If(rowA("type").ToString = "1", " (Private) ", "") & If(rowA("type").ToString = "2", " (public) ", "") & If(rowA("type").ToString = "3", " (Internal) ", "")
            Next
            html.Append("</select></div></div>")
        End If
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Name:</label><div class='col-sm-9'><input type='text' id='txtName' name='txtName' class='form-control' value='" & R("name").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Description:</label><div class='col-sm-9'><input type='text' id='txtDescription' name='txtDescription' maxlength='255' class='form-control' value='" & R("description").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Type:</label><div class='col-sm-9'><select id='cboType' name='cboType' class='form-control' onchange='profilesEditXtra(this)'><option value=''>Select One</option>")
        For Each type As KeyValuePair(Of Integer, String) In types
            html.Append("<option value='" & type.Key & "' " & If(R("type").ToString = type.Key.ToString, " selected='selected' ", "") & ">" & type.Value & "</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>To Coin:</label><div class='col-sm-9'><select id='cboCoin' name='cboCoin' class='form-control'><option value=''>Select One</option>")
        For Each coin As KeyValuePair(Of String, DataItem) In SessionBasket.CurrentVisitor.ActiveCustomer.Coins
            html.Append("<option value='" & coin.Key & "' " & If(R("toCoinCode").ToString = coin.Key, " selected='selected' ", "") & ">" & coin.Key & "</Option>")
        Next
        html.Append("</select></div></div>")

        html.Append("<div class='form-group row " & amazonCardCls & "'><Label Class='col-sm-3 col-form-label'>Wallet:</label><div class='col-sm-9'>")
        html.Append("<div class='walletAddressField'>")
        html.Append("   <div class='d-flex'><div class='input_extrabtn'>" & If(walletButton.Trim <> "", "<a href='" & If(R("toCoinCode").ToString.ToLower = "btc", "https://www.blockchain.com/btc/address/", "https://etherscan.io/address/") & "" & R("destinationWallet").ToString & "' target='_blank'><svg class='icon-eye'><use xlink:href='/content/icons/icons.svg#icon-eye'></use></svg>View</a>", "") & "<input type='text' id='txtWallet' name='txtWallet' placeholder='Wallet Address...' class='form-control" & If(walletButton <> "", " mr-1", "") & "' value='" & wallet & "' " & If(walletButton <> "", " readonly='readonly' ", "") & "/></div>" & walletButton & "</div>")
        html.Append("   <div class='amznCrdBtn'><span>OR</span> <div class='d-flex'><select class='form-control' onchange='walletToAmazonCard(this)' placeholder='Gift Card'>" & cardOptions.ToString & "</select><a href='javascript:void(0)' class='gCrdsViewLnk' data-tooltip='See all supported gift cards' onclick='showGiftCardsPopup()'><svg class='icon-help-circled'><use xlink:href='/content/icons/icons.svg#icon-help-circled'></use></svg></a></div> </div>")
        html.Append("</div>") 'end walletAddressField
        html.Append("<div class='walletAmznCardField'><div class='d-flex'><input type='text' id='txtWalletAmazonCard' name='txtWalletAmazonCard' class='form-control' value='" & wallet & "' readonly='readonly'/> <a href='javascript:void(0)' class='btn btn-primary amznCrdBtnRmv' onclick='walletToAmazonCardRmv(this)'>Change</a></div></div>")
        html.Append("</div></div>")
        html.Append("<div class='form-group row rowSeparatorTitle'><span>Settings</span></div>")
        html.Append("<div class='form-group row'><div class='col-sm-12 modCheckBoxesWrp' style='padding-top:0;'>")
        html.Append("   <div class='modCheckBox'><input type='checkbox' id='chkIntermediate' name='chkIntermediate' value='1' " & If(Common.ConvertBoolean(R("useIntermediate")), " checked='checked' ", "") & "'/><label for='chkIntermediate'>Special Transfer:</label></div>")
        html.Append("   <div class='modCheckBox'><input type='checkbox' id='chkReplenish' name='chkReplenish' value='1' " & If(Common.ConvertBoolean(R("autoReplinish")), " checked='checked' ", "") & "'/><label for='chkReplenish'>Auto Replenish:</label></div>")
        html.Append("</div></div>")
        html.Append("<div class='form-group row'>")
        html.Append("   <div class='col-sm-6'><div class='row'><Label Class='col-sm-6 col-form-label'>7-day Limit:</label><div class='col-sm-6'><input type='text' id='txtLimit7' name='txtLimit7' class='form-control' value='" & Math.Floor(Val(R("fiatLimit7day").ToString) * 100) / 100 & "'/></div></div></div>")
        html.Append("   <div class='col-sm-6'><div class='row'><Label Class='col-sm-6 col-form-label'>30-day Limit:</label><div class='col-sm-6'><input type='text' id='txtLimit30' name='txtLimit30' class='form-control' value='" & Math.Floor(Val(R("fiatLimit30day").ToString) * 100) / 100 & "'/></div></div></div>")
        html.Append("</div>")
        html.Append("<div class='form-group row'>")
        html.Append("   <div class='col-sm-6'><div class='row'><Label Class='col-sm-6 col-form-label'>Exchange Delay:</label><div class='col-sm-6'><input type='number' id='txtExchangeDelay' name='txtExchangeDelay' class='form-control' value='" & Val(R("exchangeDelay").ToString) & "'/></div></div></div>")
        html.Append("   <div class='col-sm-6'><div class='row'><Label Class='col-sm-6 col-form-label'>Exchange Splits:</label><div class='col-sm-6'><input type='number' id='txtExchangeSplit' name='txtExchangeSplit' class='form-control' value='" & Val(R("exchangeSplit").ToString) & "'/></div></div></div>")
        html.Append("</div>")

        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("<div class='col-lg-6 col-sm-12'>")

        html.Append("<div class='form-group row rowSeparatorTitle'><span>Bank Account</span></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Withdrawal:</label><div class='col-sm-9'><select id='cboWithdrawalExchange' name='cboWithdrawalExchange' onChange='profilesEditXtra();getProfileBankAccounts(""" & Request.Params("id") & """)' class='form-control'><option value=''>None</option>")
        html.Append("<option value='2' " & If(R("withdrawExchangeID").ToString = "2", " selected='selected' ", "") & ">Coinbase</Option>")
        html.Append("<option value='3' " & If(R("withdrawExchangeID").ToString = "3", " selected='selected' ", "") & ">SendWyre</Option>")
        html.Append("<option value='5' " & If(R("withdrawExchangeID").ToString = "5", " selected='selected' ", "") & ">SendWyre External</Option>")
        html.Append("</select></div></div>")
        Dim onChange As String = If(R("withdrawExchangeID").ToString = "5", " onChange='getProfileBankAccounts(""" & Request.Params("id") & """)' ", "")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Proxy:</label><div class='col-sm-9'><div class='input_extrabtn'><a href='javascript:void(0)' onclick='profTestProxy(this,""txtProxy"")' " & onChange & " data-icon=""<svg class='icon-exchange' style='height:14px;'><use xlink:href='/content/icons/icons.svg#icon-exchange'></use></svg>""><span><svg class='icon-exchange' style='height:14px;'><use xlink:href='/content/icons/icons.svg#icon-exchange'></use></svg>Test</span></a><input type='text' id='txtProxy' name='txtProxy' class='form-control' value='" & R("withdrawProxy").ToString & "' onkeyup='disableCboBank()' onChange='getProfileBankAccounts(""" & Request.Params("id") & """)' /></div> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>API Key:</label><div class='col-sm-9'><input type='text' id='txtAPIkey' name='txtAPIkey' class='form-control' value='" & R("withdrawapiKey").ToString & "' " & onChange & " onkeyup='disableCboBank()' /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Secret Key:</label><div class='col-sm-9'><input type='text' id='txtSecretKey' name='txtSecretKey' class='form-control' onkeyup='disableCboBank()' value='' " & onChange & " " & If(secretKey <> "", "placeholder='< hidden >'", "") & " /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Bank Account:</label><div class='col-sm-9'> <div class='d-flex'>")
        html.Append("<div class='input_extrabtn short'>")
        html.Append("   <a href='javascript:void(0)' class='bankAccountDetails mr-2'><svg class='icon-eye'><use xlink:href='/content/icons/icons.svg#icon-eye'></use></svg></a>")
        html.Append("   <select id='cboBank'" & IIf(banks.Contains(">none<") OrElse banks.Contains("couldn't"), " disabled='disabled' ", "") & " name='cboBank' class='form-control mr-1' onChange='showDescriptor()'>")
        html.Append(banks)
        html.Append("   </select>")
        html.Append("</div>")
        html.Append("<button id='btnAddBank' type='button' onclick='profileAddBank(this, " & R("id").ToString & ")' class='btn btn-primary d-none'>Add New</button></div> </div></div>")

        If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
            html.Append("<div class='form-group row rowSeparatorTitle'><span>QuickBooks</span></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Sales Company:</label><div class='col-sm-9'>   <div class='d-flex'><input type='text' id='txtSalesQB' name='txtSalesQB' class='form-control mr-1' value='" & R("accountingCompanySale").ToString & "' " & If(R("accountingCompanySale").ToString <> "", " readonly='readonly' ", "") & " data-tooltip='Once inside your Quickbooks account press CTRL + ALT + ?'/><button id='butPrivateToken' type='button' onclick='getQBURL(" & Request.Params("id") & ")' class='btn btn-primary'>" & If(R("accountingCompanySale").ToString <> "", "Refresh", "Get") & " Token</button></div>     </div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Sales Proxy:</label><div class='col-sm-9'><div class='input_extrabtn'><a href='javascript:void(0)' onclick='profTestProxy(this,""txtSalesQBproxy"")' data-icon=""<svg class='icon-exchange' style='height:14px;'><use xlink:href='/content/icons/icons.svg#icon-exchange'></use></svg>""><span><svg class='icon-exchange' style='height:14px;'><use xlink:href='/content/icons/icons.svg#icon-exchange'></use></svg>Test</span></a> <input type='text' id='txtSalesQBproxy' name='txtSalesQBproxy' class='form-control' value='" & R("accountingCompanySaleProxy").ToString & "'/></div> </div></div>")
        End If

        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow



        Dim html2 As New StringBuilder
        html2.Append("<div class='d-none profileAddBankForm'>")
        html2.Append("<div class='profileAddBankFormInr'>")

        'html2.Append("<div class='row gEditPopMainRow'>")
        'html2.Append("<div class='col-lg-6 col-sm-12'>")

        html2.Append("<div id='popupError' class='popupError' style='display:none'></div>")

        html2.Append("<div class='row'>")

        html2.Append("<div class='col col-lg-6'>")
        html2.Append("<h4>Beneficiary</h4>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Name:</label><div class='col-sm-9'><input type='text' id='txtWireName' name='txtWireName' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Company:</label><div class='col-sm-9'><input type='text' id='txtWireCompany' name='txtWireCompany' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Country:</label><div class='col-sm-9'><select id='cboWireCountry' name='cboWireCountry' class='form-control'>")
        html2.Append("<option value='US'>US</Option>")
        html2.Append("<option value='UA'>UA</Option>")
        html2.Append("<option value='EE'>EE</Option>")
        html2.Append("</select></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Address:</label><div class='col-sm-9'><input type='text' id='txtWireAddress' name='txtWireAddress' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Address 2:</label><div class='col-sm-9'><input type='text' id='txtWireAddress2' name='txtWireAddress2' class='form-control' value='' /></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>City:</label><div class='col-sm-9'><input type='text' id='txtWireCity' name='txtWireCity' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>EIN / TIN:</label><div class='col-sm-9'><input type='text' id='txtWireEIN' name='txtWireEIN' class='form-control' value='' data-tooltip='Look it up at eintaxid.com'/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Phone:</label><div class='col-sm-9'><input type='text' id='txtWirePhone' name='txtWirePhone' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Landline Phone:</label><div class='col-sm-9'><input type='text' id='txtWireLandPhone' name='txtWireLandPhone' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Email:</label><div class='col-sm-9'><input type='text' id='txtWireEmail' name='txtWireEmail' class='form-control' value=''/></div></div>")
        html2.Append("</div>") 'end lg-6

        'html.Append("</div>") 'end col-lg-6 col-sm-12
        'html.Append("<div class='col-lg-6 col-sm-12'>")

        html2.Append("<div class='col col-lg-6'>")
        html2.Append("<h4>Account</h4>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Type:</label><div class='col-sm-9'><select id='cboWireType' name='cboWireType' class='form-control'>")
        html2.Append("<option value='0'>Individual</Option>")
        html2.Append("<option value='1'>Corporate</Option>")
        html2.Append("</select></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Currency:</label><div class='col-sm-9'><select id='cboWireCurrency' name='cboWireCurrency' class='form-control'>")
        html2.Append("<option value=''>Choose one</Option>")
        html2.Append("<option value='EUR'>EUR</Option>")
        html2.Append("<option value='USD'>USD</Option>")
        html2.Append("</select></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>First Name:</label><div class='col-sm-9'><input type='text' id='txtWireFirst' name='txtWireFirst' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Last Name:</label><div class='col-sm-9'><input type='text' id='txtWireLast' name='txtWireLast' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Account #:</label><div class='col-sm-9'><input type='text' id='txtWireAccount' name='txtWireAccount' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Routing #:</label><div class='col-sm-9'><input type='text' id='txtWireRouting' name='txtWireRouting' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Swift #:</label><div class='col-sm-9'><input type='text' id='txtWireSwift' name='txtWireSwift' class='form-control' value=''/></div></div>")
        html2.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Account Type:</label><div class='col-sm-9'><select id='cboWireAccount' name='cboWireAccount' class='form-control'>")
        html2.Append("<option value='0'>Checking</Option>")
        html2.Append("<option value='1'>Saving</Option>")
        html2.Append("</select></div></div>")
        html2.Append("</div>") 'end lg-6

        html2.Append("</div>") 'end row

        'html2.Append("</div>") 'end col-lg-6 col-sm-12
        'html2.Append("</div>") 'end gEditPopMainRow

        html2.Append("</div>") 'end profileAddBankFormInr
        html2.Append("</div>") 'end profileAddBankForm



        Dim html3 As New StringBuilder
        html3.Append("<div class='d-none profileGiftCards'>")

        html3.Append("<div class='profileGiftCardsInr'>")
        html3.Append("<div class='cardsAvlb'><span>" & SessionBasket.BitPayGiftCards.Count & " Gift Cards Available</span></div>")

        html3.Append("<div class='row'>")
        For Each Card As BitPayCard In SessionBasket.BitPayGiftCards
            html3.Append("<div class='col col-12 col-sm-12 col-md-6'>")
            html3.Append("<div class='gcBox'>")
            html3.Append("<a href='http://" & Card.website & "' class='gclink' target='_blank'><img src='" & Card.icon & "' alt='" & Card.name & "'/>")
            html3.Append("  <span>")
            html3.Append("      <span class='gcname'>" & Card.name & "</span>")
            If Card.type = "fixed" Then
                html3.Append("  <span class='gcamount'>" & Join(Card.amount.Select(Function(x) "$" & x).ToArray, ", ") & "</span>")
            Else
                html3.Append("  <span class='gcamount'> $" & Card.minAmount & " - $" & Card.maxAmount & "</span>")
            End If
            html3.Append("</span>")
            html3.Append("</a>")
            html3.Append("<a class='gcmoreinfo' href='javascript:void(0)' onclick='gcMoreTgl(this)'>More Info</a>")
            html3.Append("</div>") 'end gcBox
            html3.Append("<span class='gcInstructions'>" & If(Card.redeemUrl <> "", "Redeem at: " & Card.redeemUrl, Card.redeemInstructions) & "</span>")
            html3.Append("</div>")
        Next
        html3.Append("</div>") 'end row

        html3.Append("</div>") 'end profileGiftCardsInr
        html3.Append("<div class='gcbackBg'><a href='javascript:void(0)' onclick='closeGiftCardsPopup()' class='btn btn-primary round btn-sm'>Close</a></div>")
        html3.Append("</div>") 'end profileGiftCards

        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & html2.ToString & html3.ToString & "<div class='profileBankAccWrp'></div></form><script>profilesEditXtra();</script>"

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
    Private Function SaveProfile(Id As Integer, Name As String, Description As String, AddressID As String, PublicAddressID As String, TypeID As String, ExchangeID As String, APIKey As String, SecretKey As String, withdrawBankID As String, withdrawProxy As String, Wallet As String, CoinCode As String, Limit7 As String, Limit30 As String, useIntermediate As String, autoReplinish As String, accountingCompanySale As String, accountingCompanySaleProxy As String, exchangeDelay As String, exchangeSplit As String) As Boolean
        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = Id = -1

        If TypeID <> "-1" AndAlso Page.RouteData.Values("type").ToString.ToLower = "income" Then
            TypeID = 1
            CoinCode = "USDC"
        End If

        If TypeID <> "-1" Then
            If String.IsNullOrEmpty(TypeID) Then errors.Add(New DataItem With {.ID = "cboType", .Value = "Type is required"})
            If String.IsNullOrEmpty(Name) Then errors.Add(New DataItem With {.ID = "txtName", .Value = "Payee Name is required"})
            If String.IsNullOrEmpty(AddressID) Then errors.Add(New DataItem With {.ID = "cboAddress", .Value = "Recipient is required"})
            If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
                If String.IsNullOrEmpty(PublicAddressID) Then errors.Add(New DataItem With {.ID = "cboPublicAddress", .Value = "Public Recipient is required"})
            End If
            If String.IsNullOrEmpty(CoinCode) Then errors.Add(New DataItem With {.ID = "cboCoin", .Value = "To Coin is required"})
            If Val(TypeID) <> 1 Then
                If Val(ExchangeID) <> 4 Then 'not movo
                    If ExchangeID <> "" Then
                        If String.IsNullOrEmpty(APIKey) Then errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = "Withdrawal API Key is required"})
                        If String.IsNullOrEmpty(SecretKey) AndAlso Id <= 0 Then errors.Add(New DataItem With {.ID = "txtSecretKey", .Value = "Withdrawal Secret Key is required"})
                    Else
                        If String.IsNullOrEmpty(APIKey) = False Then errors.Add(New DataItem With {.ID = "cboWithdrawalExchange", .Value = "Withdrawal Excahnge required or API Key must be blank"})
                        If String.IsNullOrEmpty(SecretKey) = False Then errors.Add(New DataItem With {.ID = "cboWithdrawalExchange", .Value = "Withdrawal Excahnge required or Secret Key must be blank"})
                    End If
                End If
            Else
                If ExchangeID <> "" Then errors.Add(New DataItem With {.ID = "cboWithdrawalExchange", .Value = "Withdrawal Excahnge is not applicable"})
                If String.IsNullOrEmpty(APIKey) = False Then errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = "Withdrawal API Key is not applicable"})
                If String.IsNullOrEmpty(SecretKey) = False Then errors.Add(New DataItem With {.ID = "txtSecretKey", .Value = "Withdrawal Secret Key is not applicable"})
            End If

            If Val(TypeID) = 4 Then 'wallet / bitpay
                If CoinCode.ToLower <> "btc" AndAlso CoinCode.ToLower <> "eth" Then errors.Add(New DataItem With {.ID = "cboCoin", .Value = "Only BTC or ETH allowed with Bitpay"})
            ElseIf Val(TypeID) = 5 Then 'wallet / withdrawal
                If CoinCode.ToLower <> "usdc" Then errors.Add(New DataItem With {.ID = "cboCoin", .Value = "Only USDC allowed with withdrawal"})
                If useIntermediate = "1" Then errors.Add(New DataItem With {.ID = "cboType", .Value = "Special Transfer is not available for this type"})
            End If

            If Val(TypeID) = 4 Then
                If Request.Form("txtWalletAmazonCard") <> "" AndAlso Request.Form("txtWalletAmazonCard").StartsWith("card:") Then
                    Wallet = Request.Form("txtWalletAmazonCard")
                Else
                    Wallet = ""
                End If
            ElseIf val(ExchangeID) = ExchangeService.Exchange.SendWyreExternal OrElse val(ExchangeID) = ExchangeService.Exchange.SendWyre Then
                Wallet = ""
            ElseIf (String.IsNullOrEmpty(Wallet) OrElse Wallet.Contains("...") = False) AndAlso TypeID <> "5" Then
                If String.IsNullOrEmpty(Wallet) Then
                    errors.Add(New DataItem With {.ID = "txtWallet", .Value = "Destination Wallet is required"})
                Else
                    If Wallet <> "123" AndAlso Common.isValidCoinAddress(CoinCode, Wallet) = False Then
                        errors.Add(New DataItem With {.ID = "txtWallet", .Value = "Destination Wallet is not valid"})
                    End If
                End If
            Else
                Wallet = ""
            End If
            If (useIntermediate <> "1" OrElse CoinCode.ToLower = "btc") AndAlso accountingCompanySale <> "" Then
                errors.Add(New DataItem With {.ID = "txtSalesQB", .Value = "Sales QB is available for Special Transfer with ETH based tokens"})
            End If
        End If


        If errors.Count = 0 Then
            If String.IsNullOrEmpty(SecretKey) = False Then
                Dim vault As New DataManager(Nothing) With {
                        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                If Id > 0 Then
                    Dim R As DataRow = SessionBasket.Profiles.Select("id = " & Id)(0)
                    Dim extKey As String = R("withdrawSecretKeyID").ToString
                    If String.IsNullOrEmpty(extKey) = False Then
                        vault.RemoveData(New StorageKey(extKey))
                    End If
                End If

                Dim temp As IStorageKey = vault.AddString(SecretKey)
                SecretKey = temp.EncodedKey
            End If

            Dim withdrawBankName As String = ""
            If withdrawBankID <> "" AndAlso withdrawBankID.Contains("~") Then
                Dim parts As String() = Split(withdrawBankID, "~")
                withdrawBankID = parts(0)
                withdrawBankName = parts(1)
            End If

            Dim params As List(Of SqlParameter)
            Dim DT As DataTable
            Dim addressChanged As Boolean = False

            If AddressID = "new" Then
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@company", Name))
                params.Add(New SqlParameter("@name", Name))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@type", 1))
                DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
                AddressID = DT.Rows(0).Item("id")
                SessionBasket.Addresses = Nothing
                addressChanged = True
            End If

            If PublicAddressID = "new" Then
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@company", Name))
                params.Add(New SqlParameter("@name", Name))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@type", 2))
                DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
                PublicAddressID = DT.Rows(0).Item("id")
                SessionBasket.Addresses = Nothing
                addressChanged = True
            End If

            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", Id))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@name", Name))
            params.Add(New SqlParameter("@description", Description))
            params.Add(New SqlParameter("@AddressID", Val(AddressID)))
            If Val(PublicAddressID) > 0 Then params.Add(New SqlParameter("@PublicAddressID", Val(PublicAddressID)))
            params.Add(New SqlParameter("@Type", TypeID))
            params.Add(New SqlParameter("@withdrawExchangeID", Val(ExchangeID)))
            params.Add(New SqlParameter("@withdrawAPIKey", APIKey))
            If String.IsNullOrEmpty(SecretKey) = False Then params.Add(New SqlParameter("@withdrawSecretKeyID", SecretKey))
            params.Add(New SqlParameter("@withdrawBankID", withdrawBankID))
            params.Add(New SqlParameter("@withdrawBankName", withdrawBankName))
            params.Add(New SqlParameter("@withdrawProxy", withdrawProxy))
            If String.IsNullOrEmpty(Wallet) = False Then params.Add(New SqlParameter("@destinationWallet", Wallet))
            If Page.RouteData.Values("type").ToString.ToLower = "income" Then
                If String.IsNullOrEmpty(Wallet) = False Then params.Add(New SqlParameter("@incomingWallet", Wallet))
            End If
            params.Add(New SqlParameter("@toCoinCode", CoinCode))
            params.Add(New SqlParameter("@fiatLimit7day", Limit7))
            params.Add(New SqlParameter("@fiatLimit30day", Limit30))
            params.Add(New SqlParameter("@exchangeDelay", exchangeDelay))
            params.Add(New SqlParameter("@exchangeSplit", exchangeSplit))
            If useIntermediate = "1" Then
                params.Add(New SqlParameter("@useIntermediate", 1))
            Else
                params.Add(New SqlParameter("@useIntermediate", 0))
            End If
            If autoReplinish = "1" Then
                params.Add(New SqlParameter("@autoReplinish", 1))
            Else
                params.Add(New SqlParameter("@autoReplinish", 0))
            End If
            params.Add(New SqlParameter("@accountingCompanySale", accountingCompanySale))
            params.Add(New SqlParameter("@accountingCompanySaleProxy", accountingCompanySaleProxy))

            dt = SessionBasket.Profiles
            Dim rows As DataRow() = DT.Select("id=" & Id)
            If rows.Count > 0 Then
                params.Add(New SqlParameter("@versionStamp", rows(0).Item("timeStamp")))
            Else
                params.Add(New SqlParameter("@versionStamp", DBNull.Value))
            End If

            DT = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)
            Id = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.Profiles = Nothing
            If addressChanged Then
                SessionBasket.Addresses = Nothing
                dtAddresses = SessionBasket.Addresses
            End If

            If TypeID > 0 Then 'not delete
                DT = SessionBasket.Profiles
                rows = DT.Select("id=" & Id)
                If rows.Count > 0 Then
                    Response.Write(BuildGridRow(rows(0), newRow))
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

    Function SaveActiveFlag(ID As Integer, Flag As Integer) As Boolean
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", ID))
        params.Add(New SqlParameter("@active", Flag))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))

        Dim DT As DataTable = SessionBasket.Profiles
        Dim rows As DataRow() = DT.Select("id=" & ID)
        If rows.Count > 0 Then
            params.Add(New SqlParameter("@versionStamp", rows(0).Item("timeStamp")))
        Else
            params.Add(New SqlParameter("@versionStamp", DBNull.Value))
        End If

        DT = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)
        SessionBasket.Profiles = Nothing

        Return True
    End Function

    Function GetQBToken() As Boolean
        Dim errors As New List(Of DataItem)

        If Request.Params("txtSalesQB").Replace(" ", "") <> "" Then
            Dim X As New QbOnline.QbMain
            Dim URL As String = X.GetLoginLinkUri(Request.Params("txtSalesQB").Replace(" ", ""), "")
            Response.Write(URL)
            Return True
        Else
            errors.Add(New DataItem With {.ID = "critical", .Value = "Company is required"})
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 300
            Return False
        End If
    End Function
End Class