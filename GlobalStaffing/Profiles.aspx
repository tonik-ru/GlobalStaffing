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
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("pay/bill"), "active", "") %>" data-id="sw_ab" href="/Pay/Bill"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Pay Bills") %></a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("schedule"), "active", "") %>" data-id="sw_ab" href="/Schedule"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Scheduled") %></a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("profile/vendor"), "active", "") %>" data-id="sw_profile" href="/Profile/Vendor"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Manage") %></a>
                <%ElseIf screenMode = "bank" Then %>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("pay/withdraw"), "active", "") %>" data-id="sw_ab" href="/Pay/Withdraw"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Withdraw To Bank") %></a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("profile/bank"), "active", "") %>" data-id="sw_profile" href="/Profile/Bank"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Manage") %></a>
                <%ElseIf screenMode = "wire" Then %>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("pay/wire"), "active", "") %>" data-id="sw_ab" href="/Pay/Wire"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Send Wire Transfer") %></a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("profile/wire"), "active", "") %>" data-id="sw_profile" href="/Profile/Wire"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Manage") %></a>
                <%ElseIf screenMode = "income" Then %>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("recipient"), "active", "") %>" data-id="sw_ab" href="/Recipient"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Address Book") %></a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("profile/income"), "active", "") %>" data-id="sw_profile" href="/Profile/Income"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Customers") %></a>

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

        /* EXTRA DICTIONARY RESOURCES FOR SPECIFIC PAGE */
        langdict.gl_RefreshToken = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Refresh Token") %>";
        langdict.gl_AddPayee = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add a Payee") %>";
        langdict.gl_AddWithdrawal = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add a Withdrawal") %>";
        langdict.gl_AddWire = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add a Wire") %>";


        function prefillName(cbo) {
            if (cbo.options[cbo.selectedIndex].value != 'new') {
                document.getElementById("txtName").value = cbo.options[cbo.selectedIndex].innerHTML;
            } else {
                document.getElementById("txtName").value = "";
            }
        }

        function getQBURL(profileID) {
            var frm = document.forms['frmEdit'];
            if (frm) {
                var btn = document.getElementById("butPrivateToken");
                var box = document.getElementById("txtSalesQB");
                box.removeAttribute("disabled");
                btn.setAttribute("disabled", "disabled");
                btn.innerHTML = langdict.gl_Refreshing;
                head.ready(["jquery"], function () {
                    $.ajax({
                        type: "POST",
                        url: "/api/Site/profilesQBURL?id=" + profileID,
                        data: $(document.forms['frmEdit']).serialize(),
                        success: function (data) {
                            box.setAttribute("disabled", "disabled");
                            window.open(data);
                            btn.removeAttribute("disabled");
                            btn.innerHTML = langdict.gl_RefreshToken;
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
                                var contentEr = "<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>"+ langdict.ge_Oops +"</strong><br>" + text + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>";
                                $(errorBox).prepend(contentEr)
                            }
                            btn.removeAttribute("disabled");
                            btn.innerHTML = langdict.gl_RefreshToken;
                        }
                    });
                });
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

        function wChange_extra(option) {
            let cboDynamicWallet = x0("#cboDynamicWallet");
            let o = option || "";
            let el_cboNetwork = x0("#cboNetwork");
            if (cboDynamicWallet) {
                if (el_cboNetwork) {
                    if (o == "dynamic" || o == "bitpay") {
                        el_cboNetwork.setAttribute("disabled", "disabled");
                        x0(".cboNetworkRow").style.display = "none";
                    } else {
                        el_cboNetwork.removeAttribute("disabled");
                        x0(".cboNetworkRow").style.display = "";
                    }
                    overlayBox.setsize();
                }
                if (o != "") {
                    cboDynamicWallet.value = 1;
                } else {
                    cboDynamicWallet.value = "";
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

        function profileNetworkGet(el) {
            let coin = el.value;
            executePost({
                send: [{ action: "profilesAvailableNetwork", coinCode: coin }],
                success: [{ "profileNetworkPop": "data" }]
            });
        }

        function profileNetworkPop(data) {
            let el_cboNetwork = x0("#cboNetwork");
            if (el_cboNetwork) {
                el_cboNetwork.innerHTML = "";
                data.forEach(function (dt) {
                    let select = "";
                    if (dt.Value3 == "True") {
                        el_cboNetwork.value = dt.ID;
                        select = "selected=\"selected\""
                    }
                    el_cboNetwork.insertAdjacentHTML('beforeend', '<option value=' + dt.ID + ' '+ select +'>' + dt.ID + '</option>');
                });
                generateContextMenu(el_cboNetwork);
            }
        }

        head.ready(["jquery"], function () {
            $(document).ready(function () {
                if (localStorage.length > 0) {
                    if (localStorage.newpayee) {
                        gridEditRow(-1, 'vendor-1', 0, 600, null, langdict.gl_AddPayee, "/pay/bill?pid=");
                        localStorage.removeItem("newpayee");
                    }
                    if (localStorage.newbank) {
                        gridEditRow(-1, 'bank-1', 0, 600, null, langdict.gl_AddWithdrawal, "/pay/Withdraw?pid=");
                        localStorage.removeItem("newbank");
                    }
                    if (localStorage.newwire) {
                        gridEditRow(-1, 'wire-1', 0, 600, null, langdict.gl_AddWire, "/pay/Wire?pid=");
                        localStorage.removeItem("newwire");
                    }
                }
            });

        });
    </script>
</asp:Content>
