<%@ Page Title="Proxies" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Proxies.aspx.vb" Inherits="GlobalStaffing.Proxies" %>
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
                    <a class="switch_tab <%=If(hTabActive.Value = "Status", "active", "")%>" data-id="sw_Status">Status</a>
                    <a class="switch_tab <%=If(hTabActive.Value = "Assignment", "active", "")%>" data-id="sw_Assignment">Assignment</a>
                </div>
            </div>
        </div>

        <div class="container page_main clearfix">
            <div class="switch_tabs_component">

                <div class="switch_tabs_content">
                    <div id="sw_Status" class="switch_tab_box <%=If(hTabActive.Value = "Status", "active", "")%>">
                        <div class="row tight scheduleBoxWrp">
                            <div class="col col-sm-4">
                                <div class="form-group">
                                    <label for="exampleInputEmail1">Status:</label>
                                    <asp:DropDownList ID="cboStatus" runat="server"  CssClass="form-control">
                                        <asp:ListItem Value="0" Text="Any"></asp:ListItem>
                                        <asp:ListItem Value="2" Text="Bad"></asp:ListItem>
                                        <asp:ListItem Value="1" Text="Good"></asp:ListItem>
                                    </asp:DropDownList> 
                                </div>
                            </div>
                        </div>

                        <button type="button" value="Search" onclick="search(1);" class="btn btn-primary round btn-lg btn-glow trans_acBtn">Search</button>
                        <div id="divResultStatus" class="trans_results"></div>
                    </div>

                    <div id="sw_Assignment" class="switch_tab_box <%=If(hTabActive.Value = "Assignment", "active", "")%>">
                        <div class="row tight scheduleBoxWrp">
                            <div class="col col-sm-4">
                                <div class="form-group">
                                    <label for="exampleInputEmail1">Customer:</label>
                                    <asp:TextBox ID="txtCustomer" runat="server" CssClass="form-control" placeholder="Search customers" onkeyup="gsContextMenu(this, event)" onpaste="gsContextMenu(this, event)" data-search="true" data-url="/api/Site/cashflowSearchSuggest" data-update="hCustomerID" data-selectclose="true" autocomplete="off" TextMode="SingleLine" ClientIDMode="Static"></asp:TextBox>
                                </div>
                            </div>
                        </div>

                        <button type="button" value="Search" onclick="search(2);" class="btn btn-primary round btn-lg btn-glow trans_acBtn">Search</button>
                        <div id="divResultAssignment" class="trans_results"></div>    
                    </div>
                </div>
            </div>
        </div>

    </ContentTemplate>
    </asp:UpdatePanel>

    <div class="container page_main clearfix">
        <div Class="grid_regular borderRadius shadow-normal">
            <div class="title-withbtn">
                    <h2><%: Title %></h2>
                </div>

            <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        

        </div>
    </div>
    <script>
        var searchTmr;
        function search(type) {
            head.ready(["jquery"], function () {
                loading ? loading.classList.add("visible") : void 0;

                $.ajax({
                    type: "POST",
                    url: "/api/Site/proxySearch?type=" + type,
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        if (type == 1) {
                            document.getElementById("divResultStatus").innerHTML = data;
                            document.getElementById("divResultStatus").scrollIntoView({ behavior: 'smooth' });
                        } else if (type == 2) {
                            document.getElementById("divResultAssignment").innerHTML = data;
                            document.getElementById("divResultAssignment").scrollIntoView({ behavior: 'smooth' });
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

        function saveProxy(obj, id, exid, type) {
            var box = document.getElementById("txtProxy" + id);
            var parentBox = box.closest(".proxies_actions");
            box.removeAttribute("disabled");
            parentBox.classList.remove("disabled");
            obj.setAttribute("disabled", "disabled");
            obj.innerHTML = '<span>saving...</span>';

            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/proxySaveItem?id=" + id + '&value=' + box.value,
                    data: null,
                    success: function (data) {
                        obj.removeAttribute("disabled");
                        obj.innerHTML = "<span>Save</span>";
                    },
                    error: function (data) {
                        var errorBox = document.querySelector(".editModuleBody");
                        var errorData = data;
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
                        }
                        parentBox.classList.remove("disabled");
                        box.removeAttribute("disabled");
                        obj.removeAttribute("disabled");
                        obj.innerHTML = "<span>Save</span>";
                    }
                });
            });

        }

        function testProxy(obj, id) {
            var box = document.getElementById("txtProxy" + id);
            var parentBox = box.closest(".proxies_actions");
            box.removeAttribute("disabled");
            parentBox.classList.remove("disabled");
            obj.setAttribute("disabled", "disabled");
            obj.innerHTML = '<div class="inlineLoader-small"></div>';
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/proxyCheckProxy?id=" + id + "&proxy=" + box.value,
                    data: null,
                    success: function (data) {
                        if (data == 'True') {
                            obj.innerHTML = '<svg class="icon-checkmark-round text-success"><use xlink:href="/content/icons/icons.svg#icon-checkmark-round"></use></svg>';
                            obj.setAttribute("data-tooltip", "Your proxy is working correctly.");
                            obj.closest("table").querySelector(".statusTD").innerHTML = "<span class='statusBadge'><svg class='icon-circle text-success'><use xlink:href='/content/icons/icons.svg#icon-circle'></use></svg>Good</span>";
                            qTipLoad();
                        } else {
                            obj.innerHTML = '<svg class="icon-exclamation-triangle text-danger"><use xlink:href="/content/icons/icons.svg#icon-exclamation-triangle"></use></svg>';
                            obj.setAttribute("data-tooltip", "There was a problem with your proxy. Check your proxy and try again.");
                            obj.closest("table").querySelector(".statusTD").innerHTML = "<span class='statusBadge'><svg class='icon-circle text-danger'><use xlink:href='/content/icons/icons.svg#icon-circle'></use></svg>Bad</span>";
                            qTipLoad();
                        }
                        obj.removeAttribute("disabled");
                    }
                });
            });

        }

        function resetProxyTest(x) {
            var par = x.closest(".proxies_actions").querySelector(".proxies_check");
            par.innerHTML = par.getAttribute("data-icon");
        }
    </script>
</asp:Content>