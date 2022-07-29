<%@ Page Title="Manage" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Accounts.aspx.vb" Inherits="GlobalStaffing.Accounts" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script src="https://cdn.plaid.com/link/v2/stable/link-initialize.js" async></script>

    <asp:HiddenField ID="hEarnInterestTerms" Value="Dummy text replace with real's terms..." runat="server" ClientIDMode="Static" />

    <asp:UpdatePanel ID="updTransaction" runat="server">
    <ContentTemplate>

        <asp:HiddenField ID="hTabActive" runat="server" />
        <script>
            var activeTab = localStorage.getItem("switchTabsClick") || "";
            if (!activeTab) {
                localStorage.setItem("switchTabsClick", document.getElementById("<%=hTabActive.ClientID %>").value === "Accounts"  ? "sw_Account" : "sw_App");
            }
        </script>

        <div class="page_top_wTabs">
            <div class="container">
                <div class="content_title wBtn">
                    <h2><%: Title %></h2>
                    <a href="javascript:void(0)" class="btn btn-primary btn-w2 tdn ddn btn-glow btn-lg" data-temporary="replace-on-load" ><svg class="icon-add-plus"><use xlink:href="/ui/public/content/icons/icons.svg#icon-add-plus"></use></svg></a>
                </div>  
                <div class="switch_tabs">
                    <a class="switch_tab" data-id="sw_Account" data-switchrun="search(1)">Wallets</a>
                    <% If HttpContext.Current.Request.Url.Host.ToLower().IndexOf("globaltest") > -1 %>
                        <a class="switch_tab" data-id="sw_Wallet" data-switchrun="search(4)">Wallet Addresses</a>
                        <a class="switch_tab" data-id="sw_App" data-switchrun="search(2)">Apps</a>
                        <a class="switch_tab" data-id="sw_Debit" data-switchrun="search(5)">Debit Cards</a>
                        <a class="switch_tab" data-id="sw_Bank" data-switchrun="search(3)">Banks</a>
                    <%End If %>
                </div>
            </div>
        </div>

        <div class="container page_main clearfix">
            <div class="switch_tabs_component">
            
                <div class="switch_tabs_content">
                    <div id="sw_Bank" class="switch_tab_box">
                        <div class="grid_regular borderRadius shadow-normal">
                            <div class="title-withbtn p0">
                                <a href="javascript:void(0)" id="butAddNewBank" onclick="newPlaidAccount()" data-title="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Bank") %>" class="btn btn-primary btn-glow btn-lg"><svg class="icon-add-plus"><use xlink:href="/ui/public/content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Bank") %></span></a>
                            </div>
                            <div class="recSearchWrp mt-4" id="noBanksSrchMsg" runat="server" visible="true">
                                <span data-icon="<svg class='icon-search-find'><use xlink:href='/ui/public/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/ui/public/content/icons/icons.svg#icon-search-find"></use></svg></span>
                                <input type="text" id="recSearch" class="recSearch form-control" onkeyup="searchTable('linksTable')" onpaste="searchTable('linksTable')" placeholder="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pSearchBanks") %>" autocomplete="off">
                            </div>
                            <div id="divResultBanks" class="trans_results wSearch"></div>

                            <div class="missingDataMessage mis_payee" id="noBanksMsg" runat="server" visible="false">
                                <img src="/ui/public/content/images/modules/missingBank@2x.png" width="96" alt="Missing Payees" />
                                <span class="messageTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Your Bank Account") %>.</span>
                                <span class="messageText"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "addBankInfo") %></span>
                                <a href="javascript:void(0)" id="butAddNewBank" onclick="newPlaidAccount()" data-title="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Bank") %>" class="btn btn-primary btn-w2 btn-glow btn-lg round btn-lg AlignCenter"><svg class='icon-add-plus'><use xlink:href='/ui/public/content/icons/icons.svg#icon-add-plus'</use></svg><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Bank") %></a>
                            </div>
                        </div>
                    </div>

                    <div id="sw_Wallet" class="switch_tab_box">
                        <div class="grid_regular borderRadius shadow-normal">
                            <div class="title-withbtn p0">
                                <a href="javascript:void(0)" id="butAddNewWallet" onclick="gridEditRow(this, 'wallet-1', 0, 660, '', 'Add Wallet');" data-title="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Wallet") %>" data-load="accountsEditProp()" class="btn btn-primary btn-w2 btn-glow btn-lg"><svg class="icon-add-plus"><use xlink:href="/ui/public/content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Wallet") %></span></a>
                            </div>
                            <div class="recSearchWrp mt-4" id="noWalletsSrchMsg" runat="server" visible="true">
                                <span data-icon="<svg class='icon-search-find'><use xlink:href='/ui/public/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/ui/public/content/icons/icons.svg#icon-search-find"></use></svg></span>
                                <input type="text" id="recSearchW" class="recSearch form-control" onkeyup="searchTable('walletsTable')" onpaste="searchTable('walletsTable')" placeholder="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pSearchWallets") %>" autocomplete="off">
                            </div>
                            <div id="divResultWallets" class="trans_results wSearch"></div>

                            <div class="missingDataMessage mis_payee" id="noWalletsMsg" runat="server" visible="false">
                                <img src="/ui/public/content/images/modules/missingWallet@2x.png" width="102" alt="Missing Payees" />
                                <span class="messageTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Your First Wallet") %>.</span>
                                <span class="messageText"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "addWalletInfo") %></span>
                                <a href="javascript:void(0)" id="butAddNewWallet" onclick="gridEditRow(this, 'wallet-1', 0, 660, '', 'Add Wallet');" data-title="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Wallet") %>" data-load="accountsEditProp()" class="btn btn-primary btn-w2 btn-glow btn-lg round btn-lg AlignCenter"><svg class='icon-add-plus'><use xlink:href='/ui/public/content/icons/icons.svg#icon-add-plus'</use></svg><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Wallet") %></a>
                            </div>
                        </div>
                    </div>

                    <div id="sw_App" class="switch_tab_box">
                        <div class="grid_regular borderRadius shadow-normal">
                            <div class="title-withbtn p0">
                                <a href="javascript:void(0)" id="butAddNewApp" onclick="gridEditRow(this, 'app-1', 0, 660, '', 'Add App');" data-title="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add App") %>" class="btn btn-primary btn-w2 btn-glow btn-lg"><svg class="icon-add-plus"><use xlink:href="/ui/public/content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add App") %></span></a>
                            </div>
                            <div class="recSearchWrp mt-4" id="noAppsSrchMsg" runat="server" visible="true">
                                <span data-icon="<svg class='icon-search-find'><use xlink:href='/ui/public/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/ui/public/content/icons/icons.svg#icon-search-find"></use></svg></span>
                                <input type="text" id="recSearch" class="recSearch form-control" onkeyup="searchTable('appsTable')" onpaste="searchTable('appsTable')" placeholder="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pSearchApps") %>" autocomplete="off">
                            </div>
                            <div id="divResultApps" class="trans_results wSearch"></div>

                            <div class="missingDataMessage mis_payee" id="noAppsMsg" runat="server" visible="false">
                                <img src="/ui/public/content/images/modules/missingApp@2x.png" width="72" alt="Missing Payees" />
                                <span class="messageTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Your First App") %>.</span>
                                <span class="messageText"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "addAppInfo") %></span>
                                <a href="javascript:void(0)" id="butAddNewApp" onclick="gridEditRow(this, 'app-1', 0, 660, '', 'Add App');" data-title="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add App") %>" class="btn btn-primary btn-w2 btn-glow round btn-lg AlignCenter"><svg class='icon-add-plus'><use xlink:href='/ui/public/content/icons/icons.svg#icon-add-plus'</use></svg><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add App") %></a>
                            </div>
                        </div>
                    </div>

                    <div id="sw_Debit" class="switch_tab_box">
                        <div class="grid_regular borderRadius shadow-normal">
                            <div class="title-withbtn p0">
                                <a href="javascript:void(0)" id="butAddNewDebit" onclick="addBitPayCard(this)" data-title="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Card") %>" class="btn btn-primary btn-w2 btn-glow btn-lg"><svg class="icon-add-plus"><use xlink:href="/ui/public/content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Card") %></span></a>
                            </div>
                            <div class="recSearchWrp mt-4" id="noDebitSrchMsg" runat="server" visible="true">
                                <span data-icon="<svg class='icon-search-find'><use xlink:href='/ui/public/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/ui/public/content/icons/icons.svg#icon-search-find"></use></svg></span>
                                <input type="text" id="recSearch" class="recSearch form-control" onkeyup="searchTable('appsTable2')" onpaste="searchTable('appsTable2')" placeholder="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pSearchCards") %>" autocomplete="off">
                            </div>
                            <div id="divResultDebit" class="trans_results wSearch"></div>

                            <div class="missingDataMessage mis_payee" id="noDebitMsg" runat="server" visible="false">
                                <img src="/ui/public/content/images/modules/missingCard@2x.png" width="112" alt="Missing Payees" />
                                <span class="messageTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Link Your Debit Card") %>.</span>
                                <span class="messageText"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "addCardInfo") %></span>
                                <a href="javascript:void(0)" id="butAddNewDebit" onclick="addBitPayCard(this)" data-title="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Card") %>" class="btn btn-primary btn-w2 btn-glow round btn-lg AlignCenter"><svg class='icon-add-plus'><use xlink:href='/ui/public/content/icons/icons.svg#icon-add-plus'</use></svg><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Card") %></a>
                            </div>
                        </div>
                    </div>

                    <div id="sw_Account" class="switch_tab_box">
                        <div class="grid_regular borderRadius shadow-normal">
                            <div class="title-withbtn p0">
<%--                                <h2>Accounts</h2>--%>
                                <%--<a href="javascript:void(0)" id="butAddNewAccountW" onclick="addAccount();" data-title="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Account") %>" class="btn btn-primary btn-w2 btn-glow btn-lg"><svg class="icon-add-plus"><use xlink:href="/ui/public/content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Account") %></span></a>--%>
                            </div>
                            <div class="recSearchWrp mt-4" id="noAccountsSrchMsg" runat="server" visible="true">
                                <span data-icon="<svg class='icon-search-find'><use xlink:href='/ui/public/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/ui/public/content/icons/icons.svg#icon-search-find"></use></svg></span>
                                <input type="text" id="recSearchA" class="recSearch form-control" onkeyup="searchTable('appsTable')" onpaste="searchTable('appsTable')" placeholder="Search Accounts..." autocomplete="off">
                            </div>
                            <div id="divResultAccounts" class="trans_results wSearch"></div>

                            <%--<div class="missingDataMessage mis_payee" id="noAccountsMsg" runat="server" visible="false">
                                <img src="/ui/public/content/images/modules/missingPayees@2x.png" width="105" alt="Missing Payees" />
                                <span class="messageTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Your First Account") %>.</span>
                                <span class="messageText"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "addAccountInfo") %></span>
                                <a href="javascript:void(0)" id="butAddNewAccountW" onclick="addAccount();" data-title="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Account") %>" class="btn btn-primary btn-w2 btn-glow round btn-lg AlignCenter"><svg class='icon-add-plus'><use xlink:href='/ui/public/content/icons/icons.svg#icon-add-plus'</use></svg><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Account") %></a>
                            </div>--%>

                        </div>
                    </div>
                </div>
            </div>
        </div>

    </ContentTemplate>
    </asp:UpdatePanel>


    <script type="text/javascript">
        rajaxSaveURL = "accountsSave";
        rajaxEditURL = "accountsEdit";
        rajaxRemoveURL = "accountsRemove";

        /* EXTRA DICTIONARY RESOURCES FOR SPECIFIC PAGE */
        langdict.gl_enterPrivateKey = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "enterPrivateKey") %>";
        langdict.gl_lblText = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "removeAccount")%>';
        langdict.gl_NewBankAccount = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "NewBankAccount")%>';
        langdict.gl_WalletExport = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Wallet Export") %>";
        langdict.gl_linkYourCard = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Link Your Debit Card") %>";
        langdict.gl_bitpayUrl = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "bitpayUrlEnter") %>";
        langdict.gl_ChromeExt = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "ChromeExt") %>";
        langdict.gl_pBitpayURL = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pBitpayURL") %>";
        langdict.gl_NewDebitCard = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "NewDebitCard") %>";
        langdict.gl_selectAccType = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "selectAccType") %>";
        langdict.gl_CreateNewWallet = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Create a New Wallet") %>";
        langdict.gl_CreateNewApp = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Create a New App") %>";
        langdict.gl_AddCard = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Card") %>";
        langdict.gl_ArchivedWallets = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "ArchivedWallets") %>";

        function search(type) {

            let fakeBtn = x0("[data-temporary]");
            if (fakeBtn) { fakeBtn.remove(); }

            /*clone elements and change titles asap*/
            if (type == 1) {
                let oBtn = x0(".content_title a");
                let ttl = x0(".content_title");
                if (oBtn) {
                    oBtn.parentNode.removeChild(oBtn);
                }
                //actionBtn = document.getElementById("butAddNewAccountW").cloneNode(true);
                //ttl.appendChild(actionBtn);
                ttl.querySelector("h2").textContent = "Manage Wallets";
            } else if (type == 2) {
                let oBtn = x0(".content_title a");
                let ttl = x0(".content_title");
                if (oBtn) {
                    oBtn.parentNode.removeChild(oBtn);
                }
                actionBtn = document.getElementById("butAddNewApp").cloneNode(true);
                ttl.appendChild(actionBtn);
                ttl.querySelector("h2").textContent = langdict.gl_ManageApps;
            } else if (type == 3) {
                let oBtn = x0(".content_title a");
                let ttl = x0(".content_title");
                if (oBtn) {
                    oBtn.parentNode.removeChild(oBtn);
                }
                actionBtn = document.getElementById("butAddNewBank").cloneNode(true);
                ttl.appendChild(actionBtn);
                ttl.querySelector("h2").textContent = langdict.gl_ManageBanks;
            } else if (type == 4) {
                let oBtn = x0(".content_title a");
                let ttl = x0(".content_title");
                if (oBtn) {
                    oBtn.parentNode.removeChild(oBtn);
                }
                //actionBtn = document.getElementById("butAddNewWallet").cloneNode(true);
                //ttl.appendChild(actionBtn);
                ttl.querySelector("h2").textContent = langdict.gl_ManageWallets;
            } else if (type == 5) {
                let oBtn = x0(".content_title a");
                let ttl = x0(".content_title");
                if (oBtn) {
                    oBtn.parentNode.removeChild(oBtn);
                }
                actionBtn = document.getElementById("butAddNewDebit").cloneNode(true);
                ttl.appendChild(actionBtn);
                ttl.querySelector("h2").textContent = langdict.gl_ManageCards;
            }


            head.ready(["jquery"], function () {
                loading ? loading.classList.add("visible") : void 0;
                $.ajax({
                    type: "POST",
                    url: "/api/Site/accountsSearch?type=" + type,
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        let actionBtn = "";
                        if (type == 1) {
                            document.getElementById("divResultAccounts").innerHTML = hClean(data);
                            //document.querySelector(".switch_tabs").scrollIntoView({ behavior: 'smooth' });
                            if (localStorage.newAccount) {
                                setTimeout(function () {
                                    addAccount();
                                    localStorage.removeItem("newAccount");
                                }, 500);
                            }
                            if (localStorage.editAcc) {
                                let findEditEl = document.querySelector("a[onclick*=" + localStorage.editAcc + "]");
                                walletEdit(findEditEl, localStorage.editAcc);
                                localStorage.removeItem("editAcc");
                            }
                        } else if (type == 2) {
                            document.getElementById("divResultApps").innerHTML = hClean(data, { ADD_ATTR: ['onClick'] });
                            //document.querySelector(".switch_tabs").scrollIntoView({ behavior: 'smooth' });
                        } else if (type == 3) {
                            document.getElementById("divResultBanks").innerHTML = hClean(data, { ADD_ATTR: ['onClick'] });
                            //document.querySelector(".switch_tabs").scrollIntoView({ behavior: 'smooth' });
                        } else if (type == 4) {
                            document.getElementById("divResultWallets").innerHTML = hClean(data, { ADD_ATTR: ['onClick'] });
                            //document.querySelector(".switch_tabs").scrollIntoView({ behavior: 'smooth' });
                            if (localStorage.newWallet) {
                                document.getElementById("butAddNewWallet").click();
                                localStorage.removeItem("newWallet");
                            }
                        } else if (type == 5) {
                            document.getElementById("divResultDebit").innerHTML = hClean(data, { ADD_ATTR: ['onClick'] });
                            //document.querySelector(".switch_tabs").scrollIntoView({ behavior: 'smooth' });
                        }
                        qTipLoad();
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }

        <%--document.addEventListener("DOMContentLoaded", function (event) {
            <%Select Case hTabActive.Value
                Case "Accounts"%>
                    search(1)
            <%  Case "App"%>    
                    search(2)
            <%  Case "Bank"%>    
                    search(3)
            <%  Case "Wallets"%>    
                    search(4)
            <%  Case "Debit"%>    
                    search(5)
            <%End Select%>
        });--%>

        function disableCboBank() {
            var cboBank = document.getElementById("cboBank");
            var btnAddBank = document.getElementById("btnAddBank");
            if (cboBank) {
                cboBank.setAttribute("disabled", "disabled");

            }
            if (btnAddBank) {
                btnAddBank.setAttribute("disabled", "disabled");
            }
        }

        async function initPlaid(replaceID) {
            const fetchLinkToken = async () => {
                const response = await fetch('/api/PlaidToken/CreateLinkToken', { method: 'POST' });
                const responseJSON = await response.json();
                return responseJSON.link_token;
            };
            const configs = {
                // 1. Pass a new link_token to Link.
                token: await fetchLinkToken(),
                onSuccess: async function (public_token, metadata) {
                    // 2a. Send the public_token to your app server.
                    // The onSuccess function is called when the user has successfully
                    // authenticated and selected an account to use.
                    //let response = await fetch('api/PlaidToken/RetrieveToken', {
                    //    method: 'POST',
                    //    body: JSON.stringify({ public_token: public_token }),
                    //    headers: {
                    //        'Content-Type': 'application/json'
                    //    },
                    //});
                    //let token = await response.json();
                    //document.getElementById("lblToken").innerHTML = token;

                    if (replaceID == null || replaceID == '')
                        popIt("form", "single", 500, langdict.gl_BankName, {
                            text: langdict.gh_selectedBankName,
                            input: [{ id: "bankAddName", value: metadata["institution"].name, class: "form-control s__2 AlignCenter", style: "width:100%;" }],
                            footlink: [{ name: "OK", onclick: "bankAddFinalize(\"" + public_token + "\", \"" + replaceID + "\")" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }],
                            toggle: [{ id: "createAcc", class: "AlignCenter", label: langdict.gl_createNewAccont, checked: false, runAfter: "bridgeNewAccount()" }],
                            passObject: metadata
                        });
                    else
                        bankAddFinalize(public_token, replaceID, metadata)
                },
                onExit: async function (err, metadata) {
                    // 2b. Gracefully handle the invalid link token error. A link token
                    // can become invalidated if it expires, has already been used
                    // for a link session, or is associated with too many invalid logins.
                    //if (err != null && err.error_code === 'INVALID_LINK_TOKEN') {
                    //    linkHandler.destroy();
                    //    linkHandler = Plaid.create({
                    //        ...configs,
                    //        token: await fetchLinkToken(),
                    //    });
                    //}
                    if (err != null) {
                        // Handle any other types of errors.
                    }
                    // metadata contains information about the institution that the
                    // user selected and the most recent API request IDs.
                    // Storing this information can be helpful for support.
                },
            };

            var linkHandler = Plaid.create(configs);
                linkHandler.open();
        };
    

        function newPlaidAccount(replaceID) {
            initPlaid(replaceID);
          <%--var handler = Plaid.create({
                clientName: 'Plaid Quickstart',
                env: '<%= GlobalStaffing.PlaidTokenController.PLAID_ENV %>',
                key: '<%= GlobalStaffing.PlaidTokenController.PLAID_PUBLIC_KEY %>',
                product: ['auth'],
                // Optional – use webhooks to get transaction and error updates
                //webhook: 'https://requestb.in',
                onLoad: function () {},
                onSuccess: function (public_token, metadata) {
                    if (replaceID == null || replaceID == '')
                        popIt("form", "single", 500, langdict.gl_BankName, {
                            text: langdict.gh_selectedBankName,
                            input: [{ id: "bankAddName", value: metadata["institution"].name, class: "form-control s__2 AlignCenter", style: "width:100%;" }],
                            footlink: [{ name: "OK", onclick: "bankAddFinalize(\"" + public_token + "\", \"" + replaceID + "\")" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }],
                            toggle: [{ id: "createAcc", class: "AlignCenter", label: langdict.gl_createNewAccont, checked: false, runAfter: "bridgeNewAccount()" }],
                            passObject: metadata
                        });
                    else
                        bankAddFinalize(public_token, replaceID, metadata)
                },
                onExit: function (err, metadata) { },
                onEvent: function(eventName, metadata) {}
            })

            handler.open();--%>
        }

        function bankAddFinalize(token, replaceID, passObject) {
            if (passObject)
                popItPassObject = passObject;

            if (typeof popItPassObject != "undefined" && popItPassObject) {
                loading ? loading.classList.add("visible") : void 0;
                var bankName = '';
                if (document.getElementById("bankAddName"))
                     bankName = document.getElementById("bankAddName").value;

                $.post(window.location.protocol + "//" + window.location.host + '/api/PlaidToken/RetrieveToken', {
                    public_token: token,
                    institution_id: popItPassObject["institution"].institution_id,
                    institution_name: popItPassObject["institution"].name,
                    accounts: popItPassObject["accounts"],
                    userID: <%= GlobalStaffing.SessionBasket.CurrentVisitor.User.ID %>,
                    customerID: <%=GlobalStaffing.SessionBasket.CurrentVisitor.ActiveCustomer.ID %>,
                    replaceID: replaceID,
                    name: bankName
                }).done(function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    var runAfter = document.querySelector("[data-runafter]");
                    if (runAfter && runAfter.checked) {
                        eval(runAfter.getAttribute("data-runafter"));
                        return true;
                    }

                    let el_missingBank = x0("#MainContent_noBanksMsg") || "";
                    el_missingBank != "" ? el_missingBank.style.display = "none" : "";
                    
                    overlayBoxClose();
                    search(3);

                    if (passObject)
                        delete popItPassObject;
                    
                });
            } else {
                loading ? loading.classList.remove("visible") : void 0;
                popIt("message", "danger", 350, langdict.ge_PlaidError, langdict.ge_plaidErrorContactUs);
            }
        }
        function walletAutoEarn(link) {
            var chkInvest = document.getElementById("cboInterest");
            var earnTerms = document.getElementById("hEarnInterestTerms").value;
            var termsAction = "<div class='w_earnTrmsAction'><a href='javascript:void(0)' onclick='earnTermsAction(1)' class='btn btn-success'>"+ langdict.gl_Agree +"</a><a href='javascript:void(0)' onclick='earnTermsAction(0)' class='btn btn-danger'>"+ langdict.gl_Disagree +"</a></div>";
            if (link) {
                overlayBoxInnerPopup(earnTerms.replace(/'/g, "\'") + termsAction, langdict.gl_EarnInterestTerms, true);
            } else {
                if (chkInvest.value == '1') {
                    overlayBoxInnerPopup(earnTerms.replace(/'/g, "\'") + termsAction, langdict.gl_EarnInterestTerms, true);
                }
            }
        }
        function earnTermsAction(a) {
            var chkInvest = document.getElementById("cboInterest");
            if (a == 1) {
                chkInvest.value = '1';
            } else {
                chkInvest.value = '0';
            }
            overlayBoxInnerPopupClose();
        }
        function markNewWallet(x, cmd) {
            let el_butPrivateToken = x0("#butPrivateToken");
            let el_butClearNew = x0("#butClearNew");
            if (cmd == "new") {
                el_butPrivateToken.style.display = "none";
                el_butClearNew.style.display = "";
                document.getElementById("cboBank").setAttribute("readonly", "readonly");
                document.getElementById("cboBank").value = '< '+ langdict.gl_New.toUpperCase() +' >';
                document.getElementById("txtSecretKey").setAttribute("readonly", "readonly");
                document.getElementById("txtSecretKey").value = '< '+ langdict.gl_New.toUpperCase() +' >';
            } else if (cmd == "manual") {
                el_butPrivateToken.style.display = "";
                el_butClearNew.style.display = "none";
                document.getElementById("cboBank").removeAttribute("readonly");
                document.getElementById("cboBank").value = '';
                document.getElementById("txtSecretKey").value = '';
            }
            
        }
        function markExistingWallet(box) {
            overlayBoxInnerPopup("<p class='text-center'>"+ langdict.gl_enterPrivateKey +"</p> <input id='importWKey' class='form-control s__2 text-center mt-4 mb-4' style='width:100%;' placeholder='"+ langdict.gl_PrivateKey +"' />" + "<div class='profileNewBankAction'><button id='lnkSave' class='btn btn-primary round btn-w2' onclick='importWKey()'>"+ langdict.gl_Done +"</button></div>", langdict.gl_PrivateKey, false, 260, false, "bottom");
        }
        function importWKey() {
            var keyi = document.getElementById("importWKey");
            var key = "";
            if (keyi.value == "") {
                keyi.classList.add("error");
            } else {
                keyi.classList.remove("error");
                key = keyi.value;

                loading ? loading.classList.add("visible") : void 0;
                
                head.ready(["jquery"], function () {
                    if (key != "") {
                        $.ajax({
                            type: "POST",
                            url: "/api/Site/getWallet?key=" + key,
                            data: null,
                            success: function (data) {
                                loading ? loading.classList.remove("visible") : void 0;
                                document.getElementById("cboBank").value = data;
                                document.getElementById("txtSecretKey").value = key;
                                overlayBoxInnerPopupClose();
                            }, error: function (data) {
                                loading ? loading.classList.remove("visible") : void 0;
                                ajaxErrorMulti(langdict.ge_walletAddressGetEr);
                            }
                        });
                    }
                });
                document.getElementById("cboBank").setAttribute("readonly", "readonly");
                document.getElementById("txtSecretKey").setAttribute("readonly", "readonly");
            }
        }

        function walletEdit(x, id) {
            loading ? loading.classList.add("visible") : void 0;
            var title;
            var content = "";
            var el = x;

            if (el && id != null && id.indexOf("-1") <= -1) {
                if (el.closest(".gridRow")) {
                    el.closest(".gridRow").classList.add("editing");
                } else if (el.closest(".tempTR")) {
                    el.closest(".tempTR").previousSibling.classList.add("editing");
                }
            } else {
                head.ready(["jquery"], function () {
                    $(".grid_regular:visible").find("table").addClass("editing");
                });
            }

            if (id == "accountW-1")
                title = langdict.gl_NewAccount
            else
                title = langdict.gl_EditAccount

            var popSize = 660;

            postAjax("/api/Site/accountsEdit", { id: id }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;

                let d = data;
                var error = "";
                let bodyContent = "";
                if (typeof d == "string" && d.startsWith("{")) {
                    d = JSON.parse(data);
                    if (typeof d.errors != "undefined") {
                        error = d.errors;
                    }
                    if (typeof d.content != "undefined") {
                        bodyContent = d.content;
                    }
                } else {
                    bodyContent = data;
                }

                content = "<div class='editModuleBody'><h2 class='mSleek_title'>"+ title +"</h2>" + bodyContent + "</div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='walletSave(\"" + id + "\")' class='btn btn-primary'>"+ langdict.gl_Save +"</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>"+ langdict.gl_Cancel +"</a> </div>";
                overlayBox.setup({
                    content: content,
                    width: popSize,
                    customclass: "editModule gridEdit widget-form",
                    title: title,
                    modal: true,
                    hideX: true,
                    mobileSleek: true,
                    onOpen: function () {
                        if (error != "") {
                            ajaxErrorMulti(error);
                        }
                    },
                    onClose: function () {
                        if (document.querySelector(".gridRow.editing")) {
                            document.querySelector(".gridRow.editing").classList.remove("editing");
                        }
                        if (document.querySelector("table.editing")) {
                            document.querySelector("table.editing").classList.remove("editing");
                        }
                    }
                });
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }

        function walletSave(id) {
            loading ? loading.classList.add("visible") : void 0;
            var pos = document.querySelector("table.editing tbody");

            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/accountsSave?id=" + id,
                    data: $(document.forms['frmEdit']).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;

                        /* accounts id */
                        if (id.indexOf("account") > -1 && id.indexOf("-1") > -1) {
                            id = "-1";
                        }
                        /* wallets id */
                        if (id.indexOf("wallet") > -1 && id.indexOf("-1") > -1) {
                            id = "-1";
                        }
                        /* apps id */
                        if (id.indexOf("app") > -1 && id.indexOf("-1") > -1) {
                            id = "-1";
                        }
                        /* apps id */
                        if (id.indexOf("debit") > -1 && id.indexOf("-1") > -1) {
                            id = "-1";
                        }
                        /* links id */
                        if (id.indexOf("link") > -1 && id.indexOf("-1") > -1) {
                            id = "-1";
                        }

                        if (id != null && id != -1 && id != "-1") {
                            var trOrig = document.querySelector(".gridRow.editing");
                            if (trOrig) {
                                trOrig.innerHTML = hClean(data);
                                flashRow(trOrig);
                            }
                        } else {
                            if (pos) {
                                let ch = pos.innerHTML;
                                pos.innerHTML = hClean(data + ch);
                            }
                        }

                        overlayBoxClose();
                        qTipLoad();
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }
                
        function walletRemovePre(element, id) {

            let dataName = "";
            if (element) {
                if (element.getAttribute("data-name") != null && element.getAttribute("data-name") != "") {
                    dataName = "<span class='h6 bg-lightgrey p5 px-3 borderRadius t-6 dt AlignCenter fs100 mb-3 mt--2'>" + element.getAttribute("data-name") + "</span>";
                }
            }

            let content = "<div class='editModuleBody'> <h2 class='mSleek_title'>"+ langdict.gl_removeWalletTitle +"</h2> " + dataName +" <span class='h6 mt-3 db'>"+ langdict.gl_lblText +"</span></div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='walletRemove(\"" + id + "\")' class='btn btn-danger danger'>"+ langdict.gl_Remove +"</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>"+ langdict.gl_Cancel +"</a> </div>";
            overlayBox.setup({
                content: content,
                width: 500,
                hideX: true,
                customclass: "widget-form text-center",
                modal: false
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


        function accountsEditProp() {
            var cboExchange = document.getElementById("cboExchange");
            var cboCoin = document.getElementById("cboCoin");
            let cboRecreate = x0("#cboRecreate");
            let chkReplenish = x0("#chkReplenish");
            let el_cboCoinCM = x0(".gsContextMenu[data-update='cboCoin']");
            let el_cboNetworkCM = x0(".gsContextMenu[data-update='cboNetwork']");
            let el_butImportWallet = x0("#butImportWallet");
            let isNew = false;
            if (el_butImportWallet) {
                isNew = true;
            }

            if (cboExchange) {
                let cboLockedR = x0(".cboLocked");
                if (cboLockedR) {
                    if (cboExchange.value == "1") {
                        cboLockedR.classList.remove("d-none");
                    } else {
                        cboLockedR.classList.add("d-none");
                    }
                }
                if (cboExchange.value == "5") {
                    document.getElementById("btnAddBank").classList.remove("d-none");
                } else {
                    document.getElementById("btnAddBank").classList.add("d-none");
                }
            }
            if (cboCoin) {
                var autpRepRow = document.querySelector(".autpRepRow");
                if (autpRepRow) {
                    if (cboCoin.value == "BTC" || cboCoin.value == "ETH") {
                        autpRepRow.classList.add("disabled");
                        document.getElementById("chkReplenish").value = "";
                        document.getElementById("chkReplenish").checked = false;
                    } else {
                        autpRepRow.classList.remove("disabled");
                    }
                }

                if (!isNew && cboCoin.value != "") {
                    if (el_cboCoinCM) {
                        el_cboCoinCM.classList.add("disabled");
                    }
                    if (cboCoin) {
                        cboCoin.setAttribute("readonly", "readonly");
                    }
                    if (el_cboNetworkCM) {
                        el_cboNetworkCM.classList.add("disabled");
                        x0("#cboNetwork").setAttribute("readonly", "readonly");
                    }
                }

            }
            if (cboRecreate) {
                let floatWarning = x0("#floatWarning");
                if (floatWarning) {
                    if (cboRecreate.value == "") {
                        floatWarning.classList.add("d-none");
                    } else {
                        floatWarning.classList.remove("d-none");
                    }
                }
            }
            if (chkReplenish) {
                let txtReplenishMin = x0("#txtReplenishMin");
                let txtReplenishAmount = x0("#txtReplenishAmount");
                if (chkReplenish.checked) {
                    if (txtReplenishMin) {
                        txtReplenishMin.removeAttribute("readonly");
                    }
                    if (txtReplenishAmount) {
                        txtReplenishAmount.removeAttribute("readonly");
                    }
                } else {
                    if (txtReplenishMin) {
                        txtReplenishMin.setAttribute("readonly", "readonly");
                    }
                    if (txtReplenishAmount) {
                        txtReplenishAmount.setAttribute("readonly", "readonly");
                    }
                }
            }
        }

        function getProfileBankAccounts(profileID, bankBox, callback) {
            
            var frm = document.forms['frmEdit'];
            var btnAddBank = document.getElementById("btnAddBank");
            if (btnAddBank) {
                btnAddBank.innerHTML = hClean(langdict.gh_checkingProgress);
            }
            if (bankBox == null || bankBox == undefined || bankBox == '')
                bankBox = "cboBank";

            var cboExchange = document.getElementById("cboExchange");
            if (cboExchange) {
                if (cboExchange.value == "5") {
                    document.getElementById("btnAddBank").classList.remove("d-none");
                } else {
                    document.getElementById("btnAddBank").classList.add("d-none");
                }
            }

            if (frm) {
                head.ready(["jquery"], function () {
                    $.ajax({
                        type: "POST",
                        url: "/api/Site/accountsBankAccount?id=" + profileID,
                        data: $(document.forms['frmEdit']).serialize(),
                        success: function (data) {
                            if (btnAddBank) {
                                btnAddBank.innerHTML = hClean(langdict.gl_AddNew);
                            }
                            document.getElementById(bankBox).innerHTML = hClean(data);
                            var targetCbo = document.getElementById(bankBox);
                            var txtAPIkey = document.getElementById("txtAPIkey");
                            var txtSecretKey = document.getElementById("txtSecretKey");

                            if (txtAPIkey) {
                                if (txtAPIkey.value != '' && txtSecretKey.value != '') {
                                    if (btnAddBank) {
                                        btnAddBank.removeAttribute("disabled");
                                    }
                                    if (targetCbo.options.length == 1) {
                                        if (targetCbo.options[0].value != "") {
                                            targetCbo.removeAttribute("disabled");
                                        } else {
                                            cboBank.setAttribute("disabled", "disabled");
                                        }
                                    } else if (targetCbo.options.length > 1) {
                                        targetCbo.removeAttribute("disabled");
                                    } else {
                                        targetCbo.setAttribute("disabled", "disabled");
                                    }
                                    if (btnAddBank) {
                                        btnAddBank.removeAttribute("disabled");
                                    }
                                } else {
                                    if (btnAddBank) {
                                        btnAddBank.setAttribute("disabled", "disabled");
                                    }
                                }
                            }

                            showDescriptor();
                    
                            if (callback != null) {
                                callback();
                            }
                        },
                        error: function (data) {
                            loading ? loading.classList.remove("visible") : void 0;
                            ajaxErrorMulti(data, true);

                            var targetCbo = document.getElementById(bankBox);
                            targetCbo.setAttribute("disabled", "disabled");

                            if (callback != null) {
                                callback();
                            }
                        }
                    });
                });
            }
        }


        function profileAddBank(x,profileID) {
            var OverlayBox = $(".OverlayBox");
            if (OverlayBox.length <= 0 || !OverlayBox.is(":visible")) {
                OverlayBox = $(".s2fa_box")
            }            

            var frmHTML = OverlayBox.find(".profileAddBankForm").html();
            overlayBoxInnerPopup(frmHTML + "<div class='profileNewBankAction'><button id='lnkSave' onclick='profileNewBankSave(" + profileID + ")' class='btn btn-primary round btn-w2'>"+ langdict.gl_Save +"</button></div>", NewBankAccount, false, 600 );
        }

        function profileNewBankSave(profileID) {
            var frm = document.forms['frmEdit'];
            if (frm) {

                /* take form and move it back into frm element */
                var popupLoading = "<div class='loadingAnimation no-trans popup d-block'></div>";
                var popup = document.querySelector(".OverlayBoxWrapper");
                $(popup).append(popupLoading);
                $("#frmEdit .profileAddBankFormInr").remove();
                $(".inr_pop_content .profileAddBankFormInr").detach().appendTo("#frmEdit .profileAddBankForm");

                var btn = document.getElementById("lnkSave");
                btn.setAttribute("disabled", "disabled");
                btn.textContent = langdict.gl_Saving;
                head.ready(["jquery"], function () {
                    $.ajax({
                        type: "POST",
                        url: "/api/Site/accountsWyreBank?id=" + profileID,
                        data: $(document.forms['frmEdit']).serialize(),
                        success: function (data) {
                            overlayBoxInnerPopupClose();
                            btn.removeAttribute("disabled");
                            btn.textContent = langdict.gl_Save;
                            $(".loadingAnimation.popup").remove();
                            getProfileBankAccounts(profileID)
                        },
                        error: function (data) {
                            var form = $("#frmEdit .profileAddBankForm").html();
                            $(".inr_pop_content").prepend(form);
                            //$(".inr_pop_content .profileAddBankFormInr").detach().appendTo("#frmEdit .profileAddBankForm");
                            popup.querySelector(".loadingAnimation").remove();
                            ajaxErrorMulti(data, true);

                            btn.removeAttribute("disabled");
                            btn.textContent = langdict.gl_Save;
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
                    if (eye) {
                        eye.setAttribute("data-tooltip", "<div class='qTipSmallText'>" + selected.getAttribute('data-description') + "</div>");
                    }
                    qTipLoad();
                }
            }
        }

        function confirmExport(data) {
            
            popIt('message', "success", 690, langdict.gl_WalletExport, data);
        }

        function addBitPayCard(x) {
            
            popIt('form', 'single', 450, langdict.gl_linkYourCard, {
                icon: "<svg class='icon-credit-card' style='fill:#214ee2;'><use xlink:href='/ui/public/content/icons/icons.svg#icon-credit-card'></use></svg>",
                text: langdict.gl_bitpayUrl +" <a href='https://chrome.google.com/webstore/detail/sce-card-qr-generator/kdjmkoehiambkipdblnfgdighpmlfhhk?hl=en' target='_blank'>"+ langdict.gl_ChromeExt +"</a>",
                input: [{ id: "bcCardUrl", class: "form-control AlignCenter w100 required ", placeholder: langdict.gl_pBitpayURL, fancy: true }],
                footlink: [{ name: langdict.gl_Link, onclick: "BPCardCreate()" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }],
            });

        }

        function BPCardCreate() {
            const e1 = document.getElementById("bcCardUrl");
            const url = e1 ? e1.value : void 0;
            
            executeStoreEl(document.getElementById("butAddNewDebit"));
            if (url != "") {
                executePost({
                    send: [{ action: "accountsGetBitPayCode", key: encodeURIComponent(url) }],
                    success: [{"gridEditRow": "ex__rememberbtn, debit-1, data, 660, '', "+ langdict.gl_NewDebitCard +"" }]
                });
            } else {
                e1 ? e1.classList.add("error") : void 0;
                return false;
            }
        }


        function cboAppChange() {
            var cboApp = document.getElementById("cboApp");
            var txtWalletName = document.getElementById("txtWalletName");
            var rowEarnIntr = document.querySelector(".rowEarnIntr");
            let el_cboInterest = document.getElementById("cboInterest");
            
            txtWalletName.value = cboApp.options[cboApp.selectedIndex].getAttribute("data-name");
            const transfer = cboApp.options[cboApp.selectedIndex].getAttribute("data-transfer") || "";
            if (rowEarnIntr) {
                if (transfer == "restrict") {
                    setTimeout(function () {
                        el_cboInterest.value = 0;
                    }, 100);
                    rowEarnIntr.classList.add("dn");
                } else {
                    rowEarnIntr.classList.remove("dn");
                }
            }
        }

        function cboExchangeChange() {
            var cboExchange = document.getElementById("cboExchange");
            var txtAppName = document.getElementById("txtAppName");
            txtAppName.value = cboExchange.options[cboExchange.selectedIndex].text;
        }
            

        function addAccount() {
            head.ready(["jquery"], function () {
                var accSelect = "" +
                    "<div class='newAccTypeBox'>" +
                    '   <a href="javascript:void(0)" onclick="gridEditRow(this,\'accountW-1\', 0, 660,\'\',\''+ langdict.gl_NewWallet +'\')"><svg class="icon-wallet-money"><use xlink:href="/ui/public/content/icons/icons.svg#icon-wallet-money"></use></svg>Wallet</a>' +
                    '   <a href="javascript:void(0)" onclick="gridEditRow(this, \'accountB-1\', 0, 660,\'\',\''+ langdict.gl_NewBankLink +'\')"><svg class="icon-university"><use xlink:href="/ui/public/content/icons/icons.svg#icon-university"></use></svg>Bank</a>' +
                    '   <a href="javascript:void(0)" onclick="gridEditRow(this, \'accountC-1\', 0, 660,\'\',\''+ langdict.gl_NewApp +'\')"><svg class="icon-plug"><use xlink:href="/ui/public/content/icons/icons.svg#icon-plug"></use></svg>Apps</a>' +
                    '   <a href="javascript:void(0)" onclick="gridEditRow(this, \'accountD-1\', 0, 660,\'\',\''+ langdict.gl_NewDebitCard +'\')"><svg class="icon-credit-card"><use xlink:href="/ui/public/content/icons/icons.svg#icon-credit-card"></use></svg>Debit Card</a>' +
                    "</div>";
                content = "<div class='editModuleBody widget text-center'><h2 class='mSleek_title'>" + langdict.gl_selectAccType + "</h2>" + accSelect + "</div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>" + langdict.gl_Cancel + "</a> </div>";
                overlayBox.setup({
                    content: content,
                    width: 650,
                    customclass: "editModule text-center newAccountType",
                    title: langdict.gl_selectAccType,
                    mobileSleek: true,
                    hideX: true,
                    modal: true,
                    onOpen: function () {
                        
                    },
                    onClose: function () {
                        
                    }
                });
            });
        }

        function accountsNew(type) {
            /* accounts screen popup to create a new account (QUICK) */
            postAjax("/api/Site/accountsEdit", { id: type }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;

                let d = data;
                var error = "";
                let bodyContent = "";
                if (typeof d == "string" && d.startsWith("{")) {
                    d = JSON.parse(data);
                    if (typeof d.errors != "undefined") {
                        error = d.errors;
                    }
                    if (typeof d.content != "undefined") {
                        bodyContent = d.content;
                    }
                } else {
                    bodyContent = data;
                }

                let title = langdict.gl_AddNew;
                if (type.startsWith("wallet")) {
                    title = langdict.gl_CreateNewWallet;
                } else if (type.startsWith("app")) {
                    title = langdict.gl_CreateNewApp;
                } else if (type.startsWith("debit")) {
                    title = langdict.gl_AddCard;
                }

                popIt("form", "widget-form", 660, title, {
                    content: bodyContent,
                    onopen: "accountsEditProp()",
                    footlink: [{ name: langdict.gl_Save, onclick: "accountsNewSave(\"" + type + "\", this)" }, { name: langdict.gl_Cancel, onclick: "close2fa()", class: "btn btn-danger" }]
                }, "", true);

                setTimeout(function () {
                    if (error != "") {
                        ajaxErrorMulti(error);
                    }
                }, 400);

            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });

        }

        function accountsNewSave(type, element) {
            let frm = element.closest(".editModule").querySelector("form")
            if (frm && validateForm(frm)) {
                head.ready(["jquery"], function () {
                    loading ? loading.classList.add("visible") : void 0;
                    $.ajax({
                            type: "POST",
                            url: "/api/Site/accountsSave?id=" + type,
                            data: $(".s2fa_box").find("#frmEdit").serialize(),
                            beforeSend: function () {
                            },
                            success: function (data) {
                                loading ? loading.classList.remove("visible") : void 0;
                                if (type.startsWith("wallet") || type.startsWith("app")) {
                                    let rowID = "";
                                    let rowName = "";
                                    if (typeof data == "string" && data.match(/data-rowid="(\d+)/)) {
                                        rowID = data.match(/data-rowid="(\d+)/)[1];
                                        rowName = data.match(/data-rowname="(.*?)"/g)[0].split('"')[1];
                                    }
                                    close2fa();

                                    let x = document.getElementById("cboApp");
                                    let option = document.createElement("option");
                                    option.text = rowName;
                                    option.value = rowID;
                                    x.add(option);
                                    x.value = rowID;

                                }
                            },
                            error: function (data) {
                                loading ? loading.classList.remove("visible") : void 0;
                                ajaxErrorMulti(data, true);
                            }
                        });
                });
            }
        }

        function showArchive(id, title) {
            loading ? loading.classList.add("visible") : void 0;
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/accountsGetArchiveWallets?id=" + id,
                    data: null,
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;

                        popIt("message", "", 680, langdict.gl_ArchivedWallets +"<br/><span style='text-transform: capitalize;' class='h6 bg-lightgrey p10 px-3 borderRadius t-6 mt-2 mb-4 dt AlignCenter'>" + title + "</span>", {
                            icon: "<svg class='icon-wallet-money'><use xlink:href='/ui/public/content/icons/icons.svg#icon-wallet-money'></use></svg>",
                            content: data,
                            footlink: [{ name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }]
                        }, "", false);

                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }

        head.ready(["jquery"], function () {
            $(document).ready(function () {
                if (localStorage.length > 0) {
                    if (localStorage.nw) {
                        walletEdit(this, 'accountW-1');
                        localStorage.removeItem("nw");
                    }
                    if (localStorage.search) {
                        if (localStorage.search == "2") {
                            switchTabsClick("sw_App");
                            search(2);
                        } else if (localStorage.search == "3") {
                            switchTabsClick("sw_Bank");
                            search(3);
                        } else if (localStorage.search == "4") {
                            switchTabsClick("sw_Wallet");
                            search(4);
                        } else if (localStorage.search == "5") {
                            switchTabsClick("sw_Debit");
                            search(5);
                        } else if (localStorage.search == "1") {
                            switchTabsClick("sw_Account");
                            search(1);
                        }
                        localStorage.removeItem("search");
                    } else {
                        let accTab = document.querySelector("[data-id='sw_Account']");
                        if (accTab.classList.contains("active")) {
                            search(1);
                        }
                    }
                } else {
                    let accTab = document.querySelector("[data-id='sw_Account']");
                    if (accTab.classList.contains("active")) {
                        search(1);
                    }
                }
            });
        });
    </script>
</asp:Content>
