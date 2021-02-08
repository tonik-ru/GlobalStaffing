<%@ Page Title="Billing" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Billing.aspx.vb" Inherits="GlobalStaffing.Billing" %>

<%@ Register Src="~/Controls/SettingsSideMenu.ascx" TagPrefix="uc1" TagName="SettingsSideMenu" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

     <div class="container page_main clearfix">
        <div class="Settings_wrp borderRadius">
            <uc1:SettingsSideMenu runat="server" ID="SettingsSideMenu" />
    
            <div class="Settings_content borderRadius">
                <div class="switch_tabs_component side">
                    <div class="switch_tabs_content dt w100 m0 bg-white mbg-none">
                        <div id="billing" class="switch_tab_box active">
                            <h4 class="t-6 p30 m0 mdn"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Billing Information") %></h4>

                            <div class="switch_tabs w100 sub">
                                <!-- data-id variation of a sub menu > parent:sub -->
                                <a class="switch_tab active" data-id="billing:account" id="billingAccount"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Fee Account") %></a>
                                <a class="switch_tab" data-id="billing:fee" id="billingFee"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Fee Details") %></a>
                            </div>

                            <div class="switch_tabs_component sub">
                                <div id="account" class="switch_tab_box active">
                                    <a href="javascript:void(0)" class="switch_tab_sub_mobTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Fee Account") %></a>
                                    <div class="switch_tab_box_inr">
                                        <div class="billing_acc_info p30 mp0 mb-4">
                                            <div Class="form_regular mb-0 borderRadius shadow-normal p-r bbl0 bbr0 pt-4 pb-4" style=" max-width:400px; z-index:2; padding-left:0; padding-right:0;">
                                                <span class="h2 t-6 db mb-0 text-center"><asp:Label ID="lblCurrentBalance" runat="server">$500.00</asp:Label></span>
                                                <span class="db text-center"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Fee Account Balance") %></span>
                                                <asp:PlaceHolder runat="server" ID="phBalance">
                                                <hr>
                                                <table class="dt AlignCenter text-left">
                                                    <tr>
                                                        <td><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Available") %>:&nbsp;&nbsp;</td>
                                                        <td class="text-right"><b><asp:Label ID="lblAvailBalance" runat="server"></asp:Label></b></td>
                                                    </tr>
                                                    <tr>
                                                        <td><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Pending") %>:&nbsp;&nbsp;</td>
                                                        <td class="text-right"><b><asp:Label ID="lblPendingBalance" runat="server"></asp:Label></b><span data-tooltip='<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "billingPendingInfo") %>'><svg class='icon-help-circled svg-16 muted  p-r ml-1 db'><use xlink:href='/content/icons/icons.svg#icon-help-circled'></use></svg></span></td>
                                                    </tr>
                                                </table>
                                                </asp:PlaceHolder> 
                                            </div>
                                            <div Class="form_regular mt-0 borderRadius shadow-normal btl0 btr0 pt-3 pb-3 mb-4" style="max-width:400px; background:#F9FAFC;">
                                                <div class="form-row align-items-center justify-content-center">
                                                    <div class="col-auto">
                                                        <label class="form-check-label t-6" for="inlineFormInput"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Auto Replenish") %></label>
                                                    </div>
                                                    <div class="col-auto">
                                                        <asp:DropDownList ID="cboAutoReplenish" ClientIDMode="Static" runat="server" CssClass="form-control" onchange="autoRepl()">
                                                        </asp:DropDownList>
                                                    </div>
                                                 </div>
                                
                                            </div>

                                            <div class="w100 dt AlignCenter text-center" style="max-width:340px;">
                                                <p class="smaller"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.help, "billingFundInfo") %></p>
                                                <a href='javascript:void(0)' onclick='prepareReplenishSettings(this)' class='btn btn-primary btn-sm round'><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Fund Manually") %></a>
                                            </div>
                                        </div>
                                        <div Class="form_regular w100 maxw100 borderRadius shadow-normal mb-0 mp0 mshadow_n mmb-2">
                                            <div style="float:right">
                                                <button type="button" value="Download" onclick="historySelect()" class="btn btn-default btn-xxs round mt-2 mmt-0"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Download") %></button>
                                            </div>
                                            <h3 class="mb-0 mh5 mfl mmt-1 mh5"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Transaction History") %></h3>
                                        </div>
                                        <div class="grid_regular">
                                            <asp:PlaceHolder ID="phTransactions" runat="server"></asp:PlaceHolder>   
                                        </div>
                                    </div>
                                </div>

                                <div id="fee" class="switch_tab_box">
                                    <a href="javascript:void(0)" class="switch_tab_sub_mobTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Fee Details") %></a>
                                    <div class="switch_tab_box_inr">
                                        <div class="p30 mp0">
                                            <div class="grid_regular">
                                                <asp:PlaceHolder ID="phFees" runat="server"></asp:PlaceHolder>   
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            </div>
                        </div>
                    </div>
                </div>
            </div>
    
        </div>
    </div>



        <script>

            /* EXTRA DICTIONARY RESOURCES FOR SPECIFIC PAGE */
            langdict.gh_downloadTransHistory = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "downloadTransHistory") %>";
            langdict.gl_FromDate = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pFromDate") %>";
            langdict.gl_ToDate = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pToDate") %>";
            langdict.gl_transactionSuccessful = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "transactionSuccessful") %>";
            langdict.gl_accountFundShortly = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "accountFundShortly") %>";
            langdict.gl_AREnabled = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "AREnabled") %>";
            langdict.gl_ARDisabled = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "ARDisabled") %>";
            langdict.gl_AREnabledText = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "AREnabledText") %>";
            langdict.gl_ARDisabledText = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "ARDisabledText") %>";


            function historySelect() {
                popIt("form", "single", 400, langdict.gh_downloadTransHistory, {
                    input: [{ id: "historyFrom", class: "dlhistfld form-control s__2 AlignCenter req", placeholder: langdict.gl_From, labeltop: langdict.gl_FromDate + ":" }, { id: "historyTo", class: "dlhistfld form-control s__2 AlignCenter req", placeholder: langdict.gl_To, labeltop: langdict.gl_ToDate + ":" } ],
                    footlink: [{ name: langdict.gl_Download, onclick: "downloadHis()" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }],
                    onopen: "loadCal()"
                }, "", false);
            }

            function downloadHis() {
                let df = document.getElementById("historyFrom").value;
                let dt = document.getElementById("historyTo").value;
                if (df != "" && dt != "") {
                    let date = encodeURIComponent(df + "-" + dt);
                    let url = window.location.href + "?date=" + date;
                    window.open(url, '_blank');
                    overlayBoxClose();
                }
            }
            function loadCal() {
                head.load({ tinypicker: "/Scripts/tiny-date-picker.min.js" }, { tinypickercss: "/Scripts/tiny-date-picker.min.css" }, function () {
                    var dateFields = document.querySelectorAll(".dlhistfld");
                    dateFields.forEach(function (field) {
                        let mode = 'dp-below';
                        if (isMobile) {
                            mode = 'dp-modal';
                        }
                        TinyDatePicker(field, { mode: mode });
                    });
                });
            }


            function feeDetails(element, id) {
                if (!element.classList.contains("active")) {
                    loading ? loading.classList.add("visible") : void 0;
                    var content = "";

                    postAjax('/api/Site/billingGetFeeDetails', { id: id }, function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        let ph = tableCollapseRow(element, 'next');

                        let d = JSON.parse(data);
                        let secCol = "<div class='fl cn db'><label class='muted t-6 db mb-1 fs90'>Fee</label> <span class='fs120 mb-2 db'>" + d.fee + "</span></div>";

                        if (typeof d.details == "object" && d.details.length > 0) {
                            for (var i = 0; i < d.details.length; i++) {
                                secCol += "<div class='fl cn db ml-5'><label class='muted t-6 db mb-1 fs90'>" + d.details[i].Value + "</label> <span class='fs120 mb-2 db'>" + formatter(d.details[i].Value2) + "</span>" +
                                "   </div>";
                            }
                        }
                        

                        var feeDetailHTML = "<div class='bg-white borderRadius bbl0 bbr0 db w100 animated animated-fast fadeIn p20'>" +
                            "<div class='row'>" +
                            "   <div class='col col-12'>" +
                            "       <div class='fl cn db mr-5'>" +
                            "           <label class='muted t-6 db mb-1 fs90'>Sending Amount</label> <span class='fs120 mb-2 db'>" + d.fromAmount + "</span>" +
                            "       </div>" +
                            "       <div class='fl cn db mr-5'>" +
                            "           <label class='muted t-6 db mb-1 fs90'>Receiving Amount</label> <span class='fs120 mb-2 db'>" + d.toAmount + "</span>" +
                            "       </div>" +
                            secCol +
                            "   </div>" +
                        "</div>";
                        setTimeout(function () {
                            ph.innerHTML = feeDetailHTML;
                            executePost({
                                send: [{ action: "billingGetTransactionDetails", id: id }],
                                success: [{ "bFeeDetailsRender": "data," + ph.id }]
                            });
                        }, 100);
                        //debugger

                    }, function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    });
                } else {
                    tableCollapseRow(element, 'next')
                }
            }

            function bFeeDetailsRender(data, elID) {
                let p = x0("#" + elID);
                if (!p) { p = x0("." + elID);}
                if (p) {
                    p.innerHTML =  p.innerHTML + "<hr class='m0 p0'><div class='dt w100 animated animated-fast fadeIn p0 mt0 bg-white'>" + data + 
                    "</div>";
                }
            }

            function prepareReplenishSettings(el) {
                loading ? loading.classList.add("visible") : void 0;
                var content = "";

                postAjax('/api/Site/billingEditFeeReplenish', {}, function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    content = "<div class='editModuleBody widget ns'>" + data + "</div><div class='editModuleFooter widget'> <a href='javascript:void(0)' onclick='saveReplenishSettings();' class='btn btn-primary'>"+ langdict.gl_Replenish +"</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>" + langdict.gl_Cancel + "</a> </div>";
                    overlayBox.setup({
                        content: content,
                        width: 550,
                        customclass: "",
                        mobileSleek: true,
                        padding: "0px",
                        modal: true,
                        hideX: true,
                        onOpen: function () {
                            //qTipLoad();
                        },
                        onClose: function () {

                        }
                    });
                }, function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    ajaxErrorMulti(data, true);
                });
            }
            function saveReplenishSettings() {
                loading ? loading.classList.add("visible") : void 0;
                head.ready(["jquery"], function () {
                    $.ajax({
                        type: "POST",
                        url: "/api/Site/billingSaveFeeReplenish",
                        data: $(document.forms['frmEdit']).serialize(),
                        success: function (data) {
                            loading ? loading.classList.remove("visible") : void 0;
                            //window.location.reload();
                            //qTipLoad();
                            popIt("message", "success", 550, langdict.gl_transactionSuccessful, {
                                content: langdict.gl_accountFundShortly,
                                closeall: true
                            });
                        },
                        error: function (data) {
                            loading ? loading.classList.remove("visible") : void 0;
                            ajaxErrorMulti(data, true);
                        }
                    });
                });
            }

           

            function autoRepl() {
                let autoReplAm = document.getElementById("cboAutoReplenish").value;
                let sucT = langdict.gl_AREnabled;
                let sucM = langdict.gl_AREnabledText;
                if (autoReplAm == 0) {
                    sucT = langdict.gl_ARDisabled;
                    sucM = langdict.gl_ARDisabledText;
                }
                executePost({
                    send: [{ action: "billingSaveFeeReplenishAmount", feeReplenishAmount: autoReplAm }],
                    success: [{ "popIt": "message, success, 450," + sucT +"," + sucM}]
                });
            }

    </script>
</asp:Content>
