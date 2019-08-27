<%@ Page Title="Recipients" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Recipient.aspx.vb" Inherits="GlobalStaffing.Recipient" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script>
    </script>


    <div Class="grid_regular borderRadius shadow-normal">
        <div class="title-withbtn">
            <h2><%: Title %></h2>
            <a href="javascript:void(0)" id="butAddNew" onclick="gridEditRow(this, -1, 0, 800)" data-title="Add Receiptant" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Add Recipient</a>
        </div>

        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        

    </div>

   
    <script>
        function checkNewCat(box) {
            if (box.value == '-1') {
                var res = prompt('Enter new name for EXPENSE category', '');
                if (res != '' && res != null && res != undefined) {
                    box.options[box.selectedIndex].text = 'new: ' + res;
                    hCategory.value = res;
                }
                else
                    box.selectedIndex = 0;
            }

        }

        function checkNewVendor(box,text) {
            if (box.value == '-1') {
                var res = prompt('Enter new Vendor name', text);
                if (res != '' && res != null && res != undefined) {
                    box.options[box.selectedIndex].text = 'new: ' + res;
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
