<%@ Page Title="Proxies" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Proxies.aspx.vb" Inherits="GlobalStaffing.Proxies" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div Class="grid_regular borderRadius shadow-normal">
        <div class="title-withbtn">
                <h2><%: Title %></h2>
                <asp:Button ID="butRefreshList" runat="server" CssClass="btn btn-primary" Text="Refresh List" />
            </div>

        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        

    </div>
    <script>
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
                    url: window.location.pathname + "?action=saveProxy&id=" + id + '&exid=' + exid + '&type=' + type + '&value=' + box.value,
                    data: null,
                    success: function (data) {
                        //box.setAttribute("disabled", "disabled");
                        //parentBox.classList.add("disabled");
                        obj.removeAttribute("disabled");
                        obj.innerHTML = "<span>Save</span>";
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
                    url: window.location.pathname + "?action=checkProxy&id=" + id + '&value=' + box.value,
                    data: null,
                    success: function (data) {
                        if (data == 'True') {
                            obj.innerHTML = '<svg class="icon-checkmark-round text-success"><use xlink:href="/content/icons/icons.svg#icon-checkmark-round"></use></svg>';
                            obj.setAttribute("data-tooltip", "Your proxy is working correctly.");
                            qTipLoad();
                        } else {
                            obj.innerHTML = '<svg class="icon-exclamation-triangle text-danger"><use xlink:href="/content/icons/icons.svg#icon-exclamation-triangle"></use></svg>';
                            obj.setAttribute("data-tooltip", "There was a problem with your proxy. Check your proxy and try again.");
                            qTipLoad();
                        }

                        //box.setAttribute("disabled", "disabled");
                        //parentBox.classList.add("disabled");
                        obj.removeAttribute("disabled");
                        //obj.innerHTML = "<span>Check</span>";
                    }
                    //error: function (data) {
                    //    var errorBox = document.querySelector(".editModuleBody");
                    //    var errorData = JSON.parse(data.responseText);
                    //    if (errorBox) {
                    //        var text = "";
                    //        for (let i = 0; i < errorData.length; i++) {
                    //            text += "<span class='errorBoxLine'>" + errorData[i].Value + "</span>";
                    //            var eID = errorData[i].ID;
                    //            if (eID != null && eID != "critical") {
                    //                console.log(eID)
                    //                if (document.getElementsByName(eID)[0]) {
                    //                    document.getElementsByName(eID)[0].classList.add("error");
                    //                }
                    //            }
                    //        }

                    //        if (errorBox.querySelector(".alert")) {
                    //        errorBox.querySelector(".alert").remove();
                    //        }       
                    //        var contentEr = "<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + text + "</div>";
                    //        $(errorBox).prepend(contentEr)
                    //    }
                    //    parentBox.classList.remove("disabled");
                    //    box.removeAttribute("disabled");
                    //    obj.removeAttribute("disabled");
                    //    obj.innerHTML = "<svg class='icon-checkmark-round'><use xlink:href='/content/icons/icons.svg#icon-checkmark-round'></use></svg><span>Save</span>";
                    //}
                });
            });

        }

        function resetProxyTest(x) {
            var par = x.closest(".proxies_actions").querySelector(".proxies_check");
            par.innerHTML = par.getAttribute("data-icon");
        }
    </script>
</asp:Content>