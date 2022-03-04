<%@ Page Title="Payment Schedule" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Schedule.aspx.vb" Inherits="GlobalStaffing.Schedule" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="page_top_wTabs">
        <div class="container">
            <div class="content_title wBtn">
                <h2><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Scheduled Payments") %></h2>
                <a href="javascript:void(0)" onclick="redirectStorage('/Profile/Vendor','newpayee','1')" class="btn btn-primary btn-w2 btn-glow btn-lg"><svg class="icon-add-plus"><use xlink:href="/ui/public/content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn tdn"> Add a Payee</span></a>
            </div>

            <div class="switch_tabs">
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("pay/bill"), "active", "") %>" data-id="sw_ab" href="/Pay/Bill"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Pay Bills") %></a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("schedule"), "active", "") %>" data-id="sw_ab" href="/Schedule"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Schedule") %></a>
                <a class="switch_tab <%=If(Request.Url.AbsoluteUri.ToLower.Contains("profile/vendor"), "active", "") %>" data-id="sw_profile" href="/Profile/Vendor"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Manage") %><span class="dn mdi"> <%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Payees") %></span></a>
            </div>
        </div>
    </div>

    <div class="container page_main clearfix">
        <div Class="grid_regular borderRadius shadow-normal">

            <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>
            
            <div class="missingDataMessage mis_payee" id="noSchPMsg" runat="server" visible="false">
                <img src="/ui/public/content/images/modules/missingPayees@2x.png" width="105" alt="Missing Payees" />
                <span class="messageTitle"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "No Scheduled Payments.") %></span>
<%--                <span class="messageText">To add a new scheduled payment, create an invoice and set a desired frequency of payments.</span>
                <a href='/Pay/Bill' class="btn btn-lg btn-primary round btn-glow AlignCenter">Create a new invoice</a>
                <br><br>--%>
            </div>
        </div>

        <asp:PlaceHolder ID="phRemoved" runat="server"></asp:PlaceHolder>
    </div>

    <script>
        rajaxSaveURL = "scheduleSave";
        rajaxEditURL = "scheduleEdit";
        rajaxRemoveURL = "scheduleRemove";

        /* EXTRA DICTIONARY RESOURCES FOR SPECIFIC PAGE */
        langdict.gl_NewPaymentDate = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "New Payment Date") %>";
        langdict.gl_PaymentDate = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Payment date") %>";
        langdict.gl_SheduleChanged = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Shedule changed") %>";


        function reschedulePayment(el, id) {
            popIt("form", "single", 400, langdict.gl_NewPaymentDate, {
                input: [{ id: "txtStartDate", class: "dlhistfld form-control s__2 AlignCenter req", placeholder: langdict.gl_Date, labeltop: langdict.gl_PaymentDate + ":" }],
                footlink: [{ name: langdict.gl_Reschedule, onclick: "submitReschedule(" + id + ")" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }],
                onopen: "loadCal()"
            }, "", false);

        }

        function submitReschedule(id) {
            head.ready(["jquery"], function () {
                loading ? loading.classList.add("visible") : void 0;

                $.ajax({
                    type: "POST",
                    url: "/api/Site/scheduleSave?id=t" + id,
                    data: "txtStartDate=" + document.getElementById("txtStartDate").value,
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        overlayBoxClose();
                        popIt("message", "success", 550, langdict.gl_SheduleChanged);
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }

        function loadCal() {
            head.load({ tinypicker: "/Scripts/tiny-date-picker.min.js" }, { tinypickercss: "/ui/public/css/tiny-date-picker.min.css" }, function () {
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

    </script>
</asp:Content>
