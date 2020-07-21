<%@ Page Title="Payees" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Profiles.aspx.vb" Inherits="GlobalStaffing.Profiles" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page_top_wTabs">
        <div class="container">
            <div class="content_title wBtn">
                <h2><%=screenTitle %></h2>
                <%=addButton  %>
            </div>

            <div class="switch_tabs">
                <%If screenMode = "vendor" Then %>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("pay/bill"), "active", "") %>" data-id="sw_ab" href="/Pay/Bill">Pay Bills</a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("profile/vendor"), "active", "") %>" data-id="sw_profile" href="/Profile/Vendor">Manage</a>
                <%ElseIf screenMode = "bank" Then %>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("pay/withdraw"), "active", "") %>" data-id="sw_ab" href="/Pay/Withdraw">Withdraw To Bank</a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("profile/bank"), "active", "") %>" data-id="sw_profile" href="/Profile/Bank">Manage</a>
                <%ElseIf screenMode = "wire" Then %>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("pay/wire"), "active", "") %>" data-id="sw_ab" href="/Pay/Wire">Send Wire Transfer</a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("profile/wire"), "active", "") %>" data-id="sw_profile" href="/Profile/Wire">Manage</a>
                <%ElseIf screenMode = "income" Then %>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("recipient"), "active", "") %>" data-id="sw_ab" href="/Recipient">Address Book</a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("profile/income"), "active", "") %>" data-id="sw_profile" href="/Profile/Income">Customers</a>

                <%end if %>
<!--
                <a class="switch_tab" data-id="sw_ab" href="/Recipient">Address Book</a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("profile/vendor"), "active", "") %>" data-id="sw_profile" href="/Profile/Vendor">Payees</a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("profile/income"), "active", "") %>" data-id="sw_profile" href="/Profile/Income">Customers</a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("profile/bank"), "active", "") %>" data-id="sw_profile" href="/Profile/Bank">Bank Withdrawal</a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("profile/wire"), "active", "") %>" data-id="sw_profile" href="/Profile/Wire">Wire Transfer</a>
    -->
            </div>
        </div>
    </div>

    <div class="container page_main clearfix">
        <div class="switch_tabs_component">
            <div class="switch_tabs_content">
                <div id="sw_profileAll" class="switch_tab_box active">
                    <div Class="grid_regular borderRadius shadow-normal">
                        <div class="recSearchWrp mt-4" id="profileSearch" runat="server">
                            <span data-icon="<svg class='icon-search-find'><use xlink:href='/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/content/icons/icons.svg#icon-search-find"></use></svg></span>
                            <input type="text" id="recSearch" class="recSearch form-control" onkeyup="searchTable('profilesTable')" onpaste="searchTable('profilesTable')" placeholder="<%=searchPlaceholder %>" autocomplete="off">
                        </div>

                        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        
                    </div>
                </div>
            </div>
        </div>
    </div>


    <script>
        rajaxSaveURL = "profilesSave";
        rajaxEditURL = "profilesEdit";
        rajaxRemoveURL = "profilesRemove";

        function prefillName(cbo) {
            if (document.getElementById("txtName").value == '' && cbo.options[cbo.selectedIndex].value != 'new')
                document.getElementById("txtName").value = cbo.options[cbo.selectedIndex].innerHTML;
        }

        function getQBURL(profileID) {
            var frm = document.forms['frmEdit'];
            if (frm) {
                var btn = document.getElementById("butPrivateToken");
                var box = document.getElementById("txtSalesQB");
                box.removeAttribute("disabled");
                btn.setAttribute("disabled", "disabled");
                btn.innerHTML = 'refreshing...';
                head.ready(["jquery"], function () {
                    $.ajax({
                        type: "POST",
                        url: "/api/Site/profilesQBURL?id=" + profileID,
                        data: $(document.forms['frmEdit']).serialize(),
                        success: function (data) {
                            box.setAttribute("disabled", "disabled");
                            window.open(data);
                            btn.removeAttribute("disabled");
                            btn.innerHTML = "Refresh Token";
                        },
                        error: function (data) {
                            var errorBox = document.querySelector(".editModuleBody");
                            var errorData = data;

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
                            }
                            btn.removeAttribute("disabled");
                            btn.innerHTML = "Refresh Token";
                        }
                    });
                });
            }
        }

        function walletToAmazonCard(x) {
            var cRow = x.closest(".form-group.row");
            var amznWrp = document.querySelector(".walletAmznCardField");
            var walletWrp = document.querySelector(".walletAddressField");
            var cardSelect = walletWrp.getElementsByTagName("SELECT")[0];
            var cSelName = cardSelect.options[cardSelect.selectedIndex].value;
            cRow.classList.add("aCrdActive");
            amznWrp.querySelector("input").value = cSelName;
        }

        function walletToAmazonCardRmv(x) {
            var cRow = x.closest(".form-group.row");
            var amznWrp = document.querySelector(".walletAmznCardField");
            var walletWrp = document.querySelector(".walletAddressField");
            cRow.classList.remove("aCrdActive");
            amznWrp.querySelector("input").value = "";
            walletWrp.querySelector("input").value = "";
        }

        function gcMoreTgl(element) {
            var btn = element;
            var inst = btn.parentNode.parentNode.querySelector(".gcInstructions");
            if (btn.classList.contains("active")) {
                btn.classList.remove("active");
                inst.style.display = "none";
            } else {
                x(".gcmoreinfo").forEach((el) => {
                    el.classList.remove("active");
                });
                x(".gcInstructions").forEach((el) => {
                    el.style.display = "none";
                });
                btn.classList.add("active");
                inst.style.display = "block";
            }
        }

        function showGiftCardsPopup() {
            var cards = document.querySelector(".profileGiftCards");
            if (cards) {
                cards.classList.remove("d-none");
            }
        }

        function closeGiftCardsPopup() {
            var cards = document.querySelector(".profileGiftCards");
            if (cards) {
                cards.classList.add("d-none");
            }
        }

        function showDescriptor() {
            var cboBank = document.getElementById("cboBank");
            if (cboBank) {
                var selected = cboBank.options[cboBank.selectedIndex];
                if (selected) {
                    var eye = document.querySelector(".bankAccountDetails");
                    eye.setAttribute("data-tooltip", "<div class='qTipSmallText'>" + selected.getAttribute('data-description') + "</div>");
                    qTipLoad();
                }
            }
        }

        function populateCoins() {
            let cboWithdrawApp = x0("#cboWithdrawApp");
            let cboCoin = x0("#cboCoin");
            if (cboWithdrawApp) {
                let selType = cboWithdrawApp.options[cboWithdrawApp.selectedIndex].getAttribute("data-coin");
                if (selType.indexOf(",") > -1) {
                    let s = selType.split(",");
                    cboCoin.options.length = 0;
                    for (let i = 0; i < s.length; i++) {
                        let option = document.createElement("option");
                        option.text = s[i];
                        option.value = s[i];
                        cboCoin.add(option);
                    }
                    cboCoin.selectedIndex = 0;
                } else {
                    cboCoin.options.length = 0;
                    let option = document.createElement("option");
                    option.text = selType;
                    option.value = selType;
                    cboCoin.add(option);
                    cboCoin.selectedIndex = 0;
                }
            }
        }

        head.ready(["jquery"], function () {
            $(document).ready(function () {
                if (localStorage.length > 0) {
                    if (localStorage.newpayee) {
                        gridEditRow(-1, 'vendor-1', 0, 600, null, 'Add a Payee', "/pay/bill?pid=");
                        localStorage.removeItem("newpayee");
                    }
                    if (localStorage.newbank) {
                        gridEditRow(-1, 'bank-1', 0, 600, null, 'Add a Withdrawal', "/pay/Withdraw?pid=");
                        localStorage.removeItem("newbank");
                    }
                    if (localStorage.newwire) {
                        gridEditRow(-1, 'wire-1', 0, 600, null, 'Add a Wire', "/pay/Wire?pid=");
                        localStorage.removeItem("newwire");
                    }
                }
            });

        });
    </script>
</asp:Content>
