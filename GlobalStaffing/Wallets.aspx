<%@ Page Title="Accounts" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Wallets.aspx.vb" Inherits="GlobalStaffing.Wallets" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:UpdatePanel runat="server">
            <ContentTemplate >
                <asp:HiddenField ID="hEarnInterestTerms" Value="Dummy text replace with real's terms..." runat="server" ClientIDMode="Static" />
            </ContentTemplate>
    </asp:UpdatePanel>
    <div class="content_title wBtn">
        <h2><%: Title %></h2>
        <a href="javascript:void(0)" id="butAddNew" onclick="walletEdit(this,-1);" data-title="Add Account" class="btn btn-primary btn-glow AlignCenter gridAddRowBtn">Add Account</a>
    </div>

    <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>      
    
    <script>
        function prepareTransfer(x, id) {
            loading ? loading.classList.add("visible") : void 0;
            var content = "";
            var popSize = 600;

            postAjax(window.location.pathname, { action: 'prepareTransfer', id: id }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                content = "<div class='editModuleBody'>" + data + "</div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='initiateTransfer(" + id + ")' class='btn btn-primary'>Transfer</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";
                overlayBox.setup({
                    content: content,
                    width: popSize,
                    customclass: "editModule gridEdit",
                    title: "Transfer Funds",
                    modal: true,
                    onOpen: function () {
                        //qTipLoad();
                    },
                    onClose: function () {
                
                    }
                });
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                var errorData = "";
                if (data.responseText == undefined) {
                    errorData = JSON.parse(data)[0].Value;
                } else {
                    errorData = JSON.parse(data.responseText)[0].Value;
                }
                ajaxErrorSingle(errorData, true);
            });

        }

        function initiateTransfer(id) {
            loading ? loading.classList.add("visible") : void 0;
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=initiateTransfer&id=" + id,
                    data: $(document.forms['frmEdit']).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;

                        qTipLoad();
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        var errorData = JSON.parse(data.responseText);
                        ajaxErrorMulti(errorData, true);
                    }
                });
            });
        }

        function markNewWallet(x) {
            document.getElementById("txtWallet").setAttribute("readonly", "readonly");
            document.getElementById("txtWallet").value = '< NEW >';
            document.getElementById("txtSecretKey").setAttribute("readonly", "readonly");
            document.getElementById("txtSecretKey").value = '< NEW >';
        }

        function walletEdit(x, id) {
            loading ? loading.classList.add("visible") : void 0;
            var el = x;
            var title;
            var content = "";

            if (id <= 0)
                title = "New Account"
            else
                title = "Edit Account"

            var popSize = 600;

            postAjax(window.location.pathname, { action: 'edit', id: id }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                content = "<div class='editModuleBody'>" + data + "</div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='walletSave(" + id + ")' class='btn btn-primary'>Save</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";
                overlayBox.setup({
                    content: content,
                    width: popSize,
                    customclass: "editModule gridEdit",
                    title: title,
                    modal: true,
                    onOpen: function () {
                        //qTipLoad();
                    },
                    onClose: function () {
                
                    }
                });
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                var errorData = "";
                if (data.responseText == undefined) {
                    errorData = JSON.parse(data)[0].Value;
                } else {
                    errorData = JSON.parse(data.responseText)[0].Value;
                }
                ajaxErrorSingle(errorData, true);
            });
        }

        function walletSave(id) {
            loading ? loading.classList.add("visible") : void 0;
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=saveWallet&id=" + id,
                    data: $(document.forms['frmEdit']).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;

                        qTipLoad();
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        var errorData = JSON.parse(data.responseText);
                        ajaxErrorMulti(errorData, true);
                    }
                });
            });
        }
                
        function walletRemovePre(x, id) {
            var content = "<div class='editModuleBody'><span class='h6 mt-3 db'>Are you sure you want to remove your account?</span></div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='walletRemove(" + id + ")' class='btn btn-danger danger'>Remove</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";
            overlayBox.setup({
                content: content,
                width: 500,
                customclass: "editModule text-center",
                title: "Wallet Removal",
                modal: false
            });
        }

        function walletRemove(id) {
            loading ? loading.classList.add("visible") : void 0;

            postAjax(window.location.pathname, { action: 'removeWallet', id: id }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;

            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                var errorData = "";
                if (data.responseText == undefined) {
                    errorData = JSON.parse(data)[0].Value;
                } else {
                    errorData = JSON.parse(data.responseText)[0].Value;
                }
                ajaxErrorSingle(errorData, true);
            });
        }

        function walletExpandCline(x) {
            head.ready(["jquery"], function () {
                var b = $(x);
                var box = b.closest(".walletBox");
                var boxContent = box.find(".wallet-content");
                if (boxContent.hasClass("expanded")) {
                    boxContent.removeClass("expanded");
                    b.find("span").text("Show All");
                } else {
                    boxContent.addClass("expanded");
                    b.find("span").text("Show Less");
                }
            });
        }

        function walletAutoEarn(link) {
            var chkInvest = document.getElementById("chkInvest");
            var earnTerms = document.getElementById("hEarnInterestTerms").value;
            var termsAction = "<div class='w_earnTrmsAction'><a href='javascript:void(0)' onclick='earnTermsAction(1)' class='btn btn-success'>Agree</a><a href='javascript:void(0)' onclick='earnTermsAction(0)' class='btn btn-danger'>Cancel</a></div>";
            if (link) {
                overlayBoxInnerPopup(earnTerms.replace(/'/g, "\'") + termsAction, "Earn Interest Terms", true);
            } else {
                if (chkInvest.checked) {
                    overlayBoxInnerPopup(earnTerms.replace(/'/g, "\'") + termsAction, "Earn Interest Terms", true);
                }
            }
        }

        function earnTermsAction(a) {
            var chkInvest = document.getElementById("chkInvest");
            if (a == 1) {
                chkInvest.checked = true;
            } else {
                chkInvest.checked = false;
            }
            overlayBoxInnerPopupClose();
        }

    </script>
</asp:Content>
