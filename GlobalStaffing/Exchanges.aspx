<%@ Page Title="Exchanges" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Exchanges.aspx.vb" Inherits="GlobalStaffing.Exchanges" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:HiddenField ID="hWithdrawWallet" runat="server" ClientIDMode="Static" />
    <asp:HiddenField ID="hWithdrawAssets" runat="server" ClientIDMode="Static" />
    
    <div class="container page_main clearfix">
        <div class="content_title m2">
            <h2><%: Title %></h2>
        </div>

        <div class="row tight scheduleBoxWrp exchange srchBtnInline exchangeSearchWrp">
            <div class="col col-sm-4">
                <div class="fg mb-3">
                    <label class="form-label" for="exampleInputEmail1">Asset:</label>
                    select<asp:DropDownList ID="cboAsset" runat="server" class="form-control">
                        <asp:ListItem Value="" Text="Any"></asp:ListItem>
                        <asp:ListItem Value="ETH" Text="ETH"></asp:ListItem>
                        <asp:ListItem Value="BTC" Text="BTC"></asp:ListItem>
                        <asp:ListItem Value="USDC" Text="USDC"></asp:ListItem>
                        <asp:ListItem Value="USDT" Text="USDT"></asp:ListItem>
                        <asp:ListItem Value="BNB" Text="BNB"></asp:ListItem>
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

        <div class='repWalletsInfo'>
            <span class='repWTtl'>Replenishment Wallets</span>
            <div class='repWCont'>
                <span>Main: <%=replenishMain  %></span>
                <span>Inter: <%=replenishInter  %></span>
            </div>
        </div>
        <div class='repWalletsInfo' style="margin:0px 5px 0px 5px">
            <asp:UpdatePanel ID="updPanel1" runat="server">
                <ContentTemplate>
                    <span class='repWTtl'>Exchange Status: <asp:Label ID="lblStatus" runat="server"></asp:Label></span>
                    <div class='repWCont' style="text-align:center">
                        <span><asp:LinkButton ID="lnkStatus" runat="server" Text="Change Status" CssClass="btn btn-primary round btn-glow" style="font-size:12px;" OnClientClick="this.innerHTML='processing...'" ></asp:LinkButton></span>
                    </div>
                </ContentTemplate>
            </asp:UpdatePanel>
        </div>

        <div class="exchangeModWrp">
            <div class="d-table exchangeResults">
                <table>
                    <tr>
                        <td>
                            <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        
                        </td>
                    </tr>
                </table>
            </div>
            <div class="exchangeSide floatBoxParent clearfix" data-sticky-container>
                <div class="exchangeSideInr floatBox form_regular shadow-normal borderRadius">
                    <h4>Withdraw Summary</h4>
                    <div class="exchWthdrwTbl"></div>
                    <div class="d-grid gap-2">
                        <a href="javascript:void(0)" onclick="exchangeWithdrawRun()" id="withdrawExBtn" class="btn btn-primary round btn-glow disabled">Withdraw</a>
                    </div>
                </div>
            </div>
        </div>
    </div>
    <script>
        //function withdraw() {
        //    document.getElementById('hWithdrawWallet').value = prompt('Destination Wallet Address');
        //    __doPostBack('', '');
        //}

        function exWithdrawConfirm() {
            var inVal = document.getElementById("exWithdrawWallet").value;
            if (inVal == "" || inVal == 0) {
                document.getElementById("exWithdrawWallet").classList.add("error");
            } else {
                document.getElementById('hWithdrawWallet').value = document.getElementById("exWithdrawWallet").value;
                __doPostBack('', '');
            }
        }

        var xTmr;
        function exchangeWithdraw(x) {
            clearTimeout(xTmr);
            xTmr = setTimeout(function () {
                var exchWthdrwTbl = document.querySelector(".exchWthdrwTbl");
                var ele = x;
                var eleType = ele.getAttribute("data-cur");
                var number = 0;
                if (!exchWthdrwTbl.querySelector("#" + eleType)) {
                    exchWthdrwTbl.innerHTML += "<div id='" + eleType + "'><span>" + eleType + "</span><p></p></div>";
                }
                document.querySelectorAll("[data-cur='" + eleType + "']").forEach(function (el) {
                    var n = el.value;
                    if (n == null || n == "") { n = 0 }
                    else {
                        number += parseFloat(n);
                    }
                });

                if (number > 0) {
                    exchWthdrwTbl.querySelector("#" + eleType).getElementsByTagName("P")[0].innerHTML = hClean(number);
                } else {
                    exchWthdrwTbl.querySelector("#" + eleType).remove();
                }

                if (exchWthdrwTbl.innerHTML != "") {
                    document.getElementById("withdrawExBtn").classList.remove("disabled");
                } else {
                    document.getElementById("withdrawExBtn").classList.add("disabled");
                }
            }, 250);
        }

        function exchangeWithdrawRun() {
            var assets = document.getElementById("hWithdrawAssets");
            assets.value = '';
            document.querySelectorAll(".exWnum").forEach(function (el) {
                var n = el.value;
                if (n != null && n != "")  {
                    if (assets.value != '')
                        assets.value += ',';
                    assets.value += el.name;
                }
            });

            var content = "<div class='editModuleBody'><input placeholder='"+ langdict.gl_pWalletAddress +"' id='exWithdrawWallet' class='form-control exWithdrawWallet s__2 w100' /></div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='exWithdrawConfirm()' class='btn btn-primary'>"+ langdict.gl_Confirm +"</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>"+ langdict.gl_Cancel +"</a> </div>";
            overlayBox.setup({
                content: content,
                width: 500,
                customclass: "editModule text-center",
                title: langdict.gl_DestinationWallet,
                hideX: true,
                modal: true
            });  
        }

        head.load({ sticky: "/Scripts/sticky.min.js" }, function () {
            var sticky = new Sticky('.floatBox');
        });


    </script>
</asp:Content>
