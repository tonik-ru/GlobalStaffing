Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Runtime.Serialization
Imports System.Web.Script.Serialization
Imports Microsoft.Ajax.Utilities
Imports VaultClient

Public Class siteUsers
    Public Shared Function Edit(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim DT As DataTable = SessionBasket.Users.Tables("User")

        Dim R As DataRow = Nothing
        Dim newRow As Boolean = False
        Dim readonlyMode As String = ""
        If ReqParams("id") <> "-1" AndAlso ReqParams("id") <> "" Then R = DT.Select("id=" & ReqParams("id"))(0)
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
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'>" + errors + "<button type='button' class='btn-close' data-dismiss='alert' aria-label='Close'></button></div>")
        End If

        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Email Address") & ":</label><div class='col-sm-8'><input type='text' id='txtEmail' name='txtEmail' class='form-control' " & readonlyMode & " value='" & R("emailAddress").ToString & "' autocomplete='new' onkeyup='gsContextMenu(this, event)' onpaste='gsContextMenu(this, event)' data-search='true' data-fetch='usersLookup()' data-update-sec='usersLookupApply()' data-selectclose='true'/></div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "First Name") & ":</label><div class='col-sm-8'><input type='text' id='txtFname' name='txtFname' class='form-control' " & readonlyMode & " value='" & R("fname").ToString & "' autocomplete='new'/></div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Last Name") & ":</label><div class='col-sm-8'><input type='text' id='txtLname' name='txtLname' class='form-control' " & readonlyMode & " value='" & R("lname").ToString & "' autocomplete='new'/></div></div>")
        If newRow = False Then
            html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Username") & ":</label><div class='col-sm-8'><input type='text' id='txtUsername' name='txtUsername' class='form-control' " & readonlyMode & " value='" & R("username").ToString & "'/></div></div>")
        Else
            html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Invite Expires After") & ":</label><div class='col-sm-8'>
                                <select id='cboExpire' name='cboExpire' class='form-select'>
                                    <option value='15'>15 " & LabelMgr.GetText(LabelMgr.eType.Label, "min") & "</option>
                                    <option value='30'>30 " & LabelMgr.GetText(LabelMgr.eType.Label, "min") & "</option>
                                    <option value='60'>1 " & LabelMgr.GetText(LabelMgr.eType.Label, "hr") & "</option>
                                    <option value='120'>2 " & LabelMgr.GetText(LabelMgr.eType.Label, "hr") & "</option>
                                    <option value='180'>3 " & LabelMgr.GetText(LabelMgr.eType.Label, "hr") & "</option>
                                    <option value='1440'>1 " & LabelMgr.GetText(LabelMgr.eType.Label, "day") & "</option>
                                    <option value='2880'>2 " & LabelMgr.GetText(LabelMgr.eType.Label, "day") & "</option>
                                </select></div></div>")
        End If
        html.Append("<hr/>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Allow Transfers") & ":</label><div class='col-sm-8'><div class='form-check'><div class='modCheckBox'><input type='checkbox' id='chkAllowTransfer' name='chkAllowTransfer' value='1' " & If(Common.ConvertBoolean(R("allowTransfer")), " checked='checked' ", "") & " /><label class='form-label' for='chkAllowTransfer'></label></div></div></div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Allow Profiles") & ":</label><div class='col-sm-8'><div class='form-check'><div class='modCheckBox'><input type='checkbox' id='chkAllowProfiles' name='chkAllowProfiles' value='1' " & If(Common.ConvertBoolean(R("allowProfiles")), " checked='checked' ", "") & " /><label class='form-label' for='chkAllowProfiles'></label></div></div></div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Allow Recipients") & ":</label><div class='col-sm-8'><div class='form-check'><div class='modCheckBox'><input type='checkbox' id='chkAllowRecipient' name='chkAllowRecipient' value='1' " & If(Common.ConvertBoolean(R("allowRecipient")), " checked='checked' ", "") & " /><label class='form-label' for='chkAllowRecipient'></label></div></div></div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Allow Transactions") & ":</label><div class='col-sm-8'><div class='form-check'><div class='modCheckBox'><input type='checkbox' id='chkAllowInvoices' name='chkAllowInvoices' value='1' " & If(Common.ConvertBoolean(R("allowInvoices")), " checked='checked' ", "") & " /><label class='form-label' for='chkAllowInvoices'></label></div></div></div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Allow Users") & ":</label><div class='col-sm-8'><div class='form-check'><div class='modCheckBox'><input type='checkbox' id='chkAllowUsers' name='chkAllowUsers' value='1' " & If(Common.ConvertBoolean(R("allowUsers")), " checked='checked' ", "") & " /><label class='form-label' for='chkAllowUsers'></label></div></div></div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Allow Deposits") & ":</label><div class='col-sm-8'><div class='form-check'><div class='modCheckBox'><input type='checkbox' id='chkAllowDepositSchedule' name='chkAllowDepositSchedule' value='1' " & If(Common.ConvertBoolean(R("allowDepositSchedule")), " checked='checked' ", "") & " /><label class='form-label' for='chkAllowDepositSchedule'></label></div></div></div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Allow Internal") & ":</label><div class='col-sm-8'><div class='form-check'><div class='modCheckBox'><input type='checkbox' id='chkAllowInternal' name='chkAllowInternal' value='1' " & If(Common.ConvertBoolean(R("allowInternalInvoices")), " checked='checked' ", "") & " /><label class='form-label' for='chkAllowInternal'></label></div></div></div></div>")


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent("<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "</form>")
        Return res

    End Function

    Public Shared Function Save(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim ID As Integer = ReqParams("id"),
            ExpireTime As String = ReqParams("cboExpire"),
            Username As String = ReqParams("txtUsername"),
            Fname As String = ReqParams("txtFname"),
            Lname As String = ReqParams("txtLname"),
            Email As String = ReqParams("txtEmail"),
            AllowTransfer As Boolean = ReqParams("chkAllowTransfer") = "1",
            AllowProfiles As Boolean = ReqParams("chkAllowProfiles") = "1",
            AllowRecipient As Boolean = ReqParams("chkAllowRecipient") = "1",
            AllowInvoices As Boolean = ReqParams("chkAllowInvoices") = "1",
            AllowUsers As Boolean = ReqParams("chkAllowUsers") = "1",
            AllowDepositSchedule As Boolean = ReqParams("chkAllowDepositSchedule") = "1",
            AllowInternalInvoices As Boolean = ReqParams("chkAllowInternal") = "1"


        Dim errors As New List(Of DataItem)

        Dim newRow As Boolean = ID = -1

        If newRow Then
            If String.IsNullOrEmpty(Fname) Then errors.Add(New DataItem With {.ID = "txtFname", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "firstRequired")})
            If String.IsNullOrEmpty(Email) Then errors.Add(New DataItem With {.ID = "txtEmail", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "emailRequired")})
        Else
            Dim errorResponse = siteCommon.IsAuthenticatedV2(Request, "UserPermission", 0, LabelMgr.GetText(LabelMgr.eType.Label, "Authentication Needed"))
            If errorResponse IsNot Nothing Then
                Return errorResponse
            End If
        End If

        If errors.Count = 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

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

                Dim theme As Theme = SessionBasket.CurrentTheme("")
                Dim link As String = "https://" & theme.URL & "/login?invite=" & HttpContext.Current.Server.UrlEncode(Common.Encrypt(expireDate & "," & ID))
                theme.SendEmail(Email, theme.Name & " invitation", "<p>" & Fname & "</p><p>Below is invitation link to your " & theme.Name & " account</p><a href='" & link & "'>Invitation</a>", "")

                Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
                Return res
            Else
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@id", ID))
                params.Add(New SqlParameter("@username", Username))
                'params.Add(New SqlParameter("@fname", SessionBasket.CurrentVisitor.User.Fname))
                'params.Add(New SqlParameter("@lname", SessionBasket.CurrentVisitor.User.Lname))
                params.Add(New SqlParameter("@allowTransfer", Convert.ToInt16(AllowTransfer)))
                params.Add(New SqlParameter("@allowProfiles", Convert.ToInt16(AllowProfiles)))
                params.Add(New SqlParameter("@AllowRecipient", Convert.ToInt16(AllowRecipient)))
                params.Add(New SqlParameter("@allowInvoices", Convert.ToInt16(AllowInvoices)))
                params.Add(New SqlParameter("@allowUsers", Convert.ToInt16(AllowUsers)))
                params.Add(New SqlParameter("@allowDepositSchedule", Convert.ToInt16(AllowDepositSchedule)))
                params.Add(New SqlParameter("@allowInternalInvoices", Convert.ToInt16(AllowInternalInvoices)))

                params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveUser", params.ToArray)
                ID = DT.Rows(0).Item("id") 'refresh if new record


                Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
                DT = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID), New SqlParameter("@userid", ID)})
                Dim rows As DataRow() = DT.Select("id=" & ID)
                If rows.Count > 0 Then
                    res.Content = New StringContent(BuildGridRow(rows(0), True))
                End If
                Return res
            End If
        Else
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If

    End Function
    Public Shared Function BuildGridRow(R As DataRow, IncludeRow As Boolean) As String
        Dim check As String = "<svg class='icon-checkmark-round' style='width:12px; height:12px;'><use xlink:href='ui/assets/content/icons/icons.svg#icon-checkmark-round'></use></svg>"
        '<span style='height: 1rem; font-size: 0.75rem; color:#767c8c;'>(" & R("name") & ")</span>
        Dim master As Boolean = SessionBasket.CurrentVisitor.ActiveCustomer.MasterUserID = R("id")
        Dim super As Boolean = SessionBasket.CurrentVisitor.User.SuperUser
        Dim myself As Boolean = SessionBasket.CurrentVisitor.User.ID = R("id")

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
            "                <td Class=""action"">" &
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                        <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                        <a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditRow(this, " & R("id") & ", 0)"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Edit") & "</a>
                                        " & If(master, "", "<a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""restrictPayees(this, " & R("id") & ", 0)"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Restrict Payees") & "</a>") & "
                                        <a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""editPassword(this, " & R("id") & ")"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Change Password") & "</a>
                                        <a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditSave(this, " & R("id") & ", document.forms[0].id, 'usersReset2fa')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Reset 2FA") & "</a>
                                       " & If((master AndAlso Not myself) OrElse (super AndAlso Not master), "<a href = ""javascript:void(0)"" class='gs_cm_item text-danger' data-name='" & R("username").ToString & "' onclick=""gridRowRemove(this, " & R("id") & ",0, '', 'User Removal')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Remove From Here") & "</a>", "") & "
                                       " & If(super AndAlso Not myself, "<a href = ""javascript:void(0)"" class='gs_cm_item text-danger' data-name='" & R("username").ToString & "' onclick=""gridRowRemove(this, " & R("id") & ",1, '', 'User Removal')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Remove From All") & "</a>", "") & "
                                    </div>
                                 </div>" &
            "                </td>" &
            If(IncludeRow, "</tr>", "")

    End Function

    Public Shared Function Password(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim ID As Integer = Val(ReqParams("id")),
            PasswordOld As String = ReqParams("txtPasswordOld"),
            NewPassword As String = ReqParams("txtPassword"),
            ConfirmPassword As String = ReqParams("txtPasswordC"),
            ResetRequired As String = ReqParams("chkReset")

        Dim itself As Boolean
        If ID <= 0 Then
            itself = True
            ID = SessionBasket.CurrentVisitor.User.ID
        End If


        Dim errors As New List(Of DataItem)
        If itself AndAlso Encryptor.EncryptString128Bit(SessionBasket.CurrentVisitor.User.Password, Common.Key) <> PasswordOld Then errors.Add(New DataItem With {.ID = "txtPassword", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "invalidOldPassword")})
        If String.IsNullOrEmpty(NewPassword) Then errors.Add(New DataItem With {.ID = "txtPassword", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "blankPassword")})
        If NewPassword <> ConfirmPassword Then errors.Add(New DataItem With {.ID = "txtPasswordC", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notMathcedPassword")})
        If Common.ValidatePassword(NewPassword) = False Then errors.Add(New DataItem With {.ID = "txtPassword", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "strongPassword")})

        If errors.Count = 0 Then
            If itself Then
                Dim errorResponse = siteCommon.IsAuthenticatedV2(Request, "ResetPassword", 0, LabelMgr.GetText(LabelMgr.eType.Label, "Authentication Needed"), SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Force, Questions:=siteCommon.eAuthenticateRequest.Force)
                If errorResponse IsNot Nothing Then
                    Return errorResponse
                End If
            Else
                Dim errorResponse = siteCommon.IsAuthenticatedV2(Request, "ResetPassword", 0, LabelMgr.GetText(LabelMgr.eType.Label, "Authentication Needed"))
                If errorResponse IsNot Nothing Then
                    Return errorResponse
                End If
            End If

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(NewPassword, Common.Key)))
            params.Add(New SqlParameter("@passResetRequired", If(ResetRequired = "1", 1, 0)))
            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

            DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500
            Dim message As New List(Of DataItem)
            message.Add(New DataItem With {.ID = "info", .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Password"), .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "passwordConfrimed")})

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            res.Content = New StringContent(js.Serialize(message), Encoding.UTF8, "application/json")
            Return res
        Else
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If
    End Function

    Public Shared Function ResetPin(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim ID As Integer = SessionBasket.CurrentVisitor.User.ID,
            txtPinOld As String = ReqParams("txtPinOld"),
            txtPinNew As String = ReqParams("txtPinNew"),
            txtPinConfirm As String = ReqParams("txtPinConfirm")


        Dim errors As New List(Of DataItem)
        If SessionBasket.CurrentVisitor.User.Pin <> txtPinOld Then
            errors.Add(New DataItem With {.ID = "txtPassword", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "invalidOldPin")})
        End If
        If txtPinNew <> txtPinConfirm Then
            errors.Add(New DataItem With {.ID = "txtPinNew", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notMatchedPin")})
        End If

        If errors.Count = 0 Then
            Dim errorResponse = siteCommon.IsAuthenticatedV2(Request, "ResetPin", 0, LabelMgr.GetText(LabelMgr.eType.Label, "Authentication Needed"), Pin:=siteCommon.eAuthenticateRequest.Skip, SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Force, Questions:=siteCommon.eAuthenticateRequest.Force)
            If errorResponse IsNot Nothing Then
                Return errorResponse
            End If

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@id", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@pin", txtPinNew))

            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

            SessionBasket.CurrentVisitor.User.Pin = txtPinNew
            SessionBasket.CurrentVisitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.Visitor

            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500
            Dim message As New List(Of DataItem)
            message.Add(New DataItem With {.ID = "info", .Value = LabelMgr.GetText(LabelMgr.eType.Label, "PIN code"), .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "pinConfirmed")})

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            res.Content = New StringContent(js.Serialize(message), Encoding.UTF8, "application/json")
            Return res
        Else
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If
    End Function

    Public Shared Function Reset2fa(Request As HttpRequestMessage) As HttpResponseMessage
        Dim errorResponse = siteCommon.IsAuthenticatedV2(Request, "Reset2fa", 0, LabelMgr.GetText(LabelMgr.eType.Label, "Authentication Needed"), SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Force, Questions:=siteCommon.eAuthenticateRequest.Force)
        If errorResponse IsNot Nothing Then
            Return errorResponse
        End If

        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        If ReqParams("id") = "-1" Then
            params.Add(New SqlParameter("@id", SessionBasket.CurrentVisitor.User.ID))
        Else
            params.Add(New SqlParameter("@id", ReqParams("id")))
        End If
        params.Add(New SqlParameter("@twoFactorKeyID", ""))
        params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
        params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

        DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

        'TODO .. remove old 2fa from vault

        DB.ExecuteDT(CN, "spSaveUserDeviceInvalidate", New SqlParameter() {New SqlParameter("@userID", ReqParams("id"))})

        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Dim message As New List(Of DataItem)
        message.Add(New DataItem With {.ID = "info", .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Two-Factor Authentication"), .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "2faConfirmed")})

        If ReqParams("id") = "-1" Then
            If SessionBasket.CurrentVisitor.User.TwoFactorKeyID <> "" Then
                Dim vault As New DataManager(Nothing) With {
                              .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                              .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                              .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}
                vault.RemoveData(New StorageKey(SessionBasket.CurrentVisitor.User.TwoFactorKeyID))
            End If

            SessionBasket.CurrentVisitor.User.TwoFactorKeyID = ""
            SessionBasket.CurrentVisitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.Visitor

            Notifications.SendUserNotification("2fa")
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(js.Serialize(message), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function Remove(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim ID As String = ReqParams("id"),
            RemoveFlag = ReqParams("arg1")

        If RemoveFlag = "invite" Then
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", ID))
            DB.ExecuteDT(CN, "spSaveUserInvite", params.ToArray)
        Else
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@username", ""))
            params.Add(New SqlParameter("@removeFlag", RemoveFlag))
            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

            DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

            If SessionBasket.CurrentVisitor.User.ID = ID Then
                'log off if user removed himself from customer
                SessionBasket.CurrentVisitor.User = Nothing
                SessionBasket.Visitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.Visitor
            End If
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function ChangeMaster(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim id As Integer = Val(ReqParams("id"))
        If id = 0 Then
            id = SessionBasket.CurrentVisitor.ActiveCustomer.ID
        End If

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", id))
        params.Add(New SqlParameter("@masterUserID", ReqParams("cboMaster")))
        params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
        params.Add(New SqlParameter("@versionStamp", SessionBasket.CurrentVisitor.ActiveCustomer.TimeStamp))
        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)
        SessionBasket.CurrentVisitor.ActiveCustomer.TimeStamp = DT.Rows(0).Item("timeStamp")
        SessionBasket.CurrentVisitor.ActiveCustomer.MasterUserID = ReqParams("cboMaster")
        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor

        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Dim message As New List(Of DataItem)
        message.Add(New DataItem With {.ID = "info", .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Master User"), .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "masterConfirmed")})

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(js.Serialize(message), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function ChangeGroup(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim C As Customer = SessionBasket.CurrentVisitor.Customers.FirstOrDefault(Function(x) x.ID = ReqParams("id"))
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", C.ID))
        params.Add(New SqlParameter("@tag", ReqParams("group").Replace(" ", "")))

        params.Add(New SqlParameter("@versionStamp", C.TimeStamp))
        Dim dt As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

        C.Tag = ReqParams("group").Replace(" ", "")
        C.TimeStamp = dt.Rows(0).Item("timeStamp")

        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(LoginCompanyItem(C, SessionBasket.CurrentVisitor.User.ID, False, 1, False))
        Return res
    End Function

    Public Shared Function PinCustomer(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim ID As Integer = Val(ReqParams("id")),
            Pin As Boolean = Common.ConvertBoolean(ReqParams("pin"))

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim C As Customer = SessionBasket.CurrentVisitor.Customers.FirstOrDefault(Function(x) x.ID = ID)
        Dim U As User = SessionBasket.CurrentVisitor.User
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@userID", U.ID))
        params.Add(New SqlParameter("@customerID", C.ID))
        params.Add(New SqlParameter("@pin", Pin))

        Dim dt As DataTable = DB.ExecuteDT(CN, "spSavePreferedCustomer", params.ToArray)

        C.PreferedCustomer = Pin

        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(CompanyList(U, CBool(ReqParams("view"))), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function AvailableCompanies(Request As HttpRequestMessage) As HttpResponseMessage
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(CompanyList(SessionBasket.CurrentVisitor.User, True), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function LoginCompanyItem(C As Customer, UserID As Integer, IncludeLI As Boolean, count As Integer, PopupView As Boolean) As String
        Dim text As String = ""

        Dim name As String
        If PopupView Then
            Dim link As String = "/wallets?switchC=" & HttpUtility.UrlEncode(Common.Encrypt(C.ID & "," & Now))
            name = "<a href='javascript:void(0)' onclick='cSwitch(" & C.ID & ", """ + link + """)'>" & C.Name & "</a>"
        Else
            name = C.Name
        End If

        If C.Tag <> "" Then
            text &= "<div class='log_cmpt_grp'>"
            If count > 10 Then
                text &= "<a href='javascript:void(0)' class='log_cmpt_pin' data-tooltip='" & If(C.PreferedCustomer, LabelMgr.GetText(LabelMgr.eType.Label, "Unpin User"), LabelMgr.GetText(LabelMgr.eType.Label, "Pin User")) & "' onclick='pinCustomer(" & C.ID & ", " & If(C.PreferedCustomer, "false", "true") & ", this, " & CInt(PopupView) & ");'><svg class='icon-pin'><use xlink:href='ui/assets/content/icons/icons.svg#icon-pin'></use></svg></a>"
            End If
            text &= "<span class='log_cmpt_comp'>" & C.Tag & "</span><span class='log_cmpt_name'>" & name & "</span>"
        Else
            text &= "<div class='log_cmpt_grp no_group'>"
            If count > 10 Then
                text &= "<a href='javascript:void(0)' class='log_cmpt_pin' data-tooltip='" & If(C.PreferedCustomer, LabelMgr.GetText(LabelMgr.eType.Label, "Unpin User"), LabelMgr.GetText(LabelMgr.eType.Label, "Pin User")) & "' onclick='pinCustomer(" & C.ID & ", " & If(C.PreferedCustomer, "false", "true") & ", this, " & CInt(PopupView) & ");'><svg class='icon-pin'><use xlink:href='ui/assets/content/icons/icons.svg#icon-pin'></use></svg></a>"
            End If
            text &= "<span class='log_cmpt_name'>" & name & "</span>"
        End If
        If PopupView = False AndAlso C.MasterUserID = UserID Then
            text &= "<a href='javascript:void(0)' class='log_cmpt_edit' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Label, "Edit group name") & "' onclick='editCustomer(" & C.ID & ",""" & C.Tag.Replace("""", "\""") & """, this);'><svg class='icon-pencil-square-o'><use xlink:href='ui/assets/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a>"
        End If
        text &= "</div>" 'end log_cmpt_grp

        Return If(IncludeLI, "<li data-id='" & C.ID & "' " & If(CInt(PopupView) <> 0, "class='gs_cm_item '", "") & ">", "") &
                "<input id='optCompnay" & C.ID & "' name='optCompany' type='radio' value='" & C.ID & "'>
                <label class='form-label' for='optCompnay" & C.ID & "'>
                " & text & "
                </label>
                " & If(IncludeLI, "</li>", "")
    End Function

    Public Shared Function CompanyList(U As User, PopupView As Boolean) As String
        Dim companyHTMLPinned As New StringBuilder
        Dim companyHTMLNotPinned As New StringBuilder
        Dim customerCount As Integer = SessionBasket.CurrentVisitor.Customers.Count
        For Each C In SessionBasket.CurrentVisitor.Customers
            If C.PreferedCustomer Then
                companyHTMLPinned.Append(siteUsers.LoginCompanyItem(C, U.ID, True, customerCount, PopupView))
            Else
                companyHTMLNotPinned.Append(siteUsers.LoginCompanyItem(C, U.ID, True, customerCount, PopupView))
            End If
        Next

        Dim output As New Dictionary(Of String, String)
        output.Add("pinned", companyHTMLPinned.ToString)
        output.Add("unpinned", companyHTMLNotPinned.ToString)

        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Return js.Serialize(output)
    End Function

    Public Shared Function InvalidateDevice(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim UserID As Integer = Val(ReqParams("userid")),
            DeviceIDs As String = Common.ConvertString(ReqParams("ids"))

        Dim params As New List(Of SqlParameter)
        If UserID > 0 Then params.Add(New SqlParameter("@userID", UserID))
        If DeviceIDs <> "" Then params.Add(New SqlParameter("@ids", DeviceIDs))

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim dt As DataTable = DB.ExecuteDT(CN, "spSaveUserDeviceInvalidate", params.ToArray)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function Unblock(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim UserID As Integer = Val(ReqParams("userid"))

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", UserID))
        params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim dt As DataTable = DB.ExecuteDT(CN, "spSaveUserUnblock", params.ToArray)

        For Each R As DataRow In dt.Rows
            SessionBasket.IpAddressLoginAttempts(R("ipAddress")) = Nothing
        Next

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function ResetQuestions(Request As HttpRequestMessage) As HttpResponseMessage
        Dim errorResponse = siteCommon.IsAuthenticatedV2(Request, "ResetQuestions", 0, LabelMgr.GetText(LabelMgr.eType.Label, "Authentication Needed"), SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Force, Questions:=siteCommon.eAuthenticateRequest.Skip)
        If errorResponse IsNot Nothing Then
            Return errorResponse
        End If

        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim U = SessionBasket.CurrentVisitor.User

        U.SecretQuestions = Nothing

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@operatorUserID", U.ID))
        params.Add(New SqlParameter("@customerID", 0))
        params.Add(New SqlParameter("@id", U.ID))
        params.Add(New SqlParameter("@username", U.Username))
        params.Add(New SqlParameter("@secretQuestionsID", U.SecretQuestionsID))
        params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
        params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

        SessionBasket.CurrentVisitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function SaveConfirmPayment(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim U = SessionBasket.CurrentVisitor.User
        Dim C = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim chkConfirmOutgoing = ReqParams("chkConfirmOutgoing") = "1"

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", C.ID))
        params.Add(New SqlParameter("@versionStamp", C.TimeStamp))
        params.Add(New SqlParameter("@confirmPaymentSMS", chkConfirmOutgoing))

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

        C.ConfirmPaymentSMS = chkConfirmOutgoing
        C.TimeStamp = DT.Rows(0).Item("timeStamp")

        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor


        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Dim message As New List(Of DataItem)
        message.Add(New DataItem With {.ID = "info", .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Notifications"), .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "notificationConfirmed")})

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(js.Serialize(message), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveNotifications(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim U = SessionBasket.CurrentVisitor.User
        Dim C = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim chkNotifyPaymentSMS = ReqParams("chkNotifyPaymentSMS") = "1",
            chkNotifyPaymentCompleteSMS = ReqParams("chkNotifyPaymentCompleteSMS") = "1",
            chkNotifyIncomeSMS = ReqParams("chkNotifyIncomeSMS") = "1",
            chkNotifyNewPayeeSMS = ReqParams("chkNotifyNewPayeeSMS") = "1",
            chkNotifyPaymentEmail = ReqParams("chkNotifyPaymentEmail") = "1",
            chkNotifyPaymentCompleteEmail = ReqParams("chkNotifyPaymentCompleteEmail") = "1",
            chkNotifyIncomeEmail = ReqParams("chkNotifyIncomeEmail") = "1",
            chkNotifyNewPayeeEmail = ReqParams("chkNotifyNewPayeeEmail") = "1"

        Dim chkSigninAlertSMS = ReqParams("chkSigninAlertSMS") = "1"

        Dim saveUserNotification As Boolean
        Dim saveCustomerNotification As Boolean

        Dim verificationNeeded As Boolean = False

        If chkNotifyNewPayeeEmail <> SessionBasket.NotificationActivated(eNotificationType.NewEntity, eNotificationMethod.Email) Then
            verificationNeeded = (chkNotifyNewPayeeEmail = False)
            saveUserNotification = True
        End If
        If chkNotifyNewPayeeSMS <> SessionBasket.NotificationActivated(eNotificationType.NewEntity, eNotificationMethod.SMS) Then
            verificationNeeded = (chkNotifyNewPayeeSMS = False)
            saveUserNotification = True
        End If
        If chkNotifyPaymentEmail <> SessionBasket.NotificationActivated(eNotificationType.Payment, eNotificationMethod.Email) Then
            verificationNeeded = (chkNotifyPaymentEmail = False)
            saveUserNotification = True
        End If
        If chkNotifyPaymentSMS <> SessionBasket.NotificationActivated(eNotificationType.Payment, eNotificationMethod.SMS) Then
            verificationNeeded = (chkNotifyPaymentSMS = False)
            saveUserNotification = True
        End If
        If chkNotifyPaymentCompleteEmail <> SessionBasket.NotificationActivated(eNotificationType.PaymentComplete, eNotificationMethod.SMS) Then
            saveUserNotification = True
        End If
        If chkNotifyIncomeEmail <> SessionBasket.NotificationActivated(eNotificationType.Income, eNotificationMethod.SMS) Then
            saveUserNotification = True
        End If

        If chkSigninAlertSMS <> C.SigninAlertSMS Then
            verificationNeeded = (chkSigninAlertSMS = False)
            saveCustomerNotification = True
        End If


        Dim errors As New List(Of DataItem)

        If U.Mobile = "" AndAlso (chkNotifyPaymentSMS OrElse
                                    chkNotifyPaymentCompleteSMS OrElse
                                    chkNotifyIncomeSMS OrElse
                                    chkNotifyNewPayeeSMS) Then
            errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "mobileMissing")})
        End If
        If U.Email = "" AndAlso (chkNotifyPaymentEmail OrElse
                                                                    chkNotifyPaymentCompleteEmail OrElse
                                                                    chkNotifyIncomeEmail OrElse
                                                                    chkNotifyNewPayeeEmail) Then
            errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "emailMissing")})
        End If

        If errors.Count = 0 Then
            If verificationNeeded Then
                Dim errorResponse = siteCommon.IsAuthenticatedV2(Request, "SaveNotifications", 0, LabelMgr.GetText(LabelMgr.eType.Label, "Authentication Needed"), SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Force, Questions:=siteCommon.eAuthenticateRequest.Force)
                If errorResponse IsNot Nothing Then
                    Return errorResponse
                End If
            End If

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            If saveUserNotification Then
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@userID", U.ID))
                params.Add(New SqlParameter("@customerID", C.ID))
                params.Add(New SqlParameter("@paymentSMS", chkNotifyPaymentSMS))
                params.Add(New SqlParameter("@paymentEmail", chkNotifyPaymentEmail))
                params.Add(New SqlParameter("@incomeSMS", chkNotifyIncomeSMS))
                params.Add(New SqlParameter("@incomeEmail", chkNotifyIncomeEmail))
                params.Add(New SqlParameter("@newPayeeSMS", chkNotifyNewPayeeSMS))
                params.Add(New SqlParameter("@newPayeeEmail", chkNotifyNewPayeeEmail))
                params.Add(New SqlParameter("@paymentCompleteSMS", chkNotifyPaymentCompleteSMS))
                params.Add(New SqlParameter("@paymentCompleteEmail", chkNotifyPaymentCompleteEmail))

                DB.ExecuteDT(CN, "spSaveCustomerNotifications", params.ToArray)
                SessionBasket.Notifications(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing
            End If

            If saveCustomerNotification Then
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", C.ID))
                params.Add(New SqlParameter("@versionStamp", C.TimeStamp))
                params.Add(New SqlParameter("@signinAlertSMS", chkSigninAlertSMS))

                C.SigninAlertSMS = chkSigninAlertSMS

                Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)
                C.TimeStamp = DT.Rows(0).Item("timeStamp")

                SessionBasket.Visitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.Visitor
            End If

            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500
            Dim message As New List(Of DataItem)
            message.Add(New DataItem With {.ID = "info", .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Notifications"), .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "notificationConfirmed")})

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            If saveUserNotification OrElse saveCustomerNotification Then
                res.Content = New StringContent(js.Serialize(message), Encoding.UTF8, "application/json")
            End If
            Return res
        Else
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If

    End Function

    Public Shared Function EditUserProfiles(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim DS As DataSet = SessionBasket.Users
        Dim dtProfile As DataTable = SessionBasket.Profiles
        Dim dtPermission As DataTable = DS.Tables(1)

        Dim html As New StringBuilder

        html.Append("<div class='f_scroll maxH_4'>")
        html.Append("<table id='uPayeeRestrict' class='w100 styled tiny noAction'>
                <thead>
                    <Tr>
                        <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Restricted") & "</th>
                        <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Payee") & "</th>
                        <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & "</th>
                    </tr>
                </thead>")

        For Each rP As DataRow In dtProfile.Rows
            Dim checked As Boolean = dtPermission.Select("userid=" & ReqParams("id") & " and profileID =" & rP("id")).Count > 0

            html.Append("
                <tr>
                    <td><input type='checkbox' value='" & rP("id") & "' " & If(checked, " checked ", "") & " /></td>
                    <td>" & rP("name") & "</td>
                    <td>" & rP("Type") & "<td>
                </tr>")
        Next

        html.Append("</table>")
        html.Append("</div>")

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(html.ToString)
        Return res
    End Function

    Public Shared Function SaveDevice(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim IDs As String = ReqParams("ids"),
            Name As String = ReqParams("name")
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        DB.ExecuteDT(CN, "spSaveUserDevice", New SqlParameter() {New SqlParameter("@ids", IDs), New SqlParameter("@name", Name)})

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Name.ToString)
        Return res
    End Function

    Public Shared Function SaveUserProfiles(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim IDs As String = ReqParams("ids"),
            ID As String = ReqParams("id")

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        DB.ExecuteDT(CN, "spSaveUserDestinationProfile", New SqlParameter() {New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID), New SqlParameter("@userID", ID), New SqlParameter("@profileIDs", IDs)})

        SessionBasket.Users = Nothing
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function SendInvite(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim ID As String = ReqParams("id")

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DT = DB.ExecuteDT(CN, "spGetUserInvite", New SqlParameter() {New SqlParameter("@id", ID)})
        Dim R As DataRow = DT.Rows(0)

        Dim Theme = SessionBasket.CurrentTheme("")

        Dim link As String = "https://" & Theme.URL & "/login?invite=" & HttpContext.Current.Server.UrlEncode(Common.Encrypt(R("expireDate") & "," & ID))
        Theme.SendEmail(R("emailAddress"), Theme.Name & " invitation", "<p>" & R("fname").ToString & "</p><p>Below is invitation link to your " & Theme.Name & " account</p><a href='" & link & "'>Invitation</a>", "")

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function UserLookup(Request As HttpRequestMessage) As HttpResponseMessage
        Throw New Exception("Discontinued feature.  too much info going out")

        'Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        'Dim email As String = ReqParams("email")

        'Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        'Dim DT = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@customerID", 0), New SqlParameter("@email", email), New SqlParameter("@scopeUserID", SessionBasket.CurrentVisitor.User.ID)})
        'Dim output As New List(Of Dictionary(Of String, String))

        'If DT.Rows.Count > 0 Then
        '    For Each R As DataRow In DT.Rows
        '        Dim u As New Dictionary(Of String, String)
        '        u.Add("id", R("id").ToString)
        '        u.Add("fname", R("fname").ToString)
        '        u.Add("lname", R("lname").ToString)
        '        u.Add("emailAddress", R("emailAddress").ToString)
        '        u.Add("username", R("username").ToString)

        '        output.Add(u)
        '    Next
        'End If

        'Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        'Dim js As New Script.Serialization.JavaScriptSerializer()
        'res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
        'Return res
    End Function

    <Obsolete>
    Public Shared Function TransactionApprovalRules(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim output As New Dictionary(Of String, Dictionary(Of String, Dictionary(Of String, Object)))

        Dim prep As New Dictionary(Of String, Dictionary(Of String, Object))
        For Each R In SessionBasket.GetCustomerApprovalRule(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Rows.OfType(Of DataRow).Select(Function(x) New ApprovalRule(x))
            Dim u As New Dictionary(Of String, Object)
            Dim u2 As New Dictionary(Of String, Object)
            Dim x As Dictionary(Of String, String)

            u.Add("id", R.ID)
            u.Add("CreateDate", R.CreateDate.ToShortDateString)
            u.Add("CreateBy", R.CreateBy)

            x = New Dictionary(Of String, String)
            x.Add("id", R.TriggerBy)
            x.Add("name", If(R.TriggerBy = 0, "Any", R.TriggerByName))
            u.Add("TriggerBy", x)

            u2 = New Dictionary(Of String, Object)
            u2.Add("id", R.ApproveBy1a)
            u2.Add("name", R.ApproveBy1aName)
            If R.ApproveBy1b > 0 Then
                Dim Alt = New Dictionary(Of String, Dictionary(Of String, String))
                x = New Dictionary(Of String, String)
                x.Add("id", R.ApproveBy1b)
                x.Add("name", R.ApproveBy1bName)
                Alt.Add("alt1", x)

                If R.ApproveBy1c > 0 Then
                    x = New Dictionary(Of String, String)
                    x.Add("id", R.ApproveBy1c)
                    x.Add("name", R.ApproveBy1cName)
                    Alt.Add("alt2", x)
                End If

                u2.Add("alt", Alt)
            End If
            u.Add("approveBy1", u2)

            u2 = New Dictionary(Of String, Object)
            u2.Add("id", R.ApproveBy2a)
            u2.Add("name", R.ApproveBy2aName)
            If R.ApproveBy2b > 0 Then
                Dim Alt = New Dictionary(Of String, Dictionary(Of String, String))
                x = New Dictionary(Of String, String)
                x.Add("id", R.ApproveBy2b)
                x.Add("name", R.ApproveBy2bName)
                Alt.Add("alt1", x)

                If R.ApproveBy2c > 0 Then
                    x = New Dictionary(Of String, String)
                    x.Add("id", R.ApproveBy2c)
                    x.Add("name", R.ApproveBy2cName)
                    Alt.Add("alt2", x)
                End If

                u2.Add("alt", Alt)
            End If
            u.Add("approveBy2", u2)

            x = New Dictionary(Of String, String)
            x.Add("id", R.ApproveBy3)
            x.Add("name", R.ApproveBy3Name)
            u.Add("approveBy3", x)

            x = New Dictionary(Of String, String)
            x.Add("id", R.ApproveBy4)
            x.Add("name", R.ApproveBy4Name)
            u.Add("approveBy4", x)

            x = New Dictionary(Of String, String)
            x.Add("id", R.ApproveBy5)
            x.Add("name", R.ApproveBy5Name)
            u.Add("approveBy5", x)

            x = New Dictionary(Of String, String)
            x.Add("id", R.FromAccountID)
            x.Add("name", If(R.FromAccountID = 0, "Any", R.FromAccountName))
            u.Add("fromAccountID", x)

            x = New Dictionary(Of String, String)
            x.Add("id", R.ToID)
            x.Add("name", If(R.ToID = 0, "Any", R.ToName))
            x.Add("typeID", R.ToType)
            x.Add("typeName", [Enum].GetName(GetType(ApprovalRule.eRuleTransactionType), R.ToType))
            u.Add("To", x)

            u.Add("amountFiat", FormatCurrency(R.AmountFiat))
            u.Add("dayInterval", R.DayInterval)

            prep.Add(R.ID, u)
        Next
        output.Add("rules", prep)

        prep = New Dictionary(Of String, Dictionary(Of String, Object))
        For Each W As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Where(Function(x) x.IsTransferAllowed)
            Dim u As New Dictionary(Of String, Object)
            u.Add("id", W.ID)
            u.Add("name", W.DisplayName)
            u.Add("type", W.TypeName)

            prep.Add(W.ID, u)
        Next
        output.Add("accounts", prep)


        prep = New Dictionary(Of String, Dictionary(Of String, Object))
        For Each R As DataRow In SessionBasket.Profiles.Select("active=1")
            Dim name As String = R("name").ToString
            If R("destinationWallet").ToString <> "" Then
                name &= " (" & Right(R("destinationWallet").ToString, 4) & ")"
            End If
            Dim withdrawExchangeID As Integer = Val(R("withdrawExchangeID").ToString)
            Dim type As String
            If Val(R("incomingTransfer").ToString) = 0 AndAlso R("incomingWallet").ToString = "" AndAlso withdrawExchangeID = 0 AndAlso R("destinationWallet").ToString.StartsWith("card:") = False Then
                type = "vendor"
            ElseIf Val(R("incomingTransfer").ToString) > 0 AndAlso R("incomingWallet").ToString <> "" AndAlso withdrawExchangeID = 0 Then
                type = "income"
            ElseIf withdrawExchangeID = 7 OrElse (R("withdrawBankID").ToString <> "" AndAlso (withdrawExchangeID = 1 OrElse withdrawExchangeID = 2 OrElse withdrawExchangeID = 3 OrElse withdrawExchangeID = 4)) Then
                type = "bank"
            ElseIf R("withdrawBankID").ToString = "" AndAlso (withdrawExchangeID = 3 OrElse withdrawExchangeID = 5) Then
                type = "wire"
            Else
                type = "invalid"
            End If

            Dim u As New Dictionary(Of String, Object)
            u.Add("id", R("id"))
            u.Add("name", name)
            u.Add("type", type)
            prep.Add(R("id"), u)
        Next
        output.Add("payees", prep)


        prep = New Dictionary(Of String, Dictionary(Of String, Object))
        For Each R As DataRow In SessionBasket.Users.Tables("User").Rows
            Dim u As New Dictionary(Of String, Object)
            u.Add("id", R("id"))
            u.Add("name", R("fname").ToString & " " & R("lname").ToString)
            prep.Add(R("id"), u)
        Next
        output.Add("users", prep)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Dim js As New Script.Serialization.JavaScriptSerializer()
        res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveCustomerApprovalRule(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim errors As New List(Of DataItem)


        If ReqParams("id") = "" Then
            errors.Add(New DataItem With {.ID = "id", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "idRequired")})
        End If
        If (ReqParams("approveBy5") <> "" AndAlso (ReqParams("approveBy4") = "" OrElse ReqParams("approveBy3") = "" OrElse ReqParams("approveBy2") = "" OrElse ReqParams("approveBy1") = "")) OrElse
            (ReqParams("approveBy4") <> "" AndAlso (ReqParams("approveBy3") = "" OrElse ReqParams("approveBy2") = "" OrElse ReqParams("approveBy1") = "")) OrElse
            (ReqParams("approveBy3") <> "" AndAlso (ReqParams("approveBy2") = "" OrElse ReqParams("approveBy1") = "")) OrElse
            (ReqParams("approveBy2") <> "" AndAlso ReqParams("approveBy1") = "") Then

            errors.Add(New DataItem With {.ID = "id", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "approveListOrder")})
        End If

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", ReqParams("id")))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
        If Val(ReqParams("triggerBy")) > 0 Then params.Add(New SqlParameter("@triggerBy", ReqParams("triggerBy")))
        If ReqParams("approveBy1a") <> "" Then params.Add(New SqlParameter("@approveBy1a", ReqParams("approveBy1a")))
        If ReqParams("approveBy1b") <> "" Then params.Add(New SqlParameter("@approveBy1b", ReqParams("approveBy1b")))
        If ReqParams("approveBy1c") <> "" Then params.Add(New SqlParameter("@approveBy1c", ReqParams("approveBy1c")))
        If ReqParams("approveBy2a") <> "" Then params.Add(New SqlParameter("@approveBy2a", ReqParams("approveBy2a")))
        If ReqParams("approveBy2b") <> "" Then params.Add(New SqlParameter("@approveBy2b", ReqParams("approveBy2b")))
        If ReqParams("approveBy2c") <> "" Then params.Add(New SqlParameter("@approveBy2c", ReqParams("approveBy2c")))
        If ReqParams("approveBy3") <> "" Then params.Add(New SqlParameter("@approveBy3", ReqParams("approveBy3")))
        If ReqParams("approveBy4") <> "" Then params.Add(New SqlParameter("@approveBy4", ReqParams("approveBy4")))
        If ReqParams("approveBy5") <> "" Then params.Add(New SqlParameter("@approveBy5", ReqParams("approveBy5")))
        If Val(ReqParams("fromID")) > 0 Then params.Add(New SqlParameter("@fromAccountID", ReqParams("fromID")))
        params.Add(New SqlParameter("@toType", ReqParams("toType")))
        If Val(ReqParams("toID")) > 0 Then params.Add(New SqlParameter("@toID", ReqParams("toID")))
        If ReqParams("amountFiat") <> "" Then params.Add(New SqlParameter("@amountFiat", ReqParams("amountFiat")))
        If ReqParams("dayInterval") <> "" Then params.Add(New SqlParameter("@dayInterval", ReqParams("dayInterval")))

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomerApprovalRule", params.ToArray)

        SessionBasket.GetCustomerApprovalRule(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(DT.Rows(0)("id"))
        Return res
    End Function

    Public Shared Function TransactionApproval(Request As HttpRequestMessage) As HttpResponseMessage
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Dim js As New Script.Serialization.JavaScriptSerializer()
        res.Content = New StringContent(js.Serialize(GetTransactionApprovals), Encoding.UTF8, "application/json")
        Return res
    End Function
    <Obsolete>
    Public Shared Function GetTransactionApprovals() As List(Of Dictionary(Of String, String))
        Dim user = SessionBasket.CurrentVisitor.User
        Dim output As New List(Of Dictionary(Of String, String))

        If user.SuperUser = False AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.MasterUserID <> user.ID Then
            Dim permission = SessionBasket.Users.Tables("User").Select($"id={user.ID}").Select(Function(x) New User.UserViewPermissionsViewFull(x)).FirstOrDefault
            If permission Is Nothing OrElse (permission.GetPermission("allowTransfer") = False AndAlso permission.GetPermission("allowUsers") = False) Then
                Return output
            End If
        End If

        Dim DS = SessionBasket.GetTransactionApprovals(user.ID)

        For Each R In DS.Tables(0).Rows
            'If Val(R("createBy").ToString) = userID Then
            '    Continue For
            'End If

            Dim u As New Dictionary(Of String, String)
            u.Add("id", R("id"))
            u.Add("transactionID", R("transactionID"))
            u.Add("customer", R("name"))
            u.Add("triggerBy", R("user").ToString)
            u.Add("amountFiat", R("fromAmountFiat"))
            u.Add("amountCoin", R("fromAmount"))
            u.Add("coinCode", R("fromCoinCode"))
            u.Add("type", R("type").ToString)
            u.Add("detail", R("detail").ToString)
            u.Add("createDate", R("createDate").ToString)
            u.Add("confirmDate", R("confirmDate").ToString)
            u.Add("action", 1)

            output.Add(u)
        Next

        Dim DT = SessionBasket.GetTransactionForSign(SessionBasket.CurrentVisitor.ActiveCustomer.ID)
        For Each R In DT.Rows
            Dim u As New Dictionary(Of String, String)
            u.Add("id", 0)
            u.Add("transactionID", R("id"))
            u.Add("customer", R("name"))
            u.Add("triggerBy", "")
            u.Add("amountFiat", R("fromAmountFiat"))
            u.Add("amountCoin", R("fromAmount"))
            u.Add("coinCode", R("fromCoinCode"))
            u.Add("type", R("type").ToString)
            u.Add("detail", R("detail").ToString)
            u.Add("createDate", R("createDate").ToString)
            u.Add("confirmDate", R("confirmDate").ToString)
            u.Add("action", 2)

            output.Add(u)
        Next

        Return output
    End Function

    Public Shared Function SaveTransactionApproval(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim transactionID As String = ReqParams("transactionID")
        Dim confirmed As Integer = ReqParams("confirmed") 'confirmed=1 or confirmed=0 to reject

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DT = DB.ExecuteDT(CN, "spProcessConfirmingTransaction", New SqlParameter() {New SqlParameter("@userID", SessionBasket.CurrentVisitor.User.ID), New SqlParameter("@transationID", transactionID), New SqlParameter("@confirmed", confirmed)})
        SessionBasket.IsNewTransactionWaiting = True

        Dim output As New Dictionary(Of String, String)
        output.Add("affected", DT.Rows(0)("affected").ToString)
        output.Add("waiting", DT.Rows(0)("waiting").ToString)

        SessionBasket.GetTransactionApprovals(SessionBasket.CurrentVisitor.User.ID) = Nothing

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Dim js As New Script.Serialization.JavaScriptSerializer()
        res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GenerateMerchantAPI(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim errorResponse = siteCommon.IsAuthenticatedV2(Request, "merchantAPI", 0, LabelMgr.GetText(LabelMgr.eType.Label, "Authentication Needed"))
        If errorResponse IsNot Nothing Then
            Return errorResponse
        End If

        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        If ActiveCustomer.MerchantApiKey = "" Then
            ActiveCustomer.MerchantApiKey = Guid.NewGuid.ToString
        End If

        Dim key As Byte()
        ReDim key(32)
        Dim generator = System.Security.Cryptography.RandomNumberGenerator.Create()
        generator.GetBytes(key)
        ActiveCustomer.MerchantApiSecret = Convert.ToBase64String(key)

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", ActiveCustomer.ID))
        params.Add(New SqlParameter("@versionStamp", ActiveCustomer.TimeStamp))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)
        ActiveCustomer.TimeStamp = DT.Rows(0).Item("timeStamp")

        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor


        Dim output As New Dictionary(Of String, String)
        output.Add("apikey", ActiveCustomer.MerchantApiKey)
        output.Add("secretKey", ActiveCustomer.MerchantApiSecret)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Dim js As New Script.Serialization.JavaScriptSerializer()
        res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function PrepareMerchantCard(Request As HttpRequestMessage) As HttpResponseMessage
        'WASNT MOVED TO REST YET

        Dim html As New StringBuilder

        Dim DS As DataSet = SessionBasket.Countries
        Dim countryHTML As New StringBuilder
        Dim yearHTML As New StringBuilder
        Dim monthHTML As New StringBuilder
        Dim phoneCountryHTML As New StringBuilder

        countryHTML.Append("<option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "Choose a country") & "</option>")
        For Each R As DataRow In DS.Tables(0).Rows
            countryHTML.Append("<option value='" & R("countryCode") & "'>" & R("CountryName") & "</option>")
            phoneCountryHTML.Append("<option data-code='+" & R("countryPhoneCode") & "' value='" & R("countryCode") & "'>" & R("CountryName") & "</option>")
        Next
        For i As Integer = Year(Today) To Year(Today) + 10
            yearHTML.Append("<option value='" & i & "'>" & i & "</option>")
        Next
        For i As Integer = 1 To 12
            monthHTML.Append("<option value='" & i & "'>" & i & "</option>")
        Next


        html.Append("
            <div Class='fg mb-3 row'>
                <Label Class='col-sm-12 col-md-3 col-form-label' for='txtCC'>" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Credit Card") & ":</label>
                <div Class='col-sm-12 col-md-9'>
                    <input Type='text' ID='txtCC' name='txtCC' placeholder='" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Card Number") & "' Class='form-control req' />
                </div>
            </div>
            <div Class='fg mb-3 row'>
                <Label Class='col-sm-3 col-form-label' for='cboCCMonth'>" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Expiration Date") & ":</label>
                <div Class='col-sm-12 col-md-9'>
                    <select ID='cboCCMonth' name='cboCCMonth' Class='form-select fl cn w49 req'><option value=''>" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Month") & "</option>" & monthHTML.ToString & "</select>
                    <select ID='cboCCYear' name='cboCCYear' Class='form-select fl cn w49 req'><option value=''>" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Year") & "</option>" & yearHTML.ToString & "</select>
                </div>
            </div>
            <div Class='fg mb-3 row'>
                <Label Class='col-sm-3 col-form-label' for='txtCVV'>" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "CVV") & ":</label>
                <div Class='col-sm-12 col-md-9'>
                    <input type='text' ID='txtCVV' name='txtCVV' placeholder='" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "CVV") & "' Class='form-control req' />
                </div>
            </div>

            <div Class='fg mb-3 row rowSeparatorTitle'><span>" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Cardholder Information") & "</span></div>

            <div Class='fg mb-3 row'>
                <Label Class='col-sm-3 col-form-label' for='cboCountry'>" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Country") & ":</label>
                <div Class='col-sm-9'>
                    <select ID='cboCountry' name='cboCountry' Class='form-select select2-country cboCountry req' onchange='getStates()'>" & countryHTML.ToString & "</select>
                </div>
            </div>
            <div Class='fg mb-3 row'>
                <Label Class='col-sm-3 col-form-label' for='txtFirst'>" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "First Name") & ":</label>
                <div Class='col-sm-9'>
                    <input type='text' ID='txtFirst' name='txtFirst' Class='form-control req' />
                </div>
            </div>
            <div Class='fg mb-3 row'>
                <Label Class='col-sm-3 col-form-label' for='txtLast'>" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Last Name") & ":</label>
                <div Class='col-sm-9'>
                    <input type='text' ID='txtLast' name='txtLast' Class='form-control req' />
                </div>
            </div>
            <div Class='fg mb-3 row'>
                <Label Class='col-sm-3 col-form-label' for='txtAddress1'>" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Address 1") & ":</label>
                <div Class='col-sm-9'>
                    <input type='text' id='txtAddress1' name='txtAddress1' Class='form-control req' />
                </div>
            </div>
            <div Class='fg mb-3 row'>
                <Label Class='col-sm-3 col-form-label' for='txtAddress2'>" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Address 2") & ":</label>
                <div Class='col-sm-9'>
                    <input type='text' id='txtAddress2' name='txtAddress2' Class='form-control' />
                </div>
            </div>
            <div Class='fg mb-3 row'>
                <Label Class='col-sm-3 col-form-label' for='txtCity'>" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "City") & ":</label>
                <div Class='col-sm-9'>
                    <input type='text' id='txtCity' name='txtCity' Class='form-control req' />
                </div>
            </div>
            <div Class='fg mb-3 row' id='divGatewayState' runat='server'>
                <Label Class='col-sm-3 col-form-label' for='cboState'>" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "State") & ":</label>
                <div Class='col-sm-9'>
                    <Select ID='cboState' name='cboState' Class='form-select req cboState' onchange='selStateUSC(this, 'hGatewayState')'></Select>
                </div>
            </div>
            <div Class='fg mb-3 row'>
                <Label Class='col-sm-3 col-form-label' for='txtPostalCode'>" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Postal Code") & ":</label>
                <div Class='col-sm-9'>
                    <input type='text' id='txtPostalCode' name='txtPostalCode' Class='form-control req' ClientIDMode='Static'/>
                </div>
            </div>
            <div Class='fg mb-3 row'>
                <Label Class='col-sm-3 col-form-label' for='txtNewMobile'>" & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Phone") & ":</label>
                <div Class='col-sm-9'>
                    <div Class='input-group mb-3 phoneVerify'>
                        <select id='cboPhone' name='cboPhone' Class='form-select select2-phonecode' onchange='phoneCodeInsert(this)' >" & phoneCountryHTML.ToString & "</select>
                        <input type='text' ID='txtPhone' name='txtPhone' Class='form-control req' onkeydown='phInput(this)'></asp:TextBox>
                    </div>
                </div>
            </div>
        ")



        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent("<form name='frmEdit' id='frmEdit' autocomplete='off' data-api='usersSaveMerchantCard'>" & html.ToString & "</form>")
        Return res
    End Function

    Public Shared Function SaveMerchantCard(Request As HttpRequestMessage) As HttpResponseMessage
        'WASNT MOVED TO REST YET
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim C = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim errors As New List(Of DataItem)

        Dim dt As DateTime
        DateTime.TryParse(ReqParams("cboCCMonth") & "/1/" & ReqParams("cboCCYear"), dt)

        If ReqParams("txtCC").Trim = "" OrElse dt.AddMonths(1).AddDays(-1) < Today OrElse Val(ReqParams("txtCVV").Trim) = 0 Then
            errors.Add(New DataItem With {.ID = "txtCC", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "ccRequired")})
        ElseIf ReqParams("txtFirst").Trim = "" OrElse ReqParams("txtLast").Trim = "" Then
            errors.Add(New DataItem With {.ID = "txtFirst", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "NameRequired")})
        ElseIf ReqParams("cboCountry") = "" OrElse ReqParams("txtAddress1") = "" OrElse ReqParams("txtAddress1") = "" OrElse ReqParams("txtCity") = "" OrElse ReqParams("txtPostalCode") = "" Then
            errors.Add(New DataItem With {.ID = "cboCountry", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "addressRequired")})
        ElseIf ReqParams("txtPhone") = "" Then
            errors.Add(New DataItem With {.ID = "txtPhone", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "phoneRequired")})
        End If

        If errors.Count = 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

            Dim setting = SessionBasket.MerchantSettings(C.ID)

            If setting.ccID <> "" Then
                vault.RemoveData(New VaultClient.StorageKey(setting.ccID))
            End If


            Dim temp As IStorageKey = vault.AddString(ReqParams("txtCC") & "^" & ReqParams("txtCVV") & "^" & ReqParams("cboCCMonth") & "^" & ReqParams("cboCCYear"))
            setting.ccID = temp.EncodedKey
            setting.ccExpDt = New DateTime(ReqParams("cboCCYear"), ReqParams("cboCCMonth"), 1).AddMonths(1).AddDays(-1)
            setting.ccLast4 = Right(ReqParams("txtCC"), 4)
            setting.CountryCode = ReqParams("cboCountry")
            setting.FirstName = ReqParams("txtFirst")
            setting.LastName = ReqParams("txtLast")
            setting.Address1 = ReqParams("txtAddress1")
            setting.Address2 = ReqParams("txtAddress2")
            setting.City = ReqParams("txtCity")
            setting.State = ReqParams("cboState")
            setting.PostalCode = ReqParams("txtPostalCode")
            setting.Phone = ReqParams("txtPhone")

            setting.Save(CN)

            SessionBasket.MerchantSettings(C.ID) = setting

            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim output As New Dictionary(Of String, Object)
            output.Add("action", "refresh")
            output.Add("message", "")
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
            Return res
        Else
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If

    End Function

    Private Shared Function GetFakeCustomer(reserveId As Integer) As Customer
        Dim c = New Customer With {.ReserveID = reserveId, .themeID = SessionBasket.CurrentTheme("").ID}
        Return c
    End Function

    Private Shared Function GetReserveId(theme As Theme, phone As String) As Integer
        If Not String.IsNullOrEmpty(phone) AndAlso phone.ToLower() = "us" Then
            Return 1 'ReservePoolMgr.GetWyrePoolId()
        Else
            Return theme.masterReserveID
        End If
    End Function

    Public Shared Function CreateNewCustomer(UserID As Integer, Name As String, ServiceFee As Decimal, TaxFee As Decimal, ExchangeFee As Decimal, Tag As String, ThemeUrl As String, phoneCountry As String,
                                             Optional company As String = "", Optional address1 As String = "", Optional address2 As String = "", Optional city As String = "", Optional state As String = "",
                                             Optional zip As String = "", Optional country As String = "", Optional phone As String = "", Optional mining As Boolean = False) As NewCustomerInfo
        'WASNT MOVED TO REST YET

        Dim Theme = SessionBasket.CurrentTheme(ThemeUrl)
        'Dim ServiceWallet As String = Theme.masterServiceWallet
        'Dim feeServiceWallet As String = Theme.masterFeeServiceWallet


        'If ThemeUrl = "" Then 'backoffice creation
        '    If Theme.masterCustomerID <> SessionBasket.CurrentVisitor.ActiveCustomer.ID Then
        '        Throw New gsException("Active Account is not master of the theme")
        '    End If
        'End If

        Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)


        Dim privateAddressID As Integer
        Dim publicAddressID As Integer
        Dim appID As Integer
        Dim reserveId As Integer = GetReserveId(Theme, phoneCountry)
        Dim tmpCustomer = GetFakeCustomer(reserveId)

        Dim output As New NewCustomerInfo
        Dim coin = New CryptoCoin() With {.CoinCode = "USDC", .Network = "ETH"}
        output.entryWallet = WalletPoolMgr.GetWalletsV2Async(coin, tmpCustomer).GetAwaiter().GetResult().First(Function(x) String.Compare(x.Wallet.network, coin.Network) = 0)
        output.refundWallet = WalletPoolMgr.GetWalletsV2Async(coin, tmpCustomer).GetAwaiter().GetResult().First(Function(x) String.Compare(x.Wallet.network, coin.Network) = 0)
        output.investWallet = WalletPoolMgr.GetWalletsV2Async(coin, tmpCustomer).GetAwaiter().GetResult().First(Function(x) String.Compare(x.Wallet.network, coin.Network) = 0)
        Dim bbWallet = output.entryWallet

        'If output.entryWallet.Provider <> eNetworkProvider.Blockchain Then
        '    bbWallet = WalletPoolMgr.GetWalletsAsync(coin).GetAwaiter().GetResult()
        'End If



        Dim exchangeSecretKeyID As String = ""
        'If exchangeSecretKey <> "" Then
        '    Dim temp As IStorageKey = vault.AddString(exchangeSecretKey)
        '    exchangeSecretKeyID = temp.EncodedKey
        'End If

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", -1))
        params.Add(New SqlParameter("@versionStamp", 0))
        params.Add(New SqlParameter("@name", Name))
        params.Add(New SqlParameter("@activeStatus", 1))
        params.Add(New SqlParameter("@tierID", 1))
        params.Add(New SqlParameter("@themeID", Theme.ID))
        params.Add(New SqlParameter("@entryWallet", output.entryWallet.Address))
        params.Add(New SqlParameter("@privateKeyID", output.entryWallet.EncodedKey))
        'params.Add(New SqlParameter("@serviceWallet", ServiceWallet))
        'params.Add(New SqlParameter("@feeserviceWallet", feeServiceWallet))
        params.Add(New SqlParameter("@serviceFee", ServiceFee))
        params.Add(New SqlParameter("@taxFee", TaxFee))
        params.Add(New SqlParameter("@exchangeFee", ExchangeFee))
        params.Add(New SqlParameter("@fiatCode", "USD"))
        params.Add(New SqlParameter("@coinCode", "USDC"))
        params.Add(New SqlParameter("@startDate", Today))
        params.Add(New SqlParameter("@refundWallet", output.refundWallet.Address))
        params.Add(New SqlParameter("@refundWalletPrivateKeyID", output.refundWallet.EncodedKey))
        'params.Add(New SqlParameter("@exchangeApiKey", exchangeApiKey))
        'params.Add(New SqlParameter("@exchangeProxy", txtExchangeProxy.Text))
        'params.Add(New SqlParameter("@exchangeSecretKeyID", exchangeSecretKeyID))
        params.Add(New SqlParameter("@signinAlertSMS", 0))
        params.Add(New SqlParameter("@updateBy", UserID))


        params.Add(New SqlParameter("@feeReplenishMin", -10))
        params.Add(New SqlParameter("@feeReplenishAmount", 20))
        params.Add(New SqlParameter("@feeExchange", 100))
        params.Add(New SqlParameter("@feeExchangeMin", 0.5))
        params.Add(New SqlParameter("@feeExchangeMax", 0.5))
        params.Add(New SqlParameter("@feeExchangeType", 2))
        params.Add(New SqlParameter("@feeWallet", 100))
        params.Add(New SqlParameter("@feeWalletMax", 0.5))
        params.Add(New SqlParameter("@feeWalletMin", 0.5))
        params.Add(New SqlParameter("@feeWalletType", 2))
        params.Add(New SqlParameter("@feeAnonymous", 100))
        params.Add(New SqlParameter("@feeAnonymousMin", 3))
        params.Add(New SqlParameter("@feeAnonymousMax", 10))
        params.Add(New SqlParameter("@feeAnonymousType", 2))
        params.Add(New SqlParameter("@feeCard", 10))
        params.Add(New SqlParameter("@feeCardType", 2))
        params.Add(New SqlParameter("@feeWithdrawCB", 1))
        params.Add(New SqlParameter("@feeWithdrawCBType", 4))
        params.Add(New SqlParameter("@feeWithdrawCBMax", 0))
        params.Add(New SqlParameter("@feeWithdrawCBMin", 0))
        params.Add(New SqlParameter("@feeWithdrawSWusdc", 0.3))
        params.Add(New SqlParameter("@feeWithdrawSWusdcType", 3))
        params.Add(New SqlParameter("@feeWithdrawSWusdcMax", 30))
        params.Add(New SqlParameter("@feeWithdrawSWusdcMin", 2))
        params.Add(New SqlParameter("@feeWithdrawSWoth", 1))
        params.Add(New SqlParameter("@feeWithdrawSWothType", 3))
        params.Add(New SqlParameter("@feeWithdrawSWothMax", 0))
        params.Add(New SqlParameter("@feeWithdrawSWothMin", 2))
        params.Add(New SqlParameter("@feeExchangeSpread", 1.4))
        If String.IsNullOrEmpty(Tag) = False Then params.Add(New SqlParameter("@tag", Tag))

        params.Add(New SqlParameter("@entryWalletProviderData", output.entryWallet.Wallet.walletData))
        params.Add(New SqlParameter("@entryWalletProviderId", output.entryWallet.Provider))
        'params.Add(New SqlParameter("@refundWalletReserveWalletNetwork", output.refundWallet.Network)) 'may be "WYRE" or target net
        params.Add(New SqlParameter("@refundWalletProviderData", output.refundWallet.Wallet.walletData))
        params.Add(New SqlParameter("@refundWalletProviderId", output.refundWallet.Provider))
        params.Add(New SqlParameter("@reserveId", reserveId))
        'params.Add(New SqlParameter("@bbWallet", bbWallet.Address))
        'params.Add(New SqlParameter("@bbSecretKeyID", bbWallet.EncodedKey))

        If company <> "" Then params.Add(New SqlParameter("@company", company))
        If address1 <> "" Then params.Add(New SqlParameter("@address1", address1))
        If address2 <> "" Then params.Add(New SqlParameter("@address2", address2))
        If city <> "" Then params.Add(New SqlParameter("@city", city))
        If state <> "" Then params.Add(New SqlParameter("@state", state))
        If zip <> "" Then params.Add(New SqlParameter("@zip", zip))
        If country <> "" Then params.Add(New SqlParameter("@country", country))
        If phone <> "" Then params.Add(New SqlParameter("@phone", phone))

        'params.Add(New SqlParameter("@allowGasReplenish", 1))

        If mining Then
            'params.Add(New SqlParameter("@allowSystemExchange", 1))

            Dim key As Byte()
            ReDim key(32)
            Dim generator = System.Security.Cryptography.RandomNumberGenerator.Create()
            generator.GetBytes(key)

            params.Add(New SqlParameter("@MerchantApiKey", Guid.NewGuid.ToString))
            params.Add(New SqlParameter("@merchantApiSecret", Convert.ToBase64String(key)))


            Dim basket = WalletPoolMgr.GetWalletsV2Async(coin, tmpCustomer).GetAwaiter().GetResult().First(Function(x) String.Compare(x.Wallet.network, coin.Network) = 0)
            params.Add(New SqlParameter("@miningHostingWallet", basket.Address))
            params.Add(New SqlParameter("@miningHostingPrivateKeyID", basket.EncodedKey))
        End If

        Dim igw = WalletPoolMgr.GetWalletsV2Async(coin, tmpCustomer).GetAwaiter().GetResult().First(Function(x) String.Compare(x.Wallet.network, coin.Network) = 0)
        params.Add(New SqlParameter("@incomingGasWallet", igw.Address))
        params.Add(New SqlParameter("@incomingGasPKID", igw.EncodedKey))
        Dim gw = WalletPoolMgr.GetWalletsV2Async(coin, tmpCustomer).GetAwaiter().GetResult().First(Function(x) String.Compare(x.Wallet.network, coin.Network) = 0)
        params.Add(New SqlParameter("@gasWallet", gw.Address))
        params.Add(New SqlParameter("@gasWalletPKID", gw.EncodedKey))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)
        output.CustomerID = DT.Rows(0).Item("id")

        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", -1))
        params.Add(New SqlParameter("@customerID", output.CustomerID))
        params.Add(New SqlParameter("@company", "Income"))
        params.Add(New SqlParameter("@name", "Income"))
        params.Add(New SqlParameter("@createBy", UserID))
        params.Add(New SqlParameter("@type", 1))
        DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
        privateAddressID = DT.Rows(0).Item("id")

        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", -1))
        params.Add(New SqlParameter("@customerID", output.CustomerID))
        params.Add(New SqlParameter("@company", "Income"))
        params.Add(New SqlParameter("@name", "Income"))
        params.Add(New SqlParameter("@createBy", UserID))
        params.Add(New SqlParameter("@type", 2))
        DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
        publicAddressID = DT.Rows(0).Item("id")


        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", -1))
        params.Add(New SqlParameter("@versionStamp", 0))
        params.Add(New SqlParameter("@customerID", output.CustomerID))
        params.Add(New SqlParameter("@addressID", privateAddressID))
        params.Add(New SqlParameter("@publicAddressID", publicAddressID))
        params.Add(New SqlParameter("@type", 1))
        params.Add(New SqlParameter("@name", "Income"))
        params.Add(New SqlParameter("@destinationWallet", output.entryWallet.Address))
        params.Add(New SqlParameter("@createBy", UserID))
        params.Add(New SqlParameter("@toCoinCode", "USDC"))
        params.Add(New SqlParameter("@fiatLimit7day", 0))
        params.Add(New SqlParameter("@fiatLimit30day", 0))
        params.Add(New SqlParameter("@locked", 1))
        params.Add(New SqlParameter("@incomingTransfer", 1))
        params.Add(New SqlParameter("@anonymousType", 0))

        params.Add(New SqlParameter("@dangerScore", If(SessionBasket.Visitor Is Nothing, 0, SessionBasket.CurrentVisitor.DangerMgr.DangerScore)))
        params.Add(New SqlParameter("@dangerScoreReason", If(SessionBasket.Visitor Is Nothing, 0, SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs)))
        DT = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)


        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", -1))
        params.Add(New SqlParameter("@customerID", output.CustomerID))
        params.Add(New SqlParameter("@company", "Expense"))
        params.Add(New SqlParameter("@name", "Expense"))
        params.Add(New SqlParameter("@createBy", UserID))
        params.Add(New SqlParameter("@type", 1))
        DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
        privateAddressID = DT.Rows(0).Item("id")

        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", -1))
        params.Add(New SqlParameter("@versionStamp", 0))
        params.Add(New SqlParameter("@customerID", output.CustomerID))
        params.Add(New SqlParameter("@addressID", privateAddressID))
        params.Add(New SqlParameter("@publicAddressID", privateAddressID))
        params.Add(New SqlParameter("@type", 1))
        params.Add(New SqlParameter("@name", "Service Expense"))
        params.Add(New SqlParameter("@destinationWallet", ""))
        params.Add(New SqlParameter("@createBy", UserID))
        params.Add(New SqlParameter("@toCoinCode", "USDC"))
        params.Add(New SqlParameter("@fiatLimit7day", 0))
        params.Add(New SqlParameter("@fiatLimit30day", 0))
        params.Add(New SqlParameter("@locked", 1))
        params.Add(New SqlParameter("@incomingTransfer", 2))
        params.Add(New SqlParameter("@anonymousType", 0))

        params.Add(New SqlParameter("@dangerScore", If(SessionBasket.Visitor Is Nothing, 0, SessionBasket.CurrentVisitor.DangerMgr.DangerScore)))
        params.Add(New SqlParameter("@dangerScoreReason", If(SessionBasket.Visitor Is Nothing, 0, SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs)))
        DT = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)


        'params = New List(Of SqlParameter)
        'params.Add(New SqlParameter("@id", -1))
        'params.Add(New SqlParameter("@customerID", output.CustomerID))
        'params.Add(New SqlParameter("@groupID", DBNull.Value))
        'params.Add(New SqlParameter("@name", "Reward Wallet " & Right(output.investWallet.Address, 5)))
        'params.Add(New SqlParameter("@updateBy", UserID))
        'params.Add(New SqlParameter("@SecretKeyID", output.investWallet.EncodedKey))
        'params.Add(New SqlParameter("@BankID", output.investWallet.Address))
        'params.Add(New SqlParameter("@BankName", "USDC"))
        'params.Add(New SqlParameter("@locked", 1))
        'params.Add(New SqlParameter("@investTypeID", 2))
        'params.Add(New SqlParameter("@investAccessKey", "AK-RZVAU8H9-JPHT3ZAB-TGWTLQLC-YBGUL6BT")) 'cochain
        'params.Add(New SqlParameter("@investSecretKeyID", "rcB6Tvv8HJ3w0wOsKOVeo1llqgFLVpXnf9gCSnRcCSzDLmwZ3e0EX/9ypPgDD4R+NOyEdH/AFd3HG2CMEyxNqgaD03c5o8wrXyDfJiqege4hKPFsE5mRG7WxzeATqbWaOyNS/EIEQWfo3zPj3Z5ExQ==")) 'SK-WUYQ24ZT-6GHBAGQM-ZPFWCFDN-263F2CF8
        'params.Add(New SqlParameter("@network", "ETH"))
        ''If Not String.IsNullOrEmpty(output.investWallet.Network) Then params.Add(New SqlParameter("@reserveWalletNetwork", output.investWallet.Network))
        'params.Add(New SqlParameter("@providerData", output.investWallet.Wallet.walletData))
        'params.Add(New SqlParameter("@providerId", output.investWallet.Provider))

        'DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
        'appID = DT.Rows(0).Item("id")
        'SessionBasket.Apps(output.CustomerID) = Nothing

        'params = New List(Of SqlParameter)
        'params.Add(New SqlParameter("@id", -1))
        'params.Add(New SqlParameter("@customerID", output.CustomerID))
        'params.Add(New SqlParameter("@typeID", 3))
        'params.Add(New SqlParameter("@updateBy", UserID))
        'params.Add(New SqlParameter("@name", "Rewards"))
        'params.Add(New SqlParameter("@investAPR", 7))
        'params.Add(New SqlParameter("@appID", appID))
        'DT = DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)


        If output.entryWallet.Provider = eNetworkProvider.Wyre Then
            Dim wcwSvc = Biz.Services.ServiceFactory.GetWyreCustomerWalletService()
            wcwSvc.ResetCache()
        End If

        Return output
    End Function
    Public Class NewCustomerInfo
        Public CustomerID As Integer
        Public entryWallet As WalletBasket
        Public refundWallet As WalletBasket
        Public investWallet As WalletBasket
        Public tempLoginUrl As String

        Public Property userID As Integer
    End Class
End Class
