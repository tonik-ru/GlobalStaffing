<%@ Page Title="Onetime Deposit" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Deposits.aspx.vb" Inherits="GlobalStaffing.Deposits" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">


    <asp:UpdatePanel ID="updTransaction" runat="server">
    <ContentTemplate>

        
        <asp:HiddenField ID="hTabActive" runat="server" />
        <asp:HiddenField ID="hAction" runat="server" EnableViewState="False" />
        <asp:HiddenField ID="hActionValue" runat="server" EnableViewState="False" />
        <asp:HiddenField ID="hChangelly" runat="server" ClientIDMode="Static" EnableViewState="false" Value='<script src="https://widget.changelly.com/affiliate.js"></script> <iframe src="https://widget.changelly.com?currencies=gusd,usdt,tusd,dash,bch,bcd,usdt20,xrp,eos,etc,dai,bnb,usdc,btc,eth&from=eth&to=usdc&amount=1&address=<%=tempWallet %>&fiat=true&fixedTo=true&theme=deep-purple&merchant_id=yhi3rluo2x2lfdyy&payment_id=" width="100%" height="600" class="changelly" scrolling="no" onLoad="function ce(e){var t=e.target,n=t.parentNode,r=t.contentWindow,o=function(){return r.postMessage({width:n.offsetWidth},V.url)};window.addEventListener(""resize"",o),o()};ce.apply(this, arguments);" style="min-width: 100%; width: 100px; overflow-y: hidden; border: none">Cannot load widget</iframe>' />
    
        <script>
            var activeTab = localStorage.getItem("switchTabsClick") || "";
            if (!activeTab || (activeTab && !"sw_depositc, sw_depositw, sw_depositsw".includes(activeTab))) {
                localStorage.setItem("switchTabsClick", document.getElementById("<%=hTabActive.ClientID %>").value === "DepositC"  ? "sw_depositc" : "sw_depositw");
            }
        </script>

        <div class="page_top_wTabs">
            <div class="container">
                <div class="content_title wBtn">
                    <h2><%: Title %></h2>
                    <a href="javascript:void(0)" class="btn btn-primary btn-w2 tdn ddn btn-glow btn-lg" data-temporary="replace-on-load" ><svg class="icon-add-plus"><use xlink:href="/ui/public/content/icons/icons.svg#icon-add-plus"></use></svg></a>
                </div>
                <div class="switch_tabs w100">
                    <a class="switch_tab" data-id="sw_depositw" data-switchrun="assignActionBtn()">Wallet Deposit</a>
                    <a class="switch_tab" data-id="sw_depositc" data-switchrun="assignActionBtn()">Coinbase Deposit</a>
                    <%If wyreAvailable Then %>
                    <a class="switch_tab" data-id="sw_depositsw" data-switchrun="loadWyreDeposit()">Wyre Deposit</a>
                    <%End if%>
                </div>
            </div>
        </div>

        <div class="container page_main clearfix">
            <div class="switch_tabs_component">

            <div class="switch_tabs_content">
                <div id="sw_depositc" class="switch_tab_box">
                    <div class="form_regular deposit fl cb borderRadius shadow-normal">
                        <div id="coinbaseDeposit" class="conbaseDepo <%=If(coinbaseAPI = "", "d-none", "") %>">
                            <h3>Deposit</h3>
                            <p>Select a currency and enter the amount you want to deposit.</p>

                            <div class="dep_widget_funds">
                                <div class="dep_widget_fundsline d">
                                    <span>Dollar:</span>
                                    <div><span><%=avDollar %> <span>(Pending: <%=pendingDollar %>)</span></span></div>
                                </div>
                                <%If pendingDollar <> "" OrElse pendingCoin <> ""Then %>
                                <div class="dep_widget_fundsline c">
                                    <span>Coin:</span>
                                    <div><span><%=avCoin %> <span>(Pending: <%=pendingCoin %>)</span></span></div>
                                </div>
                                <%end if %>
                            </div>

                            <div class="d-none">
                                <input type='radio' name='optCoinbase' id='optCoinbaseD' class="optCoinbaseD" value='usd' runat="server" />
                                <label class="form-label" for='<%= optCoinbaseD.ClientID %>'>Dollar - (<%=availDollar %>)</label>
                                <input type='radio' name='optCoinbase' id='optCoinbaseC' class="optCoinbaseC" value='usdc' runat="server" />
                                <label class="form-label" for='<%= optCoinbaseC.ClientID %>'>Coin - (<%=availCoin %>)</label>
                            </div>

                            <%--<hr style="margin-left:-30px; margin-right:-30px;">--%>

                            <div class="input-group">
                                <div class="input-group-prepend">
                                    <div class="dropdown show dep_widget_curdd">
                                      <a class="btn btn-default dropdown-toggle" href="javascript:void(0)" role="button" id="dep_curDD" data-toggle="dropdown" aria-haspopup="true" aria-expanded="false">
                                        Select
                                      </a>
                                      <div class="dropdown-menu" aria-labelledby="dep_curDD">
                                        <a class="dropdown-item" href="javascript:void(0)" onclick="depCurrencySel('Dollar')"><p>Dollar</p><span> - (<%=availDollar %>)</span></a>
                                        <a class="dropdown-item" href="javascript:void(0)" onclick="depCurrencySel('Coin')"><p>Coin</p><span> - (<%=availCoin %>)</span></a>
                                      </div>
                                    </div>
                                </div>
                                <asp:TextBox ID="txtAmount" runat="server" CssClass="form-control depositAmount" Enabled="False" placeholder="Amount" TextMode="Number"></asp:TextBox> 
                            </div>
                            <div class="d-grid gap-2">
                                <button type="button" Class="btn btn-primary btn-glow depositSubmit" onclick="saveDeposit()">Initiate Deposit</button>
                            </div>
                            <br>
                        </div>

                        <div class="missingDataMessage miss_coinbase <%=If(coinbaseAPI <> "", "d-none", "") %>" id="missingCoinbaseAccMsg">
                            <img src="/ui/public/content/images/modules/missingDataGeneral@2x.png" width="72.5" alt="Missing Payees" />
                            <span class="messageTitle">Add Your First Coinbase account.</span>
                            <span class="messageText">Please add a Coinbase account in order to make a deposit.</span>
                            <a href="javascript:void(0)" onclick="bridgeNewAccount()" class="btn btn-primary AlignCenter round btn-glow btn-lg">Add Account</a>
                            <br>
                        </div>
                    </div>
                </div>

                <div id="sw_depositw" class="switch_tab_box">

                    <div class="form_regular deposit fl cl borderRadius shadow-normal">
                        <asp:PlaceHolder ID='phQR' runat='server'></asp:PlaceHolder>

                    </div>
                </div>

                <div id="sw_depositsw" class="switch_tab_box">
                    <div id="wyreDeposit" class="grid_regular borderRadius shadow-normal">
                        <asp:PlaceHolder ID='phSW' runat='server'></asp:PlaceHolder>
                    </div>
                </div>

                <div id="sw_history" class="switch_tab_box <%=If(hTabActive.Value = "History", "active", "")%>">
                    <div class="row tight scheduleBoxWrp">
                        <div class="col col-sm-4">
                            <div class="fg mb-3">
                                <label class="form-label" for="exampleInputEmail1">From:</label>
                                <asp:TextBox ID="txtHistoryFromDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="From date..." AutoCompleteType="Disabled"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col col-sm-4">
                            <div class="fg mb-3">
                                <label class="form-label" for="exampleInputEmail1">To:</label>
                                <asp:TextBox ID="txtHistoryToDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="To date..." AutoCompleteType="Disabled"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col col-sm-4">
                            <div class="fg mb-3">
                                <label class="form-label" for="exampleInputEmail1">Status:</label>
                                <asp:DropDownList ID="cboHistoryStatus" runat="server" cssclass="form-select"></asp:DropDownList>
                            </div>
                        </div>
                    </div>

                    <button type="button" value="Search" onclick="search();" class="btn btn-primary round btn-lg btn-glow trans_acBtn">Search</button>
                    <div id="divHistory" class="trans_results"></div>
                </div>
            </div>
        </div>
        </div>
    </ContentTemplate>
    </asp:UpdatePanel>

    <script>
        function saveMapping(id) {
            __doPostBack('saveMapping', id);
        }

        function assignActionBtn(type) {
            let fakeBtn = x0("[data-temporary]");
            if (fakeBtn) { fakeBtn.remove(); }
            let ttl = x0(".content_title");
            ttl.classList.add("mdn");
            if (type == null || type == "") {
                let btnDepMain = x0("#btnDepositMain");
                if (btnDepMain) {
                    btnDepMain.remove();
                }
            }
        }

        function loadActionBtn(type) {
            let fakeBtn = x0("[data-temporary]");
            if (fakeBtn) { fakeBtn.remove(); }

            if (type == 1) {
                let oBtn = x0(".content_title a");
                let ttl = x0(".content_title");
                ttl.classList.remove("mdn");
                if (oBtn) {
                    oBtn.parentNode.removeChild(oBtn);
                }
                actionBtn = '<a href="javascript:void(0)" id="btnDepositMain" onclick="requestWyreDep();" data-title="' + langdict.gl_reqWyreDeposit + '" class="btn btn-primary btn-w2 btn-glow btn-lg"><svg class="icon-add-plus ddn tdn"><use xlink:href="/ui/public/content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn">' + langdict.gl_reqWyreDeposit + '</span></a>';
                ttl.insertAdjacentHTML('beforeend', actionBtn);
                //ttl.querySelector("h2").innerHTML = langdict.gl_ManageAccounts;
            }
        }

        function loadWyreDeposit() {
            loading ? loading.classList.add("visible") : void 0;
            postAjax("/api/Site/depositWyreDepositList", { id: "" }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                let wDep = x0("#wyreDeposit");
                if (wDep) { wDep.innerHTML = hClean(data); }
                loadActionBtn(1);
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }

        function requestWyreDep() {
            loading ? loading.classList.add("visible") : void 0;
            postAjax("/api/Site/deposiBuildWyreDepositBox", { id: "" }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                popIt("form", "single", 700, langdict.gl_reqWyreDeposit, {
                    text: data,
                    align : "left",
                    footlink: [{ name: langdict.gl_Request, onclick: "saveReqWyreDep()" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }]
                });
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }

        function saveReqWyreDep() {
            head.ready(["jquery"], function () {
                let frm = $(document.forms["frmEdit"]);
                if (frm.length > 0 && validateForm(frm[0])) {
                    loading ? loading.classList.add("visible") : void 0;
                    $.ajax({
                        type: "POST",
                        url: "/api/Site/depositSaveWyreDeposit",
                        data: frm.serialize(),
                        success: function (data) {
                            loading ? loading.classList.remove("visible") : void 0;
                            popIt('message', "success", 690, langdict.gl_reqWyreDeposit, {
                                text: data,
                                align : "left",
                                footlink: [{ name: langdict.gl_Close, onclick: "pageReload()" }]
                            });

                        }, error: function (data) {
                            loading ? loading.classList.remove("visible") : void 0;
                            ajaxErrorMulti(data, true);
                        }
                    });  
                }
            });

            //postAjax("/api/Site/depositSaveWyreDeposit", { id: "" }, function (data) {
            //    loading ? loading.classList.remove("visible") : void 0;
            //    popIt("form", "single", 700, langdict.gl_reqWyreDeposit, {
            //        text: data,
            //        footlink: [{ name: langdict.gl_Request, onclick: "saveReqWyreDep()" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }]
            //    });
            //}, function (data) {
            //    loading ? loading.classList.remove("visible") : void 0;
            //    ajaxErrorMulti(data, true);
            //});
        }

        function exchangeDeposit() {
            var ch = document.getElementById("hChangelly").value;
            overlayBox.setup({
                content: ch,
                width: 600,
                height: 550,
                padding:"0px",
                customclass: "changelly",
            });
        }

        function saveDeposit() {
            var ddinput = document.querySelector(".depositAmount");
            if (ddinput.value != "") {
                __doPostBack('saveDeposit', ddinput.value);
            } else {
                ddinput.classList.add("error");
            }
        }

        function search() {
            loading ? loading.classList.add("visible") : void 0;
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/depositsSearch",
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        document.getElementById("divHistory").innerHTML = hClean(data);
                        document.getElementById("divHistory").scrollIntoView({ behavior: 'smooth' });
                        qTipLoad();
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }

        function depCurrencySel(a) {
            var dd = document.getElementById("dep_curDD");
            var ddinput = document.querySelector(".depositAmount")
            dd.innerHTML = hClean(a);
            ddinput.value = "";
            ddinput.removeAttribute("disabled");
            if (a == "Dollar") {
                document.querySelector(".optCoinbaseD").checked = true;
                document.querySelector(".dep_widget_fundsline.d").classList.add("active");
                document.querySelector(".dep_widget_fundsline.c").classList.remove("active");
            } else {
                document.querySelector(".optCoinbaseC").checked = true;
                document.querySelector(".dep_widget_fundsline.c").classList.add("active");
                document.querySelector(".dep_widget_fundsline.d").classList.remove("active");
            }
            ddinput.focus();
        }

        function showWallet(box) {
            window.location.href = '/Deposits?wallet=' + box.options[box.selectedIndex].value;
        }
       
    </script>
</asp:Content>