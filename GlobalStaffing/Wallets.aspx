<%@ Page Title="Accounts" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Wallets.aspx.vb" Inherits="GlobalStaffing.Wallets" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="container page_main clearfix">
        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>      
    </div>
    
    <asp:HiddenField ID="hChangelly" runat="server" ClientIDMode="Static" EnableViewState="false" Value='<script src="https://widget.changelly.com/affiliate.js"></script> <iframe src="https://widget.changelly.com?currencies=gusd,usdt,tusd,dash,bch,bcd,usdt20,xrp,eos,etc,dai,bnb,usdc,btc,eth&from=eth&to=usdc&amount=1&address=~~!!~~&fiat=true&fixedTo=true&theme=deep-purple&merchant_id=yhi3rluo2x2lfdyy&payment_id=" width="100%" height="600" class="changelly" scrolling="no" onLoad="function ce(e){var t=e.target,n=t.parentNode,r=t.contentWindow,o=function(){return r.postMessage({width:n.offsetWidth},V.url)};window.addEventListener(""resize"",o),o()};ce.apply(this, arguments);" style="min-width: 100%; width: 100px; overflow-y: hidden; border: none">Cannot load widget</iframe>' />


    <script>
        function prepareReplenishSettings(el) {
            loading ? loading.classList.add("visible") : void 0;
            var content = "";

            postAjax(window.location.pathname, { action: 'editFeeReplenish'}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                content = "<div class='editModuleBody widget ns'>" + data + "</div><div class='editModuleFooter widget'> <a href='javascript:void(0)' onclick='saveReplenishSettings();' class='btn btn-primary'>Save</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";
                overlayBox.setup({
                    content: content,
                    width: 400,
                    customclass: "transferFunds card text-center",
                    mobileSleek: true,
                    padding:"0px",
                    modal: true,
                    onOpen: function () {
                        //qTipLoad();
                    },
                    onClose: function () {
                
                    }
                });
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorSingle(data, true);
            });
        }
        function saveReplenishSettings() {
            loading ? loading.classList.add("visible") : void 0;
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=saveFeeReplenish",
                    data: $(document.forms['frmEdit']).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        //window.location.reload();
                        //qTipLoad();
                        overlayBox.setup({
                            content: "<div class='editModuleBody'><div class='dt AlignCenter mb-3 mt-4'><svg class='icon-check text-success' style='width:40px; height:40px;'><use xlink:href='/content/icons/icons.svg#icon-check'></use></svg></div> <h4>Changes saved Successfully</h4><a href='/Wallets' class='btn btn-primary round mt-2'>Close</a></div>",
                            width: 400,
                            customclass: "editModule gridEdit text-center",
                            modal: true,
                            mobileSleek: true,
                            onOpen: function () {
                                //qTipLoad();
                            },
                            onClose: function () {
                                //localStorage.setItem('scrollpos', window.scrollY);
                                //window.location.reload();
                            }
                        });
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        var errorData = JSON.parse(data.responseText);
                        ajaxErrorMulti(errorData, true);
                    }
                });
            });
        }

        function prepareFundCard(x, id) {
            loading ? loading.classList.add("visible") : void 0;
            var content = "";

            postAjax(window.location.pathname, { action: 'prepareFundCard', id: id }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                content = "<div class='editModuleBody widget ns'>" + data + "</div><div class='editModuleFooter widget'> <a href='javascript:void(0)' data-2fa='<%=securityType%>' data-validate='frmEdit' data-2farun='initiateFundCard(" + id + ", ~token~)' onclick='show2fa(this, true);' class='btn btn-primary'>Fund Card</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";
                overlayBox.setup({
                    content: content,
                    width: 400,
                    customclass: "transferFunds card text-center",
                    mobileSleek: true,
                    padding:"0px",
                    modal: true,
                    onOpen: function () {
                        //qTipLoad();
                    },
                    onClose: function () {
                
                    }
                });
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorSingle(data, true);
            });

        }

        function initiateFundCard(id,token) {
            loading ? loading.classList.add("visible") : void 0;
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=initiateFundCard&id=" + id + "&token=" + token,
                    data: $(document.forms['frmEdit']).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        //window.location.reload();
                        //qTipLoad();
                        overlayBox.setup({
                            content: "<div class='editModuleBody'><div class='dt AlignCenter mb-3 mt-4'><svg class='icon-check text-success' style='width:40px; height:40px;'><use xlink:href='/content/icons/icons.svg#icon-check'></use></svg></div> <h4>Transfer Initiated</h4><a href='/Wallets' class='btn btn-primary round mt-2'>Close</a></div>",
                            width: 400,
                            customclass: "editModule gridEdit text-center",
                            modal: true,
                            mobileSleek: true,
                            onOpen: function () {
                                //qTipLoad();
                            },
                            onClose: function () {
                                //localStorage.setItem('scrollpos', window.scrollY);
                                //window.location.reload();
                            }
                        });
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        var errorData = JSON.parse(data.responseText);
                        ajaxErrorMulti(errorData, true);
                    }
                });
            });
        }

        function prepareTransfer(x, id) {
            loading ? loading.classList.add("visible") : void 0;
            var content = "";

            postAjax(window.location.pathname, { action: 'prepareTransfer', id: id }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                content = "<div class='editModuleBody widget ns'>" + data + "</div><div class='editModuleFooter widget'> <a href='javascript:void(0)' data-2fa='<%=securityType%>' data-validate='frmEdit' data-2farun='initiateTransfer(" + id + ", ~token~)' onclick='show2fa(this, true);' class='btn btn-primary'>Transfer</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";
                overlayBox.setup({
                    content: content,
                    width: 400,
                    customclass: "transferFunds text-center",
                    mobileSleek: true,
                    padding:"0px",
                    modal: true,
                    onOpen: function () {
                        transFundsMaxAmount();
                    },
                    onClose: function () {
                
                    }
                });
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorSingle(data, true);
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

        function initiateTransfer(id,token) {
            loading ? loading.classList.add("visible") : void 0;
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=initiateTransfer&id=" + id + "&token=" + token,
                    data: $(document.forms['frmEdit']).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        //window.location.reload();
                        //qTipLoad();
                        overlayBox.setup({
                            content: "<div class='editModuleBody'><div class='dt AlignCenter mb-3 mt-4'><svg class='icon-check text-success' style='width:40px; height:40px;'><use xlink:href='/content/icons/icons.svg#icon-check'></use></svg></div> <h4>Transfer Initiated</h4><a href='/Wallets' class='btn btn-primary round mt-2'>Close</a></div>",
                            width: 400,
                            customclass: "editModule gridEdit text-center",
                            modal: true,
                            mobileSleek: true,
                            onOpen: function () {
                                //qTipLoad();
                            },
                            onClose: function () {
                                //localStorage.setItem('scrollpos', window.scrollY);
                                //window.location.reload();
                            }
                        });
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        var errorData = JSON.parse(data.responseText);
                        ajaxErrorMulti(errorData, true);
                    }
                });
            });
        }

        function setAmountLimits(c) {
            let currency = c || "USDC";

        }

        var t1;
        function calcTransferAmount(x) {
            let input = x || "";
            if (input == "") {
                input = x0("#txtAmount");
            }

            if (input.value == "" || input.value == 0) {
                return false;
            }
            body.classList.add("pc");
            clearTimeout(t1);
            t1 = setTimeout(function () {
                body.classList.remove("pc");
                loading ? loading.classList.add("visible") : void 0;
                //if (input != "") {
                //    var inMax = input.getAttribute("max");
                //    var inMin = input.getAttribute("min");
                //    var inV = parseFloat(parseFloat(input.value).toFixed(2));
                //    if (inMin && inMin != "") {
                //        var inMinimum = parseFloat(parseFloat(inMin).toFixed(2));
                //        if (inV < inMinimum) {
                //            input.value = inMinimum;
                //        }
                //    }
                //    if (inMax && inMax != "") {
                //        var inM = parseFloat(parseFloat(inMax).toFixed(2));
                //        if (inV > inM) {
                //            input.value = inM;
                //        }
                //    }
                //}
                
                head.ready(["jquery"], function () {
                    $.ajax({
                        type: "POST",
                        url: window.location.pathname + "?action=calcTransferAmount",
                        data: $(document.forms['frmEdit']).serialize(),
                        success: function (data) {
                            let d = JSON.parse(data);
                            let total = d.total;
                            let fees = d.fees;
                            let amount = d.amount;

                            document.getElementById("hFee").value = fees;
                            document.getElementById("hTransactionAmount").value = amount;

                            loading ? loading.classList.remove("visible") : void 0;
                            document.getElementById('divAmount').innerHTML = "<span class='transferFunds_lbl'>Estimated Total Amount</span><span class='transferFunds_estimate'>" + formatter.format(total) + "</span>";
                        },
                        error: function (data) {
                            loading ? loading.classList.remove("visible") : void 0;
                            var errorData = JSON.parse(data.responseText);
                            ajaxErrorMulti(errorData, true);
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
                    url: window.location.pathname + "?action=forceBalanceRefresh&id=" + id,
                    data: null,
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        document.getElementById('bankBalance' + id).innerHTML = "--";
                        document.getElementById('bankDate' + id).innerHTML = "--";
                        popIt("message", "success", 300, "Balance Refreshed", "Account balance has been succesfully refreshed.");
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorSingle(data, true);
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

            if (cboFromSV != "" && cboToSV != "") {
                if (cboFromAst == "USDC" && cboToAst == "USDC") {
                    assets.forEach(function (el) {
                        el.classList.add("d-none");
                        document.querySelector(".transAssetsOpt a[value='USDC']").classList.remove("d-none");
                    });
                } else {
                    assets.forEach(function (el) {
                        el.classList.add("d-none");
                        document.querySelector(".transAssetsOpt a[value='" + cboFromAst + "']").classList.remove("d-none");
                        document.querySelector(".transAssetsOpt a[value='" + cboToAst + "']").classList.remove("d-none");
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

            if (x.classList.contains("active")) {
                x.classList.remove("active");
                fo = f.querySelectorAll(".gs_cmw > span.active");
                if (fo && fo.length == 0) {
                    document.querySelectorAll(".dashAcc").forEach(function (acc) { acc.classList.remove("d-none"); });
                } else {
                    document.querySelectorAll(".dashAcc").forEach(function (acc) { acc.classList.add("d-none"); });
                    fo.forEach(function (el) {
                        let fon = el.getAttribute("data-bn");
                        document.querySelectorAll(".dashAcc." + fon).forEach(function (acc) { acc.classList.remove("d-none"); });
                    });
                }
            } else {
                x.classList.add("active");
                fo = f.querySelectorAll(".gs_cmw > span.active");
                document.querySelectorAll(".dashAcc").forEach(function (acc) { acc.classList.add("d-none"); });
                fo.forEach(function (el) {
                    let fon = el.getAttribute("data-bn");
                    document.querySelectorAll(".dashAcc." + fon).forEach(function (acc) { acc.classList.remove("d-none"); });
                });
            }

        }

        function dashFilterAccReset() {
            const f = document.querySelector(".dashScrope") || null;
            var fo = f.querySelectorAll(".gs_cmw > span.active");
            document.querySelectorAll(".dashAcc").forEach(function (acc) { acc.classList.remove("d-none"); });
            fo.forEach(function (ff) { ff.classList.remove("active") });
            gsContextMenuClose();
        }

        function dashAccReorder(b) {
            let dashList = x0(".dashAccountsList");
            let dashAcc = x(".dashAcc");
            let dashSort = x0(".dashSort");
            var srt = true;

            if (b != null) {
                srt = b;
            }

            if (dashList.classList.contains("reodering") || !srt) {
                dashSort.classList.remove("active");
                dashList.classList.remove("anim");
                dashAcc
                setTimeout(function () {
                    dashList.classList.remove("reodering");
                }, 200);
                if (typeof accSort != "undefined") {
                    accSort.destroy();
                    delete accSort;
                }
            } else {
                dashFilterAccReset();
                dashSort.classList.add("active");
                dashList.classList.add("anim");
                setTimeout(function () {
                    dashList.classList.add("reodering");

                    head.load({ sortable: "Scripts/Sortable.min.js" }, function () {
                        if (typeof accSort != "undefined") {
                            accSort.destroy();
                            delete accSort;
                        }
                        var el = document.querySelector(".dashAccountsList");
                        if (el) {
                            accSort = Sortable.create(el, {
                                animation: 150,
                                onStart: function () {
                                    if (acSrtTmr != undefined) {
                                        clearTimeout(acSrtTmr);
                                    }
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
                    send: [{ action: "sort", ids: ids.join(",") }]
                });
            }, 1000);

        }

        /* ON DOC READY */
        document.addEventListener('DOMContentLoaded', (event) => {
            head.ready(["jquery"], function () {
                if (window.location.search.indexOf("tb=1") > -1) {
                    prepareTransfer("", 1);
                }
            });
        });

    </script>
</asp:Content>
