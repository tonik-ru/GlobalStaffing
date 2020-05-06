<%@ Page Title="Cashflow" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Cashflow.aspx.vb" Inherits="GlobalStaffing.Cashflow" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <asp:UpdatePanel ID="updTransaction" runat="server">
    <ContentTemplate>

        
        <asp:HiddenField ID="hTabActive" runat="server" />
        <asp:HiddenField ID="hCustomerID" runat="server" ClientIDMode="Static" />

        <div class="page_top_wTabs">
            <div class="container">
                <div class="content_title wMod">
                    <div class="fl cl">
                        <h2 class="fl cl"><%: Title %></h2>
                    </div>
                </div>
                <div class="switch_tabs">
                    <a class="switch_tab <%=If(hTabActive.Value = "Earning", "active", "")%>" data-id="sw_earning">Earnings</a>
                    <a class="switch_tab <%=If(hTabActive.Value = "Payout", "active", "")%>" data-id="sw_Payout">Commission Payout</a>
                </div>
            </div>
        </div>

        <div class="container page_main clearfix">
            <div class="switch_tabs_component">

                <div class="switch_tabs_content">
                    <div id="sw_Payout" class="switch_tab_box <%=If(hTabActive.Value = "Payout", "active", "")%>">
                        <div class="row tight scheduleBoxWrp">
                            <div class="col col-sm-4">
                                <div class="form-group">
                                    <label for="exampleInputEmail1">From:</label>
                                    <asp:TextBox ID="txtScheduleFromDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="From date..." autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                </div>
                            </div>
                            <div class="col col-sm-4">
                                <div class="form-group">
                                    <label for="exampleInputEmail1">To:</label>
                                    <asp:TextBox ID="txtScheduleToDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="To date..." autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                </div>
                            </div>
                            <div class="col col-sm-4">
                                <div class="form-group">
                                    <label for="exampleInputEmail1">Recipient:</label>
                                    <asp:DropDownList ID="choScheduleProfile" runat="server" class="form-control" ClientIDMode="Static"></asp:DropDownList>
                                </div>
                            </div>
                        </div>

                        <button type="button" value="Search" onclick="search(1);" class="btn btn-primary round btn-lg btn-glow trans_acBtn">Search</button>
                        <div id="divResultPayout" class="trans_results"></div>
                    </div>

                    <div id="sw_earning" class="switch_tab_box <%=If(hTabActive.Value = "Earning", "active", "")%>">
                        <div class="row tight scheduleBoxWrp">
                            <div class="col col-sm-4">
                                <div class="form-group">
                                    <label for="exampleInputEmail1">From:</label>
                                    <asp:TextBox ID="txtFromDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="From date..." autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                </div>
                            </div>
                            <div class="col col-sm-4">
                                <div class="form-group">
                                    <label for="exampleInputEmail1">To:</label>
                                    <asp:TextBox ID="txtToDate" runat="server" CssClass="tinydatepicker-init form-control" placeholder="To date..." autocomplete="off" ClientIDMode="Static"></asp:TextBox>
                                </div>
                            </div>
                            <div class="col col-sm-4">
                                <div class="form-group">
                                    <label for="exampleInputEmail1">Customer:</label>
                                    <asp:TextBox ID="txtCustomer" runat="server" CssClass="form-control" placeholder="Search customers" onkeyup='searchAutoComplete(this, "/api/Site/cashflowSearchSuggest")' onpaste='searchAutoComplete(this, "/api/Site/cashflowSearchSuggest")' autocomplete="off" TextMode="SingleLine" ClientIDMode="Static"></asp:TextBox>
                                </div>
                            </div>
                        </div>

                        <button type="button" value="Search" onclick="search(2);" class="btn btn-primary round btn-lg btn-glow trans_acBtn">Search</button>
                        <div id="divResultEarning" class="trans_results"></div>    
                    </div>
                </div>
            </div>
        </div>

    </ContentTemplate>
    </asp:UpdatePanel>

    <div id="divResult">
    </div> 

    <script>
        var searchTmr;
        function search(type) {
            head.ready(["jquery"], function () {
                loading ? loading.classList.add("visible") : void 0;

                $.ajax({
                    type: "POST",
                    url: "/api/Site/cashflowSearch?type=" + type,
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        if (type == 1) {
                            document.getElementById("divResultPayout").innerHTML = data;
                            document.getElementById("divResultPayout").scrollIntoView({ behavior: 'smooth' });
                        } else if (type == 2) {
                            document.getElementById("divResultEarning").innerHTML = data;
                            document.getElementById("divResultEarning").scrollIntoView({ behavior: 'smooth' });
                        }
                        qTipLoad();

                        clearTimeout(searchTmr);
                        if (document.getElementsByClassName('progress-bar').length > 0) {
                            searchTmr = setTimeout(function () {search(type,0)}, 30000);
                        }
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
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

         document.addEventListener("DOMContentLoaded", function(event) {
            search(2);
         });
    </script>
</asp:Content>
