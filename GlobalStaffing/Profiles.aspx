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
                            box.setAttribute("disabled", "disabled");
                            window.open(data);
                        },
                        error: function (data) {
                                                            debugger;

                            var errorBox = document.querySelector(".editModuleBody");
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

                            var contentEr = "<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + text + "</div>";
                            $(errorBox).prepend(contentEr)
                    }
                    }
                });
            });
            }
        }
    </script>
</asp:Content>
