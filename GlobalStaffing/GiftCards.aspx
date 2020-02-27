<%@ Page Title="Gift Cards" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="GiftCards.aspx.vb" Inherits="GlobalStaffing.GiftCards" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="page_top_wTabs">
        <div class="container">
            <div class="content_title">
                <h2><%: Title %></h2>
            </div>
            <div class="switch_tabs">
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
                            <input type="text" id="recSearch" class="recSearch form-control" onkeyup="searchGiftCards()" onpaste="searchGiftCards()" placeholder="Search cards...">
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

    function gcPopupMoreInfo(card) {

        var gcBox = $(".gcBox.active");
        var cardInstBox = $(".cardInstructonsBox");
        cardInstBox.html("");
        if (card == null || card == "") {
            var ghtml = gcBox.parent().find(".gcInstructions").html().replace(/(?:\r\n|\r|\n)/g, '<br>');
            cardInstBox.html(ghtml)
            cardInstBox.addClass("d-block");
        } else {
            var ghtml = $(".gcInstructions[data-id='" + card + "']").html().replace(/(?:\r\n|\r|\n)/g, '<br>');
            overlayBox.setup({
                        content: "<div class='cardInstructonsBox-direct'>" + ghtml + "</div>",
                        width: 460,
                        customclass: "gc-popup",
                        onOpen: function () {
                           // $(".cardCreateInfo").contents().detach().appendTo(".OverlayBox");
                        },
                        onClose: function () {
                            //$(".cardInstructonsBox").html("");
                            //$(".cardInstructonsBox").removeClass("d-block");
                            //$(".OverlayBox").contents().detach().appendTo(".cardCreateInfo");
                            //$(".gcBox").removeClass("active");
                        }
                    });
        }
    }

    function gcInfoClose() {
        var cardInstBox = $(".cardInstructonsBox");
        cardInstBox.removeClass("slideInLeft");
        cardInstBox.addClass("slideOutLeft");
        //cardInstBox.removeClass("d-block");
        setTimeout(function () {
            cardInstBox.removeClass("slideOutLeft");
            cardInstBox.addClass("slideInLeft");
            cardInstBox.removeClass("d-block");
        }, 900);
    }

    function startCard(el, id) {
        var element = el;

        head.ready(["jquery"], function () {
            loading ? loading.classList.add("visible") : void 0;

            $(".gcBox").removeClass("active");

            $.ajax({
                type: "POST",
                url: window.location.pathname + "?action=getCard",
                data: "hCard=" + id,
                success: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;

                    overlayBox.setup({
                        content: data,
                        width: 460,
                        customclass: "gc-popup"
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

    function gcAmountDD() {
        var txtAmount = document.getElementById("txtAmount");
        var gcAmountDropdown = document.getElementById("gcAmountDropdown");
        txtAmount.value = gcAmountDropdown.value;
        calculateTotal(txtAmount);
    }

    var calcTmr;
    function calculateTotal(inputBox) {

        clearTimeout(calcTmr);
        calcTmr = setTimeout(function () {

            var input = inputBox;
            var inVal = parseFloat(input.value);
            var max = parseFloat(input.getAttribute("max"));
            var min = parseFloat(input.getAttribute("min"));

            var checkedValue = parseFloat(input.getAttribute("checkedValue"));

            if (checkedValue == inVal)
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

            head.ready(["jquery"], function () {
                loading ? loading.classList.add("visible") : void 0;

                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=getFees",
                    data: "txtAmount=" + input.value,
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        let d = JSON.parse(data);
                        x0("#hFee").value = d.fees;
                        x0(".transferFunds_estimate").innerHTML = formatter.format(d.total);
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        var errorData = JSON.parse(data.responseText);
                        ajaxErrorMulti(errorData, true);
                    }
                });
            });
        }, 500);
    }

    function sendCardCreate() {
        var txtAmount = document.getElementById("txtAmount");
        var gcAmountDropdown = document.getElementById("gcAmountDropdown");
        if (txtAmount && txtAmount.value == "") {
            txtAmount.classList.add("error");
            if (gcAmountDropdown) {
                gcAmountDropdown.classList.add("error");
            }
            return false;
        }

        show2faPopup.setup({
            type: "<%=securityType%>",
            script: "createCard(~token~)"
        });
    }

    function createCard(token) {
        

        head.ready(["jquery"], function () {
            loading ? loading.classList.add("visible") : void 0;
            $.ajax({
                type: "POST",
                url: window.location.pathname + "?action=inititate&token=" + token,
                data: $(document.forms[0]).serialize(),
                success: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    txtAmount.classList.remove("error");
                    gcAmountDropdown.classList.remove("error");

                    $(".cardInstructonsBox").html("");
                    $(".cardInstructonsBox").removeClass("d-block");
                    $(".OverlayBox").contents().detach().appendTo(".cardCreateInfo");
                    $(".gcBox").removeClass("active");

                    overlayBoxClose();
                    searchCards(1);
                    switchTabsClick("sw_active");
                },
                error: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    var errorData = JSON.parse(data.responseText);
                    ajaxErrorMulti(errorData, true);
                }
            });
        });
    }

    function searchCards(flag) {

        head.ready(["jquery"], function () {
            loading ? loading.classList.add("visible") : void 0;

            $.ajax({
                type: "POST",
                url: window.location.pathname + "?action=search&flag=" + flag,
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
                    var errorData = JSON.parse(data.responseText);
                    ajaxErrorMulti(errorData, true);
                }
            });
        });
    }

    function markCard(id, flag, el) {
        head.ready(["jquery"], function () {
            loading ? loading.classList.add("visible") : void 0;

            $.ajax({
                type: "POST",
                url: window.location.pathname + "?action=markCard&id=" + id + "&flag=" + flag,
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
                    var errorData = JSON.parse(data.responseText);
                    ajaxErrorMulti(errorData, true);
                }
            });
        });

    }
</script>



</asp:Content>



