<%@ Page Title="Accounts" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Wallets.aspx.vb" Inherits="GlobalStaffing.Wallets" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="container page_main clearfix">
        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>      
    </div>
    
    <asp:HiddenField ID="hChangelly" runat="server" ClientIDMode="Static" EnableViewState="false" Value='<script src="https://widget.changelly.com/affiliate.js"></script> <iframe src="https://widget.changelly.com?currencies=gusd,usdt,tusd,dash,bch,bcd,usdt20,xrp,eos,etc,dai,bnb,usdc,btc,eth&from=eth&to=usdc&amount=1&address=~~!!~~&fiat=true&fixedTo=true&theme=deep-purple&merchant_id=yhi3rluo2x2lfdyy&payment_id=" width="100%" height="600" class="changelly" scrolling="no" onLoad="function ce(e){var t=e.target,n=t.parentNode,r=t.contentWindow,o=function(){return r.postMessage({width:n.offsetWidth},V.url)};window.addEventListener(""resize"",o),o()};ce.apply(this, arguments);" style="min-width: 100%; width: 100px; overflow-y: hidden; border: none">Cannot load widget</iframe>' />


    <script>
        var lblTransferLabel = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Transfer Initiated")%>';
        var lblTransfer = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Transfer")%>';
        var lblCancel = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Cancel")%>';
        var lblClose = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Close")%>';
        var lblRemove = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Remove")%>';


        function referHelp() {
            var lblRefer = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Refer a friend")%>';
            var RefererFriend = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "RefererFriend").Replace("'", "\'")%>';

            popIt("message", "", 550, lblRefer, RefererFriend);
        }

        function prepareFundCard(x, id) {
            loading ? loading.classList.add("visible") : void 0;
            var content = "";
            var lblTitle = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Fund Card")%>';
            
            postAjax('/api/Site/walletPrepareFundCard', { id: id }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                content = "<div class='editModuleBody widget ns'>" + data + "</div><div class='editModuleFooter widget minimal'> <a href='javascript:void(0)' onclick='pa(\"fundcard\");' class='btn btn-primary'>" + lblTitle + "</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>" + lblCancel + "</a> </div>";
                overlayBox.setup({
                    content: content,
                    width: 400,
                    customclass: "transferFunds transfers_ob card",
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
                content: "<div class='editModuleBody'><div class='dt AlignCenter mb-3 mt-4'><svg class='icon-check text-success' style='width:40px; height:40px;'><use xlink:href='/content/icons/icons.svg#icon-check'></use></svg></div> <h4>" + lblTransferLabel + "</h4><a href='/Wallets' class='btn btn-primary round mt-2'>" + lblClose + "</a></div>",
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
                content = "<div class='editModuleBody widget ns'>" + data + "</div><div class='editModuleFooter widget minimal'> <a href='javascript:void(0)' onclick='pa(\"transfer\");' class='btn btn-primary'>" + lblTransfer + "</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>" + lblCancel + "</a> </div>";
                overlayBox.setup({
                    content: content,
                    width: 520,
                    customclass: "transferFunds transfers_ob",
                    mobileSleek: true,
                    format: "mobilefull",
                    hideX: true,
                    padding:"0px",
                    modal: true,
                    onOpen: function () {
                        tc("setmaximums");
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
                content: "<div class='editModuleBody'><div class='dt AlignCenter mb-3 mt-4'><svg class='icon-check text-success' style='width:40px; height:40px;'><use xlink:href='/content/icons/icons.svg#icon-check'></use></svg></div> <h4>" + lblTransferLabel + "</h4><a href='/Wallets' class='btn btn-primary round mt-2'>" + lblClose + "</a></div>",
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

        function forceBalanceRefresh(el, id) {
            var lblTitle = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Balance Refreshed")%>';
            var lblTxt = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Balance Refreshed Text")%>';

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
                        popIt("message", "success", 300, lblTitle, lblTxt);
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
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
            var lblText = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "removeAccount")%>';

            var content = "<div class='editModuleBody'><span class='h6 mt-3 db'>" + lblText + "</span></div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='walletRemove(\"" + id + "\")' class='btn btn-danger danger'>" + lblRemove + "</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>" + lblCancel + "</a> </div>";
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
            var lblName = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pName")%>';
            var lblTitle = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Wallet Name")%>';
            var lblInstruction = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "enterwallet")%>';
            
            editBtn = elem;
            link = elem.parentNode.querySelector('.w_type')
            popIt('form', 'single', 450, lblTitle, {
                text: lblInstruction,
                input: [{ id: "txtWalletName", class: "form-control AlignCenter w100 required", placeholder: lblName, fancy: true, value: wName}],
                footlink: [{ name: "Confirm", onclick: "saveWallet(\"" + wId + "\")" }, { name: lblCancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }],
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
                    prepareTransfer("", 0);
                }
            });
            //var editBtns = document.querySelectorAll(".edit-wallet-name-icon");
            //editBtns.forEach(function (btn) {
            //    btn.addEventListener('click', renameWallet, true);
            //});
        });

    </script>
</asp:Content>
