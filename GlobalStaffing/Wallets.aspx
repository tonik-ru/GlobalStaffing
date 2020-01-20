<%@ Page Title="Accounts" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Wallets.aspx.vb" Inherits="GlobalStaffing.Wallets" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="container page_main">
        <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>      
    </div>
    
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

        document.addEventListener("DOMContentLoaded", function(event) { 
            var scrollpos = localStorage.getItem('scrollpos');
            if (scrollpos) window.scrollTo(0, scrollpos);
            localStorage.removeItem("scrollpos");
        });

        function initiateTransfer(id) {
            loading ? loading.classList.add("visible") : void 0;
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=initiateTransfer&id=" + id,
                    data: $(document.forms['frmEdit']).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        //window.location.reload();
                        //qTipLoad();
                        overlayBox.setup({
                            content: "<div class='editModuleBody'><div class='dt AlignCenter mb-3 mt-4'><svg class='icon-check text-success' style='width:40px; height:40px;'><use xlink:href='/content/icons/icons.svg#icon-check'></use></svg></div> <h4>Transfer Initiated</h4><a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-primary round mt-2'>Close</a></div>",
                            width: 500,
                            customclass: "editModule gridEdit text-center",
                            modal: true,
                            onOpen: function () {
                                //qTipLoad();
                            },
                            onClose: function () {
                                localStorage.setItem('scrollpos', window.scrollY);
                                window.location.reload();
                            }
                        });
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        var errorData = JSON.parse(data.responseText);
                        ajaxErrorMulti(errorData, true);
/*                        var errorBox = document.querySelector(".editModuleBody");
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
                        }*/
                    }
                });
            });
        }

        function calcTransferAmount() {
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=calcTransferAmount",
                    data: $(document.forms['frmEdit']).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        document.getElementById('divAmount').innerHTML = formatter.format(data);
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        var errorData = JSON.parse(data.responseText);
                        ajaxErrorMulti(errorData, true);
                    }
                });
            });
        }

        /* ON DOC READY */
        document.addEventListener('DOMContentLoaded', (event) => {
            head.ready(["jquery"], function () {
                if (window.location.search.indexOf("tb=1") > -1) {
                    prepareTransfer("", 1);
                }
            });
        });

    </script>
</asp:Content>
