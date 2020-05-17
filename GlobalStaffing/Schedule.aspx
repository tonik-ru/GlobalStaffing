<%@ Page Title="Payment Schedule" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Schedule.aspx.vb" Inherits="GlobalStaffing.Schedule" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container page_main clearfix">
        <div Class="grid_regular borderRadius shadow-normal">
            <h2><%: Title %></h2>

            <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>
            
            <div class="missingDataMessage mis_payee" id="noSchPMsg" runat="server" visible="false">
                <img src="/Content/images/modules/missingPayees@2x.png" width="105" alt="Missing Payees" />
                <span class="messageTitle">Create Scheduled Payments.</span>
                <span class="messageText">To add a new scheduled payment, create an invoice and set a desired frequency of payments.</span>
                <a href='/Pay/Bill' class="btn btn-lg btn-primary round btn-glow AlignCenter">Create a new invoice</a>
                <br><br>
            </div>
        </div>
    </div>

    <script>
        rajaxSaveURL = "scheduleSave";
        rajaxEditURL = "scheduleEdit";
        rajaxRemoveURL = "scheduleRemove";

        function reschedulePayment(el, id) {
            popIt("form", "single", 400, "New Payment Date", {
                input: [{ id: "txtStartDate", class: "dlhistfld form-control fancy AlignCenter req", placeholder: "Date", labeltop: "Payment Date:" }],
                footlink: [{ name: "Reschedule", onclick: "submitReschedule(" + id + ")" }, { name: "Cancel", onclick: "overlayBoxClose()", class: "btn btn-danger" }],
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
                        popIt("message", "success", 550, "Shedule was changed");
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }

        function loadCal() {
            head.load({ tinypicker: "/Scripts/tiny-date-picker.min.js" }, { tinypickercss: "/Scripts/tiny-date-picker.min.css" }, function () {
                var dateFields = document.querySelectorAll(".dlhistfld");
                dateFields.forEach(function (field) {
                    TinyDatePicker(field, { mode: 'dp-modal' });
                });
            });
        }

    </script>
</asp:Content>
