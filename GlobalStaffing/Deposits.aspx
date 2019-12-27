<%@ Page Title="Deposits" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Deposits.aspx.vb" Inherits="GlobalStaffing.Deposits" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">


    <asp:UpdatePanel ID="updTransaction" runat="server">
    <ContentTemplate>

        
        <asp:HiddenField ID="hTabActive" runat="server" />
        <asp:HiddenField ID="hAction" runat="server" EnableViewState="False" />
        <asp:HiddenField ID="hActionValue" runat="server" EnableViewState="False" />
        <asp:HiddenField ID="hChangelly" runat="server" ClientIDMode="Static" EnableViewState="false" Value='<script src="https://widget.changelly.com/affiliate.js"></script> <iframe src="https://widget.changelly.com?currencies=gusd,usdt,tusd,dash,bch,bcd,xrp,eos,etc,dai,bnb,usdc,btc,eth&from=eth&to=usdc&amount=1&address=<%=tempWallet %>&fiat=true&fixedTo=true&theme=deep-purple&merchant_id=yhi3rluo2x2lfdyy&payment_id=" width="100%" height="600" class="changelly" scrolling="no" onLoad="function ce(e){var t=e.target,n=t.parentNode,r=t.contentWindow,o=function(){return r.postMessage({width:n.offsetWidth},V.url)};window.addEventListener(""resize"",o),o()};ce.apply(this, arguments);" style="min-width: 100%; width: 100px; overflow-y: hidden; border: none">Cannot load widget</iframe>' />
    
        <div class="page_top_wTabs">
            <div class="container">
                <div class="content_title wBtn">
                    <h2><%: Title %></h2>
                    <a href="/DepositSchedule" class="btn btn-primary btn-sm wire round">Recurring Deposit</a>
                </div>
                <div class="switch_tabs">
                    <a class="switch_tab <%=If(hTabActive.Value = "DepositC", "active", "")%>" <%=If(coinbaseAPI = "", "disabled='disabled'", "") %> data-id="sw_depositc">Coinbase Deposit</a>
                    <a class="switch_tab <%=If(hTabActive.Value = "DepositW", "active", "")%>" data-id="sw_depositw">Wallet Deposit</a>
                </div>
            </div>
        </div>

        <div class="container page_main">
            <div class="switch_tabs_component">

            <div class="switch_tabs_content">
                <div id="sw_depositc" class="switch_tab_box <%=If(hTabActive.Value = "DepositC", "active", "")%>">
                    <div class="form_regular deposit fl cb borderRadius shadow-normal">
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
                            <label for='<%= optCoinbaseD.ClientID %>'>Dollar - (<%=availDollar %>)</label>
                            <input type='radio' name='optCoinbase' id='optCoinbaseC' class="optCoinbaseC" value='usdc' runat="server" />
                            <label for='<%= optCoinbaseC.ClientID %>'>Coin - (<%=availCoin %>)</label>
                        </div>

                        <%--<hr style="margin-left:-30px; margin-right:-30px;">--%>

                        <div class="input-group">
                            <div class="input-group-prepend">
                                <div class="dropdown show dep_widget_curdd">
                                  <a class="btn btn-default dropdown-toggle" href="#" role="button" id="dep_curDD" data-toggle="dropdown" aria-haspopup="true" aria-expanded="false">
                                    Select
                                  </a>
                                  <div class="dropdown-menu" aria-labelledby="dep_curDD">
                                    <a class="dropdown-item" href="javascript:void(0)" onclick="depCurrencySel('Dollar')"><p>Dollar</p><span> - (<%=availDollar %>)</span></a>
                                    <a class="dropdown-item" href="javascript:void(0)" onclick="depCurrencySel('Coin')"><p>Coin</p><span> - (<%=availCoin %>)</span></a>
                                  </div>
                                </div>
                            </div>
                            <asp:TextBox ID="txtAmount" type="number" runat="server" CssClass="form-control depositAmount" Enabled="False" placeholder="Amount"></asp:TextBox> 
                        </div>
                        <button type="button" Class="btn btn-block btn-primary btn-glow depositSubmit" onclick="saveDeposit()">Initiate Deposit</button>
                    </div>
                </div>

                <div id="sw_depositw" class="switch_tab_box <%=If(hTabActive.Value = "DepositW", "active", "")%>">

                    <div class="form_regular deposit fl cl borderRadius shadow-normal">
                        <div class="depoQRPopup">
                            <span class="h6 t-6 mb-1 db">Deposit USDC only!</span>
                            <span class="qrDepoInst">Use <a href="javascript:void(0)" class="t-6" onclick="exchangeDeposit()">Exchange & Depost</a> to deposit any other currency.</span>
                            <div runat="server" id="divQRCode" class="divQRCode"><img id="cQi" src="/?action=qrimg" width="205" height="205"/></div>
                            <div class="qrDepoInfo">
                                <span class="qrDepoInst">Scan the QR-code or use manual payment address.</span>
                                <span class="qrDepoAddressTtl">
                                    <b id="pAddLbl" data-text="Payment Address">Payment Address</b>
                                    <a href="https://etherscan.io/address/<%=tempWallet %>" class="link-icon" target="_blank"><svg class="icon-wallet-money"><use xlink:href="/content/icons/icons.svg#icon-wallet-money"></use></svg>Open Wallet</a>
                                </span>
                                <input id="divAddress" class="qrDepoAddress" value="<%=tempWallet %>" readonly onclick="clipBoard(this)" />
                            </div>
                            <div class="dep_wallet_pending d-block w100">
                                <span><%=walletPendingCoin %></span>
                            </div>
                        </div>
                    </div>
                    <div class="form_regular deposit exchangeDeposit fl cl borderRadius shadow-normal">
                        <div class="dt w100 text-center">
                            <a href="javascript:void(0)" onclick="exchangeDeposit()" class="btn btn-sm wire black btn-primary round">Exchange & Deposit</a>
                        </div>
                    </div>
                </div>


                <div id="sw_history" class="switch_tab_box <%=If(hTabActive.Value = "History", "active", "")%>">
                    <div class="row tight scheduleBoxWrp">
                        <div class="col col-sm-4">
                            <div class="form-group">
                                <label for="exampleInputEmail1">From:</label>
                                <asp:TextBox ID="txtHistoryFromDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="From date..." autocomplete="off"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col col-sm-4">
                            <div class="form-group">
                                <label for="exampleInputEmail1">To:</label>
                                <asp:TextBox ID="txtHistoryToDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="To date..." autocomplete="off"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col col-sm-4">
                            <div class="form-group">
                                <label for="exampleInputEmail1">Status:</label>
                                <asp:DropDownList ID="cboHistoryStatus" runat="server" class="form-control"></asp:DropDownList>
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
                    url: window.location.pathname + "?action=search",
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        document.getElementById("divHistory").innerHTML = data;
                        document.getElementById("divHistory").scrollIntoView({ behavior: 'smooth' });
                        qTipLoad();
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        var errorData = JSON.parse(data.responseText);
                        ajaxErrorMulti(errorData, true);
                    }
                });
            });
        }

        function depCurrencySel(a) {
            var dd = document.getElementById("dep_curDD");
            var ddinput = document.querySelector(".depositAmount")
            dd.innerHTML = a;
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
       
    </script>
</asp:Content>