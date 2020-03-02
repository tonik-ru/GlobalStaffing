Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports VaultClient

Public Class Users
    Inherits PageBase



    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Dim html As New StringBuilder

            Select Case Request.Params("action")
                Case "edit"
                    Response.Clear()
                    Response.Write(BuildEditPopup)
                    Response.End()
                Case "save"
                    Response.Clear()

                    SaveUser(Request.Params("id"), Request.Params("cboExpire"), Request.Params("txtUsername"), Request.Params("txtFname"), Request.Params("txtLname"), Request.Params("txtEmail"), Request.Params("chkAllowTransfer") = "1", Request.Params("chkAllowProfiles") = "1", Request.Params("chkAllowRecipient") = "1", Request.Params("chkAllowInvoices") = "1", Request.Params("chkAllowUsers") = "1", Request.Params("chkAllowDepositSchedule") = "1", Request.Params("chkAllowInternal") = "1")

                    Response.End()
                Case "password"
                    Response.Clear()

                    SavePassword(Request.Params("id"), Request.Params("txtPassword"), Request.Params("txtPasswordC"), Request.Params("chkReset"))

                    Response.End()

                Case "2fa"
                    Response.Clear()
                    Reset2fa(Request.Params("id"))
                    Master.ShowInfo("Token reset successfully")
                    Response.End()
                Case "remove"
                    Response.Clear()

                    RemoveUser(Request.Params("id"), Request.Params("arg1"))

                    Response.End()
                Case "changeMaster"
                    Response.Clear()
                    Dim params As New List(Of SqlParameter)
                    params.Add(New SqlParameter("@id", Request.Params("id")))
                    params.Add(New SqlParameter("@masterUserID", Request.Params("cboMaster")))
                    params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
                    params.Add(New SqlParameter("@versionStamp", SessionBasket.CurrentVisitor.ActiveCustomer.TimeStamp))
                    Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)
                    SessionBasket.CurrentVisitor.ActiveCustomer.TimeStamp = DT.Rows(0).Item("timeStamp")
                    SessionBasket.CurrentVisitor.ActiveCustomer.MasterUserID = Request.Params("cboMaster")
                    SessionBasket.Visitor.IsDirty = True
                    SessionBasket.Visitor = SessionBasket.Visitor
            End Select
            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If

            If Page.IsPostBack = False Then
                html.Append(
                    "    <Table Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th>Username</th>" &
                    "            <th>First Name</th>" &
                    "            <th>Last Name</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Transfers</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Profiles</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Recipients</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Transactions</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Users</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Deposits</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Internal Invoices</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")

                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID)})
                Dim optionList As New StringBuilder
                For Each R As DataRow In DT.Rows
                    If R("id") <> SessionBasket.CurrentVisitor.User.ID Then
                        optionList.Append("<option value='" & R("id") & "'>" & R("username") & "</option>")
                    End If
                    html.Append(BuildGridRow(R, True))
                Next

                html.Append(
                    "        </tbody>" &
                    "    </table>")

                If SessionBasket.CurrentVisitor.User.ID = SessionBasket.CurrentVisitor.ActiveCustomer.MasterUserID Then
                    html.Append(
                        "<br/><br/>
                        <div class='container'>
                        <div class='db p30 borderRadius bg-lightgrey' style='max-width: 430px;'>
                            <h5 class='mb-3'>Master User Settings</h5>
                                <p style='margin-bottom: 10px;'>Change Master User to:</p>
                            <div class='input-group' style='max-width:400px;'>
                                <select id='cboMaster' name='cboMaster' class='form-control'>
                                    <option>Select Master User</option>" _
                                    & optionList.ToString &
                                 "</select> 
                                  <div class='input-group-append'>
                                    <input type='button' onclick='changeMaster()' value='Change' class='btn btn-primary'/>
                                  </div>
                                </div>
                        </div>
                        </div>
                        <br/>")
                End If

                phList.Controls.Add(New LiteralControl(html.ToString))

                DT = DB.ExecuteDT(CN, "spGetUserInvite", New SqlParameter() {New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID)})
                html.Clear()
                If DT.Rows.Count > 0 Then
                    html.Append("<br><br> <h5 class='title-withbtn mb-0'>Pending User Invites</h5>")
                    html.Append(
                        "    <Table class='cell-valignMiddle tiny'>" &
                        "        <thead>" &
                        "            <th>First Name</th>" &
                        "            <th>Last Name</th>" &
                        "            <th>Invited</th>" &
                        "            <th>Invite Link</th>" &
                        "            <th Class=""action""></th>" &
                        "        </thead>" &
                        "        <tbody>")
                    For Each R As DataRow In DT.Rows
                        Dim link As String = "https://" & Request.Url.Host & "/login?invite=" & Server.UrlEncode(Common.Encrypt(R("expireDate") & "," & R("id")))
                        html.Append(
                           "<tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">
                                 <td>" & R("fname").ToString & "</td> 
                                 <td>" & R("lname").ToString & "</td>
                                 <td>" & CDate(R("createDate")).ToShortDateString & "</td>
                                 <td><input type='text' class='form-control' readonly='readonly' id='link" & R("id") & "' value='" & link & "'/></td>
                                 <td Class=""action"">
                                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                        <div class='gs_cmw animated fadeIn animated-fast'>
                                            <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                            <a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""gridRowRemove(this, " & R("id") & ", 'invite')"">Remove</a>
                                         </div>
                                    </div>
                                 </td>
                            </tr>"
                        )
                    Next
                    html.Append(
                    "        </tbody>" &
                    "    </table>")
                    phList.Controls.Add(New LiteralControl(html.ToString))
                End If
            Else
                hAction.Value = ""
                hActionValue.Value = ""
                hActionValue2.Value = ""
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try

    End Sub

    Private Function BuildGridRow(R As DataRow, IncludeRow As Boolean) As String
        Dim check As String = "<svg class='icon-checkmark-round' style='width:12px; height:12px;'><use xlink:href='/content/icons/icons.svg#icon-checkmark-round'></use></svg>"
        '<span style='height: 1rem; font-size: 0.75rem; color:#767c8c;'>(" & R("name") & ")</span>
        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td>" & R("username").ToString & "<br/></td>" &
            "                <td>" & R("fname").ToString & "</td>" &
            "                <td>" & R("lname").ToString & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & If(Common.ConvertBoolean(R("allowTransfer")), check, "") & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & If(Common.ConvertBoolean(R("allowProfiles")), check, "") & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & If(Common.ConvertBoolean(R("allowRecipient")), check, "") & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & If(Common.ConvertBoolean(R("allowInvoices")), check, "") & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & If(Common.ConvertBoolean(R("allowUsers")), check, "") & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & If(Common.ConvertBoolean(R("allowDepositSchedule")), check, "") & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & If(Common.ConvertBoolean(R("allowInternalInvoices")), check, "") & "</td>" &
            If(Not (Common.ConvertBoolean(R("superUser")) AndAlso SessionBasket.CurrentVisitor.User.SuperUser = False),
            "                <td Class=""action"">" &
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn animated-fast'>
                                        <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                        <a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditRow(this, " & R("id") & ", 0)"">Edit</a>
                                        <a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""editPassword(this, " & R("id") & ")"">Change Password</a>
                                        <a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditSave(this, " & R("id") & ", document.forms[0].id, '2fa')"">Reset 2FA</a>
                                        <a href = ""javascript:void(0)"" class='gs_cm_item text-danger' onclick=""gridRowRemove(this, " & R("id") & ",0)"">Remove From Here</a>
                                        <a href = ""javascript:void(0)"" class='gs_cm_item text-danger' onclick=""gridRowRemove(this, " & R("id") & ",1)"">Remove From All</a>
                                    </div>
                                 </div>" &
            "                </td>", "<td></td>") &
            If(IncludeRow, "</tr>", "")

    End Function


    Private Function BuildEditPopup() As String
        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID), New SqlParameter("@userid", Request.Params("id"))})

        Dim R As DataRow = Nothing
        Dim newRow As Boolean = False
        Dim readonlyMode As String = ""
        If Request.Params("id") <> "-1" AndAlso Request.Params("id") <> "" Then R = DT.Select("id=" & Request.Params("id"))(0)
        If R Is Nothing Then
            R = DT.NewRow
            newRow = True
        Else
            readonlyMode = " readonly='readonly'"
        End If
        Dim html As New StringBuilder
        Dim errors As String = ""
        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If

        If newRow = False Then
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Username:</label><div class='col-sm-8'><input type='text' id='txtUsername' name='txtUsername' class='form-control' " & readonlyMode & " value='" & R("username").ToString & "'/></div></div>")
        Else
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Invite Expires After:</label><div class='col-sm-8'>
                                <select id='cboExpire' name='cboExpire' class='form-control'>
                                    <option value='15'>15 min</option>
                                    <option value='30'>30 min</option>
                                    <option value='60'>1 hour</option>
                                    <option value='120'>2 hour</option>
                                    <option value='180'>3 hour</option>
                                    <option value='1440'>1 day</option>
                                    <option value='2880'>2 day</option>
                                </select></div></div>")
        End If
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>First Name:</label><div class='col-sm-8'><input type='text' id='txtFname' name='txtFname' class='form-control' " & readonlyMode & " value='" & R("fname").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Last Name:</label><div class='col-sm-8'><input type='text' id='txtLname' name='txtLname' class='form-control' " & readonlyMode & " value='" & R("lname").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Email Address:</label><div class='col-sm-8'><input type='text' id='txtEmail' name='txtEmail' class='form-control' " & readonlyMode & " value='" & R("emailAddress").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Transfers:</label><div class='col-sm-8'><div class='form-check'><div class='modCheckBox'><input type='checkbox' id='chkAllowTransfer' name='chkAllowTransfer' value='1' " & If(Common.ConvertBoolean(R("allowTransfer")), " checked='checked' ", "") & " /><label for='chkAllowTransfer'></label></div></div></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Profiles:</label><div class='col-sm-8'><div class='form-check'><div class='modCheckBox'><input type='checkbox' id='chkAllowProfiles' name='chkAllowProfiles' value='1' " & If(Common.ConvertBoolean(R("allowProfiles")), " checked='checked' ", "") & " /><label for='chkAllowProfiles'></label></div></div></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Recipients:</label><div class='col-sm-8'><div class='form-check'><div class='modCheckBox'><input type='checkbox' id='chkAllowRecipient' name='chkAllowRecipient' value='1' " & If(Common.ConvertBoolean(R("allowRecipient")), " checked='checked' ", "") & " /><label for='chkAllowRecipient'></label></div></div></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Transactions:</label><div class='col-sm-8'><div class='form-check'><div class='modCheckBox'><input type='checkbox' id='chkAllowInvoices' name='chkAllowInvoices' value='1' " & If(Common.ConvertBoolean(R("allowInvoices")), " checked='checked' ", "") & " /><label for='chkAllowInvoices'></label></div></div></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Users:</label><div class='col-sm-8'><div class='form-check'><div class='modCheckBox'><input type='checkbox' id='chkAllowUsers' name='chkAllowUsers' value='1' " & If(Common.ConvertBoolean(R("allowUsers")), " checked='checked' ", "") & " /><label for='chkAllowUsers'></label></div></div></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Deposits:</label><div class='col-sm-8'><div class='form-check'><div class='modCheckBox'><input type='checkbox' id='chkAllowDepositSchedule' name='chkAllowDepositSchedule' value='1' " & If(Common.ConvertBoolean(R("allowDepositSchedule")), " checked='checked' ", "") & " /><label for='chkAllowDepositSchedule'></label></div></div></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Allow Internal:</label><div class='col-sm-8'><div class='form-check'><div class='modCheckBox'><input type='checkbox' id='chkAllowInternal' name='chkAllowInternal' value='1' " & If(Common.ConvertBoolean(R("allowInternalInvoices")), " checked='checked' ", "") & " /><label for='chkAllowInternal'></label></div></div></div></div>")


        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "</form>"


    End Function


    Private Function SaveUser(ID As Integer, ExpireTime As String, Username As String, Fname As String, Lname As String, Email As String, AllowTransfer As Boolean, AllowProfiles As Boolean, AllowRecipient As Boolean, AllowInvoices As Boolean, AllowUsers As Boolean, AllowDepositSchedule As Boolean, AllowInternalInvoices As Boolean) As Boolean
        Dim errors As New List(Of DataItem)

        Dim newRow As Boolean = ID = -1

        If newRow Then
            If String.IsNullOrEmpty(Fname) Then errors.Add(New DataItem With {.ID = "txtFname", .Value = "First Name is required"})
            If String.IsNullOrEmpty(Lname) Then errors.Add(New DataItem With {.ID = "txtEmail", .Value = "Email Address is required"})
        End If

        If errors.Count = 0 Then
            If newRow Then
                Dim expireDate As DateTime = DateAdd(DateInterval.Minute, Val(ExpireTime) + 2, Now)

                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@fname", Fname))
                params.Add(New SqlParameter("@lname", Lname))
                params.Add(New SqlParameter("@emailAddress", Email))
                params.Add(New SqlParameter("@expireDate", expireDate))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@allowTransfer", Convert.ToInt16(AllowTransfer)))
                params.Add(New SqlParameter("@allowProfiles", Convert.ToInt16(AllowProfiles)))
                params.Add(New SqlParameter("@AllowRecipient", Convert.ToInt16(AllowRecipient)))
                params.Add(New SqlParameter("@allowInvoices", Convert.ToInt16(AllowInvoices)))
                params.Add(New SqlParameter("@allowUsers", Convert.ToInt16(AllowUsers)))
                params.Add(New SqlParameter("@allowDepositSchedule", Convert.ToInt16(AllowDepositSchedule)))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveUserInvite", params.ToArray)
                ID = DT.Rows(0).Item("id") 'refresh if new record
            Else
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@id", ID))
                params.Add(New SqlParameter("@username", SessionBasket.CurrentVisitor.User.Username))
                params.Add(New SqlParameter("@fname", SessionBasket.CurrentVisitor.User.Fname))
                params.Add(New SqlParameter("@lname", SessionBasket.CurrentVisitor.User.Lname))
                params.Add(New SqlParameter("@allowTransfer", Convert.ToInt16(AllowTransfer)))
                params.Add(New SqlParameter("@allowProfiles", Convert.ToInt16(AllowProfiles)))
                params.Add(New SqlParameter("@AllowRecipient", Convert.ToInt16(AllowRecipient)))
                params.Add(New SqlParameter("@allowInvoices", Convert.ToInt16(AllowInvoices)))
                params.Add(New SqlParameter("@allowUsers", Convert.ToInt16(AllowUsers)))
                params.Add(New SqlParameter("@allowDepositSchedule", Convert.ToInt16(AllowDepositSchedule)))

                params.Add(New SqlParameter("@allowInternalInvoices", Convert.ToInt16(AllowInternalInvoices)))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveUser", params.ToArray)
                ID = DT.Rows(0).Item("id") 'refresh if new record

                DT = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID), New SqlParameter("@userid", ID)})
                Dim rows As DataRow() = DT.Select("id=" & ID)
                If rows.Count > 0 Then
                    Response.Write(BuildGridRow(rows(0), True))
                End If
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
            params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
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

    Private Sub RemoveUser(ID As Integer, RemoveFlag As Integer)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@id", ID))
        params.Add(New SqlParameter("@username", ""))
        params.Add(New SqlParameter("@removeFlag", RemoveFlag))

        DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

        CType(Page.Master, SiteMaster).ShowInfo("Save Successful")
    End Sub

    Private Sub Reset2fa(ID As Integer)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@id", ID))
        params.Add(New SqlParameter("@twoFactorKeyID", ""))

        DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

        CType(Page.Master, SiteMaster).ShowInfo("Save Successful")
    End Sub



End Class
