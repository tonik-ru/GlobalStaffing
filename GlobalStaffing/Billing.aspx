<%@ Page Title="Billing" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Billing.aspx.vb" Inherits="GlobalStaffing.Billing" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script>
        function prepareReplenishSettings(el) {
            loading ? loading.classList.add("visible") : void 0;
            var content = "";

            postAjax('/api/Site/billingEditFeeReplenish', {}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                content = "<div class='editModuleBody widget ns'>" + data + "</div><div class='editModuleFooter widget'> <a href='javascript:void(0)' onclick='saveReplenishSettings();' class='btn btn-primary'>Save</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";
                overlayBox.setup({
                    content: content,
                    width: 450,
                    customclass: "transferFunds card text-center",
                    mobileSleek: true,
                    padding:"0px",
                    modal: true,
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
                        overlayBox.setup({
                            content: "<div class='editModuleBody'><div class='dt AlignCenter mb-3 mt-4'><svg class='icon-check text-success' style='width:40px; height:40px;'><use xlink:href='/content/icons/icons.svg#icon-check'></use></svg></div> <h4>Transaction was submitted successfully.</h4><h5>Account will be funded shortly</h5><a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-primary round mt-2'>Close</a></div>",
                            width: 400,
                            customclass: "editModule gridEdit text-center",
                            modal: true,
                            mobileSleek: true,
                            onOpen: function () {
                                //qTipLoad();
                            },
                            onClose: function () {
                                //localStorage.setItem('scrollpos', window.scrollY);
                                //window.location.reload();
                            }
                        });
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }

    </script>
    <div class="page_top_wTabs">
        <div class="container">
            <div class="content_title wMod">
                <h2><%: Title %></h2>
            </div>
            <div class="switch_tabs">
                <a class="switch_tab" data-id="cus" id="lnkCustomer" runat="server">Customer Information</a>
                <a class="switch_tab" id="A1" href="/Users">User Permissions</a>
                <a class="switch_tab" data-id="security">Security</a>
                <a class="switch_tab" data-id="notify" id="lnkNotify" runat="server">Notifications</a>
                <a class="switch_tab active" id="A2" href="/Billing">Billing</a>
                <a class="switch_tab" data-id="qb">QuickBooks</a>
            </div>
        </div>
    </div>

     <div class="container page_main clearfix">
        <div class="switch_tabs_component">
            <div class="switch_tabs_content">
                <div id="sw_ab" class="switch_tab_box active">
                    <div Class="grid_regular borderRadius shadow-normal">
                        Current Fee Account Balance <asp:Label ID="lblCurrentBalance" runat="server"></asp:Label>
                    </div>

                    <div Class="grid_regular borderRadius shadow-normal">
                        <p>In order not to delay settlement of transactions, system needs to have available funds in Fee Account. Otherwise your transaction will take longer to complete.</p>

                        Auto Replenish
                        <asp:DropDownList ID="cboAutoReplenish" ClientIDMode="Static" runat="server">
                            <asp:ListItem Value="0">Off</asp:ListItem>
                        </asp:DropDownList>


                        <a href='#' onclick='prepareReplenishSettings(this)' class='btn btn-default btn-xxxs'>Fund Account</a>
                    </div>

                    <div Class="grid_regular borderRadius shadow-normal">
                        Transaction History
                        <asp:PlaceHolder ID="phTransactions" runat="server"></asp:PlaceHolder>   
                    </div>

                    <div Class="grid_regular borderRadius shadow-normal">
                        Fees
                        <asp:PlaceHolder ID="phFees" runat="server"></asp:PlaceHolder>   
                    </div>

                </div>
            </div>
        </div>
    </div>
</asp:Content>
