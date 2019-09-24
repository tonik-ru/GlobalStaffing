<%@ Page Title="Exchanges" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Exchanges.aspx.vb" Inherits="GlobalStaffing.Exchanges" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:HiddenField ID="hWithdrawWallet" runat="server" ClientIDMode="Static" />

    <div class="content_title wMod">
        <h2><%: Title %></h2>
    </div>

    <div class="row tight scheduleBoxWrp exchange srchBtnInline">
        <div class="col col-sm-4">
            <div class="form-group">
                <label for="exampleInputEmail1">Asset:</label>
                <asp:DropDownList ID="cboAsset" runat="server" class="form-control">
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
            <div class="form-group">
                <label for="exampleInputEmail1">Min Balance:</label>
                <asp:TextBox ID="txtBalance" runat="server" CssClass="tinydatepicker-init form-control" placeholder="$ Amount" autocomplete="off" TextMode="Number"></asp:TextBox>
            </div>
        </div>

        <div class="col col-sm-4">
            <input type="submit" class="btn btn-primary round btn-glow" value="Search" />
        </div>
    </div>

    <div Class="d-table exchangeResults">
        <table>
            <tr>
                <td>
                    <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        
                </td>
                <td style="vertical-align:top;text-align:right;padding-left:30px;">
                    <div class='form_regular exchange fl cb borderRadius shadow-normal'>
                        <div class='exchangeBoxTitleBar'>
                            <span class='h5'><strong>Replishment Wallets</strong></span>
                        </div>
                        <div class='exchangeBoxContent'>
                            Main: <%=replenishMain  %>
                            <br />
                            Inter: <%=replenishInter  %>
                        </div>
                    </div>
                </td>
            </tr>
        </table>
    </div>

    <script>
        function withdraw() {
            document.getElementById('hWithdrawWallet').value = prompt('Destination Wallet Address');
            __doPostBack('', '');
        }
    </script>
</asp:Content>
