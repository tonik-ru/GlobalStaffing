Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization

Public Class siteGiftCards
    Public Shared Function GetCard(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim defaultProfile As String = "Gift Card " & ReqParams("hcard")
        Dim profileExists As Boolean = SessionBasket.Profiles.Select("name='" & defaultProfile & "'").Count > 0

        If SessionBasket.CurrentVisitor.ActiveCustomer.OutgoingAgreements AndAlso profileExists = False Then
            Dim errors As New List(Of DataItem)

            errors.Add(New DataItem With {.ID = "critical", .Value = "Please create profile for " & ReqParams("hcard") & " and try again.  Profile name must be [" & defaultProfile & "]"})

            Dim resE As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            Dim js As New Script.Serialization.JavaScriptSerializer()
            resE.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return resE
        Else
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            res.Content = New StringContent(BuildCardBox(profileExists))
            Return res
        End If
    End Function

    Private Shared Function ItemWalletName(DisplayName As String)
        Dim WalletName As String = DisplayName

        If WalletName.Length > 35 Then
            Dim WalletNum = Regex.Match(DisplayName, "(\([^)]*\))[^(]*$")
            WalletName = DisplayName.Substring(0, 31 - WalletNum.Length) & "... " & WalletNum.Value
        End If

        Return WalletName
    End Function

    Private Shared Function BuildCardBox(profileExists As Boolean)
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim html As New StringBuilder
        Dim card As GiftCard = SessionBasket.GiftCards.FirstOrDefault(Function(x) x.name = Web.HttpContext.Current.Server.UrlDecode(ReqParams("hcard")))

        Dim amountBox As New StringBuilder
        Dim amountBoxInput As String = ""
        Dim amounts As String = ""
        Dim inputWallet As Account = SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet
        If card.minAmount = 0 AndAlso card.maxAmount = 0 Then
            'amounts = "<span class='gcAvAmounts'><span>Available amounts:</span>" & Join(card.amount.Select(Function(x) FormatCurrency(x)).ToArray, ", ") & "</span>"
            amounts = ""
            amountBoxInput = "<select id='gcAmountDropdown' class='form-select req' onchange='gcAmountDD()'>
                    <option value='0' disabled selected>Select Amount...</option>
                    " & Join(card.amount.Select(Function(x) "<option value='" & x & "'>" & FormatCurrency(x) & "</option>").ToArray, ", ") & "
                </select>
                <input type='hidden' id='txtAmount' name='txtAmount' value='' onkeyup='tc(""giftcard"", event)' onchange='tc(""giftcard"", event)'/>"
        Else
            amounts = "<span class='gcAvAmounts'>
                            From: " + FormatCurrency(card.minAmount) & " – " & FormatCurrency(card.maxAmount) & "
                       </span>"


            amountBoxInput = "<input inputmode='decimal' name='txtAmount' id='txtAmount' autocomplete='off' type='number' class='form-control req' placeholder='Amount' onkeyup='tc(""giftcard"", event)' onchange='tc(""giftcard"", event)'>"
            'amountBoxInput = "<input inputmode='decimal' type='number' name='txtAmount' id='txtAmount' class='form-control req' placeholder='Enter amount' onchange='calculateTotal(this)' onkeyup='calculateTotal(this)' min='" & card.minAmount & "' max='" & card.maxAmount & "' />"

        End If

        amountBox.Append("<span class='transferFunds_lbl fl cl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Amount") & "</span>")


        Dim dd As String = ""
        Dim fromCurrency As String = "USDC"
        Dim fromCurrencyFull As String = "USDC-ETH"
        For Each C As GlobalStaffingCrypto.CryptoCoin In SessionBasket.CurrentVisitor.ActiveCustomer.PublicCoins
            'allow only USDC for now...
            If C.CoinCode = "USDC" Then
                dd &= "<a href='javascript:void(0)' class='gs_cm_item' value='" & C.CoinCode & "-" & C.CoinCode & "' data-assetType='crypto' data-decimals='" & C.RoundingDigits & "' onclick='tc(""giftcard"", ""switch"", this)'>" & C.CoinCode & "</a>"
                Exit For
            End If
        Next
        'dd &= "<a href='javascript:void(0)' class='gs_cm_item' value='" & SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode & "' data-assetType='fiat' data-decimals='" & CryptoCoin.RoundingDigits(SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode) & "' onclick='tc(""giftcard"", ""switch"", this)'>" & SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode & "</a>"
        dd = "<div class='gsContextMenu transAssetsMenu hasTitle minWa' onclick='gsContextMenu(this,event)' data-dropdown  data-update='cboCurrency' data-update2='CoinCurrency' data-open-pos='left middle' data-selectclose>
                <span>" & fromCurrency & "</span>
                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast transAssetsOpt'>
                    <span class='gs_cm_title'>Select an Asset</span>" & dd & "
                </div>
              </div>"
        amountBox.Append("<div class='mod_input_w_dd s__2 transfers_amount_box mb-4'>")
        amountBox.Append("<span class='txtAmountWrap w100'>")
        amountBox.Append(amountBoxInput)
        amountBox.Append("</span>
                    " & dd & "
                </div>")
        amountBox.Append("<input type='hidden' name='hSendType' id='hSendType' value='2'/>
                    <input type='hidden' name='hFeeType' id='hFeeType' value=''/>")


        Dim gExtraHTML As New StringBuilder
        gExtraHTML.Append("<div class='row mb-4'>")
        If profileExists Then
            gExtraHTML.Append(" <div class='col col-6 col_Guarantee'>")
            gExtraHTML.Append("     <span class='transferFunds_lbl'>Anonymous
                                    <a href ='javascript:void(0)' class='gridEdit-infoBtn' onclick=""overlayBoxInnerPopup('" & LabelMgr.GetText(LabelMgr.eType.Help, "profilePrivacyInfo") & "', '" & LabelMgr.GetText(LabelMgr.eType.Label, "Anonymous") & "', false)"" data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='ui/assets/content/icons/icons.svg#icon-help-circled'></use></svg></a>
                                </span>")
            gExtraHTML.Append("     <div class='gsContextMenu transAssetsMenu' onclick='gsContextMenu(this,event)' data-dropdown  data-update='cboAnonymous' data-selectclose>
                                    <span>Off</span>
                                    <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                        <a href='javascript:void(0)' value='0' class='gs_cm_item'>Off</a>
                                        <a href='javascript:void(0)' value='1' class='gs_cm_item'>Exchange</a>
                                        <a href='javascript:void(0)' value='2' class='gs_cm_item'>Monero</a>
                                    </div>
                                </div>")
            gExtraHTML.Append(" <select class='form-select dn' id='cboAnonymous' name='cboAnonymous' onchange='tc(""giftcard"", ""switch"")'>
                                    <option value='0' selected>Off</option>
                                    <option value='1'>Exchange</option>
                                    <option value='2'>Monero</option>
                                </select>")
            gExtraHTML.Append(" </div>") 'end col_Guarantee
        End If
        gExtraHTML.Append("   <div class='col col-" & If(profileExists, "6", "12") & " col_Speed'>")
        gExtraHTML.Append("       <span class='transferFunds_lbl'>Transfer Speed
                                <a href ='javascript:void(0)' class='gridEdit-infoBtn' data-tooltip='Faster transaction will require more fee.<table class=""w100 styled tiny pl0 pr0 mt-2 mb-2""><tr><td><b>Slow</b></td><td>up to 12 hours</td></tr><tr><td><b>Average</b></td><td>up to 6 hours</td></tr><tr><td><b>Fast</b></td><td>up to 2 hour</td></tr><tr><td><b>Fastest</b></td><td>up to 30 min</td></tr><tr><td><b>Immediate</b></td><td>as fast as possible (under 2 min)</td></tr></table>' data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='ui/assets/content/icons/icons.svg#icon-help-circled'></use></svg></a>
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
                            <select id='cboSpeed' name='cboSpeed' class='d-none' onchange='tc(""giftcard"", ""switch"")'>
                                <option value='1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Slow") & "</option>
                                <option value='2'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Average") & "</option>
                                <option value='3' selected>" & LabelMgr.GetText(LabelMgr.eType.Label, "Fast") & "</option>
                                <option value='4'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Very Fast") & "</option>
                            </select>
                            ")
        gExtraHTML.Append("   </div>") 'end col_Speed
        gExtraHTML.Append("</div>") 'end row














        Dim instructions As Boolean = card.redeemUrl <> "" OrElse card.redeemInstructions <> ""
        Dim description As Boolean = card.description <> ""
        Dim terms As Boolean = card.terms <> ""

        Dim securityType As String = SessionBasket.CurrentVisitor.User.SecurityType

        html.Append("<div class='editModuleBody transfers_ob gcard widget ns no-edge'>")
        html.Append("
            <form name='frmEdit' id='frmEdit' autocomplete='off'>
            <div class='app_pop_wrap'>
        
                <div class='app_pop_hdr d-none mdb'><img src='ui/assets/content/icons/app/gift-card.svg' alt='New Gift Card' class='mSleek_appIcon' /><h2 class='mSleek_title'>New Gift Card</h2></div>")

        html.Append("<div class='app_pop_content'>

                <div class='cardInstructonsBox animated slideInLeft text-left'>
                    <div class='gcInstructions' data-id=""spanC" & card.name & """>
                       <a href='javascript:void(0)' class='gc-info-close' onclick='gcInfoClose()'><svg class='icon-angle-down r90'><use xlink:href='ui/assets/content/icons/icons.svg#icon-angle-down'></use></svg> Close</a>
                       <a class='gcLnkToIss' target='_blank' href='http://" & card.website & "'>" & card.name & "</a>
                       <div class='switch_tabs_component'>
                           <div class='switch_tabs'>
                               " & If(instructions, "<a class='switch_tab active' data-id='inst'>Instructions</a>", "") & "
                               " & If(description, "<a class='switch_tab " & If(instructions = False, "active", "") & "' data-id='desc'>Description</a>", "") & "
                               " & If(terms, "<a class='switch_tab " & If(instructions = False AndAlso description = False, "active", "") & "' data-id='term'>Terms</a>", "") & "
                           </div>
                           <div class='switch_tabs_content'>
                               <div class='switch_tab_box " & If(instructions, "active", "") & "' id='inst'>" & If(card.redeemUrl <> "", "Redeem at: " & card.redeemUrl, card.redeemInstructions) & "</div>
                               <div class='switch_tab_box " & If(instructions = False AndAlso description, "active", "") & "' id='desc'>" & card.description & "</div>
                               <div class='switch_tab_box " & If(instructions = False AndAlso description = False AndAlso terms, "active", "") & "' id='term'>" & card.terms & "</div>
                           </div>
                       </div>
                    </div>
                </div>

                <div id='gcCardInfo' class='gcCardInfo'>
                    <div class='p-r cardImgWrapBox'>
                        <img class='gc_cardimg' src='" + card.cardImage + "' />
                        <img class='gc_cardlogoimg' src='" + card.icon + "' />
                        <div class='p-a cardInfoBar'><a href='javascript:void(0)' onclick='gcPopupMoreInfo()' class='h-primary'>More Information</a><a href='https://www." + card.website + "' target='_blank' class='h-primary'>Website</a></div>
                    </div>
                        <div class='cardInfoBar_name'><span class='h3 text-break'>" + card.name + "</span>")
        If amounts <> "" Then
            html.Append("<span class='h5'>" + amounts + "</span>")
        End If
        html.Append("</div>")
        html.Append("</div>")


        html.Append("<div class='gc-popenter'>")


        html.Append("<span class='transferFunds_lbl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "From Account") & "</span>")
        html.Append("<div class='gsContextMenu funds_show s__2 from  mb-4' onclick='gsContextMenu(this,event)' data-dropdown data-update='cboFrom'>")
        Dim fromOpt As String = ""
        Dim fromOpt2 As String = ""
        Dim initTitle As String = LabelMgr.GetText(LabelMgr.eType.Label, "Select account")
        Dim fromID = ""
        Dim count As Integer = 0
        For Each X As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
            If X.isCreditAccount Then Continue For
            If count = 0 Then
                fromID = X.ID
            End If
            If X.IsTransferAllowed Then
                Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.AllCoins.Select(Function(c) c.Value).ToList.FindCoin(X.CoinCode, X.Network)
                Dim item = SessionBasket.AvailableFunds(SessionBasket.CurrentVisitor.ActiveCustomer.ID, X.Address, X.CoinCode)
                Dim balance As Decimal = item.availableFiat
                Dim coinBalance As Decimal = Math.Round(CDec(item.availableCoin), coin.RoundingDigits)
                Dim coinText As String = FormatCurrency(balance) & If(coin.isStableCoin, "", " (" & coinBalance & " " & X.CoinCode & ")")

                fromOpt &= ("<option value='" & X.ID & "' " & If(count = 0, " selected='selected'", "") & " data-asset='" & X.CoinCode & "-" & X.Network & "' data-av='" & balance & "'>" & X.DisplayName & "</Option>")
                fromOpt2 &= ("<span class='gs_cm_item " & If(count = 0, "active", "") & "' value='" & X.ID & "' ><span class='tf_bn'>" & ItemWalletName(X.DisplayName) & "</span><span class='tf_ba'>" & coinText & "</span></span>")
                If count = 0 Then
                    fromCurrency = X.CoinCode
                    fromCurrencyFull = X.CoinCode & "-" & X.Network

                    initTitle = "<span class='tf_bn'>" & X.DisplayName & "</span><span class='tf_ba'>" & coinText & "</span>"
                End If
            End If
            count += 1
        Next
        If fromCurrency = "" Then
            fromCurrency = SessionBasket.CurrentVisitor.ActiveCustomer.coinCode
            fromCurrencyFull = fromCurrency & If(fromCurrency = "BTC", "BTC", "ETH")
        End If
        html.Append("<span>" & initTitle & "</span>")
        html.Append("<div Class='gs_cmw animated fadeIn m-slideInUp animated-fast'>")
        html.Append(fromOpt2)
        html.Append("</div></div>") 'end gs_cmw and gsContextMenu
        html.Append("<select id='cboFrom' name='cboFrom' class='form-select d-none' onchange='tc(""fromaccount"", ""switch"")'>" & fromOpt & "</select>")


        html.Append(amountBox.ToString)


        html.Append(gExtraHTML.ToString)


        html.Append("<input type='hidden' id='hFee' name='hFee' />
                    <input type='hidden' id='hFeeReplenish' name='hFeeReplenish' value='0' />
                    <input type='hidden' id='hTransactionAmount' name='hTransactionAmount' value='' />
                    <input type='hidden' name='fromID' id='fromID' value='" & inputWallet.ID & "'/>
                    <input type='hidden' name='toID' id='toID' value='1'/>
                    <input type='hidden' name='CoinFrom' id='CoinFrom' value='" & fromCurrencyFull & "'/>
                    <input type='hidden' name='CoinTo' id='CoinTo' value='" & fromCurrencyFull & "'/>
                    <input type='hidden' name='cboCurrency' id='cboCurrency' value='" & fromCurrencyFull & "'/>
                    <input type='hidden' name='CoinCurrency' id='CoinCurrency' value='" & fromCurrencyFull & "'/>
                    <input type='hidden' id='hCard' name='hCard' value='" & card.name & "' />")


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

        html.Append("</div>") 'end gc-popenter


        html.Append("</div>") 'end app_pop_content
        html.Append("</div>") 'end app_pop_wrap
        html.Append("</form>")
        html.Append("</div>") 'end editModuleBody

        html.Append("<div class='editModuleFooter widget minimal'>")
        html.Append("<a href='javascript:void(0)' id='initiateTransferBtn' class='btn btn-primary' onclick='pa(""creategc"");'>Create a Card</a>")
        html.Append("<a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a>")
        html.Append("</div>") 'end editModuleFooter

        Return html.ToString
    End Function

    Private Shared Function GetProfile() As DestinationProfile
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        If ReqParams("hcard") = "" Then
            Throw New Exception("Card is not defined")
        End If

        Dim card As GiftCard = SessionBasket.GiftCards.FirstOrDefault(Function(x) x.name = ReqParams("hcard"))

        Dim rows As DataRow()
        Dim defaultProfile As String = "Gift Card " & ReqParams("hcard")
        rows = SessionBasket.Profiles.Select("name='" & defaultProfile & "' and type = " & card.ProfileType)

        If rows.Count > 0 Then
            Return New DestinationProfile(rows(0))
        Else

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim privateAddressID As Integer = 0
            Dim publicAddressID As Integer = 0
            Dim params As List(Of SqlParameter)
            Dim DT As DataTable
            Dim addressCreated As Boolean = False

            rows = SessionBasket.Addresses.Select("type=1 and name = 'Gift Card'")
            If rows.Count > 0 Then
                privateAddressID = rows(0)("id")
            Else
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@company", "Gift Card"))
                params.Add(New SqlParameter("@address1", ""))
                params.Add(New SqlParameter("@address2", ""))
                params.Add(New SqlParameter("@city", ""))
                params.Add(New SqlParameter("@state", ""))
                params.Add(New SqlParameter("@zip", ""))
                params.Add(New SqlParameter("@country", ""))
                params.Add(New SqlParameter("@name", "Gift Card"))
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

            rows = SessionBasket.Addresses.Select("type=2 and name = 'Gift Card'")
            If rows.Count > 0 Then
                publicAddressID = rows(0)("id")
            Else
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@company", "Gift Card"))
                params.Add(New SqlParameter("@address1", ""))
                params.Add(New SqlParameter("@address2", ""))
                params.Add(New SqlParameter("@city", ""))
                params.Add(New SqlParameter("@state", ""))
                params.Add(New SqlParameter("@zip", ""))
                params.Add(New SqlParameter("@country", ""))
                params.Add(New SqlParameter("@name", "Gift Card"))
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
            params.Add(New SqlParameter("@Type", card.ProfileType))
            params.Add(New SqlParameter("@destinationWallet", "card:" & ReqParams("hcard")))
            params.Add(New SqlParameter("@toCoinCode", "USDC"))
            params.Add(New SqlParameter("@AnonymousType", 0))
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

    Public Shared Function GetFees(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim WalletFrom As Account = Nothing
        If ReqParams("cboFrom") <> "" Then
            WalletFrom = ActiveCustomer.Accounts.FindAccount(CInt(ReqParams("cboFrom")))
        Else
            WalletFrom = ActiveCustomer.EntryWallet
        End If

        Dim CoinFrom = ActiveCustomer.Coin(WalletFrom.CoinCode, WalletFrom.Network)

        Dim CoinTo = ActiveCustomer.Coin("USDC", "ETH")

        Dim speed As eTransferSpeed = Val(ReqParams("cboSpeed"))
        Dim cboCurrency = Split(ReqParams("cboCurrency"), "-")
        Dim CoinCurrency = ActiveCustomer.Coin(cboCurrency(0), cboCurrency(1))
        If CoinCurrency Is Nothing Then
            CoinCurrency = New CryptoCoin With {.CoinCode = If(cboCurrency(0) = "USD", "USDC", cboCurrency(0)), .Network = cboCurrency(1)} 'TODO Nick check if coin's Network is accessable to use it
        End If

        Dim amount As Decimal = ReqParams("txtAmount")
        Dim fiatFeesSending As Decimal
        Dim fiatFeesReceiving As Decimal
        Dim fiatAmount As Decimal
        Dim usdAmount As Decimal
        If CoinCurrency.CoinCode = "USD" OrElse CoinCurrency.CoinCode = "USDC" Then
            usdAmount = Val(ReqParams("txtAmount"))
        Else
            usdAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, "USDC", ReqParams("txtAmount")).GetAwaiter.GetResult())
        End If

        Dim fees As FeeInfo = SessionBasket.GetTransferFee(
                                        ActiveCustomer,
                                        WalletFrom,
                                        Nothing,
                                        GetProfile.ID,
                                        "",
                                        CoinFrom,
                                        amount,
                                        CoinCurrency,
                                        CoinTo,
                                        usdAmount,
                                        True,
                                        speed,
                                        eTransferDirection.Receiving, False, False, eExchangeProviderType.SystemExchange, 0, 0, 0).FirstOrDefault(Function(x) x.Choosen)

        If CoinCurrency.CoinCode = "USD" OrElse CoinCurrency.CoinCode = "USDC" Then
            fiatAmount = usdAmount
            fiatFeesSending = fees.SendingFee
            fiatFeesReceiving = fees.ReceivingFee
        Else
            fiatAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync("USDC", ActiveCustomer.fiatCode, usdAmount).GetAwaiter.GetResult())
            fiatFeesSending = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync("USDC", ActiveCustomer.fiatCode, fees.SendingFee).GetAwaiter.GetResult())
            fiatFeesReceiving = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync("USDC", ActiveCustomer.fiatCode, fees.ReceivingFee).GetAwaiter.GetResult())
        End If

        If fiatFeesSending < 5 Then
            fiatFeesSending = Math.Round(fiatFeesSending * 1.15 * 100) / 100
        End If

        Dim output As New Dictionary(Of String, String)

        output.Add("fromAmountFiat", fiatAmount)
        output.Add("fromAmount", CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinFrom.CoinCode, ActiveCustomer.fiatCode, fiatAmount).GetAwaiter.GetResult()))
        output.Add("fromAmountFiatTotal", fiatAmount + fiatFeesSending)
        output.Add("fromFees", fiatFeesSending)

        output.Add("toAmountFiat", fiatAmount)
        output.Add("toAmount", amount)
        output.Add("toAmountFiatTotal", fiatAmount - fiatFeesReceiving)
        output.Add("toFees", fiatFeesReceiving)

        output.Add("fromID", WalletFrom.ID)
        output.Add("toID", "0")
        output.Add("CoinFrom", CoinFrom.CoinCode & "-" & CoinFrom.Network)
        output.Add("CoinTo", CoinTo.CoinCode & "-" & CoinTo.Network)
        output.Add("CoinCurrency", CoinCurrency.CoinCode & "-" & CoinCurrency.Network)
        output.Add("maxCoinCurrency", 0)
        output.Add("totalCoinCurrency", 0)
        output.Add("feeType", CInt(fees.Type))

        If CoinFrom.isEthBlockchain AndAlso speed <> eTransferSpeed.Urgent AndAlso speed <> eTransferSpeed.Immediate AndAlso WalletFrom.IsBB = False Then
            If GasMgr.NetworkFeeV2(CoinFrom, eTransferSpeed.Fast) > ConfigurationManager.AppSettings.Item("EthGasMaxCost") Then
                output.Add("gasThreshold", ConfigurationManager.AppSettings.Item("EthGasMaxCost"))
            Else
                output.Add("gasThreshold", 0)
            End If
        Else
            output.Add("gasThreshold", 0)
        End If

        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function Inititate(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim Profile As DestinationProfile = Nothing
        Dim errors As New List(Of DataItem)
        If Val(ReqParams("txtAmount")) <= 1 Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Amount is missing"})
        End If

        Dim errorResponse = siteCommon.IsAuthenticatedV2(Request, "giftCard", Val(ReqParams("txtAmount")), "Authentication Needed")
        If errorResponse IsNot Nothing Then
            Return errorResponse
        End If

        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim avail As Decimal = SessionBasket.CheckAvailableFunds(ActiveCustomer, ActiveCustomer.EntryWallet, Val(ReqParams("txtAmount")), Val(ReqParams("hFee")))
        If avail < 0 Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Not enough funds to initiate transfer. Maximum Amount: " & FormatCurrency(Val(ReqParams("txtAmount")) + avail)})
        End If
        If Val(ReqParams("cboAnonymous")) = 2 AndAlso SessionBasket.Apps.Select("exchangeID=1 and locked=1 and lockedType=2").Count = 0 Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Anonymous Feature requires secondary exchange app"})
        End If

        If errors.Count = 0 Then
            Profile = GetProfile()

            'Dim reserveAmount As DataItem = ReservePoolMgr.CalculateReserveAmount(ReqParams("txtAmount"),
            '                                                                         SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode,
            '                                                                          Val(ReqParams("hFee")),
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

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        If errors.Count = 0 Then
            Dim tierDT As DataTable = DB.ExecuteDT(CN, "spGetCustomerTierValidation", New SqlParameter() {
                                                                                            New SqlParameter("@customerID", ActiveCustomer.ID),
                                                                                            New SqlParameter("@amount", Val(ReqParams("txtAmount")))})
            If tierDT.Rows(0).Item(0).ToString <> "" Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Account Tier Error - " & tierDT.Rows(0).Item(0).ToString})
            End If
        End If


        If errors.Count > 0 Then
            Dim resE As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            Dim js As New Script.Serialization.JavaScriptSerializer()
            resE.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return resE
        End If

        Dim holdPayment As TransactionsApprovalRule = SessionBasket.CustomerApprovalRule(ApprovalRule.eRuleType.Transaction, ActiveCustomer.EntryWallet, ApprovalRule.eRuleTransactionType.GiftCard, Profile.ID, ReqParams("txtAmount"))
        'If holdPayment Then
        '    Dim mobileNumber As String = SessionBasket.SMSNotifications(SessionBasket.CurrentVisitor.ActiveCustomer.ID, eNotificationType.MasterUserCriticalAlert)
        '    If String.IsNullOrEmpty(SessionBasket.SMSRequest(mobileNumber)) = False Then
        '        errors.Add(New DataItem With {.ID = "critical", .Value = "Admin must confirm previous transcation before new transaction can be initiated"})
        '    End If
        'End If


        Dim DT As DataTable
        Dim params As List(Of SqlParameter)

        Dim PublicInvoice = New Invoice With {.items = New List(Of InvoiceItem)}
        Dim PrivateInvoice = New Invoice With {.items = New List(Of InvoiceItem)}
        Dim SalesInvoice = New Invoice With {.items = New List(Of InvoiceItem)}

        PrivateInvoice.addressID = Profile.addressID
        PrivateInvoice.exchangeFee = ReqParams("hExchangeFee")
        PrivateInvoice.networkFee = ReqParams("hNetworkFee")
        Dim newItem As New InvoiceItem
        newItem.Item = Profile.Name
        newItem.Price = ReqParams("txtAmount")
        newItem.Qty = 1
        newItem.Description = ""
        PrivateInvoice.items.Add(newItem)


        PublicInvoice.addressID = Profile.publicAddressID
        PublicInvoice.exchangeFee = ReqParams("hExchangeFee")
        PublicInvoice.networkFee = ReqParams("hNetworkFee")
        newItem = New InvoiceItem
        newItem.Item = Profile.Name
        newItem.Price = ReqParams("txtAmount")
        newItem.Qty = 1
        newItem.Description = ""
        PublicInvoice.items.Add(newItem)


        SalesInvoice.addressID = Profile.publicAddressID
        SalesInvoice.exchangeFee = ReqParams("hExchangeFee")
        SalesInvoice.networkFee = ReqParams("hNetworkFee")
        newItem = New InvoiceItem
        newItem.Item = Profile.Name
        newItem.Price = ReqParams("txtAmount")
        newItem.Qty = 1
        newItem.Description = ""
        SalesInvoice.items.Add(newItem)


        If Val(ReqParams("cboAnonymous")) > 0 Then
            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", Profile.ID))
            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@AnonymousType", Val(ReqParams("cboAnonymous"))))

            DT = SessionBasket.Profiles
            Dim rows As DataRow() = DT.Select("id=" & Profile.ID)
            If rows.Count > 0 Then
                params.Add(New SqlParameter("@versionStamp", rows(0).Item("timeStamp")))
            Else
                params.Add(New SqlParameter("@versionStamp", DBNull.Value))
            End If

            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

            DT = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)

            SessionBasket.Profiles = Nothing
        End If


        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", 0))
        params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
        params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Vendor))
        params.Add(New SqlParameter("@destinationProfileID", Profile.ID))
        params.Add(New SqlParameter("@fromWallet", ActiveCustomer.EntryWallet.Address))
        params.Add(New SqlParameter("@toWallet", Profile.toAddress))
        params.Add(New SqlParameter("@fromCoinCode", "USDC"))
        params.Add(New SqlParameter("@toCoinCode", Profile.toCoinCode))
        params.Add(New SqlParameter("@fromAmountFiat", ReqParams("txtAmount"))) 'TOTAL 
        params.Add(New SqlParameter("@fromAmount", ReqParams("txtAmount")))
        params.Add(New SqlParameter("@toAmount", ReqParams("txtAmount")))
        params.Add(New SqlParameter("@toAmountFiat", ReqParams("txtAmount")))
        params.Add(New SqlParameter("@toAmountFixed", 1))
        params.Add(New SqlParameter("@confirmStatus", If(holdPayment Is Nothing, eTransactionStatus.Pending, eTransactionStatus.AdminConfirmation)))
        params.Add(New SqlParameter("@confirmDate", Now))
        params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
        params.Add(New SqlParameter("@transactionSpeeed", Val(ReqParams("cboSpeed"))))
        params.Add(New SqlParameter("@fromNetwork", ActiveCustomer.Coin.Network))
        params.Add(New SqlParameter("@network", Profile.PreferredNetwork))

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
        'If T.ReplenishAmount > 0 Then params.Add(New SqlParameter("@replenishAmountFiat", T.ReplenishAmount))  'REPLENISHMENT


        Dim client As New ExchangeService.TokensExchangeServiceClient
        Dim response As DateTime = client.GetEstimatedFinishDate(ReqParams("txtAmount"), 1) 'TOTAL 
        Dim span As New TimeSpan(response.Ticks)
        span = span.Subtract(New TimeSpan(Now.Ticks))
        If Profile.Anonymous <> eAnonymousType.None Then
            span = span.Add(New TimeSpan(0, 30, 0))
        End If
        params.Add(New SqlParameter("@timeToComplete", span.Ticks))
        params.Add(New SqlParameter("@estimateFee", Val(ReqParams("hFee"))))

        params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
        params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))
        If ActiveCustomer.EntryWallet.IsBB Then
            params.Add(New SqlParameter("@fromWalletBB", ActiveCustomer.EntryWallet.bbWallet))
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
        If ActiveCustomer.HasPublicInvoice Then
            PublicInvoice.Save(CN, 2, transactionID, ActiveCustomer.ID)
            SalesInvoice.Save(CN, 3, transactionID, ActiveCustomer.ID)
        End If

        Notifications.SendPaymentNotification(Profile.toAddress, FormatCurrency(ReqParams("txtAmount")), transactionID, "", holdPayment)

        ActiveCustomer.GiftCardCount += 1
        ActiveCustomer.GiftCardTotal += Val(ReqParams("txtAmount"))
        SessionBasket.CurrentVisitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.CurrentVisitor

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function Search(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        If ReqParams("flag") = "3" Then
            res.Content = New StringContent(BuildProfiles)
        Else
            res.Content = New StringContent(BuildCards)
        End If
        Return res
    End Function

    Private Shared Function BuildProfiles() As String
        Dim DT As DataTable = SessionBasket.Profiles
        Dim rows As DataRow() = DT.Select("destinationWallet like 'card:%'", "active desc,  name")
        Dim html As New StringBuilder

        If rows.Count > 0 Then
            html.Append(
            "<div class='grid_regular borderRadius shadow-normal'>" &
            "    <Table id='profilesTable' Class=""cell-valignMiddle"">" &
            "        <thead>" &
            "            <th>Name</th>" &
            "            <th Class=""d-none d-sm-table-cell"">Description</th>" &
            "            <th Class=""d-none d-lg-table-cell"">To Coin</th>" &
            "            <th Class=""d-none d-lg-table-cell"">Limit</th>" &
            "            <th style='display:none'>Wallet</th>" &
            "            <th Class=""action""></th>" &
            "        </thead>" &
            "        <tbody>" &
            "</div>")

            For Each R As DataRow In DT.Select("destinationWallet like 'card:%'", "active desc,  name")
                html.Append(BuildProfileRow(R, True))
            Next

            html.Append(
            "        </tbody>" &
            "    </table>")
        Else
            html.Append("<div class='missingDataMessage mis_payee' id='noManageMsg'>
                            <img src='ui/assets/content/images/modules/missingGift@2x.png' width='104' alt='Missing Cards' />
                            <span class='messageTitle'>Create Your First Gift Card.</span>
                            <span class='messageText'>Click on ""Create a Card"" to create your first gift card.</span>
                            <a href='javascript:switchTabsClick(""new"")' class='btn btn-primary btn-lg round btn-glow AlignCenter'>Create a Card</a>
                        </div>")
        End If

        Return html.ToString
    End Function
    Private Shared Function BuildProfileRow(R As DataRow, IncludeRow As Boolean) As String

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
        Dim edithWidth As String = 600

        Dim anonymous As String = ""
        Select Case Common.ConvertInteger(R("AnonymousType"))
            Case eAnonymousType.Exchange
                anonymous = "<svg class='icon-carnival-mask-black-rounded-shape svg-18 me-2' style='-webkit-text-stroke-width: 30px;-webkit-text-stroke-color: black;stroke: black;stroke-width: 30px; fill:white;-webkit-text-fill-color: white;' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Label, "Anonymous Transfer (Semi)") & "'><use xlink:href='ui/assets/content/icons/icons.svg#icon-carnival-mask-black-rounded-shape'></use></svg>"
            Case eAnonymousType.Monero
                anonymous = "<svg class='icon-carnival-mask-black-rounded-shape svg-18 me-2' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Label, "Anonymous Transfer (Full)") & "'><use xlink:href='ui/assets/content/icons/icons.svg#icon-carnival-mask-black-rounded-shape'></use></svg>"
        End Select

        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow " & If(Common.ConvertBoolean(R("active")), "", "deactive") & """ onclick=""gridToggleRow(this)"">", "") &
            "                <td>" & R("name").ToString & "</td>" &
            "                <td class='d-none d-lg-table-cell'>" & R("destinationWallet").ToString & "</td>" &
            "                <td Class=""d-none d-lg-table-cell"">" & R("toCoinCode").ToString & "</td>" &
            "                <td class='d-none d-lg-table-cell nowrap'>" & limit & "</td>" &
            "                <td style='display:none'>" & R("destinationWallet").ToString & "</td>" &
            If(Common.ConvertBoolean(R("locked")) = False,
            "                <td Class=""action wBtn"">" &
            "                   <div class='d-flex'>" &
                        anonymous &
            "<div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                    <span class='gs_cm_title'>ID: " & R("id") & "</span>
                    <a href=""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditRow(this, " & R("id") & ", 0, " & edithWidth & ")"" data-load=""profilesEditXtra()"">Edit</a>
                </div>" &
            "</div>" & 'end gsContextMenu
            "</div>" &
            "</td>", "<td></td>") &
            If(IncludeRow, "</tr>", "")

    End Function
    Private Shared Function BuildCards() As String
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim html As New StringBuilder
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@fromDt", Today.AddMonths(-6)))
        params.Add(New SqlParameter("@toWallet", "card:"))
        params.Add(New SqlParameter("@type", "-1"))
        If ReqParams("flag") = 2 Then
            params.Add(New SqlParameter("@archived", 1))
        Else
            params.Add(New SqlParameter("@archived", 0))
        End If

        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactions", params.ToArray)

        html.Append("<div class='userGiftCards'>")

        If DT.Rows.Count = 0 Then
            html.Append("<div class='missingDataMessage mis_payee' id='noManageMsg'>
                            <img src='ui/assets/content/images/modules/missingGift@2x.png' width='104' alt='Missing Cards' />
                            <span class='messageTitle'>Create Your First Gift Card.</span>
                            <span class='messageText'>Click on ""Create a Card"" to create your first gift card.</span>
                            <a href='javascript:switchTabsClick(""new"")' class='btn btn-primary btn-lg round btn-glow AlignCenter'>Create a Card</a>
                        </div>")
        End If

        For Each R As DataRow In DT.Rows
            If Common.ConvertInteger(R("confirmStatus")) = eTransactionStatus.Cancelled AndAlso CDate(R("createDate")).AddDays(14) < Today Then 'ignore old cancelled cards
                Continue For
            End If

            Dim status As String
            Dim markCard As String = "<div class='gsContextMenu p-a l-r' onclick='gsContextMenu(this,event)'><div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>"
            Dim card As GiftCard = SessionBasket.GiftCards.FirstOrDefault(Function(x) x.name = R("toWallet").ToString.Replace("card:", ""))

            If card Is Nothing Then
                Continue For
            End If

            Dim cardStatus As String = "pending"

            markCard &= "<span class=""gs_cm_item"">Card ID: " & R("id") & "</span><hr>"
            Dim mrk As String = ""
            Dim archived As String = ""
            Dim createDate As String = "Created on: " & CDate(R("createDate")).ToShortDateString & ""

            Dim inputNeeded As Boolean = R("profileType") = 4 AndAlso Val(R("exchangePauseReason").ToString) <> 0 AndAlso R("withdrawInvoiceID").ToString = ""
            If CDate(R("createDate")) > Now Then
                status = "<span Class='usrGC_stat pending'>Scheduled</span>"
                mrk &= "<span class='gs_cm_ni'>Card is pending</span>"
                inputNeeded = True
            ElseIf (Common.ConvertInteger(R("confirmStatus")) = eTransactionStatus.Processing _
                        OrElse Common.ConvertInteger(R("confirmStatus")) = eTransactionStatus.ProcessingInt _
                        OrElse Common.ConvertInteger(R("confirmStatus")) = eTransactionStatus.Step6 _
                        OrElse Common.ConvertInteger(R("confirmStatus")) = eTransactionStatus.Step7
                        ) AndAlso R("exchangeState").ToString <> "" Then 'processing
                status = "<span class='usrGC_stat pending'>" & SessionBasket.ProcessingState(R, True, True) & "</span>"
                mrk &= "<span class='gs_cm_ni'>Card is pending</span>"
            Else
                status = "<span class='usrGC_stat pending'>" & SessionBasket.TransactionStatuses.FirstOrDefault(Function(x) x.Key = Common.ConvertInteger(R("confirmStatus"))).Value & "</span>"
                mrk &= "<span class='gs_cm_ni'>Card is pending</span>"
            End If

            If Common.ConvertInteger(R("confirmStatus")) <> eTransactionStatus.Complete Then
                markCard &= mrk
            End If

            If Common.ConvertInteger(R("confirmStatus")) = eTransactionStatus.Complete Then 'complete
                status = ""
                cardStatus = "confirmed"

                If R("profileType") = 4 Then 'wallet / bitpay
                    If R("exchangeData").ToString <> "" Then
                        If card.name.StartsWith("Mastercard Digital Gift Card") AndAlso R("exchangeData").ToString.Contains("Link:") Then
                            Dim match = Regex.Match(R("exchangeData").ToString, "(?<num>.*) Pin: (?<pin>.*) Link: (?<url>.*)$")
                            Dim redeemURL As String = match.Groups("url").Value
                            Dim num As String = match.Groups("num").Value
                            Dim pin As String = match.Groups("pin").Value

                            status &= "<a style='display:inline-block; margin-right:5px' href='" & redeemURL & "' class='btn btn-success btn-sm round wire svg t-6 mbtn-xs' target='_blank'>Redeem <svg class='icon-angle-double-down r270'><use xlink:href='ui/assets/content/icons/icons.svg#icon-angle-double-down'></use></svg></a>"

                            status &= "<div style='display:inline-block' class='usrGC_code'><div class='d-flex'>"
                            status &= "<input class='form-control me-0' value='" & num & "' readonly />"
                            status &= "<a href='javascript:void(0)' class='btn btn-default' onclick='copyTextToClipboard(this,""" & num & """)'><svg class='icon-files'><use xlink:href='ui/assets/content/icons/icons.svg#icon-files'></use></svg></a>"
                            status &= "<span class='usrGC_pin'>Pin: " & pin & "</span>"
                            status &= "</div>    </div>"
                        ElseIf card.redeemUrl <> "" Then
                            status &= "<a href='" & card.redeemUrl & R("exchangeData").ToString & "' class='btn btn-success btn-sm round wire svg t-6 mbtn-xs' target='_blank'>Redeem <svg class='icon-angle-double-down r270'><use xlink:href='ui/assets/content/icons/icons.svg#icon-angle-double-down'></use></svg></a>"
                        Else
                            If R("exchangeData").ToString.IndexOf("Pin:") > -1 Then
                                status &= "<div class='usrGC_code'><div class='d-flex'>"
                                status &= "<input class='form-control me-0' value='" & R("exchangeData").ToString.Split(" Pin:")(0) & "' readonly />"
                                status &= "<a href='javascript:void(0)' class='btn btn-default' onclick='copyTextToClipboard(this,""" & R("exchangeData").ToString.Split(" Pin:")(0) & """)'><svg class='icon-files'><use xlink:href='ui/assets/content/icons/icons.svg#icon-files'></use></svg></a>"
                                status &= "<span class='usrGC_pin'>Pin: " & R("exchangeData").ToString.Split(" Pin:")(2) & "</span>"
                            Else
                                status &= "<div class='usrGC_code'><div class='d-flex'>"
                                status &= "<input class='form-control me-0' value='" & R("exchangeData").ToString & "' readonly />"
                                status &= "<a href='javascript:void(0)' class='btn btn-default' onclick='copyTextToClipboard(this,""" & R("exchangeData").ToString & """)'><svg class='icon-files'><use xlink:href='ui/assets/content/icons/icons.svg#icon-files'></use></svg></a>"
                            End If
                            status &= "</div><a href='javascript:void(0)' onclick='popIt(""message"",""success"",500,"",""" & If(card.redeemUrl <> "", "Redeem at: " & card.redeemUrl, card.redeemInstructions.Replace(vbCr, "").Replace(vbLf, "<br>")) & """)' class='usrGC_code_inst'>Redeem Instructions</a></div>"
                        End If

                        If R("archiveDate").ToString <> "" Then
                            archived = "archived"
                            markCard &= "<a href = ""javascript:void(0)"" class=""gs_cm_item"" onclick='markCard(" & R("ID") & ",2, this)'><svg class='icon-checkmark-round text-success'><use xlink:href='ui/assets/content/icons/icons.svg#icon-checkmark-round'></use></svg> Activate Card</a>"
                            createDate = "Redeemed on: " & CDate(R("archiveDate")).ToShortDateString & ""
                        Else
                            markCard &= "<a href = ""javascript:void(0)"" class=""gs_cm_item"" onclick='markCard(" & R("ID") & ",1, this)'><svg class='icon-cross-mark text-danger'><use xlink:href='ui/assets/content/icons/icons.svg#icon-cross-mark'></use></svg> Mark Used</a>"
                        End If

                        markCard &= "<hr> <a href='javascript:void(0)' onclick='gcPopupMoreInfo(""" & card.name & """)' class=""gs_cm_item"">More Information</a>"
                    Else
                        status = "<span class='usrGC_stat confirmed'>Complete</span>"
                    End If
                End If
            ElseIf Common.ConvertInteger(R("confirmStatus")) = eTransactionStatus.Cancelled Then 'cancelled
                status = "<span class='usrGC_stat archived'>Cancelled</span>"
                archived = "archived"
            End If

            If R("lastError").ToString <> "" Then
                cardStatus = "error"
                status &= "<span class='usrGC_statError' data-tooltip='" & Left(R("lastError").ToString, 200) & "'><svg class='icon-exclamation-triangle'><use xlink:href='ui/assets/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span>"
            End If

            markCard &= "</div></div>" 'ends gsContextMenu

            If inputNeeded = False AndAlso Val(R("timeToComplete").ToString) > 0 Then
                Select Case Common.ConvertInteger(R("confirmStatus"))
                    Case eTransactionStatus.Complete, eTransactionStatus.Cancelled
                    Case Else
                        If Val(R("exchangeState").ToString) = GlobalStaffingCrypto.ExchangeTaskState.WithdrawalToBankCreated Then
                            Dim span As New TimeSpan(Now.Ticks)
                            span = span.Subtract(New TimeSpan(CDate(R("createDate")).Ticks))
                            If span.TotalDays >= 1 Then
                                status &= "<span class='usrGC_time'>Started:" & Math.Floor(span.TotalDays) & " days " & Math.Floor(span.TotalHours - Math.Floor(span.TotalDays) * 24) & " hr ago</span>"
                            ElseIf span.TotalHours >= 1 Then
                                status &= "<span class='usrGC_time'>Started:" & Math.Floor(span.TotalHours) & " hr " & Math.Floor(span.TotalMinutes - Math.Floor(span.TotalHours) * 60) & " min ago</span>"
                            ElseIf span.TotalMinutes >= 0 Then
                                status &= "<span class='usrGC_time'>Started:" & Math.Floor(span.TotalMinutes) & " min</span>"
                            Else
                                status &= "<span class='usrGC_time'>Just started</span>"
                            End If
                        Else
                            Dim span As New TimeSpan(CLng(R("timeToComplete").ToString))
                            Dim d As DateTime = CDate(R("createDate")).Add(span)
                            span = d.Subtract(Now)
                            If span.TotalDays >= 1 Then
                                status &= "<span class='usrGC_time'>ETA: " & Math.Floor(span.TotalDays) & " days " & Math.Floor(span.TotalHours - Math.Floor(span.TotalDays) * 24) & " hours</span>"
                            ElseIf span.TotalHours >= 1 Then
                                status &= "<span class='usrGC_time'>ETA: " & Math.Floor(span.TotalHours) & " hours " & Math.Floor(span.TotalMinutes - Math.Floor(span.TotalHours) * 60) & " minutes</span>"
                            ElseIf span.TotalMinutes >= 0 Then
                                status &= "<span class='usrGC_time'>ETA: " & Math.Floor(span.TotalMinutes) & " minutes</span>"
                            Else
                                status &= "<span class='usrGC_time'>ETA: EXPIRED</span>"
                            End If
                        End If
                End Select
            End If

            Dim ExchangeID As ExchangeService.Exchange = Common.ConvertInteger(R("withdrawExchangeID"))

            html.Append("<div class='usrGCBox " & cardStatus & " " & archived & "' data-id=""spanC" & card.name & """>")
            html.Append("   <div class='usrGCInnr'>")
            html.Append("       <img src='" & card.cardImage & "' />")
            html.Append("       <div class='usrGCContent'>")
            html.Append("           <div class='usrGCCol col1'>")
            html.Append("               <span class='muted smaller usrGC_date'>" & createDate & "</span><span class='usrGCName'>" & R("name").ToString & If(R("description").ToString <> "", "<span class='muted smaller'>" & R("description").ToString & "</span>", "") & "</span>")
            html.Append("           </div>")
            html.Append("           <div class='usrGCCol col2'>")
            html.Append("               <span class='usrGCAmount'>" & FormatCurrency(Val(R("subTotal").ToString)) & "</span>")
            html.Append("           </div>")
            html.Append("           <div class='usrGCCol col3'>")
            html.Append("               <div class='usrGCStatus'>" & status & "</div>")
            html.Append(markCard)
            html.Append("           </div>")
            html.Append("       </div>") 'end userGCContent
            html.Append("   </div>") 'end usrGCInnr
            html.Append("</div>") 'end usrGCBox
        Next

        html.Append("</div>") 'end userGiftCards

        'html.Append(
        '              "        </tbody>" &
        '              "    </table>")
        'html.Append("</div>") 'end grid_regular

        Return html.ToString
    End Function

    Public Shared Function Mark(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", ReqParams("id")))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
        If ReqParams("flag") = 1 Then
            params.Add(New SqlParameter("@archiveDate", Today))
        Else
            params.Add(New SqlParameter("@archiveDate", #1/1/2000#))
        End If
        params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
        params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

        Dim DT = Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(params, False)

        Return Search(Request)
    End Function

    Public Shared Function Edit(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim secretKey As String = ""
        Dim DT As DataTable = SessionBasket.Profiles
        Dim R As DataRow = Nothing
        Dim newRow As Boolean = False
        If ReqParams("id") <> "-1" AndAlso ReqParams("id") <> "" Then
            R = DT.Select("id=" & ReqParams("id"))(0)
            secretKey = R("withdrawsecretKeyID").ToString
        ElseIf Val(ReqParams("clonefromid")) > 0 Then
            newRow = True
            R = DT.Select("id=" & ReqParams("clonefromid"))(0)
        End If
        If R Is Nothing Then
            R = DT.NewRow
            newRow = True
        End If
        Dim html As New StringBuilder

        Dim errors As String = ""


        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'>" + errors + "<button type='button' class='btn-close' data-dismiss='alert' aria-label='Close'></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>Name:</label><div class='col-sm-9'><input type='text' id='txtName' name='txtName' class='form-control' value='" & R("name").ToString & "'/></div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>Description:</label><div class='col-sm-9'><input type='text' id='txtDescription' name='txtDescription' maxlength='255' class='form-control' value='" & R("description").ToString & "'/></div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>To Coin:</label><div class='col-sm-9'><select id='cboCoin' name='cboCoin' class='form-select' onchange='profilesEditXtra()'><option value=''>Select One</option>")
        For Each coin As GlobalStaffingCrypto.CryptoCoin In SessionBasket.CurrentVisitor.ActiveCustomer.PublicCoins
            html.Append("<option value='" & coin.CoinCode & "' " & If(R("toCoinCode").ToString = coin.CoinCode, " selected='selected' ", "") & ">" & coin.CoinCode & "</Option>")
        Next
        html.Append("</select></div></div>")

        html.Append("<div class='fg mb-3 row rowSeparatorTitle'><span>Transfer Privacy</span></div>")

        Dim anon As eAccountType = Common.ConvertInteger(R("anonymousType"))

        html.Append("<div class='fg mb-3 row privacyTransfer'><Label Class='col-sm-3 col-form-label'>Anonymous: 
            <a href='javascript:void(0)' class='gridEdit-infoBtn' onclick=""overlayBoxInnerPopup('" & LabelMgr.GetText(LabelMgr.eType.Help, "profilePrivacyInfo") & "', '" & LabelMgr.GetText(LabelMgr.eType.Label, "Anonymous") & "', false)"" data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='ui/assets/content/icons/icons.svg#icon-help-circled'></use></svg></a></label>
            <div class='col-sm-9'> 
                <select class='form-select' id='cboAnonymous' name='cboAnonymous'>
                    <option value='0' " & If(anon = eAnonymousType.None, " selected ", "") & ">Off</option>
                    <option value='1' " & If(anon = eAnonymousType.Exchange, " selected ", "") & ">Exchange</option>
                    <option value='2' " & If(anon = eAnonymousType.Monero, " selected ", "") & ">Monero</option></select> 
            </div></div>")

        html.Append("<div class='fg mb-3 row rowSeparatorTitle'><span>Transfer Limits</span></div>")
        html.Append("<div class='fg mb-3 row'>")
        html.Append("   <div class='col-sm-6'><div class='row'><Label Class='col-sm-6 col-form-label'>7-day Limit:</label><div class='col-sm-6'><input type='text' id='txtLimit7' name='txtLimit7' class='form-control' value='" & Math.Floor(Val(R("fiatLimit7day").ToString) * 100) / 100 & "'/></div></div></div>")
        html.Append("   <div class='col-sm-6'><div class='row'><Label Class='col-sm-6 col-form-label'>30-day Limit:</label><div class='col-sm-6'><input type='text' id='txtLimit30' name='txtLimit30' class='form-control' value='" & Math.Floor(Val(R("fiatLimit30day").ToString) * 100) / 100 & "'/></div></div></div>")
        html.Append("</div>")

        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent("<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "<div class='profileBankAccWrp'></div></form><script>profilesEditXtra();</script>")
        Return res
    End Function

    Public Shared Function Save(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim Id As Integer = ReqParams("id"),
            Name As String = ReqParams("txtName"),
            Description As String = ReqParams("txtDescription"),
            CoinCode As String = ReqParams("cboCoin"),
            Limit7 As String = ReqParams("txtLimit7"),
            Limit30 As String = ReqParams("txtLimit30"),
            Anonymous As String = ReqParams("cboAnonymous")

        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = Id = -1

        If String.IsNullOrEmpty(Name) Then errors.Add(New DataItem With {.ID = "txtName", .Value = "Payee Name is required"})
        If String.IsNullOrEmpty(CoinCode) Then errors.Add(New DataItem With {.ID = "cboCoin", .Value = "To Coin is required"})
        If Val(Anonymous) = 2 AndAlso SessionBasket.Apps.Select("exchangeID=1 and locked=1 and lockedType=2").Count = 0 Then
            errors.Add(New DataItem With {.ID = "cboAnonymous", .Value = "Anonymous Feature requires secondary exchange app"})
        End If

        If errors.Count = 0 Then
            Dim params As List(Of SqlParameter)
            Dim DT As DataTable
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", Id))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@name", Name))
            params.Add(New SqlParameter("@description", Description))
            params.Add(New SqlParameter("@toCoinCode", CoinCode))
            params.Add(New SqlParameter("@fiatLimit7day", Limit7))
            params.Add(New SqlParameter("@fiatLimit30day", Limit30))
            params.Add(New SqlParameter("@AnonymousType", Anonymous))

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

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            DT = SessionBasket.Profiles
            rows = DT.Select("id=" & Id)
            If rows.Count > 0 Then
                res.Content = New StringContent(BuildProfileRow(rows(0), True))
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

    Public Shared Function GetFilters(Request As HttpRequestMessage) As HttpResponseMessage
        Dim cards = SessionBasket.GiftCards
        Dim countryCodes As New List(Of String)
        Dim categories As New List(Of String)
        For Each Card In cards
            countryCodes.AddRange(Card.Countries)
            categories.AddRange(Card.Categories)
        Next

        Dim rows = SessionBasket.Countries.Tables(0).Select("countryCode in (" & Join(countryCodes.Distinct.Select(Function(x) "'" & x & "'").ToArray, ",") & ")", "countryName")


        Dim output As New Dictionary(Of String, Object)

        Dim list As New List(Of Dictionary(Of String, String))
        For Each r In rows
            Dim c As New Dictionary(Of String, String)
            c.Add("countryCode", r("countryCode").ToString)
            c.Add("countryName", r("countryName").ToString)
            c.Add("frontSymbol", r("frontSymbol").ToString)
            c.Add("backSymbol", r("backSymbol").ToString)
            If r("countryCode").ToString = "US" Then
                c.Add("selected", "True")
            Else
                c.Add("selected", "False")
            End If
            list.Add(c)
        Next
        output.Add("countries", list)

        Dim cats = categories.Distinct.ToList
        cats.Sort()
        output.Add("categories", cats)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Dim js As New Script.Serialization.JavaScriptSerializer()
        res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetCards(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim country As String = ReqParams("country"),
            category As String = ReqParams("category")

        Dim cards = SessionBasket.GiftCards.Where(Function(x)
                                                      Return (x.Countries.Contains(country) OrElse x.Countries.Contains("IX")) AndAlso (category = "" OrElse x.Categories.Contains(category))
                                                  End Function)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Dim js As New Script.Serialization.JavaScriptSerializer()
        res.Content = New StringContent(js.Serialize(cards), Encoding.UTF8, "application/json")
        Return res
    End Function

End Class
