<%@ Page Title="Gift Cards" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="GiftCards.aspx.vb" Inherits="GlobalStaffing.GiftCards" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="content_title">
        <h2><%: Title %></h2>
    </div>

    <script>
        function startCard(el, id) {
            document.getElementById('hCard').value = id;

            head.ready(["jquery"], function () {
                loading ? loading.classList.add("visible") : void 0;

                $.ajax({
                    type: "POST",
                    url: window.location.pathname + "?action=getCard&card=" + id,
                    data: $(document.forms[0]).serialize(),
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        qTipLoad();
                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        var errorBox = document.querySelector(".divError");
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
                        //overlayBox.setsize();
                    }
                    }
                });
            });
        }
    </script>
    <div id="divCards" runat="server" style="float:left;overflow-y:scroll;width:400px;height:400px;">

    </div>
    <div style="float:right">
        <input type="hidden" id="hCard" name="hCard" />
        Profile <asp:DropDownList ID="cboProfile" runat="server" ClientIDMode="Static"></asp:DropDownList>
        <br />
        Card Amount <input type="number" name="txtAmount" id ="txtAmount" />
        <br />
        Private Invoice <input type="text" placeholder="< default >" id="txtPrivate" name="txtPrivate" />
        <br />
        Public Invoice <input type="text" placeholder="< default >" id="txtPublic" name="txtPublic" />

        <button type="button" id="initiateTransferBtn" class="btn AlignCenter btn-primary btn-glow" onclick="">Create Card</button>
    </div>
    coming soon
</asp:Content>
