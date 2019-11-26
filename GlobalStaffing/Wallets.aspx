<%@ Page Title="Wallets" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Wallets.aspx.vb" Inherits="GlobalStaffing.Wallets" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="content_title wBtn">
        <h2><%: Title %></h2>
        <a href="javascript:void(0)" id="butAddNew" onclick="gridEditRow(this, -1, 0, 980);" data-title="Add Wallet" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Add Wallet</a>
    </div>

    <div class="row wallets">
        <div class="col col-12 col-sm-12 col-md-6 col-lg-4">
            <div class="walletBox">
                <div class="title-bar dt w100">
                    <div class="dtc text-left align-vm">
                        <img class="fl cn" src="https://www.coinopsy.com/media/img/quality_logo/usd-coin-usdc.png" />
                        <div class="fl cn">
                            <span class="w_currency">USD Coin</span><span class="w_type">Checking Account</span>
                        </div>
                    </div>
                    <div class="dtc text-right align-vm">
                        <div class="w_edit">
                            <a href="#" data-tooltip="Edit Wallet" onclick="walletEdit(this, 1)"><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a>
                            <a href="#" data-tooltip="Remove Wallet" onclick="walletRemovePre()"><svg class='icon-trash-o text-danger'><use xlink:href='/content/icons/icons.svg#icon-trash-o'></use></svg></a>
                        </div>
                        <%--<span class="type">Checking Account</span>--%>
                    </div> 
                </div>
                <div class="wallet-content">
                    <div class="w_cline dt w100"><span class="fl cn muted">Account</span><span class="fr cn t-6">Primary (Bf57)</span></div>
                    <div class="w_cline dt w100"><span class="fl cn muted">Balance</span><span class="fr cn t-6">0 USDC</span></div>
                    <div class="w_cline dt w100"><span class="fl cn muted">Interest Rate</span><span class="fr cn t-6">8%</span></div>
                    <div class="w_cline dt w100"><span class="fl cn muted">Total Earned Interests</span><span class="fr cn t-6">0 USDC</span></div>
                </div>
                <div class="wallet-action dt w100">
                    <a href="#" class="btn btn-primary fl cn" style="width:48%;">Transfer</a>
                    <a href="#" class="btn btn-primary wire fr cn"  style="width:48%;">Interest</a>
                </div>
            </div>
        </div>


        <div class="col col-12 col-sm-12 col-md-6 col-lg-4">
            <div class="walletBox">
                <div class="title-bar dt w100">
                    <div class="dtc text-left align-vm">
                        <img class="fl cn" src="https://www.coinopsy.com/media/img/quality_logo/usd-coin-usdc.png" />
                        <div class="fl cn">
                            <span class="w_currency">USD Coin</span><span class="w_type">Saving Account</span>
                        </div>
                    </div>
                    <div class="dtc text-right align-vm">
                        <div class="w_edit">
                            <a href="#" data-tooltip="Edit Wallet" onclick="walletEdit(this, 1)"><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a>
                            <a href="#" data-tooltip="Remove Wallet" onclick="walletRemovePre()"><svg class='icon-trash-o text-danger'><use xlink:href='/content/icons/icons.svg#icon-trash-o'></use></svg></a>
                        </div>
                        <%--<span class="type">Checking Account</span>--%>
                    </div> 
                </div>
                <div class="wallet-content">
                    <div class="w_cline dt w100"><span class="fl cn muted">Account</span><span class="fr cn t-6">Primary (Bf57)</span></div>
                    <div class="w_cline dt w100"><span class="fl cn muted">Balance</span><span class="fr cn t-6">0 USDC</span></div>
                    <div class="w_cline dt w100"><span class="fl cn muted">Interest Rate</span><span class="fr cn t-6">8%</span></div>
                    <div class="w_cline dt w100"><span class="fl cn muted">Total Earned Interests</span><span class="fr cn t-6">0 USDC</span></div>
                </div>
                <div class="wallet-action dt w100">
                    <a href="#" class="btn btn-primary fl cn" style="width:48%;">Transfer</a>
                    <a href="#" class="btn btn-primary wire fr cn"  style="width:48%;">Interest</a>
                </div>
            </div>
        </div>

        <div class="col col-12 col-sm-12 col-md-6 col-lg-4">
            <div class="walletBox">
                <div class="title-bar dt w100">
                    <div class="dtc text-left align-vm">
                        <img class="fl cn" src="https://www.coinopsy.com/media/img/quality_logo/usd-coin-usdc.png" />
                        <div class="fl cn">
                            <span class="w_currency">USD Coin</span><span class="w_type">Interest Account</span>
                        </div>
                    </div>
                    <div class="dtc text-right align-vm">
                        <div class="w_edit">
                            <a href="#" data-tooltip="Edit Wallet" onclick="walletEdit(this, 1)"><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a>
                            <a href="#" data-tooltip="Remove Wallet" onclick="walletRemovePre()"><svg class='icon-trash-o text-danger'><use xlink:href='/content/icons/icons.svg#icon-trash-o'></use></svg></a>
                        </div>
                        <%--<span class="type">Checking Account</span>--%>
                    </div> 
                </div>
                <div class="wallet-content">
                    <div class="w_cline dt w100"><span class="fl cn muted">Account</span><span class="fr cn t-6">Primary (Bf57)</span></div>
                    <div class="w_cline dt w100"><span class="fl cn muted">Balance</span><span class="fr cn t-6">0 USDC</span></div>
                    <div class="w_cline dt w100"><span class="fl cn muted">Interest Rate</span><span class="fr cn t-6">8%</span></div>
                    <div class="w_cline dt w100"><span class="fl cn muted">Total Earned Interests</span><span class="fr cn t-6">0 USDC</span></div>
                </div>
                <div class="wallet-action dt w100">
                    <a href="#" class="btn btn-primary fl cn" style="width:48%;">Transfer</a>
                    <a href="#" class="btn btn-primary wire fr cn"  style="width:48%;">Interest</a>
                </div>
            </div>
        </div>
    </div>

    <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>      
    
    <script>

        function walletEdit(x, id) {
            loading ? loading.classList.add("visible") : void 0;
            var el = x;
            var title = "Edit Wallet";
            var content = "";

            var popSize = 600;

            postAjax(window.location.pathname, { action: 'edit', id: id }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                content = "<div class='editModuleBody'>" + data + "</div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='walletSave(1)' class='btn btn-primary'>Save</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";
                overlayBox.setup({
                    content: content,
                    width: popSize,
                    customclass: "editModule gridEdit",
                    title: title,
                    modal: true,
                    onOpen: function () {
                        //qTipLoad();
                    },
                    onClose: function () {
                
                    }
                });
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                var errorData = "";
                if (data.responseText == undefined) {
                    errorData = JSON.parse(data)[0].Value;
                } else {
                    errorData = JSON.parse(data.responseText)[0].Value;
                }
                ajaxErrorSingle(errorData, true);
            });
        }

        function walletSave(id) {
            /* postback... */
        }
                
        function walletRemovePre() {
            var content = "<div class='editModuleBody'><span class='h6 mt-3 db'>Are you sure you want to remove your wallet?</span></div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='walletRemove(1)' class='btn btn-danger danger'>Remove</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";
            overlayBox.setup({
                content: content,
                width: 500,
                customclass: "editModule text-center",
                title: "Wallet Removal",
                modal: false
            });
        }

        function walletRemove(id) {
            /* postback... */
        }

    </script>
</asp:Content>
