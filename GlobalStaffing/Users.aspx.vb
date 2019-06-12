Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports VaultClient

Public Class Users
    Inherits PageBase



    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            Dim html As New StringBuilder

            Select Case Request.Params("action")
                Case "edit"
                    Response.Clear()
                    Response.Write(BuildEditPopup)
                    Response.End()
                Case "save"
                    Response.Clear()

                    SaveUser(Request.Params("id"), Request.Params("txtUsername"), Request.Params("txtFname"), Request.Params("txtLname"), Request.Params("chkAllowTransfer") = "1", Request.Params("chkAllowProfiles") = "1", Request.Params("chkAllowInvoices") = "1", Request.Params("chkAllowUsers") = "1", Request.Params("chkAllowInternal") = "1")

                    Response.End()
                Case "password"
                    Response.Clear()

                    SavePassword(Request.Params("id"), Request.Params("txtPassword"), Request.Params("txtPasswordC"))

                    Response.End()

                Case "2fa"

                Case "remove"
                    Response.Clear()

                    RemoveUser(Request.Params("id"))

                    Response.End()

            End Select


            If Page.IsPostBack = False Then
                html.Append(
                    "    <Table Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th>Username</th>" &
                    "            <th>First Name</th>" &
                    "            <th>Last Name</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Transfers</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Profiles</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Invoices</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Users</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Internal Invoices</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")

                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID)})
                For Each R As DataRow In DT.Rows
                    html.Append(BuildGridRow(R, True))
                Next

                html.Append(
                    "        </tbody>" &
                    "    </table>")

                phList.Controls.Add(New LiteralControl(html.ToString))

                If SessionBasket.CurrentVisitor.Customer.User.SuperUser Then
                    divCustomer.Visible = True
                    BuildCustomer()
                Else
                    divCustomer.Visible = False
                End If

            Else
                If hAction.Value = "customer" Then
                    SaveCustomer()
                End If

                hAction.Value=""
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try

    End Sub

    Private Function BuildGridRow(R As DataRow, IncludeRow As Boolean) As String
        Dim check As String = "<svg class='icon-checkmark-round' style='width:12px; height:12px;'><use xlink:href='/content/icons/icons.svg#icon-checkmark-round'></use></svg>"
        Return _
            If(IncludeRow, "<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td>" & R("username").ToString & "</td>" &
            "                <td>" & R("fname").ToString & "</td>" &
            "                <td>" & R("lname").ToString & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & If(CBool(R("allowTransfer")), check, "") & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & If(CBool(R("allowProfiles")), check, "") & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & If(CBool(R("allowInvoices")), check, "") & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & If(CBool(R("allowUsers")), check, "") & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & If(CBool(R("allowInternalInvoices")), check, "") & "</td>" &
            If(Not (Common.ConvertBoolean(R("superUser")) AndAlso SessionBasket.CurrentVisitor.Customer.User.SuperUser = False),
            "                <td Class=""action"">" &
            "                    <div Class=""grid_tbl_actions"" onclick=""toggleActive(this,'',true)"">" &
            "                        <svg class=""icon-caret-down""><use xlink:href=""/content/icons/icons.svg#icon-caret-down""></use></svg>" &
            "                        <div class=""tbl_actMega borderRadius shadow-popup"">" &
            "                            <a href = ""javascript:void(0)"" onclick=""gridEditRow(this, " & R("id") & ")"">Edit</a>" &
            "                            <a href = ""javascript:void(0)"" onclick=""editPassword(this, " & R("id") & ")"" >Change Password</a>" &
            "                            <a href = ""javascript:void(0)"" onclick=""gridEditSave(this, " & R("id") & ", document.forms[0].id, '2fa')"" >Reset 2FA</a>" &
            "                            <a href = ""javascript:void(0)"" onclick=""gridRowRemove(this, " & R("id") & ")"" Class=""remove"">Remove</a>" &
            "                        </div>" &
            "                    </div>" &
            "                </td>", "<td></td>") &
            If(IncludeRow, "</tr>", "")

    End Function


    Private Function BuildEditPopup() As String
        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID), New SqlParameter("@userid", Request.Params("id"))})

        Dim R As DataRow = Nothing
        If Request.Params("id") <> "-1" AndAlso Request.Params("id") <> "" Then R = DT.Select("id=" & Request.Params("id"))(0)
        If R Is Nothing Then
            R = DT.NewRow
        End If
        Dim html As New StringBuilder

        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Username:</label><div class='col-sm-8'><input type='text' id='txtUsername' name='txtUsername' class='form-control' value='" & R("username").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>First Name:</label><div class='col-sm-8'><input type='text' id='txtFname' name='txtFname' class='form-control' value='" & R("fname").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Last Name:</label><div class='col-sm-8'><input type='text' id='txtLname' name='txtLname' class='form-control' value='" & R("lname").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Transfers:</label><div class='col-sm-8'><input type='checkbox' id='chkAllowTransfer' name='chkAllowTransfer' value='1' " & If(CBool(R("allowTransfer")), " checked='checked' ", "") & " /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Profiles:</label><div class='col-sm-8'><input type='checkbox' id='chkAllowProfiles' name='chkAllowProfiles' value='1' " & If(CBool(R("allowProfiles")), " checked='checked' ", "") & " /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Invoices:</label><div class='col-sm-8'><input type='checkbox' id='chkAllowInvoices' name='chkAllowInvoices' value='1' " & If(CBool(R("allowInvoices")), " checked='checked' ", "") & " /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Users:</label><div class='col-sm-8'><input type='checkbox' id='chkAllowUsers' name='chkAllowUsers' value='1' " & If(CBool(R("allowUsers")), " checked='checked' ", "") & " /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Internal:</label><div class='col-sm-8'><input type='checkbox' id='chkAllowInternal' name='chkAllowInternal' value='1' " & If(CBool(R("allowInternalInvoices")), " checked='checked' ", "") & " /></div></div>")


        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "</form>"


    End Function


    Private Function SaveUser(ID As Integer, Username As String, Fname As String, Lname As String, AllowTransfer As Boolean, AllowProfiles As Boolean, AllowInvoices As Boolean, AllowUsers As Boolean, AllowInternalInvoices As Boolean) As Boolean
        Dim errors As New List(Of DataItem)
        If String.IsNullOrEmpty(Username) Then errors.Add(New DataItem With {.ID = "txtUsername", .Value = "Username is required"})
        Dim newRow As Boolean = ID = -1

        If errors.Count = 0 Then
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.Customer.User.ID))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@username", Username))
            params.Add(New SqlParameter("@fname", Fname))
            params.Add(New SqlParameter("@lname", Lname))
            params.Add(New SqlParameter("@allowTransfer", Convert.ToInt16(AllowTransfer)))
            params.Add(New SqlParameter("@allowProfiles", Convert.ToInt16(AllowProfiles)))
            params.Add(New SqlParameter("@allowInvoices", Convert.ToInt16(AllowInvoices)))
            params.Add(New SqlParameter("@allowUsers", Convert.ToInt16(AllowUsers)))
            params.Add(New SqlParameter("@allowInternalInvoices", Convert.ToInt16(AllowInternalInvoices)))

            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveUser", params.ToArray)
            ID = DT.Rows(0).Item("id") 'refresh if new record

            DT = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID), New SqlParameter("@userid", Request.Params("id"))})
            Dim rows As DataRow() = DT.Select("id=" & ID)
            If rows.Count > 0 Then
                Response.Write(BuildGridRow(rows(0), newRow))
            End If

            Return True
        Else
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 410
            Return False
        End If
    End Function

    Private Function SavePassword(ID As Integer, NewPassword As String, ConfirmPassword As String) As Boolean
        Dim errors As New List(Of DataItem)
        If String.IsNullOrEmpty(NewPassword) Then errors.Add(New DataItem With {.ID = "txtPassword", .Value = "Password cannot be blank"})
        If NewPassword <> ConfirmPassword Then errors.Add(New DataItem With {.ID = "txtPasswordC", .Value = "Password don't match"})
        If ValidatePassword(NewPassword) = False Then errors.Add(New DataItem With {.ID = "txtPassword", .Value = "Password must be at least 8 characters long and include at least one Upper Case, Lower Case, Digit"})

        If errors.Count = 0 Then
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.Customer.User.ID))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(NewPassword, Common.Key)))

            DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

            Return True
        Else
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 410
            Return False
        End If
    End Function

    Private Sub RemoveUser(ID As Integer)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.Customer.User.ID))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
        params.Add(New SqlParameter("@id", ID))
        params.Add(New SqlParameter("@username", ""))

        DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

        CType(Page.Master, SiteMaster).ShowInfo("Save Successful")
    End Sub

    Private Sub Reset2fa(ID As Integer)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.Customer.User.ID))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
        params.Add(New SqlParameter("@id", ID))
        params.Add(New SqlParameter("@twoFactorKeyID", ""))

        DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

        CType(Page.Master, SiteMaster).ShowInfo("Save Successful")
    End Sub




    Private Sub BuildCustomer()
        Dim C As Customer = SessionBasket.CurrentVisitor.Customer
        txtWallet.Text = C.EntryWallet
        txtPrivateKey.Text = ""
        txtServiceWallet.Text = C.ServiceWallet
        txtServiceFee.Text = C.ServiceFee
        txtTaxFee.Text = C.TaxFee
        txtExchangeFee.Text = C.ExchangeFee
        txtTokenExternal.Text = C.AccountingTokenExternal
        txtTokenInternal.Text = C.AccountingTokenInternal
    End Sub
    Private Sub BuildUserGrid()
        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID)})

        Dim output As New StringBuilder
        Dim disabled As String = "disabled"
        Dim read As String = "readonly"

        output.AppendLine("<div class='customTable'>")
        output.AppendLine("<div Class='ct_thead'>")
        output.AppendLine("<div Class='ct_col'>Username</div><div Class='ct_col'>First</div><div Class='ct_col'>Last</div><div Class='ct_col center ct_small'>Transfers</div><div Class='ct_col center ct_small'>Profiles</div><div Class='ct_col center ct_small'>Invoices</div><div class='ct_col action extraicon'></div>")
        output.AppendLine("</div>")

        For Each R As DataRow In DT.Rows
            If Common.ConvertBoolean(R("superUser")) AndAlso SessionBasket.CurrentVisitor.Customer.User.SuperUser = False Then
                Continue For
            End If

            Dim id As String = R("id")
            output.AppendLine("<div Class='ct_row'>")

            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtUsername" & id) & "' " & read & " type='text' id='txtUsername" & id & "' name='txtUsername" & id & "' value='" & R("username").ToString & "' placeholder='Username...' /></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtFname" & id) & "' " & read & " type='text' id='txtFname" & id & "' name='txtFname" & id & "' value='" & R("fname").ToString & "' placeholder='First Name...' /></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtLname" & id) & "' " & read & " type='text' id='txtLname" & id & "' name='txtLname" & id & "' value='" & R("lname").ToString & "' placeholder='Last Name...' /></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("chkAllowTransfer" & id) & "' " & disabled & " type='checkbox' id='chkAllowTransfer" & id & "' name='chkAllowTransfer" & id & "' value='1' " & If(CBool(R("allowTransfer")), "checked='checked'", "") & " /></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("chkAllowProfiles" & id) & "' " & disabled & " type='checkbox' id='chkAllowProfiles" & id & "' name='chkAllowProfiles" & id & "' value='1' " & If(CBool(R("allowProfiles")), "checked='checked'", "") & " /></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("chkAllowInvoices" & id) & "' " & disabled & " type='checkbox' id='chkAllowInvoices" & id & "' name='chkAllowInvoices" & id & "' value='1' " & If(CBool(R("allowInvoices")), "checked='checked'", "") & " /></div>")

            output.Append("<div class='ct_col tools extraicon'><div class='ct_tools_a'><a href='javascript:void(0)' onclick='editRow(this," & id & ")' class='ct_edit' data-tooltip='Edit'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a> <a href='javascript:void(0)' onclick='removeUser(this," & id & ")' class='ct_del' data-tooltip='Remove'><svg class='icon-trash-o'><use xlink:href='/content/icons/icons.svg#icon-trash-o'></use></svg></a></div> <div class='ct_tools_b'><a href='javascript:void(saveUser(" & id & "))' data-tooltip='Save' class='ct_save'><svg class='icon-checkmark-round'><use xlink:href='/content/icons/icons.svg#icon-checkmark-round'></use></svg></a><a href='javascript:void(0)' onclick='cancelEdit(this," & id & ")' data-tooltip='Cancel' class='ct_cancel'><svg class='icon-cross-mark'><use xlink:href='/content/icons/icons.svg#icon-cross-mark'></use></svg></a> </div> <a href='javascript:void(0)' onclick='editPassword(this,""" & id & """)' data-tooltip='Password Change' class='ct_tools_pw'><svg class='icon-ccw'><use xlink:href='/content/icons/icons.svg#icon-ccw'></use></svg></a>   </div>")


            output.AppendLine("</div>")
        Next


        output.AppendLine("<div Class='ct_row new'>")

        output.Append("<div class='ct_col'><input type='text' id='txtUsername0' name='txtUsername0' value='' placeholder='Username...' /></div>")
        output.Append("<div class='ct_col'><input type='text' id='txtFname0' name='txtFname0' value='' placeholder='First Name...' /></div>")
        output.Append("<div class='ct_col'><input type='text' id='txtLname0' name='txtLname0' value='' placeholder='Last Name...' /></div>")
        output.Append("<div class='ct_col'><input type='checkbox' id='chkAllowTransfer0' name='chkAllowTransfer0' value='1' placeholder='Allow Transfer...' /></div>")
        output.Append("<div class='ct_col'><input type='checkbox' id='chkAllowProfiles0' name='chkAllowProfiles0' value='1' placeholder='Allow Profiles...' /></div>")
        output.Append("<div class='ct_col'><input type='checkbox' id='chkAllowInvoices0' name='chkAllowInvoices0' value='1' placeholder='Allow Invoices...' /></div>")

        output.Append("<div class='ct_col tools'><div class='ct_tools_b'><a href='javascript:void(saveUser(" & 0 & "))' data-tooltip='Save' class='ct_save'><svg class='icon-checkmark-round'><use xlink:href='/content/icons/icons.svg#icon-checkmark-round'></use></svg></a><a href='javascript:void(0)' onclick='cancelEdit(this,""" & 0 & """)' data-tooltip='Cancel' class='ct_cancel'><svg class='icon-cross-mark'><use xlink:href='/content/icons/icons.svg#icon-cross-mark'></use></svg></a> </div> </div>")


        output.AppendLine("</div>")
        output.AppendLine("</div>")

        output.Append("<div class='ct_addnew'><a href='javascript:addRow(0)' class='btn btn-primary'>Add a User</a></div>")

        divUsers.Controls.Add(New LiteralControl(output.ToString))

    End Sub






    Private Sub SaveCustomer()
        Dim C As Customer = SessionBasket.CurrentVisitor.Customer


        Dim keyID As String = ""
        If txtPrivateKey.Text <> "" Then
            Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}


            If String.IsNullOrEmpty(C.WalletKeyID) = False Then
                If String.IsNullOrEmpty(C.WalletKeyID) = False Then
                    vault.RemoveData(New StorageKey(C.WalletKeyID))
                End If

                Dim temp As IStorageKey = vault.AddString(txtPrivateKey.Text)
                keyID = temp.EncodedKey
            End If
        End If
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", C.ID))
        params.Add(New SqlParameter("@entryWallet", txtWallet.Text))  'TODO: validate wallet type
        If keyID <> "" Then
            params.Add(New SqlParameter("@privateKeyID", keyID))
            C.WalletKeyID = keyID
        End If
        params.Add(New SqlParameter("@serviceWallet", txtServiceWallet.Text))  'TODO: validate wallet type
        params.Add(New SqlParameter("@serviceFee", txtServiceFee.Text))
        params.Add(New SqlParameter("@taxFee", txtTaxFee.Text))
        params.Add(New SqlParameter("@exchangeFee", txtExchangeFee.Text))
        params.Add(New SqlParameter("@accountingTokenExternal", txtTokenExternal.Text))
        params.Add(New SqlParameter("@accountingTokenInternal", txtTokenInternal.Text))

        C.EntryWallet = txtWallet.Text
        C.ServiceWallet = txtServiceWallet.Text
        C.ServiceFee = txtServiceFee.Text
        C.TaxFee = txtTaxFee.Text
        C.ExchangeFee = txtExchangeFee.Text
        C.AccountingTokenExternal = txtTokenExternal.Text
        C.AccountingTokenInternal = txtTokenInternal.Text

        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor

        DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

        CType(Page.Master, SiteMaster).ShowInfo("Save Successful")
    End Sub

    Function ValidatePassword(ByVal pwd As String, Optional ByVal minLength As Integer = 8, Optional ByVal numUpper As Integer = 1, Optional ByVal numLower As Integer = 1, Optional ByVal numNumbers As Integer = 1, Optional ByVal numSpecial As Integer = 0) As Boolean

        ' Replace [A-Z] with \p{Lu}, to allow for Unicode uppercase letters.
        Dim upper As New System.Text.RegularExpressions.Regex("[A-Z]")
        Dim lower As New System.Text.RegularExpressions.Regex("[a-z]")
        Dim number As New System.Text.RegularExpressions.Regex("[0-9]")
        ' Special is "none of the above".
        Dim special As New System.Text.RegularExpressions.Regex("[^a-zA-Z0-9]")

        ' Check the length.
        If Len(pwd) < minLength Then Return False
        ' Check for minimum number of occurrences.
        If upper.Matches(pwd).Count < numUpper Then Return False
        If lower.Matches(pwd).Count < numLower Then Return False
        If number.Matches(pwd).Count < numNumbers Then Return False
        If special.Matches(pwd).Count < numSpecial Then Return False

        ' Passed all checks.
        Return True
    End Function
End Class
