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

                    SavePassword(Request.Params("id"), Request.Params("txtPassword"), Request.Params("txtPasswordC"), Request.Params("chkReset"))

                    Response.End()

                Case "2fa"
                    Response.Clear()
                    Reset2fa(Request.Params("id"))
                    Response.End()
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
                Select Case hAction.Value
                    Case "customer"
                        SaveCustomer()
                        Master.ShowInfo("Information Saved")
                    Case "qbURL"
                        If hActionValue.Value = 1 AndAlso txtCompanyPublic.Text.Replace(" ", "") <> "" Then
                            Dim X As New QbOnline.QbMain
                            Dim URL As String = X.GetLoginLinkUri(txtCompanyPublic.Text.Replace(" ", ""))
                            hRedirect.Value = URL
                            SaveCustomer()
                        ElseIf hActionValue.Value = 2 AndAlso txtCompanyPrivate.Text.Replace(" ", "") <> "" Then
                            Dim X As New QbOnline.QbMain
                            Dim URL As String = X.GetLoginLinkUri(txtCompanyPrivate.Text.Replace(" ", ""))
                            hRedirect.Value = URL
                            SaveCustomer()
                        Else
                            Master.ShowError("Company is required")
                        End If
                    Case "qbReset"
                        SessionBasket.ResetQbCache()
                        Master.ShowInfo("Cache was cleared")
                    Case "newIncomeCategory"
                        Dim comp As String = ""
                        Dim token As String = ""
                        Select Case hActionValue.Value
                            Case "1"
                                token = SessionBasket.CurrentVisitor.Customer.AccountingTokenPrivate
                                comp = SessionBasket.CurrentVisitor.Customer.AccountingCompanyPrivate
                            Case "2"
                                token = SessionBasket.CurrentVisitor.Customer.AccountingTokenPublic
                                comp = SessionBasket.CurrentVisitor.Customer.AccountingCompanyPublic
                        End Select

                        Dim client As New QbOnline.QbMain
                        Dim qbClient As QbOnline.Client.Impl.QBOnlineClient = SessionBasket.GetQBclient(comp, token)

                        Try
                            client.CreateCategory(qbClient, QbOnline.QbMain.eAccountType.Income, hActionValue2.Value, QbOnline.QbMain.eAccountClassification.Revenue)
                            SessionBasket.ResetQbCache()
                            Master.ShowInfo("Income Category saved")
                        Catch ex As Exception
                            Master.ShowError(ex.ToString)
                        End Try
                End Select

                hAction.Value = ""
                hActionValue.Value = ""
                hActionValue2.Value = ""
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
            "                            <a href = ""javascript:void(0)"" onclick=""gridEditRow(this, " & R("id") & ", 0)"">Edit</a>" &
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
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Transfers:</label><div class='col-sm-8'><input type='checkbox' id='chkAllowTransfer' name='chkAllowTransfer' value='1' " & If(Common.ConvertBoolean(R("allowTransfer")), " checked='checked' ", "") & " /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Profiles:</label><div class='col-sm-8'><input type='checkbox' id='chkAllowProfiles' name='chkAllowProfiles' value='1' " & If(Common.ConvertBoolean(R("allowProfiles")), " checked='checked' ", "") & " /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Invoices:</label><div class='col-sm-8'><input type='checkbox' id='chkAllowInvoices' name='chkAllowInvoices' value='1' " & If(Common.ConvertBoolean(R("allowInvoices")), " checked='checked' ", "") & " /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Users:</label><div class='col-sm-8'><input type='checkbox' id='chkAllowUsers' name='chkAllowUsers' value='1' " & If(Common.ConvertBoolean(R("allowUsers")), " checked='checked' ", "") & " /></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Internal:</label><div class='col-sm-8'><input type='checkbox' id='chkAllowInternal' name='chkAllowInternal' value='1' " & If(Common.ConvertBoolean(R("allowInternalInvoices")), " checked='checked' ", "") & " /></div></div>")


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
            Response.StatusCode = 300
            Return False
        End If
    End Function

    Private Function SavePassword(ID As Integer, NewPassword As String, ConfirmPassword As String, ResetRequired As String) As Boolean
        Dim errors As New List(Of DataItem)
        If String.IsNullOrEmpty(NewPassword) Then errors.Add(New DataItem With {.ID = "txtPassword", .Value = "Password cannot be blank"})
        If NewPassword <> ConfirmPassword Then errors.Add(New DataItem With {.ID = "txtPasswordC", .Value = "Password don't match"})
        If Common.ValidatePassword(NewPassword) = False Then errors.Add(New DataItem With {.ID = "txtPassword", .Value = "Password must be at least 8 characters long and include at least one Upper Case, Lower Case, Digit"})

        If errors.Count = 0 Then
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.Customer.User.ID))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(NewPassword, Common.Key)))
            params.Add(New SqlParameter("@passResetRequired", If(ResetRequired = "1", 1, 0)))

            DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

            Return True
        Else
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 300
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
        txtTempWallet.Text = C.TempWallet
        txtTempWalletPrivateKey.Text = C.TempWalletPrivateKeyID
        txtServiceWallet.Text = C.ServiceWallet
        txtServiceFee.Text = C.ServiceFee
        txtTaxFee.Text = C.TaxFee
        txtExchangeFee.Text = C.ExchangeFee
        txtCompanyPublic.Text = C.AccountingCompanyPublic
        txtCompanyPrivate.Text = C.AccountingCompanyPrivate
        txtSignerEmail.Text = C.SignerEmail
        txtSignerName.Text = C.SignerName

        If C.AccountingTokenPublic <> "" Then
            txtCompanyPublic.ReadOnly = True
        End If
        If C.AccountingTokenPrivate <> "" Then
            txtCompanyPrivate.ReadOnly = True
        End If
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
                vault.RemoveData(New StorageKey(C.WalletKeyID))
            End If

            Dim temp As IStorageKey = vault.AddString(txtPrivateKey.Text)
            keyID = temp.EncodedKey
        End If

        Dim tempKeyID As String = ""
        If txtTempWalletPrivateKey.Text <> "" Then
            Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}


            If String.IsNullOrEmpty(C.TempWalletPrivateKeyID) = False Then
                vault.RemoveData(New StorageKey(C.TempWalletPrivateKeyID))
            End If

            Dim temp As IStorageKey = vault.AddString(txtTempWalletPrivateKey.Text)
            tempKeyID = temp.EncodedKey
        End If


        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", C.ID))
        params.Add(New SqlParameter("@entryWallet", txtWallet.Text))  'TODO: validate wallet type
        params.Add(New SqlParameter("@tempWallet", txtTempWallet.Text))  'TODO: validate wallet type
        If keyID <> "" Then
            params.Add(New SqlParameter("@privateKeyID", keyID))
            C.WalletKeyID = keyID
        End If
        If tempKeyID <> "" Then
            params.Add(New SqlParameter("@tempWalletPrivateKeyID", tempKeyID))
            C.TempWalletPrivateKeyID = tempKeyID
        End If
        params.Add(New SqlParameter("@serviceWallet", txtServiceWallet.Text))  'TODO: validate wallet type
        params.Add(New SqlParameter("@serviceFee", txtServiceFee.Text))
        params.Add(New SqlParameter("@taxFee", txtTaxFee.Text))
        params.Add(New SqlParameter("@exchangeFee", txtExchangeFee.Text))
        params.Add(New SqlParameter("@signerName", txtSignerName.Text))
        params.Add(New SqlParameter("@signerEmail", txtSignerEmail.Text))
        params.Add(New SqlParameter("@accountingCompanyPublic", txtCompanyPublic.Text.Replace(" ", "")))
        params.Add(New SqlParameter("@accountingCompanyPrivate", txtCompanyPrivate.Text.Replace(" ", "")))

        C.EntryWallet = txtWallet.Text
        C.TempWallet = txtTempWallet.Text
        C.ServiceWallet = txtServiceWallet.Text
        C.ServiceFee = txtServiceFee.Text
        C.TaxFee = txtTaxFee.Text
        C.ExchangeFee = txtExchangeFee.Text
        C.SignerName = txtSignerName.Text
        C.SignerEmail = txtSignerEmail.Text

        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor

        DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

        CType(Page.Master, SiteMaster).ShowInfo("Save Successful")
    End Sub


End Class
