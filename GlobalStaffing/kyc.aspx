<%@ Page Title="Compliance Manager" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="kyc.aspx.vb" Inherits="GlobalStaffing.kyc1" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
        
    <div class="container page_main clearfix">

        <div class="content_title wMod">
            <div class="fl cl">
                <h2 class="mb-3"><%: Title %></h2>
            </div>
        </div>

        <div class="bg-white borderRadius shadow-normal mb-3 fl cb w100">
            <div class="row med p25">
                <div class="col col-12 col-md-3 mb-3 dmb0">
                        <label for="exampleInputEmail1" class="muted t-6 form-label">Status:</label>
                        <asp:DropDownList ID="cboStatus" runat="server" CssClass="form-select" ClientIDMode="Static">
                            <asp:ListItem Value="0" Text ="Any" Selected="True" />
                            <asp:ListItem Value="1" Text ="Pending" />
                            <asp:ListItem Value="2" Text ="Approved" />
                            <asp:ListItem Value="3" Text ="Rejected" />
                        </asp:DropDownList>
                </div>
                <div class="col col-12 col-md-3 mb-3 dmb0">
                        <label for="exampleInputEmail1" class="muted t-6 form-label">Flagged:</label>
                        <asp:DropDownList ID="cboFlagged" runat="server" CssClass="form-select" ClientIDMode="Static">
                            <asp:ListItem Value="0" Text ="Any" Selected="True" />
                            <asp:ListItem Value="1" Text ="Transaction" />
                            <asp:ListItem Value="2" Text ="Account" />
                        </asp:DropDownList>
                </div>
                <div class="col col-6 col-md-3 col-lg-2 mb-3 dmb0">
                        <label for="exampleInputEmail1" class="muted t-6 form-label">From:</label>
                        <asp:TextBox ID="txtFrom" runat="server" CssClass="tinydatepicker-init form-control" autocomplete="off"></asp:TextBox>
                </div>
                <div class="col col-6 col-md-3 col-lg-2 mb-3 dmb0">
                        <label for="exampleInputEmail1" class="muted t-6form-label ">To:</label>
                        <asp:TextBox ID="txtTo" runat="server" CssClass="tinydatepicker-init form-control" autocomplete="off"></asp:TextBox>
                </div>
                <div class="col col-12 col-md-12 col-lg-2">
                    <div class="w100">
                        <label for="" class="dn ddbform-label ">&nbsp;</label>
                        <span class="df flex-vm mdt tdt w100">
                            <button type="button" value="Search" onclick="searchAdvanced(this);" data-advtrig="kycsearch" class="src_Adv_Trig nowrap svg btn btn-default s__3 mdt tdt dme-2 mmb-3 tmb-3 AlignCenter" data-tooltip="Additional Filters" data-ttdevice="desktop"><svg class="icon-angle-down svg-24 a_all_f_e ml--2px p-r"><use xlink:href="/ui/public/content/icons/icons.svg#icon-angle-down"></use></svg><span class="dn mdib tdib"> Advanced</span></button>
                            <button type="button" value="Search" onclick="search(1);" class="btn btn-primary btn-block mdt tdt mround tround mbtn-lg tbtn-lg mAlignCenter">Search</button>
                        </span>
                    </div>
                </div>
            </div> <!-- row end -->
            <!-- ADVANCED FILTERS SHOW WITH TOGGLE BUTTON - attribute "data-advtrig" place right after main row -->
            <div class="col-advanced w100 dbg-lightgrey dbt-lightgrey dp25 dpt15" data-adv="kycsearch">
                <div class="row med mml0 mmr0 tml0 tmr0">
<%--                    <div class="col col-12">
                        <span class="fs110 t-6 mb-3 db">Additional Filters</span>
                    </div>--%>
                    <div class="col col-6 col-md-3 col-lg-3 mb-3 dmb0">
                        <label for="exampleInputEmail1" class="muted t-6 form-label">First Name:</label>
                        <asp:TextBox ID="txtFirst" runat="server" CssClass="form-control" autocomplete="off" TextMode="SingleLine"></asp:TextBox>
                    </div>
                    <div class="col col-6 col-md-3 col-lg-3 mb-3 dmb0">
                        <label for="exampleInputEmail1" class="muted t-6 form-label">Last Name:</label>
                        <asp:TextBox ID="txtLast" runat="server" CssClass="form-control" autocomplete="off" TextMode="SingleLine"></asp:TextBox>
                    </div>                            
                </div>
            </div>
        </div>


<%--            <label for="exampleInputEmail1">View:</label>
            <asp:DropDownList ID="cboView" runat="server" CssClass="form-control" ClientIDMode="Static">
                <asp:ListItem Value="1" Text="Account" Selected="True" />
                <asp:ListItem Value="2" Text="Transaction" />
            </asp:DropDownList>--%>

        <div id="divResult" class="trans_results fl cb w100"></div>   

    </div>

    <script>
        function expandKYC(element, ID, customerID) {
            loading ? loading.classList.add("visible") : void 0;
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/kycDetails?id=" + ID + "&customerID=" + customerID,
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        var content = "<div class='editModuleBody'>" + data + "</div> </div>";
                        overlayBox.setup({
                            content: content,
                            format: "full",
                            customclass: "kyc kycView",
                            hideX: true,
                            modal: true,
                            mobileSleek: true,
                            onOpen: function () {
                                populateKYCInfo(ID);
                                assignDateFields();
                                kycLightGallery();
                            }
                        });
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data,true);
                    }
                });
            });
        }

        function kycTrackRR() {
            let rW = x0(".kycDelReject_r_w").querySelectorAll("input[type='checkbox']");
            let blockInpt = x0("#blockAccount");
            if (blockInpt) {
                blockInpt.checked = false;
                for (i = 0; i < rW.length; i++) {
                    if (rW[i].getAttribute("data-block") != null && rW[i].checked) {
                        blockInpt.checked = true;
                        break;
                    }
                }
            }
        }

        function populateKYCInfo(ID) {
            let mainTbl = x0("#kycDTrans");
            if (mainTbl) {
                let targetTR = mainTbl.querySelector("tr[data-kycid='" + ID + "']");
                if (targetTR) {
                    let c_kyci_date = targetTR.querySelector(".kyci_date") ? targetTR.querySelector(".kyci_date").innerHTML : void "";
                    let c_kyci_user = targetTR.querySelector(".kyci_user") ? targetTR.querySelector(".kyci_user").innerHTML : void "";
                    let c_kyci_company = targetTR.querySelector(".kyci_company") ? targetTR.querySelector(".kyci_company").innerHTML : void "";
                    let c_kyci_act = targetTR.querySelector(".kyci_act") ? targetTR.querySelector(".kyci_act").innerHTML : void "";
                    let c_kyci_risk = targetTR.querySelector(".kyci_risk") ? targetTR.querySelector(".kyci_risk").innerHTML : void "";
                    let c_kyci_created = targetTR.querySelector(".kyci_created") ? targetTR.querySelector(".kyci_created").innerHTML : void "";
                    let c_kyci_country = targetTR.querySelector(".kyci_country") ? targetTR.querySelector(".kyci_country").innerHTML : void "";
                    let c_kyci_status = targetTR.querySelector(".kyci_status") ? targetTR.querySelector(".kyci_status").innerHTML : void "";
                    let el_kycDetailBottom = x0(".kycDetailBottom");
                    el_kycDetailBottom.innerHTML = "<div class='p25'><div class='dt fs90'>" +
                        "<div class='dtc pr-5'>" +
                        "   <div class='fg mb-3 mb-1'>" +
                        "       <span class='nowrap'>"+ c_kyci_user +"</span>" +
                        "   </div>" +
                        "   <div class='fg mb-3 mb-1'>" +
                        "       <span class='nowrap'>"+ c_kyci_company +"</span>" +
                        "   </div>" +
                        "   <div class='fg mb-3 mb-1'>" +
                        "       <span class='nowrap'>"+ c_kyci_country +"</span>" +
                        "   </div>" +
                        "</div>" +
                        "<div class='dtc pr-5'>" +
                        "   <div class='fg mb-3>" +
                        "       <span class='nowrap'>"+ c_kyci_act +"</span>" +
                        "   </div>" +
                        "</div>" +
                        "<div class='dtc'>" +
                        "   <div class='fg mb-3 mb-1'>" +
                        "       <span class='nowrap'>Date: "+ c_kyci_date +"</span>" +
                        "   </div>" +
                        "   <div class='fg mb-3 mb-1'>" +
                        "       <span class=' nowrap'>Created: "+ c_kyci_created +"</span>" +
                        "   </div>" +
                        "</div>" +
                        "" +
                        "" +
                        "" +
                        "</div></div>"
                }
            }
        }

        function kycLightGallery() {
            
            head.load({ lgjs: "/Scripts/lightgallery/lightgallery.min.js" }, { lgjszoom: "/Scripts/lightgallery/lg-zoom.min.js" }, { lgcss: "/Scripts/lightgallery/css/lightgallery.min.css" }, function () {
                let kyclg = x0(".kyc_usr_img_w");
                if (kyclg) {
                    lightGallery(kyclg, {
                        zoom: true,
                        download: false
                    });
                    kyclg.addEventListener('onAfterOpen', function(e){
                        $(document).on('contextmenu', 'img', function () {
                            return false;
                        });
                    }, false);
                    kyclg.addEventListener('onCloseAfter', function(e){
                        $(document).unbind("contextmenu");
                    }, false);
                }

            });
        }

        function kycRules(id,element, ruleID) {
            let active = 0;
            if (element.checked) { active = 1; }
            let rPr = element.closest(".modCheckBox");
            rPr.classList.add("inlineLoad");
            //loading ? loading.classList.add("visible") : void 0;
            postAjax('/api/Site/kycRuleSave', {type:"rule", id: id, ruleID: ruleID, value: active}, function (data) {
                //loading ? loading.classList.remove("visible") : void 0;
                rPr.classList.remove("inlineLoad");
            }, function (data) {
                //loading ? loading.classList.remove("visible") : void 0;
                rPr.classList.remove("inlineLoad");
                ajaxErrorMulti(data, true);
            });
        }

        function kycRulesTglAll(element) {
            let kycRules = x0("#kyc-rules").querySelectorAll("input[type='checkbox']");
            let rSw = true;
            let colID = [];
            let colRID = [];
            if (element.classList.contains("tgoff")) {
                element.classList.remove("tgoff");
            } else {
                element.classList.add("tgoff");
                rSw = false;
            }
            kycRules.forEach(function (krcb) {
                krcb.checked = rSw;
                colID.push(krcb.getAttribute("data-id"));
                colRID.push(krcb.getAttribute("data-rid"));
            });
            let nrSW = 1;
            if (rSw == false) {
                nrSW = 0;
            }
            loading ? loading.classList.add("visible") : void 0;
             postAjax('/api/Site/kycRuleSave', {type:"rule", id: colID[0], ruleID: colRID.join(","), value: nrSW}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        } 

        function kycAlertsReview(id,element, ruleID) {
            loading ? loading.classList.add("visible") : void 0;
            postAjax('/api/Site/kycRuleSave', {type:"alert", id: id, ruleID: ruleID, value: 1}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                //alert('done')
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }

        function kycAlertsRevAll() {
            let kycAlertTgls = x0("#kyc-alerts").querySelectorAll(".kyc_alert_revbtn");
            if (kycAlertTgls.length > 0) {
                let colID = [];
                let colRID = [];

                kycAlertTgls.forEach(function (krcb) {
                    colID.push(krcb.getAttribute("data-alertid"));
                    colRID.push(krcb.getAttribute("data-alertrid"));
                });

                let obj = { 0: colID[0], 1: colRID.join(",") };
                popIt("form", "single", 500, "Mark Reviewed", {
                    text: "Are you sure you want to mark all alerts reviewed?",
                    footlink: [{ name: langdict.gl_Confirm, onclick: "kycAlertsRevAllCnfrm(popItPassObject)" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }],
                    passObject: obj
                });
            }
        }

        function kycAlertsRevAllCnfrm(obj) {
            let id = obj[0];
            let rules = obj[1];
            loading ? loading.classList.add("visible") : void 0;
            postAjax('/api/Site/kycRuleSave', {type:"alert", id: id, ruleID: rules, value: 1}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                overlayBoxClose();
                let kycAlertsTbl = x0("#kyc-alerts");
                kycAlertsTbl.style.display = "none";
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }

        function kycAlertsWList(id,element, ruleID) {
            loading ? loading.classList.add("visible") : void 0;
            postAjax('/api/Site/kycRuleSave', {type:"rule", id: id, ruleID: ruleID, value: 0}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                //alert('done')
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }

        function kycDetailReject(element) {
            let el_obwrp = x0(".OverlayBoxWrapper");
            let el_kycDetailReject_w = x0(".kycDetailReject_w");
            let el_kycDetActionSelectBtns = x0(".kycDetActionSelectBtns");
            let el_kycDet_rej_pointer = x0(".kycDet_rej_pointer");

            if (element.classList.contains("active")) {
                element.classList.remove("active");
                el_obwrp.classList.remove("kycSplit");
                el_kycDetActionSelectBtns.querySelectorAll("a").forEach(function (kycasb) { kycasb.style.display = ""; });
                el_kycDet_rej_pointer.classList.add("dn");
                el_kycDetailReject_w.classList.add("dn");
            } else {
                element.classList.add("active");
                el_obwrp.classList.add("kycSplit");
                el_kycDetActionSelectBtns.querySelectorAll("a").forEach(function (kycasb) { kycasb.style.display = "none"; });
                el_kycDet_rej_pointer.classList.remove("dn");
                el_kycDetailReject_w.classList.remove("dn");
            }
        }

        function kycDetRejScrnClose(element) {
            let el_obwrp = x0(".OverlayBoxWrapper");
            let el_kycDetailReject_w = x0(".kycDetailReject_w");
            let el_kycDetActionSelectBtns = x0(".kycDetActionSelectBtns");
            let el_kycDet_rej_pointer = x0(".kycDet_rej_pointer");
            el_obwrp.classList.remove("kycSplit");
            el_kycDetActionSelectBtns.querySelectorAll("a").forEach(function (kycasb) { kycasb.style.display = ""; kycasb.classList.remove("active"); });
            el_kycDet_rej_pointer.classList.add("dn");
            el_kycDetailReject_w.classList.add("dn");
        }

        function kycDetailsTransSearch(customerID) {
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/kycMonitorAlerts?customerID=" + customerID,
                    data: $(document.forms["frmEdit"]).serialize(),
                    success: function (data) {
                        let el_kycDetailsTrans = x0("#kycDetailsTransfers");
                        if (el_kycDetailsTrans) {
                            el_kycDetailsTrans.innerHTML = data;
                        } else {
                            el_kycDetailsTrans.innerHTML = '';
                        }
                        qTipLoad();
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data,true);
                    }
                });
            });
        } 
         
        //function rejectPrepareKYC(element, ID) {
        //    head.ready(["jquery"], function () {
        //        $.ajax({
        //            type: "POST",
        //            url: "/api/Site/kycRejectPrepare?id=" + ID,
        //            success: function (data) {
        //                var content = "<div class='editModuleBody widget ns'><h2 class='mSleek_title'>Reject KYC</h2>" + data + "</div> </div>  <div class='editModuleFooter'> <a href='javascript:void(0)' onclick='rejectKYC(this," + ID + ");' class='btn btn-primary'>Reject</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";

        //                overlayBox.setup({
        //                    content: content,
        //                    width: 600,
        //                    customclass: "editModule kycEdit widget-form",
        //                    hideX: false,
        //                    modal: true,
        //                    mobileSleek: true
        //                });
        //            },
        //            error: function (data) {
        //                loading ? loading.classList.remove("visible") : void 0;
        //                ajaxErrorMulti(data,true);
        //            }
        //        });
        //    });
        //}

        function kycReject(customerID, ID) {
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/kycSaveKYCStatus?flag=2&customerID=" + customerID + "&id=" + ID,
                    data: $(document.forms["frmEdit"]).serialize(),
                    success: function () {
                        overlayBoxClose();
                        popIt("message", "success", 400, "KYC Rejected", "KYC has been rejected successfully.");
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data,true);
                    }
                });
            });
        }

        function kycDocMark(ID, docid, mark) {
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/kycDocMark?id=" + ID + "&doc=" + docid + "&mark=" + mark ,
                    success: function () {
                        let liID = x0("#kdoc-" + ID + "-" + docid);
                        if (liID) {
                            liID.classList.remove("approved");
                            liID.classList.remove("rejected");
                            if (mark == 1) {
                                liID.classList.add("approved");
                            } else {
                                liID.classList.add("rjected");
                            }

                        }
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data,true);
                    }
                });
            });
        }

        var searchTmr;
        function search() {
            head.ready(["jquery"], function () {
                loading ? loading.classList.add("visible") : void 0;

                $.ajax({
                    type: "POST",
                    url: "/api/Site/kycSearch",
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        document.getElementById("divResult").innerHTML = data;
                        //document.getElementById("divResult").scrollIntoView({ behavior: 'smooth' });
                        qTipLoad();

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

        //function editKYC(id) {
        //    loading ? loading.classList.add("visible") : void 0;
        //    var content = "";

        //    postAjax('/api/Site/kycEdit', {id: id}, function (data) {
        //        loading ? loading.classList.remove("visible") : void 0;
        //        content = "<div class='editModuleBody widget ns'>" + data + "</div><div class='editModuleFooter widget h'> <a href='javascript:void(0)' onclick='saveKYC(this," + id + ",1);' class='btn btn-primary'>Approve</a> <a href='javascript:void(0)' onclick='saveKYC(this," + id + ",2);' class='btn btn-primary'>Reject</a> <a href='javascript:void(0)' onclick='saveKYC(0);' class='btn btn-primary'>Save</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";
        //        overlayBox.setup({
        //            content: content,
        //            width: 550,
        //            customclass: "transferFunds card text-center",
        //            mobileSleek: true,
        //            padding: "0px",
        //            modal: true,
        //            hideX: true,
        //            onOpen: function () {
        //                //qTipLoad();
        //            },
        //            onClose: function () {

        //            }
        //        });
        //    }, function (data) {
        //        loading ? loading.classList.remove("visible") : void 0;
        //        ajaxErrorMulti(data, true);
        //    });
        //}

        function showDocImage(kID, dID) {
            window.open('/kyc?action=download&kID=' + kID + '&dID=' + dID);
        }

        //function saveKYC(el, id, flag) {

        //    loading ? loading.classList.add("visible") : void 0;

        //    let reason = '';
        //    let removeAll = '';
        //    if (flag == 2) { //reject
        //        reason = prompt("Reason?");
        //        if (confirm("remove all?"))
        //               removeAll = '1'
        //    }

        //    postAjax('/api/Site/kycSave', {id: id, flag: flag, reason: reason, removeAll: removeAll}, function (data) {
        //        loading ? loading.classList.remove("visible") : void 0;
        //        alert('done')
        //    }, function (data) {
        //        loading ? loading.classList.remove("visible") : void 0;
        //        ajaxErrorMulti(data, true);
        //    });
        //}

        function kycStatus(id, element) {
            let val = element.value || "";
            loading ? loading.classList.add("visible") : void 0;
            postAjax('/api/Site/kycStatusChange', {id: id, status: val}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                //alert('done')
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }

        function kycTier(id, element) {
            let val = element.value || "";
            loading ? loading.classList.add("visible") : void 0;
            postAjax('/api/Site/kycTierChange', {id: id, tier: val}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                //alert('done')
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }

        function kycApprove(customerID, id) {
            loading ? loading.classList.add("visible") : void 0;
            postAjax('/api/Site/kycSaveKYCStatus', {customerID: customerID, id: id, flag: 1}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                overlayBoxClose();
                popIt("message", "success", 400, "KYC Approved", "KYC has been successfully approved.");
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
                });
        }

        function kycReset(customerID, id) {
            loading ? loading.classList.add("visible") : void 0;
            postAjax('/api/Site/kycSaveKYCStatus', {customerID: customerID, id: id, flag: 3}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                overlayBoxClose();
                popIt("message", "success", 400, "KYC Reset", "KYC has been reset.");
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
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

        var prm = Sys.WebForms.PageRequestManager.getInstance();
        prm.add_endRequest(function (s, e) {
            head.ready(["jquery"], function () {
                assignDateFields();
            });
        });
    </script>
</asp:Content>
