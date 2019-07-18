<%@ Page Title="Deposits" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Deposits.aspx.vb" Inherits="GlobalStaffing.Deposits" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div Class="grid_regular borderRadius shadow-normal">
        <h2><%: Title %></h2>
        <span class="wModWrp">Available: <b><%=availableFunds %></b></span>
    </div>

    <asp:UpdatePanel ID="updTransaction" runat="server">
    <ContentTemplate>

        
        <asp:HiddenField ID="hTabActive" runat="server" />
        <asp:HiddenField ID="hAction" runat="server" EnableViewState="False" />
        <asp:HiddenField ID="hActionValue" runat="server" EnableViewState="False" />
        
        <asp:HiddenField ID="hDollarMax" runat="server" Value="1000" />
        <asp:HiddenField ID="hCoinMax" runat="server" Value="350" />
        

        <div class="switch_tabs_component">
            <div class="switch_tabs">
                <a class="switch_tab <%=If(hTabActive.Value = "DepositC", "active", "")%>" data-id="sw_depositc">Coinbase Deposit</a>
                <a class="switch_tab <%=If(hTabActive.Value = "DepositW", "active", "")%>" data-id="sw_depositw">Wallet Deposit</a>
                <a class="switch_tab <%=If(hTabActive.Value = "History", "active", "")%>" data-id="sw_history">History</a>
            </div>

            <div class="switch_tabs_content">
                <div id="sw_depositc" class="switch_tab_box <%=If(hTabActive.Value = "DepositC", "active", "")%>">
                    <div class="tra_bottom">
                        <div class="tra_bottom_action">
                            <input type='radio' name='optCoinbase' id='optCoinbaseD' value='usd' runat="server" />
                            <label for='<%= optCoinbaseD.ClientID %>'>Dollar - (Available: <%=FormatCurrency(hDollarMax.Value) %>)</label>

                            <input type='radio' name='optCoinbase' id='optCoinbaseC' value='usdc' runat="server" />
                            <label for='<%= optCoinbaseC.ClientID %>'>Coin - (Available: <%=hCoinMax.Value %>))</label>


                            <span class="tra_btm_totalLbl">Total Amount:</span>
                            <div class="input-group">
                                <div class="input-group-prepend">
                                    <div class="input-group-text">$</div>
                                </div>
                                <asp:TextBox ID="txtAmount" type="number" runat="server" CssClass="form-control txtAmount" onkeyup="enterTotalAmount(this)" onchange="enterTotalAmount(this)" Enabled="False" placeholder="Amount"></asp:TextBox> 
                            </div>
                            <button type="button" Class="btn AlignCenter btn-primary btn-glow" onclick="saveDeposit(100)">Initiate Deposit</button>
                        </div>
                    </div>
                </div>

                <div id="sw_depositw" class="switch_tab_box <%=If(hTabActive.Value = "DepositW", "active", "")%>">
                    <div class="tra_bottom">
                        <div class="tra_bottom_action">

                            <div class="depoQRPopup" style="padding:30px; margin-bottom:10px;">
                                <div runat="server" id="divQRCode" class="divQRCode"><img id="cQi" src="/?action=qrimg" width="205" height="205"/></div>
                                <div class="qrDepoInfo">
                                    <span class="qrDepoInst">Scan the QR-code to deposit the funds or use the address below.</span>
                                    <span class="qrDepoAddressTtl"><b>Payment Address:</b></span>
                                    <input id="divAddress" class="qrDepoAddress" value="< not available >" readonly onclick="clipBoard(this)" />
                                </div>
                           </div >

                        </div>
                    </div>
                </div>

                <div id="sw_history" class="switch_tab_box <%=If(hTabActive.Value = "History", "active", "")%>">
                    <div class="row tight scheduleBoxWrp">
                        <div class="col col-sm-4">
                            <div class="form-group">
                                <label for="exampleInputEmail1">From:</label>
                                <asp:TextBox ID="txtHistoryFromDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="From date..." autocomplete="off"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col col-sm-4">
                            <div class="form-group">
                                <label for="exampleInputEmail1">To:</label>
                                <asp:TextBox ID="txtHistoryToDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="To date..." autocomplete="off"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col col-sm-4">
                            <div class="form-group">
                                <label for="exampleInputEmail1">Status:</label>
                                <asp:DropDownList ID="cboHistoryStatus" runat="server" class="form-control"></asp:DropDownList>
                            </div>
                        </div>
                    </div>

                    <button type="button" value="Search" onclick="search(1);" class="btn btn-primary round btn-lg btn-glow trans_acBtn">Search</button>
                    <div id="divResultScheduled" class="trans_results"></div>
                </div>

            </div>
        </div>

    </ContentTemplate>
    </asp:UpdatePanel>

    <script>
        function saveDeposit(amount) {
            __doPostBack('saveDeposit',amount);
        }
    </script>
</asp:Content>