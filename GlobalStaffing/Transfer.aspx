<%@ Page Title="Transfer" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Transfer.aspx.vb" Inherits="GlobalStaffing.Transfer" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="page_top_wTabs">
        <div class="container">
            <div class="content_title wBtn">
                <h2><%=Me.Title %></h2>

                <%If screenMode = "bill" Then%>
                <a href="javascript:void(0)" onclick="redirectStorage('/Profile/Vendor','newpayee','1')" class="btn btn-primary btn-wide"><svg class="icon-add-plus"><use xlink:href="/content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn tdn"> Add a Payee</span></a>
                <%elseIf screenMode = "withdraw" Then%>
                <a href="javascript:void(0)" onclick="redirectStorage('/Profile/bank','newbank','1')" class="btn btn-primary btn-wide"><svg class="icon-add-plus"><use xlink:href="/content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn tdn"> Add a Withdrawal</span></a>
                <%else%>
                <a href="javascript:void(0)" onclick="redirectStorage('/Profile/Wire','newwire','1')" class="btn btn-primary btn-wide"><svg class="icon-add-plus"><use xlink:href="/content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn tdn"> Add a Wire</span></a>
                <%End if%>
            </div>

            <div class="switch_tabs">
                <%If screenMode = "bill" Then%>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("pay/bill"), "active", "") %>" data-id="sw_ab" href="/Pay/Bill">Pay Bills</a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("schedule"), "active", "") %>" data-id="sw_ab" href="/Schedule">Scheduled</a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("profile/vendor"), "active", "") %>" data-id="sw_profile" href="/Profile/Vendor">Manage<span class="dn mdi"> Payees</span></a>
                <%elseIf screenMode = "withdraw" Then%>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("pay/withdraw"), "active", "") %>" data-id="sw_ab" href="/Pay/Withdraw">Withdraw To Bank</a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("profile/bank"), "active", "") %>" data-id="sw_profile" href="/Profile/Bank">Manage<span class="dn mdi"> Accounts</span></a>
                <%elseIf screenMode = "wire" Then%>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("pay/wire"), "active", "") %>" data-id="sw_ab" href="/Pay/Wire">Send Wire Transfer</a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("profile/wire"), "active", "") %>" data-id="sw_profile" href="/Profile/Wire">Manage<span class="dn mdi"> Accounts</span></a>
                <%End if %>
            </div>
        </div>
    </div>

    <div class="container page_main clearfix">
        <div class="content_title m2 ns">
            <div class="paySteps fr cr d-none">
                <a href="javascript:void(0)" onclick="switchStep()" class="payStepLnk step1">Choose a Payee</a>
                <a href="javascript:void(0)" class="payStepLnk step2 disabled">Create an Invoice</a>
            </div>
        </div>

        <div id="divTransaction" runat="server" class="w100 dt divTransWrp">

            <div class="payStep step1">
                <div class="gcListBoxWrp">

                    <div id="payeeTlbr" class="mod_toolbar tb_payBill walTopTool mmt-1 mmb-4" runat="server" visible="true">
                        <div id="payeeSearch" runat="server" visible="true" class="recSearchWrp gCards toolbar_item mode_icon">
                            <span data-icon="<svg class='icon-search-find'><use xlink:href='/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/content/icons/icons.svg#icon-search-find"></use></svg></span>
                            <input type="text" id="recSearch" class="recSearch form-control" onkeyup="searchGiftCards()" onpaste="searchGiftCards()" placeholder="Search Payees..." autocomplete="off">
                        </div>
                    </div>

                    <div id="divPayeesWrp" class="divPayees divCards" runat="server">
                        <span class="h5"><%=recentTitle%></span>
                        <div class="row gCardsList">
                            <asp:PlaceHolder id="divPayees" runat="server"></asp:PlaceHolder>
                        </div>
                    </div>
                    <div id="divPayeesAZWrp" class="divPayeesAZ divCards tabular" runat="server">
                        <span class="h5"><%=allTitle%></span>
                        <div class="row gCardsList">
                            <asp:PlaceHolder id="divPayeesAZ" runat="server"></asp:PlaceHolder>
                        </div>
                    </div>
                    <div class="divPayeesNoRes" style="display:none;">No search results found.</div>

                    <div class="missingDataMessage mis_payee" id="mis_payee" runat="server" visible="false">
                        <img src="/Content/images/modules/missingPayees@2x.png" width="105" alt="Missing Payees" />
                        <%If screenMode = "bill" Then%>
                            <span class="messageTitle">Add Your First Payee.</span>
                            <span class="messageText">You can add a new payee in payees management settings<br>or by clicking the button below.</span>
                            <a href="javascript:void(0)" onclick="redirectStorage('/Profile/Vendor','newpayee','1')" class="btn btn-primary btn-lg btn-wide round btn-glow AlignCenter"><svg class="icon-add-plus"><use xlink:href="/content/icons/icons.svg#icon-add-plus"></use></svg> Add a Payee</a>
                        <%elseIf screenMode = "wire" Then%>
                            <span class="messageTitle">Add Your First Wire Address.</span>
                            <span class="messageText">You can add a wire address in payees management settings<br>or by clicking the button below.</span>
                            <a href="javascript:void(0)" onclick="redirectStorage('/Profile/Wire','newwire','1')" class="btn btn-primary btn-lg btn-wide round btn-glow AlignCenter"><svg class="icon-add-plus"><use xlink:href="/content/icons/icons.svg#icon-add-plus"></use></svg> Add a Wire</a>
                        <%else%>
                            <span class="messageTitle">Link Your First Withdrawal Address.</span>
                            <span class="messageText">You can create a link to your bank in the bank management settings<br>or by clicking the button below.</span>
                            <a href="javascript:void(0)" onclick="redirectStorage('/Profile/bank','newbank','1')" class="btn btn-primary btn-lg btn-wide round btn-glow AlignCenter"><svg class="icon-add-plus"><use xlink:href="/content/icons/icons.svg#icon-add-plus"></use></svg> Link a Bank Account</a>
                        <%End if%>
                    </div>

                </div>
            </div>

            <div class="payStep step2 d-none">
                <div class="tra_top">
                    <asp:UpdatePanel runat="server">
                    <ContentTemplate >
                        <asp:HiddenField ID="hExchangeFee" Value="" runat="server" ClientIDMode="Static" />
                        <asp:HiddenField ID="hNetworkFee" Value="" runat="server"  ClientIDMode="Static" />
                        <asp:HiddenField ID="hMinFee" Value="" runat="server"  ClientIDMode="Static" />
                        <asp:HiddenField ID="hReplenishAmount" Value="" runat="server" ClientIDMode="Static" />
                        <asp:HiddenField ID="hWalletAddress" Value="" ClientIDMode="Static" runat="server" />

                        <asp:HiddenField ID="hProfilePublic" Value="" runat="server" ClientIDMode="Static" />
                        <asp:HiddenField ID="hProfilePrivate" Value="" runat="server"  ClientIDMode="Static" />
                        <asp:HiddenField ID="hProfileSale" Value="" runat="server"  ClientIDMode="Static" />

                        <asp:HiddenField ID="hReceipientPrivate" Value="" runat="server" ClientIDMode="Static" />
                        <asp:HiddenField ID="hReceipientPublic" Value="" runat="server" ClientIDMode="Static" />
                        <asp:HiddenField ID="hToPrice" Value="" ClientIDMode="Static" runat="server" />
                        <asp:HiddenField ID="hToCoin" Value="" ClientIDMode="Static" runat="server" />

                        <asp:HiddenField ID="hFee" Value="" ClientIDMode="Static" runat="server" />
                        <asp:HiddenField ID="hFeeReplenish" Value="" ClientIDMode="Static" runat="server" />
                        <asp:HiddenField ID="hTransactionAmount" Value="" ClientIDMode="Static" runat="server" />
                        <asp:HiddenField id="fromID" value="" ClientIDMode="Static" runat="server"/>
                        <asp:HiddenField id="toID" value="" ClientIDMode="Static" runat="server"/>
                        <asp:HiddenField id="CoinFrom" Value="" ClientIDMode="Static" runat="server"/>
                        <asp:HiddenField id="CoinTo" value="" ClientIDMode="Static" runat="server"/>
                        <asp:HiddenField id="CoinCurrency" ClientIDMode="Static" runat="server"/>

                        <div class="tra_b2 mfn mw100 tfn tw100">
                            <div class="selectedPayeeWrp dt w100">
                                <div class="payee_box_info shadow-normal fl cb borderRadius">
                                    <span class="payee_title">Payee Information</span>
                                    <div class="payee_to dt">
                                        <div class="dtc m">
                                            <div id="divCoin" runat="server" class="divCoin"></div>
                                        </div>
                                        <div class="dtc r">
                                            <a id="lnkWalletAddress" runat="server" class="btn btn-primary btn-xxs wire black round">View</a>
                                        </div>
                                    </div>
                                    <div id="selectedPayee" class="selectedPayee" runat="server"></div>

                                    <table class="lpiWrp">
                                        <tr>
                                            <td>Last Paid Date: </span><asp:Label ID="lblLastPaidDate" runat="server" Text="n/a" CssClass="lblLastPaidDate lpiamt"></asp:Label></td>
                                            <td>Anonymous: </span><asp:Label ID="lblIntermediate" runat="server" CssClass="lpiamt" Text="n/a"></asp:Label></td>
                                        </tr>
                                        <tr>
                                            <td>Last Paid Amount: </span><asp:Label ID="lblLastPaidAmount" runat="server" CssClass="lpiamt" Text="n/a"></asp:Label></td>
                                            <td><!--Transfer Type:</span><asp:Label ID="lblProfileType" runat="server" Text="n/a" CssClass="lpiamt"></asp:Label> --></td>
                                        </tr>
                                    </table>
                                </div>
                                <a href="javascript:void(0)" onclick="switchStep()" class="link-icon animate fl cb switchStpBtn"><svg class="icon-angle-down r90"><use xlink:href="/content/icons/icons.svg#icon-angle-down"></use></svg> Choose a different payee</a>
                                <a href="javascript:void(0)" onclick="quickPay('<%=selPrfileID %>',event)" class="link-icon animate fl cb switchStpBtn quickpay"><svg class="icon-angle-down r90"><use xlink:href="/content/icons/icons.svg#icon-angle-down"></use></svg> Switch to <svg class="icon-bolt" style="position: relative;left: 0 !important;width: 14px;height: 14px;display: inline-block;margin-right: -4px;"><use xlink:href="/content/icons/icons.svg#icon-bolt"></use></svg> <span class="t-6">Quick Pay</span></a>

                            </div>

                            <div class="form-group row d-none">
	                            <label for="colFormLabel" class="col-sm-2 col-form-label">Payee:</label>
	                            <div class="col-sm-10">
                                    <asp:DropDownList ID="cboProfile" runat="server" CssClass="form-control cboProfile" onchange="profileChange(this)" AutoPostBack="false"></asp:DropDownList>
                                </div>
                            </div>


                            <div class="form-group row d-none">
	                            <label for="colFormLabel" class="col-sm-2 col-form-label">From:</label>
	                            <div class="col-sm-10">
                                    <asp:DropDownList ID="cboFromCoin" runat="server" CssClass="form-control" ClientIDMode="static"></asp:DropDownList>
	                            </div>
                            </div>


                            <div class="form-group row d-none">
	                            <label for="colFormLabel" class="col-sm-2 col-form-label">Type:</label>
	                            <div class="col-sm-10">
                                    <asp:DropDownList ID="cboType" runat="server" CssClass="form-control" Enabled="False"></asp:DropDownList>
	                            </div>
                            </div>

                        </div>
                    </ContentTemplate>
                    </asp:UpdatePanel>

                    <div class="tra_b1 mfn mw100 tfn tw100 mmt-3">
                        <div class="form-group row">
	                        <label for="colFormLabel" class="col-sm-5 col-form-label mtl">Frequency:</label>
	                        <div class="col-sm-7">
                                <asp:UpdatePanel runat="server">
                                <ContentTemplate >
                                    <asp:DropDownList ID="cboFrequency" cssClass="form-control" runat="server" onchange="freqFields()" disabled>
                                        <asp:ListItem Value="0">Single Transfer</asp:ListItem>
                                        <asp:ListItem Value="1">Daily</asp:ListItem>
                                        <asp:ListItem Value="2">Weekly</asp:ListItem>
                                        <asp:ListItem Value="3">Monthly</asp:ListItem>
                                    </asp:DropDownList>
                                </ContentTemplate>
                                </asp:UpdatePanel>
	                        </div>
                        </div>

                        <div class="form-group row">
	                        <label for="colFormLabel" class="col-sm-5 col-form-label mtl">Payment date:</label>
	                        <div class="col-sm-7 tra_payDateWrp">
                                <asp:TextBox ID="cboPayDate" CssClass="tinydatepicker-init form-control" disabled runat="server" placeholder="Today" ></asp:TextBox>
                                <asp:DropDownList ID="cboPayTime" CssClass="form-control" runat="server" disabled placeholder="Time" >
                                    <asp:ListItem Value="" class="d-none">Anytime</asp:ListItem>
                                    <asp:ListItem Value="">Anytime</asp:ListItem>
                                    <asp:ListItem Value="12:00 am">12:00 am</asp:ListItem>
                                    <asp:ListItem Value="12:30 am">12:30 am</asp:ListItem>
                                    <asp:ListItem Value="1:00 am">1:00 am</asp:ListItem>
                                    <asp:ListItem Value="1:30 am">1:30 am</asp:ListItem>
                                    <asp:ListItem Value="2:00 am">2:00 am</asp:ListItem>
                                    <asp:ListItem Value="2:30 am">2:30 am</asp:ListItem>
                                    <asp:ListItem Value="3:00 am">3:00 am</asp:ListItem>
                                    <asp:ListItem Value="3:30 am">3:30 am</asp:ListItem>
                                    <asp:ListItem Value="4:00 am">4:00 am</asp:ListItem>
                                    <asp:ListItem Value="4:30 am">4:30 am</asp:ListItem>
                                    <asp:ListItem Value="5:00 am">5:00 am</asp:ListItem>
                                    <asp:ListItem Value="5:30 am">5:30 am</asp:ListItem>
                                    <asp:ListItem Value="6:00 am">6:00 am</asp:ListItem>
                                    <asp:ListItem Value="6:30 am">6:30 am</asp:ListItem>
                                    <asp:ListItem Value="7:00 am">7:00 am</asp:ListItem>
                                    <asp:ListItem Value="7:30 am">7:30 am</asp:ListItem>
                                    <asp:ListItem Value="8:00 am">8:00 am</asp:ListItem>
                                    <asp:ListItem Value="8:30 am">8:30 am</asp:ListItem>
                                    <asp:ListItem Value="9:00 am">9:00 am</asp:ListItem>
                                    <asp:ListItem Value="9:30 am">9:30 am</asp:ListItem>
                                    <asp:ListItem Value="10:00 am">10:00 am</asp:ListItem>
                                    <asp:ListItem Value="10:30 am">10:30 am</asp:ListItem>
                                    <asp:ListItem Value="11:00 am">11:00 am</asp:ListItem>
                                    <asp:ListItem Value="11:30 am">11:30 am</asp:ListItem>
                                    <asp:ListItem Value="12:00 pm">12:00 pm</asp:ListItem>
                                    <asp:ListItem Value="12:30 pm">12:30 pm</asp:ListItem>
                                    <asp:ListItem Value="1:00 pm">1:00 pm</asp:ListItem>
                                    <asp:ListItem Value="1:30 pm">1:30 pm</asp:ListItem>
                                    <asp:ListItem Value="2:00 pm">2:00 pm</asp:ListItem>
                                    <asp:ListItem Value="2:30 pm">2:30 pm</asp:ListItem>
                                    <asp:ListItem Value="3:00 pm">3:00 pm</asp:ListItem>
                                    <asp:ListItem Value="3:30 pm">3:30 pm</asp:ListItem>
                                    <asp:ListItem Value="4:00 pm">4:00 pm</asp:ListItem>
                                    <asp:ListItem Value="4:30 pm">4:30 pm</asp:ListItem>
                                    <asp:ListItem Value="5:00 pm">5:00 pm</asp:ListItem>
                                    <asp:ListItem Value="5:30 pm">5:30 pm</asp:ListItem>
                                    <asp:ListItem Value="6:00 pm">6:00 pm</asp:ListItem>
                                    <asp:ListItem Value="6:30 pm">6:30 pm</asp:ListItem>
                                    <asp:ListItem Value="7:00 pm">7:00 pm</asp:ListItem>
                                    <asp:ListItem Value="7:30 pm">7:30 pm</asp:ListItem>
                                    <asp:ListItem Value="8:00 pm">8:00 pm</asp:ListItem>
                                    <asp:ListItem Value="8:30 pm">8:30 pm</asp:ListItem>
                                    <asp:ListItem Value="9:00 pm">9:00 pm</asp:ListItem>
                                    <asp:ListItem Value="9:30 pm">9:30 pm</asp:ListItem>
                                    <asp:ListItem Value="10:00 pm">10:00 pm</asp:ListItem>
                                    <asp:ListItem Value="10:30 pm">10:30 pm</asp:ListItem>
                                    <asp:ListItem Value="11:00 pm">11:00 pm</asp:ListItem>
                                    <asp:ListItem Value="11:30 pm">11:30 pm</asp:ListItem>
                                </asp:DropDownList>
	                        </div>
                        </div>

                        <div class="form-group row">
	                        <label for="colFormLabel" class="col-sm-5 col-form-label mtl">Invoice Number:</label>
	                        <div class="col-sm-7">
                                <asp:TextBox ID="txtInvoice" CssClass="form-control" runat="server" disabled placeholder="(optional)" ></asp:TextBox>
	                        </div>
                        </div>

                        <div class="form-group row">
	                        <label for="colFormLabel" class="col-sm-5 col-form-label mtl">Invoice Date:</label>
	                        <div class="col-sm-7">
                                <asp:TextBox ID="txtDate" CssClass="tinydatepicker-init form-control" runat="server" disabled placeholder="(optional)" ></asp:TextBox>
	                        </div>
                        </div>

                        <div class="form-group row">
	                        <label for="colFormLabel" class="col-sm-5 col-form-label mtl">Reference:</label>
	                        <div class="col-sm-7">
                                <asp:TextBox ID="txtReference" CssClass="form-control" runat="server" placeholder="(optional)" disabled></asp:TextBox>
	                        </div>
                        </div>
                    </div>
                </div>

                <div class="tra_mid">
            
                </div>

                <div class="tra_bottom">
                    <div class="tra_bottom_action">
                        <asp:UpdatePanel runat="server">
                        <ContentTemplate>
                            <div id="divInvoiceID" runat="server" class="txtBankInvoiceBox">
                                <span class="tra_btm_totalLbl">Bank Invoice ID:</span>
                                <div class="input-group">
                                    <asp:TextBox ID="txtBankInvoiceID" runat="server" CssClass="form-control txtBankInvoiceID" placeholder="Invoice ID"></asp:TextBox> 
                                </div>
                            </div>

                            <span class="tra_btm_totalLbl">Total Amount:</span>
                            <div class="input-group">
                                <div class="input-group-prepend">
                                    <div class="input-group-text">$</div>
                                </div>
                                <asp:TextBox ID="txtAmount" type="number" inputmode="decimal" runat="server" CssClass="form-control txtAmountInvoice" onkeyup="enterTotalAmountInvoice()" onpaste="enterTotalAmountInvoice()" Enabled="False" placeholder="Amount"></asp:TextBox> 
                            </div>
                            <span id="maxTotalAmountLbl" runat="server" class="d-block text-center" style="position: relative; top: -11px; font-size: 12px; font-style: italic;">Maximum allowed total amount = <strong>2BTC</strong></span>
                        </ContentTemplate>
                        </asp:UpdatePanel>

                        <div class='dt pSpeedSlider_v2 pg_invoice'>
                            <Label Class='dt w100 text-left muted'>Transfer Speed:
                                <a href ='javascript:void(0)' class='gridEdit-infoBtn' data-tooltip='Faster transaction will require more fee.<table class="w100 styled tiny pl0 pr0 mt-2 mb-2"><tr><td><b>Slow</b></td><td>up to 12 hours</td></tr><tr><td><b>Average</b></td><td>up to 6 hours</td></tr><tr><td><b>Fast</b></td><td>up to 2 hour</td></tr><tr><td><b>Fastest</b></td><td>up to 30 min</td></tr></table>' data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='/content/icons/icons.svg#icon-help-circled'></use></svg></a>
                            </label>
                            <div id='sliderSpeedInvoice' class='dt cb w100'></div>

                            <select id='cboSpeedInvoice' name='cboSpeedInvoice' class='d-none'>
                                <option value='1'>Slow</option>
                                <option value='2'>Average</option>
                                <option value='3' selected>Fast</option>
                                <option value='4'>Very Fast</option>
                            </select>
                        </div>

                        <button type="button" id="initiateTransferBtn" class="btn AlignCenter btn-primary btn-glow" onclick="saveTransfer()">Initiate Transfer</button>
                        <span id="trTotalAmount"></span>
                        <span id="trEstimateTotal"></span>
                        <span class="tra_btm_estTransComp">Estimated Transfer Completion: <asp:Label ID="lblTransferComplete" runat="server" Text="n/a" CssClass="lblTransferComplete badge badge-secondary"></asp:Label></span>
                    </div>
                </div>

            </div>
        </div> <!-- end pay step 2 -->
    </div>
    <script>
        var loading = document.querySelector(".loadingAnimation");

        function invoiceRemoveItem(x) {
    var closest = x.closest(".tra_invoice");
    head.ready(["jquery"], function () {
        var parent = $(x).closest(".tra_invoice_body");
        parent.find(".tra_invoice_fields").each(function (index) {
            var lineNew = $(this);
            lineNew.find(".tra_invoice_item input").attr("id", lineNew.find(".tra_invoice_item input").attr("id").split(".")[0] + "." + (index + 1)).attr("name", lineNew.find(".tra_invoice_item input").attr("id"));
            lineNew.find(".tra_invoice_price input").attr("id", lineNew.find(".tra_invoice_price input").attr("id").split(".")[0] + "." + (index + 1)).attr("name", lineNew.find(".tra_invoice_price input").attr("id"));
            lineNew.find(".tra_invoice_qty input").attr("id", lineNew.find(".tra_invoice_qty input").attr("id").split(".")[0] + "." + (index + 1)).attr("name", lineNew.find(".tra_invoice_qty input").attr("id"));
            lineNew.find(".tra_invoice_desc").attr("id", lineNew.find(".tra_invoice_desc").attr("id").split(".")[0] + "." + (index + 1)).attr("name", lineNew.find(".tra_invoice_desc").attr("id"));
        });
        x.closest(".tra_invoice_fields").remove();
        traInvoiceAmountCalc("all");
    });
    hRowCount(closest);
    if (x0(".OverlayBoxWrapper")) {
        overlayBox.setsize();
    }
}

var amCalcTmr;
function traInvoiceAmountCalc(x) {
    clearTimeout(amCalcTmr);
    amCalcTmr = setTimeout(function () {
        if (x == "all") {
            var parent = document.querySelectorAll(".tra_invoice_body");
            parent.forEach((el) => {
                var invoiceItems = el.querySelectorAll(".tra_invoice_fields");
                var subTotal = 0;
                var exFeeInUSD = el.querySelector(".exFeeInUSD");
                var netFeeInputBox = el.querySelector(".tra_invoice_netfee");
                invoiceItems.forEach(inner => {
                    var amount = parseFloat(inner.querySelector(".tra_invoice_price input").value).toFixed(2);
                    var qty = parseFloat(inner.querySelector(".tra_invoice_qty input").value).toFixed(2) || 1;
                    var boxAmount = inner.querySelector(".tra_invoice_fields_right span");
                    var itemCalc = amount * qty;
                    itemCalc = itemCalc || 0;
                    subTotal += itemCalc;
                    boxAmount.innerHTML = formatter.format(itemCalc);

                    /* convert btc */
                    var hBTCPr = document.getElementById("hToPrice");
                    var hBTCc = document.getElementById("hToCoin");
                    if (hBTCPr) {
                        var bv = hBTCPr.value;
                        if (bv != "") {
                            var place = (".tra_invoice_fields_right");
                            var fmtr = new Intl.NumberFormat('us-us', {
                                style: 'decimal',
                                useGrouping: false,
                                minimumFractionDigits: 2,
                                maximumFractionDigits: 5
                            });
                            var result = fmtr.format(itemCalc / parseFloat(bv).toFixed(2));
                            inner.querySelector(".tra_invoice_fields_right .tra_item_conv").innerHTML = hBTCc.value + " " + result;
                        }
                    }
                });

                var discount = parseFloat(el.querySelector(".tra_invoice_discount").value) || 0;
                var shipping = parseFloat(el.querySelector(".tra_invoice_shipping").value) || 0;
                var tax = el.querySelector(".tra_invoice_tax").value || 0;

                var exFee = parseFloat(document.getElementById("hExchangeFee").value) || 0;
                var netFee = parseFloat(document.getElementById("hNetworkFee").value) || 0;
                var minFee = parseFloat(document.getElementById("hMinFee").value) || 0;
                var exFeeValue = Math.floor((parseFloat(subTotal) + parseFloat(tax) + parseFloat(shipping) - parseFloat(discount)) * exFee) / 100;
                //exFeeValue = Math.round(exFeeValue * 100) / 100;
                exFeeValue = Math.floor(Math.fixRounding(exFeeValue * 100,2)) / 100;

                if (exFeeValue + netFee < minFee) {//anton needs for fees
                    netFee = minFee; //netFee + minFee - exFeeValue;
                }
                netFeeInputBox.value = netFee;
                exFeeInUSD.innerHTML = formatter.format(exFeeValue);
                var fees = exFeeValue + parseFloat(netFee);

                //var subWFee = subTotal + fees;
                //var subWFeePlus = subWFee - parseFloat(discount) + parseFloat(shipping) + parseFloat(tax)
                var subWFeePlus = (subTotal + parseFloat(tax) + parseFloat(shipping) - parseFloat(discount)) + fees;
                var total = subWFeePlus.toFixed(2);
                el.querySelector(".tra_invoice_total").innerHTML = formatter.format(total);
                el.querySelector(".tra_invoice_subtotal").value = formatter.format(subTotal);
                el.querySelector(".tra_invoice_subtotal").setAttribute("data-sub", subTotal);
            });
        } else {
            var parent = x.closest(".tra_invoice_body");
            var invoiceItems = parent.querySelectorAll(".tra_invoice_fields");
            var exFeeInUSD = parent.querySelector(".exFeeInUSD");
            var netFeeInputBox = parent.querySelector(".tra_invoice_netfee");
            var subTotal = 0;
            invoiceItems.forEach(el => {
                var amount = parseFloat(el.querySelector(".tra_invoice_price input").value).toFixed(2);
                var qty = parseFloat(el.querySelector(".tra_invoice_qty input").value).toFixed(2) || 1;
                var boxAmount = el.querySelector(".tra_invoice_fields_right span");
                var itemCalc = amount * qty;
                itemCalc = itemCalc || 0;
                subTotal += itemCalc;
                boxAmount.innerHTML = formatter.format(itemCalc);

                /* convert btc */
                var hBTCPr = document.getElementById("hToPrice");
                var hBTCc = document.getElementById("hToCoin");
                if (hBTCPr) {
                    var bv = hBTCPr.value;
                    if (bv != "") {
                        var place = (".tra_invoice_fields_right");
                        var fmtr = new Intl.NumberFormat('us-us', {
                            style: 'decimal',
                            useGrouping: false,
                            minimumFractionDigits: 2,
                            maximumFractionDigits: 5
                        });
                        var result = fmtr.format(itemCalc / parseFloat(bv).toFixed(2));
                        el.querySelector(".tra_invoice_fields_right .tra_item_conv").innerHTML = hBTCc.value + " " + result;
                    }
                }
            });

            var discount = parseFloat(parent.querySelector(".tra_invoice_discount").value) || 0;
            var shipping = parseFloat(parent.querySelector(".tra_invoice_shipping").value) || 0;
            var tax = parent.querySelector(".tra_invoice_tax").value || 0;

            var exFee = parseFloat(document.getElementById("hExchangeFee").value) || 0;
            var netFee = parseFloat(document.getElementById("hNetworkFee").value) || 0;
            var minFee = parseFloat(document.getElementById("hMinFee").value) || 0; 
            var exFeeValue = Math.floor((parseFloat(subTotal) + parseFloat(tax) + parseFloat(shipping) - parseFloat(discount)) * exFee) / 100;
            //exFeeValue = Math.round(exFeeValue * 100) / 100;
            exFeeValue = Math.floor(Math.fixRounding(exFeeValue * 100,2)) / 100;

            if (exFeeValue + netFee < minFee) { //anton needs for fees
                netFee = minFee;//netFee + minFee - exFeeValue;
            }
            netFeeInputBox.value = netFee;
            exFeeInUSD.innerHTML = formatter.format(exFeeValue);
            var fees = exFeeValue + parseFloat(netFee);

            //var subWFee = subTotal + fees;
            //var subWFeePlus = subWFee - parseFloat(discount) + parseFloat(shipping) + parseFloat(tax)
            var subWFeePlus = (subTotal + parseFloat(tax) + parseFloat(shipping) - parseFloat(discount)) + fees;
            var total = subWFeePlus.toFixed(2);
            parent.querySelector(".tra_invoice_total").innerHTML = formatter.format(total);
            parent.querySelector(".tra_invoice_subtotal").value = formatter.format(subTotal);
            parent.querySelector(".tra_invoice_subtotal").setAttribute("data-sub", subTotal);

        }
    }, 250);
}

function invoiceResetItems(x) {
    event.stopPropagation();
    var parent = x.closest(".tra_invoice");
    var fBody = x.closest(".tra_invoice").querySelector(".tra_invoice_body");
    var c = 0;
    fBody.querySelectorAll(".tra_invoice_fields").forEach((el) => {
        if (c > 0) {
            el.remove();
        } else {
            el.querySelector(".tra_invoice_item input").value = "";
            el.querySelector(".tra_invoice_price input").value = "";
            el.querySelector(".tra_invoice_qty input").value = "";
            el.querySelector(".tra_invoice_desc").value = "";
        }
        c += 1;
    });
    hRowCount(parent);
    parent.classList.add("active");
    traInvoiceAmountCalc("all");
    if (x0(".OverlayBoxWrapper")) {
        overlayBox.setsize();
    }
}

function invoiceCopyLastPaid(x) {
    event.stopPropagation();
    var lblDate = x0(".lblLastPaidDate");
    if (lblDate && lblDate.innerHTML != "n/a" && lblDate.innerHTML != "") {
        var id = x0(".cboProfile").value;
        head.ready(["jquery"], function () {
            $.ajax({
                type: "POST",
                url: "/api/Site/transferRenderLastInvoice?" + "profileID=" + id,
                data: "",
                success: function (data) {
                    var privateInvoice = document.getElementById("traInvoice1");
                    if (privateInvoice) {
                        $(privateInvoice).replaceWith(data);
                        var privateInvoice = document.getElementById("traInvoice1");
                        privateInvoice.classList.add("active");
                        privateInvoice.querySelector(".copyLastPaid").classList.remove("d-none");
                        traInvoiceAmountCalc("all");
                    }
                },
                error: function (data) {
                    var errorBox = document.querySelector(".divError");
                    var errorData = data;
                    if (errorBox) {
                        var text = "";
                        for (let i = 0; i < errorData.length; i++) {
                            text += "<span class='errorBoxLine'>" + errorData[i].Value + "</span>";
                            var eID = errorData[i].ID;
                            if (eID != null && eID != "critical") {
                                document.getElementsByName(eID)[0].classList.add("error");
                            }
                        }
                        errorBox.innerHTML = "<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + text + "</div>";
                        errorBox.scrollIntoView({ behavior: 'smooth' });
                    }
                }
            });
        });
    } else {
        var errorBox = document.querySelector(".divError");
        if (errorBox) {
            errorBox.innerHTML = "<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>Please select a profile with existing previous invoice.</div>";
            errorBox.scrollIntoView({ behavior: 'smooth' });
        }
    }
}



        function assignDateFields() {
            var dateFields = document.querySelectorAll(".tinydatepicker-init");
            dateFields.forEach(function (field) {
                let mode = 'dp-below';
                if (isMobile) {
                    mode = 'dp-modal';
                }
                TinyDatePicker(field, { mode: mode });
            });
        }

        function switchStep(id) {
            var step1 = document.querySelector(".payStep.step1");
            var step2 = document.querySelector(".payStep.step2");
            var step1lnk = document.querySelector(".payStepLnk.step1");
            var step2lnk = document.querySelector(".payStepLnk.step2");

            if (id != undefined && id != null && id != "") {
                step1.classList.add("d-none");
                step2.classList.remove("d-none");
                step1lnk.classList.add("done");
                step2lnk.classList.remove("disabled");
            } else {
                step1.classList.remove("d-none");
                step2.classList.add("d-none");
                step1lnk.classList.remove("done");
                step2lnk.classList.add("disabled");
            }
        }

        function renderInvoices(id) {
            var profileID = id;
            switchStep(profileID);
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "GET",
                    url: "/api/Site/transferRenderInvoice?id=" + profileID + "",
                    data: '',
                    success: function (data) {
                        document.querySelector(".tra_mid").innerHTML = data; 
                        var privateInvoice = document.getElementById("traInvoice1");
                        var publicInvoice = document.getElementById("traInvoice2");
                        var salesInvoice = document.getElementById("traInvoice3");

                        if (privateInvoice) {
                            privateInvoice.classList.add("active");
                            var privateRec = document.getElementById("hReceipientPrivate").value.replace(/~/g, "<br/>");
                            if (privateRec != "") {
                                document.querySelector(".invoiceToTooltip.private").setAttribute("data-tooltip", "<span style='font-size:12px;'><strong class='d-block'>Recipient:</strong>" + privateRec + "</span>");
                                document.querySelector(".invoiceToTooltip.private").addEventListener("click", function(event){
                                    event.preventDefault();
                                    event.stopPropagation();
                                });
                            }
                            //privateInvoice.querySelector(".copyLastPaid").classList.remove("d-none");
                        }
                        if (publicInvoice) {
                            publicInvoice.classList.add("active");
                            var publicRec = document.getElementById("hReceipientPublic").value.replace(/~/g, "<br/>");
                            if (publicRec != "") {
                                document.querySelector(".invoiceToTooltip.public").setAttribute("data-tooltip", "<span style='font-size:12px;'><strong class='d-block'>Recipient:</strong>" + publicRec + "</span>");
                                document.querySelector(".invoiceToTooltip.public").addEventListener("click", function(event){
                                    event.preventDefault();
                                    event.stopPropagation();
                                });
                            }
                        }
                        if (salesInvoice) {
                            var sIname = document.getElementById("txtItemName3.1");
                            if (sIname) {
                                var hProfilePublic = document.getElementById("hProfileSale");
                                sIname.value = hProfilePublic.value.replace(/~/g, "<br/>");;
                            }
                        }
                        qTipLoad();
                        getFees();
                        profileSet();
                        replenishToggle();
                    },
                    error: function (data) {
                        ajaxErrorMulti(data, true);
                    }
                });
            });
            return false
        }
        
        head.load({ tinypicker: "/Scripts/tiny-date-picker.min.js" }, { tinypickercss: "/Scripts/tiny-date-picker.min.css" }, function () {
            assignDateFields();
        });

        function profileChange(x) {
            var selProfile = x.options[x.selectedIndex].value;
            loading ? loading.classList.add("visible") : void 0;
            __doPostBack('<%= cboProfile.ClientID  %>', '');
            history.pushState({ pid: selProfile }, "Transfer / Payee ID: " + selProfile + "", "?pid=" + selProfile + "");
        }

        function selectProfile(id, e) {
            var i = id;
            $('.cboProfile option[value="' + i + '"]').prop('selected', true);
            $(".payeeBox").removeClass("active");
            $(".payeeBox[data-id='" + id + "']").addClass("active");
            setTimeout(function(){
                $(".cboProfile").change();
                $(".cboProfile").click();
            }, 200);
        }

        var prm = Sys.WebForms.PageRequestManager.getInstance();
        prm.add_endRequest(function (s, e) {   
            showInvoices(s, e);
        });
        <%if request.Params("pid") <> "" Then%>
            window.setTimeout(showInvoices(), 2000);
        <%  End If%>

        function showInvoices(s, e) {
            loading ? loading.classList.remove("visible") : void 0;

            if (s == undefined) {
                renderInvoices(document.body.querySelector('.cboProfile').value);
            }
            else
                if (s && s._activeElement && s._activeElement != undefined && (s._activeElement.classList.contains("cboProfile") || s._activeElement.closest(".cboProfile"))) {
                    var proFileID = 0;
                    if (s._activeElement.classList.contains("cboProfile")) {
                        proFileID = s._activeElement.value;
                    } else {
                        proFileID = s._activeElement.closest(".cboProfile").value;
                    }
                    renderInvoices(proFileID);
                }

            window.setTimeout(freqFields(), 300);
            window.scrollTo(0, 0);
        }

        function payeeEdit(id) {
            <%If screenMode = "bill" Then%>
            let vendor = "vendor" + id;
            let w = 600;
            <%elseIf screenMode = "withdraw" Then%>
            let vendor = "bank" + id;
            let w = 600;
            <%else%>
            let vendor = "wire" + id;
            let w = 600;
            <%End if%>
            loading ? loading.classList.add("visible") : void 0;

            postAjax("/api/Site/profilesEdit", { id: vendor }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                let content = "<div class='editModuleBody'><h2 class='mSleek_title'>Edit </h2>" + data + "</div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='payeeSave(\"" + vendor +"\")' class='btn btn-primary'>Save</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";

                overlayBox.setup({
                    content: content,
                    width: w,
                    customclass: "editModule gridEdit widget-form",
                    modal: true,
                    mobileSleek: true,
                    hideX: true,
                    onOpen: function () {
                        profilesEditXtra();
                    },
                    onClose: function () {
                    } 
                });


            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }

        function payeeSave(id) {
            loading ? loading.classList.add("visible") : void 0;
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/profilesSave?id=" + id,
                    data: $(document.forms["frmEdit"]).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        window.location.reload()
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }

        function profileSet() {
            var hProfilePrivate = document.getElementById("hProfilePrivate");
            var hProfilePublic = document.getElementById("hProfilePublic");
            var tra1 = document.getElementById("traInvoice1"); //private
            var tra2 = document.getElementById("traInvoice2"); //public
            if (hProfilePrivate && tra1) {
                document.getElementById("txtItemName1.1").value = hProfilePrivate.value;
            }
            if (hProfilePublic && tra2) {
                document.getElementById("txtItemName2.1").value = hProfilePublic.value;
            }
        }

        function getWalletAddress() {
            content = "<div class='editModuleBody'>" +
                  "<div id='popupProfileEditError' class='popupError' style='display:none'></div>" +
                  "<form name='frmWallet' id='frmWallet'>" +
                  "<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Destination Address:</label><div class='col-sm-8'><input type='text' id='txtWallet' name='txtWallet' class='form-control' placeholder='Wallet Address' value=''/></div></div>" +
                    "</form>" +
                  "</div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='captureWallet()' class='btn btn-primary'>Save</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";

            overlayBox.setup({
                content: content,
                width: 600,
                mobileSleek: true,
                hideX: true,
                customclass: "editModule passChange",
                title: "Destination Wallet Address"
            });
        }

        function captureWallet() {
            document.getElementById("hWalletAddress").value = document.getElementById("txtWallet").value;
            saveTransfer();
        }


        function saveTransfer() {
            if (document.getElementById("hWalletAddress").value == '') {
                getWalletAddress();
                return
            }

            loading ? loading.classList.add("visible") : void 0;

            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/transferSave",
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;

                        pa("invoicepay");
                        return true;                        
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        var errorBox = document.querySelector(".divError");
                        ajaxErrorMulti(data, false);
                        setTimeout(function () {
                            var erH = errorBox.clientHeight;
                            errorBox.style.height = erH +"px";
                            errorBox.classList.add("floating");
                            window.addEventListener('scroll', errorBoxScrolling, false);
                        }, 100);
                    }
                });
            });
        }

        function errorBoxScrolling() {
            var ebTop = document.querySelector(".divError");
            var ebTopN = 0;
            if (ebTop) {
                ebTopN = ebTop.offsetTop;
                if (window.pageYOffset <= ebTopN) {
                    ebTop.classList.remove("floating");
                    ebTop.style.height = "";
                    window.removeEventListener('scroll', errorBoxScrolling, false);
                }
            }
        }

        function initiateTransfer() {
            loading ? loading.classList.add("visible") : void 0;
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/transferInitiate?token=" + token,
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        paymentConfirmation(data);
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }



        function paymentConfirmation(data) {
            var d = data;
            var blockAc = "";
            if (d.blockchain != "") {
                blockAc = " <a href='"+ d.blockchain +"' class='btn btn-danger' target='_blank'>Blockchain Activity</a>";
            }

            content = "<div class='editModuleBody widget text-center'>" +
                "<div id='popupProfileEditError' class='popupError' style='display:none'></div>" +
                "<img src='/Content/icons/app/confirmation.svg' class='payBill-confirm-icon' />" +
                "<h2>Payment Successful</h2>" +
                "<div class='payeeInfo_cp'>" +
                "   <span class='payeeInfo_lbl'>Payee Information</span>" +
                "   <span class='payeeInfo_w wrap'>" + d.wallet + "</span>" +
                "   <span class='payeeInfo_wn wrap'>" + d.walletname + "</span>";
                if (d.walletdesc != "") {
                    content += "   <span class='payeeInfo_wd wrap'>" + d.walletdesc + "</span>";
                }
                content += "   <span class='payeeInfo_lbl scnd'>Total Amount</span>" +
                "   <span class='payeeInfo_a'>" + d.amount + "</span>" +
                "</div>" +
                    "</div><div class='editModuleFooter widget'> <a href='/Pay/Bill' class='btn btn-primary' onclick='showLoading()'>Make Another Payment</a> <a href='/Transactions?w=" + d.sourcewallet + "' onclick='showLoading()' class='btn btn-danger' onclick='showLoading()'>Account Activity</a> "+ blockAc +" <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Close</a> </div>";

            overlayBox.setup({
                content: content,
                width: 420,
                customclass: "payBill_confirm successful",
                title: "",
                modal: true,
                hideX: true,
                mobileSleek: true,
                onOpen: function () {
                    
                }
            });
        }

        function getFees() {
            var exFee = document.getElementById("hExchangeFee").value;
            var netFee = document.getElementById("hNetworkFee").value;
            document.querySelectorAll(".tra_invoice_exfee").forEach((el) => {
                el.value = exFee;
            });
            //document.querySelectorAll(".tra_invoice_netfee").forEach((el) => {
            //    el.value = netFee;
            //});
            traInvoiceAmountCalc("all");
        }

        function freqFields() {
            var freq = document.getElementById("MainContent_cboFrequency").value;
            var profile = document.querySelector(".cboProfile").value;
            var traBottom = document.querySelector(".tra_bottom");
            if (profile != "") {
                document.getElementById("MainContent_cboFrequency").removeAttribute("disabled");
                traBottom.classList.remove("d-none");

                if (freq != 0) {
                    //document.getElementById("MainContent_cboPayDate").setAttribute("disabled", "disabled");
                    //document.getElementById("MainContent_cboPayTime").setAttribute("disabled", "disabled");
                    document.getElementById("MainContent_txtInvoice").setAttribute("disabled", "disabled");
                    document.getElementById("MainContent_txtDate").setAttribute("disabled", "disabled");
                    document.getElementById("MainContent_txtReference").setAttribute("disabled", "disabled");
                } else {
                    document.getElementById("MainContent_cboPayDate").removeAttribute("disabled");
                    document.getElementById("MainContent_cboPayTime").removeAttribute("disabled");
                    document.getElementById("MainContent_txtInvoice").removeAttribute("disabled");
                    document.getElementById("MainContent_txtDate").removeAttribute("disabled");
                    document.getElementById("MainContent_txtReference").removeAttribute("disabled");
                }
            } else {
                document.getElementById("MainContent_cboFrequency").setAttribute("disabled", "disabled");
                traBottom.classList.add("d-none");
            }
        }

        freqFields();

        function replenishToggle() {
            var hReplenishAmount = document.getElementById("hReplenishAmount");
            var traNetLine = document.querySelector(".tra_invSum_line.netFee");
            var additionalFee = document.getElementById("additionalFee");
            if (hReplenishAmount) {
                if (hReplenishAmount.value != "") {
                    traNetLine.classList.add("hasAddFee");
                    additionalFee.classList.remove("d-none");
                    additionalFee.innerHTML = "Includes $"+ hReplenishAmount.value +" ETH";
                } else {
                    traNetLine.classList.remove("hasAddFee");
                    additionalFee.classList.add("d-none");
                }
            }
        }

        function payeeToggle(f) {
            head.ready(["jquery"], function () {
                $(".payee_toggle a").removeClass("active");
                $(".payee_srchBox").hide();
                if (f == 0) {
                    $(".recentVendors_wrp").show();
                    $("#payeeTogAll").addClass("active");
                } else if (f == 1) {
                    $(".recentVendors_wrp").hide();
                    $(".recentVendors_wrp.recent").show();
                    $("#payeeTogRec").addClass("active");
                } else if (f == 2) {
                    /* search */
                    $(".recentVendors_wrp").show();
                    $(".payee_srchBox").show();
                    $(".payee_srchBox input").focus();
                    $("#payeeSearch").val("");
                    $("#payeeSearch").unbind("keyup").bind("keyup", function (e) {
                        searchPayees();
                    });
                } else if (f == 3) {
                    /* search */
                    $(".payee_srchBox").hide();
                    $(".payee_srchBox input").blur();
                    $(".recentVendors_wrp").show();
                    $("#payeeTogAll").addClass("active");
                    $("#payeeSearch").unbind("keyup");
                }
            });
        }


        var srchPayees;
        function searchPayees() {
            clearTimeout(srchPayees);
            srchPayees = setTimeout(function () {
                var icon = $(".payee_srchBox a");
                icon.append("<div class='inlineLoader-small'></div>");
                var input, filter, table, tr, td, i, txtValue;
                input = $("#payeeSearch");
                filter = input[0].value.toUpperCase();
                tr = document.querySelectorAll(".recentVendors_wrp");

                // Loop through all table rows, and hide those who don't match the search query
                for (i = 0; i < tr.length; i++) {
                    td = tr[i].querySelectorAll("span");
                    var found = false;
                    tdsearch: for (a = 0; a < td.length; a++) {
                        if (td[a]) {
                            txtValue = td[a].textContent || td[a].innerText;
                            if (txtValue.toUpperCase().indexOf(filter) > -1) {
                                //tr[i].style.display = "";
                                found = true;
                                break tdsearch;
                            } else {
                                //tr[i].style.display = "none";
                                found = false;
                            }
                        }
                    }
                    if (found) {
                        tr[i].style.display = "";
                    } else {
                        tr[i].style.display = "none";
                    }
                }
                setTimeout(function () {
                    icon.find("div").remove();
                }, 100);
            }, 250);
        }

        var recSearchTmr;
        function searchGiftCards() {
            clearTimeout(recSearchTmr);
            recSearchTmr = setTimeout(function () {
                var icon = $(".recSearchWrp").find("span");
                icon.html("<div class='inlineLoader-small'></div>");
                var input, filter, table, tr, td, i, txtValue;
                input = $(".recSearch");
                filter = input[0].value.toUpperCase();
                table = document.querySelectorAll(".gCardsList");

                var countAllVisible = 0;
                table.forEach(function (el) {
                    tr = el.querySelectorAll(".col");

                    var countVisible = 0;
                    // Loop through all table rows, and hide those who don't match the search query
                    if (filter != "") {
                        document.querySelectorAll(".payeeGroupL").forEach(function (elem) {
                            elem.style.display = "none";
                        });
                        for (i = 0; i < tr.length; i++) {
                            if (tr[i].classList.contains("payeeGroupL")) { continue;}
                            //td = tr[i].querySelectorAll("td");
                            var found = false;
                            txtValue = "";

                            txtValue = tr[i].querySelector(".gcContent").textContent || tr[i].querySelector(".gcContent").innerText;
                            if (txtValue.toUpperCase().indexOf(filter) > -1) {
                                //tr[i].style.display = "";
                                found = true;
                            } else {
                                //tr[i].style.display = "none";
                                found = false;
                            }


                            if (found) {
                                tr[i].style.display = "";
                                countVisible += 1;
                                countAllVisible += 1;
                            } else {
                                tr[i].style.display = "none";
                            }
                        }
                        if (countVisible == 0) {
                            el.parentElement.style.display = "none";
                        } else {
                            el.parentElement.style.display = "";
                        }
                    } else {
                        document.querySelectorAll(".divCards").forEach(function (tab) {tab.style.display = ""});
                        tr.forEach(function (ele) { ele.style.display = "" });
                        document.querySelectorAll(".payeeGroupL").forEach(function (elem) {
                            elem.style.display = "";
                        });
                    }


                });

                if (countAllVisible == 0) {
                    document.querySelector(".divPayeesNoRes").style.display = "";
                } else {
                    document.querySelector(".divPayeesNoRes").style.display = "none";
                }

                setTimeout(function () {
                    icon.html(icon[0].getAttribute("data-icon"));
                }, 100);
            }, 250);
        }

        function quickPay(id, e) {
            if (e.target) {
                if (e.target.classList.contains("gcBoxOptions") || e.target.closest(".gcBoxOptions") || e.target.closest(".gsContextMenu") || e.target.classList.contains("gsContextMenu") || e.target.id == "gs_mob_close" ) {
                    return false;
                }
            }
            let acb = document.querySelectorAll(".payeeBox.active");
            if (acb) {
                acb.forEach((el) => {
                    el.classList.remove("active");
                });
            }
            const pID = id || "";
            if (pID != "") {
                executePost({
                    send: [{ action: "transferPrepareQuickpay", id: pID }],
                    success: [{ "quickPayGenerate": "data" }]
                });
            }
        }

        function quickPayGenerate(data) {
            overlayBox.setup({
                content: data,
                width: 460,
                customclass: "gc-popup transfers_ob quickpay",
                modal: true,
                hideX: true,
                mobileSleek: true,
                format: "mobilefull",
                onOpen: function () {
                    paintPayees();

                    /* Quickpay speed slider */
                    head.load({ sliderjs: "/Scripts/nouiSlider/nouislider.min.js" }, { slidercss: "/Scripts/nouiSlider/nouislider.min.css" }, function () {
                        var stepSlider = document.getElementById('sliderSpeed');

                        let cboSpeed = x0("#cboSpeed");
                        if (cboSpeed) {
                            noUiSlider.create(stepSlider, {
                                start: [cboSpeed.value],
                                connect: 'lower',
                                step: 1,
                                //tooltips: true,
                                //format: {
                                //    to: function(value) {
                                //        return ["Slow","Average","Fast", "Very Fast"][Math.round(value) - 1];
                                //    },
                                //    from: Number
                                //},
                                range: {
                                    'min': [1],
                                    'max': [4]
                                },
                                pips: {
                                    mode: 'positions',
                                    values: [0, 25, 50, 75, 100],
                                    density: 100,
                                    stepped: true,
                                    format: {
                                        to: function(value) {
                                            return ["Slow","Average","Fast", "Very Fast"][Math.round(value) - 1];
                                        },
                                        from: Number
                                    }
                                }
                            });

                            var ssldr1;
                            stepSlider.noUiSlider.on("set", function (a) {
                                if (typeof a[0] != "undefined") {
                                    let n = parseInt(a[0]) || 0;
                                    if (typeof n == "number") {
                                        cboSpeed.value = n;
                                        clearTimeout(ssldr1);
                                        ssldr1 = setTimeout(function() {
                                            estimateTotal("switch");
                                        }, 300);
                                    }
                                }
                            });

                            var pips = stepSlider.querySelectorAll('.noUi-value');
                            function clickOnPip() {
                                var value = Number(this.getAttribute('data-value'));
                                stepSlider.noUiSlider.set(value);
                            }
                            for (var i = 0; i < pips.length; i++) {
                                pips[i].addEventListener('click', clickOnPip);
                            }
                        }

                    });

                },
                onClose: function () {
                }
            });
        }

        function initiateQuickPay(token) {
            executePost({
                send: [{ action: "transferInitiateQuickPay", token: token }],
                data: $(document.forms['frmEditQP']).serialize(),
                success: [{ "paymentConfirmation": "data" }]
            });
        }

        let ettmr;
        function estimateTotal(f, t) {
            if (typeof event != "undefined" && event.type == "change") { return false; } //prevent input blur to retrigger this function
            clearTimeout(ettmr);

            /* universal, do on all estimate functions */
            body.classList.add("pca");
            let txtAmount = x0("#txtAmount");
            if (!txtAmount) {
                txtAmount = x0("#txtInvoiceID");
            }
            let cboCurrency = x0("#cboCurrency") || "";
            let decimals = 2;
            let isSwitch = false;
            let selectedAssetObj = "";

            /* check function arguments and extract asset switcher case */
            for (var i = 0; i < arguments.length; i++) {
                if (arguments[i] == "switch") {
                    isSwitch = true;
                }
                if (typeof arguments[i] == "object" && arguments[i].getAttribute("data-decimals")) {
                    selectedAssetObj = arguments[i];
                }
            }

            if (isSwitch && cboCurrency != "" && selectedAssetObj != "") {
                if (selectedAssetObj.getAttribute("data-decimals")) {
                    cboCurrency.setAttribute("data-decimals", selectedAssetObj.getAttribute("data-decimals"))
                }
            }
            if (txtAmount) {
                if (cboCurrency != "" && cboCurrency.getAttribute("data-decimals")) {
                    /* get decimals from selected asset */
                    decimals = parseInt(cboCurrency.getAttribute("data-decimals"));
                }

                let currentAmount = txtAmount.getAttribute("data-val") || "";
                let newAmount = Math.fixRounding(parseFloat(txtAmount.value).toFixed(decimals), decimals);
                if (!isSwitch) {
                    /* check current value to avoid double request */
                    if (currentAmount == newAmount) { body.classList.remove("pca"); return false; }
                }
                if (txtAmount.value == "") {
                    let feeTerm = document.querySelector(".feeTerm");
                    let feeTermEst = document.querySelector(".feeTermEst");
                    resetEstimate();
                    if (feeTerm && feeTermEst) {
                        feeTerm.innerHTML = feeTerm.getAttribute("data-init");
                        feeTermEst.innerHTML = "";
                    }
                    body.classList.remove("pca");
                    return false;
                }
                //if ((txtAmount.value != "" && txtAmount.value > 0) || isSwitch && txtAmount.value != "") {
                //    txtAmount.setAttribute("data-val", newAmount);
                //    //txtAmount.blur();
                //}

            } else { console.log("Missing txtAmount Element"); body.classList.remove("pca"); return false;}
            /* end universal, do on all estimate functions */
            
            ettmr = setTimeout(function () {
                body.classList.remove("pca");
                if (txtAmount.value != "") {
                    executePost({
                        send: [{ action: "transferTransferETA" }],
                        data: $(document.forms['frmEditQP']).serialize(),
                        success: [{ "renderTotal": "data" }]
                    });
                }
            }, 500);
        }

        function renderTotal(data) {
            const d = data || "";
            if (d != "") {
                let f = d.fees;
                let eta = d.eta;
                let amount = d.amount;
                let total = d.total || "";
                let bitpayMessage = d.bitpayMessage || "";
                let bitpayAmount = d.bitpayAmount || "";
                let bpAmountBox = document.querySelector(".bp_amnt");
                let bpMsgBox = document.querySelector(".bp_msg");
                let b = document.querySelector(".feeTermEst");
                let b1 = document.querySelector(".feeTerm");
                let txtInvID = document.getElementById("txtInvoiceID");
                let txtAmount = document.getElementById("txtAmount");

                /* populate extra fields */
                document.getElementById("fromID").value = d.fromID;
                document.getElementById("toID").value = d.toID;
                document.getElementById("CoinFrom").value = d.CoinFrom;
                document.getElementById("CoinTo").value = d.CoinTo;
                document.getElementById("CoinCurrency").value = d.CoinCurrency;

                /* save amount in local storage for confirmation/2fa */
                localStorage.setItem("sendAmount", amount);

                if (x0(".popupError")) {
                    x0(".popupError").style.display = "none";
                }

                if (txtInvID) {
                    txtInvID.click();
                    txtInvID.focus();
                    txtInvID.classList.remove("error");
                } else if (txtAmount) {
                    txtAmount.click();
                    txtAmount.focus();
                    txtAmount.classList.remove("error");
                }

                if (bitpayAmount != "") {
                    bpAmountBox.innerHTML = "BitPay Amount: " + d.bitpayAsset + " " + bitpayAmount;
                    bpAmountBox.style.display = "block";
                } else if (bpAmountBox) {
                    bpAmountBox.style.display = "";
                }
                if (bitpayMessage != "") {
                    bpMsgBox.innerHTML = bitpayMessage;
                    bpMsgBox.style.display = "block";
                } else if (bpMsgBox) {
                    bpMsgBox.style.display = "";
                }

                if (b) {
                    b.classList.remove("d-none");
                    b.innerHTML = "Estimated fee: " + formatter.format(f) + "<br>Completion ETA: " + eta;
                }

                if (total != "") {
                    b1.innerHTML = "<strong>Total Amount: " + formatter.format(total) + "</strong>";
                } else {
                    let feeTerm = document.querySelector(".feeTerm");
                    if (feeTerm) {
                        feeTerm.innerHTML = "";
                    }
                }

                if (amount == 0 || amount == "") {
                    let feeTerm = document.querySelector(".feeTerm");
                    let feeTermEst = document.querySelector(".feeTermEst");
                    if (feeTerm && feeTermEst) {
                        feeTerm.innerHTML = feeTerm.getAttribute("data-init");
                        feeTermEst.innerHTML = "";
                    }
                }

                overlayBox.setsize();
                document.querySelectorAll("#hFee").forEach(function (el) {
                    el.value = f;
                });
                document.querySelectorAll("#hTransactionAmount").forEach(function (el) {
                    el.value = amount;
                });
            }
        }

        /* invoice page amount estimate */
        var enTtl;
    function enterTotalAmountInvoice() {
        body.classList.add("pc");
        const ev = event || "";
        if (ev != "") {
            if (ev.Key == "Enter") { return false; }
        }
        clearTimeout(enTtl);
        enTtl = setTimeout(function () {
            loading ? loading.classList.add("visible") : void 0;
            var c = x0(".lblTransferComplete");
            var element = x0(".txtAmountInvoice");
            let cboSpeedInvoice = x0("#cboSpeedInvoice").value || 0;
            element.blur();
            if (element.value == "") {
                c.innerHTML = "n/a";
                loading ? loading.classList.remove("visible") : void 0;
                body.classList.remove("pc");
            } else {
                let coin = x0("#hToCoin").value;
                let profile = x0(".cboProfile").value;
                head.ready(["jquery"], function () {
                    if (c) {
                        $.ajax({
                            type: "POST",
                            url: "/api/Site/transferTransferETA",
                            data: "txtAmount=" + element.value + "&hProfileID=" + profile + "&cboSpeed=" + cboSpeedInvoice,
                            success: function (data) {
                                let comp = data.eta;
                                let total = data.total || "";
                                c.innerHTML = comp;
                                /* save amount in local storage for confirmation/2fa */
                                localStorage.setItem("sendAmount", data.amount);

                                element.click();
                                element.focus();

                                if (total != "") {
                                    x0("#trTotalAmount").innerHTML = "Total Amount: <b>" + formatter.format(total) + "</b>";
                                }
                                x0("#hFee").value = data.fees;
                                x0("#hTransactionAmount").value = data.amount;
                                x0("#trEstimateTotal").innerHTML = "Estimated Fee: <b>" + formatter.format(data.fees) + "</b>";

                                /* populate extra fields */
                                document.getElementById("fromID").value = data.fromID;
                                document.getElementById("toID").value = data.toID;
                                document.getElementById("CoinFrom").value = data.CoinFrom;
                                document.getElementById("CoinTo").value = data.CoinTo;
                                document.getElementById("CoinCurrency").value = data.CoinCurrency;

                                loading ? loading.classList.remove("visible") : void 0;
                                body.classList.remove("pc");
                            },
                            error: function (data) {
                                body.classList.remove("pc");
                                loading ? loading.classList.remove("visible") : void 0;
                                ajaxErrorMulti(data, true);
                                return false;
                            }
                        });
                    }
                });
            }
        }, 800);
    }



    /* invoice page speed slider */
    head.load({ sliderjs: "/Scripts/nouiSlider/nouislider.min.js" }, { slidercss: "/Scripts/nouiSlider/nouislider.min.css" }, function () {
        var stepSliderInvoice = document.getElementById('sliderSpeedInvoice');

        let cboSpeed = x0("#cboSpeedInvoice");
        if (cboSpeed) {
            let cboSpeedValue = cboSpeed.value;
            noUiSlider.create(stepSliderInvoice, {
                start: [cboSpeedValue],
                connect: 'lower',
                step: 1,
                range: {
                    'min': [1],
                    'max': [4]
                },
                pips: {
                    mode: 'positions',
                    values: [0, 25, 50, 75, 100],
                    density: 100,
                    stepped: true,
                    format: {
                        to: function(value) {
                                return ["Slow","Average","Fast", "Very Fast"][Math.round(value) - 1];
                        },
                        from: Number
                    }
                }
            });

            var ssldr1;
            stepSliderInvoice.noUiSlider.on("set", function (a) {
                if (typeof a[0] != "undefined") {
                    let n = parseInt(a[0]) || 0;
                    if (typeof n == "number") {
                        cboSpeed.value = n;
                        clearTimeout(ssldr1);
                        ssldr1 = setTimeout(function() {
                            enterTotalAmountInvoice();
                        }, 300);
                    }
                }
            });

            var pips = stepSliderInvoice.querySelectorAll('.noUi-value');
            function clickOnPip() {
                var value = Number(this.getAttribute('data-value'));
                stepSliderInvoice.noUiSlider.set(value);
            }
            for (var i = 0; i < pips.length; i++) {
                pips[i].addEventListener('click', clickOnPip);
            }
        }

    });

    head.ready(["jquery"], function () {
        $(document).bind('gsContextMenuClose', function () { payeeToggle(0); });
    });

    function componentToHex(c) {
        var hex = c.toString(16);
        return hex.length == 1 ? "0" + hex : hex;
    }

    function hexToRgb(hex) {
        var result = /^#?([a-f\d]{2})([a-f\d]{2})([a-f\d]{2})$/i.exec(hex);
        return result ? {
            r: parseInt(result[1], 16),
            g: parseInt(result[2], 16),
            b: parseInt(result[3], 16)
        } : null;
    }

    function rgbToHex(r, g, b) {
        return componentToHex(r) + componentToHex(g) + componentToHex(b);
    }

    function luminanace(r, g, b) {
        var a = [r, g, b].map(function (v) {
            v /= 255;
            return v <= 0.03928
                ? v / 12.92
                : Math.pow( (v + 0.055) / 1.055, 2.4 );
        });
        return a[0] * 0.2126 + a[1] * 0.7152 + a[2] * 0.0722;
    }

    function checkContrast(rgb2) {
        var lum = luminanace(rgb2[0], rgb2[1], rgb2[2]);
        var brightest = Math.max(1, lum);
        var darkest = Math.min(1, lum);
        return (brightest + 0.05)
             / (darkest + 0.05) >= 3;
    }

    function hashCode(str) {
        var hash = 0;
        for (var i = 0; i < str.length; i++) {
            hash = str.charCodeAt(i) + ((hash << 5) - hash);
        }
        return hash;
    } 

    function adjustContrast(value) {
        var r = value[0];
        var g = value[1];
        var b = value[2];
        var newColor = [r !== 0 ? parseInt(r/1.05, 10) : r, g !== 0 ? parseInt(g/1.05, 10): g, b];

        if (checkContrast(newColor) ) {
            return rgbToHex(newColor[0], newColor[1], newColor[2] );
        } else {
            return adjustContrast(newColor);
        }
    }


    function intToRGB(i){
        var c = (i & 0x00FFFFFF)
            .toString(16)
            .toUpperCase();
        var color = "00000".substring(0, 6 - c.length) + c;
        var rgb = hexToRgb(color);
        var rgbArray = [rgb.r, rgb.g, rgb.b];

        if (!checkContrast(rgbArray)) {
            color = adjustContrast(rgbArray);
        }

        return "#" + color;
    }

    function paintPayees(){

            var payeeBox = document.querySelectorAll(".payeeBox");
            var elID = "";
            var ele = "";
            var count = 0;
            payeeBox.forEach(function (el) {
                count += 15;
                if (count > 700) {
                    count = 0;
                }
                setTimeout(function(){
                    elID = el.getAttribute("data-name");
                    var color = intToRGB(hashCode(elID));
                    el.querySelector(".payee_circle div").style.borderColor = color;
                    el.querySelector(".payee_circle span").style.color = color;
                }, count);
            });
    }

    paintPayees();

    window.addEventListener('popstate', function (e) {
        if (window.location.search == "") {
            window.location.reload();
        }
    });

    </script>
</asp:Content>
