<%@ Page Title="KYC" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="kyc.aspx.vb" Inherits="GlobalStaffing.kyc1" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container page_main clearfix">
        <div class="content_title m2">
            <h2><%: Title %></h2>
        </div>

        <div class="row tight scheduleBoxWrp exchange srchBtnInline exchangeSearchWrp">
            <div class="col col-sm-4">
                <div class="form-group">
                    <label for="exampleInputEmail1">ID:</label>
                    <asp:TextBox ID="txtID" runat="server" CssClass="tinydatepicker-init form-control" placeholder="KYC id" autocomplete="off" TextMode="Number"></asp:TextBox>
                </div>
            </div>
            <div class="col col-sm-4">
                <div class="form-group">
                    <label for="exampleInputEmail1">ID:</label>
                    <asp:TextBox ID="txtLast" runat="server" CssClass="tinydatepicker-init form-control" placeholder="Last Name" autocomplete="off" TextMode="SingleLine"></asp:TextBox>
                </div>
            </div>

            <div class="col col-sm-4">
                <input type="submit" class="btn btn-primary round btn-glow" value="Search" />
            </div>

            <div class="d-table exchangeResults">
                <table>
                    <tr>
                        <td>
                            <asp:PlaceHolder ID="phList" runat="server"></asp:PlaceHolder>        
                        </td>
                    </tr>
                </table>
            </div>
        </div>

    </div>

    <script>
        function editKYC(id) {
            loading ? loading.classList.add("visible") : void 0;
            var content = "";

            postAjax('/api/Site/kycEdit', {id: id}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                content = "<div class='editModuleBody widget ns'>" + data + "</div><div class='editModuleFooter widget h'> <a href='javascript:void(0)' onclick='saveKYC(this," + id + ",1);' class='btn btn-primary'>Approve</a> <a href='javascript:void(0)' onclick='saveKYC(this," + id + ",2);' class='btn btn-primary'>Reject</a> <a href='javascript:void(0)' onclick='saveKYC(0);' class='btn btn-primary'>Save</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>";
                overlayBox.setup({
                    content: content,
                    width: 550,
                    customclass: "transferFunds card text-center",
                    mobileSleek: true,
                    padding: "0px",
                    modal: true,
                    hideX: true,
                    onOpen: function () {
                        //qTipLoad();
                    },
                    onClose: function () {

                    }
                });
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }

        function showDocImage(kID, dID) {
            window.open('/kyc?action=download&kID=' + kID + '&dID=' + dID);
        }

        function saveKYC(el, id, flag) {

            loading ? loading.classList.add("visible") : void 0;

            let reason = '';
            let removeAll = '';
            if (flag == 2) { //reject
                reason = prompt("Reason?");
                if (confirm("remove all?"))
                       removeAll = '1'
            }

            postAjax('/api/Site/kycSave', {id: id, flag: flag, reason: reason, removeAll: removeAll}, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                alert('done')
            }, function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            });
        }
    </script>
</asp:Content>
