<%@ Page Title="KYC" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="kyc.aspx.vb" Inherits="GlobalStaffing.kyc1" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container page_main clearfix">
        <div class="content_title m2">
            <h2><%: Title %></h2>
        </div>

        <div class="row tight scheduleBoxWrp exchange srchBtnInline exchangeSearchWrp">
            <div class="row tight scheduleBoxWrp">
                <div class="col col-sm-3">
                    <div class="form-group">
                        <label for="exampleInputEmail1">Status:</label>
                        <asp:DropDownList ID="cboStatus" runat="server" CssClass="form-control" ClientIDMode="Static">
                            <asp:ListItem Value="0" Text ="Any" Selected="True" />
                            <asp:ListItem Value="1" Text ="Pending" />
                            <asp:ListItem Value="2" Text ="Approved" />
                            <asp:ListItem Value="3" Text ="Rejected" />
                        </asp:DropDownList>
                    </div>
                </div>
                <div class="col col-sm-3">
                    <div class="form-group">
                        <label for="exampleInputEmail1">Flagged:</label>
                        <asp:DropDownList ID="cboFlagged" runat="server" CssClass="form-control" ClientIDMode="Static">
                            <asp:ListItem Value="0" Text ="Any" Selected="True" />
                            <asp:ListItem Value="1" Text ="Transaction" />
                            <asp:ListItem Value="2" Text ="Account" />
                        </asp:DropDownList>
                    </div>
                </div>
                <div class="col col-sm-3">
                    <div class="form-group">
                        <label for="exampleInputEmail1">From:</label>
                        <asp:TextBox ID="txtFrom" runat="server" CssClass="tinydatepicker-init form-control" autocomplete="off"></asp:TextBox>
                    </div>
                </div>
                <div class="col col-sm-3">
                    <div class="form-group">
                        <label for="exampleInputEmail1">To:</label>
                        <asp:TextBox ID="txtTo" runat="server" CssClass="tinydatepicker-init form-control" autocomplete="off"></asp:TextBox>
                    </div>
                </div>
            </div>
            <div class="row tight scheduleBoxWrp">
                <div class="col col-sm-4">
                    <div class="form-group">
                        <label for="exampleInputEmail1">First:</label>
                        <asp:TextBox ID="txtFirst" runat="server" CssClass="form-control" placeholder="First Name" autocomplete="off" TextMode="SingleLine"></asp:TextBox>
                    </div>
                </div>
                <div class="col col-sm-4">
                    <div class="form-group">
                        <label for="exampleInputEmail1">Last:</label>
                        <asp:TextBox ID="txtLast" runat="server" CssClass="form-control" placeholder="Last Name" autocomplete="off" TextMode="SingleLine"></asp:TextBox>
                    </div>
                </div>               
                <div class="col col-sm-4">
                    <div class="form-group">
                        <label for="exampleInputEmail1">View:</label>
                        <asp:DropDownList ID="cboView" runat="server" CssClass="form-control" ClientIDMode="Static">
                            <asp:ListItem Value="1" Text="Account" Selected="True" />
                            <asp:ListItem Value="2" Text="Transaction" />
                        </asp:DropDownList>
                    </div>
                </div>               
            </div>

            <button type="button" value="Search" onclick="search(1);" class="btn btn-primary round btn-lg btn-glow trans_acBtn mw100">Search</button>

            <div id="divResult" class="trans_results"></div>   
        </div>

    </div>

    <script>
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
                        document.getElementById("divResult").scrollIntoView({ behavior: 'smooth' });
                        qTipLoad();

                        clearTimeout(searchTmr);
                        searchTmr = setTimeout(function () {
                            //search(type, 0)
                            refreshTransactions();
                        }, 30000);
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }

        function editKYC(id) {
            loading ? loading.classList.add("visible") : void 0;
            var content = "";

            postAjax('/api/Site/kycEdit', {id: id}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                content = "<div class='editModuleBody widget ns'>" + data + "</div><div class='editModuleFooter widget h'> <a href='javascript:void(0)' onclick='saveKYC(this," + id + ",1);' class='btn btn-primary'>Approve</a> <a href='javascript:void(0)' onclick='saveKYC(this," + id + ",2);' class='btn btn-primary'>Reject</a> <a href='javascript:void(0)' onclick='saveKYC(0);' class='btn btn-primary'>Save</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";
                overlayBox.setup({
                    content: content,
                    width: 550,
                    customclass: "transferFunds card text-center",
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

        function showDocImage(kID, dID) {
            window.open('/kyc?action=download&kID=' + kID + '&dID=' + dID);
        }

        function saveKYC(el, id, flag) {

            loading ? loading.classList.add("visible") : void 0;

            let reason = '';
            let removeAll = '';
            if (flag == 2) { //reject
                reason = prompt("Reason?");
                if (confirm("remove all?"))
                       removeAll = '1'
            }

            postAjax('/api/Site/kycSave', {id: id, flag: flag, reason: reason, removeAll: removeAll}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                alert('done')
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

        head.load({ tinypicker: "/Scripts/tiny-date-picker.min.js" }, { tinypickercss: "/Scripts/tiny-date-picker.min.css" }, function () {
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
