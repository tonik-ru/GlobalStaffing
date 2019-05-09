<%@ Page Title="Transactions" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Transactions.aspx.vb" Inherits="GlobalStaffing.Transactions" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <h2><%: Title %></h2>

    <asp:UpdatePanel ID="updTransaction" runat="server">
    <ContentTemplate>

        
        <asp:HiddenField ID="hTabActive" runat="server" />
        <asp:HiddenField ID="hAction" runat="server" EnableViewState="False" />
        <asp:HiddenField ID="hActionValue" runat="server" EnableViewState="False" />
        
        <asp:HiddenField ID="hTransactionID" runat="server" EnableViewState="False" />
        <asp:HiddenField ID="hInvoiceType" runat="server" EnableViewState="False" />
        


        <nav>
          <div class="nav nav-tabs" id="nav-tab" role="tablist">
            <a class="nav-item nav-link <%=If(hTabActive.Value = "Schedule", "active", "")%>" id="nav-Scheduled-tab" data-toggle="tab" href="#nav-Scheduled" role="tab" aria-controls="nav-Scheduled" aria-selected="true">Scheduled</a>
            <a class="nav-item nav-link <%=If(hTabActive.Value = "Debit", "active", "")%>" id="nav-Debits-tab" data-toggle="tab" href="#nav-Debits" role="tab" aria-controls="nav-Debits" aria-selected="false">Debits</a>
            <a class="nav-item nav-link <%=If(hTabActive.Value = "Credit", "active", "")%>" id="nav-Credits-tab" data-toggle="tab" href="#nav-Credits" role="tab" aria-controls="nav-Credits" aria-selected="false">Credits</a>
          </div>
        </nav>

        <div class="tab-content" id="nav-tabContent">
          <div class="tab-pane fade <%=If(hTabActive.Value = "Schedule", "show active", "")%>" id="nav-Scheduled" role="tabpanel" aria-labelledby="nav-Scheduled-tab">
                From <div style="width:300px;"><asp:TextBox ID="txtScheduleFromDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="From date..." autocomplete="off"></asp:TextBox></div>
                To <div style="width:300px;"><asp:TextBox ID="txtScheduleToDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="To date..." autocomplete="off"></asp:TextBox></div>
                Receipient <asp:DropDownList ID="choScheduleProfile" runat="server" ></asp:DropDownList>
                <asp:Button ID="butSearchSchedule" runat="server" Text="Search" />

                <div id="divSchedule" runat="server">
                </div>          
          </div>
          <div class="tab-pane fade <%=If(hTabActive.Value = "Debit", "show active", "")%>" id="nav-Debits" role="tabpanel" aria-labelledby="nav-Debits-tab">
                From <div style="width:300px;"><asp:TextBox ID="txtDebitsFromDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="From date..." autocomplete="off"></asp:TextBox></div>
                To <div style="width:300px;"><asp:TextBox ID="txtDebitsToDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="To date..." autocomplete="off"></asp:TextBox></div>
                Receipient <asp:DropDownList ID="cboDebitsProfile" runat="server" ></asp:DropDownList>
                Type <asp:DropDownList ID="cboDebitsType" runat="server" ></asp:DropDownList>
                Status <asp:DropDownList ID="cboDebitsStatus" runat="server" ></asp:DropDownList>
                Invoice <asp:DropDownList ID="cboDebitInvoice" runat="server" ></asp:DropDownList>
                <asp:Button ID="butSearchDebits" runat="server" Text="Search"/>

                <div id="divDebits" runat="server">
                </div>    
          </div>
          <div class="tab-pane fade <%=If(hTabActive.Value = "Credit", "show active", "")%>" id="nav-Credits" role="tabpanel" aria-labelledby="nav-Credits-tab">
                From <div style="width:300px;"><asp:TextBox ID="txtCreditsFromDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="From date..." autocomplete="off"></asp:TextBox></div>
                To <div style="width:300px;"><asp:TextBox ID="txtCreditsToDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="To date..." autocomplete="off"></asp:TextBox></div>
                Invoice <asp:DropDownList ID="cboCreditsInvoice" runat="server" ></asp:DropDownList>
                <asp:Button ID="butSearchCredits" runat="server" Text="Search" />

                <div id="divCredits" runat="server">
                </div>
          </div>
        </div>


    </ContentTemplate>
    </asp:UpdatePanel>

    <div id="divInvoice" class="modal fade" tabindex="-1" role="dialog" aria-labelledby="invoiceModalCenterTitle" aria-hidden="true">
      <div class="modal-dialog modal-dialog-centered" role="document">
        <div class="modal-content">
          <div class="modal-header">
            <h5 class="modal-title" id="invoiceModalCenterTitle">Attach Invoice</h5>
            <button type="button" class="close" data-dismiss="modal" aria-label="Close">
              <span aria-hidden="true">&times;</span>
            </button>
          </div>
          <div class="modal-body">
              <asp:FileUpload ID="txtFile" placeholder="Invoice File" runat="server" />
              <br />or <br />
              <asp:DropDownList ID="cboAddress" runat="server"></asp:DropDownList>
              <br />
              <asp:TextBox runat="server" ID="txtLine1Desc"  placeholder='Line 1...' />
              <asp:TextBox runat="server" ID="txtLine1Amount"  placeholder='Amount 1...' />
              <br />
              <asp:TextBox runat="server" ID="txtLine2Desc"  placeholder='Line 2...' />
              <asp:TextBox runat="server" ID="txtLine2Amount"  placeholder='Amount 2...' />
              <br />
              <asp:TextBox runat="server" ID="txtLine3Desc"  placeholder='Line 3...' />
              <asp:TextBox runat="server" ID="txtLine3Amount"  placeholder='Amount 3...' />
              <br />

          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-secondary" data-dismiss="modal">Cancel</button>
            <button type="button" class="btn btn-primary" onclick="saveInvoice()" data-dismiss="modal">Save changes</button>
          </div>
        </div>
      </div>
    </div>

    <div id="divNote" class="modal fade" tabindex="-1" role="dialog" aria-labelledby="noteModalCenterTitle" aria-hidden="true">
      <div class="modal-dialog modal-dialog-centered" role="document">
        <div class="modal-content">
          <div class="modal-header">
            <h5 class="modal-title" id="noteModalCenterTitle">Note</h5>
            <button type="button" class="close" data-dismiss="modal" aria-label="Close">
              <span aria-hidden="true">&times;</span>
            </button>
          </div>
          <div class="modal-body">
              <textarea cols="50" rows="3" id="txtNote" placeholder='Note...'></textarea>
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-secondary" data-dismiss="modal">Cancel</button>
            <button type="button" class="btn btn-primary" onclick="saveNote()" data-dismiss="modal">Save changes</button>
          </div>
        </div>
      </div>
    </div>


    <script>
        function openModal(x) {
            head.ready(["jquery"], function () {
                switch (x) {
                    case "invoice":
                        $('#divInvoice').modal();
                        break;
                    case "note":
                        $('#divNote').modal();
                        break;
                }
            });
        }

        function attachInvoice(type,id) {
            if (document.getElementById("divError"))
                document.getElementById("divError").innerHTML = '';

            document.getElementById("<%=hTransactionID.ClientID %>").value = id;
            document.getElementById("<%=hInvoiceType.ClientID %>").value = id;

            openModal("invoice");

        }
        function saveInvoice() {
            document.getElementById("<%=hAction.ClientID %>").value = "invoice";
            __doPostBack('', '');
        }

        function editNote(note, id) {
            document.getElementById("<%=hTransactionID.ClientID %>").value = id;
            document.getElementById("txtNote").value = note;

            openModal("note");
        }

        function saveNote() {
            document.getElementById("<%=hAction.ClientID %>").value = "note";
            document.getElementById("<%=hActionValue.ClientID %>").value =  document.getElementById("txtNote").value;
            __doPostBack('', '');
        }

        function assignDateFields() {
            var dateFields = document.querySelectorAll(".tinydatepicker-init");
            dateFields.forEach(function (field) {
                TinyDatePicker(field, { mode: 'dp-below' });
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
