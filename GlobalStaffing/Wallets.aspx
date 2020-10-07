<%@ Page Title="Accounts" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Wallets.aspx.vb" Inherits="GlobalStaffing.Wallets" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="container page_main clearfix">
        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>      
    </div>
    
    <asp:HiddenField ID="hChangelly" runat="server" ClientIDMode="Static" EnableViewState="false" Value='<script src="https://widget.changelly.com/affiliate.js"></script> <iframe src="https://widget.changelly.com?currencies=gusd,usdt,tusd,dash,bch,bcd,usdt20,xrp,eos,etc,dai,bnb,usdc,btc,eth&from=eth&to=usdc&amount=1&address=~~!!~~&fiat=true&fixedTo=true&theme=deep-purple&merchant_id=yhi3rluo2x2lfdyy&payment_id=" width="100%" height="600" class="changelly" scrolling="no" onLoad="function ce(e){var t=e.target,n=t.parentNode,r=t.contentWindow,o=function(){return r.postMessage({width:n.offsetWidth},V.url)};window.addEventListener(""resize"",o),o()};ce.apply(this, arguments);" style="min-width: 100%; width: 100px; overflow-y: hidden; border: none">Cannot load widget</iframe>' />


    <script>
        function referHelp() {
            popIt("message", "", 550, "Refer a friend", "Once someone accepts your invitation and starts using the system to pay other vendors you will earn %.<br><br>Earnings calculated based on the precent of profit from transaction, and will be applied to your Primary Account automatically once transaction was confirmed.<br><br>Spread the word :)<br><br><span class='muted' style='font-size:12px'>Note: This offer subject to change or cancellation without notice</span>");
        }

        function prepareFundCard(x, id) {
            loading ? loading.classList.add("visible") : void 0;
            var content = "";

            postAjax('/api/Site/walletPrepareFundCard', { id: id }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                content = "<div class='editModuleBody widget ns'>" + data + "</div><div class='editModuleFooter widget'> <a href='javascript:void(0)' onclick='pa(\"fundcard\");' class='btn btn-primary'>Fund Card</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";
                overlayBox.setup({
                    content: content,
                    width: 400,
                    customclass: "transferFunds card text-center",
                    mobileSleek: true,
                    hideX: true,
                    padding:"0px",
                    modal: true,
                    onOpen: function () {

                        head.load({ sliderjs: "/Scripts/nouiSlider/nouislider.min.js" }, { slidercss: "/Scripts/nouiSlider/nouislider.min.css" }, function () {
                            var stepSliderFC = document.getElementById('sliderSpeed');

                            let cboSpeed = x0("#cboSpeed");
                            if (cboSpeed) {
                                let cboSpeedValue = cboSpeed.value;
                                noUiSlider.create(stepSliderFC, {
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
                                stepSliderFC.noUiSlider.on("set", function (a) {
                                    if (typeof a[0] != "undefined") {
                                        let n = parseInt(a[0]) || 0;
                                        if (typeof n == "number") {
                                            cboSpeed.value = n;
                                            clearTimeout(ssldr1);
                                            ssldr1 = setTimeout(function() {
                                                calcTransferAmount("switch");
                                            }, 300);
                                        }
                                    }
                                });

                                var pips = stepSliderFC.querySelectorAll('.noUi-value');
                                function clickOnPip() {
                                    var value = Number(this.getAttribute('data-value'));
                                    stepSliderFC.noUiSlider.set(value);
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
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });

        }

        function confirmCardTransfer() {
            overlayBox.setup({
                content: "<div class='editModuleBody'><div class='dt AlignCenter mb-3 mt-4'><svg class='icon-check text-success' style='width:40px; height:40px;'><use xlink:href='/content/icons/icons.svg#icon-check'></use></svg></div> <h4>Transfer Initiated</h4><a href='/Wallets' class='btn btn-primary round mt-2'>Close</a></div>",
                width: 400,
                customclass: "editModule gridEdit text-center",
                modal: true,
                hideX: true,
                mobileSleek: true,
                onOpen: function () {
                    //qTipLoad();
                },
                onClose: function () {
                    //localStorage.setItem('scrollpos', window.scrollY);
                    //window.location.reload();
                }
            });
        }

        function prepareTransfer(x, id) {
            loading ? loading.classList.add("visible") : void 0;
            var content = "";

            postAjax('/api/Site/walletPrepareTransfer', { id: id }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                content = "<div class='editModuleBody widget ns'>" + data + "</div><div class='editModuleFooter widget'> <a href='javascript:void(0)' onclick='pa(\"transfer\");' class='btn btn-primary'>Transfer</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";
                overlayBox.setup({
                    content: content,
                    width: 400,
                    customclass: "transferFunds text-center",
                    mobileSleek: true,
                    format: "mobilefull",
                    hideX: true,
                    padding:"0px",
                    modal: true,
                    onOpen: function () {
                        transFundsMaxAmount();

                        head.load({ sliderjs: "/Scripts/nouiSlider/nouislider.min.js" }, { slidercss: "/Scripts/nouiSlider/nouislider.min.css" }, function () {
                            var stepSlider = document.getElementById('sliderSpeed');

                            let cboSpeed = x0("#cboSpeed");
                            if (cboSpeed) {
                                let cboSpeedValue = cboSpeed.value;
                                noUiSlider.create(stepSlider, {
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
                                stepSlider.noUiSlider.on("set", function (a) {
                                    if (typeof a[0] != "undefined") {
                                        let n = parseInt(a[0]) || 0;
                                        if (typeof n == "number") {
                                            cboSpeed.value = n;
                                            clearTimeout(ssldr1);
                                            ssldr1 = setTimeout(function() {
                                                calcTransferAmount("switch");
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
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });

        }

        function exchangeDeposit() {
            var ch = document.getElementById("hChangelly").value;
            var selAddress = document.getElementById("divAddress").value;
            ch = ch.toString().replace("~~!!~~", selAddress);
            overlayBox.setup({
                content: ch,
                width: 600,
                height: 550,
                padding: "0px",
                customclass: "changelly",
            });
        }


        document.addEventListener("DOMContentLoaded", function(event) { 
            var scrollpos = localStorage.getItem('scrollpos');
            if (scrollpos) window.scrollTo(0, scrollpos);
            localStorage.removeItem("scrollpos");
        });

        function confirmTransfer() {
            overlayBox.setup({
                content: "<div class='editModuleBody'><div class='dt AlignCenter mb-3 mt-4'><svg class='icon-check text-success' style='width:40px; height:40px;'><use xlink:href='/content/icons/icons.svg#icon-check'></use></svg></div> <h4>Transfer Initiated</h4><a href='/Wallets' class='btn btn-primary round mt-2'>Close</a></div>",
                width: 400,
                customclass: "editModule gridEdit text-center",
                modal: true,
                hideX: true,
                mobileSleek: true,
                onOpen: function () {
                    //qTipLoad();
                },
                onClose: function () {
                    //localStorage.setItem('scrollpos', window.scrollY);
                    //window.location.reload();
                }
            });
        }

        function setAmountLimits(c) {
            event.preventDefault();
            let currency = c || "USDC";
        }

        var t1;
        function calcTransferAmount(x, t) {

            if (typeof event != "undefined" && event.type == "change") { return false; } //prevent input blur to retrigger this function
            let reFocusInput = true;
            if (isMobile) {
                reFocusInput = false;
                if (event instanceof KeyboardEvent) {
                    reFocusInput = true;
                }
            }

            let input = x || "";
            if (input == "" || input == "switch") {
                input = x0("#txtAmount");
            }
            let clicked = t || "";
            let isSwitch = false;
            if (x && x == "switch") {
                isSwitch = true;
            }

            body.classList.add("pc");
            clearTimeout(t1);
            t1 = setTimeout(function () {
                body.classList.remove("pc");
                loading ? loading.classList.add("visible") : void 0;

                let elCV = input.getAttribute("data-val") || "";
                let cboCurrency = document.getElementById("cboCurrency");
                let decimals = 2;

                input.blur();

                if (isSwitch && cboCurrency && clicked != "") {
                    if (clicked.getAttribute("data-decimals")) {
                        cboCurrency.setAttribute("data-decimals", clicked.getAttribute("data-decimals"))
                    }
                }

                if (cboCurrency && cboCurrency.getAttribute("data-decimals")) {
                    decimals = parseInt(cboCurrency.getAttribute("data-decimals"));
                }
                let v = Math.fixRounding(parseFloat(input.value).toFixed(decimals), decimals);

                if (input.value == "" || input.value <= 0) {
                    let estm = document.querySelector(".transferFunds_estimate");
                    if (estm) {
                        loading ? loading.classList.remove("visible") : void 0;
                        estm.innerHTML = "$0.00";
                        input.setAttribute("data-val", "")
                        return false;
                    }
                }

                input.value = v;

                if (elCV != "" && !isSwitch) {
                    if (elCV == v) {
                        loading ? loading.classList.remove("visible") : void 0;
                        return false;
                    }
                }
                
                input.setAttribute("data-val", v);

                head.ready(["jquery"], function () {
                    $.ajax({
                        type: "POST",
                        url: "/api/Site/walletCalcTransferAmount",
                        data: $(document.forms['frmEdit']).serialize(),
                        success: function (data) {
                            let total = data['total'] || "";
                            let fees = data['fees'] || "";
                            let amount = data['amount'] || "";
                            let fromID = data['fromID'] || "";
                            let toID = data['toID'] || "";
                            let CoinFrom = data['CoinFrom'] || "";
                            let CoinTo = data['CoinTo'] || "";
                            let CoinCurrency = data['CoinCurrency'] || "";

                            if (reFocusInput) {
                                input.click();
                                input.focus();
                                console.log("input focused");
                            }

                            /* save amount in local storage for confirmation/2fa */
                            localStorage.setItem("sendAmount", amount);

                            document.getElementById("hFee").value = fees;
                            document.getElementById("fromID").value = fromID;
                            document.getElementById("toID").value = toID;
                            document.getElementById("CoinFrom").value = CoinFrom;
                            document.getElementById("CoinTo").value = CoinTo;
                            document.getElementById("CoinCurrency").value = CoinCurrency;
                            document.getElementById("hTransactionAmount").value = amount;

                            loading ? loading.classList.remove("visible") : void 0;
                            document.getElementById('divAmount').innerHTML = "<span class='transferFunds_lbl'>Total Including Estimated Fee  <%=feeInfo%> </span><span class='transferFunds_estimate'>" + formatter.format(total) + "</span>";
                            qTipLoad();
                        },
                        error: function (data) {
                            loading ? loading.classList.remove("visible") : void 0;
                            ajaxErrorMulti(data, true);
                        }
                    });
                });
            }, 800);
        }

        function forceBalanceRefresh(el, id) {
            loading ? loading.classList.add("visible") : void 0;
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/walletForceBalanceRefresh?id=" + id,
                    data: null,
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        document.getElementById('bankBalance' + id).innerHTML = "--";
                        document.getElementById('bankDate' + id).innerHTML = "--";
                        popIt("message", "success", 300, "Balance Refreshed", "Account balance has been succesfully refreshed.");
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }

        function transFundsMaxAmount() {
            let txtAmount = document.getElementById("txtAmount");
            let cboFrom = document.getElementById("cboFrom");
            txtAmount.removeAttribute("max");
            let max = cboFrom.options[cboFrom.selectedIndex].getAttribute("data-av");
            txtAmount.setAttribute("max", parseFloat(max).toFixed(2));
        }

        function matchOut() {
            let cboFrom = document.getElementById("cboFrom");
            let cboFromSV = cboFrom.options[cboFrom.selectedIndex].value;
            let cboFromAst = cboFrom.options[cboFrom.selectedIndex].getAttribute("data-asset");
            let cboTo = document.getElementById("cboTo");
            let cboToSV = cboTo.options[cboTo.selectedIndex].value;
            let cboToAst = cboTo.options[cboTo.selectedIndex].getAttribute("data-asset");
            let assets = document.querySelectorAll(".transAssetsOpt a[value]");
            let txtAmount = document.getElementById("txtAmount");
            let transAssetsCurLbl = document.querySelector(".transAssetsMenu > span");
            let cboCurrency = document.getElementById("cboCurrency");
            transAssetsCurLbl.innerHTML = cboFromAst;
            cboCurrency.value = cboFromAst;

            /* populate extra fileds */
            document.getElementById("fromID").value = cboFromSV;
            document.getElementById("toID").value = cboToSV;
            document.getElementById("CoinFrom").value = cboFromAst;
            document.getElementById("CoinTo").value = cboToAst;
            document.getElementById("CoinCurrency").value = cboFromAst;

            if (cboFromSV != "" && cboToSV != "") {
                if (cboFromAst == "USDC" && cboToAst == "USDC") {
                    assets.forEach(function (el) {
                        el.classList.add("d-none");
                        document.querySelector(".transAssetsOpt a[value='USDC']").classList.remove("d-none");
                    });
                } else {
                    assets.forEach(function (el) {
                        el.classList.add("d-none");
                        let tFrom = document.querySelector(".transAssetsOpt a[value='" + cboFromAst + "']");
                        let tTo = document.querySelector(".transAssetsOpt a[value='" + cboToAst + "']");
                        if (tFrom) {
                            tFrom.classList.remove("d-none");
                        }
                        if (tTo) {
                            tTo.classList.remove("d-none");
                        }
                    });
                }
                document.querySelector(".transAssetsOpt a[value='USDC']").classList.remove("d-none");
                if (txtAmount.value != "") {
                    calcTransferAmount();
                }
            } else {
                assets.forEach(function (el) {
                    el.classList.add("d-none");
                });
                document.querySelector(".transAssetsOpt a[value='" + cboFromAst +"']").classList.remove("d-none");
            }
        }

        function populateExtra() {
            let cboFrom = document.getElementById("cboFrom");
            let cboFromSV = cboFrom.options[cboFrom.selectedIndex].value;
            let cboFromAst = cboFrom.options[cboFrom.selectedIndex].getAttribute("data-asset");
            let cboTo = document.getElementById("cboTo");
            let cboToSV = cboTo.options[cboTo.selectedIndex].value;
            let cboToAst = cboTo.options[cboTo.selectedIndex].getAttribute("data-asset");

            /* populate extra fileds */
            document.getElementById("fromID").value = cboFromSV;
            document.getElementById("toID").value = cboToSV;
            document.getElementById("CoinFrom").value = cboFromAst;
            document.getElementById("CoinTo").value = cboToAst;
            document.getElementById("CoinCurrency").value = cboFromAst;
        }

        function viewOnlyCheck() {
            var cboTo = document.getElementById("cboTo")
            var viewOnly = cboTo.options[cboTo.selectedIndex].getAttribute("data-view");

            if (viewOnly == "view") {
                document.querySelector(".viewOnlyWarning").classList.remove("d-none");
            } else {
                document.querySelector(".viewOnlyWarning").classList.add("d-none");
            }

        }

        function transBlncAll() {
            var txtAmount = document.getElementById("txtAmount");
            if (txtAmount.getAttribute("max")) {
                txtAmount.value = txtAmount.getAttribute("max");
                calcTransferAmount(txtAmount);
            }
        }

        function showDebitCardActivity(el, id) {
            alert('not implemented yet')
        }

        function dashFilterAcc(a, x) {
            const ac = a || "";
            const f = document.querySelector(".dashScrope") || null;
            var fo = f.querySelectorAll(".gs_cmw > span.active");
            let reordering = x0(".dashAccountsList").classList.contains("reodering");

            if (x.classList.contains("active")) {
                x.classList.remove("active");
                fo = f.querySelectorAll(".gs_cmw > span.active");
                if (fo && fo.length == 0) {
                    document.querySelectorAll(".dashAcc").forEach(function (acc) {
                        if (reordering) {
                            acc.classList.remove("d-none");
                            acc.classList.add("dt");
                        } else {
                            if (acc.classList.contains("pinned")) {
                                acc.classList.remove("d-none");
                                acc.classList.add("dt");
                            } else if (acc.classList.contains("unpinned")) {
                                acc.classList.add("d-none");
                            }
                        }
                    });
                } else {
                    document.querySelectorAll(".dashAcc").forEach(function (acc) {
                        acc.classList.add("d-none");
                        acc.classList.remove("dt");
                    });
                    fo.forEach(function (el) {
                        let fon = el.getAttribute("data-bn");
                        document.querySelectorAll(".dashAcc." + fon).forEach(function (acc) {
                            acc.classList.remove("d-none");
                            acc.classList.add("dt");
                        });
                    });
                }
            } else {
                x.classList.add("active");
                fo = f.querySelectorAll(".gs_cmw > span.active");
                document.querySelectorAll(".dashAcc").forEach(function (acc) {
                    acc.classList.add("d-none");
                    acc.classList.remove("dt");

                });
                fo.forEach(function (el) {
                    let fon = el.getAttribute("data-bn");
                    document.querySelectorAll(".dashAcc." + fon).forEach(function (acc) {
                        acc.classList.remove("d-none");
                        acc.classList.add("dt");
                    });
                });
            }

        }

        function dashFilterAccReset() {
            const f = document.querySelector(".dashScrope") || null;
            var fo = f.querySelectorAll(".gs_cmw > span.active");
            let reordering = x0(".dashAccountsList").classList.contains("reodering");

            x(".dashAcc").forEach(function (acc) {
                if (reordering) {
                    acc.classList.remove("d-none");
                    acc.classList.add("dt");
                } else {
                    if (acc.classList.contains("pinned")) {
                        acc.classList.remove("d-none");
                        acc.classList.add("dt");
                    } else if (acc.classList.contains("unpinned")) {
                        acc.classList.add("d-none");
                    }
                }
            });
            fo.forEach(function (ff) { ff.classList.remove("active") });
            //gsContextMenuClose();
        }

        function scopeRecheck() {
            const f = document.querySelector(".dashScrope") || null;
            var fo = f.querySelectorAll(".gs_cm_item");
            let reordering = x0(".dashAccountsList").classList.contains("reodering");
            
            fo.forEach(function (el) {
                let fon = el.getAttribute("data-bn");
                let pinned = false;
                if (reordering) {
                    /* show all filters when reordering // should display all accounts pinned and unpinned */
                    el.classList.remove("d-none");
                } else {
                    let acc = document.querySelectorAll(".dashAcc." + fon);
                    for (var i = 0; i < acc.length; i++) {
                        if (acc[i].classList.contains("pinned")) {
                            pinned = true;
                            break;
                        }
                    }
                    if (pinned) {
                        el.classList.remove("d-none");
                    } else {
                        el.classList.add("d-none");
                    }
                }
            });
        }

        function dashAccReorder() {
            let dashList = x0(".dashAccountsList");
            let dashAccdashAcc = x(".dashAcc");
            let dashSort = x0(".dashSort");

            if (dashList.classList.contains("reodering")) {
                dashSort.classList.remove("active");
                dashList.classList.remove("anim");
                setTimeout(function () {
                    dashList.classList.remove("reodering");
                    dashFilterAccReset();
                }, 200);
                if (typeof accSort != "undefined") {
                    accSort.destroy();
                    delete accSort;
                }
            } else {
                /* reordering on */
                dashSort.classList.add("active");
                dashList.classList.add("anim");
                setTimeout(function () {
                    dashList.classList.add("reodering");
                    dashFilterAccReset();

                    head.load({ sortable: "Scripts/Sortable.min.js" }, function () {
                        if (typeof accSort != "undefined") {
                            accSort.destroy();
                            delete accSort;
                        }
                        var el = document.querySelector(".dashAccountsList");
                        if (el) {
                            accSort = Sortable.create(el, {
                                animation: 150,
                                delay: 80,
                                delayOnTouchOnly: true, 
                                onStart: function () {
                                    if (acSrtTmr != undefined) {
                                        clearTimeout(acSrtTmr);
                                    }
                                    x(".qtip").forEach(function (ele) {ele.style.display = ""})
                                },
                                onSort: function () {
                                    updateAccSort();
                                },
                            });
                        }
                    });

                }, 200);
            }
        }

        function walletRemovePre(x, id) {
            var content = "<div class='editModuleBody'><span class='h6 mt-3 db'>Are you sure you want to remove your account?</span></div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='walletRemove(\"" + id + "\")' class='btn btn-danger danger'>Remove</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";
            overlayBox.setup({
                content: content,
                width: 500,
                customclass: "editModule text-center",
                title: "Account Removal",
                modal: false,
                mobileSleek: true,
                hideX: true
            });
        }

        function walletRemove(id) {
            loading ? loading.classList.add("visible") : void 0;

            postAjax("/api/Site/accountsRemove?", { id: id }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                overlayBoxClose();
                window.location.reload();
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }

        var acSrtTmr;
        function updateAccSort() {
            let dashAcc = x(".dashAcc");
            var ids = [];
            dashAcc.forEach(function (el) {
                ids.push(el.getAttribute("data-id"));
            });
            
            clearTimeout(acSrtTmr);
            acSrtTmr = setTimeout(function () {
                executePost({
                    send: [{ action: "walletSort", ids: ids.join(",") }]
                });
            }, 1000);

        }

        function dashAccPin(command, id, element) {
            loading ? loading.classList.add("visible") : void 0;
            let cmd = 0;
            let el = element;
            if (command == true) {
                cmd = 1;
            }
            //"cboApp=183&txtWalletName=Rainy Day&chkBalance=1&cboInterest=0&chkPinned=1"

            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/accountsSave?id=dash_" + id,
                    data: "chkPinned=" + cmd,
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        let reordering = x0(".dashAccountsList").classList.contains("reodering");
                        if (el) {
                            if (cmd == 0) {
                                let newAttr = el.getAttribute("onclick").replace("false", "true");
                                el.setAttribute("onclick", newAttr);
                                el.closest(".dashAcc").classList.remove("pinned");
                                el.closest(".dashAcc").classList.add("unpinned");
                                if (reordering) {
                                    el.closest(".dashAcc").classList.remove("d-none");
                                    el.closest(".dashAcc").classList.add("dt");
                                } else {
                                    el.closest(".dashAcc").classList.remove("dt");
                                    el.closest(".dashAcc").classList.add("d-none");
                                }
                            } else {
                                let newAttr = el.getAttribute("onclick").replace("true", "false");
                                el.setAttribute("onclick", newAttr);
                                el.closest(".dashAcc").classList.remove("unpinned");
                                el.closest(".dashAcc").classList.add("pinned");
                                el.closest(".dashAcc").classList.remove("d-none");
                                el.closest(".dashAcc").classList.add("dt");
                            }
                        }

                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }

        var editBtn, link;
        function renameWallet(wId, wName, elem) {
            editBtn = elem;
            link = elem.parentNode.querySelector('.w_type')
            popIt('form', 'single', 450, 'Wallet Name', {
                text: "Please enter a name for this wallet.",
                input: [{ id: "txtWalletName", class: "form-control AlignCenter w100 required", placeholder: "Name...", fancy: true, value: wName}],
                footlink: [{ name: "Confirm", onclick: "saveWallet(\"" + wId + "\")" }, { name: "Cancel", onclick: "overlayBoxClose()", class: "btn btn-danger" }],
            });
        }

        function saveWallet(id) {
            const el = document.getElementById("txtWalletName");
            loading ? loading.classList.add("visible") : void 0;
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/accountsSave?id=dash_" + id,
                    data: "txtWalletName=" + el.value,
                    success: function (data) {
                        const t = document.createElement('table');
                        t.innerHTML = data;
                        const dataEl = t.querySelector('td:first-child');
                        const newName = dataEl.innerText;
                        link.innerText = newName;
                        editBtn.setAttribute('onclick', "renameWallet(\""+ id + "\", \"" + dataEl.dataset.name + "\", this)");
                        loading ? loading.classList.remove("visible") : void 0;
                        overlayBoxClose();
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }

        /* ON DOC READY */
        document.addEventListener('DOMContentLoaded', (event) => {
            head.ready(["jquery"], function () {
                if (window.location.search.indexOf("tb=1") > -1) {
                    prepareTransfer("", 1);
                }
            });
            //var editBtns = document.querySelectorAll(".edit-wallet-name-icon");
            //editBtns.forEach(function (btn) {
            //    btn.addEventListener('click', renameWallet, true);
            //});
        });

    </script>
</asp:Content>
