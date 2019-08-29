<%@ Page Title="Recipients" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Recipient.aspx.vb" Inherits="GlobalStaffing.Recipient" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script>
    </script>


    <div Class="grid_regular borderRadius shadow-normal">
        <div class="title-withbtn">
            <h2><%: Title %></h2>
            <a href="javascript:void(0)" id="butAddNew" onclick="gridEditRow(this, -1, 0, 800)" data-title="Add Receiptant" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Add Recipient</a>
        </div>

        <div class="recSearchWrp">
            <span data-icon="<svg class='icon-search-find'><use xlink:href='/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/content/icons/icons.svg#icon-search-find"></use></svg></span>
            <input type="text" id="recSearch" class="form-control" onkeyup="searchRecipients()" onpaste="searchRecipients()" placeholder="Search...">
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

        var recSearchTmr;
        function searchRecipients() {
            clearTimeout(recSearchTmr);
            recSearchTmr = setTimeout(function() {
                var icon = document.querySelector(".recSearchWrp").querySelector("span");
                icon.innerHTML = "<div class='inlineLoader-small'></div>";
                var input, filter, table, tr, td, i, txtValue;
                input = document.getElementById("recSearch");
                filter = input.value.toUpperCase();
                table = document.getElementById("recipientsTable");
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

    </script>
</asp:Content>
