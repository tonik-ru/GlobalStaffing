<%@ Page Title="Gift Cards" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="GiftCards.aspx.vb" Inherits="GlobalStaffing.GiftCards" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="content_title">
        <h2><%: Title %></h2>
    </div>

    <script>
        function startCard(el, id) {
            document.getElementById('hCard').value = id;

            head.ready(["jquery"], function () {
                loading ? loading.classList.add("visible") : void 0;

                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=getCard",
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        console.log(JSON.parse(data));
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
                        console.log(JSON.parse(data));

                        var feeData = JSON.parse(data);

                        var exFee = parseFloat(feeData.ExchangeFee) || 0;
                        var netFee = parseFloat(feeData.NetworkFee) || 0;
                        var minFee = parseFloat(feeData.MinFee) || 0; 
                        var exFeeValue = parseFloat(subTotal) * exFee / 100;
                        exFeeValue = Math.floor(exFeeValue * 100) / 100;

                        if (exFeeValue + netFee < minFee) {//anton needs for fees
                            netFee = minFee; //netFee + minFee - exFeeValue;
                        }

                        //exFeeInUSD.innerHTML = formatter.format(exFeeValue);
                        var fees = exFeeValue + parseFloat(netFee);

                        document.getElementById("hNetworkFee").value = netFee;
                        document.getElementById("hExchangeFee").value = exFee;
                        document.getElementById("hTotal").value = subTotal + fees;

                        document.getElementById("txtNetFee").value = formatter.format(netFee);
                        document.getElementById("txtExchangeFee").value = formatter.format(exFeeValue);
                        document.getElementById("txtFees").value = formatter.format(fees);
                        document.getElementById("txtTotal").value = formatter.format(subTotal + fees);
                        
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

        function createCard() {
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
    </script>

    coming soon

    <div id="divCards" runat="server" style="float:left;overflow-y:scroll;width:400px;height:400px;">

    </div>
    <div style="float:right">
        <input type="hidden" id="hCard" name="hCard" />
        <input type="hidden" id="hNetworkFee" name="hNetworkFee" />
        <input type="hidden" id="hExchangeFee" name="hExchangeFee" />
        <input type="hidden" id="hTotal" name="hTotal" />

        Profile <asp:DropDownList ID="cboProfile" runat="server" ClientIDMode="Static" o onchange="calculateTotal()"></asp:DropDownList>
        <br />
        Card Amount <input type="number" name="txtAmount" id ="txtAmount" onchange="calculateTotal()" />
        <br />
        Private Invoice <input type="text" placeholder="< default >" id="txtPrivate" name="txtPrivate" />
        <br />
        Public Invoice <input type="text" placeholder="< default >" id="txtPublic" name="txtPublic" />

        <br />
        <br />
        <br />
        network fees <input type="text" readonly id="txtNetFee" />
        exchange fees <input type="text" readonly id="txtExchangeFee" />
        <br />
        all fees <input type="text" readonly id="txtFees" />
        <br />
        total<input type="text" readonly id="txtTotal" />
        <br />
        <button type="button" id="initiateTransferBtn" class="btn AlignCenter btn-primary btn-glow" onclick="createCard()">Create Card</button>
    </div>

    <br /><br />
    <div style="clear:both">

        <div class="switch_tabs_component">
            <div class="switch_tabs">
                <a class="switch_tab active" data-id="sw_active" onclick="searchCards(1)">Active</a>
                <a class="switch_tab" data-id="sw_used" onclick="searchCards(2)">Used</a>
            </div>

            <div class="switch_tabs_content">
                <div id="sw_active" class="switch_tab_box active">
                    <div id="divActiveResult" class="trans_results"></div>
                </div>

                <div id="sw_used" class="switch_tab_box">
                    <div id="divUsedResult" class="trans_results"></div>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
