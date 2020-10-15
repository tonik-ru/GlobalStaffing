<%@ Page Title="Gift Cards" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="GiftCards.aspx.vb" Inherits="GlobalStaffing.GiftCards" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="page_top_wTabs">
        <div class="container">
            <div class="content_title mdn">
                <h2><%: Title %></h2>
            </div>
            <div class="switch_tabs w100">
                <a class="switch_tab active" data-id="new">Create a Card</a>
                <a class="switch_tab" data-id="sw_active" onclick="searchCards(1)">Active Cards</a>
                <a class="switch_tab" data-id="sw_used" onclick="searchCards(2)">Used Cards</a>
                <a class="switch_tab" data-id="sw_maange" onclick="searchCards(3)">Advanced Settings</a>
            </div>
        </div>
    </div>

    <div class="container page_main clearfix">
    <div class="switch_tabs_component">
            <div class="switch_tabs_content">
                <div id="new" class="switch_tab_box active">
                    <div class="gcListBoxWrp">

                        <div class="recSearchWrp gCards">
                            <span data-icon="<svg class='icon-search-find'><use xlink:href='/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/content/icons/icons.svg#icon-search-find"></use></svg></span>
                            <input type="text" id="recSearch" class="recSearch form-control" onkeyup="searchGiftCards()" onpaste="searchGiftCards()" placeholder="Search Cards..." autocomplete="off">
                        </div>

                        <div id="divCards" class="divCards" runat="server"></div>

                    </div>
                </div>
                <div id="sw_active" class="switch_tab_box">
                    <div id="divActiveResult" class="trans_results"></div>
                </div>
                <div id="sw_used" class="switch_tab_box">
                    <div id="divUsedResult" class="trans_results"></div>
                </div>
                <div id="sw_maange" class="switch_tab_box">
                    <div id="divManageResult" class="trans_results"></div>
                </div>
                
            </div>
        </div>
    </div>
<script>
    rajaxSaveURL = "giftCarSave";
    rajaxEditURL = "giftCarEdit";
    rajaxRemoveURL = "profilesRemove";

    /*head.load({ jquery: "/Scripts/smooth-scrollbar.js" }, function () {
        var Scrollbar = window.Scrollbar;
        Scrollbar.init(document.querySelector('.divCards'));

    });*/

    var recSearchTmr;
    function searchGiftCards() {
        clearTimeout(recSearchTmr);
        recSearchTmr = setTimeout(function () {
            var icon = $(".recSearchWrp").find("span");
            icon.html("<div class='inlineLoader-small'></div>");
            var input, filter, table, tr, td, i, txtValue;
            input = $(".recSearch");
            filter = input[0].value.toUpperCase();
            table = document.querySelector(".gCardsList");
            tr = table.querySelectorAll(".col");

            // Loop through all table rows, and hide those who don't match the search query
            for (i = 0; i < tr.length; i++) {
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
                } else {
                    tr[i].style.display = "none";
                }
            }
            setTimeout(function () {
                icon.html(icon[0].getAttribute("data-icon"));
            }, 100);
        }, 250);
    }

    function gcPopupMoreInfo(lookup) {
        let lkp = lookup || "";
        if (lkp != "") {
             $.ajax({
                type: "POST",
                url: "/api/Site/giftCardGetCard",
                data: "hCard=" + lkp,
                success: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    var div = document.createElement('div');
                    div.innerHTML = data;
                    if (div.querySelector(".gc-info-close")) {
                        div.querySelector(".gc-info-close").remove();
                    }
                    let instructions = div.querySelector(".cardInstructonsBox").innerHTML.toString();
                    delete div;

                    //cardInstructonsBox
                    popIt("message","",500, "", instructions)
                },
                error: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    ajaxErrorMulti(data, true);
                }
            });
        } else {
            let cardInstBox = $(".cardInstructonsBox");
            let ghtml = $(".gcInstructions").html();
            cardInstBox.html(ghtml)
            cardInstBox.addClass("d-block");
        }
    }

    function gcInfoClose() {
        let cardInstBox = $(".cardInstructonsBox");
        cardInstBox.removeClass("slideInLeft");
        cardInstBox.addClass("slideOutLeft");
        setTimeout(function () {
            cardInstBox.removeClass("slideOutLeft");
            cardInstBox.addClass("slideInLeft");
            cardInstBox.removeClass("d-block");
        }, 900);
    }

    function startCard(el, id) {
        head.ready(["jquery"], function () {
            loading ? loading.classList.add("visible") : void 0;

            $(".gcBox").removeClass("active");

            $.ajax({
                type: "POST",
                url: "/api/Site/giftCardGetCard",
                data: "hCard=" + id,
                success: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;

                    overlayBox.setup({
                        content: data,
                        width: 460,
                        customclass: "gc-popup text-center",
                        mobileSleek: true,
                        format: "mobilefull",
                        hideX: true,
                        onOpen: function () {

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
                                                    calculateTotal("switch");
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

                        }
                    });
                },
                error: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    ajaxErrorMulti(data, true);
                }
            });
        });
    }

    function gcAmountDD() {
        var txtAmount = document.getElementById("txtAmount");
        var gcAmountDropdown = document.getElementById("gcAmountDropdown");
        txtAmount.value = gcAmountDropdown.value;
        calculateTotal(txtAmount);
    }

    var calcTmr;
    function calculateTotal(inputBox) {
        var input = "";
        if (inputBox == "switch") {
            input = x0("#txtAmount");
        } else {
             input = inputBox;
        }
        /* if input box is visible OTHERWISE it's a amount dropdown and should skip checking event type */
        if (input && input.offsetWidth > 0 && input.offsetHeight > 0) {
            if (typeof event != "undefined" && event.type == "change") { return false; } //prevent input blur to retrigger this function
        }
        body.classList.add("pc");
        clearTimeout(calcTmr);
        calcTmr = setTimeout(function () {
            body.classList.remove("pc");
            var inVal = parseFloat(input.value);
            var max = parseFloat(input.getAttribute("max"));
            var min = parseFloat(input.getAttribute("min"));
            let cboSpeed = x0("#cboSpeed").value || 0;

            var checkedValue = parseFloat(input.getAttribute("checkedValue"));

            if (checkedValue == inVal && inputBox != "switch")
                return;

            if (input.getAttribute("max")) {
                if (inVal > max) {
                    input.value = max;
                }
            }
            if (min) {
                if (inVal < min) {
                    input.value = min;
                }
            }


            input.setAttribute("checkedValue", input.value);

            input.blur();

            if (input.value != "" || input.value != 0) {
                head.ready(["jquery"], function () {
                    loading ? loading.classList.add("visible") : void 0;
                    let hCard = x0("#hCard").value;

                    $.ajax({
                        type: "POST",
                        url: "/api/Site/giftCardGetFees",
                        data: "txtAmount=" + input.value + "&hCard=" + hCard + "&cboSpeed=" + cboSpeed,
                        success: function (data) {
                            loading ? loading.classList.remove("visible") : void 0;
                            /* save amount in local storage for confirmation/2fa */
                            localStorage.setItem("sendAmount", data.amount);
                            x0("#hFee").value = data.fees;
                            x0("#hTransactionAmount").value = data.amount;
                            x0(".transferFunds_estimate").innerHTML = formatter.format(data.total);
                            document.getElementById("fromID").value = data.fromID;
                            document.getElementById("toID").value = data.toID;
                            document.getElementById("CoinFrom").value = data.CoinFrom;
                            document.getElementById("CoinTo").value = data.CoinTo;
                            document.getElementById("CoinCurrency").value = data.CoinCurrency;

                            input.click();
                            input.focus();

                            //if (actionButton) {
                            //    actionButton.classList.remove("p_c");
                            //}
                        },
                        error: function (data) {
                            loading ? loading.classList.remove("visible") : void 0;
                            ajaxErrorMulti(data, true);

                            // prevent main action button to be clicked
                            //if (actionButton) {
                            //    actionButton.classList.remove("p_c");
                            //}
                        }
                    });
                });
            } else {
                let estm = document.querySelector(".transferFunds_estimate");
                estm.innerHTML = "$0.00";
            }
            
        }, 800);
    }


    function confirmGC() {
        overlayBoxClose();
        searchCards(1);
        switchTabsClick("sw_active");
    }

    function searchCards(flag) {

        head.ready(["jquery"], function () {
            loading ? loading.classList.add("visible") : void 0;

            $.ajax({
                type: "POST",
                url: "/api/Site/giftCardSearch?flag=" + flag,
                data: $(document.forms[0]).serialize(),
                success: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;

                    if (flag == 1)
                        document.getElementById("divActiveResult").innerHTML = data;
                    else if (flag == 2)
                        document.getElementById("divUsedResult").innerHTML = data;
                    else if (flag == 3)
                        document.getElementById("divManageResult").innerHTML = data;

                    qTipLoad();
                },
                error: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    ajaxErrorMulti(data, true);
                }
            });
        });
    }

    function markCard(id, flag, el) {
        head.ready(["jquery"], function () {
            loading ? loading.classList.add("visible") : void 0;

            $.ajax({
                type: "POST",
                url: "/api/Site/giftCardMark?id=" + id + "&flag=" + flag,
                data: $(document.forms[0]).serialize(),
                success: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    qTipLoad();

                    if (flag == 1) {
                        setTimeout(function () {
                            //switchTabsClick("sw_used");
                            searchCards(1)
                        }, 0);
                    } else if (flag == 2) {
                        setTimeout(function () {
                            //switchTabsClick("sw_active");
                            searchCards(2);
                        }, 0);
                    }
                },
                error: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    ajaxErrorMulti(data, true);
                }
            });
        });

    }
</script>



</asp:Content>



