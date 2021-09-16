<%@ Page Title="New Customer" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="NewCustomer.aspx.vb" Inherits="GlobalStaffing.NewCustomer" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script>
        function saveCustomer() {
            if (document.getElementById("divError"))
                document.getElementById("divError").innerHTML = '';

            __doPostBack('<%= updData.ClientID  %>', '');
        }

    </script>

    <div class="container page_main clearfix">
        <div class="content_title m2">
            <h2><%: Title %></h2>
        </div>

        <asp:UpdatePanel ID="updData" runat="server">
        <ContentTemplate>
                <div class="form_regular fl cb borderRadius shadow-normal">        
                    <div class="fg mb-3">
                        <label class="form-label" for="txtTempWallet">Name:</label>
                        <asp:TextBox ID="txtName" runat="server" CssClass="form-control"></asp:TextBox>
                    </div>
                    <div class="fg mb-3">
                        <label class="form-label" for="txtServiceFee">Service Fee %:</label>
                        <asp:TextBox ID="txtServiceFee" runat="server" CssClass="form-control" TextMode="Number"></asp:TextBox>
                    </div>
                    <div class="fg mb-3">
                        <label class="form-label" for="txtTaxFee">Tax Fee %:</label>
                        <asp:TextBox ID="txtTaxFee" runat="server" CssClass="form-control" TextMode="Number"></asp:TextBox>
                    </div>
                    <div class="fg mb-3">
                        <label class="form-label" for="txtExchangeFee">Exchange Fee %:</label>
                        <asp:TextBox ID="txtExchangeFee" runat="server" CssClass="form-control" TextMode="Number"></asp:TextBox>
                    </div>
                    <div class="fg mb-3">
                        <label class="form-label" for="txtServiceWallet">Service Wallet:</label>
                        <asp:TextBox ID="txtServiceWallet" runat="server" CssClass="form-control" placeholder="<default>"></asp:TextBox>
                    </div>
                    <div class="fg mb-3">
                        <label class="form-label" for="txtGroup">Group:</label>
                        <asp:TextBox ID="txtGroup" runat="server" CssClass="form-control" placeholder="<none>"></asp:TextBox>
                    </div>
<div style="display:none">
                    <div class="fg mb-3">
                        <label class="form-label"for="txtExhangeAPIKey">Binance API key:</label>
                        <asp:TextBox ID="txtExchangeAPIKey" runat="server" CssClass="form-control"></asp:TextBox>
                    </div>
                    <div class="fg mb-3">
                        <label class="form-label" for="txtExchangeSecret">Binance Secret key:</label>
                        <asp:TextBox ID="txtExchangeSecret" runat="server" CssClass="form-control"></asp:TextBox>
                    </div>
                    <div class="fg mb-3">
                        <label class="form-label" for="txtExchangeProxy">Binance Proxy:</label>
                        <asp:TextBox ID="txtExchangeProxy" runat="server" CssClass="form-control" readonly="true" Text="-1"></asp:TextBox>
                    </div>
</div>
                    <input id="butSaveCustomer" type="button" value="Create Customer" onclick="saveCustomer()" class="btn btn-primary" />
                </div>
        </ContentTemplate>
        </asp:UpdatePanel>
    </div>

</asp:Content>
