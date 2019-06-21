<%@ Page Title="Transactions" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Transactions.aspx.vb" Inherits="GlobalStaffing.Transactions" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="content_title">
        <h2><%: Title %></h2>
    </div>

    <asp:UpdatePanel ID="updTransaction" runat="server">
    <ContentTemplate>

        
        <asp:HiddenField ID="hTabActive" runat="server" />
        <asp:HiddenField ID="hAction" runat="server" EnableViewState="False" />
        <asp:HiddenField ID="hActionValue" runat="server" EnableViewState="False" />
        
        <asp:HiddenField ID="hTransactionID" runat="server" EnableViewState="False" />
        <asp:HiddenField ID="hInvoiceType" runat="server" EnableViewState="False" />
        

        <div class="switch_tabs_component">
            <div class="switch_tabs">
                <a class="switch_tab <%=If(hTabActive.Value = "Schedule", "active", "")%>" data-id="sw_schedule">Scheduled</a>
                <a class="switch_tab <%=If(hTabActive.Value = "Debit", "active", "")%>" data-id="sw_debit">Credit/Debits</a>
            </div>

            <div class="switch_tabs_content">
                <div id="sw_schedule" class="switch_tab_box <%=If(hTabActive.Value = "Schedule", "active", "")%>">
                    <div class="row scheduleBoxWrp">
                        <div class="col col-sm-4">
                            <div class="form-group">
                                <label for="exampleInputEmail1">From:</label>
                                <asp:TextBox ID="txtScheduleFromDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="From date..." autocomplete="off"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col col-sm-4">
                            <div class="form-group">
                                <label for="exampleInputEmail1">To:</label>
                                <asp:TextBox ID="txtScheduleToDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="To date..." autocomplete="off"></asp:TextBox>
                            </div>
                        </div>
                        <div class="col col-sm-4">
                            <div class="form-group">
                                <label for="exampleInputEmail1">Receipient:</label>
                                <asp:DropDownList ID="choScheduleProfile" runat="server" class="form-control"></asp:DropDownList>
                            </div>
                        </div>
                    </div>

                    <button type="button" value="Search" onclick="search(1);" class="btn btn-primary">Search</button>
                </div>

                <div id="sw_debit" class="switch_tab_box <%=If(hTabActive.Value = "Debit", "active", "")%>">
                    Type <div style="width:300px;"><asp:DropDownList ID="cboType" runat="server" ></asp:DropDownList></div>
                    From <div style="width:300px;"><asp:TextBox ID="txtFromDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="From date..." autocomplete="off"></asp:TextBox></div>
                    To <div style="width:300px;"><asp:TextBox ID="txtToDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="To date..." autocomplete="off"></asp:TextBox></div>
                    Receipient <asp:DropDownList ID="cboProfile" runat="server" ></asp:DropDownList>
                    Status <asp:DropDownList ID="cboStatus" runat="server" ></asp:DropDownList>
                    Invoice <asp:DropDownList ID="cboInvoice" runat="server" ></asp:DropDownList>
                    <button type="button" value="Search" onclick="search(2);">Search</button>
                </div>
            </div>
        </div>

    </ContentTemplate>
    </asp:UpdatePanel>

    <div id="divResult">
    </div>          

    <script>
        function download(type) {
            document.getElementById('<%=hAction.ClientID%>').value = 'download';
            document.getElementById('<%=hActionValue.ClientID%>').value = type;
            __doPostBack('','');
/*
            head.ready(["jquery"], function () {
                var frm =$(document.forms[0]).clone();
                $(document.body).append(frm);
                frm.action = path;
                frm.target = "_blank";
                frm.name = "download";

                console.log(frm.action);
                console.log(frm.target);
                debugger;
                frm.submit();
                debugger;
                $(document.body).remove(frm);
            });*/
        }

        function showInvoice(type, id, amount, transactionID) {
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=renderInvoice",
                    data: { type : type, id : id },
                    success: function (data) {
                        var content = "<div class='editModuleBody'><form id='frmEdit' name='frmEdit'><input type='hidden' id='hTransaction' name='hTransaction' value='" + transactionID + "'/><input type='hidden' id='hamount' name='hamount' value='" + amount + "'/><input type='hidden' id='htype' name='htype' value='" + type + "'/>" + data + "</form></div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='popupSaveInvoice()' class='btn btn-primary'>Save</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>"; 
                        overlayBox.setup({
                            content: content,
                            width: 1000,
                            customclass: "editModule passChange",
                            title: "Invoice"
                        });                       
                    },
                    error: function (data) {
                        alert("RED BOX" + data.responseText);
                    }
                });
            });
            return false
        }

        function search(type) {
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=search&type=" + type,
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        document.getElementById("divResult").innerHTML = data;
                    },
                    error: function (data) {
                        alert("RED BOX" + data.responseText);
                    }
                });
            });
        }

        function popupSaveInvoice() {
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=saveInvoice",
                    data:  $(document.forms['frmEdit']).serialize(),
                    success: function (data) {
                        alert("GREEN BOX");
                    },
                    error: function (data) {
                        alert("RED BOX" + data.responseText);
                    }
                });
            });
            return false
        }


        function editNote(note, id) {
            document.getElementById("<%=hTransactionID.ClientID %>").value = id;
            document.getElementById("txtNote").value = note;

            openModal("note");
        }
        function saveNote(type) {
            document.getElementById("<%=hActionValue.ClientID %>").value = document.getElementById("txtNote").value;

            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=savenote",
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        alert("GREEN BOX");
                    },
                    error: function (data) {
                        alert("RED BOX" + data.responseText);
                    }
                });
            });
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



    </script>
</asp:Content>
