<%@ Page Title="Proxies" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Proxies.aspx.vb" Inherits="GlobalStaffing.Proxies" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <style>
        input.rightAligned {
          direction:rtl;
          overflow:hidden;
          text-align:right;
        }
        input.rightAligned:not(:focus) {
          direction:rtl;
          text-align: left;
          unicode-bidi: plaintext;
          text-overflow: ellipsis;
        }
    </style>

    <asp:UpdatePanel ID="updTransaction" runat="server">
    <ContentTemplate>
        <asp:HiddenField ID="hTabActive" runat="server"  ClientIDMode="Static" />
        <asp:HiddenField ID="hCustomerID" runat="server" ClientIDMode="Static" />
        <asp:HiddenField ID="hCustomerName" runat="server" ClientIDMode="Static" />

        <div class="page_top_wTabs">
            <div class="container">
                <div class="content_title wMod">
                    <div class="fl cl">
                        <h2 class="fl cl"><%: Title %></h2>
                    </div>
                </div>
                <div class="switch_tabs w100">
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


    <script>

        /* EXTRA DICTIONARY RESOURCES FOR SPECIFIC PAGE */
        langdict.gl_RefreshToken = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Refresh Token") %>";
        langdict.gl_lblTitle = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "removeAccountTitle")%>';
        langdict.gh_removeProxyText = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "removeProxyText")%>';
        langdict.gl_NewProxyZone = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "New Proxy Zone")%>';
        langdict.gl_NewProxy = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "New Proxy")%>';
        langdict.gh_ProxyNameEnter = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "ProxyNameEnter")%>';
        langdict.gh_ProxyNameURLEnter = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "ProxyNameURLEnter")%>';
        langdict.gh_ProxyWorking = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "ProxyWorking")%>';
        langdict.gh_ProxyProblem = '<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "ProxyProblem")%>';


        function proxyRemovePre(proxID, groupID) {
            var content = "<div class='editModuleBody'><span class='h6 mt-3 db'>"+ langdict.gh_removeProxyText +"</span></div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='proxyRemove(\"" + proxID + "\")' class='btn btn-danger danger'>"+ langdict.gl_Remove +"</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>"+ langdict.gl_Cancel +"</a> </div>";
            overlayBox.setup({
                content: content,
                width: 500,
                customclass: "editModule text-center",
                title: langdict.gl_lblTitle,
                modal: false,
                hideX: true,
            });
        }

        function proxyRemove(id) {
            loading ? loading.classList.add("visible") : void 0;

            postAjax("/api/Site/proxyRemove?", { id: id }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                overlayBoxClose();
                let delRow = x0("[data-rowid='" + id + "']");
                if (delRow) {
                    delRow.remove();
                }
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }

        function addZone(customerID, defaultValue) {
            popIt('form', 'single', 450, langdict.gl_NewProxyZone, {
                icon: "<svg class='icon-exchange' style='fill:#214ee2;'><use xlink:href='/Content/icons/icons.svg#icon-exchange'></use></svg>",
                text: langdict.gh_ProxyNameEnter,
                input: [{ id: "txtZoneName", class: "form-control AlignCenter w100 required ", value: defaultValue, fancy: true, placeholder: langdict.gl_pName }],
                footlink: [{ name: langdict.gl_Create, onclick: "createZone(" + customerID + ")" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }],
            });

        }

        function createZone(customerID) {
            const e1 = document.getElementById("txtZoneName");
            if (e1.value != "") {
                executePost({
                    send: [{ action: "proxyCreateZone", customerID: customerID, name: e1.value }],
                    success: [{ "populateZone": "data" }]
                });
            } else {
                e1 ? e1.classList.add("error") : void 0;
                return false;
            }
        }

        function populateZone(data) {
            overlayBoxClose();
            $("#cashflowEarnings tbody").prepend(data);
            highlightArea(true, $("#cashflowEarnings tbody > tr.gridRow:last")[0]);
        }

        function addProxy(zoneID, el, customerID) {
            x0(".n_prox_tmp") ? x0(".n_prox_tmp").classList.remove("n_prox_tmp") : void 0;
            el ? el.closest("tr").classList.add("n_prox_tmp") : void 0;
            popIt('form', 'single', 450, langdict.gl_NewProxy, {
                icon: "<svg class='icon-exchange' style='fill:#214ee2;'><use xlink:href='/Content/icons/icons.svg#icon-exchange'></use></svg>",
                text: langdict.gh_ProxyNameURLEnter,
                input: [{ id: "txtProxyName", class: "form-control AlignCenter w100 required ", placeholder: langdict.gl_pName, fancy: true }, { id: "txtProxyURL", class: "form-control AlignCenter w100 required ", placeholder: langdict.gl_URL, fancy: true }],
                footlink: [{ name: langdict.gl_Create, onclick: "createProxy(" + zoneID + ", " + customerID + ")" }, { name: langdict.gl_Cancel, onclick: "overlayBoxClose()", class: "btn btn-danger" }],
            });

        }

        function createProxy(zoneID,customerID) {
            const e1 = document.getElementById("txtProxyName");
            const e2 = document.getElementById("txtProxyURL");
            if (e1.value != "" && e2.value != "") {
                executePost({
                    send: [{ action: "proxyCreateProxy", zoneID: zoneID, name: e1.value, bpurl: e2.value, customerID: customerID}],
                    success: [{ "populateProxy": "data" }]
                });
            } else {
                e1 ? e1.classList.add("error") : void 0;
                return false;
            }
        }

        function populateProxy(data) {
            let tmpT = x0(".n_prox_tmp");
            if (tmpT) {
                $(tmpT).next("tr").find("table tbody").prepend(data);
                tmpT ? tmpT.classList.remove("n_prox_tmp") : void 0;
            }
            overlayBoxClose();
        }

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
            obj.innerHTML = '<span>'+ langdict.gl_Saving +'</span>';

            var name = document.getElementById("hName" + id).value;
            name = prompt("Name", name);

            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/proxySaveItem?id=" + id + '&value=' + box.value + '&name=' + name,
                    data: null,
                    success: function (data) {
                        obj.removeAttribute("disabled");
                        obj.innerHTML = "<span>"+ langdict.gl_Save +"</span>";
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
                            var contentEr = "<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>"+ langdict.ge_Oops +"</strong><br>" + text + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>";
                            $(errorBox).prepend(contentEr)
                        }
                        parentBox.classList.remove("disabled");
                        box.removeAttribute("disabled");
                        obj.removeAttribute("disabled");
                        obj.innerHTML = "<span>" + langdict.gl_Save + "</span>";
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

            var name = document.getElementById("hName" + id).value;
            name = prompt("Name", name);

            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/proxyCheckProxy?id=" + id + "&proxy=" + box.value + '&name=' + name,
                    data: null,
                    success: function (data) {
                        if (data == 'True') {
                            obj.innerHTML = '<svg class="icon-checkmark-round text-success"><use xlink:href="/content/icons/icons.svg#icon-checkmark-round"></use></svg>';
                            obj.setAttribute("data-tooltip", langdict.gh_ProxyWorking);
                            if (obj.closest("table").querySelector(".statusTD")) {
                                obj.closest("table").querySelector(".statusTD").innerHTML = "<span class='statusBadge'><svg class='icon-circle text-success'><use xlink:href='/content/icons/icons.svg#icon-circle'></use></svg>Good</span>";
                            }
                            qTipLoad();
                        } else {
                            obj.innerHTML = '<svg class="icon-exclamation-triangle text-danger"><use xlink:href="/content/icons/icons.svg#icon-exclamation-triangle"></use></svg>';
                            obj.setAttribute("data-tooltip", langdict.gh_ProxyProblem);
                            if (obj.closest("table").querySelector(".statusTD")) {
                                obj.closest("table").querySelector(".statusTD").innerHTML = "<span class='statusBadge'><svg class='icon-circle text-danger'><use xlink:href='/content/icons/icons.svg#icon-circle'></use></svg>Bad</span>";
                            }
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