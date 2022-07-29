<%@ Page Title="Transactions" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Transactions.aspx.vb" Inherits="GlobalStaffing.Transactions" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div id="bbaSvelte-Transactions" />

    <asp:UpdatePanel ID="updTransaction" runat="server">
    <ContentTemplate>

        
        <asp:HiddenField ID="hTabActive" runat="server" />
        <asp:HiddenField ID="hWallet" runat="server" ClientIDMode="Static" />
        <asp:HiddenField ID="hAccount" runat="server" ClientIDMode="Static" />
        <asp:HiddenField ID="hAction" runat="server" EnableViewState="False" />
        <asp:HiddenField ID="hActionValue" runat="server" EnableViewState="False" />
        
        
        <asp:HiddenField ID="hTransactionID" runat="server" EnableViewState="False" />
        <asp:HiddenField ID="hInvoiceType" runat="server" EnableViewState="False" />
        
        <div class="page_top_wTabs dn-i">
            <div class="container">
                <div class="content_title wMod">
                    <div class="fl cl">
                        <h2 class="fl cl"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Transactions") %></h2>
                                <asp:PlaceHolder ID="divAccounts" runat="server"></asp:PlaceHolder>

                    </div>
<%--                     
                    <%If Me.Master.IsSuperUser Then%>
                    <span class="wModWrp"><span class="addTtl">Available:</span><b><%=availableFunds.ToString.Replace("(", "").Replace(")", "") %></b> <%If walletFunds <> "" Then %>(<%=walletFunds %>)<%end if%> <a id="lnkMissingRecords" runat="server" href="javascript:void(0)" class="btn btn-default wire" onclick="missingTransactions()"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Missing Records") %></a></span>
                    <%End if%>
--%>
                </div>
                <div class="switch_tabs w100">
                <%If String.IsNullOrEmpty(Request.QueryString("aid")) Then %>
                    <a class="switch_tab <%=If(hTabActive.Value = "Debit", "active", "")%>" data-id="sw_debit"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Credit/Debits") %></a>
                    <a class="switch_tab <%=If(hTabActive.Value = "Schedule", "active", "")%>" data-id="sw_schedule"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Scheduled") %></a>
                    <%If string.Compare(entryWallet, targetWalletAddress,True)=0 then %><a class="switch_tab <%=If(hTabActive.Value = "Financial", "active", "")%>" data-id="sw_financial"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Financial") %></a><%End If%>
                    <%If qbExists Then%><a class="switch_tab <%=If(hTabActive.Value = "QB", "active", "")%>" data-id="sw_qb"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Quickbooks") %></a><%end If%>
                <%else %>
                    <a class="switch_tab active" data-id=""><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Transactions") %></a>
                <%End If%>
                </div>
            </div>
        </div>

        <div class="container page_main clearfix dn-i">
            <div class="switch_tabs_component">

                <div class="switch_tabs_content">
                    <div id="sw_schedule" class="switch_tab_box <%=If(hTabActive.Value = "Schedule", "active", "")%>">
                        <div class="row tight scheduleBoxWrp">
                            <div class="col col-sm-4">
                                <div class="fg mb-3">
                                    <label class='form-label' for="exampleInputEmail1"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "From") %>:</label>
                                    <asp:TextBox ID="txtScheduleFromDate" runat="server" CssClass="tinydatepicker-init form-control" autocomplete="off"></asp:TextBox>
                                </div>
                            </div>
                            <div class="col col-sm-4">
                                <div class="fg mb-3">
                                    <label class='form-label' for="exampleInputEmail1"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "To") %>:</label>
                                    <asp:TextBox ID="txtScheduleToDate" runat="server" CssClass="tinydatepicker-init form-control" autocomplete="off"></asp:TextBox>
                                </div>
                            </div>
                            <div class="col col-sm-4">
                                <div class="fg mb-3">
                                    <label class='form-label' for="exampleInputEmail1"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Recipient") %>:</label>
                                    <asp:DropDownList ID="choScheduleProfile" runat="server" class="form-select"></asp:DropDownList>
                                </div>
                            </div>
                        </div>

                        <button type="button" value="Search" onclick="search(1);" class="btn btn-primary btn-w2 btn-lg btn-glow trans_acBtn mw100"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Search") %></button>
                        <div id="divResultScheduled" class="trans_results"></div>
                    </div>

                    <div id="sw_qb" class="switch_tab_box <%=If(hTabActive.Value = "QB", "active", "")%>">
                        <div class="row tight scheduleBoxWrp">
                            <div class="col col-sm-3">
                                <div class="fg mb-3">
                                    <label class='form-label' for="exampleInputEmail1"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Status") %>:</label>
                                    <asp:DropDownList ID="cboQBStatus" runat="server" CssClass="form-select" ClientIDMode="Static"></asp:DropDownList>
                                </div>
                            </div>
                        </div>

                        <button type="button" value="Search" onclick="search(3);" class="btn btn-primary btn-w2 btn-lg btn-glow trans_acBtn mw100"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Search") %></button>
                        <div id="divResultQB" class="trans_results"></div>
                    </div>

                    <div id="sw_financial" class="switch_tab_box <%=If(hTabActive.Value = "Financial", "active", "")%>">

                        <div class="bg-white borderRadius shadow-normal mb-3 fl cb w100">
                            <div class="row med p25">
                                <div class="col col-12 col-md-3 mb-3 dmb0">
                                    <label for="txtFfromDate" class="muted t-6 form-label"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "From") %>:</label>
                                    <asp:TextBox ID="txtFfromDate" runat="server" CssClass="tinydatepicker-init form-control" autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                </div>
                                <div class="col col-12 col-md-3 mb-3 dmb0">
                                    <label for="txtFtoDate" class="muted t-6 form-label"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "To") %>:</label>
                                    <asp:TextBox ID="txtFtoDate" runat="server" CssClass="tinydatepicker-init form-control" autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                </div>
                                <div class="col col-12 col-md-4 mb-3 dmb0">
                                    <label for="" class="muted t-6 db form-label"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Monthly") %>:</label>
                                    <div class="modCheckBox mt-1_5">
                                        <input type="checkbox" ID="chkMonthly" checked name="chkMonthly" />
                                        <label class='form-label' for="chkMonthly"></label>
                                    </div>
                                </div>
                                <div class="col col-12 col-md-12 col-lg-2">
                                    <div class="w100">
                                        <label for="" class="dn ddb form-label">&nbsp;</label>
                                        <span class="df flex-vm mdt tdt w100 d-grid gap-2">
                                            <button type="button" value="Search" onclick="search(4);" class="btn btn-primary btn-block mdt tdt mround tround mbtn-lg tbtn-lg"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Search") %></button>
                                        </span>
                                    </div>
                                </div>
                            </div>
                        </div>
                        <div id="divResultFinancial" class="trans_results"></div>
                    </div>

                    <div id="sw_debit" class="switch_tab_box <%=If(hTabActive.Value = "Debit", "active", "")%>">
                        <div class="row tight scheduleBoxWrp">
                            <div class="col col-sm-3">
                                <div class="fg mb-3">
                                    <label class='form-label' for="exampleInputEmail1"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Type") %>:</label>
                                    <asp:DropDownList ID="cboType" runat="server" CssClass="form-select" ClientIDMode="Static"></asp:DropDownList>
                                </div>
                            </div>
                            <% if isMobile Then%>
                            <div class="row">
                            <%End if %>
                            <div class="col col-sm-3">
                                <div class="fg mb-3">
                                    <label class='form-label' for="txtFromDate"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "From") %>:</label>
                                    <asp:TextBox ID="txtFromDate" runat="server" CssClass="tinydatepicker-init form-control" autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                </div>
                            </div>
                            <div class="col col-sm-3">
                                <div class="fg mb-3">
                                    <label class='form-label' for="txtToDate"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "To") %>:</label>
                                    <asp:TextBox ID="txtToDate" runat="server" CssClass="tinydatepicker-init form-control" autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                </div>
                            </div>
                            <% if isMobile Then%>
                            </div>
                            <%End if %>

                            <% if isMobile = False Then%>
                            <div class="col col-sm-3">
                                <div class="fg mb-3">
                                    <label class='form-label' for="txtID"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "ID") %>:</label>
                                    <asp:TextBox ID="txtID" runat="server" CssClass="form-control" autocomplete="off" TextMode="Number" ClientIDMode="Static"></asp:TextBox>
                                </div>
                            </div>
                            <%End if %>
                        </div>
                        
                        <div class="row tight scheduleBoxWrp" id="trans_advtfilters1">
                            <% if isMobile Then%>
                            <div class="col col-sm-3">
                                <div class="fg mb-3">
                                    <label class='form-label' for="exampleInputEmail1"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "ID") %>:</label>
                                    <asp:TextBox ID="txtIDMobile" runat="server" CssClass="form-control" autocomplete="off" TextMode="Number" ClientIDMode="Static"></asp:TextBox>
                                </div>
                            </div>
                            <%End if %>
                            <div class="col col-sm-3">
                                <div class="fg mb-3">
                                    <label class='form-label' for="exampleInputEmail1"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Vendor") %>:</label>
                                    <asp:DropDownList ID="cboProfile" runat="server" CssClass="form-select"  ClientIDMode="Static"></asp:DropDownList>
                                </div>
                            </div>
                            <div class="col col-sm-3">
                                <div class="fg mb-3">
                                    <label class='form-label' for="exampleInputEmail1"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Status") %>:</label>
                                    <asp:DropDownList ID="cboStatus" runat="server" CssClass="form-select"  ClientIDMode="Static"></asp:DropDownList>
                                </div>
                            </div>
                            <div class="col col-sm-3">
                                <div class="fg mb-3">
                                    <label class='form-label' for="exampleInputEmail1"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Invoice") %>:</label>
                                    <asp:DropDownList ID="cboInvoice" runat="server" CssClass="form-select"  ClientIDMode="Static"></asp:DropDownList>
                                </div>
                            </div>
                        </div>
                        <% if isMobile Then%>
                        <a href="javascript:void(0)" class="btn round btn-sm btn-default AlignCenter s__2 trans_toggleAdvFilters mb-3 mt-1" onclick="toggleActive(this, 'trans_advtfilters1')"> <svg class='icon-plus svg-20'><use xlink:href='/ui/public/content/icons/icons.svg#icon-plus'></use></svg> Advanced Filters</a>
                        <%End if %>

                        <button type="button" value="Search" onclick="search(2);" class="btn btn-primary btn-w2 btn-lg btn-glow trans_acBtn mw100"><%= GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Search") %></button>
                        <div id="divResultDebit" class="trans_results"></div>    
                    </div>
                </div>
            </div>
        </div>

    </ContentTemplate>
    </asp:UpdatePanel>

    <div id="divResult">
    </div>          

    <script>

        /* EXTRA DICTIONARY RESOURCES FOR SPECIFIC PAGE */
        langdict.gh_allowMinutesToProcess = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "allowMinutesToProcess") %>";
        langdict.gl_EnterInvoiceID = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Enter Invoice ID") %>";
        langdict.gh_InvoiceSubmitOK = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "InvoiceSubmitOK") %>";
        langdict.ge_MissingRecords = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Err, "Missing Records") %>";



        var loading = document.querySelector(".loadingAnimation");

        function download(type) {
            let wAddress = "";
            let el_hWallet = document.getElementById("hWallet");
            if (el_hWallet && el_hWallet.value != "") {
                wAddress = el_hWallet.value;
            }
            window.open('/Transactions?action=download&type=' + encodeURI(type)
                + '&cboType=' + encodeURI(document.getElementById('cboType').value)
                + '&txtFromDate=' + encodeURI(document.getElementById('txtFromDate').value)
                + '&txtToDate=' + encodeURI(document.getElementById('txtToDate').value)
                + '&txtID=' + encodeURI(document.getElementById('txtID').value)
                + '&cboProfile=' + encodeURI(document.getElementById('cboProfile').value)
                + '&cboStatus=' + encodeURI(document.getElementById('cboStatus').value)
                + '&cboInvoice=' + encodeURI(document.getElementById('cboInvoice').value)
                + '&w=' + wAddress
            );

        }

        function transStatusReset(id) {
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url:"/api/Site/transactionsResetInvoiceID?tID=" + id,
                    success: function (data) {
                        overlayBoxClose();
                        search(2);
                    },
                    error: function (data) {
                        overlayBoxClose();
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data,true);
                    }
                });
            });
        }

        function transSwitchAcc(x) {
            let acc = x.dataset.address;
            window.location.href = "/Transactions?w=" + acc;
        }

        function transStatusCancel(id, ticketid) {
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/transactionsCancelInvoiceID?id=" + id + "&ticketID=" + ticketid,
                    success: function (data) {

                        let ob = x0(".OverlayBox");
                        if (ob) {
                            overlayBoxClose();
                        }

                        var content = "<div class='editModuleBody'><span class='h6 mt-3 db'>"+ langdict.gh_allowMinutesToProcess +"</span></div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>"+ langdict.gl_Close +"</a> </div>";
                        overlayBox.setup({
                            content: content,
                            width: 500,
                            customclass: "editModule text-center",
                            title: langdict.gl_TransactionCancelled,
                            hideX: true,
                            modal: false
                        });
                    },
                    error: function (data) {
                        overlayBoxClose();
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data,true);
                    }
                });
            });
        }

        function transFinOpenDet(element) {
            let pID = element.getAttribute("data-pid") || "";
            let aID = element.getAttribute("data-aid") || "";
            let el_txtFfromDate = x0("#txtFfromDate");
            let el_txtFtoDate = x0("#txtFtoDate");
            let el_txtFromDate = x0("#txtFromDate");
            let el_txtToDate = x0("#txtToDate");
            let el_cboProfile = x0("#cboProfile");

            if (aID != "") {
                let rajaxEditURL = "recipientsEdit";
                let rajaxRemoveURL = "recipientsRemove";
                postAjax("/api/Site/" + rajaxEditURL, { id: aID}, function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    content = "<div class='editModuleBody'><h2 class='mSleek_title'>" + langdict.gl_Edit  + "</h2>" + data + "</div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='transFinRecSave(\'"+ aID +"\')' class='btn btn-primary'>" + langdict.gl_Save + "</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>" + langdict.gl_Cancel +"</a> </div>";
                    overlayBox.setup({
                        content: content,
                        width: 800,
                        customclass: "editModule gridEdit widget-form",
                        modal: true,
                        hideX: true,
                        mobileSleek: true,
                        onOpen: function () {
                        },
                        onClose: function () {
                        }
                    });
                }, function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    ajaxErrorMulti(data, true);
                });

                return;
            }

            switchTabsClick("sw_debit");

            el_txtFromDate.value = el_txtFfromDate.value;
            el_txtToDate.value = el_txtFtoDate.value;
            selectOptionByValue(el_cboProfile, pID);
            search(2);
        }

        function transFinRecSave(aID) {
            if (validateForm($(document.forms['frmEdit'])[0])) {
                head.ready(["jquery"], function () {
                    $.ajax({
                        type: "POST",
                        url: "/api/Site/recipientsSave?id='"+ aID +"'",
                        data:  $(document.forms['frmEdit']).serialize(),
                        success: function (data) {
                            loading ? loading.classList.remove("visible") : void 0;
                            overlayBoxClose(true);
                            quickConfirm(langdict.gl_EditSuccessful);
                        },
                        error: function (data) {
                            loading ? loading.classList.remove("visible") : void 0;
                            ajaxErrorMulti(data, true);
                        }
                    });
                });
            }

        }

        function missingTransactions() {
            loading ? loading.classList.add("visible") : void 0;
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/transactionsMissingTransactions",
                    data: {},
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;

                        var content = "<div class='editModuleBody'><h2 class='mSleek_title'>Missing Transactions</h2><form id='frmEdit' name='frmEdit' autocomplete='off'>" + data + "</form></div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='gridEditSave(this, 0, null, \"transactionsMapMissingTransactions\")' class='btn btn-primary'>"+ langdict.gl_Save +"</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>"+ langdict.gl_Cancel +"</a> </div>"; 
                        overlayBox.setup({
                            modal: true,
                            content: content,
                            width: 1000,
                            customclass: "editModule gridEdit widget-form",
                            title: langdict.ge_MissingRecords,
                            hideX: true,
                            onOpen: function () {
                                qTipLoad();
                                document.querySelector(".OverlayBox").click()
                            },
                            onClose: function () {
                                //if (cEl && cEl != null) {
                                //    cEl.closest(".gridRow").classList.remove("editing");
                                //}
                            }
                        });                       
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        var errorBox = document.querySelector(".divError");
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
                        var contentEr = "<div class='alert alert-danger alert-dismissible fade show' role='alert'>" + text + "<button type='button' class='btn-close' data-dismiss='alert' aria-label='Close'></button></div>";
                        $(errorBox).prepend(contentEr)
                        //overlayBox.setsize();
                        }
                    }
                });
            });
            return false
        }

        function showInvoice(type, id, amount, transactionID, x) {
            loading ? loading.classList.add("visible") : void 0;
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/transactionsRenderInvoice",
                    data: { type : type, id : id },
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        var cEl = x;
                        if (cEl != null) {
                            cEl.closest(".gridRow").classList.add("editing");
                        }
                        var content = "<div class='editModuleBody'><form id='frmEdit' name='frmEdit' autocomplete='off'><input type='hidden' id='hTransaction' name='hTransaction' value='" + transactionID + "'/><input type='hidden' id='hamount' name='hamount' value='" + amount + "'/><input type='hidden' id='htype' name='htype' value='" + type + "'/>" + data + "</form></div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>"+ langdict.gl_Cancel +"</a> </div>"; 
                        overlayBox.setup({
                            content: content,
                            width: 1000,
                            mobileSleek: true,
                            hideX: true,
                            customclass: "editModule invoicePopup",
                            onClose: function () {
                                if (cEl != null) {
                                    cEl.closest(".gridRow").classList.remove("editing");
                                }
                            }
                        });                       
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
            return false
        }

        var searchTmr;
        function search(type,manualSearch=1) {
            head.ready(["jquery"], function () {
                loading ? loading.classList.add("visible") : void 0;

                $.ajax({
                    type: "POST",
                    url: "/api/Site/transactionsSearch?type=" + type + '&manualSearch=' + manualSearch,
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        if (type == 1) {
                            document.getElementById("divResultScheduled").innerHTML = hClean(data);
                            document.getElementById("divResultScheduled").scrollIntoView({ behavior: 'smooth' });
                        } else if (type == 2) {
                            document.getElementById("divResultDebit").innerHTML = hClean(data);
                            document.getElementById("divResultDebit").scrollIntoView({ behavior: 'smooth' });
                        } else if (type == 3) {
                            document.getElementById("divResultQB").innerHTML = hClean(data);
                            document.getElementById("divResultQB").scrollIntoView({ behavior: 'smooth' });
                        } else if (type == 4) {
                            document.getElementById("divResultFinancial").innerHTML = hClean(data);
                            document.getElementById("divResultFinancial").scrollIntoView({ behavior: 'smooth' });
                        }

                        qTipLoad();
                        if (isMobile) {
                            appendPendingStatus();
                        }
                        clearTimeout(searchTmr);
                        searchTmr = setTimeout(function () {
                            //search(type, 0)
                            //refreshTransactions();
                        }, 30000);
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }

        var dbChecked = 0;
        function trackDBCheckbox(checkbox) {
            let cb = checkbox;
            let dbFloatHdr = x0(".trans_db_floatHdr");
            let dbCkhCntr = x0("#dbCkhCntr");
            dbChecked = x(".trans_db_check:checked").length;

            if (dbChecked > 0) {
                dbFloatHdr.classList.remove("d-none");
                if (dbCkhCntr) {
                    let s = "";
                    if (dbChecked > 1) { s = "s"; }
                    dbCkhCntr.innerText = dbChecked + " " + langdict.gl_Item.toLowerCase() + s + " " + langdict.gl_Selected.toLowerCase();
                }
                window.addEventListener('scroll', dbBoxScrolling, false);
            } else {
                dbFloatHdr.classList.add("d-none");
                window.removeEventListener('scroll', dbBoxScrolling, false);
            }
        }

        function dbBoxScrolling() {
            let dbTblHdr = x0(".trans_resultsHead");
            let dbFloatHdr = x0(".trans_db_floatHdr");
            let ebTopN = 0;
            if (dbFloatHdr) {
                ebTopN = getElementOffset(dbTblHdr).top;
                if (window.pageYOffset < ebTopN) {
                    dbFloatHdr.classList.remove("floating");
                    dbFloatHdr.style.width = "";
                } else {
                    dbFloatHdr.classList.add("floating");
                    dbFloatHdr.style.width = dbTblHdr.clientWidth + "px";
                }
            }
        }

        function approveSync(id) {
            $.ajax({
                type: "POST",
                url: "/api/Site/transactionsSaveQBStatus",
                data: "status=1&ids=" + id,
                success: function (data) {
                    search(3);
                },
                error: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    ajaxErrorMulti(data, true);
                }
            });
        }

        function dbListApprove(type, status) {
            if (type == "list") {
                let rowIDs = [];
                /*let status = 1; // approve;
                None = -1
                Pending = 0
                Approved = 1
                Synced = 2*/
                x(".trans_db_check:checked").forEach(function (tr) {
                    rowIDs.push(tr.getAttribute("value"));
                });

                $.ajax({
                    type: "POST",
                    url: "/api/Site/transactionsSaveQBStatus",
                    data: "status="+ status +"&ids=" + rowIDs.join(","),
                    success: function (data) {
                        search(3);
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            }
        }

        function refreshTransactions() {
            let table = x0("#transactionsView");
            if (table) {
                let rowIDs = [];
                table.querySelectorAll("tr[data-id]").forEach(function (tr) {
                    rowIDs.push(tr.getAttribute("data-id"));
                });
                if (rowIDs.length > 0) {
                    $.ajax({
                        type: "POST",
                        url: "/api/Site/transactionsTransactionState",
                        data: "ids=" + rowIDs.join(","),
                        success: function (data) {
                            if (data.length > 0) {
                                let loadLine = x0(".progress-line");
                                loadLine.style.display = "flex";
                                for (let i = 0; i < data.length; i++) {
                                    let tid = data[i].ID || "";
                                    let tv1 = data[i].Value || "";
                                    let tv2 = data[i].Value2 || "";
                                    if (tid != "") {
                                        let trow = table.querySelector("tr[data-id='" + tid + "']");
                                        if (trow) {
                                            let tstat = trow.querySelector(".tStatus");
                                            if (tstat) {
                                                tstat.innerHTML = hClean(tv2);
                                            }
                                        }
                                    }
                                }
                                setTimeout(function () {
                                    loadLine.style.display = "none";
                                }, 2000);
                            }
                            clearTimeout(searchTmr);
                            searchTmr = setTimeout(function () {
                                //search(type, 0)
                                refreshTransactions();
                            }, 30000);
                        },
                        error: function (data) {
                            loading ? loading.classList.remove("visible") : void 0;

                            clearTimeout(searchTmr);
                            searchTmr = setTimeout(function () {
                                //search(type, 0)
                                refreshTransactions();
                            }, 30000);

                            ajaxErrorMulti(data, true);
                        }
                    });
                }
            }
        }

        function popupSaveInvoice() {
            loading ? loading.classList.add("visible") : void 0;
            var cRow = document.querySelector(".gridRow.editing");
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/transactionsSaveInvoice",
                    data:  $(document.forms['frmEdit']).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        overlayBoxClose();
                        if (cRow) {
                            cRow.scrollIntoView({ behavior: 'smooth' });
                            cRow.classList.add("invoiceEditing");
                        }
                        setTimeout(function () { flashRow(cRow); }, 500);
                        setTimeout(function () { cRow.classList.remove("invoiceEditing"); }, 2500);
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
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
                        var contentEr = "<div class='alert alert-danger alert-dismissible fade show' role='alert'>" + text + "<button type='button' class='btn-close' data-dismiss='alert' aria-label='Close'></button></div>";
                        $(errorBox).prepend(contentEr)
                        overlayBox.setsize();
                    }
                    }
                });
            });
            return false
        }


        function editNote(note, id, x) {
            var prevNote = "";
            prevNote = x.closest("tr").querySelector(".tdTransNote").innerHTML;
            document.getElementById("<%=hTransactionID.ClientID %>").value = id;
            //document.getElementById("txtNote").value = prevNote;

             popIt('form', 'single', 450, langdict.gl_addNote, {
                 input: [{ id: "txtNote", class: "form-control AlignCenter w100 required ", placeholder: langdict.gl_Note, fancy: true, value: prevNote }],
                 footlink: [{ name: langdict.gl_Add, onclick: "saveNote()" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }],
            });

            if (x != null && x) {
                x.closest(".gridRow").classList.add("editing");
            }

            $('#divNote').on('hidden.bs.modal', function () {
                if (x != null && x) {
                    x.closest(".gridRow").classList.remove("editing");
                }
            });
        }
        function saveNote(type) {
            var newNote = document.getElementById("txtNote").value;
            document.getElementById("<%=hActionValue.ClientID %>").value = newNote;

            var cEl = x0(".gridRow.editing");
            if (cEl) {
                cEl.classList.add("noteEditing");
                cEl.querySelector(".tdTransNote").innerHTML = hClean(newNote);
            }

            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/transactionsSavenote",
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        overlayBoxClose();
                        if (cEl) {
                            cEl.scrollIntoView({ behavior: 'smooth' });
                            setTimeout(function () { flashRow(cEl); }, 500);
                            setTimeout(function () { cEl.classList.remove("noteEditing"); }, 2500);
                        }
                    },
                    error: function (data) {
                        ajaxErrorMulti(data, true)
                    }
                });
            });
        }

        function transferStatus(transferID, id, el) {
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/transactionsTransferStatus",
                    data: {transferID: transferID, id: id},
                    success: function (data) {
                        window.open(data);
                    },
                    error: function (data) {
                        ajaxErrorMulti(data, true)
                    }
                });
            });
        }

        function assignDateFields() {
            var dateFields = document.querySelectorAll(".tinydatepicker-init");
            dateFields.forEach(function (field) {
                let mode = 'dp-below';
                if (isMobile) {
                    mode = 'dp-modal';
                }
                TinyDatePicker(field, { mode: mode });
            });
        }

        head.load({ tinypicker: "/Scripts/tiny-date-picker.min.js" }, { tinypickercss: "/ui/public/css/tiny-date-picker.min.css" }, function () {
            assignDateFields();
        });

        /* temp REMOVE AFTER DONE WITH TASK */
        //setTimeout(function () {
        //    x0("#txtFfromDate").value = "1/1/2020";
        //    x0("#chkMonthly").checked = true
        //    search(4);
        //}, 300);

        var prm = Sys.WebForms.PageRequestManager.getInstance();
        prm.add_endRequest(function (s, e) {
            head.ready(["jquery"], function () {
                assignDateFields();
            });
        });
    </script>



<%--    <div id="divNote" class="modal fade" tabindex="-1" role="dialog" aria-labelledby="noteModalCenterTitle" aria-hidden="true">
      <div class="modal-dialog modal-dialog-centered" role="document">
        <div class="modal-content">
          <div class="modal-header">
            <h5 class="modal-title" id="noteModalCenterTitle">Note</h5>
            <button type="button" class="close" data-dismiss="modal" aria-label="Close">
              <span aria-hidden="true">&times;</span>
            </button>
          </div>
          <div class="modal-body">
              <textarea cols="50" rows="3" id="txtNote" class="form-control" placeholder='Note...'></textarea>
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-secondary" data-dismiss="modal">Cancel</button>
            <button type="button" class="btn btn-primary" onclick="saveNote()" data-dismiss="modal">Save changes</button>
          </div>
        </div>
      </div>
    </div>--%>


    <script>
        function openModal(x) {
            head.ready(["jquery"], function () {
                switch (x) {
                    case "invoice":
                        $('#divInvoice').modal();
                        break;
                    case "note":
                        $('#divNote').modal();
                        break;
                }
            });
        }

        document.addEventListener("DOMContentLoaded", function (event) {
            localStorage.getItem("switchTabsClick") == "sw_debit" ? search(2): "";
         });

    </script>
</asp:Content>
