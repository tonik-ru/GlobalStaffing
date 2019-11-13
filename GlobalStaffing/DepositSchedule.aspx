<%@ Page Title="Recurring Deposits" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="DepositSchedule.aspx.vb" Inherits="GlobalStaffing.DepositSchedule" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script src="https://cdn.plaid.com/link/v2/stable/link-initialize.js"></script>


    <div class="content_title">
        <h2><%: Title %></h2>
    </div>

    <asp:UpdatePanel ID="updTransaction" runat="server">
    <ContentTemplate>

        <asp:HiddenField ID="hTabActive" runat="server" />

        <div class="switch_tabs_component">
            <div class="switch_tabs">
                <a class="switch_tab <%=If(hTabActive.Value = "Transfers", "active", "")%>" data-id="sw_Transfers" href="javascript:void(search(1))">Transfers</a>
                <a class="switch_tab <%=If(hTabActive.Value = "Deposits", "active", "")%>" data-id="sw_Deposits" href="javascript:void(search(1))">Deposits</a>
                <a class="switch_tab <%=If(hTabActive.Value = "Links", "active", "")%>" data-id="sw_Links" href="javascript:void(search(2))">Banks</a>
            </div>

            <div Class="grid_regular borderRadius shadow-normal">
                <div class="switch_tabs_content">
                    <div id="sw_Links" class="switch_tab_box <%=If(hTabActive.Value = "Links", "active", "")%>">
                        <div class="title-withbtn">
                            <h2>Banks</h2>
                            <a href="javascript:void(0)" id="butAddNewLink" onclick="gridEditRow(this, 'link-1', 0, 980);" data-title="Add Link" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Add Link</a>
                        </div>
                        <div id="divResultLinks" class="trans_results"></div>
                    </div>

                    <div id="sw_Deposits" class="switch_tab_box <%=If(hTabActive.Value = "Deposits", "active", "")%>">
                        <div class="title-withbtn">
                            <h2>Deposits</h2>
                            <a href="javascript:void(0)" id="butAddNewDepositB" onclick="gridEditRow(this, 'depositB-1', 0, 600);" data-title="Add Bank Deposit" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Add Bank Deposit</a>
                            <a href="javascript:void(0)" id="butAddNewDepositW" onclick="gridEditRow(this, 'depositW-1', 0, 600);" data-title="Add Wallet Deposit" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Add Wallet Deposit</a>
                        </div>
                        <div class="recSearchWrp">
                            <span data-icon="<svg class='icon-search-find'><use xlink:href='/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/content/icons/icons.svg#icon-search-find"></use></svg></span>
                            <input type="text" id="recSearch" class="form-control" onkeyup="searchRecipients()" onpaste="searchRecipients()" placeholder="Search...">
                        </div>
                        <div id="divResultDeposits" class="trans_results"></div>    
                    </div>

                    <div id="sw_Transfers" class="switch_tab_box <%=If(hTabActive.Value = "Transfers", "active", "")%>">
                         <div class="row tight scheduleBoxWrp">
                            <div class="col col-sm-4">
                                <div class="form-group">
                                    <label for="exampleInputEmail1">From:</label>
                                    <asp:TextBox ID="txtTransferFromDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="From date..." autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                </div>
                            </div>
                            <div class="col col-sm-4">
                                <div class="form-group">
                                    <label for="exampleInputEmail1">To:</label>
                                    <asp:TextBox ID="txtTransferToDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="To date..." autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                </div>
                            </div>
                        </div>
                        <button type="button" value="Search" onclick="search(3);" class="btn btn-primary round btn-lg btn-glow trans_acBtn">Search</button>

                        <div class="recSearchWrp">
                            <span data-icon="<svg class='icon-search-find'><use xlink:href='/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/content/icons/icons.svg#icon-search-find"></use></svg></span>
                            <input type="text" id="transferSearch" class="form-control" onkeyup="searchRecipients()" onpaste="searchRecipients()" placeholder="Search...">
                        </div>
                        <div id="divResultTransfers" class="trans_results"></div>
                    </div>
                </div>
            </div>
        </div>

    </ContentTemplate>
    </asp:UpdatePanel>

        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>   

    <script type="text/javascript">
        function search(type) {
            head.ready(["jquery"], function () {
                loading ? loading.classList.add("visible") : void 0;

                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=search&type=" + type,
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        if (type == 1) {
                            document.getElementById("divResultDeposits").innerHTML = data;
                            document.getElementById("divResultDeposits").scrollIntoView({ behavior: 'smooth' });
                        } else if (type == 2) {
                            document.getElementById("divResultLinks").innerHTML = data;
                            document.getElementById("divResultLinks").scrollIntoView({ behavior: 'smooth' });
                        } else if (type == 3) {
                            document.getElementById("divResultTransfers").innerHTML = data;
                            document.getElementById("divResultTransfers").scrollIntoView({ behavior: 'smooth' });
                        }
                        qTipLoad();
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        var errorBox = document.querySelector(".divError");
                        var errorData = JSON.parse(data.responseText);
                        if (errorBox) {
                        var text = "";
                        for (let i = 0; i < errorData.length; i++) {
                            text += "<span class='errorBoxLine'>" + errorData[i].Value + "</span>";
                            var eID = errorData[i].ID;
                            if (eID != null && eID != "critical") {
                                console.log(eID)
                                if (document.getElementsByName(eID)[0]) {
                                    document.getElementsByName(eID)[0].classList.add("error");
                                }
                            }
                        }
                        if (errorBox.querySelector(".alert")) {
                            errorBox.querySelector(".alert").remove();
                        }
                        var contentEr = "<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + text + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>";
                        $(errorBox).prepend(contentEr)
                        //overlayBox.setsize();
                    }
                    }
                });
            });
        }
        document.addEventListener("DOMContentLoaded", function (event) {
            <%Select Case hTabActive.Value
                Case "Deposits"%>
                    search(1)
            <%  Case "Links"%>    
                    search(2)
            <%  Case "Transfers"%>    
                    search(3)
            <%End Select%>
         });


        function getBankAccounts(box) {
            var id = box.options[box.selectedIndex].value;
            var dynamicLoad = document.querySelector(".dynamicLoad");
            var dyLoader = document.querySelector(".dynamicContentLoader");

            if (dynamicLoad && dyLoader) { dynamicLoad.style.display = "none"; dyLoader.style.display = "table"; }
            getProfileBankAccounts(id, 'cboFrom', function () {
                var DepositsToBank = document.getElementById("DepositsToBank");
                if (DepositsToBank && DepositsToBank.checked) {
                    getProfileBankAccounts(id, 'cboTo', function () {
                        if (dynamicLoad && dyLoader) { dynamicLoad.style.display = "block"; dyLoader.style.display = "none"; }
                    });
                } else {
                    if (dynamicLoad && dyLoader) { dynamicLoad.style.display = "block"; dyLoader.style.display = "none"; }
                }
            });
        }

        var recSearchTmr;
        function searchRecipients() {
            clearTimeout(recSearchTmr);
            recSearchTmr = setTimeout(function() {
                var icon = document.querySelector(".recSearchWrp").querySelector("span");
                icon.innerHTML = "<div class='inlineLoader-small'></div>";
                var input, filter, table, tr, td, i, txtValue;
                input = document.getElementById("recSearch");
                filter = input.value.toUpperCase();
                table = document.getElementById("depositTable");
                tr = table.querySelector("tbody").getElementsByTagName("tr");

                // Loop through all table rows, and hide those who don't match the search query
                for (i = 0; i < tr.length; i++) {
                    td = tr[i].querySelectorAll("td");
                    var found = false;
                    tdsearch: for (a = 0; a < td.length; a++) {
                        if (td[a]) {
                            txtValue = td[a].textContent || td[a].innerText;
                            if (txtValue.toUpperCase().indexOf(filter) > -1) {
                            //tr[i].style.display = "";
                                found = true;
                                break tdsearch;
                            } else {
                            //tr[i].style.display = "none";
                                found = false;
                            }
                        } 
                    }
                    if (found) {
                        tr[i].style.display = "";
                    } else {
                        tr[i].style.display = "none";
                    }
                }
                setTimeout(function(){
                    icon.innerHTML = icon.getAttribute("data-icon");
                }, 100);
            }, 250);
        }

        function newAccount(sendWyreID, chainFunctionCall) {
          var handler = Plaid.create({
                clientName: 'Plaid Quickstart',
                env: '<%= GlobalStaffing.PlaidTokenController.PLAID_ENV %>',
                key: '<%= GlobalStaffing.PlaidTokenController.PLAID_PUBLIC_KEY %>',
                product: ['auth'],
                // Optional – use webhooks to get transaction and error updates
                //webhook: 'https://requestb.in',
                onLoad: function() {
                  // Optional, called when Link loads
                },
                onSuccess: function(public_token, metadata) {
                  // Send the public_token to your app server.
                  // The metadata object contains info about the institution the
                  // user selected and the account ID or IDs, if the
                  // Select Account view is enabled.
                  $.post(window.location.protocol + "//" + window.location.host + '/api/PlaidToken/RetrieveToken', {
                      public_token: public_token,
                      institution_id: metadata["institution"].institution_id,
                      institution_name: metadata["institution"].name,
                      accounts: metadata["accounts"],
                      sendWyreID: sendWyreID,
                      customerID: <%=GlobalStaffing.SessionBasket.CurrentVisitor.ActiveCustomer.ID %>
                  }).done(function( data ) {
                    eval(chainFunctionCall.replace(/~/g, '"'));
                  });
                },
              onExit: function (err, metadata) {
                  console.log(err);
                  // The user exited the Link flow.
                  if (err != null) {
                    // The user encountered a Plaid API error prior to exiting.
                  }
                  // metadata contains information about the institution
                  // that the user selected and the most recent API request IDs.
                  // Storing this information can be helpful for support.
                },
                onEvent: function(eventName, metadata) {
                  // Optionally capture Link flow events, streamed through
                  // this callback as your users connect an Item to Plaid.
                  // For example:
                  // eventName = "TRANSITION_VIEW"
                  // metadata  = {
                  //   link_session_id: "123-abc",
                  //   mfa_type:        "questions",
                  //   timestamp:       "2017-09-14T14:42:19.350Z",
                  //   view_name:       "MFA",
                  // }
                }
            })

            handler.open();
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
    </script>
</asp:Content>
