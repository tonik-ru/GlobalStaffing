<%@ Page Title="Reserves" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Reserves.aspx.vb" Inherits="GlobalStaffing.Reserves" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container page_main clearfix">
        <div class="content_title m2">
            <h2><%: Title %></h2>
        </div>

        <div class="row tight scheduleBoxWrp exchange srchBtnInline exchangeSearchWrp">
            <div class="col col-sm-4">
                <div class="form-group">
                    <label for="exampleInputEmail1">Asset:</label>
                    <asp:DropDownList ID="cboAsset" runat="server" class="form-control">
                        <asp:ListItem Value="" Text="Any"></asp:ListItem>
                        <asp:ListItem Value="USDC" Text="USDC"></asp:ListItem>
                        <asp:ListItem Value="ETH" Text="ETH"></asp:ListItem>
                        <asp:ListItem Value="BTC" Text="BTC"></asp:ListItem>
                    </asp:DropDownList>
                </div>
            </div>
            <div class="col col-sm-4">
                <div class="form-group">
                    <label for="exampleInputEmail1">Min Balance:</label>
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
        function sendFunds(id,coinCode,maxBalance) {
            popIt("form", "single", 500, "Send <b>" + coinCode + "</b> Funds", {
                input: [
                    { id: "txtWallet", class: "form-control fancy AlignCenter req", style: "width:100%;", placeholder: "Address", labeltop: "Destination Wallet Address:"},
                    { id: "txtAmount", class: "form-control fancy AlignCenter req", placeholder: "Amount", labeltop: "Amount:", max: maxBalance }],
                footlink: [
                    { name: "Initiate", onclick: "startSendFunds(" + id + ", \"" + coinCode + "\")" },
                    { name: "Cancel", onclick: "overlayBoxClose()", class: "btn btn-danger" }]
            }, "", false);
        }
        function startSendFunds(id, coinCode) {
            var wallet = x0("#txtWallet").value;
            var amount = x0("#txtAmount").value;
            debugger
        }
    </script>
</asp:Content>
