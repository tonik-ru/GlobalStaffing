Imports System.Data.SqlClient
Imports System.Web.Script.Serialization

Public Class Recipient
    Inherits PageBase

    Dim sortColumn As String
    Dim sortDirection As String

    Dim qboExists As Boolean

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Dim html As New StringBuilder
            qboExists = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate <> "" OrElse SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic <> ""

            Select Case Request.Params("action")
                Case "edit"
                    Response.Clear()
                    Response.Write(BuildEditPopup)
                    Response.End()
                Case "save"
                    Response.Clear()

                    SaveAddress(Request.Params("id"), Request.Params("cboType"), Request.Params("txtName"), Request.Params("txtEmail"), Request.Params("txtCompany"), Request.Params("txtCountry"), Request.Params("txtAddress1"), Request.Params("txtAddress2") _
                                    , Request.Params("txtCity"), Request.Params("txtState"), Request.Params("txtZip"), Request.Params("txtPhone"), Request.Params("cboVendor"), Request.Params("cboCategory"), Request.Params("cboTrigger"))

                    Response.End()
                Case "remove"
                    Response.Clear()

                    SaveAddress(Request.Params("id"), -1, Request.Params("txtName"), Request.Params("txtEmail"), Request.Params("txtCompany"), Request.Params("txtCountry"), Request.Params("txtAddress1"), Request.Params("txtAddress2") _
                                    , Request.Params("txtCity"), Request.Params("txtState"), Request.Params("txtZip"), Request.Params("txtPhone"), Request.Params("cboVendor"), Request.Params("cboCategory"), Request.Params("cboTrigger"))

                    Response.End()
                Case "getQBlookup"
                    GetQBLookup()
                    Response.End()
            End Select
            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If


            If Page.IsPostBack = False Then
                sortColumn = Request.QueryString("sortCol")
                sortDirection = Request.QueryString("sortDir")

                html.Append(
                    "    <Table id='recipientsTable' Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    If(SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice, "            <th><a href=""javascript:void(sort('type','" & If(sortColumn <> "type", "asc", If(sortDirection = "asc", "desc", "asc")) & "'))"">Type</a></th>", "") &
                    "            <th><a href=""javascript:void(sort('name','" & If(sortColumn <> "name", "asc", If(sortDirection = "asc", "desc", "asc")) & "'))"">Name</a></th>" &
                    "            <th Class=""d-none d-sm-table-cell""><a href=""javascript:void(sort('company','" & If(sortColumn <> "company", "asc", If(sortDirection = "asc", "desc", "asc")) & "'))"">Company</a></th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Country</th>" &
                    "            <th Class=""d-none d-lg-table-cell"">Address</th>" &
                    If(qboExists, "            <th Class=""text-center d-none d-lg-table-cell"">Vendor</th>", "") &
                    If(qboExists, "            <th Class=""text-center d-none d-lg-table-cell"">Category</th>", "") &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")

                Dim DT As DataTable = SessionBasket.Addresses
                Dim rows As DataRow()
                If sortColumn <> "" AndAlso sortDirection <> "" Then
                    rows = DT.Select("", sortColumn & " " & sortDirection)
                Else
                    rows = DT.Select("", "name")
                End If
                For Each R As DataRow In rows
                    If R("type") = 3 AndAlso SessionBasket.CurrentVisitor.User.SuperUser = False Then
                        Continue For
                    End If
                    html.Append(BuildGridRow(R, True))
                Next

                html.Append(
                    "        </tbody>" &
                    "    </table>")

                phList.Controls.Add(New LiteralControl(html.ToString))
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try

    End Sub

    Private Sub GetQBLookup()
        Dim output As New List(Of List(Of DataItem))

        output.Add(SessionBasket.QBvendors(Request.Params("type")))
        output.Add(SessionBasket.QBcategories(Request.Params("type")))

        Response.Clear()
        Dim js As New JavaScriptSerializer()
        js.RecursionLimit = 500
        Response.Write(js.Serialize(output))
    End Sub

    Private Function SaveAddress(Id As Integer, TypeID As Integer, Name As String, Email As String, Company As String, Country As String, Address1 As String, Address2 As String, City As String, State As String, Zip As String, Phone As String, AccountingVendor As String, AccountingCategory As String, TriggerID As String) As Boolean
        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = Id = -1
        Dim resetQB As Boolean = False

        If TypeID <> -1 Then
            If TypeID < 1 Then errors.Add(New DataItem With {.ID = "cboType", .Value = "Type is required"})
            If String.IsNullOrEmpty(Name) Then errors.Add(New DataItem With {.ID = "txtName", .Value = "Name is required"})
            If String.IsNullOrEmpty(Company) Then errors.Add(New DataItem With {.ID = "txtCompany", .Value = "Company is required"})
            If TypeID = "1" AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.OutgoingAgreements AndAlso String.IsNullOrEmpty(Email) Then errors.Add(New DataItem With {.ID = "txtEmail", .Value = "Email is required"})
        End If

        If errors.Count = 0 Then
            If AccountingVendor = "-1" Then
                Dim comp As String = ""
                Dim token As String = ""
                Dim proxyKey As String = ""
                Select Case TypeID
                    Case "1"
                        token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPrivate
                        comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate
                        proxyKey = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPrivate
                    Case "2"
                        token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPublic
                        comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic
                        proxyKey = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPublic
                End Select


                Dim client As New QbOnline.QbMain
                Dim qbClient As QbOnline.Client.Impl.QBOnlineClient = SessionBasket.GetQBclient(comp, token, proxyKey)

                Try
                    AccountingVendor = client.CreateVendor(qbClient, Left(Request.Params("hVendor"), 16), Company, Phone, Country, City, State, Zip, Address1, Address2)
                Catch ex As Exception
                    errors.Add(New DataItem With {.ID = "cboVendor", .Value = "Vendor could not be saved - " & ex.ToString})
                End Try
                resetQB = True
            End If
        End If

        If errors.Count = 0 Then
            If AccountingCategory = "-1" Then
                Dim comp As String = ""
                Dim token As String = ""
                Dim proxyKey As String = ""
                Select Case TypeID
                    Case "1"
                        token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPrivate
                        comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate
                        proxyKey = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPrivate
                    Case "2"
                        token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPublic
                        comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic
                        proxyKey = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPublic
                End Select

                Dim client As New QbOnline.QbMain
                Dim qbClient As QbOnline.Client.Impl.QBOnlineClient = SessionBasket.GetQBclient(comp, token, proxyKey)

                Try
                    AccountingCategory = client.CreateCategory(qbClient, QbOnline.QbMain.eAccountType.Expense, Request.Params("hCategory"), QbOnline.QbMain.eAccountClassification.Expense, "OfficeGeneralAdministrativeExpenses")
                Catch ex As Exception
                    errors.Add(New DataItem With {.ID = "cboCategory", .Value = "Category could not be saved - " & ex.ToString})
                End Try
                resetQB = True
            End If
        End If

        If resetQB Then
            SessionBasket.ResetQbCache()
        End If

        If errors.Count = 0 Then
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", Id))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@company", Company))
            params.Add(New SqlParameter("@address1", Address1))
            params.Add(New SqlParameter("@address2", Address2))
            params.Add(New SqlParameter("@city", City))
            params.Add(New SqlParameter("@state", State))
            params.Add(New SqlParameter("@zip", Zip))
            params.Add(New SqlParameter("@country", Country))
            params.Add(New SqlParameter("@name", Name))
            params.Add(New SqlParameter("@emailAddress", Email))
            If Val(TriggerID) > 0 Then params.Add(New SqlParameter("@triggerID", TriggerID))
            params.Add(New SqlParameter("@phone", Phone))

            params.Add(New SqlParameter("@type", TypeID))
            params.Add(New SqlParameter("@accountingVendor", AccountingVendor))
            params.Add(New SqlParameter("@accountingCategory", AccountingCategory))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))



            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
            Id = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.Addresses = Nothing

            If TypeID > 0 Then 'not delete
                DT = SessionBasket.Addresses
                Dim rows As DataRow() = DT.Select("id=" & Id)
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


    Private vendors As New Dictionary(Of Integer, List(Of DataItem))
    Private categories As New Dictionary(Of Integer, List(Of DataItem))

    Private Function BuildGridRow(R As DataRow, IncludeRow As Boolean) As String
        Dim typeName As String = ""
        If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
            Select Case R("type")
                Case 1 : typeName = "<td>Private</td>"
                Case 2 : typeName = "<td>Public</td>"
                Case 3 : typeName = "<td>Internal</td>"
            End Select
        End If


        Dim vendor As String = ""
        Dim category As String = ""

        If qboExists Then
            If vendors.ContainsKey(R("type")) = False Then
                Try
                    vendors.Add(R("type"), SessionBasket.QBvendors(R("type")))
                Catch ex As Exception
                    Master.ShowError(ex.Message)
                    vendors.Add(R("type"), Nothing)
                End Try

                Try
                    categories.Add(R("type"), SessionBasket.QBcategories(R("type")))
                Catch ex As Exception
                    Master.ShowError(ex.Message)
                    categories.Add(R("type"), Nothing)
                End Try
            End If

            vendor = vendors(R("type"))?.FirstOrDefault(Function(x) x.ID = R("accountingVendor").ToString)?.Value
            category = categories(R("type"))?.FirstOrDefault(Function(x) x.ID = R("accountingCategory").ToString)?.Value

            If String.IsNullOrEmpty(vendor) AndAlso R("accountingVendor").ToString <> "" Then
                vendor = "- missing -"
            End If
            If String.IsNullOrEmpty(category) AndAlso R("accountingCategory").ToString <> "" Then
                category = "- missing -"
            End If
        End If


        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                " & typeName &
            "                <td>" & R("name").ToString & "</td>" &
            "                <td>" & R("Company").ToString & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & R("country").ToString & "</td>" &
            "                <td Class=""multiline d-none d-sm-table-cell"">" &
                                R("address1").ToString & " " & R("address2").ToString & "<br/>" & R("city").ToString & If(R("address1").ToString <> "", ", ", "") & R("state").ToString & " " & R("zip").ToString & "<br/>" & R("phone").ToString &
            "                </td>" &
            If(qboExists, "                <td Class=""text-center d-none d-lg-table-cell"">" & vendor & "</td>", "") &
            If(qboExists, "                <td Class=""text-center d-none d-lg-table-cell"">" & category & "</td>", "") &
            "                <td Class=""action"">" &
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn animated-fast'>
                                        <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                        <a href=""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditRow(this, " & R("id") & ", 0,800)"">Edit</a>
                                        <a href=""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditRow(this, -1 , " & R("id") & ", 800,'','Add Recipient')"">Clone</a>" &
            If(Common.ConvertBoolean(R("locked")), "", "<a href=""javascript:void(0)"" class='gs_cm_item text-danger' onclick=""gridRowRemove(this, " & R("id") & ")"">Remove</a>") &
            "                       </div>" &
            "                    </div>" &
            "                </td>" &
            If(IncludeRow, "</tr>", "")

    End Function

    Private Function BuildEditPopup() As String
        Dim DT As DataTable = SessionBasket.Addresses
        Dim R As DataRow = Nothing
        If Request.Params("id") <> "-1" AndAlso Request.Params("id") <> "" Then
            R = DT.Select("id=" & Request.Params("id"))(0)
        ElseIf Val(Request.Params("clonefromid")) > 0 Then
            R = DT.Select("id=" & Request.Params("clonefromid"))(0)
        End If

        If R Is Nothing Then
            R = DT.NewRow
            R("type") = 1
        End If
        Dim html As New StringBuilder

        Dim venderHTML As New StringBuilder
        Dim categoryHTML As New StringBuilder
        Dim triggerHTML As New StringBuilder

        Try
            If SessionBasket.QBvendors(Val(R("type").ToString))?.Count > 0 Then
                venderHTML.Append("<option value=''>-none-</option>")
                For Each item As DataItem In SessionBasket.QBvendors(Val(R("type").ToString))
                    venderHTML.Append("<option value='" & item.ID & "' " & If(R("accountingVendor").ToString = item.ID, " selected ", "") & ">" & item.Value & "</option>")
                Next

            End If
            If SessionBasket.QBvendors(Val(R("type").ToString)) IsNot Nothing Then
                venderHTML.Append("<option value='-1'>-- new record --</option>")
            End If
        Catch ex As Exception
            venderHTML.Append("<option value='" & R("accountingVendor").ToString & "'>ERROR RETRIEVING</option>")
        End Try
        Try
            If SessionBasket.QBcategories(Val(R("type").ToString))?.Count > 0 Then
                categoryHTML.Append("<option value=''>-none-</option>")
                For Each item As DataItem In SessionBasket.QBcategories(Val(R("type").ToString))
                    categoryHTML.Append("<option value='" & item.ID & "' " & If(R("accountingCategory").ToString = item.ID, " selected ", "") & ">" & item.Value & "</option>")
                Next
                categoryHTML.Append("<option value='-1'>-- new record --</option>")
            End If
        Catch ex As Exception
            categoryHTML.Append("<option value='" & R("accountingCategory").ToString & "'>ERROR RETRIEVING</option>")
        End Try

        triggerHTML.Append("<option value=''>-none-</option>")
        For Each row In SessionBasket.AgreementTriggers.Rows
            triggerHTML.Append("<option value='" & row("id") & "' " & If(R("triggerID").ToString = row("id").ToString, " selected ", "") & ">" & row("name") & "</option>")
        Next

        html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-7 col-sm-12'>")

        If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Type:</label><div class='col-sm-9'><select id='cboType' onChange='getQBLookup(this)' name='cboType' class='form-control'><option value='1' " & If(R("type").ToString = "1", " selected ", "") & ">Private</option><option value='2' " & If(R("type").ToString = "2", " selected ", "") & ">Public</option><option value='3' " & If(R("type").ToString = "3", " selected ", "") & ">Internal</option></select></div></div>")
        Else
            html.Append("<input type='hidden' id='cboType' name='cboType' value='1'/>")
        End If
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Name:</label><div class='col-sm-9'><input type='text' id='txtName' name='txtName' class='form-control' value='" & R("name").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Email:</label><div class='col-sm-9'><input type='text' id='txtEmail' name='txtEmail' class='form-control' value='" & R("emailAddress").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label twoline'>Company /<br>Full Name:</label><div class='col-sm-9'><input type='text' id='txtCompany' name='txtCompany' class='form-control' value='" & R("company").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Country:</label><div class='col-sm-9'><input type='text' id='txtCountry' name='txtCountry' class='form-control' value='" & R("country").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Address 1:</label><div class='col-sm-9'><input type='text' id='txtAddress1' name='txtAddress1' class='form-control' value='" & R("address1").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Address 2:</label><div class='col-sm-9'><input type='text' id='txtAddress2' name='txtAddress2' class='form-control' value='" & R("address2").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>City:</label><div class='col-sm-9'><input type='text' id='txtCity' name='txtCity' class='form-control' value='" & R("city").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>State:</label><div class='col-sm-9'><input type='text' id='txtState' name='txtState' class='form-control' value='" & R("state").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Zip:</label><div class='col-sm-9'><input type='text' id='txtZip' name='txtZip' class='form-control' value='" & R("zip").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Phone:</label><div class='col-sm-9'><input type='text' id='txtPhone' name='txtPhone' class='form-control' value='" & R("phone").ToString & "'/></div></div>")

        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("<div class='col-lg-5 col-sm-12'>")

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Vendor:</label><div class='col-sm-9'><select id='cboVendor' name='cboVendor' class='form-control' onChange='checkNewVendor(this,""" & Left(R("name").ToString, 16) & """)'>" & venderHTML.ToString & "</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Category:</label><div class='col-sm-9'><select id='cboCategory' name='cboCategory' class='form-control' onChange='checkNewCat(this)'>" & categoryHTML.ToString & "</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Agreement:</label><div class='col-sm-9'><select id='cboTrigger' name='cboTrigger' class='form-control'" & If(SessionBasket.CurrentVisitor?.ActiveCustomer?.OutgoingAgreements = False, "disabled='disabled'", "") & " >" & triggerHTML.ToString & "</select></div></div>")

        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        html.Append("<input type='hidden' id='hCategory' name='hCategory' value=''/>")
        html.Append("<input type='hidden' id='hVendor' name='hVendor' value=''/>")
        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "</form>"


    End Function
End Class