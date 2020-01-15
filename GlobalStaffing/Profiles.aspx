<%@ Page Title="Payees" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Profiles.aspx.vb" Inherits="GlobalStaffing.Profiles" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container page_main">
        <div Class="grid_regular borderRadius shadow-normal">

            <div class="title-withbtn">
                <%If screenMode = "vendor" Then %>
                <h2>Payees</h2>
                <a href="javascript:void(0)" id="butAddNew" onclick="gridEditRow(this, -1, 0, 600);" data-title="Add a Payee" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Add a Payee</a>
                <%ElseIf screenMode = "income" Then %>
                <h2>Customers</h2>
                <a href="javascript:void(0)" id="butAddNew" onclick="gridEditRow(this, -1, 0, 600);" data-title="Add a Payee" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Add a Customer</a>
                <%ElseIf screenMode = "bank" Then %>
                <h2>Bank Withdrawal</h2>
                <a href="javascript:void(0)" id="butAddNew" onclick="gridEditRow(this, -1, 0, 980);" data-title="Add a Payee" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Add a Withdrawal</a>
                <%End if %>
            </div>

            <div class="recSearchWrp">
                <span data-icon="<svg class='icon-search-find'><use xlink:href='/content/icons/icons.svg#icon-search-find'></use></svg>"><svg class="icon-search-find"><use xlink:href="/content/icons/icons.svg#icon-search-find"></use></svg></span>
                <input type="text" id="recSearch" class="recSearch form-control" onkeyup="searchTable('profilesTable')" onpaste="searchTable('profilesTable')" placeholder="Search...">
            </div>

            <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        

        </div>
    </div>
    <script>
        function prefillName(cbo) {
            if (document.getElementById("txtName").value == '' && cbo.options[cbo.selectedIndex].value != 'new')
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

        //function profileAddBank(x,profileID) {
        //    var OverlayBox = $(".OverlayBox");
        //    $(".OverlayBoxWrapper").addClass("addingBank");
        //    $(".overlayBoxTitle").addClass("d-none");
        //    OverlayBox.find(".profileAddBankForm").contents().detach().appendTo(".profileBankAccWrp");
        //    $(".profileAddBankFormInr").prepend("<h2>New Bank Account</h2>");
        //    $(".profileAddBankFormInr").append("<div class='profileNewBankAction'><button id='lnkSave' onclick='profileNewBankSave(" + profileID + ")' class='btn btn-primary'>Save</button> <button class='btn btn-danger' onclick='profileNewBankClose()'>Cancel</button></div>");
        //}

        //function profileNewBankSave(profileID) {
        //    var frm = document.forms['frmEdit'];
        //    if (frm) {
        //        var btn = document.getElementById("lnkSave");
        //        btn.setAttribute("disabled", "disabled");
        //        btn.innerHTML = 'saving...';
        //        head.ready(["jquery"], function () {
        //            $.ajax({
        //                type: "POST",
        //                url: window.location.pathname + "?action=wyreBank&id=" + profileID,
        //                data: $(document.forms['frmEdit']).serialize(),
        //                success: function (data) {
        //                    profileNewBankClose();
        //                    btn.removeAttribute("disabled");
        //                    btn.innerHTML = "Save";
        //                    getProfileBankAccounts(profileID)
        //                },
        //                error: function (data) {
        //                    var errorBox = document.querySelector(".popupError");
        //                    var errorData = JSON.parse(data.responseText);
        //                    if (errorBox) {
        //                        var text = "";
        //                        for (let i = 0; i < errorData.length; i++) {
        //                            text += "<span class='errorBoxLine'>" + errorData[i].Value + "</span>";
        //                            var eID = errorData[i].ID;
        //                            if (eID != null && eID != "critical") {
        //                                console.log(eID)
        //                                if (document.getElementsByName(eID)[0]) {
        //                                    document.getElementsByName(eID)[0].classList.add("error");
        //                                }
        //                            }
        //                        }

        //                        if (errorBox.querySelector(".alert")) {
        //                        errorBox.querySelector(".alert").remove();
        //                        }       
        //                        errorBox.style.display = 'block';
        //                        var contentEr = "<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + text + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>";
        //                        $(errorBox).prepend(contentEr)
        //                    }
        //                    btn.removeAttribute("disabled");
        //                    btn.innerHTML = "Save";
        //                }
        //            });
        //        });
        //    }


        //}

        //function profileNewBankClose() {
        //    $(".OverlayBoxWrapper").removeClass("addingBank");
        //    $(".overlayBoxTitle").removeClass("d-none");
        //    $(".profileAddBankFormInr").detach().appendTo(".profileAddBankForm");
        //    $(".profileAddBankFormInr").find("h2").remove();
        //    $(".profileAddBankFormInr").find(".profileNewBankAction").remove();
        //    //$(".profileBankAccWrp").remove();
        //}

        function walletToAmazonCard(x) {
            var cRow = x.closest(".form-group.row");
            var amznWrp = document.querySelector(".walletAmznCardField");
            var walletWrp = document.querySelector(".walletAddressField");
            var cardSelect = walletWrp.getElementsByTagName("SELECT")[0];
            var cSelName = cardSelect.options[cardSelect.selectedIndex].value;
            cRow.classList.add("aCrdActive");
            amznWrp.querySelector("input").value = cSelName;
        }

        function walletToAmazonCardRmv(x) {
            var cRow = x.closest(".form-group.row");
            var amznWrp = document.querySelector(".walletAmznCardField");
            var walletWrp = document.querySelector(".walletAddressField");
            cRow.classList.remove("aCrdActive");
            amznWrp.querySelector("input").value = "";
            walletWrp.querySelector("input").value = "";
        }

        function gcMoreTgl(element) {
            var btn = element;
            var inst = btn.parentNode.parentNode.querySelector(".gcInstructions");
            if (btn.classList.contains("active")) {
                btn.classList.remove("active");
                inst.style.display = "none";
            } else {
                x(".gcmoreinfo").forEach((el) => {
                    el.classList.remove("active");
                });
                x(".gcInstructions").forEach((el) => {
                    el.style.display = "none";
                });
                btn.classList.add("active");
                inst.style.display = "block";
            }
        }

        function showGiftCardsPopup() {
            var cards = document.querySelector(".profileGiftCards");
            if (cards) {
                cards.classList.remove("d-none");
            }
        }

        function closeGiftCardsPopup() {
            var cards = document.querySelector(".profileGiftCards");
            if (cards) {
                cards.classList.add("d-none");
            }
        }

        function showDescriptor() {
            var cboBank = document.getElementById("cboBank");
            if (cboBank) {
                var selected = cboBank.options[cboBank.selectedIndex];
                if (selected) {
                    var eye = document.querySelector(".bankAccountDetails");
                    eye.setAttribute("data-tooltip", "<div class='qTipSmallText'>" + selected.getAttribute('data-description') + "</div>");
                    qTipLoad();
                }
            }
        }

        head.ready(["jquery"], function () {
            $(document).ready(function () {
                if (localStorage.length > 0) {
                    if (localStorage.new) {
                        gridEditRow(-1, -1, 0, 600,null, 'Add a Payee');
                        localStorage.removeItem("new");
                    }
                }
            });

        });
    </script>
</asp:Content>
