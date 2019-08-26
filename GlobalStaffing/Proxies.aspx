<%@ Page Title="Proxies" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Proxies.aspx.vb" Inherits="GlobalStaffing.Proxies" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="content_title wMod">
        <h2><%: Title %></h2>
    </div>

    <div class="row tight scheduleBoxWrp exchange srchBtnInline">
        <div class="col col-sm-4">
            <asp:Button ID="butRefreshList" runat="server" Text="Refresh List" />
        </div>
    </div>

    <div Class="d-table exchangeResults">
        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        
    </div>

    <script>
        function saveProxy(obj, id) {
            var btn = document.getElementById("obj");
            var box = document.getElementById("txtProxy" + id);
            box.removeAttribute("disabled");
            btn.setAttribute("disabled", "disabled");
            btn.innerHTML = 'saving...';
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=saveProxy&id=" + id + '&value=' + box.value,
                    data: null,
                    success: function (data) {
                        box.setAttribute("disabled", "disabled");
                        btn.removeAttribute("disabled");
                        btn.innerHTML = "Save";
                    },
                    error: function (data) {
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

                            if (errorBox.querySelector(".alert")) {
                            errorBox.querySelector(".alert").remove();
                            }       
                            var contentEr = "<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + text + "</div>";
                            $(errorBox).prepend(contentEr)
                        }
                        btn.removeAttribute("disabled");
                        btn.innerHTML = "Save";
                    }
                });
            });

        }

    </script>
</asp:Content>