<%@ Page Title="Reserves" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Reserves.aspx.vb" Inherits="GlobalStaffing.Reserves" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container page_main clearfix">
        <div class="content_title m2">
            <h2><%: Title %></h2>
        </div>

        <div class="row tight scheduleBoxWrp exchange srchBtnInline exchangeSearchWrp">
            <div class="col col-sm-4">
                <div class="fg mb-3">
                    <label class="form-label" for="exampleInputEmail1">Asset:</label>
                    select<asp:DropDownList ID="cboAsset" runat="server" class="form-select">
                        <asp:ListItem Value="" Text="Any"></asp:ListItem>
                        <asp:ListItem Value="USDC" Text="USDC"></asp:ListItem>
                        <asp:ListItem Value="ETH" Text="ETH"></asp:ListItem>
                        <asp:ListItem Value="BTC" Text="BTC"></asp:ListItem>
                    </asp:DropDownList>
                </div>
            </div>
            <div class="col col-sm-4">
                <div class="fg mb-3">
                    <label class="form-label" for="exampleInputEmail1">Min Balance:</label>
                    <asp:TextBox ID="txtBalance" runat="server" CssClass="tinydatepicker-init form-control" placeholder="$ Amount" autocomplete="off" TextMode="Number"></asp:TextBox>
                </div>
            </div>

            <div class="col col-sm-4">
                <input type="submit" class="btn btn-primary round btn-glow" value="Search" />
            </div>
        </div>

        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        
    </div>
    <script>
        /* EXTRA DICTIONARY RESOURCES FOR SPECIFIC PAGE */
        langdict.gl_transactionSuccessful = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "transactionSuccessful") %>";
        langdict.gl_accountFundShortly = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "accountFundShortly") %>";


        function sendFunds(id, coinCode, maxBalance) {
            popIt("form", "single", 500, langdict.gl_Send + " <b>" + coinCode + "</b> " + langdict.gl_Funds, {
                select: [
                    { id: "cboTo", class: "form-control s__2 AlignCenter req", labeltop: langdict.gl_ToAccount, options: "reserveGetToAccounts("+ coinCode +")" },
                ],
                input: [
                    { id: "txtAmount", class: "form-control s__2 AlignCenter req", placeholder: langdict.gl_Amount, labeltop: langdict.gl_Amount + ":", max: maxBalance }],
                footlink: [
                    { name: langdict.gl_Initiate, onclick: "startSendFunds(" + id + ", \"" + coinCode + "\")" },
                    { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }]
            }, "", false);
        }

        function reserveGetToAccounts(coin) {
            let el_cboTo = x0("#cboTo");
            let el_cboWallets = x0("#cboWallets").options;
            let options = "";
            for (i = 0; i < el_cboWallets.length; i++) {
                if (el_cboWallets[i].getAttribute("data-coin") == coin) {
                    options += "<option value='"+ el_cboWallets[i].value +"'>"+ el_cboWallets[i].text +"</option>";
                }
            }

            el_cboTo.insertAdjacentHTML('beforeend', options);
        }

        function startSendFunds(id, coinCode) {
            var amount = x0("#txtAmount").value;
            let toAcc = x0("#cboTo").value;
            loading ? loading.classList.add("visible") : void 0;
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/reserveSendFunds",
                    data: { id : id, amount : amount, coinCode : coinCode, toAccount : toAcc },
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        popIt("message", "success", 650, langdict.gl_transactionSuccessful, langdict.gl_accountFundShortly + "<br>TxID: " + data, "closeAll");
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                    }
                });
            });
        }
    </script>
</asp:Content>
