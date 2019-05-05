<%@ Page Title="Users" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Users.aspx.vb" Inherits="GlobalStaffing.Users" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <script>
        function editPassword(id) {
            if (document.getElementById("divError"))
                document.getElementById("divError").innerHTML = '';
            document.getElementById("hPasswordID").value = id;
            $('#divPassword').modal();
        }
        function savePassword() {
            document.getElementById("<%=hAction.ClientID %>").value = "password";
            document.getElementById("<%=hActionValue.ClientID %>").value = document.getElementById("txtPassword1").value;
           // $('#divPassword').modal('hide');
            //$('#divPassword').modal('dispose');
            __doPostBack('<%= updUsers.ClientID  %>', document.getElementById("hPasswordID").value);
        }
        function saveUser(id) {
            if (document.getElementById("divError"))
                document.getElementById("divError").innerHTML = '';
            document.getElementById("<%=hAction.ClientID %>").value = "save";
            __doPostBack('<%= updUsers.ClientID  %>', id);
        }
        function saveCustomer() {
            if (document.getElementById("divError"))
                document.getElementById("divError").innerHTML = '';
            document.getElementById("<%=hAction.ClientID %>").value = "customer";
            __doPostBack('<%= updUsers.ClientID  %>', '');
        }
    </script>
    <h2><%: Title %></h2>

    <asp:UpdatePanel ID="updUsers" runat="server">
    <ContentTemplate>
        <div runat="server" id="divError"></div>
        
        <asp:HiddenField ID="hAction" runat="server" />
        <asp:HiddenField ID="hActionValue" runat="server" />

        <div id="divUsers" runat="server">
        </div>

        <div id="divCustomer" runat="server">
            <h4>Customer Info</h4>
            Wallet <asp:TextBox ID="txtWallet" runat="server"></asp:TextBox>
            <br />
            Private Key <asp:TextBox ID="txtPrivateKey" runat="server"></asp:TextBox>
            <br />
            Service Wallet <asp:TextBox ID="txtServiceWallet" runat="server"></asp:TextBox>
            <br />
            Service Fee <asp:TextBox ID="txtServiceFee" runat="server"></asp:TextBox> %
            <br />
            Tax Fee <asp:TextBox ID="txtTaxFee" runat="server"></asp:TextBox> %
            <br />
            <input id="butSaveCustomer" type="button" value="button" onclick="javascript:void(saveCustomer())" />
        </div>
    </ContentTemplate>
    </asp:UpdatePanel>


    <div id="divPassword" class="modal fade" id="exampleModalCenter" tabindex="-1" role="dialog" aria-labelledby="exampleModalCenterTitle" aria-hidden="true">
      <div class="modal-dialog modal-dialog-centered" role="document">
        <div class="modal-content">
          <div class="modal-header">
            <h5 class="modal-title" id="exampleModalCenterTitle">Password Change</h5>
            <button type="button" class="close" data-dismiss="modal" aria-label="Close">
              <span aria-hidden="true">&times;</span>
            </button>
          </div>
          <div class="modal-body">
            Password <input type="password" id="txtPassword1" />
            Confirm <input type="password" id="txtPassword2" />
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-secondary" data-dismiss="modal">Close</button>
            <button type="button" class="btn btn-primary" onclick="savePassword()" data-dismiss="modal">Save changes</button>
            <input type="hidden" id="hPasswordID" value="" /> 
          </div>
        </div>
      </div>
    </div>



</asp:Content>
