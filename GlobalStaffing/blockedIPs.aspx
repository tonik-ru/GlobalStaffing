<%@ Page Title="Blocked IPs" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="blockedIPs.aspx.vb" Inherits="GlobalStaffing.blockedIPs" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script>
        function unblockUser(el, id) {
            loading ? loading.classList.add("visible") : void 0;

            postAjax("/api/Site/usersUnblock?", { userid: id }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                overlayBoxClose();
                alert('do something')
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }

    </script>

    <asp:HiddenField ID="hTabActive" runat="server"  ClientIDMode="Static" />

    <div class="page_top_wTabs">
        <div class="container">
            <div class="content_title wMod">
                <div class="fl cl">
                    <h2 class="fl cl"><%: Title %></h2>
                </div>
            </div>
            <div class="switch_tabs">
                <a class="switch_tab <%=If(hTabActive.Value = "userBlock", "active", "")%>" data-id="sw_User">User Blocks</a>
                <a class="switch_tab <%=If(hTabActive.Value = "tempBlock", "active", "")%>" data-id="sw_Temp">Temporary Blocks</a>
            </div>
        </div>
    </div>

    <div class="container page_main clearfix">
        <div class="switch_tabs_component">

            <div class="switch_tabs_content">
                <div id="sw_User" class="switch_tab_box <%=If(hTabActive.Value = "userBlock", "active", "")%>">
                    <div id="divResultUser" class="trans_results" runat="server"></div>
                </div>
                <div id="sw_Temp" class="switch_tab_box <%=If(hTabActive.Value = "tempBlock", "active", "")%>">
                    <div id="divResultTempBlock" class="trans_results" runat="server"></div>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
