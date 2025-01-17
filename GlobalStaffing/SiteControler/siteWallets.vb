Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Threading.Tasks
Imports System.Web.Script.Serialization


Public Class siteWallets


    Public Shared Function walletSort(Request As HttpRequestMessage) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim changed As Boolean = False
        Dim prevOrder As Integer = 0
        Dim idOrder As String() = Split(Web.HttpContext.Current.Request.Params("ids"), ",")

        Try
            With SessionBasket.CurrentVisitor.ActiveCustomer
                Dim list As List(Of Account) = .Accounts.ToList '.Where(Function(x) x.Type = eAccountType.IncomeWallet _
                '            OrElse x.Type = eAccountType.InterestWalet _
                '            OrElse x.Favorite).ToList
                For counter As Integer = 0 To idOrder.Count - 1
                    Dim W As Account = list(counter)
                    If W.ID <> idOrder(counter) Then
                        Dim z As Integer = counter
                        W = .Accounts.FindAccount(CInt(idOrder(z)))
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

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            Return res
        Catch ex As Exception
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(ex.ToString), Encoding.UTF8, "application/json")
            Return res
        End Try
    End Function

    Public Shared Function ForceBalanceRefresh(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim ID As Integer = Val(ReqParams("id"))

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", ID))
        params.Add(New SqlParameter("@lastCheckDt", DBNull.Value))
        params.Add(New SqlParameter("@lastError", DBNull.Value))
        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomerAccountBalanceResult", params.ToArray)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Private Shared Function GetProfile() As DestinationProfile
        Dim WalletFrom As Account = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FindAccount(CInt(Web.HttpContext.Current.Request.Params("cboFrom")))
        Dim WalletTo As Account = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FindAccount(CInt(Web.HttpContext.Current.Request.Params("cboTo")))

        Dim rows As DataRow()
        Dim defaultProfile As String = "BitPay Debit " & WalletTo.DisplayName
        rows = SessionBasket.Profiles.Select("name='" & defaultProfile & "'")

        If rows.Count > 0 Then
            Return New DestinationProfile(rows(0))
        Else
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim App As DataRow = SessionBasket.Apps.Select("id = " & WalletTo.AppID)(0)

            Dim privateAddressID As Integer = 0
            Dim publicAddressID As Integer = 0
            Dim params As List(Of SqlParameter)
            Dim DT As DataTable
            Dim addressCreated As Boolean = False

            rows = SessionBasket.Addresses.Select("type=1 and name = 'BitPay Debit'")
            If rows.Count > 0 Then
                privateAddressID = rows(0)("id")
            Else
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@company", "BitPay Debit"))
                params.Add(New SqlParameter("@address1", ""))
                params.Add(New SqlParameter("@address2", ""))
                params.Add(New SqlParameter("@city", ""))
                params.Add(New SqlParameter("@state", ""))
                params.Add(New SqlParameter("@zip", ""))
                params.Add(New SqlParameter("@country", ""))
                params.Add(New SqlParameter("@name", "BitPay Debit"))
                params.Add(New SqlParameter("@emailAddress", ""))
                params.Add(New SqlParameter("@phone", ""))
                params.Add(New SqlParameter("@type", 1))
                params.Add(New SqlParameter("@accountingVendor", ""))
                params.Add(New SqlParameter("@accountingCategory", ""))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))

                DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
                privateAddressID = DT.Rows(0).Item("id")
                addressCreated = True
            End If

            rows = SessionBasket.Addresses.Select("type=2 and name = 'BitPay Debit'")
            If rows.Count > 0 Then
                publicAddressID = rows(0)("id")
            Else
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@company", "BitPay Debit"))
                params.Add(New SqlParameter("@address1", ""))
                params.Add(New SqlParameter("@address2", ""))
                params.Add(New SqlParameter("@city", ""))
                params.Add(New SqlParameter("@state", ""))
                params.Add(New SqlParameter("@zip", ""))
                params.Add(New SqlParameter("@country", ""))
                params.Add(New SqlParameter("@name", "BitPay Debit"))
                params.Add(New SqlParameter("@emailAddress", ""))
                params.Add(New SqlParameter("@phone", ""))
                params.Add(New SqlParameter("@type", 2))
                params.Add(New SqlParameter("@accountingVendor", ""))
                params.Add(New SqlParameter("@accountingCategory", ""))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))

                DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
                publicAddressID = DT.Rows(0).Item("id")
                addressCreated = True
            End If

            If addressCreated Then
                SessionBasket.Addresses = Nothing
            End If


            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@name", defaultProfile))
            params.Add(New SqlParameter("@description", ""))
            params.Add(New SqlParameter("@AddressID", privateAddressID))
            params.Add(New SqlParameter("@PublicAddressID", publicAddressID))
            params.Add(New SqlParameter("@Type", 4))
            params.Add(New SqlParameter("@destinationWallet", "DebitCard:" & App("cardExternalID") & ":" & App("apiKey")))
            params.Add(New SqlParameter("@toCoinCode", "USDC"))
            params.Add(New SqlParameter("@anonymousType", eAnonymousType.None))
            params.Add(New SqlParameter("@versionStamp", DBNull.Value))
            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

            DT = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)
            Dim ID As Integer = DT.Rows(0).Item("id")

            SessionBasket.Profiles = Nothing
            rows = SessionBasket.Profiles.Select("id=" & ID)
            Return New DestinationProfile(rows(0))
        End If
    End Function

    Public Shared Function PrepareFundCard(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ID As String = Web.HttpContext.Current.Request.Params("id")
        Dim errors As String = ""
        Dim html As New StringBuilder
        Dim fromCurrency As String = ""
        Dim fromCurrencyFull As String = ""

        html.Append("<div class='app_pop_wrap'>")

        html.Append("<div class='app_pop_hdr'>")
        html.Append("<svg class='icon-giftcards mSleek_appIcon'><use xlink:href='ui/assets/content/icons/icons.svg#icon-giftcards'></use></svg>")
        html.Append("<h2 class='mSleek_title'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Fund Debit Card") & "</h2>")
        html.Append("</div>") 'end app_pop_hdr
        html.Append("<div class='app_pop_content'>")



        html.Append("<span class='transferFunds_lbl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "From Account") & "</span>")
        html.Append("<div class='gsContextMenu funds_show s__2 from  mb-4' onclick='gsContextMenu(this,event)' data-dropdown data-update='cboFrom'>")
        Dim fromOpt As String = ""
        Dim fromOpt2 As String = ""
        Dim selAccoutTitle = LabelMgr.GetText(LabelMgr.eType.Label, "Select account")
        Dim initTitle As String = selAccoutTitle
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer

        For Each X As Account In ActiveCustomer.Accounts
            If X.isCreditAccount Then Continue For
            If X.IsTransferAllowed AndAlso X.CoinCode <> "" Then
                Dim coin = ActiveCustomer.AllCoins.FirstOrDefault(Function(c) c.Value.CoinCode.ToLower = X.CoinCode.ToLower AndAlso c.Value.Network.ToLower = X.Network.ToLower OrElse (c.Key = "USDC-ETH" AndAlso X.Type = eAccountType.Exchange AndAlso X.CoinCode.Length > 6)).Value
                Dim item = SessionBasket.AvailableFunds(ActiveCustomer.ID, X.Address, X.CoinCode)
                Dim balance As Decimal = item.availableFiat
                Dim coinBalance As Decimal = Math.Round(CDec(item.availableCoin), coin.RoundingDigits)
                Dim coinText As String = FormatCurrency(balance) & If(coin.isStableCoin, "", " (" & coinBalance & " " & X.CoinCode & ")")

                If X.ID = ID Then
                    fromCurrency = X.CoinCode
                    fromCurrencyFull = X.CoinCode & "-" & X.Network
                    initTitle = "<span class='tf_bn'>" & X.DisplayName & "</span><span class='tf_ba'>" & coinText & "</span>"
                End If

                fromOpt &= ("<option value='" & X.ID & "' " & If(X.ID = ID, " selected='selected'", "") & " data-asset='" & fromCurrencyFull & "' data-av='" & balance & "'>" & X.DisplayName & "</Option>")
                fromOpt2 &= ("<span class='gs_cm_item " & If(X.ID = ID, "active", "") & "' value='" & X.ID & "' ><span class='tf_bn'>" & X.DisplayNameShort & "</span><span class='tf_ba'>" & coinText & "</span></span>")
            End If
        Next
        If fromCurrency = "" Then
            fromCurrency = ActiveCustomer.coinCode
            fromCurrencyFull = ActiveCustomer.coinCode & "-" & If(ActiveCustomer.coinCode = "BTC", "BTC", "ETH")
        End If
        html.Append("<span>" & initTitle & "</span>")
        html.Append("<div Class='gs_cmw animated fadeIn m-slideInUp animated-fast'>")
        html.Append(fromOpt2)
        html.Append("</div></div>") 'end gs_cmw and gsContextMenu
        html.Append("<select id='cboFrom' name='cboFrom' class='form-select d-none' onchange='tc(""fromaccount"", ""switch"")'><option value='0'>" & selAccoutTitle & "</option>" & fromOpt & "</select>")


        html.Append("<span class='transferFunds_lbl'>To Account</span>")
        html.Append("<div class='gsContextMenu funds_show s__2 to mb-4' onclick='gsContextMenu(this,event)' data-dropdown data-update='cboTo'>")
        Dim toOpt As String = ""
        Dim toOpt2 As String = ""
        Dim selected As String = "Select account"
        Dim list = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Where(Function(x) x.Type = eAccountType.DebitCard).ToList
        For Each X As Account In list
            toOpt &= "<option value='" & X.ID & "' " & If(X.ID = ID, " selected='selected'", "") & " data-view=''>" & X.DisplayName & "</Option>"
            toOpt2 &= "<span class='gs_cm_item " & If(X.ID = ID, "active", "") & "' value='" & X.ID & "'><span class='tf_bn'>" & X.DisplayName & "</span><span class='tf_ba trans_fund_available'>" & FormatCurrency(SessionBasket.AvailableFunds(X.Address, X.CoinCode)) & "</span></span>"
            If ID = X.ID OrElse list.Count = 1 Then
                fromCurrency = X.CoinCode
                fromCurrencyFull = X.CoinCode & "-" & X.Network
                selected = "<span class='tf_bn'>" & X.DisplayName & "</span><span class='tf_ba'>" & FormatCurrency(SessionBasket.AvailableFunds(X.Address, X.CoinCode)) & "</span>"
            End If
        Next
        html.Append("<span>" & selected & "</span>")
        html.Append("<div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>")
        html.Append(toOpt2)
        html.Append("</div></div>") 'end gs_cmw and gsContextMenu
        html.Append("<select id='cboTo' name='cboTo' class='form-select d-none' onchange='tc(""toaccount"", ""switch"")'><option value='0'>To Account</option>" & toOpt & "</select>")


        html.Append("<span class='transferFunds_lbl fl cl disabled'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Send Amount") & "
                        <a href ='javascript:void(0)' class='gridEdit-infoBtn' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Help, "SendAmount") & "' data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='ui/assets/content/icons/icons.svg#icon-help-circled'></use></svg></a>
                    </span>")
        html.Append("<div class='transferFunds_afill fr cr db mt--1 mmt--2-5 disabled'>
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""25"")' class='btn btn-default btn-xxs'>25%</a>
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""50"")' class='btn btn-default btn-xxs'>50%</a>
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""75"")' class='btn btn-default btn-xxs'>75%</a>
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""100"")' class='btn btn-default btn-xxs case100'>100%</a>                        
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""100"")' class='btn btn-default btn-xxs caseDust' data-tooltip='100% minus amount reserved for exchange fees'>~100%</a>
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""-100"")' class='btn btn-default btn-xxs caseDust'>DUST</a>
                    </div>")
        Dim dd As String = ""
        Dim sendAmount As String = "<div class='gsContextMenu' onclick='gsContextMenu(this,event)' data-dropdown  data-update='hSendType' data-selectclose>
                <span>Sending</span>
                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                    <a href='javascript:void(0)' value='1' class='gs_cm_item'>" & LabelMgr.GetText(LabelMgr.eType.Label, "hSendType.Sending") & "</a>
                    <a href='javascript:void(0)' value='2' class='gs_cm_item'>" & LabelMgr.GetText(LabelMgr.eType.Label, "hSendType.Receiving") & "</a>
                </div>
              </div>"
        sendAmount &= "<input type='hidden' name='hSendType' id='hSendType' value='1' onchange=""tc('sendamounttype', 'switch')""/>
        <input type='hidden' name='hFeeType' id='hFeeType' value='' />"
        ' 1 = sending 2 = receiving
        For Each C As GlobalStaffingCrypto.CryptoCoin In ActiveCustomer.PublicCoins
            dd &= "<a href='javascript:void(0)' class='gs_cm_item' value='" & C.CoinCode & "' data-assetType='crypto' data-decimals='" & C.RoundingDigits & "' onclick='tc(""transferfunds"", ""switch"", this)'>" & C.CoinCode & "</a>"
        Next
        dd &= "<a href='javascript:void(0)' class='gs_cm_item' value='" & ActiveCustomer.fiatCode & "-' data-assetType='fiat' data-decimals='" & CryptoCoin.RoundingDigits(ActiveCustomer.fiatCode) & "' onclick='tc(""transferfunds"", ""switch"", this)'>" & ActiveCustomer.fiatCode & "</a>"
        dd = "<div class='gsContextMenu transAssetsMenu hasTitle' onclick='gsContextMenu(this,event)' data-dropdown  data-update='cboCurrency' data-update2='CoinCurrency' data-open-pos='left middle' data-selectclose>
                <span>" & fromCurrency & "</span>
                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast transAssetsOpt'>
                    <span class='gs_cm_title'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Select an Asset") & "</span>" & dd & "
                </div>
              </div>"
        html.Append("<div class='mod_input_w_dd s__2 transfers_amount_box mb-4 disabled'>")
        html.Append(sendAmount)
        html.Append("<span class='txtAmountWrap'><input inputmode='decimal' name='txtAmount' id='txtAmount' autocomplete='off' type='number' class='form-control req' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "Amount") & "' oninput='tc(""transferfunds"", event)' style='border-left: 1px solid #ced4da;border-radius: 0;background: transparent;'></span>
                    " & dd & "
                </div>")


        html.Append("<div class='row mb-4 disabled'>")
        html.Append("   <div class='col col-6 col_Guarantee'>")
        html.Append("       <span class='transferFunds_lbl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Guarantee Rate") & ":
                                <a href ='javascript:void(0)' class='gridEdit-infoBtn' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Help, "Guarantee") & "' data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='ui/assets/content/icons/icons.svg#icon-help-circled'></use></svg></a>
                            </span>")
        html.Append("       <div class='gsContextMenu transAssetsMenu' onclick='gsContextMenu(this,event)' data-dropdown  data-update='hGuarantee' data-selectclose>
                                <span><svg class='icon-unlock-alt svg-18 muted me-1'><use xlink:href='ui/assets/content/icons/icons.svg#icon-unlock-alt'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "No") & "</span>
                                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                    <a href='javascript:void(0)' value='1' class='gs_cm_item'><svg class='icon-unlock-alt svg-18 muted me-1'><use xlink:href='ui/assets/content/icons/icons.svg#icon-unlock-alt'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "No") & "</a>
                                    <a href='javascript:void(0)' value='2' class='gs_cm_item'><svg class='icon-lock svg-18 me-1'><use xlink:href='ui/assets/content/icons/icons.svg#icon-lock'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "Yes") & "</a>
                                </div>
                            </div>")
        html.Append("       <input type='hidden' name='hGuarantee' id='hGuarantee' value='1' onchange='tc(""transferfunds"", ""switch"")'/>")
        html.Append("   </div>") 'end col_Guarantee
        html.Append("   <div class='col col-6 col_Speed'>")
        html.Append("       <span class='transferFunds_lbl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Transfer Speed") & ":
                                <a href ='javascript:void(0)' class='gridEdit-infoBtn' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Help, "Transfer Speed") & "' data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='ui/assets/content/icons/icons.svg#icon-help-circled'></use></svg></a>
                            </span>

                            <div class='gsContextMenu transAssetsMenu' onclick='gsContextMenu(this,event)' data-dropdown  data-update='cboSpeed' data-selectclose>
                                <span><img src='ui/assets/content/icons/speed-fast.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Fast") & "</span>
                                <div Class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                    <a href ='javascript:void(0)' class='gs_cm_item' value='1'><img src='ui/assets/content/icons/speed-slow.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Slow") & "</a>
                                    <a href='javascript:void(0)' class='gs_cm_item' value='2'><img src='ui/assets/content/icons/speed-average.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Average") & "</a>
                                    <a href='javascript:void(0)' class='gs_cm_item' value='3'><img src='ui/assets/content/icons/speed-fast.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Fast") & "</a>
                                    <a href='javascript:void(0)' class='gs_cm_item' value='4'><img src='ui/assets/content/icons/speed-veryfast.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Very Fast") & "</a>
                                    <a href='javascript:void(0)' class='gs_cm_item' value='10'><img src='ui/assets/content/icons/fire.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Immediate") & "</a>
                                </div>
                            </div>
                            <select id='cboSpeed' name='cboSpeed' class='d-none' onchange='tc(""transferfunds"", ""switch"")'>
                                <option value='1'>Slow</option>
                                <option value='2'>Average</option>
                                <option value='3' selected>Fast</option>
                                <option value='4'>Very Fast</option>
                                <option value='10'>Immediate</option>
                            </select>
                            ")
        html.Append("   </div>") 'end col_Speed
        html.Append("</div>") 'end row



        html.Append("<input type='hidden' name='cboCurrency' id='cboCurrency' value='" & fromCurrencyFull & "' data-assetType='crypto' data-decimals='" & CryptoCoin.RoundingDigits(fromCurrency) & "'/>")
        html.Append("<input type='hidden' name='hFee' id='hFee' value='0'/>
                    <input type='hidden' name='hPrefill' id='hPrefill' value=''/>
                     <input type='hidden' name='hTransactionAmount' id='hTransactionAmount' value='0'/>
                    <input type='hidden' name='fromID' id='fromID' value=''/>
                    <input type='hidden' name='toID' id='toID' value='" & ID & "'/>
                    <input type='hidden' name='CoinFrom' id='CoinFrom' value='" & fromCurrencyFull & "'/>
                    <input type='hidden' name='CoinTo' id='CoinTo' value=''/>
                    <input type='hidden' name='CoinCurrency' id='CoinCurrency' value='" & fromCurrencyFull & "'/>
                     <input type='hidden' id='hFeeReplenish' name='hFeeReplenish' value='0' />")

        html.Append("<div class='app_pop_bottom'>")
        html.Append("   <div class='transfers_summary p-r dt borderRadius w100'>")
        html.Append("       <span class='p-a transfers_info'>" & LabelMgr.GetText(LabelMgr.eType.Help, "estimateFeeInfo") & "</span>")
        html.Append("       <div class='transfers_send_est w50 fl cl text-center'>")
        html.Append("           <label class='db form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Your Account") & "</label>")
        html.Append("           <label class='db small form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Estimated Amount") & "</label>")
        html.Append("           <span class='transfers_send_est_fiat db'>0.00</span>")
        html.Append("           <span class='transfers_send_est_coin db' style='display:none;'>0.00</span>")
        html.Append("           <span class='transfers_send_fee' style='display:none;'>--</span>")
        html.Append("       </div>") 'end transfers_send_est
        html.Append("       <span class='transfers_divide p-a'></span>")
        html.Append("       <div class='transfers_receive_est w50 fr cr text-center'>")
        html.Append("           <label class='db form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Recipient") & "</label>")
        html.Append("           <label class='db small form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Receiving Amount") & "</label>")
        html.Append("           <span class='transfers_receive_est_fiat db'>0.00</span>")
        html.Append("           <span class='transfers_receive_est_coin db' style='display:none;'>0.00</span>")
        html.Append("           <span class='transfers_receive_fee' style='display:none;'>--</span>")
        html.Append("       </div>") 'end transfers_receive_est
        html.Append("   </div>") 'end transfers_summary

        html.Append("</div>") 'end app_pop_bottom
        html.Append("</div>") 'end app_pop_content

        html.Append("</div>") 'end app_pop_wrap


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent("<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "</form>")
        Return res
    End Function

    Public Shared Function InitiateFundCard(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim totalAmount As Decimal = ReqParams("txtAmount")
        Dim prefill As Integer = Val(ReqParams("hPrefill"))
        Dim fees As Decimal = ReqParams("hFee")

        Dim errorResponse = siteCommon.IsAuthenticatedV2(Request, "cardLoad", totalAmount, LabelMgr.GetText(LabelMgr.eType.Label, "Authentication Needed"))
        If errorResponse IsNot Nothing Then
            Return errorResponse
        End If

        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim errors As New List(Of DataItem)
        Dim WalletFrom As Account
        If ReqParams("cboFrom") <> "" Then
            WalletFrom = ActiveCustomer.Accounts.FindAccount(CInt(ReqParams("cboFrom")))
        Else
            WalletFrom = ActiveCustomer.EntryWallet
        End If

        If WalletFrom.Type <> eAccountType.IncomeWallet AndAlso WalletFrom.Type <> eAccountType.StorageWallet Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Only Wallet may be used to fund debit card"})
        End If
        Dim avail As Decimal = SessionBasket.CheckAvailableFunds(ActiveCustomer, WalletFrom, totalAmount, Val(Web.HttpContext.Current.Request.Params("hFee")))
        If avail < 0 Then
            errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFunds") & LabelMgr.GetText(LabelMgr.eType.Label, "Maximum Amount") & ": " & FormatCurrency(totalAmount + avail)})
        End If

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim Profile As DestinationProfile = Nothing

        If errors.Count = 0 Then
            Dim tierDT As DataTable = DB.ExecuteDT(CN, "spGetCustomerTierValidation", New SqlParameter() {
                                                                                                    New SqlParameter("@customerID", ActiveCustomer.ID),
                                                                                                    New SqlParameter("@amount", totalAmount)})
            If tierDT.Rows(0).Item(0).ToString <> "" Then
                Dim requestLimit As String = ""
                If ActiveCustomer.MasterUserID = SessionBasket.CurrentVisitor.User.ID Then
                    requestLimit = " <a href='#' onclick='requestTierLimit()'>" & LabelMgr.GetText(LabelMgr.eType.Label, "request tier increase") & "</a>"
                End If
                errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "accountTierError") & LabelMgr.GetText(LabelMgr.eType.Err, tierDT.Rows(0).Item(0).ToString) & requestLimit})
            End If
        End If

        If errors.Count = 0 Then
            Profile = GetProfile()

            'Dim reserveAmount As DataItem = ReservePoolMgr.CalculateReserveAmount(totalAmount,
            '                                                                         SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode,
            '                                                                         Val(Web.HttpContext.Current.Request.Params("hFee")),
            '                                                                         eDestinationProfileType.BitPay,
            '                                                                         eTransactionType.Vendor,
            '                                                                         Profile.toAddress,
            '                                                                         "USDC",
            '                                                                         Profile.toCoinCode,
            '                                                                         Profile.Anonymous,
            '                                                                         0)
            'If reserveAmount.Value > 0 Then
            '    Dim ress As List(Of GlobalStaffing.ReserveAmount) = ReservePoolMgr.GetReserve(reserveAmount.ID, reserveAmount.Value, reserveAmount.Value3, True, 0)

            '    If ress Is Nothing Then
            '        errors.Add(New DataItem With {.ID = "critical", .Value = "Not enough reserve to cover full invoice balance"})
            '    End If
            'End If
        End If

        'If errors.Count = 0 Then
        '    If holdPayment Then
        '        Dim mobileNumber As String = SessionBasket.SMSNotifications(SessionBasket.CurrentVisitor.ActiveCustomer.ID, eNotificationType.MasterUserCriticalAlert)
        '        If String.IsNullOrEmpty(SessionBasket.SMSRequest(mobileNumber)) = False Then
        '            errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "adminMustConfirm")})
        '        End If
        '    End If
        'End If

        If errors.Count = 0 Then
            Dim holdPayment As TransactionsApprovalRule = SessionBasket.CustomerApprovalRule(ApprovalRule.eRuleType.Transaction, WalletFrom, ApprovalRule.eRuleTransactionType.Profile, Profile.ID, totalAmount)

            Dim DT As DataTable
            Dim params As List(Of SqlParameter)

            Dim PublicInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}
            Dim PrivateInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}

            'Dim allFees As Dictionary(Of String, Decimal) = SessionBasket.GetTransferFee(Profile("id"), 0)
            'Dim fees As Decimal = Math.Max(allFees("NetworkFee"), allFees("MinFee"))


            PrivateInvoice.AddressID = Profile.addressID
            PrivateInvoice.ExchangeFee = 0
            PrivateInvoice.NetworkFee = 0
            Dim newItem As New InvoiceItem
            newItem.Item = Profile.Name
            newItem.Price = totalAmount
            newItem.Qty = 1
            newItem.Description = ""
            PrivateInvoice.Items.Add(newItem)


            PublicInvoice.AddressID = Profile.publicAddressID
            PublicInvoice.ExchangeFee = 0 'Request.Params("hExchangeFee")
            PublicInvoice.NetworkFee = 0 'Request.Params("hNetworkFee")
            newItem = New InvoiceItem
            newItem.Item = Profile.Name
            newItem.Price = totalAmount
            newItem.Qty = 1
            newItem.Description = ""
            PublicInvoice.Items.Add(newItem)

            If prefill > 0 Then
                totalAmount = SessionBasket.AvailableFunds()

                Dim cf = SessionBasket.CheckFeeFunds(ActiveCustomer, fees, 0, 0, 0)
                Select Case cf("result")
                    Case "confirm", "success"
                        totalAmount -= cf("needed")
                End Select

                totalAmount = totalAmount * prefill / 100
            End If

            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", 0))
            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Vendor))
            params.Add(New SqlParameter("@destinationProfileID", Profile.ID))
            params.Add(New SqlParameter("@fromWallet", WalletFrom.Address))
            params.Add(New SqlParameter("@toWallet", Profile.toAddress))
            params.Add(New SqlParameter("@fromCoinCode", "USDC"))
            params.Add(New SqlParameter("@toCoinCode", Profile.toCoinCode))
            params.Add(New SqlParameter("@fromAmountFiat", totalAmount))
            params.Add(New SqlParameter("@fromAmount", totalAmount))
            params.Add(New SqlParameter("@toAmountFiat", totalAmount))
            params.Add(New SqlParameter("@toAmount", totalAmount))
            params.Add(New SqlParameter("@confirmStatus", If(holdPayment Is Nothing, eTransactionStatus.Pending, eTransactionStatus.AdminConfirmation)))
            params.Add(New SqlParameter("@confirmDate", Now))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@transactionSpeeed", Val(ReqParams("cboSpeed"))))
            params.Add(New SqlParameter("@estimateFee", fees))
            params.Add(New SqlParameter("@network", Profile.PreferredNetwork))
            params.Add(New SqlParameter("@fromNetwork", WalletFrom.Network))

            If Profile.exchangeProviderType > 0 Then
                params.Add(New SqlParameter("@exchangeProviderType", Profile.exchangeProviderType))
            ElseIf ActiveCustomer.allowSystemExchange Then
                params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))
            Else
                params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.Defi))
            End If

            If holdPayment IsNot Nothing Then
                If holdPayment.Rule IsNot Nothing Then
                    params.Add(New SqlParameter("@approveRuleId", holdPayment.Rule.ID))
                End If
                params.Add(New SqlParameter("@approveById", holdPayment.ApproveBy1aID))
            End If

            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))
            If WalletFrom.IsBB Then
                params.Add(New SqlParameter("@fromWalletBB", WalletFrom.bbWallet))
            End If
            Dim bbW = SessionBasket.AppBB(Profile.toAddress, Profile.toCoinCode)
            If bbW IsNot Nothing Then
                params.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
            End If

            DT = Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(params, False)
            Dim transactionID As Integer = DT.Rows(0).Item("id")

            'Dim reserves As List(Of GlobalStaffing.ReserveAmount) = ReservePoolMgr.ReserveLock(SessionBasket.CurrentVisitor.ActiveCustomer.ID, SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID)
            'If reserves IsNot Nothing Then
            '    ReservePoolMgr.SaveReserveLock(transactionID, reserves)
            '    ReservePoolMgr.ReserveLock(SessionBasket.CurrentVisitor.ActiveCustomer.ID, 0) = Nothing
            '    'ReservePoolMgr.ResetPool(SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID)
            'End If

            PrivateInvoice.Save(CN, 1, transactionID, ActiveCustomer.ID)
            PublicInvoice.Save(CN, 2, transactionID, ActiveCustomer.ID)

            Notifications.SendPaymentNotification(Profile.Name, FormatCurrency(totalAmount), transactionID, "", holdPayment)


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

    Public Shared Function CalcTransferAmount(Request As HttpRequestMessage) As HttpResponseMessage
        Try
            Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
            Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
            Dim amount As Decimal = Val(ReqParams("txtAmount"))
            Dim hPrefill As Integer = Val(ReqParams("hPrefill"))
            Dim speed As eTransferSpeed = Val(ReqParams("cboSpeed"))
            Dim WalletFrom As Account
            Dim WalletTo As Account = Nothing
            If ReqParams("cboTo") <> "" Then 'coming from tranfer funds
                WalletTo = ActiveCustomer.Accounts.FindAccount(CInt(ReqParams("cboTo")))
            ElseIf ReqParams("hProfileID") <> "" Then 'coming from quickpay
                Dim pR As DataRow = SessionBasket.Profiles.Select("id = " & ReqParams("hProfileID"))(0)
                WalletTo = New Account
                WalletTo.Coins.Add(New AccountCoin() With {.CoinCode = pR("toCoinCode")})
            End If

            If ReqParams("cboFrom") <> "" Then
                WalletFrom = ActiveCustomer.Accounts.FindAccount(CInt(ReqParams("cboFrom")))
            Else
                WalletFrom = ActiveCustomer.EntryWallet
            End If
            'TODO Nick - refactor code to search coins by network
            Dim CoinFrom = ActiveCustomer.AllCoins.FirstOrDefault(Function(x) x.Key = WalletFrom.CoinCode & "-" & WalletFrom.Network OrElse (x.Key = "USDC-ETH" AndAlso WalletFrom.Type = eAccountType.Exchange)).Value  'wyre account (Exchange) need to extract USDC
            Dim coinCode As String = If(WalletTo.CoinCode = "USD" OrElse WalletTo.CoinCode = "", "USDC", WalletTo.CoinCode)  'needed for debit Visa card, as its USD
            Dim CoinTo = ActiveCustomer.Coin(coinCode, WalletTo.Network)

            Dim cboCurrency = Split(ReqParams("cboCurrency"), "-")
            Dim CoinCurrency = ActiveCustomer.Coin(cboCurrency(0), cboCurrency(1))
            If CoinCurrency Is Nothing Then
                CoinCurrency = New CryptoCoin With {.CoinCode = If(cboCurrency(0) = "USD", "USDC", cboCurrency(0)), .Network = cboCurrency(1)}
            End If

            Dim fiatAmount As Decimal
            Dim fees As FeeInfo = Nothing
            Dim allFees As List(Of FeeInfo) = Nothing
            Dim feeType As eFeeType = eFeeType.None
            Dim Direction As eTransferDirection
            Dim Gurantee As Boolean
            Dim allReceivingFee As Boolean = False

            If amount > 0 Then
                Direction = Val(ReqParams("hSendType"))
                Gurantee = (ReqParams("hGuarantee") = "2")

                Dim usdAmount As Decimal
                If CoinCurrency.CoinCode = "USD" OrElse CoinCurrency.CoinCode = "USDC" Then
                    usdAmount = Val(ReqParams("txtAmount"))
                    fiatAmount = usdAmount
                Else
                    usdAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, "USDC", ReqParams("txtAmount")).GetAwaiter.GetResult())
                    fiatAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync("USDC", ActiveCustomer.fiatCode, usdAmount).GetAwaiter.GetResult())
                End If

                Dim profileId As Integer = 0
                If WalletTo.Type = eAccountType.DebitCard Then
                    Dim Profile As DestinationProfile = GetProfile()
                    profileId = Profile.ID
                End If

                If WalletFrom.Type = eAccountType.Exchange Then
                    If SessionBasket.Apps.Select("id = " & WalletFrom.AppID)(0)("exchangeID") = eExchangeType.SendWyre Then 'wyre withdraw fees are always included into amount
                        allReceivingFee = True
                    End If
                End If

                allFees = SessionBasket.GetTransferFee(
                            ActiveCustomer,
                            WalletFrom,
                            WalletTo,
                            profileId,
                            "",
                            CoinFrom,
                            amount,
                            CoinCurrency,
                            CoinTo,
                            usdAmount,
                            True,
                            speed,
                            Direction,
                            Gurantee, False, eExchangeProviderType.SystemExchange, 0, 0, 0)

                fees = allFees.FirstOrDefault(Function(x) x.Choosen)

                For Each F In allFees
                    If CoinCurrency.CoinCode = "USD" OrElse CoinCurrency.CoinCode = "USDC" Then
                        F.FiatSendingFee = F.SendingFee
                        F.FiatReceivingFee = F.ReceivingFee
                    Else
                        F.FiatSendingFee = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync("USDC", ActiveCustomer.fiatCode, F.SendingFee).GetAwaiter.GetResult())
                        F.FiatReceivingFee = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync("USDC", ActiveCustomer.fiatCode, F.ReceivingFee).GetAwaiter.GetResult())
                    End If

                    If allReceivingFee Then
                        F.FiatReceivingFee += F.FiatSendingFee
                        F.FiatSendingFee = 0
                    Else
                        If F.FiatSendingFee < 5 Then
                            F.FiatSendingFee = Math.Round(F.FiatSendingFee * 1.15 * 100) / 100
                        End If
                    End If
                Next

                feeType = fees.Type
            Else
                fees = New FeeInfo
            End If


            Dim output As New Dictionary(Of String, Object)

            If amount <= 0 Then
                output.Add("fromAmountFiat", 0)
                output.Add("fromAmount", 0)
                output.Add("fromAmountFiatTotal", 0)

                output.Add("toAmountFiat", 0)
                output.Add("toAmount", 0)
                output.Add("toAmountFiatTotal", 0)
            ElseIf Direction = eTransferDirection.Sending Then
                output.Add("fromAmountFiat", fiatAmount)
                If CoinFrom.CoinCode = CoinCurrency.CoinCode Then
                    'Dim prefill As Integer = hPrefill
                    'If prefill > 0 Then
                    '    If allReceivingFee = False Then
                    '        If WalletFrom.CoinCode = "ETH" OrElse WalletFrom.CoinCode = "BTC" Then
                    '            Dim maxGasSpeed As String
                    '            Select Case Val(ReqParams("cboSpeed"))
                    '                Case eTransferSpeed.Safe : maxGasSpeed = "safeLow"
                    '                Case eTransferSpeed.Normal : maxGasSpeed = "average"
                    '                Case eTransferSpeed.Fast : maxGasSpeed = "fast"
                    '                Case eTransferSpeed.Urgent : maxGasSpeed = "fastest"
                    '                Case eTransferSpeed.Immediate : maxGasSpeed = "fastest"
                    '                Case Else : maxGasSpeed = Nothing
                    '            End Select
                    '            Dim vault As New VaultClient.DataManager(Nothing) With {
                    '                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    '                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    '                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                    '            Dim privateKey = vault.GetString(0, New VaultClient.StorageKey(WalletFrom.PrivateKeyID))

                    '            Dim Coin = SessionBasket.Visitor.ActiveCustomer.Coin(WalletFrom.CoinCode, WalletFrom.Network)
                    '            Dim gas = CDec(GlobalStaffingCrypto.Crypto.GetEstimateTransactionFeeAsync(privateKey, WalletTo.Address, Coin, amount * CDec(Math.Pow(10, Coin.Decimals)), maxGasSpeed).GetAwaiter.GetResult)
                    '            If Coin.isBtcBlockchain Then
                    '                amount -= gas * 1.1 / CDec(Math.Pow(10, Coin.Decimals))
                    '            ElseIf Coin.isEthBlockchain Then
                    '                Dim gasPrice = CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice(maxGasSpeed))
                    '                amount -= gas * gasPrice / CDec(Math.Pow(10, Coin.Decimals))
                    '            End If
                    '        End If
                    '    End If
                    'End If
                    output.Add("fromAmount", amount)
                Else
                    output.Add("fromAmount", Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinFrom.CoinCode, ActiveCustomer.fiatCode, fiatAmount + fees.FiatSendingFee).GetAwaiter.GetResult()), CoinTo.RoundingDigits))
                End If
                output.Add("fromAmountFiatTotal", fiatAmount + fees.FiatSendingFee)

                output.Add("toAmountFiat", fiatAmount)
                output.Add("toAmount", Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinTo.CoinCode, ActiveCustomer.fiatCode, fiatAmount - fees.FiatReceivingFee).GetAwaiter.GetResult()), CoinTo.RoundingDigits))
                output.Add("toAmountFiatTotal", fiatAmount - fees.FiatReceivingFee)
            Else
                output.Add("fromAmountFiat", fiatAmount)
                output.Add("fromAmount", Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinFrom.CoinCode, ActiveCustomer.fiatCode, fiatAmount + fees.FiatSendingFee).GetAwaiter.GetResult()), CoinFrom.RoundingDigits))
                output.Add("fromAmountFiatTotal", fiatAmount + fees.FiatSendingFee)

                output.Add("toAmountFiat", fiatAmount)
                If CoinTo.CoinCode = CoinCurrency.CoinCode Then
                    output.Add("toAmount", amount)
                Else
                    output.Add("toAmount", Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinTo.CoinCode, ActiveCustomer.fiatCode, fiatAmount - fees.FiatReceivingFee).GetAwaiter.GetResult()), CoinTo.RoundingDigits))
                End If
                output.Add("toAmountFiatTotal", fiatAmount - fees.FiatReceivingFee)
            End If

            If CoinFrom.isEthBlockchain AndAlso speed <> eTransferSpeed.Urgent AndAlso speed <> eTransferSpeed.Immediate AndAlso WalletFrom.IsBB = False Then
                If GasMgr.NetworkFeeV2(CoinFrom, eTransferSpeed.Fast) > ConfigurationManager.AppSettings.Item("EthGasMaxCost") Then
                    output.Add("gasThreshold", ConfigurationManager.AppSettings.Item("EthGasMaxCost"))
                Else
                    output.Add("gasThreshold", 0)
                End If
            Else
                output.Add("gasThreshold", 0)
            End If

            output.Add("fromFees", fees.FiatSendingFee)
            output.Add("toFees", fees.FiatReceivingFee)
            output.Add("feeType", feeType)
            output.Add("fromID", WalletFrom.ID)
            output.Add("toID", WalletTo.ID)
            output.Add("CoinFrom", CoinFrom.CoinCode & "-" & CoinFrom.Network)
            output.Add("CoinTo", CoinTo.CoinCode & "-" & CoinTo.Network)
            output.Add("CoinCurrency", CoinCurrency.CoinCode & "-" & CoinCurrency.Network)

            Dim item = SessionBasket.AvailableFunds(ActiveCustomer.ID, WalletFrom.Address, WalletFrom.CoinCode)
            Dim balance As Decimal = item.availableCoin
            Dim usdcBalanceReserved As Decimal = 0
            Dim balanceReserved As Decimal = 0
            If hPrefill > 0 AndAlso (WalletFrom.CoinCode = "ETH" OrElse WalletFrom.CoinCode = "BTC") Then
                Dim networkFee As Decimal
                If WalletFrom.Provider = eNetworkProvider.Blockchain Then
                    If CoinFrom.isBtcBlockchain Then
                        Dim key = WalletFrom.PrivateKey
                        networkFee = Bitcoin.EstimateFeeAsync(key, Nothing, item.availableCoin * CDec(Math.Pow(10, CoinFrom.Decimals)), "fastest").GetAwaiter.GetResult()
                        networkFee = CoinRates.GetAmountFromCoinAsync("btc", ActiveCustomer.fiatCode, networkFee / CDec(Math.Pow(10, CoinFrom.Decimals))).GetAwaiter.GetResult
                    Else
                        networkFee = GasMgr.NetworkFeeV2(CoinFrom, eTransferSpeed.Immediate)
                    End If
                End If

                usdcBalanceReserved = networkFee * 1.2
                balanceReserved = CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinCurrency.CoinCode, "USDC", usdcBalanceReserved).GetAwaiter.GetResult())
            End If
            If String.Compare(WalletFrom.CoinCode, CoinCurrency.CoinCode, True) = 0 Then
                Dim multiplier = CDec(Math.Pow(10, CoinCurrency.RoundingDigits))
                output.Add("maxCoinCurrency", Math.Floor((balance - balanceReserved) * multiplier) / multiplier)
                output.Add("totalCoinCurrency", Math.Floor(balance * multiplier) / multiplier)
            Else
                Dim usdAmount As Decimal
                If WalletFrom.CoinCode = "USDC" Then
                    usdAmount = balance
                Else
                    usdAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(WalletFrom.CoinCode, "USDC", balance).GetAwaiter.GetResult())
                End If
                Dim temp = CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinCurrency.CoinCode, "USDC", usdAmount).GetAwaiter.GetResult())
                temp = Math.Round(temp, CoinCurrency.RoundingDigits)
                output.Add("maxCoinCurrency", temp)
                If WalletFrom.CoinCode = "USDC" Then
                    usdAmount = balance - balanceReserved
                Else
                    usdAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(WalletFrom.CoinCode, "USDC", balance - balanceReserved).GetAwaiter.GetResult())
                End If
                output.Add("totalCoinCurrency", Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinCurrency.CoinCode, "USDC", usdAmount).GetAwaiter.GetResult()), CoinCurrency.RoundingDigits))
            End If

            Dim networks As New List(Of DataItem)
            If allFees IsNot Nothing Then
                For Each F In allFees
                    If F.Choosen OrElse (F.FiatReceivingFee + F.FiatSendingFee < fees.FiatReceivingFee + fees.FiatSendingFee) Then
                        Dim d As New DataItem
                        d.ID = F.Network
                        d.Value = Math.Round((100 - ((F.FiatReceivingFee + F.FiatSendingFee) * 100 / (fees.FiatReceivingFee + fees.FiatSendingFee))) * 100) / 100
                        d.Value2 = F.FiatSendingFee
                        d.Value3 = F.FiatReceivingFee

                        networks.Add(d)
                    End If
                Next
            End If
            If networks.Count > 0 Then
                output.Add("networks", networks)
            Else
                output.Add("networks", "")
            End If

            If fees.FeeDetails IsNot Nothing Then
                output.Add("details", fees.FeeDetails)
            End If

            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
            Return res
        Catch ex As Exception
            Dim errors As New List(Of DataItem)
            errors.Add(New DataItem With {.ID = "txtAmount", .Value = ex.ToString})

            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End Try
    End Function




    Public Shared Function PrepareTransfer(Request As HttpRequestMessage) As HttpResponseMessage
        Dim errors As String = ""
        Dim ID As String = Web.HttpContext.Current.Request.Params("id")
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim html As New StringBuilder

        html.Append("<div class='app_pop_wrap'>")

        html.Append("<div class='app_pop_hdr'>")
        html.Append("<img src='ui/assets/content/icons/app/transfer-icon.svg' alt='" & LabelMgr.GetText(LabelMgr.eType.Label, "Transfer Funds") & "' class='mSleek_appIcon' />")
        html.Append("<h2 class='mSleek_title'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Transfer Funds") & "</h2>")
        html.Append("</div>") 'end app_pop_hdr
        html.Append("<div class='app_pop_content'>")


        html.Append("<span class='transferFunds_lbl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "From Account") & "</span>")
        html.Append("<div class='gsContextMenu funds_show s__2 from  mb-4' onclick='gsContextMenu(this,event)' data-dropdown data-update='cboFrom'>")
        Dim fromOpt As String = ""
        Dim fromOpt2 As String = ""
        Dim selAccoutTitle = LabelMgr.GetText(LabelMgr.eType.Label, "Select account")
        Dim initTitle As String = selAccoutTitle
        Dim fromCurrency As String = ""
        Dim fromCurrencyFull As String = ""
        For Each X As Account In ActiveCustomer.Accounts
            If X.isCreditAccount Then Continue For

            If X.multiCoin Or X.nftStorage Then
                For Each XX In X.subAccounts
                    Dim coin As CryptoCoin
                    If ActiveCustomer.AllCoins.Exists(Function(z) String.Compare(z.Key, XX.CoinCode & "-" & XX.Network, True) = 0) Then
                        coin = ActiveCustomer.AllCoins.Select(Function(c) c.Value).ToList.FindCoin(XX.CoinCode, XX.Network)
                    Else
                        coin = ActiveCustomer.AllCoins.Select(Function(c) c.Value).ToList.FindCoin("USDC", "ETH") 'might contain bank name for exchanges
                    End If

                    Dim item = SessionBasket.AvailableFunds(ActiveCustomer.ID, XX.Address, coin.CoinCode)
                    Dim balance As Decimal = item.availableFiat
                    Dim coinBalance As Decimal = Math.Round(CDec(item.availableCoin), coin.RoundingDigits)
                    Dim coinText As String = FormatCurrency(balance) & If(coin.isStableCoin, "", " (" & coinBalance & " " & coin.CoinCode & ")")

                    fromOpt &= ("<option value='" & XX.ID & "' " & If(XX.ID = ID, " selected='selected'", "") & " data-asset='" & coin.CoinCode & "-" & coin.Network & "' data-type='" & XX.Type & "' data-av='" & balance & "'>" & XX.DisplayName & "</Option>")
                    fromOpt2 &= ("<span class='gs_cm_item " & If(XX.ID = ID, "active", "") & "' value='" & XX.ID & "' data-type='" & XX.Type & "' ><span class='tf_bn'>" & XX.DisplayNameShort & "</span><span class='tf_ba'>" & coinText & "</span></span>")
                    If XX.ID = ID Then
                        fromCurrency = coin.CoinCode
                        fromCurrencyFull = coin.CoinCode & "-" & coin.Network
                        initTitle = "<span class='tf_bn'>" & XX.DisplayName & "</span><span class='tf_ba'>" & coinText & "</span>"
                    End If
                Next
            ElseIf X.IsTransferAllowed Then
                Dim coin As CryptoCoin
                If ActiveCustomer.AllCoins.Exists(Function(z) String.Compare(z.Key, X.CoinCode & "-" & X.Network, True) = 0) Then
                    coin = ActiveCustomer.AllCoins.Select(Function(c) c.Value).ToList.FindCoin(X.CoinCode, X.Network)
                Else
                    coin = ActiveCustomer.AllCoins.Select(Function(c) c.Value).ToList.FindCoin("USDC", "ETH") 'might contain bank name for exchanges
                End If

                Dim item = SessionBasket.AvailableFunds(ActiveCustomer.ID, X.Address, coin.CoinCode)
                Dim balance As Decimal = item.availableFiat
                Dim coinBalance As Decimal = Math.Round(CDec(item.availableCoin), coin.RoundingDigits)
                Dim coinText As String = FormatCurrency(balance) & If(coin.isStableCoin, "", " (" & coinBalance & " " & coin.CoinCode & ")")

                fromOpt &= ("<option value='" & X.ID & "' " & If(X.ID = ID, " selected='selected'", "") & " data-asset='" & coin.CoinCode & "-" & coin.Network & "' data-type='" & X.Type & "' data-av='" & balance & "'>" & X.DisplayName & "</Option>")
                fromOpt2 &= ("<span class='gs_cm_item " & If(X.ID = ID, "active", "") & "' value='" & X.ID & "' data-type='" & X.Type & "' ><span class='tf_bn'>" & X.DisplayNameShort & "</span><span class='tf_ba'>" & coinText & "</span></span>")
                If X.ID = ID Then
                    fromCurrency = coin.CoinCode
                    fromCurrencyFull = coin.CoinCode & "-" & coin.Network
                    initTitle = "<span class='tf_bn'>" & X.DisplayName & "</span><span class='tf_ba'>" & coinText & "</span>"
                End If
            End If
        Next
        If fromCurrency = "" Then
            fromCurrency = ActiveCustomer.coinCode
            fromCurrencyFull = fromCurrency & "-" & If(fromCurrency = "BTC", "BTC", "ETH")
        End If
        html.Append("<span data-label='" & selAccoutTitle & "'>" & initTitle & "</span>")
        html.Append("<div Class='gs_cmw animated fadeIn m-slideInUp animated-fast'>")
        html.Append(fromOpt2)
        html.Append("</div></div>") 'end gs_cmw and gsContextMenu
        html.Append("<select id='cboFrom' name='cboFrom' class='form-select d-none' onchange='tc(""fromaccount"", ""switch"")'><option value='0'>" & selAccoutTitle & "</option>" & fromOpt & "</select>")


        html.Append("<span class='transferFunds_lbl'>To Account</span>")
        html.Append("<div class='gsContextMenu funds_show s__2 to mb-4' onclick='gsContextMenu(this,event)' data-dropdown data-update='cboTo'>
                        <span data-label='" & selAccoutTitle & "'>" & selAccoutTitle & "</span>
                        <div Class='gs_cmw animated fadeIn m-slideInUp animated-fast'>")
        Dim toOpt As String = ""
        For Each X As Account In ActiveCustomer.Accounts
            If X.isCreditAccount Then Continue For
            If X.IsTransferAllowed OrElse (X.Type = eAccountType.StorageWallet AndAlso X.multiCoin = False) Then
                Dim coin As CryptoCoin
                If ActiveCustomer.AllCoins.Exists(Function(z) String.Compare(z.Key, X.CoinCode & "-" & X.Network, True) = 0) Then
                    coin = ActiveCustomer.AllCoins.Select(Function(c) c.Value).ToList.FindCoin(X.CoinCode, X.Network)
                Else
                    coin = ActiveCustomer.AllCoins.Select(Function(c) c.Value).ToList.FindCoin("USDC", "ETH") 'might contain bank name for exchanges
                End If
                Dim item = SessionBasket.AvailableFunds(ActiveCustomer.ID, X.Address, coin.CoinCode)
                Dim balance As Decimal = item.availableFiat
                Dim coinBalance As Decimal = Math.Round(CDec(item.availableCoin), coin.RoundingDigits)
                Dim coinText As String = FormatCurrency(balance) & If(coin.isStableCoin, "", " (" & coinBalance & " " & coin.CoinCode & ")")


                toOpt &= ("<option value='" & X.ID & "' data-asset='" & coin.CoinCode & "-" & coin.Network & "' data-type='" & X.Type & "' data-view='" & If(X.IsTransferAllowed, "", "view") & "'>" & X.DisplayName & "</Option>")
                html.Append("<span class='gs_cm_item' value='" & X.ID & "' data-type='" & X.Type & "'><span class='tf_bn'>" & X.DisplayNameShort & "</span><span class='tf_ba trans_fund_available'>" & coinText & "</span></span>")
            ElseIf X.multiCoin Then
                For Each XX In X.subAccounts
                    Dim coin As CryptoCoin
                    If ActiveCustomer.AllCoins.Exists(Function(z) String.Compare(z.Key, XX.CoinCode & "-" & XX.Network, True) = 0) Then
                        coin = ActiveCustomer.AllCoins.Select(Function(c) c.Value).ToList.FindCoin(XX.CoinCode, XX.Network)
                    Else
                        coin = ActiveCustomer.AllCoins.Select(Function(c) c.Value).ToList.FindCoin("USDC", "ETH") 'might contain bank name for exchanges
                    End If
                    Dim item = SessionBasket.AvailableFunds(ActiveCustomer.ID, XX.Address, coin.CoinCode)
                    Dim balance As Decimal = item.availableFiat
                    Dim coinBalance As Decimal = Math.Round(CDec(item.availableCoin), coin.RoundingDigits)
                    Dim coinText As String = FormatCurrency(balance) & If(coin.isStableCoin, "", " (" & coinBalance & " " & coin.CoinCode & ")")


                    toOpt &= ("<option value='" & XX.ID & "' data-asset='" & coin.CoinCode & "-" & coin.Network & "' data-type='" & XX.Type & "' data-view='" & If(XX.IsTransferAllowed, "", "view") & "'>" & XX.DisplayName & "</Option>")
                    html.Append("<span class='gs_cm_item' value='" & XX.ID & "' data-type='" & XX.Type & "'><span class='tf_bn'>" & XX.DisplayNameShort & "</span><span class='tf_ba trans_fund_available'>" & coinText & "</span></span>")
                Next
            End If
        Next
        html.Append("</div></div>") 'end gs_cmw and gsContextMenu
        html.Append("<select id='cboTo' name='cboTo' class='form-select d-none req' onchange='tc(""toaccount"", ""switch"")'><option value='0'>" & selAccoutTitle & "</option>" & toOpt & "</select>")
        html.Append("<span class='viewOnlyWarning dn'><span class=''><svg class='icon-exclamation-triangle'><use xlink:href='ui/assets/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span> <span>" & LabelMgr.GetText(LabelMgr.eType.Help, "ViewOnlyWarning") & "</span></span>")


        html.Append("<span class='transferFunds_lbl fl cl disabled'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Send Amount") & "
                        <a href ='javascript:void(0)' class='gridEdit-infoBtn' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Help, "SendAmount") & "' data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='ui/assets/content/icons/icons.svg#icon-help-circled'></use></svg></a>
                    </span>")
        html.Append("<div class='transferFunds_afill fr cr db mt--1 mmt--2-5 disabled'>
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""25"")' class='btn btn-default btn-xxs'>25%</a>
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""50"")' class='btn btn-default btn-xxs'>50%</a>
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""75"")' class='btn btn-default btn-xxs'>75%</a>
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""100"")' class='btn btn-default btn-xxs case100'>100%</a>                        
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""100"")' class='btn btn-default btn-xxs caseDust' data-tooltip='100% minus amount reserved for exchange fees'>~100%</a>
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""-100"")' class='btn btn-default btn-xxs caseDust'>DUST</a>
                    </div>")
        Dim dd As String = ""
        Dim sendAmount As String = "<div class='gsContextMenu' onclick='gsContextMenu(this,event)' data-dropdown  data-update='hSendType' data-selectclose>
                <span>Sending</span>
                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                    <a href='javascript:void(0)' value='1' class='gs_cm_item'>" & LabelMgr.GetText(LabelMgr.eType.Label, "hSendType.Sending") & "</a>
                    <a href='javascript:void(0)' value='2' class='gs_cm_item'>" & LabelMgr.GetText(LabelMgr.eType.Label, "hSendType.Receiving") & "</a>
                </div>
              </div>"
        sendAmount &= "<input type='hidden' name='hSendType' id='hSendType' value='1' onchange=""tc('sendamounttype', 'switch')""/>
                    <input type='hidden' name='hFeeType' id='hFeeType' value='' />"
        ' 1 = sending 2 = receiving
        For Each C As GlobalStaffingCrypto.CryptoCoin In ActiveCustomer.PublicCoins
            dd &= "<a href='javascript:void(0)' class='gs_cm_item' value='" & C.CoinCode & "-" & C.Network & "' data-assetType='crypto' data-decimals='" & C.RoundingDigits & "' onclick='tc(""transferfunds"", ""switch"", this)'>" & C.CoinCode & "</a>"
        Next
        dd &= "<a href='javascript:void(0)' class='gs_cm_item' value='" & ActiveCustomer.fiatCode & "-' data-assetType='fiat' data-decimals='" & CryptoCoin.RoundingDigits(ActiveCustomer.fiatCode) & "' onclick='tc(""transferfunds"", ""switch"", this)'>" & ActiveCustomer.fiatCode & "</a>"
        dd = "<div class='gsContextMenu transAssetsMenu hasTitle' onclick='gsContextMenu(this,event)' data-dropdown  data-update='cboCurrency' data-update2='CoinCurrency' data-open-pos='left middle' data-selectclose>
                <span>" & fromCurrency & "</span>
                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast transAssetsOpt'>
                    <span class='gs_cm_title'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Select an Asset") & "</span>" & dd & "
                </div>
              </div>"
        html.Append("<div class='mod_input_w_dd s__2 transfers_amount_box mb-4 disabled'>")
        html.Append(sendAmount)
        html.Append("<span class='txtAmountWrap'><input inputmode='decimal' name='txtAmount' id='txtAmount' autocomplete='off' type='number' class='form-control req' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "Amount") & "' oninput='tc(""transferfunds"", event)' style='border-left: 1px solid #ced4da;border-radius: 0;background: transparent;'></span>
                    " & dd & "
                </div>")


        html.Append("<div class='row mb-4 disabled'>")
        html.Append("   <div class='col col-6 col_Guarantee'>")
        html.Append("       <span class='transferFunds_lbl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Guarantee Rate") & ":
                                <a href ='javascript:void(0)' class='gridEdit-infoBtn' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Help, "Guarantee") & "' data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='ui/assets/content/icons/icons.svg#icon-help-circled'></use></svg></a>
                            </span>")
        html.Append("       <div class='gsContextMenu transAssetsMenu' onclick='gsContextMenu(this,event)' data-dropdown  data-update='hGuarantee' data-selectclose>
                                <span><svg class='icon-unlock-alt svg-18 muted me-1'><use xlink:href='ui/assets/content/icons/icons.svg#icon-unlock-alt'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "No") & "</span>
                                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                    <a href='javascript:void(0)' value='1' class='gs_cm_item'><svg class='icon-unlock-alt svg-18 muted me-1'><use xlink:href='ui/assets/content/icons/icons.svg#icon-unlock-alt'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "No") & "</a>
                                    <a href='javascript:void(0)' value='2' class='gs_cm_item'><svg class='icon-lock svg-18 me-1'><use xlink:href='ui/assets/content/icons/icons.svg#icon-lock'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "Yes") & "</a>
                                </div>
                            </div>")
        html.Append("       <input type='hidden' name='hGuarantee' id='hGuarantee' value='1' onchange='tc(""transferfunds"", ""switch"")'/>")
        html.Append("   </div>") 'end col_Guarantee
        html.Append("   <div class='col col-6 col_Speed'>")
        html.Append("       <span class='transferFunds_lbl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Transfer Speed") & ":
                                <a href ='javascript:void(0)' class='gridEdit-infoBtn' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Help, "Transfer Speed") & "' data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='ui/assets/content/icons/icons.svg#icon-help-circled'></use></svg></a>
                            </span>

                            <div class='gsContextMenu transAssetsMenu' onclick='gsContextMenu(this,event)' data-dropdown  data-update='cboSpeed' data-selectclose>
                                <span><img src='ui/assets/content/icons/speed-fast.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Fast") & "</span>
                                <div Class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                    <a href ='javascript:void(0)' class='gs_cm_item' value='1'><img src='ui/assets/content/icons/speed-slow.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Slow") & "</a>
                                    <a href='javascript:void(0)' class='gs_cm_item' value='2'><img src='ui/assets/content/icons/speed-average.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Average") & "</a>
                                    <a href='javascript:void(0)' class='gs_cm_item' value='3'><img src='ui/assets/content/icons/speed-fast.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Fast") & "</a>
                                    <a href='javascript:void(0)' class='gs_cm_item' value='4'><img src='ui/assets/content/icons/speed-veryfast.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Very Fast") & "</a>
                                    <a href='javascript:void(0)' class='gs_cm_item' value='10'><img src='ui/assets/content/icons/fire.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Immediate") & "</a>
                                </div>
                            </div>
                            <select id='cboSpeed' name='cboSpeed' class='d-none' onchange='tc(""transferfunds"", ""switch"")'>
                                <option value='1'>Slow</option>
                                <option value='2'>Average</option>
                                <option value='3' selected>Fast</option>
                                <option value='4'>Very Fast</option>
                                <option value='10'>Immediate</option>
                            </select>
                            ")
        html.Append("   </div>") 'end col_Speed
        html.Append("</div>") 'end row


        html.Append("<input type='hidden' name='cboCurrency' id='cboCurrency' value='" & fromCurrencyFull & "' data-assetType='crypto' data-decimals='" & CryptoCoin.RoundingDigits(fromCurrency) & "'/>")
        html.Append("<input type='hidden' name='hFee' id='hFee' value='0'/>
                    <input type='hidden' name='hPrefill' id='hPrefill' value=''/>
                    <input type='hidden' name='hTransactionAmount' id='hTransactionAmount' value='0'/>
                    <input type='hidden' name='fromID' id='fromID' value='" & ID & "'/>
                    <input type='hidden' name='toID' id='toID' value=''/>
                    <input type='hidden' name='CoinFrom' id='CoinFrom' value='" & fromCurrencyFull & "'/>
                    <input type='hidden' name='CoinTo' id='CoinTo' value=''/>
                    <input type='hidden' name='CoinCurrency' id='CoinCurrency' value='" & fromCurrencyFull & "'/>
                     <input type='hidden' id='hFeeReplenish' name='hFeeReplenish' value='0' />")


        html.Append("<div class='app_pop_bottom'>")
        html.Append("   <div class='transfers_summary p-r dt borderRadius w100'>")
        html.Append("       <span class='p-a transfers_info'>" & LabelMgr.GetText(LabelMgr.eType.Help, "estimateFeeInfo") & "</span>")
        html.Append("       <div class='transfers_send_est w50 fl cl text-center'>")
        html.Append("           <label class='db form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Your Account") & "</label>")
        html.Append("           <label class='db small form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Estimated Amount") & "</label>")
        html.Append("           <span class='transfers_send_est_fiat db'>0.00</span>")
        html.Append("           <span class='transfers_send_est_coin db' style='display:none;'>0.00</span>")
        html.Append("           <span class='transfers_send_fee' style='display:none;'>--</span>")
        html.Append("       </div>") 'end transfers_send_est
        html.Append("       <span class='transfers_divide p-a'></span>")
        html.Append("       <div class='transfers_receive_est w50 fr cr text-center'>")
        html.Append("           <label class='db form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Recipient") & "</label>")
        html.Append("           <label class='db small form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Receiving Amount") & "</label>")
        html.Append("           <span class='transfers_receive_est_fiat db'>0.00</span>")
        html.Append("           <span class='transfers_receive_est_coin db' style='display:none;'>0.00</span>")
        html.Append("           <span class='transfers_receive_fee' style='display:none;'>--</span>")
        html.Append("       </div>") 'end transfers_receive_est
        html.Append("   </div>") 'end transfers_summary

        html.Append("</div>") 'end app_pop_bottom
        html.Append("</div>") 'end app_pop_content

        html.Append("</div>") 'end app_pop_wrap

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent("<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "</form>")
        Return res
    End Function

    Public Shared Function StartTransferValidate(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim errors As New List(Of DataItem)
        Dim enterdAmount As Decimal = Val(ReqParams("txtAmount"))
        Dim prefill As Integer = -Val(ReqParams("hPrefill"))
        Dim WalletFrom As Account = Nothing
        Dim WalletTo As Account = Nothing
        Dim Direction As eTransferDirection = Val(ReqParams("hSendType"))

        If ReqParams("cboFrom") <> "" AndAlso ReqParams("cboTo") <> "" Then
            WalletFrom = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FindAccount(CInt(ReqParams("cboFrom")))
            WalletTo = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FindAccount(CInt(ReqParams("cboTo")))
        Else 'if quickpay transfer,  walletFrom and walletTo is missing
            WalletFrom = SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet
        End If

        If WalletTo IsNot Nothing AndAlso WalletFrom.ID = WalletTo.ID Then errors.Add(New DataItem With {.ID = "cboTo", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "transferToItself")})
        If WalletTo IsNot Nothing AndAlso WalletFrom.Type = eAccountType.Exchange AndAlso WalletTo.Type = eAccountType.Exchange Then errors.Add(New DataItem With {.ID = "cboTo", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "tranferBetweenEx")})

        If errors.Count = 0 AndAlso ReqParams.AllKeys.FirstOrDefault(Function(x) x = "txtInvoiceID") IsNot Nothing Then

            'bitpay invoice payment
            Dim result = siteTransfer.ValidateBitpayInvoice(WalletFrom)
            errors = result.Errors

        ElseIf errors.Count = 0 Then
            '******* below code assumes that customer fiat = USD.  and coinCode = USDC
            '********
            Dim cboCurrency = Split(ReqParams("cboCurrency"), "-")
            Dim CoinCurrency As CryptoCoin = Nothing
            Try
                CoinCurrency = SessionBasket.CurrentVisitor.ActiveCustomer.Coin(cboCurrency(0), cboCurrency(1))
            Catch
            End Try

            If CoinCurrency Is Nothing Then
                errors.Add(New DataItem With {.ID = "cboCurrency", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "coinmissing")})
            End If

            If Direction = eTransferDirection.Receiving AndAlso WalletFrom.Type = eAccountType.Exchange Then
                errors.Add(New DataItem With {.ID = "cboFrom", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "exchangeDirection")})
            End If

            If errors.Count = 0 Then
                Dim fromAmount As Decimal
                If CoinCurrency.CoinCode = WalletFrom.CoinCode Then
                    fromAmount = enterdAmount
                Else
                    fromAmount = CDec(CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, WalletFrom.CoinCode, enterdAmount).GetAwaiter.GetResult)
                End If


                Dim usdcAmount As Decimal
                usdcAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(WalletFrom.CoinCode, "USDC", fromAmount).GetAwaiter.GetResult())

                If usdcAmount <= 50 Then
                    If WalletTo IsNot Nothing AndAlso (WalletFrom.CoinCode <> WalletTo.CoinCode OrElse WalletTo.Type = eAccountType.Exchange) Then
                        errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountMustBeMin")})
                    ElseIf ReqParams("hProfileID") <> "" Then
                        Dim Profile As DestinationProfile = SessionBasket.Profiles.Select("id=" & ReqParams("hProfileID")).Select(Function(x) New DestinationProfile(x))(0)
                        If ReservePoolMgr.ReserveType(Profile.Type, eTransactionType.Vendor, Profile.toAddress, WalletFrom.CoinCode, CoinCurrency.CoinCode, Profile.Anonymous, Profile.withdrawExchangeID) <> ReservePoolMgr.eReserveType.NoReserve Then
                            errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountMustBeMin")})
                        End If
                    End If
                End If

                Dim fees As Decimal = Val(ReqParams("hFee"))

                If WalletFrom.Type = eAccountType.IncomeWallet Then
                    Dim avail As Decimal = SessionBasket.CheckAvailableFunds(SessionBasket.CurrentVisitor.ActiveCustomer, WalletFrom, fromAmount, fees)
                    If avail < 0 Then
                        errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFunds") & LabelMgr.GetText(LabelMgr.eType.Label, "Maximum Amount") & ": " & Common.FormatAmount(WalletFrom.CoinCode, fromAmount + avail) & If(CoinCurrency.isFiat, "", "<br/>" & LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFundsExt") & Common.FormatAmount(WalletFrom.CoinCode, fromAmount))})
                    End If
                Else
                    If (WalletTo Is Nothing OrElse WalletTo.Type <> eAccountType.IncomeWallet) AndAlso fees > 0 Then
                        If WalletFrom.CoinCode.ToLower <> "btc" Then
                            Dim avail As Decimal = SessionBasket.CheckAvailableFunds(SessionBasket.CurrentVisitor.ActiveCustomer, WalletFrom, 0, fees)
                            If avail < 0 Then
                                errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughForFees").Replace("~FEE~", FormatCurrency(fees))})
                            End If
                        End If
                    End If
                    If errors.Count = 0 Then
                        Dim avail As Decimal = SessionBasket.CheckAvailableFunds(SessionBasket.CurrentVisitor.ActiveCustomer, WalletFrom, fromAmount, 0)
                        If avail < 0 Then
                            errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFunds") & LabelMgr.GetText(LabelMgr.eType.Label, "Maximum Amount") & ": " & Common.FormatAmount(WalletFrom.CoinCode, fromAmount + avail) & If(CoinCurrency.isFiat, "", "<br/>" & LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFundsExt") & Common.FormatAmount(WalletFrom.CoinCode, fromAmount))})
                        End If
                    End If
                End If

                If WalletTo.Type = eAccountType.InterestWalet AndAlso WalletFrom.CoinCode <> "USDC" Then
                    errors.Add(New DataItem With {.ID = "cboFrom", .Value = "USDC " & LabelMgr.GetText(LabelMgr.eType.Err, "coinRestriction")})
                End If
                If WalletFrom.Type = eAccountType.InterestWalet AndAlso WalletFrom.CoinCode <> WalletTo.CoinCode Then
                    errors.Add(New DataItem With {.ID = "cboFrom", .Value = "USDC " & LabelMgr.GetText(LabelMgr.eType.Err, "coinRestriction")})
                End If

                If WalletFrom.CoinCode.ToLower = "btc" AndAlso prefill >= 0 Then
                    Dim C As CryptoCoin
                    If WalletFrom.IsBB Then
                        C = SessionBasket.CurrentVisitor.ActiveCustomer.Coin(WalletFrom.Coins(0).bbCoinCode, "BB")
                    Else
                        C = SessionBasket.CurrentVisitor.ActiveCustomer.Coin(WalletFrom.Coins(0).coinCode, WalletFrom.Coins(0).network)
                    End If

                    Dim temp As Decimal = CDec(Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(If(WalletFrom.IsBB, WalletFrom.bbWallet, WalletFrom.Address), C)).GetAwaiter.GetResult())
                    Dim coinAmount As Decimal = temp / CDec(Math.Pow(10, C.Decimals))
                    Dim neededAmount As Decimal
                    If CoinCurrency.CoinCode.ToLower <> "btc" Then
                        neededAmount = CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, "USD", fromAmount).GetAwaiter.GetResult
                        neededAmount = CoinRates.GetAmountFromFiatAsync("BTC", "USD", neededAmount).GetAwaiter.GetResult
                    Else
                        neededAmount = fromAmount
                    End If

                    Dim btcFees As Decimal = Math.Round(CoinRates.GetAmountFromFiatAsync("BTC", "USD", GasMgr.NetworkFeeV2(WalletFrom.CoinCode, WalletFrom.Network, eTransferSpeed.Normal)).GetAwaiter.GetResult, 8)
                    If neededAmount > coinAmount Then
                        errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFunds") & LabelMgr.GetText(LabelMgr.eType.Label, "Maximum Amount") & ": " & coinAmount - btcFees & " " & CoinCurrency.CoinCode})
                    ElseIf neededAmount > coinAmount - btcFees Then
                        'todo need make warning
                        errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFundsWFee") & LabelMgr.GetText(LabelMgr.eType.Label, "Maximum Amount") & ": " & coinAmount - btcFees & " " & CoinCurrency.CoinCode})
                    End If
                End If

                If errors.Count = 0 Then
                    Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                    Dim tierDT As DataTable = DB.ExecuteDT(CN, "spGetCustomerTierValidation", New SqlParameter() {
                                                                                                    New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID),
                                                                                                    New SqlParameter("@amount", usdcAmount)})

                    If tierDT.Rows(0).Item(0).ToString <> "" Then
                        Dim requestLimit As String = ""
                        If SessionBasket.CurrentVisitor.ActiveCustomer.MasterUserID = SessionBasket.CurrentVisitor.User.ID Then
                            requestLimit = " <a href='#' onclick='requestTierLimit()'>" & LabelMgr.GetText(LabelMgr.eType.Label, "request tier increase") & "</a>"
                        End If
                        errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "accountTierError") & LabelMgr.GetText(LabelMgr.eType.Err, tierDT.Rows(0).Item(0).ToString) & requestLimit})
                    End If
                End If

                If errors.Count = 0 Then
                    Dim errorResponse = siteCommon.IsAuthenticatedV2(Request, "fundTransfer", usdcAmount, LabelMgr.GetText(LabelMgr.eType.Label, "Authentication Needed"))
                    If errorResponse IsNot Nothing Then
                        Return errorResponse
                    End If
                End If

            End If
        End If



        If errors.Count = 0 Then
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

    Public Shared Function StartTransfer(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim validateResponse = StartTransferValidate(Request)
        If validateResponse.StatusCode = Net.HttpStatusCode.OK Then
            Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
            Dim WalletFrom As Account = ActiveCustomer.Accounts.FindAccount(CInt(ReqParams("cboFrom")))
            Dim WalletTo As Account = ActiveCustomer.Accounts.FindAccount(CInt(ReqParams("cboTo")))
            Dim Direction As eTransferDirection = Val(ReqParams("hSendType"))
            Dim feeType As eFeeType = Val(ReqParams("hFeeType"))
            Dim Gurantee As Boolean = (ReqParams("hGuarantee") = "2")
            Dim prefill As Integer = Val(ReqParams("hPrefill"))
            Dim fees As Decimal = Val(ReqParams("hFee"))

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim Profile = SessionBasket.Profiles.Select("incomingTransfer=1", "id").Select(Function(x) New DestinationProfile(x))(0)

            Dim fromAddress As String
            Dim fromCoin As String
            Dim toAddress As String
            Dim toCoin As String
            Dim cboCurrency = Split(ReqParams("cboCurrency"), "-")

            If WalletFrom.Type = eAccountType.Exchange Then
                fromAddress = "accID:" & WalletFrom.ID
                fromCoin = WalletTo.CoinCode
                toAddress = WalletTo.Address
                toCoin = WalletTo.CoinCode
            ElseIf WalletTo.Type = eAccountType.Exchange Then
                toAddress = "accID:" & WalletTo.ID
                toCoin = WalletFrom.CoinCode
                fromAddress = WalletFrom.Address
                fromCoin = WalletFrom.CoinCode
            Else
                toAddress = WalletTo.Address
                toCoin = WalletTo.CoinCode
                fromAddress = WalletFrom.Address
                fromCoin = WalletFrom.CoinCode
            End If

            Dim CoinCurrency = ActiveCustomer.Coin(cboCurrency(0), cboCurrency(1))
            Dim fiatAmount As Decimal
            Dim amount As Decimal = Val(ReqParams("txtAmount"))
            If CoinCurrency.CoinCode = ActiveCustomer.fiatCode Then
                fiatAmount = amount
            Else
                fiatAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, ActiveCustomer.fiatCode, amount).GetAwaiter.GetResult())
            End If

            Dim holdPayment As TransactionsApprovalRule = SessionBasket.CustomerApprovalRule(ApprovalRule.eRuleType.Transaction, WalletFrom, ApprovalRule.eRuleTransactionType.Account, WalletTo.ID, fiatAmount)

            'Select Case WalletFrom.Type
            '    Case eAccountType.IncomeWallet, eAccountType.StorageWallet
            '        Dim reserveAmount As DataItem = ReservePoolMgr.CalculateReserveAmount(usdcAmount,
            '                                                                         SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode,
            '                                                                         Val(ReqParams("hFee")),
            '                                                                         If(fromCoin = toCoin, eDestinationProfileType.Wallet, eDestinationProfileType.Exchange),
            '                                                                         eTransactionType.Transfer,
            '                                                                         toAddress,
            '                                                                         fromCoin,
            '                                                                         toCoin,
            '                                                                         False,
            '                                                                         0)

            '        If reserveAmount.Value > 0 Then
            '            Dim ress As List(Of GlobalStaffing.ReserveAmount) = ReservePoolMgr.GetReserve(reserveAmount.ID, reserveAmount.Value, reserveAmount.Value3, True, 0)

            '            If ress Is Nothing Then
            '                Dim errors As New List(Of DataItem)
            '                errors.Add(New DataItem With {.ID = "critical", .Value = "Not enough reserve to cover full invoice balance"})

            '                Dim js As New Script.Serialization.JavaScriptSerializer()
            '                js.RecursionLimit = 500
            '                Dim resEr As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            '                resEr.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            '                Return resEr
            '            End If
            '        End If
            'End Select

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", 0))
            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Transfer))
            params.Add(New SqlParameter("@destinationProfileID", Profile.ID))
            params.Add(New SqlParameter("@fromWallet", fromAddress))
            params.Add(New SqlParameter("@toWallet", toAddress))
            params.Add(New SqlParameter("@fromCoinCode", fromCoin))

            Dim sendWyreWithdraw As Boolean = False
            If WalletFrom.Type = eAccountType.Exchange Then
                If SessionBasket.Apps.Select("id = " & WalletFrom.AppID)(0)("exchangeID") = eExchangeType.SendWyre Then 'wyre withdraw fees are always included into amount
                    sendWyreWithdraw = True
                End If
            End If

            If CoinCurrency.isFiat = False AndAlso (Direction = eTransferDirection.Sending OrElse Gurantee OrElse feeType = eFeeType.GlossBased) Then
                Dim convertedAmount As Decimal

                If prefill > 0 AndAlso prefill < 100 Then
                    convertedAmount = SessionBasket.AvailableFunds(ActiveCustomer.ID, WalletFrom.Address, WalletFrom.CoinCode).availableCoin

                    If WalletFrom Is ActiveCustomer.EntryWallet AndAlso sendWyreWithdraw = False Then
                        Dim cf = SessionBasket.CheckFeeFunds(ActiveCustomer, fees, 0, 0, 0)
                        Select Case cf("result")
                            Case "confirm", "success"
                                If WalletFrom.CoinCode = "USDC" Then
                                    convertedAmount -= cf("needed")
                                Else
                                    convertedAmount -= CDec(CoinRates.GetAmountFromCoinAsync("USDC", WalletFrom.CoinCode, cf("needed")).GetAwaiter.GetResult)
                                End If
                        End Select
                    End If

                    If sendWyreWithdraw = False Then
                        If WalletFrom.CoinCode = "ETH" OrElse WalletFrom.CoinCode = "BTC" Then
                            Dim maxGasSpeed As String
                            Select Case Val(ReqParams("cboSpeed"))
                                Case eTransferSpeed.Safe : maxGasSpeed = "safeLow"
                                Case eTransferSpeed.Normal : maxGasSpeed = "average"
                                Case eTransferSpeed.Fast : maxGasSpeed = "fast"
                                Case eTransferSpeed.Urgent : maxGasSpeed = "fastest"
                                Case eTransferSpeed.Immediate : maxGasSpeed = "fastest"
                                Case Else : maxGasSpeed = Nothing
                            End Select
                            Dim vault As New VaultClient.DataManager(Nothing) With {
                                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                            Dim privateKey = vault.GetString(0, New VaultClient.StorageKey(WalletFrom.PrivateKeyID))

                            Dim Coin = ActiveCustomer.Coin(WalletFrom.CoinCode, WalletFrom.Network)
                            Dim gas = CDec(GlobalStaffingCrypto.Crypto.GetEstimateTransactionFeeAsync(privateKey, toAddress, Coin, convertedAmount * CDec(Math.Pow(10, Coin.Decimals)), maxGasSpeed).GetAwaiter.GetResult)
                            If Coin.isBtcBlockchain Then
                                convertedAmount -= gas / CDec(Math.Pow(10, Coin.Decimals))
                            ElseIf Coin.isEthBlockchain Then
                                convertedAmount -= gas / CDec(Math.Pow(10, Coin.Decimals))
                            End If
                        End If
                    End If

                    convertedAmount = convertedAmount * prefill / 100
                    fiatAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, ActiveCustomer.fiatCode, convertedAmount).GetAwaiter.GetResult())
                ElseIf prefill = 100 Then
                    convertedAmount = -100
                Else
                    If CoinCurrency.CoinCode = WalletFrom.CoinCode Then
                        convertedAmount = amount
                    Else
                        convertedAmount = CDec(CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, WalletFrom.CoinCode, amount).GetAwaiter.GetResult)
                    End If
                End If

                params.Add(New SqlParameter("@fromAmount", convertedAmount))
                params.Add(New SqlParameter("@fromAmountFixed", 1))
                If Direction = eTransferDirection.Sending OrElse feeType = eFeeType.GlossBased Then
                    params.Add(New SqlParameter("@toAmount", GlobalStaffing.CoinRates.GetAmountFromFiatAsync(toCoin, ActiveCustomer.fiatCode, fiatAmount).GetAwaiter.GetResult))

                    If feeType = eFeeType.GlossBased Then
                        params.Add(New SqlParameter("@toAmountFixed", 1))
                    End If
                End If
            End If
            If CoinCurrency.isFiat = False AndAlso (Direction = eTransferDirection.Receiving OrElse Gurantee) Then
                If prefill > 0 Then
                    Throw New Exception("use case not supported")
                End If
                Dim convertedAmount As Decimal
                If CoinCurrency.CoinCode = WalletTo.CoinCode Then
                    convertedAmount = amount
                Else
                    convertedAmount = CDec(CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, WalletTo.CoinCode, amount).GetAwaiter.GetResult)
                End If
                params.Add(New SqlParameter("@toAmount", convertedAmount))
                params.Add(New SqlParameter("@toAmountFixed", 1))
                If Direction = eTransferDirection.Receiving Then
                    params.Add(New SqlParameter("@fromAmount", GlobalStaffing.CoinRates.GetAmountFromFiatAsync(fromCoin, ActiveCustomer.fiatCode, fiatAmount).GetAwaiter.GetResult))
                End If
            End If
            If CoinCurrency.isFiat Then
                If prefill > 0 Then
                    Throw New Exception("use case not supported")
                End If

                Dim convertedAmount As Decimal = GlobalStaffing.CoinRates.GetAmountFromFiatAsync(fromCoin, ActiveCustomer.fiatCode, fiatAmount).GetAwaiter.GetResult

                params.Add(New SqlParameter("@toAmount", GlobalStaffing.CoinRates.GetAmountFromFiatAsync(toCoin, ActiveCustomer.fiatCode, fiatAmount).GetAwaiter.GetResult))
                params.Add(New SqlParameter("@fromAmount", convertedAmount))
            End If
            params.Add(New SqlParameter("@fromAmountFiat", fiatAmount))
            params.Add(New SqlParameter("@toAmountFiat", fiatAmount))
            params.Add(New SqlParameter("@toCoinCode", toCoin))

            params.Add(New SqlParameter("@confirmStatus", If(holdPayment Is Nothing, eTransactionStatus.Pending, eTransactionStatus.AdminConfirmation)))
            params.Add(New SqlParameter("@confirmDate", Now))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@transactionSpeeed", Val(ReqParams("cboSpeed"))))
            If holdPayment IsNot Nothing Then
                If holdPayment.Rule IsNot Nothing Then
                    params.Add(New SqlParameter("@approveRuleId", holdPayment.Rule.ID))
                End If
                params.Add(New SqlParameter("@approveById", holdPayment.ApproveBy1aID))
            End If


            Dim client As New ExchangeService.TokensExchangeServiceClient
            Dim res As DateTime = client.GetEstimatedFinishDate(fiatAmount, 1)
            Dim span As New TimeSpan(res.Ticks)
            span = span.Subtract(New TimeSpan(Now.Ticks))
            params.Add(New SqlParameter("@timeToComplete", span.Ticks))
            params.Add(New SqlParameter("@estimateFee", fees))
            params.Add(New SqlParameter("@network", WalletTo.Network))
            params.Add(New SqlParameter("@fromNetwork", WalletFrom.Network))

            If Profile.exchangeProviderType > 0 Then
                params.Add(New SqlParameter("@exchangeProviderType", Profile.exchangeProviderType))
            ElseIf ActiveCustomer.allowSystemExchange Then
                params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))
            Else
                params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.Defi))
            End If

            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))
            If WalletFrom.IsBB Then
                params.Add(New SqlParameter("@fromWalletBB", WalletFrom.bbWallet))
            End If
            If WalletTo.IsBB Then
                params.Add(New SqlParameter("@toWalletBB", WalletTo.bbWallet))
            End If

            Dim DT As DataTable = Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(params, False)
            Dim transactionID As Integer = DT.Rows(0).Item("id")

            'Dim reserves As List(Of GlobalStaffing.ReserveAmount) = ReservePoolMgr.ReserveLock(SessionBasket.CurrentVisitor.ActiveCustomer.ID, SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID)
            'If reserves IsNot Nothing Then
            '    ReservePoolMgr.SaveReserveLock(transactionID, reserves)
            '    ReservePoolMgr.ReserveLock(SessionBasket.CurrentVisitor.ActiveCustomer.ID, 0) = Nothing
            '    'ReservePoolMgr.ResetPool(SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID)
            'End If

            SessionBasket.ResetAvailableFunds(ActiveCustomer.ID, WalletFrom.Address, WalletFrom.CoinCode)

            Notifications.SendPaymentNotification(WalletTo.Name, fiatAmount, transactionID, "", holdPayment)
        End If

        Return validateResponse
    End Function

    Public Shared Function GetRecent(Request As HttpRequestMessage) As HttpResponseMessage
        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(js.Serialize(GetRecentTransactions), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetRecentTransactions() As Dictionary(Of String, Object)
        Dim output As New Dictionary(Of String, Object)
        Dim transactions As New List(Of DataItem)

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim html As New StringBuilder
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@fromDt", Today.AddMonths(-1)))
        params.Add(New SqlParameter("@type", -1))
        params.Add(New SqlParameter("@recCount", 30))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactions", params.ToArray)
        Dim marginB As String = ""
        If DT.Rows.Count > 15 Then
            marginB = "mb-3"
        End If

        Dim isMobile = Web.HttpContext.Current.Request.Browser.IsMobileDevice

        'If isMobile = False Then
        '    html.Append("<span class='h6 t-6 mb-3 db mh5 mAlignCenter scaleInSlight'>Recent Transactions</span>")
        'End If
        'html.Append("<div class='grid_regular w_recenttbl scaleInSlight_2 " & marginB & "'>")
        'html.Append(
        '            "    <Table id='rTransTbl' Class=""cell-valignMiddle shadow_m"">" &
        '            "        <thead>" &
        '            "            <th >Date</th>" &
        '            "            <th Class=""d-none d-sm-table-cell"">Account</th>" &
        '            "            <th >Recipient</th>" &
        '            "            <th Class=""text-right"">Amount</th>" &
        '            "        </thead>" &
        '            "        <tbody data-show-all=""0"">")
        'Dim pending As Boolean = False

        'If DT.Rows.Count = 0 Then
        '    html.Append("<tr><td colspan='4' style='text-align:center;'><span>No Recent Transactions</span></td></tr>")
        'Else
        '    For Each R As DataRow In DT.Rows
        '        If R("Type") = 9 AndAlso Val(R("fromAmountFiat").ToString) = 0 Then
        '            'floating wallet archive transaction
        '            Continue For
        '        End If

        '        Dim W As Account
        '        Dim amount As String = ""
        '        If R("type") = 8 Then 'refund
        '            W = SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet
        '            amount = "<span class='text-primary'>" & FormatCurrency(R("fromAmountFiat").ToString) & "</span>"
        '        Else
        '            W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) String.Compare(x.Address, R("fromWallet").ToString, True) = 0)
        '            If W IsNot Nothing Then
        '                amount = FormatCurrency(Val(R("fromAmountFiat").ToString)).Replace("$", "-$")
        '            Else
        '                W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) String.Compare(x.Address, R("toWallet").ToString, True) = 0)
        '                If W IsNot Nothing Then
        '                    amount = "<span class='text-primary'>" & FormatCurrency(R("fromAmountFiat").ToString) & "</span>"
        '                End If
        '            End If
        '        End If
        '        If W Is Nothing Then
        '            Continue For
        '        End If
        '        Select Case R("confirmStatus")
        '            Case eTransactionStatus.Complete, eTransactionStatus.Cancelled, eTransactionStatus.Unknown
        '                If pending Then
        '                    pending = False
        '                    html.Append("<tr>" &
        '                        "                <td colspan='4' style='background: #f8f8f9; padding:3px;'><hr style='border-top: 3px solid rgba(0, 0, 0, 0.1); margin-top:0px; margin-bottom:0px;'/></td>" &
        '                        "           </tr>")
        '                End If
        '            Case Else
        '                pending = True
        '        End Select
        '        html.Append("<tr Class=""gridRow"" onclick=""gridToggleRow(this)"" data-id='" & R("ID") & "' data-time='" & CDate(R("createDate")) & "'>" &
        '            "                <td>" & CDate(R("createDate")).ToShortDateString & "</td>" &
        '            "                <td Class= ""d-none d-sm-table-cell"">" & W.DisplayName & "</td>" &
        '            "                <td>" &
        '            "                  <span Class='w_rcnt_ac_n'>" & LabelMgr.GetText(LabelMgr.eType.Label, R("name").ToString, R("name").ToString) & "</span>" &
        '                               If(R("description").ToString <> "", "<span class='w_rcnt_ac_v muted smaller'>" & R("description").ToString & "</span>", "") &
        '                               If(R("exchangeData").ToString <> "", "<div class='w_rcnt_ac_code muted'><span data-cb>" & R("exchangeData").ToString & "</span></div>", "") &
        '            "                </td>" &
        '            "                <td Class=""nowrap text-right""" & If(pending, "data-tooltip=""" & SessionBasket.ProcessingState(R, True, False) & """", """") & ">")
        '        If pending Then
        '            html.Append("<span class='w_rcnt_pendinglbl " & If(R("confirmStatus").ToString() = "3", "me-3", "") & "'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Pending") & "</span>")
        '            If Val(R("confirmStatus")) = eTransactionStatus.ProcessingInt Then
        '                html.Append(SessionBasket.ProcessingState(R, True, False))
        '            End If
        '        ElseIf val(R("confirmStatus")) = eTransactionStatus.Cancelled Then
        '            html.Append("<span class='w_rcnt_pendinglbl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancelled") & "</span>")
        '        End If
        '        html.Append("           <span class='fr cb'>" & amount & "</span>" &
        '            "               </td>" &
        '            "           </tr>")

        '        transactions.Add(New DataItem With {
        '                    .ID = R("id"),
        '                    .Value = CDate(R("createDate")),
        '                    .Value2 = If(pending, "pending", If(Val(R("confirmStatus")) = eTransactionStatus.Cancelled, "cancelled", "complete"))
        '        })
        '    Next
        'End If

        'html.Append(
        '              "        </tbody>" &
        '              "    </table>")
        'If DT.Rows.Count > 15 Then
        '    html.Append("<div class=""AlignCenter p10 rcntTrBtn""><a href=""javascript:void(0)"" class=""btn btn-info btn-xxs round t-6"" onclick=""showMoreRecentTransactions(this)"">See more</a></div>")
        'End If
        'html.Append("</div>") 'end grid_regular

        output.Add("html", html.ToString)
        output.Add("list", transactions)
        Return output
    End Function
End Class
