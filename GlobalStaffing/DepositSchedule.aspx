<%@ Page Title="Recurring Deposits" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="DepositSchedule.aspx.vb" Inherits="GlobalStaffing.DepositSchedule" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <asp:UpdatePanel ID="updTransaction" runat="server">
    <ContentTemplate>

        <asp:HiddenField ID="hTabActive" runat="server" />

         <div class="page_top_wTabs">
            <div class="container">
                <div class="content_title wBtn">
                    <h2><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Recurring Deposits") %></h2>
                </div>
                <div class="switch_tabs w100">
                    <a class="switch_tab <%=If(hTabActive.Value = "Transfers", "active", "")%>" data-id="sw_Transfers" href="javascript:void(search(2))"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Activity") %></a>
                    <a class="switch_tab <%=If(hTabActive.Value = "Deposits", "active", "")%>" data-id="sw_Deposits" href="javascript:void(search(1))"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Deposits") %></a>
                </div>
            </div>
        </div>

        <div class="container page_main clearfix">
            <div class="switch_tabs_component">
                <div class="switch_tabs_content">
                    <div id="sw_Deposits" class="switch_tab_box <%=If(hTabActive.Value = "Deposits", "active", "")%>">
                        <div class="grid_regular borderRadius shadow-normal">
                            <div class="title-withbtn">
                                <h2><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Deposits") %></h2>
                                <a href="javascript:void(0)" id="butAddNewDeposit" onclick="gridEditRow(this, '-1', 0, 600, '', '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Deposit") %>');" data-title="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Deposit") %>" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn"><svg class="icon-add-plus"><use xlink:href="/Content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Deposit") %></span></a>
                            </div>
                            <div class="recSearchWrp">
                                <span data-icon="<svg class='icon-search-find'><use xlink:href='/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/content/icons/icons.svg#icon-search-find"></use></svg></span>
                                <input type="text" id="recSearch" class="recSearch form-control" onkeyup="searchTable()" onpaste="searchTable()" placeholder="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pSearchDeposit") %>" autocomplete="off">
                            </div>
                            <div id="divResultDeposits" class="trans_results wSearch"></div>
                        </div>
                    </div>

                    <div id="sw_Transfers" class="switch_tab_box <%=If(hTabActive.Value = "Transfers", "active", "")%>">
                         <div class="row tight scheduleBoxWrp">
                            <div class="col col-sm-4">
                                <div class="form-group">
                                    <label for="exampleInputEmail1"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "From") %>:</label>
                                    <asp:TextBox ID="txtTransferFromDate" runat="server" CssClass="tinydatepicker-init form-control" autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                </div>
                            </div>
                            <div class="col col-sm-4">
                                <div class="form-group">
                                    <label for="exampleInputEmail1"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "To") %>:</label>
                                    <asp:TextBox ID="txtTransferToDate" runat="server" CssClass="tinydatepicker-init form-control" autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                </div>
                            </div>
                        </div>
                        <button type="button" value="Search" onclick="search(2);" class="btn btn-primary round btn-lg btn-glow trans_acBtn"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Search") %></button>

                        <div id="divResultTransfers" class="trans_results"></div>
                    </div>
                </div>
        </div>
        </div>
    </ContentTemplate>
    </asp:UpdatePanel>

        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>   

    <script type="text/javascript">
        rajaxSaveURL = "depositScheduleSave";
        rajaxEditURL = "depositScheduleEdit";
        rajaxRemoveURL = "depositScheduleRemove";

        /* EXTRA DICTIONARY RESOURCES FOR SPECIFIC PAGE */
        langdict.gl_transactionSuccessful = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "transactionSuccessful") %>";
        langdict.gl_accountFundShortly = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "accountFundShortly") %>";

        function search(type) {
            head.ready(["jquery"], function () {
                loading ? loading.classList.add("visible") : void 0;

                $.ajax({
                    type: "POST",
                    url: "/api/Site/depositScheduleSearch?type=" + type,
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        if (type == 1) {
                            document.getElementById("divResultDeposits").innerHTML = data;
                            //document.getElementById("divResultDeposits").scrollIntoView({ behavior: 'smooth' });
                            let oBtn = x0(".content_title a");
                            if (oBtn) {
                                oBtn.parentNode.removeChild(oBtn);
                            }
                            actionBtn = document.getElementById("butAddNewDeposit").cloneNode(true);
                            x0(".content_title").appendChild(actionBtn);
                        } else if (type == 2) {
                            let oBtn = x0(".content_title a");
                            if (oBtn) {
                                oBtn.parentNode.removeChild(oBtn);
                            }
                            document.getElementById("divResultTransfers").innerHTML = data;
                            //document.getElementById("divResultTransfers").scrollIntoView({ behavior: 'smooth' });
                        }
                        qTipLoad();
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
                        var contentEr = "<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>"+ langdict.ge_Oops +"</strong><br>" + text + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>";
                        $(errorBox).prepend(contentEr)
                    }
                    }
                });
            });
        }
        document.addEventListener("DOMContentLoaded", function (event) {
            <%Select Case hTabActive.Value
                Case "Deposits"%>
                    search(1)
            <%  Case "Transfers"%>    
                    search(2)
            <%End Select%>
         });

       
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

        function download() {
            window.open('/DepositSchedule?action=download');
        }

        function scheduleDepSet() {
            var cboFrom = document.getElementById("cboFrom");
            var cboPlaid = document.getElementById("cboPlaid");

            if (cboFrom.selectedOptions[0]) {
                var aID = cboFrom.selectedOptions[0].getAttribute("data-id");
                if (aID != "3" && aID != "2") {
                    cboPlaid.setAttribute("disabled", "disabled");
                } else {
                    cboPlaid.removeAttribute("disabled");
                }
            }

        }

        function showSingleTransfer(id) {
            popIt("form", "single", 400, "One Time Deposit", {
                input: [{ id: "txtAmount", class: "form-control s__2 AlignCenter req", placeholder: langdict.gl_Amount, labeltop: langdict.gl_Amount + ":" } ],
                footlink: [{ name: langdict.gl_Initiate, onclick: "startSingleTransfer(" + id + ")" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }]
            }, "", false);
        }
        function startSingleTransfer(id) {
            head.ready(["jquery"], function () {
                loading ? loading.classList.add("visible") : void 0;

                $.ajax({
                    type: "POST",
                    url: "/api/Site/depositScheduleSingleTransfer?id=" + id + "&amount=" + document.getElementById("txtAmount").value,
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        popIt("message", "success", 550, langdict.gl_transactionSuccessful, langdict.gl_accountFundShortly);
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }


        head.load({ tinypicker: "/Scripts/tiny-date-picker.min.js" }, { tinypickercss: "/Scripts/tiny-date-picker.min.css" }, function () {
            assignDateFields();

        });
    </script>
</asp:Content>
