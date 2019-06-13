<%@ Page Title="Transfer" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Transfer.aspx.vb" Inherits="GlobalStaffing.Transfer" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script>
        function saveTransfer() {
            __doPostBack('', '');
        }
    </script>
    <div class="content_title">
        <h2><%: Title %></h2>
    </div>
   
    <div id="divTransaction" runat="server" class="w100 dt divTransWrp">
        <div class="tra_top">
            <div class="tra_b2">

                <div class="form-group row">
                    <label for="colFormLabel" class="col-sm-2 col-form-label">Schedule:</label>
                    <div class="col-sm-10">
                        <asp:DropDownList ID="cboSchedule" runat="server" CssClass="form-control" AutoPostBack="True"></asp:DropDownList>
                    </div>
                </div>

                <div class="form-group row">
	                <label for="colFormLabel" class="col-sm-2 col-form-label">Profile:</label>
	                <div class="col-sm-10">
                        <asp:DropDownList ID="cboProfile" runat="server" CssClass="form-control" AutoPostBack="True"></asp:DropDownList>
	                </div>
                </div>

                <div class="form-group row">
	                <label for="colFormLabel" class="col-sm-2 col-form-label">To Wallet:</label>
	                <div class="col-sm-10">
                        <asp:TextBox ID="txtWallet" runat="server" CssClass="form-control" Enabled="False"></asp:TextBox> 
	                </div>
                </div>

                <div class="form-group row">
	                <label for="colFormLabel" class="col-sm-2 col-form-label">To Coin:</label>
	                <div class="col-sm-10">
                        <asp:DropDownList ID="cboCoin" runat="server" CssClass="form-control" Enabled="False"></asp:DropDownList>
	                </div>
                </div>

                <div class="form-group row">
	                <label for="colFormLabel" class="col-sm-2 col-form-label">Amount:</label>
	                <div class="col-sm-10">
                        <asp:TextBox ID="txtAmount" runat="server" CssClass="form-control" Enabled="False"></asp:TextBox> 
	                </div>
                </div>

                <div class="form-group row">
	                <label for="colFormLabel" class="col-sm-2 col-form-label">Type:</label>
	                <div class="col-sm-10">
                        <asp:DropDownList ID="cboType" runat="server" CssClass="form-control" Enabled="False"></asp:DropDownList>
	                </div>
                </div>
            </div>
            <div class="tra_b1">
                <div class="form-group row">
	                <label for="colFormLabel" class="col-sm-5 col-form-label">Frequency:</label>
	                <div class="col-sm-7">
                        <asp:DropDownList ID="DropDownList1" runat="server" CssClass="form-control"></asp:DropDownList>
	                </div>
                </div>

                <div class="form-group row">
	                <label for="colFormLabel" class="col-sm-5 col-form-label">Invoice Number:</label>
	                <div class="col-sm-7">
                        <asp:TextBox ID="TextBox1" runat="server" CssClass="form-control"></asp:TextBox> 
	                </div>
                </div>

                <div class="form-group row">
	                <label for="colFormLabel" class="col-sm-5 col-form-label">Invoice Date:</label>
	                <div class="col-sm-7">
                        <asp:TextBox ID="TextBox2" runat="server" CssClass="form-control"></asp:TextBox> 
	                </div>
                </div>

                <div class="form-group row">
	                <label for="colFormLabel" class="col-sm-5 col-form-label">Reference:</label>
	                <div class="col-sm-7">
                        <asp:TextBox ID="TextBox3" runat="server" CssClass="form-control"></asp:TextBox> 
	                </div>
                </div>
                <div class="form-group row">
	                <label for="colFormLabel" class="col-sm-5 col-form-label">Label:</label>
	                <div class="col-sm-7">
                        <asp:DropDownList ID="DropDownList2" runat="server" CssClass="form-control"></asp:DropDownList>
	                </div>
                </div>
            </div>
        </div>

        <div class="tra_mid">
            <div id="traInvoice1" class="tra_invoice borderRadius shadow-normal active">
                <span class="h4" onclick="toggleActive(this, '-1', false, false)">QuickBooks Account 1</span>
                <div class="tra_invoice_body">
                    <div class="tra_invoice_fields">
                        <div class="tra_invoice_fields_left">
                            <input type="text" class="tra_invoice_item" placeholder="Item name..." />
                            <input type="number" step="any" class="tra_invoice_price" placeholder="Amount..." onkeyup="traInvoiceAmountCalc(this)" onchange="traInvoiceAmountCalc(this)" />
                            <input type="number" step="any" class="tra_invoice_qty" placeholder="QTY" value="1" onkeyup="traInvoiceAmountCalc(this)" onchange="traInvoiceAmountCalc(this)" />
                            <textarea class="tra_invoice_desc" placeholder="Enter detailed description (optional)"></textarea>
                        </div>
                        <div class="tra_invoice_fields_right">
                            <span>0</span>
                        </div>
                    </div>

                    <a href="javascript:void(0)" onclick="transferInvoiceAddLine(this)" class="tra_invoice_fields_add">Add another line item</a>

                    <div class="tra_invoiceSummary">
                        <div class="tra_invSum_line">
                            <label>Subtotal:</label>
                            <input type="text" class="tra_invoice_subtotal form-control" disabled />
                        </div>
                        <div class="tra_invSum_line">
                            <label>Exchange Fee:</label>
                            <input type="text" class="tra_invoice_exfee form-control" step="any" value="2%" disabled />
                        </div>
                        <div class="tra_invSum_line">
                            <label>Network Fee:</label>
                            <input type="text" class="tra_invoice_netfee form-control" step="any" value="0.5%" disabled />
                        </div>
                        <div class="tra_invSum_line">
                            <label>Discount:</label>
                            <input type="number" class="tra_invoice_discount form-control" step="any" value="0" onkeyup="traInvoiceAmountCalc(this)" onchange="traInvoiceAmountCalc(this)" />
                        </div>
                        <div class="tra_invSum_line">
                            <label>Shipping:</label>
                            <input type="number" class="tra_invoice_shipping form-control" step="any" value="0" onkeyup="traInvoiceAmountCalc(this)" onchange="traInvoiceAmountCalc(this)" />
                        </div>
                        <div class="tra_invSum_line">
                            <label>Tax:</label>
                            <input type="text" class="tra_invoice_tax form-control" value="0" onkeyup="traInvoiceAmountCalc(this)" onchange="traInvoiceAmountCalc(this)" />
                        </div>
                        <div class="tra_invSum_line">
                            <label class="tra_invoice_totalLabel">Total:</label>
                            <span class="tra_invoice_total">0</span>
                        </div>
                    </div>
                </div>
            </div>

            <div id="traInvoice2" class="tra_invoice borderRadius shadow-normal">
                <span class="h4" onclick="toggleActive(this, '-1', false, false)">QuickBooks Account 2 <div class="invoiceToolbar"><a href="#">Clone</a><a href="#">Reset</a></div> </span>
                <div class="tra_invoice_body">
                    ...
                </div>
            </div>

            <div id="traInvoice3" class="tra_invoice borderRadius shadow-normal">
                <span class="h4" onclick="toggleActive(this, '-1', false, false)">QuickBooks Account 3 <div class="invoiceToolbar"><a href="#">Clone</a><a href="#">Reset</a></div></span>
                <div class="tra_invoice_body">
                    ...
                </div>
            </div>

            <div id="traInvoice4" class="tra_invoice borderRadius shadow-normal">
                <span class="h4" onclick="toggleActive(this, '-1', false, false)">QuickBooks Account 4 <div class="invoiceToolbar"><a href="#">Clone</a><a href="#">Reset</a></div></span>
                <div class="tra_invoice_body">
                    ...
                </div>
            </div>
        </div>

        <asp:Button ID="butSaveTransfer" runat="server" Text="Initiate Transfer" CssClass="btn AlignCenter btn-primary btn-glow" />
    </div>
</asp:Content>
