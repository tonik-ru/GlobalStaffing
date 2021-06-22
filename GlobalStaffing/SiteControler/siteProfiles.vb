Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization



Public Class siteProfiles
    Public Shared Function Edit(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim id As String = ReqParams("id")
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)

        If id.StartsWith("vendor") Then
            res.Content = New StringContent(BuildEditPopupVendor(id.Replace("vendor", "")))
        ElseIf id.StartsWith("income") Then
            res.Content = New StringContent(BuildEditPopupIncome(id.Replace("income", "")))
        ElseIf id.StartsWith("bank") Then
            res.Content = New StringContent(BuildEditPopupBank(id))
        ElseIf id.StartsWith("wire") Then
            res.Content = New StringContent(BuildEditPopupBank(id))
        Else
            Throw New Exception("screeen mode is not resolved")
        End If

        Return res
    End Function
    Public Shared Function Remove(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Return Save(Request, True)
    End Function

    Private Shared Function GetBankAccountsString(ExchangeID As ExchangeService.Exchange, apiK As String, secretK As String, Proxy As String, ID As String, SelectedValue As String) As String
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
        'If ExchangeID = ExchangeService.Exchange.SendWyreExternal Then
        '    apiK = ID
        'End If
        If secretKey <> "" AndAlso apiK <> "" Then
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
        If list IsNot Nothing Then
            For Each a As DataItem In list
                output &= "<option value='" & a.ID & "~" & a.Value & "' " & If(SelectedValue = a.ID, "selected", "") & " data-description='" & a.Value2.Replace("'", """") & "'>" & a.Value & "</option>"
            Next
        End If
        Return output
    End Function
    Private Shared Function BuildEditPopupVendor(ID As String) As String
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim secretKey As String = ""
        Dim DT As DataTable = SessionBasket.Profiles
        Dim pRow As DataRow = Nothing
        Dim Profile As DestinationProfile = Nothing
        Dim newRow As Boolean = False

        If ID <> "-1" AndAlso ID <> "" Then
            pRow = DT.Select("id=" & ID)(0)
            secretKey = pRow("withdrawsecretKeyID").ToString
        ElseIf Val(ReqParams("clonefromid")) > 0 Then
            newRow = True
            pRow = DT.Select("id=" & ReqParams("clonefromid"))(0)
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
        If pRow Is Nothing Then
            pRow = DT.NewRow
            newRow = True
        End If
        Profile = New DestinationProfile(pRow)

        Dim html As New StringBuilder

        Dim wallet As String = ""
        Dim walletButton As String = ""
        Dim banks As String = ""
        Dim errors As String = ""

        Dim walletPlaceholder As String = LabelMgr.GetText(LabelMgr.eType.Label, "pWalletAddress")


        If Val(ReqParams("clonefromid")) > 0 AndAlso Len(Profile.toAddress) > 10 Then
            wallet = Profile.toAddress
        ElseIf Profile.Type = eDestinationProfileType.Withdraw Then  'wallet / withdraw
            wallet = "< " & LabelMgr.GetText(LabelMgr.eType.Label, "not applicable") & " >"
            walletButton = ""
        ElseIf Profile.Type = eDestinationProfileType.BitPay OrElse Profile.Type = eDestinationProfileType.BitRefill Then 'type 4 = wallet / bitpay
            wallet = ""
            walletPlaceholder = "< " & LabelMgr.GetText(LabelMgr.eType.Label, "pWalletBitpay") & " >"
            walletButton = ""
        ElseIf Len(Profile.toAddress) > 10 Then
            wallet = Left(Profile.toAddress, 5) & " ... " & Right(Profile.toAddress, 5)
            walletButton = "<button id='butPrivateToken' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Label, "Copy") & "' type='button' onclick='copyTextToClipboard(this,""" & Profile.toAddress & """)' class='btn btn-default'><svg class='icon-files'><use xlink:href='/content/icons/icons.svg#icon-files'></use></svg></button>"

            If newRow = False Then
                walletPlaceholder = "< " & LabelMgr.GetText(LabelMgr.eType.Label, "pWalletDynamic") & " >"
            ElseIf newRow = False Then
                walletPlaceholder = wallet
            End If

        End If



        Try
            banks = GetBankAccountsString(Profile.withdrawExchangeID, Profile.withdrawApiKey, secretKey, Profile.withdrawProxy, Profile.ID, If(Val(ReqParams("clonefromid")) > 0, "", Profile.withdrawBankID))
        Catch ex As Exception
            errors = ex.Message
        End Try

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='" & LabelMgr.GetText(LabelMgr.eType.Label, "Close") & "'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")


        html.Append("<div class='form-group row rowSeparatorTitle'><span>" & LabelMgr.GetText(LabelMgr.eType.Label, "Wallet") & "</span></div>")


        Dim coins As String = ""
        Dim aCoin As String = "Select a Coin"
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Coin") & ":</label><div class='col-sm-9'>
            <select id='cboCoin' name='cboCoin' class='form-control d-none' onchange='profilesEditXtra(this); profileNetworkGet(this)'><option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose one") & "</option>")
        For Each coin As GlobalStaffingCrypto.CryptoCoin In SessionBasket.CurrentVisitor.ActiveCustomer.PublicCoins
            html.Append("<option value='" & coin.CoinCode & "' " & If(Profile.toCoinCode = coin.CoinCode, " selected='selected' ", "") & ">" & coin.CoinCode & "</Option>")
            coins &= "<span class='gs_cm_item " & If(Profile.toCoinCode = coin.CoinCode, "active", "") & "' value='" & coin.CoinCode & "' " & If(Profile.toCoinCode = coin.CoinCode, " selected='selected' ", "") & "> <span class='p-r' style='top:-2px;'><img style='width:21px; height:21px;' src='/Content/icons/crypto/" & coin.CoinCode.ToLower & ".svg' /><span class='p-r ml-1' style='top:2px;'>" & coin.CoinCode & "</span></span> </span>"
            If Profile.toCoinCode = coin.CoinCode Then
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


        html.Append("<div class='form-group row d-none'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & ":</label><div class='col-sm-9'><select id='cboType' name='cboType' class='form-control' onchange='profilesEditXtra(this)' " & If(newRow = False, "  readonly", "") & ">")

        For Each type As KeyValuePair(Of Integer, String) In SessionBasket.ProfileTypes
            If type.Key = 5 OrElse type.Key = 2 Then
                Continue For
            End If
            html.Append("<option value='" & type.Key & "' " & If(Profile.Type = type.Key, " selected='selected' ", "") & ">" & type.Value & "</Option>")
        Next
        html.Append("")
        html.Append("</select></div></div>")



        html.Append("<div class='form-group row cboNetworkRow'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Network") & ":</label><div class='col-sm-9'>
                <select id='cboNetwork' name='cboNetwork' class='form-control d-none'>")
        If Profile.PreferredNetwork <> "" Then
            Dim N = SessionBasket.AvailableNetworks(Profile.toCoinCode).FirstOrDefault(Function(x) x.ID = Profile.PreferredNetwork)
            html.Append("<option value='" & N.ID & "' selected>" & N.Value & "</option>")
        End If
        html.Append("</select>")
        html.Append("       <div class='gsContextMenu tiny w100' onclick='gsContextMenu(this,event)' data-dropdown data-update='cboNetwork'>
                                <span></span>
                                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>")
        html.Append("           </div>
                            </div>")
        html.Append("</div></div>")




        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Wallet") & ":</label><div class='col-sm-9'>")
        html.Append("<div class='walletAddressField'>")
        html.Append("   <div class='d-flex'>")
        If walletButton <> "" Then
            html.Append("       <div class='input_extrabtn'>")
        End If

        html.Append("       " & If(walletButton.Trim <> "", "<a href='" & If(Profile.toCoinCode.ToLower = "btc", "https://www.blockchain.com/btc/address/", "https://etherscan.io/address/") & "" & Profile.toAddress & "' target='_blank'><svg class='icon-eye'><use xlink:href='/content/icons/icons.svg#icon-eye'></use></svg>" & LabelMgr.GetText(LabelMgr.eType.Label, "View") & "</a>", "") & "<input type='text' id='txtWallet' name='txtWallet' placeholder='" & walletPlaceholder & "' class='form-control" & If(walletButton <> "", " mr-1", "") & "' value='" & wallet & "' " & If(walletButton <> "", " readonly='readonly' ", "") & " data-lpignore='true'/>")
        If walletButton <> "" Then
            html.Append("       </div>") 'end input_extrabtn
        End If
        html.Append("       " & walletButton)
        html.Append("       <div class='gsContextMenu nkd tiny wa dib align-vt ml-1 " & If(newRow = False, "d-none", "") & "' onclick='gsContextMenu(this,event)' data-dropdown data-update='cboType' data-open-pos='right' data-keeplabel>
                                <span>" & LabelMgr.GetText(LabelMgr.eType.Label, "Change") & "</span>
                                <div Class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                    <span Class='gs_cm_item' value='1' onclick='wChange_extra()'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Wallet") & "</span>
                                    <span Class='gs_cm_item' value='1' onclick='wChange_extra(""dynamic"")'>" & LabelMgr.GetText(LabelMgr.eType.Label, "pWalletDynamic") & "</span>
                                    " & If(newRow, "<span class='gs_cm_item' value='4' onclick='wChange_extra(""bitpay"")'>" & LabelMgr.GetText(LabelMgr.eType.Label, "pWalletBitpay") & "</span>", "") & "
                                </div>
                            </div>")
        html.Append("   </div>") 'end d-flex
        html.Append("</div>") 'end walletAddressField
        html.Append("<input id='cboDynamicWallet' name='cboDynamicWallet' value='' class='d-none' />") 'using to recall dynamic wallet setting
        html.Append("</div></div>")


        Dim addr As String = ""
        Dim selAddr As String = ""
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & If(SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice, LabelMgr.GetText(LabelMgr.eType.Label, "Private") & " ", "") & LabelMgr.GetText(LabelMgr.eType.Label, "Recipient") & ":</label><div class='col-sm-9'>
            <select id='cboAddress' name='cboAddress' onChange='prefillName(this)' class='form-control d-none'>
            " & If(ID = "-1" AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.OutgoingAgreements = False, "<option value='new' selected>< " & LabelMgr.GetText(LabelMgr.eType.Label, "New") & " ></option>", ""))
        If ID = "-1" AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.OutgoingAgreements = False Then
            addr &= "<span class='gs_cm_item' value='new' selected='selected'>< " & LabelMgr.GetText(LabelMgr.eType.Label, "New") & " ></span>"
            selAddr = "< " & LabelMgr.GetText(LabelMgr.eType.Label, "New") & " >"
        End If
        For Each rowA As DataRow In SessionBasket.Addresses.Select("type=1")
            html.Append("<option value='" & rowA("id") & "' " & If(ID <> "-1" AndAlso Profile.addressID = rowA("id").ToString, " selected='selected' ", "") & ">" & rowA("Name") & "</Option>") '& If(rowA("type").ToString = "1", " (Private) ", "") & If(rowA("type").ToString = "2", " (public) ", "") & If(rowA("type").ToString = "3", " (Internal) ", "")
            addr &= "<span class='gs_cm_item " & If(ID <> "-1" AndAlso Profile.addressID = rowA("id").ToString, "active' ", "") & "' value='" & rowA("id") & "'  " & If(ID <> "-1" AndAlso Profile.addressID = rowA("id").ToString, " selected='selected' ", "") & " >" & rowA("Name") & "</span>"
            If ID <> "-1" AndAlso Profile.addressID = rowA("id").ToString Then
                selAddr = rowA("Name")
            End If
        Next
        html.Append("</select>")
        html.Append("       <div class='gsContextMenu tiny w100' onclick='gsContextMenu(this,event)' data-dropdown data-update='cboAddress'>
                                <span>" & selAddr & "</span>
                                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                    " & addr & "
                                </div>
                            </div>")
        html.Append("</div></div>")

        If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Public") & " " & LabelMgr.GetText(LabelMgr.eType.Label, "Recipient") & ":</label><div class='col-sm-9'><select id='cboPublicAddress' name='cboPublicAddress' onChange='prefillName(this)' class='form-control'><option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose one") & "</option>" & If(ID = "-1" AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.OutgoingAgreements = False, "<option value='new'>< " & LabelMgr.GetText(LabelMgr.eType.Label, "New") & " ></option>", ""))
            For Each rowA As DataRow In SessionBasket.Addresses.Select("type=2")
                html.Append("<Option value='" & rowA("id") & "' " & If(ID <> "-1" AndAlso Profile.publicAddressID = rowA("id").ToString, " selected='selected' ", "") & ">" & rowA("Name") & "</Option>") ' & If(rowA("type").ToString = "1", " (Private) ", "") & If(rowA("type").ToString = "2", " (public) ", "") & If(rowA("type").ToString = "3", " (Internal) ", "")
            Next
            html.Append("</select></div></div>")
        End If

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Name") & ":</label><div class='col-sm-9'><input type='text' id='txtName' name='txtName' class='form-control' value='" & Profile.Name & "'/></div></div>")

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Description") & ":</label><div class='col-sm-9'><input type='text' id='txtDescription' name='txtDescription' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "pOptional") & "' maxlength='255' class='form-control' value='" & Profile.Description & "'/></div></div>")



        html.Append("<div class='form-group row rowSeparatorTitle'><span>" & LabelMgr.GetText(LabelMgr.eType.Label, "Transfer Limits") & "</span></div>")
        html.Append("<div class='form-group row'>")
        html.Append("   <div class='col-sm-12'><div class='row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Limit") & ":</label><div class='col-sm-9'>")
        html.Append("<select id='cboLimitType' name='cboLimitType' class='d-none' onchange='profilesEditXtra(this)'>
                        <option value='0' " & If(Profile.fiatLimit30Day = 0 AndAlso Profile.fiatLimit7Day = 0, "selected", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "No Limit") & "</option>
                        <option value='1' " & If(Profile.fiatLimit30Day = 0 AndAlso Profile.fiatLimit7Day > 0, "selected", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Weekly") & "</option>
                        <option value='2' " & If(Profile.fiatLimit30Day > 0 AndAlso Profile.fiatLimit7Day = 0, "selected", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Monthly") & "</option></select>")
        html.Append("<div class='gsContextMenu nkd tiny wa dib align-vt' onclick='gsContextMenu(this,event)' data-dropdown data-update='cboLimitType'>
                        <span>" & LabelMgr.GetText(LabelMgr.eType.Label, "Monthly") & "</span>
                        <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                        <span class='gs_cm_item' value='0'>" & LabelMgr.GetText(LabelMgr.eType.Label, "No Limit") & "</span>
                        <span class='gs_cm_item' value='1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Weekly") & "</span>
                        <span class='gs_cm_item' value='2'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Monthly") & "</span>
                        </div>
                        </div>")
        html.Append("       <input type='text' id='txtLimit' name='txtLimit' class='form-control wa dib align-vt' data-format='currency' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "pLimitAmount") & "' value='" & Math.Floor(Math.Max(Profile.fiatLimit30Day, Profile.fiatLimit7Day) * 100) / 100 & "'/>")
        html.Append("   </div>")
        html.Append("   </div></div>")
        'html.Append("   <div class='col-sm-6'><div class='row'><Label Class='col-sm-6 col-form-label'>30-day Limit:</label><div class='col-sm-6'><input type='text' id='txtLimit30' name='txtLimit30' class='form-control' value='" & Math.Floor(Profile.fiatLimit30Day * 100) / 100 & "'/></div></div></div>")
        'html.Append("   <div class='col-sm-6'><div class='row'><Label Class='col-sm-6 col-form-label'>7-day Limit:</label><div class='col-sm-6'><input type='text' id='txtLimit7' name='txtLimit7' class='form-control' value='" & Math.Floor(Profile.fiatLimit7Day * 100) / 100 & "'/></div></div></div>")
        html.Append("</div>")


        html.Append("<div class='form-group row rowSeparatorTitle autpRepRow d-none'><span>" & LabelMgr.GetText(LabelMgr.eType.Label, "Settings") & "</span></div>")
        html.Append("<div class='form-group row rowSeparatorTitle'><span>" & LabelMgr.GetText(LabelMgr.eType.Label, "Transfer Privacy") & "</span></div>")
        html.Append("<div class='form-group row privacyTransfer'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Anonymous") & ": 
            <a href='javascript:void(0)' class='gridEdit-infoBtn' onclick=""overlayBoxInnerPopup('" & LabelMgr.GetText(LabelMgr.eType.Help, "profilePrivacyInfo") & "', '" & LabelMgr.GetText(LabelMgr.eType.Label, "Anonymous") & "', false)"" data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='/content/icons/icons.svg#icon-help-circled'></use></svg></a></label>
            <div class='col-sm-9'> 
                <select class='form-control' id='cboAnonymous' name='cboAnonymous' onchange='profilesEditXtra()'>
                    <option value='0' " & If(Profile.Anonymous = eAnonymousType.None, " selected ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Off") & "</option>
                    <option value='1' " & If(Profile.Anonymous = eAnonymousType.Exchange, " selected ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Exchange") & "</option>
                    <option value='2' " & If(Profile.Anonymous = eAnonymousType.Monero, " selected ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Monero") & "</option></select> 
            </div></div>")

        html.Append("<div class='form-group row privacyTransfer'>")
        html.Append("   <div class='col-sm-6'><div class='row'><Label Class='col-sm-6 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Split Transfers") & ":</label><div class='col-sm-6'> <input id='txtExchangeSplit' name='txtExchangeSplit' class='form-control' value='" & Profile.exchangeSplit & "'/> </div></div></div>")
        html.Append("   <div class='col-sm-6'><div class='row'><Label Class='col-sm-6 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Split Delay") & ":</label><div class='col-sm-6'> <input id='txtExchangeDelay' name='txtExchangeDelay' class='form-control' value='" & Profile.exchangeDelay.TotalSeconds & "'/> </div></div></div>")
        html.Append("</div>")


        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Return "<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "<div class='profileBankAccWrp'></div></form><script>profilesEditXtra();</script>"

    End Function
    Private Shared Function BuildEditPopupIncome(ID As String) As String
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim secretKey As String = ""
        Dim DT As DataTable = SessionBasket.Profiles
        Dim R As DataRow = Nothing
        If ID <> "-1" AndAlso ID <> "" Then
            R = DT.Select("id=" & ID)(0)
            secretKey = R("withdrawsecretKeyID").ToString
        ElseIf Val(ReqParams("clonefromid")) > 0 Then
            R = DT.Select("id=" & ReqParams("clonefromid"))(0)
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

        If Val(ReqParams("clonefromid")) > 0 AndAlso Len(R("destinationWallet").ToString) > 10 Then
            wallet = R("destinationWallet").ToString
        ElseIf R("type").ToString = "5" Then  'wallet / withdraw
            wallet = "< " & LabelMgr.GetText(LabelMgr.eType.Label, "not applicable") & " >"
            walletButton = " "
        ElseIf R("type").ToString = "4" Then 'type 4 = wallet / bitpay
            wallet = R("destinationWallet").ToString
            amazonCardCls = "amazonCard"
            If R("destinationWallet").ToString.StartsWith("card:") Then
                walletButton = ""
                amazonCardCls = "amazonCard aCrdActive"
            Else
                wallet = "< " & LabelMgr.GetText(LabelMgr.eType.Label, "not applicable") & " >"
                walletButton = " "
            End If
        ElseIf Len(R("destinationWallet").ToString) > 10 Then
            wallet = Left(R("destinationWallet").ToString, 5) & " ... " & Right(R("destinationWallet").ToString, 5)
            walletButton = "<button id='butPrivateToken' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Label, "Copy") & "' type='button' onclick='copyTextToClipboard(this,""" & R("destinationWallet").ToString & """)' class='btn btn-default'><svg class='icon-files'><use xlink:href='/content/icons/icons.svg#icon-files'></use></svg></button>"
        End If

        Dim catHTML As New StringBuilder
        catHTML.Append("<option value=''>-" & LabelMgr.GetText(LabelMgr.eType.Label, "none") & "-</option>")
        For Each row In SessionBasket.AddressCategories.Select("typeID=2", "name")
            catHTML.Append("<option value='" & row("id") & "' " & If(R("incomingCategoryID").ToString = row("id").ToString, " selected ", "") & ">" & row("name") & "</option>")
        Next

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='" & LabelMgr.GetText(LabelMgr.eType.Label, "Close") & "'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & If(SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice, LabelMgr.GetText(LabelMgr.eType.Label, "Private") & " ", "") & LabelMgr.GetText(LabelMgr.eType.Label, "Recipient") & ":</label><div class='col-sm-9'><select id='cboAddress' name='cboAddress' onChange='prefillName(this)' class='form-control'><option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose one") & "</option>")
        For Each rowA As DataRow In SessionBasket.Addresses.Select("type=1")
            html.Append("<option value='" & rowA("id") & "' " & If(ID <> "-1" AndAlso R("addressID").ToString = rowA("id").ToString, " selected='selected' ", "") & ">" & rowA("Name") & "</Option>") '& If(rowA("type").ToString = "1", " (Private) ", "") & If(rowA("type").ToString = "2", " (public) ", "") & If(rowA("type").ToString = "3", " (Internal) ", "")
        Next
        html.Append("</select></div></div>")
        If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Public") & " " & LabelMgr.GetText(LabelMgr.eType.Label, "Recipient") & ":</label><div class='col-sm-9'><select id='cboPublicAddress' name='cboPublicAddress' onChange='prefillName(this)' class='form-control'><option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose one") & "</option>")
            For Each rowA As DataRow In SessionBasket.Addresses.Select("type=2")
                html.Append("<option value='" & rowA("id") & "' " & If(ID <> "-1" AndAlso R("publicAddressID").ToString = rowA("id").ToString, " selected='selected' ", "") & ">" & rowA("Name") & "</Option>") ' & If(rowA("type").ToString = "1", " (Private) ", "") & If(rowA("type").ToString = "2", " (public) ", "") & If(rowA("type").ToString = "3", " (Internal) ", "")
            Next
            html.Append("</select></div></div>")
        End If
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Payee Name") & ":</label><div class='col-sm-9'><input type='text' id='txtName' name='txtName' class='form-control' value='" & R("name").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Description") & ":</label><div class='col-sm-9'><input type='text' id='txtDescription' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "pOptional") & "' name='txtDescription' maxlength='255' class='form-control' value='" & R("description").ToString & "'/></div></div>")

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Wallet") & ":</label><div class='col-sm-9'>")
        html.Append("<div class='walletAddressField'>")
        html.Append("   <div class='d-flex'><div class='input_extrabtn'>" & If(walletButton.Trim <> "", "<a href='" & If(R("toCoinCode").ToString.ToLower = "btc", "https://www.blockchain.com/btc/address/", "https://etherscan.io/address/") & "" & R("destinationWallet").ToString & "' target='_blank'><svg class='icon-eye'><use xlink:href='/content/icons/icons.svg#icon-eye'></use></svg>" & LabelMgr.GetText(LabelMgr.eType.Label, "View") & "</a>", "") & "<input type='text' id='txtWallet' name='txtWallet' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "pWalletAddress") & "' class='form-control" & If(walletButton <> "", " mr-1", "") & "' value='" & wallet & "' " & If(walletButton <> "", " readonly='readonly' ", "") & "/></div>" & walletButton & "</div>")
        html.Append("</div>") 'end walletAddressField
        html.Append("</div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Category") & ":</label><div class='col-sm-9'><select id='cboCategory' name='cboCategory' class='form-control' onChange='checkNewCat(this)'>" & catHTML.ToString & "</select></div></div>")

        html.Append("</div>") 'end col-lg-12 col-sm-12

        html.Append("</div>") 'end gEditPopMainRow




        Return "<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "<div class='profileBankAccWrp'></div></form><script>profilesEditXtra();</script>"

    End Function
    Private Shared Function BuildEditPopupBank(ID As String) As String
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim screenMode As String = ""
        Dim secretKey As String = ""
        Dim DT As DataTable = SessionBasket.Profiles
        Dim pRow As DataRow = Nothing
        Dim Profile As DestinationProfile = Nothing
        Dim newRow As Boolean = False

        If ID.StartsWith("bank") Then
            screenMode = "bank"
        ElseIf ID.StartsWith("wire") Then
            screenMode = "wire"
        End If
        ID = ID.Replace(screenMode, "")

        If ID <> "-1" AndAlso ID <> "" Then
            pRow = DT.Select("id=" & ID)(0)
            secretKey = pRow("withdrawsecretKeyID").ToString
        ElseIf Val(ReqParams("clonefromid")) > 0 Then
            pRow = DT.Select("id=" & ReqParams("clonefromid"))(0)
            newRow = True
        End If
        If pRow Is Nothing Then
            pRow = DT.NewRow
            newRow = True
        End If
        Profile = New DestinationProfile(pRow)


        Dim html As New StringBuilder

        Dim wallet As String = ""
        Dim walletButton As String = ""
        Dim errors As String = ""
        Dim amazonCardCls As String = ""

        If Val(ReqParams("clonefromid")) > 0 AndAlso Len(Profile.toAddress) > 10 Then
            wallet = Profile.toAddress
        ElseIf Profile.Type = eDestinationProfileType.Withdraw Then  'wallet / withdraw
            wallet = "< " & LabelMgr.GetText(LabelMgr.eType.Label, "not applicable") & " >"
            walletButton = " "
        ElseIf Profile.Type = eDestinationProfileType.BitPay OrElse Profile.Type = eDestinationProfileType.BitRefill Then 'type 4 = wallet / bitpay
            amazonCardCls = "amazonCard"
            If Profile.toAddress.StartsWith("card:") Then
                walletButton = ""
                amazonCardCls = "amazonCard aCrdActive"
            Else
                wallet = "< " & LabelMgr.GetText(LabelMgr.eType.Label, "not applicable") & " >"
                walletButton = " "
            End If
        ElseIf Len(Profile.toAddress) > 10 Then
            wallet = Left(Profile.toAddress, 5) & " ... " & Right(Profile.toAddress, 5)
            walletButton = "<button id='butPrivateToken' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Label, "Copy") & "' type='button' onclick='copyTextToClipboard(this,""" & Profile.toAddress & """)' class='btn btn-default'><svg class='icon-files'><use xlink:href='/content/icons/icons.svg#icon-files'></use></svg></button>"
        End If

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='" & LabelMgr.GetText(LabelMgr.eType.Label, "Close") & "'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")
        Dim rows As DataRow()


        html.Append("<div class='form-group row rowSeparatorTitle'><span>" & LabelMgr.GetText(LabelMgr.eType.Label, "Bank Account") & "</span></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "App") & ":</label><div class='col-sm-9'><select id='cboWithdrawApp' name='cboWithdrawApp' class='form-control' onchange='populateCoins()'><option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "none") & "</option>")
        Dim availCoins As String
        If screenMode = "wire" Then
            availCoins = "USDC"
            rows = SessionBasket.Apps.Select("exchangeID in (3)")
            For Each aR As DataRow In rows
                html.Append("<option value='" & aR("id") & "' " & If(Profile.withdrawAppID = aR("id"), " selected='selected' ", "") & " data-coin='" & availCoins & "'>" & aR("name") & If(Profile.BankSettings IsNot Nothing, " (" & Profile.BankSettings.AccountNumber & ")", "") & "</Option>")
            Next
        Else
            availCoins = ""

            rows = SessionBasket.Apps.Select("(exchangeID > 0 and isnull(bankID,'') <> '') or exchangeID in (1,7)")
            For Each aR As DataRow In rows
                If Val(aR("exchangeID")) = eExchangeType.BinanceJE Then
                    availCoins = "EUR,GBP"
                ElseIf Val(aR("exchangeID")) = eExchangeType.Binance Then
                    availCoins = "USDC,EUR,UAH,GBP"
                Else
                    availCoins = "USDC,EUR"
                End If
                html.Append("<option value='" & aR("id") & "' " & If(Profile.withdrawAppID = aR("id"), " selected='selected' ", "") & " data-coin='" & availCoins & "'>" & aR("name") & If(aR("bankName").ToString <> "", " (" & aR("bankName").ToString & ")", "") & "</Option>")
            Next
        End If
        html.Append("</select></div></div>")


        html.Append("<div class='form-group row rowSeparatorTitle'><span>" & LabelMgr.GetText(LabelMgr.eType.Label, "Wallet") & "</span></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & If(SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice, LabelMgr.GetText(LabelMgr.eType.Label, "Private") & " ", "") & LabelMgr.GetText(LabelMgr.eType.Label, "Recipient") & ":</label><div class='col-sm-9'><select id='cboAddress' name='cboAddress' onChange='prefillName(this)' class='form-control'><option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose one") & "</option>" & If(ID = "-1" AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.OutgoingAgreements = False AndAlso screenMode <> "wire", "<option value='new'>< " & LabelMgr.GetText(LabelMgr.eType.Label, "New") & " ></option>", ""))
        If screenMode = "wire" Then
            rows = SessionBasket.Addresses.Select("type=1 and bankAccountNum <> ''")
        Else
            rows = SessionBasket.Addresses.Select("type=1")
        End If
        For Each rowA As DataRow In rows
            html.Append("<option value='" & rowA("id") & "' " & If(ID <> "-1" AndAlso Profile.addressID = rowA("id").ToString, " selected='selected' ", "") & ">" & rowA("Name") & "</Option>") '& If(rowA("type").ToString = "1", " (Private) ", "") & If(rowA("type").ToString = "2", " (public) ", "") & If(rowA("type").ToString = "3", " (Internal) ", "")
        Next
        html.Append("</select></div></div>")
        If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Public") & " " & LabelMgr.GetText(LabelMgr.eType.Label, "Recipient") & ":</label><div class='col-sm-9'><select id='cboPublicAddress' name='cboPublicAddress' onChange='prefillName(this)' class='form-control'><option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose one") & "</option>" & If(ID = "-1" AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.OutgoingAgreements = False, "<option value='new'>< " & LabelMgr.GetText(LabelMgr.eType.Label, "New") & " ></option>", ""))
            For Each rowA As DataRow In SessionBasket.Addresses.Select("type=2")
                html.Append("<Option value='" & rowA("id") & "' " & If(ID <> "-1" AndAlso Profile.publicAddressID = rowA("id"), " selected='selected' ", "") & ">" & rowA("Name") & "</Option>") ' & If(rowA("type").ToString = "1", " (Private) ", "") & If(rowA("type").ToString = "2", " (public) ", "") & If(rowA("type").ToString = "3", " (Internal) ", "")
            Next
            html.Append("</select></div></div>")
        End If
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Name") & ":</label><div class='col-sm-9'><input type='text' id='txtName' name='txtName' class='form-control' value='" & Profile.Name & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Description") & ":</label><div class='col-sm-9'><input type='text' id='txtDescription' name='txtDescription' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "pOptional") & "' maxlength='255' class='form-control' value='" & Profile.Description & "'/></div></div>")
        html.Append("<input type='hidden' id='cboType' name='cboType' value='" & SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = 5).Key & "'/>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>To Coin:</label><div class='col-sm-9'><select id='cboCoin' name='cboCoin' class='form-control'><option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose one") & "</option>")
        If availCoins <> "" Then
            For Each coin As String In Split(availCoins, ",")
                html.Append("<option value='" & coin & "' " & If(Profile.toCoinCode = coin, " selected='selected' ", "") & ">" & coin & "</Option>")
            Next
        End If
        html.Append("</select></div></div>")

        html.Append("<div class='form-group row rowSeparatorTitle'><span>" & LabelMgr.GetText(LabelMgr.eType.Label, "Settings") & "</span></div>")
        html.Append("<div class='form-group row privacyTransfer'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Anonymous") & ": 
            <a href='javascript:void(0)' class='gridEdit-infoBtn' onclick=""overlayBoxInnerPopup('" & LabelMgr.GetText(LabelMgr.eType.Help, "profilePrivacyInfo") & "', '" & LabelMgr.GetText(LabelMgr.eType.Label, "Anonymous") & "', false)"" data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='/content/icons/icons.svg#icon-help-circled'></use></svg></a></label>
            <div class='col-sm-9'> 
                <select class='form-control' id='cboAnonymous' name='cboAnonymous'>
                    <option value='0' " & If(Profile.Anonymous = eAnonymousType.None, " selected ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Off") & "</option>
                    <option value='1' " & If(Profile.Anonymous = eAnonymousType.Exchange, " selected ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Exchange") & "</option>
                    <option value='2' " & If(Profile.Anonymous = eAnonymousType.Monero, " selected ", "") & ">" & LabelMgr.GetText(LabelMgr.eType.Label, "Monero") & "</option></select> 
            </div></div>")

        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("<div class='col-lg-12 col-sm-12'>")



        If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
            Dim proxyDD As New StringBuilder
            proxyDD.Append("<select id='cboProxy' name='cboProxy' class='form-control'><option value='-1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Default") & "</option>")
            For Each pR As DataRow In SessionBasket.ProxyZones(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Select("proxyZoneId <> 1")
                If Profile.accountingCompanySaleProxyID = pR("id") Then
                    proxyDD.Append("<option selected value='" & pR("id") & "'>" & pR("name") & "</option>")
                Else
                    proxyDD.Append("<option value='" & pR("id") & "'>" & pR("name") & "</option>")
                End If
            Next
            proxyDD.Append("</select>")

            html.Append("<div class='form-group row rowSeparatorTitle'><span>" & LabelMgr.GetText(LabelMgr.eType.Label, "QuickBooks") & "</span></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Sales Company") & ":</label><div class='col-sm-9'>   <div class='d-flex'><input type='text' id='txtSalesQB' name='txtSalesQB' class='form-control mr-1' value='" & Profile.accountingCompanySale & "' " & If(Profile.accountingCompanySale <> "", " readonly='readonly' ", "") & " data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Help, "qbCompanyInfo") & "'/><button id='butPrivateToken' type='button' onclick='getQBURL(" & ReqParams("id") & ")' class='btn btn-primary'>" & If(Profile.accountingCompanySale <> "", LabelMgr.GetText(LabelMgr.eType.Label, "Refresh Token"), LabelMgr.GetText(LabelMgr.eType.Label, "Get Token")) & "</button></div>     </div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Sales Proxy") & ":</label><div class='col-sm-9'><div class='input_extrabtn'><a href='javascript:void(0)' class='mr-2' onclick='profTestProxy(this,""cboProxy"")' data-icon=""<svg class='icon-exchange' style='height:14px;'><use xlink:href='/content/icons/icons.svg#icon-exchange'></use></svg>""><span><svg class='icon-exchange' style='height:14px;'><use xlink:href='/content/icons/icons.svg#icon-exchange'></use></svg>" & LabelMgr.GetText(LabelMgr.eType.Label, "Test") & "</span></a> " & proxyDD.ToString & "</div> </div></div>")
        End If

        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow







        Dim html3 As New StringBuilder
        html3.Append("<div class='d-none profileGiftCards'>")

        html3.Append("<div class='profileGiftCardsInr'>")
        html3.Append("<div class='cardsAvlb'><span>" & SessionBasket.GiftCards.Count & " " & LabelMgr.GetText(LabelMgr.eType.Label, "Gift Cards Available") & "</span></div>")

        html3.Append("<div class='row'>")
        For Each Card As GiftCard In SessionBasket.GiftCards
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
        html3.Append("<div class='gcbackBg'><a href='javascript:void(0)' onclick='closeGiftCardsPopup()' class='btn btn-primary round btn-sm'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Close") & "</a></div>")
        html3.Append("</div>") 'end profileGiftCards

        Return "<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & html3.ToString & "<div class='profileBankAccWrp'></div></form>"
    End Function
    Public Shared Function BuildGridRow(screenMode As String, R As DataRow, IncludeRow As Boolean) As String

        Dim address As String = ""

        Dim isMobile = Web.HttpContext.Current.Request.Browser.IsMobileDevice

        If R("addressID").ToString <> "" Then
            Dim rows As DataRow() = SessionBasket.Addresses.Select("id=" & R("addressID"))
            If rows.Count > 0 Then
                Dim ar As DataRow = rows(0)
                Dim tag As String = ""
                If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
                    tag = " (private)"
                End If
                If isMobile Then
                    address = "<span><span style='font-size:12px;'><strong class='d-block'>" & ar.Item("name") & tag & ":</strong>" & ar.Item("company").ToString & "<br/>" & ar.Item("address1").ToString & "<br/>" & ar.Item("city").ToString & "</span></span>"
                Else
                    address = "<span class='recipientTooltip' data-tooltip=""<span style='font-size:12px;'><strong class='d-block'>" & ar.Item("name") & tag & ":</strong>" & ar.Item("company").ToString & "<br/>" & ar.Item("address1").ToString & "<br/>" & ar.Item("city").ToString & "</span>"">" & If(tag <> "", LabelMgr.GetText(LabelMgr.eType.Label, "Private"), LabelMgr.GetText(LabelMgr.eType.Label, "Recipient")) & "</span>"
                End If
            End If
        End If
        If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
            If R("publicAddressID").ToString <> "" Then
                Dim rows As DataRow() = SessionBasket.Addresses.Select("id=" & R("publicAddressID"))
                If rows.Count > 0 Then
                    Dim ar As DataRow = rows(0)
                    If isMobile Then
                        address &= "<span><span style='font-size:12px;'><strong class='d-block'>" & ar.Item("name") & " (" & LabelMgr.GetText(LabelMgr.eType.Label, "Public") & "):</strong>" & ar.Item("company").ToString & "<br/>" & ar.Item("address1").ToString & "<br/>" & ar.Item("city").ToString & "</span></span>"
                    Else
                        address &= "<span class='recipientTooltip' data-tooltip=""<span style='font-size:12px;'><strong class='d-block'>" & ar.Item("name") & " (" & LabelMgr.GetText(LabelMgr.eType.Label, "Public") & "):</strong>" & ar.Item("company").ToString & "<br/>" & ar.Item("address1").ToString & "<br/>" & ar.Item("city").ToString & "</span>"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Public") & "</span>"
                    End If
                End If
            End If
        End If


        Dim limit As String
        If Val(R("fiatLimit7day").ToString) > 0 Then
            limit = LabelMgr.GetText(LabelMgr.eType.Label, "7day") & ": " & FormatCurrency(Val(R("fiatLimit7day").ToString))
        ElseIf Val(R("fiatLimit30day").ToString) > 0 Then
            limit = LabelMgr.GetText(LabelMgr.eType.Label, "30day") & ": " & FormatCurrency(Val(R("fiatLimit30day").ToString))
        Else
            limit = LabelMgr.GetText(LabelMgr.eType.Label, "no limit")
        End If

        Dim bank As String = CType(Val(R("withdrawExchangeID").ToString), ExchangeService.Exchange).ToString
        If bank <> "" Then
            bank &= "<br/>" & R("withdrawBankName").ToString
        End If
        Dim edithWidth As String = ""
        Dim payButtonText As String = ""
        Dim payButtonTip As String = ""
        Dim payButtonURL As String = ""
        If screenMode = "vendor" Then
            edithWidth = 600
            payButtonText = LabelMgr.GetText(LabelMgr.eType.Label, "Pay")
            payButtonTip = LabelMgr.GetText(LabelMgr.eType.Label, "Pay a Bill")
            payButtonURL = "/Pay/Bill?pid="
        ElseIf screenMode = "income" Then
            edithWidth = 600
            payButtonText = ""
            payButtonTip = ""
        ElseIf screenMode = "bank" Then
            edithWidth = 600
            payButtonText = LabelMgr.GetText(LabelMgr.eType.Label, "Withdraw")
            payButtonTip = ""
            payButtonURL = "/Pay/Withdraw?pid="
        ElseIf screenMode = "wire" Then
            edithWidth = 600
            payButtonText = LabelMgr.GetText(LabelMgr.eType.Label, "Wire")
            payButtonTip = ""
            payButtonURL = "/Pay/Wire?pid="
        End If

        Dim name As String = R("name").ToString
        If R("destinationWallet").ToString <> "" Then
            name &= " (" & Right(R("destinationWallet").ToString, 4) & ")"
        End If

        Dim Activity As String = ""
        If R("lastTransaction").ToString <> "" Then
            Activity = FormatCurrency(Val(R("lastAmount"))) & "<br/>" & Common.DateText(CDate(R("lastTransaction")), 0)
        End If

        '            If(screenMode = "vendor", "                <td class='d-none d-lg-table-cell'>" & types.FirstOrDefault(Function(x) x.Key = R("type")).Value.Replace("/", "<br/>") & If(R("destinationWallet").ToString.StartsWith("card:"), "<br/>" & R("destinationWallet").ToString, "") & "</td>", "") &

        Dim anonymous As String = ""
        Select Case Common.ConvertInteger(R("AnonymousType"))
            Case eAnonymousType.Exchange
                anonymous = "<svg class='icon-carnival-mask-black-rounded-shape svg-18 mr-2' style='-webkit-text-stroke-width: 30px;-webkit-text-stroke-color: black;stroke: black;stroke-width: 30px; fill:white;-webkit-text-fill-color: white;' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Label, "Anonymous Transfer (Semi)") & "'><use xlink:href='/content/icons/icons.svg#icon-carnival-mask-black-rounded-shape'></use></svg>"
            Case eAnonymousType.Monero
                anonymous = "<svg class='icon-carnival-mask-black-rounded-shape svg-18 mr-2' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Label, "Anonymous Transfer (Full)") & "'><use xlink:href='/content/icons/icons.svg#icon-carnival-mask-black-rounded-shape'></use></svg>"
        End Select

        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow " & If(Common.ConvertBoolean(R("active")), "", "deactive") & """ onclick=""gridToggleRow(this)"">", "") &
            "                <td>" & name & "</td>" &
            "                <td class='d-none d-lg-table-cell'>" & address & "</td>" &
            "                <td class='d-none d-lg-table-cell'>" & Left(R("description").ToString, 20) & If(Len(R("description").ToString) > 20, "...", "") & "</td>" &
            If(screenMode = "vendor", "                <td Class=""text-center d-none d-lg-table-cell"">" & R("toCoinCode").ToString & "</td>", "") &
            If(screenMode = "vendor", "                <td class='d-none d-lg-table-cell nowrap'>" & limit & "</td>", "") &
            If(screenMode = "bank" OrElse screenMode = "wire", "                <td Class=""text-center d-none d-lg-table-cell"">" & bank.ToString & "</td>", "") &
            "                <td class='d-none d-lg-table-cell'>" & Activity & "</td>" &
            "                <td style='display:none'>" & R("destinationWallet").ToString & "</td>" &
            If(Common.ConvertBoolean(R("locked")) = False,
            "                <td Class=""action wBtn"">" &
            "                   <div class='d-flex'>" &
            anonymous & If(payButtonText <> "", "<a href = """ & payButtonURL & R("id") & """ class='btn btn-xs btn-primary profile_PayBill' data-tooltip='" & payButtonTip & "'>" & payButtonText & "</a>", "") &
            "<div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                    <span class='gs_cm_title'>ID: " & R("id") & "</span>
                    <a href=""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditRow(this, '" & screenMode & R("id") & "', 0, " & edithWidth & ")"" data-load=""profilesEditXtra()"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Edit") & "</a>
                    <a href=""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditRow(this, '" & screenMode & "-1'," & R("id") & ", " & edithWidth & ", '', 'Add New')"" data-load=""profilesEditXtra()"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Clone") & "</a>
                    <a href=""javascript:void(0)""  class='gs_cm_item' onclick=""changeActive(this, 'p', '" & screenMode & R("id") & "'," & If(Common.ConvertBoolean(R("active")), "0", "1") & ")"">" & If(Common.ConvertBoolean(R("active")), LabelMgr.GetText(LabelMgr.eType.Label, "Deactivate"), LabelMgr.GetText(LabelMgr.eType.Label, "Activate")) & "</a>
                    <a href=""javascript:void(0)"" class='gs_cm_item text-danger' data-name='" & name & "' onclick=""gridRowRemove(this, '" & screenMode & R("id") & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Remove") & "</a>" &
                    If(R("destinationWallet").ToString <> "" AndAlso R("destinationWallet").ToString.StartsWith("card") = False, "<hr> <a href = 'https://etherscan.io/address/" & R("destinationWallet").ToString & "' class='gs_cm_item' target='_blank'>" & LabelMgr.GetText(LabelMgr.eType.Label, "View blockchain") & "</a>", "") &
            "   </div>" &
            "</div>" & 'end gsContextMenu
            "</div>" &
            "</td>", "<td></td>") &
            If(IncludeRow, "</tr>", "")

    End Function
    Public Shared Function Save(Request As HttpRequestMessage, Delete As Boolean) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params


        Dim screenMode As String,
            Id As String = ReqParams("id"),
            Name As String = ReqParams("txtName"),
            Description As String = ReqParams("txtDescription"),
            AddressID As String = ReqParams("cboAddress"),
            PublicAddressID As String = ReqParams("cboPublicAddress"),
            TypeID As eDestinationProfileType = Val(ReqParams("cboType")),
            withdrawAppID As String = ReqParams("cboWithdrawApp"),
            Wallet As String = ReqParams("txtWallet"),
            CoinCode As String = ReqParams("cboCoin"),
            Limit7 As String = If(ReqParams("cboLimitType") = "1", ReqParams("txtLimit"), ""),
            Limit30 As String = If(ReqParams("cboLimitType") = "2", ReqParams("txtLimit"), ""),
            Anonymous As eAnonymousType = Val(ReqParams("cboAnonymous")),
            accountingCompanySale As String = ReqParams("txtSalesQB"),
            accountingCompanySaleProxyID As String = ReqParams("cboProxy"),
            exchangeDelay As String = ReqParams("txtExchangeDelay"),
            exchangeSplit As String = ReqParams("txtExchangeSplit"),
            incomingCategoryID As String = ReqParams("cboCategory"),
            network As String = ReqParams("cboNetwork")

        If Id.StartsWith("vendor") Then
            Id = Id.Replace("vendor", "")
            screenMode = "vendor"
        ElseIf Id.StartsWith("income") Then
            Id = Id.Replace("income", "")
            screenMode = "income"
        ElseIf Id.StartsWith("bank") Then
            Id = Id.Replace("bank", "")
            screenMode = "bank"
        ElseIf Id.StartsWith("wire") Then
            Id = Id.Replace("wire", "")
            screenMode = "wire"
        Else
            Throw New Exception("screeen mode is not resolved")
        End If


        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = Id = -1

        If TypeID <> "-1" AndAlso screenMode = "income" Then
            TypeID = 1
            CoinCode = SessionBasket.CurrentVisitor.ActiveCustomer.coinCode
        End If

        If TypeID <> "-1" AndAlso Not Delete Then
            If String.IsNullOrEmpty(TypeID) Then errors.Add(New DataItem With {.ID = "cboType", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "typeRquired")})
            If String.IsNullOrEmpty(Name) Then
                errors.Add(New DataItem With {.ID = "txtName", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "payeeRequired")})
            ElseIf Len(Name) < 2 Then
                errors.Add(New DataItem With {.ID = "txtName", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "payeeInvalid")})
            End If
            If String.IsNullOrEmpty(AddressID) Then errors.Add(New DataItem With {.ID = "cboAddress", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "recipientREquired")})
            If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
                If String.IsNullOrEmpty(PublicAddressID) Then errors.Add(New DataItem With {.ID = "cboPublicAddress", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "recipient2Required")})
            End If
            If String.IsNullOrEmpty(CoinCode) Then errors.Add(New DataItem With {.ID = "cboCoin", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "coinRequired2")})
            If screenMode = "bank" AndAlso Val(withdrawAppID) = 0 Then errors.Add(New DataItem With {.ID = "cboWithdrawApp", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "bankRequired2")})
            'If Val(TypeID) <> 1 Then
            '    If Val(ExchangeID) <> 4 Then 'not movo
            '        If ExchangeID <> "" Then
            '            If String.IsNullOrEmpty(APIKey) Then errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = "Withdrawal API Key is required"})
            '            If String.IsNullOrEmpty(SecretKey) AndAlso Id <= 0 Then errors.Add(New DataItem With {.ID = "txtSecretKey", .Value = "Withdrawal Secret Key is required"})
            '        Else
            '            If String.IsNullOrEmpty(APIKey) = False Then errors.Add(New DataItem With {.ID = "cboWithdrawalExchange", .Value = "Withdrawal Excahnge required or API Key must be blank"})
            '            If String.IsNullOrEmpty(SecretKey) = False Then errors.Add(New DataItem With {.ID = "cboWithdrawalExchange", .Value = "Withdrawal Excahnge required or Secret Key must be blank"})
            '        End If
            '    End If
            'Else
            '    If ExchangeID <> "" Then errors.Add(New DataItem With {.ID = "cboWithdrawalExchange", .Value = "Withdrawal Excahnge is not applicable"})
            '    If String.IsNullOrEmpty(APIKey) = False Then errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = "Withdrawal API Key is not applicable"})
            '    If String.IsNullOrEmpty(SecretKey) = False Then errors.Add(New DataItem With {.ID = "txtSecretKey", .Value = "Withdrawal Secret Key is not applicable"})
            'End If

            Dim withdrawApp As DataRow = Nothing
            Dim exchangeID As eExchangeType = eExchangeType.None

            If Val(withdrawAppID) > 0 Then
                withdrawApp = SessionBasket.Apps.Select("id = " & withdrawAppID)(0)
                exchangeID = withdrawApp("exchangeID")
            End If

            If TypeID = eDestinationProfileType.Withdraw Then 'wallet / withdrawal
                If exchangeID = eExchangeType.BinanceJE OrElse exchangeID = eExchangeType.Binance Then
                    Select Case CoinCode.ToLower
                        Case "eur", "gbp", "uah"
                            'good to go
                        Case Else
                            errors.Add(New DataItem With {.ID = "cboCoin", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "invalidFiat")})
                    End Select
                Else
                    If CoinCode.ToLower <> "usdc" Then errors.Add(New DataItem With {.ID = "cboCoin", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "invalidCoin")})
                End If
                If Anonymous > eAnonymousType.None Then
                    'switch to binance route
                    TypeID = eDestinationProfileType.Exchange
                End If
            End If
            'If Val(TypeID) = 4 Then 'wallet / bitpay
            '    If CoinCode.ToLower <> "btc" AndAlso CoinCode.ToLower <> "eth" Then errors.Add(New DataItem With {.ID = "cboCoin", .Value = "Only BTC or ETH allowed with Bitpay"})
            'Else

            If withdrawApp IsNot Nothing AndAlso (exchangeID = ExchangeService.Exchange.Coinbase OrElse exchangeID = ExchangeService.Exchange.SendWyre) Then
                If CoinCode.ToLower <> "usdc" Then
                    errors.Add(New DataItem With {.ID = "cboCoin", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "invalidCoin2")})
                End If
            End If

            If TypeID = eDestinationProfileType.BitPay OrElse TypeID = eDestinationProfileType.BitRefill Then
                network = ""
                If ReqParams("txtWalletAmazonCard") <> "" AndAlso ReqParams("txtWalletAmazonCard").StartsWith("card:") Then
                    Wallet = ReqParams("txtWalletAmazonCard")
                Else
                    Wallet = ""
                End If
            ElseIf withdrawApp IsNot Nothing AndAlso exchangeID = ExchangeService.Exchange.SendWyre Then
                network = ""
                Wallet = ""
            ElseIf String.IsNullOrEmpty(Wallet) = False AndAlso Wallet.Contains("...") = False AndAlso TypeID <> eDestinationProfileType.Withdraw Then
                If network <> "" Then
                    Dim n = SessionBasket.AvailableNetworks(CoinCode).FirstOrDefault(Function(x) x.ID = network)
                    If Regex.IsMatch(Wallet, n.Value2) = False Then
                        errors.Add(New DataItem With {.ID = "txtWallet", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "invalidWallet")})
                    End If
                ElseIf Common.isValidCoinAddress(CoinCode, Wallet) = False Then
                    errors.Add(New DataItem With {.ID = "txtWallet", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "invalidWallet")})
                End If
            Else
                'network = ""
                Wallet = ""
            End If
            If (Anonymous <> eAnonymousType.None OrElse CoinCode.ToLower = "btc") AndAlso accountingCompanySale <> "" Then
                errors.Add(New DataItem With {.ID = "txtSalesQB", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "qbInvalidCoin")})
            End If
            If Anonymous = eAnonymousType.Monero AndAlso SessionBasket.Apps.Select("exchangeID=1 and locked=1 and lockedType=2").Count = 0 Then
                errors.Add(New DataItem With {.ID = "cboAnonymous", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "exchangeMissing")})
            End If

        ElseIf Delete AndAlso screenMode = "vendor" Then
            Dim DT As DataTable = SessionBasket.Profiles
            Dim rows = DT.Select("id=" & Id)
            If rows(0)("totalSchedules") > 0 Then
                errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "activeSchedules").Replace("XXX", rows(0)("totalSchedules").ToString).Replace("YYY", rows(0)("name"))})
            End If
        End If


        If errors.Count = 0 Then
            'If String.IsNullOrEmpty(SecretKey) = False Then
            '    Dim vault As New DataManager(Nothing) With {
            '            .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
            '            .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
            '            .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

            '    If Id > 0 Then
            '        Dim R As DataRow = SessionBasket.Profiles.Select("id = " & Id)(0)
            '        Dim extKey As String = R("withdrawSecretKeyID").ToString
            '        If String.IsNullOrEmpty(extKey) = False Then
            '            vault.RemoveData(New StorageKey(extKey))
            '        End If
            '    End If

            '    Dim temp As IStorageKey = vault.AddString(SecretKey)
            '    SecretKey = temp.EncodedKey
            'End If

            'Dim withdrawBankName As String = ""
            'If withdrawBankID <> "" AndAlso withdrawBankID.Contains("~") Then
            '    Dim parts As String() = Split(withdrawBankID, "~")
            '    withdrawBankID = parts(0)
            '    withdrawBankName = parts(1)
            'End If
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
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
            params.Add(New SqlParameter("@Type", If(Delete, "-1", TypeID)))
            If Val(withdrawAppID) > 0 Then params.Add(New SqlParameter("@withdrawAppID", withdrawAppID))
            'params.Add(New SqlParameter("@withdrawExchangeID", Val(ExchangeID)))
            'params.Add(New SqlParameter("@withdrawAPIKey", APIKey))
            'If String.IsNullOrEmpty(SecretKey) = False Then params.Add(New SqlParameter("@withdrawSecretKeyID", SecretKey))
            'params.Add(New SqlParameter("@withdrawBankID", withdrawBankID))
            'params.Add(New SqlParameter("@withdrawBankName", withdrawBankName))
            'params.Add(New SqlParameter("@withdrawProxy", withdrawProxy))
            If String.IsNullOrEmpty(Wallet) = False Then params.Add(New SqlParameter("@destinationWallet", Wallet))
            If screenMode = "income" Then
                If String.IsNullOrEmpty(Wallet) = False Then params.Add(New SqlParameter("@incomingWallet", Wallet))
            End If
            params.Add(New SqlParameter("@toCoinCode", CoinCode))
            params.Add(New SqlParameter("@fiatLimit7day", Limit7))
            params.Add(New SqlParameter("@fiatLimit30day", Limit30))
            params.Add(New SqlParameter("@exchangeDelay", exchangeDelay))
            params.Add(New SqlParameter("@exchangeSplit", exchangeSplit))
            params.Add(New SqlParameter("@AnonymousType", Anonymous))
            params.Add(New SqlParameter("@accountingCompanySale", accountingCompanySale))
            params.Add(New SqlParameter("@accountingCompanySaleProxyID", accountingCompanySaleProxyID))
            'params.Add(New SqlParameter("@incomingCategoryID", incomingCategoryID))
            If String.IsNullOrEmpty(network) = False Then params.Add(New SqlParameter("@preferredNetwork", network))

            DT = SessionBasket.Profiles
            Dim rows As DataRow() = DT.Select("id=" & Id)
            If rows.Count > 0 Then
                params.Add(New SqlParameter("@versionStamp", rows(0).Item("timeStamp")))
            Else
                params.Add(New SqlParameter("@versionStamp", DBNull.Value))
            End If

            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

            DT = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)
            Id = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.Profiles = Nothing
            If addressChanged Then
                SessionBasket.Addresses = Nothing
                Dim dtAddresses = SessionBasket.Addresses
            End If

            If newRow OrElse Delete Then
                SessionBasket.Apps = Nothing
            End If

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            If Not Delete Then
                DT = SessionBasket.Profiles
                rows = DT.Select("id=" & Id)
                If rows.Count > 0 Then
                    res.Content = New StringContent(BuildGridRow(screenMode, rows(0), True))
                End If
            End If

            If newRow Then
                Dim Entity As String = ""
                If screenMode = "vendor" Then
                    Entity = "Payee"
                ElseIf screenMode = "income" Then
                    Entity = "Customer"
                ElseIf screenMode = "bank" Then
                    Entity = "Bank Withdrawal"
                ElseIf screenMode = "wire" Then
                    Entity = "Wire Transfer"
                Else
                    Entity = "unknown"
                End If
                Notifications.SendNewEntityNotification(Entity, Name)

                SessionBasket.CurrentVisitor.ActiveCustomer.NewProfilesCount += 1
                SessionBasket.CurrentVisitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.CurrentVisitor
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

    'Public Shared Function BankAccount(Request As HttpRequestMessage) As HttpResponseMessage
    '    Dim params As NameValueCollection = Web.HttpContext.Current.Request.Params

    '    Dim output As String = GetBankAccountsString(Val(params("cboWithdrawalExchange")), params("txtAPIkey"), params("txtSecretKey"), params("txtProxy"), params("id"), "")

    '    Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
    '    res.Content = New StringContent(output)
    '    Return res
    'End Function

    Public Shared Function QbURL(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim res As HttpResponseMessage = Save(Request, False)

        If res.StatusCode = Net.HttpStatusCode.OK Then
            If ReqParams("txtSalesQB").Replace(" ", "") <> "" Then
                Dim X As New QbOnline.QbMain
                Dim URL As String = X.GetLoginLinkUri(ReqParams("txtSalesQB").Replace(" ", ""), "")

                res = Request.CreateResponse(Net.HttpStatusCode.OK)
                res.Content = New StringContent(URL)
                Return res
            Else
                Dim errors As New List(Of DataItem)
                errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "companyRequired")})
                Dim js As New JavaScriptSerializer()
                js.RecursionLimit = 500

                res = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
                res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
                Return res
            End If
        Else
            Return res
        End If
    End Function

    Public Shared Function ActiveFlag(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim errors As New List(Of DataItem)

        Dim id As String = ReqParams("id").Replace("vendor", "").Replace("income", "").Replace("bank", "").Replace("wire", "")

        Dim DT As DataTable = SessionBasket.Profiles
        Dim rows = DT.Select("id=" & id)
        If rows(0)("totalSchedules") > 0 Then
            errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "activeSchedules").Replace("XXX", rows(0)("totalSchedules").ToString).Replace("YYY", rows(0)("name"))})
        End If

        If errors.Count = 0 Then
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", id))
            params.Add(New SqlParameter("@active", ReqParams("flag")))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))

            If rows.Count > 0 Then
                params.Add(New SqlParameter("@versionStamp", rows(0).Item("timeStamp")))
            Else
                params.Add(New SqlParameter("@versionStamp", DBNull.Value))
            End If

            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

            DT = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)
            SessionBasket.Profiles = Nothing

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

    Public Shared Function AvailableNetwork(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim Coin = SessionBasket.Visitor.ActiveCustomer.Coin(ReqParams("coinCode").ToLower)


        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(js.Serialize(SessionBasket.AvailableNetworks(Coin.CoinCode)), Encoding.UTF8, "application/json")
        Return res
    End Function
End Class
