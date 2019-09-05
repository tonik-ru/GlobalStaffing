<%@ Page Title="Profiles" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Profiles.aspx.vb" Inherits="GlobalStaffing.Profiles" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div Class="grid_regular borderRadius shadow-normal">

        <div class="title-withbtn">
            <h2><%: Title %></h2>
            <a href="javascript:void(0)" id="butAddNew" onclick="gridEditRow(this, -1, 0, 980);" data-title="Add Profile" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Add Profile</a>
        </div>

        <div class="recSearchWrp">
            <span data-icon="<svg class='icon-search-find'><use xlink:href='/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/content/icons/icons.svg#icon-search-find"></use></svg></span>
            <input type="text" id="recSearch" class="form-control" onkeyup="searchRecipients()" onpaste="searchRecipients()" placeholder="Search...">
        </div>

        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        

    </div>

    <script>
        function prefillName(cbo) {
            if (document.getElementById("txtName").value == '')
                document.getElementById("txtName").value = cbo.options[cbo.selectedIndex].innerHTML;
        }

        function getQBURL(profileID) {
            var frm = document.forms['frmEdit'];
            if (frm) {
                var btn = document.getElementById("butPrivateToken");
                var box = document.getElementById("txtSalesQB");
                box.removeAttribute("disabled");
                btn.setAttribute("disabled", "disabled");
                btn.innerHTML = 'refreshing...';
                head.ready(["jquery"], function () {
                    $.ajax({
                        type: "POST",
                        url: window.location.pathname + "?action=qbURL&id=" + profileID,
                        data: $(document.forms['frmEdit']).serialize(),
                        success: function (data) {
                            box.setAttribute("disabled", "disabled");
                            window.open(data);
                            btn.removeAttribute("disabled");
                            btn.innerHTML = "Refresh Token";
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
                                var contentEr = "<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + text + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>";
                                $(errorBox).prepend(contentEr)
                            }
                            btn.removeAttribute("disabled");
                            btn.innerHTML = "Refresh Token";
                        }
                    });
                });
            }
        }

        function profileAddBank(x,profileID) {
            var OverlayBox = $(".OverlayBox");
            $(".OverlayBoxWrapper").addClass("addingBank");
            $(".overlayBoxTitle").addClass("d-none");
            //OverlayBox.prepend("<div class='profileBankAccWrp'></div>");
            OverlayBox.find(".profileAddBankForm").contents().detach().appendTo(".profileBankAccWrp");
            $(".profileAddBankFormInr").prepend("<h2>New Bank Account</h2>");
            $(".profileAddBankFormInr").append("<div class='profileNewBankAction'><button id='lnkSave' onclick='profileNewBankSave(" + profileID + ")' class='btn btn-primary'>Save</button> <button class='btn btn-danger' onclick='profileNewBankClose()'>Cancel</button></div>");
        }

        function profileNewBankSave(profileID) {
            var frm = document.forms['frmEdit'];
            if (frm) {
                var btn = document.getElementById("lnkSave");
                btn.setAttribute("disabled", "disabled");
                btn.innerHTML = 'saving...';
                head.ready(["jquery"], function () {
                    $.ajax({
                        type: "POST",
                        url: window.location.pathname + "?action=wyreBank&id=" + profileID,
                        data: $(document.forms['frmEdit']).serialize(),
                        success: function (data) {
                            profileNewBankClose();
                            btn.removeAttribute("disabled");
                            btn.innerHTML = "Save";
                            getProfileBankAccounts(profileID)
                        },
                        error: function (data) {
                            var errorBox = document.querySelector(".popupError");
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
                                errorBox.style.display = 'block';
                                var contentEr = "<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + text + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>";
                                $(errorBox).prepend(contentEr)
                            }
                            btn.removeAttribute("disabled");
                            btn.innerHTML = "Save";
                        }
                    });
                });
            }


        }

        function profileNewBankClose() {
            $(".OverlayBoxWrapper").removeClass("addingBank");
            $(".overlayBoxTitle").removeClass("d-none");
            $(".profileAddBankFormInr").detach().appendTo(".profileAddBankForm");
            $(".profileAddBankFormInr").find("h2").remove();
            $(".profileAddBankFormInr").find(".profileNewBankAction").remove();
            //$(".profileBankAccWrp").remove();
        }

        function changeActive(o, id, flag) {
            setTimeout(function () {
                if (document.querySelector(".grid_tbl_actions.active")) {
                    document.querySelector(".grid_tbl_actions.active").classList.remove("active")
                }
            }, 200);

            loading ? loading.classList.add("visible") : void 0;

            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=activeFlag&id=" + id + '&flag=' + flag,
                    data: null,
                    success: function (data) {
                        if (flag == 0) {
                            o.closest(".gridRow").classList.add("deactive");
                            o.innerHTML = "Activate";
                            o.setAttribute("onclick", "changeActive(this, " + id + ",1)");
                        } else {
                            o.closest(".gridRow").classList.remove("deactive");
                            o.innerHTML = "Deactivate";
                            o.setAttribute("onclick", "changeActive(this, " + id + ",0)");
                        }
                        loading ? loading.classList.remove("visible") : void 0;
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        var errorBox = document.querySelector(".divError");
                        var errorData = JSON.parse(data.responseText);
                        var prevErFields = document.querySelectorAll(".error");
                        prevErFields.forEach((el) => {
                            el.classList.remove("error");
                        });
                        if (errorBox) {
                            var text = "";
                            for (let i = 0; i < errorData.length; i++) {
                                text += "<span class='errorBoxLine'>" + errorData[i].Value + "</span>";
                                var eID = errorData[i].ID;
                                if (eID != null && eID != "critical") {
                                    document.getElementsByName(eID)[0].classList.add("error");
                                }
                            }
                            errorBox.innerHTML = "<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + text + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>";
                            setTimeout(function () {
                                errorBox.scrollIntoView({ behavior: 'smooth', block: 'start' });
                            }, 100);
                        }
                    }
                });
            });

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
                table = document.getElementById("profilesTable");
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

        function profTestProxy(obj,boxID) {
            var obj = obj;
            var val = document.getElementById(boxID).value;
            head.ready(["jquery"], function () {
                if (val != "") {
                    obj = $(obj);
                    obj.append("<div class='inlineLoader-small'></div>");
                    obj.children("span").css({ "opacity": 0 });
                    $.ajax({
                        type: "POST",
                        url: window.location.pathname + "?action=checkProxy&value=" + val,
                        data: null,
                        success: function (data) {
                            obj.find(".inlineLoader-small").remove();
                            obj.children("span").css({ "opacity": 1 });
                            if (data == 'True') {
                                obj.find("svg").replaceWith('<svg class="icon-checkmark-round text-success"><use xlink:href="/content/icons/icons.svg#icon-checkmark-round"></use></svg>');
                            } else {
                                obj.find("svg").replaceWith('<svg class="icon-exclamation-triangle text-danger"><use xlink:href="/content/icons/icons.svg#icon-exclamation-triangle"></use></svg>');
                            }
                        }, error: function (data) {
                            obj.find(".inlineLoader-small").remove();
                            obj.children("span").css({ "opacity": 1 });
                            obj.find("svg").replaceWith('<svg class="icon-exclamation-triangle text-danger"><use xlink:href="/content/icons/icons.svg#icon-exclamation-triangle"></use></svg>');
                        }
                    });
                }
            });

        }

    </script>
</asp:Content>
