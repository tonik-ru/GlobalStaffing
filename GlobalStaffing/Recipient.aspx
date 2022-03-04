<%@ Page Title="Address Book" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Recipient.aspx.vb" Inherits="GlobalStaffing.Recipient" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page_top_wTabs">
        <div class="container">
            <div class="content_title wBtn">
                <h2><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Address Book") %></h2>
                <a href="javascript:void(0)" id="butAddNew" onclick="gridEditRow(this, -1, 0, 800)" data-title="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Recipient") %>" class="btn btn-primary btn-w2 btn-glow btn-lg" data-load="autocompleteActions"><svg class="icon-add-plus"><use xlink:href="/ui/public/content/icons/icons.svg#icon-add-plus"></use></svg><span class="mdn"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add Recipient") %></span></a>
            </div>

            <div class="switch_tabs">
                <a class="switch_tab active" data-id="sw_ab" href="/Recipient"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Address Book") %></a>
                <a class="switch_tab" data-id="sw_customers" href="/Profile/Income"><%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Customers") %></a>
            </div>
        </div>
    </div>

    <div class="container page_main clearfix">
        <div class="switch_tabs_component">
            <div class="switch_tabs_content">
                <div id="sw_ab" class="switch_tab_box active">
                    <div Class="grid_regular borderRadius shadow-normal">
                        <div class="recSearchWrp mt-4">
                            <span data-icon="<svg class='icon-search-find'><use xlink:href='/ui/public/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/ui/public/content/icons/icons.svg#icon-search-find"></use></svg></span>
                            <input type="text" id="recSearch" class="recSearch form-control" onkeyup="searchTable('recipientsTable')" onpaste="searchTable('recipientsTable')" placeholder="<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pAddress") %>" autocomplete="off">
                        </div>

                        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        
                    </div>
                </div>
            </div>
        </div>
    </div>

    <script>
        rajaxSaveURL = "recipientsSave";
        rajaxEditURL = "recipientsEdit";
        rajaxRemoveURL = "recipientsRemove";

        /* EXTRA DICTIONARY RESOURCES FOR SPECIFIC PAGE */
        langdict.gh_expenseCategoryName = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "expenseCategoryName") %>";
        langdict.gh_vedorNameNew = "<%=GlobalStaffing.LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "vedorNameNew") %>";

        window.onload = function () {
            autocompleteActions();
        };


        function checkNewCat(box) {
            if (box.value == '-1') {
                var res = prompt(langdict.gh_expenseCategoryName, '');
                if (res != '' && res != null && res != undefined) {
                    box.options[box.selectedIndex].text = langdict.gl_New +': ' + res;
                    hCategory.value = res;
                }
                else
                    box.selectedIndex = 0;
            }

        }

        function checkNewVendor(box,text) {
            if (box.value == '-1') {
                var res = prompt(langdict.gh_vedorNameNew, text);
                if (res != '' && res != null && res != undefined) {
                    box.options[box.selectedIndex].text = langdict.gl_New + ': ' + res;
                    hVendor.value = res;
                }
                else
                    box.selectedIndex = 0;
            }

        }

        function sort(column, direction) {
            window.location.href = '\Recipient?sortcol=' + column + '&sortdir=' + direction; 
        }

    </script>
</asp:Content>
