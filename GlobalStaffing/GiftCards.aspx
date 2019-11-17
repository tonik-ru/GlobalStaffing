<%@ Page Title="Gift Cards" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="GiftCards.aspx.vb" Inherits="GlobalStaffing.GiftCards" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="content_title">
        <h2><%: Title %></h2>
    </div>

    <div class="switch_tabs_component">
            <div class="switch_tabs">
                <a class="switch_tab active" data-id="new">Create a Card</a>
                <a class="switch_tab" data-id="sw_active" onclick="searchCards(1)">Active Cards</a>
                <a class="switch_tab" data-id="sw_used" onclick="searchCards(2)">Used Cards</a>
            </div>

            <div class="switch_tabs_content">
                <div id="new" class="switch_tab_box active">
                    <div class="row gcListRow">
                        <div class="col col-lg-8 gcList gcStepActive">
                            <div class="gcListBoxWrp">
                                <span class="h2 gcStpTitle">
                                    <span class="gcStp">1.</span>
                                    <span class="gcStpN">Select a Card</span>
                                </span>
                                <div class="recSearchWrp gCards">
                                    <span data-icon="<svg class='icon-search-find'><use xlink:href='/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/content/icons/icons.svg#icon-search-find"></use></svg></span>
                                    <input type="text" id="recSearch" class="recSearch form-control" onkeyup="searchGiftCards()" onpaste="searchGiftCards()" placeholder="Search cards...">
                                </div>

                                <div id="divCards" class="divCards" runat="server"></div>
                            </div>
                        </div>
                        <div class="col col-lg-4 gcCreateBox">
                            <span class="h2 gcStpTitle">
                                <span class="gcStp">2.</span>
                                <span class="gcStpN">Create a Card</span>
                            </span>
                            <div>
                                <input type="hidden" id="hCard" name="hCard" />
                                <input type="hidden" id="hNetworkFee" name="hNetworkFee" />
                                <input type="hidden" id="hExchangeFee" name="hExchangeFee" />
                                <input type="hidden" id="hTotal" name="hTotal" />

                                <div id="gcCardInfo" class="gcCardInfo"></div>

                                <div class="form-group">
                                    <label>Profile:</label>
                                    <asp:DropDownList ID="cboProfile" runat="server" CssClass="form-control" ClientIDMode="Static" onchange="calculateTotal()"></asp:DropDownList>
                                </div>
                                <div class="form-group">
                                    <label>Card Amount:</label>
                                    <input type="number" name="txtAmount" id ="txtAmount" class="form-control req" onchange="calculateTotal()" />
                                    <select id="gcAmountDropdown" class="form-control" onchange="gcAmountDD()"></select>
                                </div>
                                <div class="form-group">
                                    <label>Private Invoice:</label>
                                    <input type="text" placeholder="< default >" class="form-control" id="txtPrivate" name="txtPrivate" />
                                </div>
                                <div class="form-group">
                                    <label>Public Invoice:</label>
                                    <input type="text" placeholder="< default >" class="form-control" id="txtPublic" name="txtPublic" />
                                </div>

                                <div class="form-group row mb-1">
                                    <label class="col-sm-5 col-form-label pr-0">Network Fees:</label>
                                    <div class="col-sm-7 pl-0">
                                        <input type="text" readonly class="form-control form-control-sm d-none" id="txtNetFee" />
                                        <input type="text" readonly class="form-control form-control-sm" id="txtNetFeeVis" />
                                    </div>
                                </div>
                                <div class="form-group row mb-1">
                                    <label class="col-sm-5 col-form-label pr-0">Exchange Fees:</label>
                                    <div class="col-sm-7 pl-0">
                                        <input type="text" readonly class="form-control form-control-sm d-none" id="txtExchangeFee" />
                                        <input type="text" readonly class="form-control form-control-sm" id="txtExchangeFeeVis" />
                                    </div>
                                </div>
                                <div class="form-group row mb-1">
                                    <label class="col-sm-5 col-form-label pr-0">All fees:</label>
                                    <div class="col-sm-7 pl-0">
                                        <input type="text" readonly class="form-control form-control-sm d-none" id="txtFees" />
                                        <input type="text" readonly class="form-control form-control-sm" id="txtFeesVis" />
                                    </div>
                                </div>
                                <div class="form-group row mb-1">
                                    <input type="text" readonly class="form-control form-control-sm" id="txtTotal" />
                                    <span class="gcTotalTitle">Total</span>
                                    <span class="gcTotalNum">$0.00</span>
                                </div>
                            </div>

                            <button type="button" id="initiateTransferBtn" class="btn AlignCenter btn-primary btn-glow big" onclick="createCard()">Create a Card</button>
                            </div>
                        </div>
                </div>
                <div id="sw_active" class="switch_tab_box">
                    <div id="divActiveResult" class="trans_results"></div>
                </div>
                <div id="sw_used" class="switch_tab_box">
                    <div id="divUsedResult" class="trans_results"></div>
                </div>
            </div>


<script>

    head.load({ jquery: "/Scripts/smooth-scrollbar.js" }, function () {
        var Scrollbar = window.Scrollbar;
        Scrollbar.init(document.querySelector('.divCards'));

    });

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

    function gcPopupMoreInfo(x) {
        if (x == 0) {
            var gcb = document.querySelector(".gcBox.selected").parentElement;
        } else {
            var gcb = x.closest(".col");
        }
        var gcInst = gcb.querySelector(".gcInstructions").innerHTML;
        if (gcInst.trim() != "") {
            overlayBox.setup({
            content: "<div class='editModuleBody'>" + gcInst.replace(/(?:\r\n|\r|\n)/g, '<br>') + "</div>",
            width: 800,
            customclass: "editModule gridEdit",
            title: "Card Information",
            onOpen: function () {
            },
            onClose: function () {
            }
        });
        }
    }

    function startCard(el, id) {
        document.getElementById('hCard').value = id;

        head.ready(["jquery"], function () {
            loading ? loading.classList.add("visible") : void 0;

            $(".gcStepActive").removeClass("gcStepActive");
            $(".gcBox").removeClass("selected")

            $.ajax({
                type: "POST",
                url: window.location.pathname + "?action=getCard",
                data: $(document.forms[0]).serialize(),
                success: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    var gcData = JSON.parse(data);
                    console.log(gcData);

                    $(".gcCreateBox").addClass("gcStepActive");
                    $(".gcList").addClass("gcStepDone");
                    var selectedGC = el.closest(".gcBox");
                    selectedGC.classList.add("selected");

                    var avAmount = "";
                    var txtAmount = document.getElementById("txtAmount");
                    var gcAmountDropdown = document.getElementById("gcAmountDropdown");
                    var txtPrivate = document.getElementById("txtPrivate");
                    var txtPublic = document.getElementById("txtPublic"); 

                    txtAmount.value = "";
                    txtPrivate.value = "";
                    txtPublic.value = "";

                    if (gcData.minAmount == 0 && gcData.maxAmount == 0) {
                        /* amounts */
                        avAmount = "<span class='gcAvAmounts'><span>Available amounts:</span>";
                        var count = 0;
                        gcAmountDropdown.innerHTML += "<option value='0' disabled selected>Select Amount...</option>";
                        gcData.amount.forEach(function (arr) {
                            count += 1;
                            avAmount += formatter.format(arr);
                            if (gcData.amount.length > count) {
                                avAmount += ", ";
                            }
                            gcAmountDropdown.innerHTML += "<option value='"+ arr +"'>"+ formatter.format(arr) + "</option>";
                        });
                        avAmount += "</span>";

                        txtAmount.style.display = "none";
                        txtAmount.removeAttribute("min");
                        txtAmount.removeAttribute("max");
                        gcAmountDropdown.style.display = "block";
                    } else {
                        /* range */
                        avAmount = "<span class='gcAvAmounts'><span>Available amount:</span>";
                        avAmount += "From: " + formatter.format(gcData.minAmount) + " – " + formatter.format(gcData.maxAmount);
                        avAmount += "</span>";

                        txtAmount.style.display = "block";
                        txtAmount.setAttribute("min", gcData.minAmount);
                        txtAmount.setAttribute("max", gcData.maxAmount);
                        gcAmountDropdown.style.display = "none";
                    }

                    document.getElementById("gcCardInfo").innerHTML = "<img src='" + gcData.cardImage + "' /><span class='h3'>" + gcData.name + "</span><span class='h5'>" + avAmount + "</span>";
                    document.getElementById("gcCardInfo").innerHTML += "<a href='javascript:void(0)' onclick='gcPopupMoreInfo(0)' class='btn btn-xs black wire'>More Information</a>";


                },
                error: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    var errorBox = document.querySelector(".divError");
                    var errorData = JSON.parse(data.responseText);
                    if (errorBox) {
                    var text = "";
                    for (let i = 0; i < errorData.length; i++) {
                        text += "<span class='errorBoxLine'>" + errorData[i].Value + "</span>";
                        var eID = errorData[i].ID;
                        if (eID != null && eID != "critical") {
                            console.log(eID)
                            if (document.getElementsByName(eID)[0]) {
                                document.getElementsByName(eID)[0].classList.add("error");
                            }
                        }
                    }
                    if (errorBox.querySelector(".alert")) {
                        errorBox.querySelector(".alert").remove();
                    }
                    var contentEr = "<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + text + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>";
                    $(errorBox).prepend(contentEr)
                    //overlayBox.setsize();
                }
                }
            });
        });
    }

    function gcAmountDD() {
        var txtAmount = document.getElementById("txtAmount");
        var gcAmountDropdown = document.getElementById("gcAmountDropdown");
        txtAmount.value = gcAmountDropdown.value;
        calculateTotal();
    }

    function calculateTotal() {
        var subTotal = parseFloat(document.getElementById('txtAmount').value);
        var profileID = document.getElementById('cboProfile').options[document.getElementById('cboProfile').selectedIndex].value;

        head.ready(["jquery"], function () {
            loading ? loading.classList.add("visible") : void 0;

            $.ajax({
                type: "POST",
                url: window.location.pathname + "?action=getFees",
                data: $(document.forms[0]).serialize(),
                success: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    var feeData = JSON.parse(data);

                    var txtNetFee = document.getElementById("txtNetFee");
                    var txtNetFeeVis = document.getElementById("txtNetFeeVis");
                    var txtExchangeFee = document.getElementById("txtExchangeFee");
                    var txtExchangeFeeVis = document.getElementById("txtExchangeFeeVis");
                    var txtFees = document.getElementById("txtFees");
                    var txtFeesVis = document.getElementById("txtFeesVis");
                    var txtTotal = document.getElementById("txtTotal");
                    var gcTotalNum = document.querySelector(".gcTotalNum");
                    var txtAmount = document.getElementById("txtAmount");

                    if (txtAmount.value != "") {
                        txtNetFeeVis.value = formatter.format(feeData.NetworkFee);
                        txtNetFee.value = feeData.NetworkFee;
                        txtExchangeFeeVis.value = formatter.format(feeData.ExchangeFee);
                        txtExchangeFee.value = feeData.ExchangeFee;
                        txtFeesVis.value = formatter.format(feeData.NetworkFee + feeData.ExchangeFee);
                        txtFees.value = feeData.NetworkFee + feeData.ExchangeFee;
                        var total = parseFloat(txtAmount.value) + feeData.NetworkFee + feeData.ExchangeFee;
                        txtTotal.value = total;
                        gcTotalNum.innerHTML = formatter.format(total);
                    }

                },
                error: function (data) {
                    
                }
            });
        });

    }

    function createCard() {

        var txtAmount = document.getElementById("txtAmount");
        var gcAmountDropdown = document.getElementById("gcAmountDropdown");
        if (txtAmount && txtAmount.value == "") {
            txtAmount.classList.add("error");
            if (gcAmountDropdown) {
                gcAmountDropdown.classList.add("error");
            }
            return false;
        }

        head.ready(["jquery"], function () {
            loading ? loading.classList.add("visible") : void 0;

            $.ajax({
                type: "POST",
                url: window.location.pathname + "?action=inititate",
                data: $(document.forms[0]).serialize(),
                success: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    console.log(JSON.parse(data));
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
                    else
                        document.getElementById("divUsedResult").innerHTML = data;

                    qTipLoad();
                },
                error: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    var errorBox = document.querySelector(".divError");
                    var errorData = JSON.parse(data.responseText);
                    if (errorBox) {
                    var text = "";
                    for (let i = 0; i < errorData.length; i++) {
                        text += "<span class='errorBoxLine'>" + errorData[i].Value + "</span>";
                        var eID = errorData[i].ID;
                        if (eID != null && eID != "critical") {
                            console.log(eID)
                            if (document.getElementsByName(eID)[0]) {
                                document.getElementsByName(eID)[0].classList.add("error");
                            }
                        }
                    }
                    if (errorBox.querySelector(".alert")) {
                        errorBox.querySelector(".alert").remove();
                    }
                    var contentEr = "<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + text + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>";
                    $(errorBox).prepend(contentEr)
                    //overlayBox.setsize();
                }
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
                },
                error: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    var errorBox = document.querySelector(".divError");
                    var errorData = JSON.parse(data.responseText);
                    if (errorBox) {
                    var text = "";
                    for (let i = 0; i < errorData.length; i++) {
                        text += "<span class='errorBoxLine'>" + errorData[i].Value + "</span>";
                        var eID = errorData[i].ID;
                        if (eID != null && eID != "critical") {
                            console.log(eID)
                            if (document.getElementsByName(eID)[0]) {
                                document.getElementsByName(eID)[0].classList.add("error");
                            }
                        }
                    }
                    if (errorBox.querySelector(".alert")) {
                        errorBox.querySelector(".alert").remove();
                    }
                    var contentEr = "<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + text + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>";
                    $(errorBox).prepend(contentEr)
                    //overlayBox.setsize();
                }
                }
            });
        });

    }
</script>



</asp:Content>



