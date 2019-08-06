<%@ Page Title="Profiles" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Profiles.aspx.vb" Inherits="GlobalStaffing.Profiles" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div Class="grid_regular borderRadius shadow-normal">
        <h2><%: Title %></h2>

        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        

        <a href="javascript:void(0)" onclick="gridEditRow(this, -1, 0, 980);" data-title="Add Profile" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Add Profile</a>
    </div>

    <script>
        function prefillName(cbo) {
            if (document.getElementById("txtName").value == '')
                document.getElementById("txtName").value = cbo.options[cbo.selectedIndex].innerHTML;
        }

        function getQBURL(profileID) {
            var frm = document.forms['frmEdit'];
            if (frm) {
                var box = document.getElementById("txtSalesQB");
                box.removeAttribute("disabled");
                head.ready(["jquery"], function () {
                    $.ajax({
                        type: "POST",
                        url: window.location.pathname + "?action=qbURL&id=" + profileID,
                        data: $(document.forms['frmEdit']).serialize(),
                        success: function (data) {
                            debugger;
                            box.setAttribute("disabled", "disabled");
                            window.open(data);
                        },
                        error: function (data) {
                            let error = JSON.parse(data.responseText);
                            alert(error);
                        }
                    });
                });
            }
        }
    </script>
</asp:Content>
