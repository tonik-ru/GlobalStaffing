Imports System.Data.SqlClient

Public Class Address
    Inherits PageBase

    Dim typeID As Integer
    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            Dim type As String

            type = Page.RouteData.Values("type")
            If String.IsNullOrEmpty(type) Then
                Response.Redirect("~/", True)
            ElseIf type = "Invoice" Then
                Me.Title = "Invoice Addresses"
                typeID = 1
            ElseIf type = "Profile" Then
                Me.Title = "Profile Addresses"
                typeID = 2
            Else
                Response.Redirect("~/", True)
                Exit Sub
            End If

            Master.ClearErrors()

            If Me.IsPostBack Then
                Select Case hAction.Value
                    Case "save"
                        Dim id As String = Request.Form("__EVENTARGUMENT")

                        ValidateFields(id)


                        If errorFields.Count = 0 Then
                            SaveAddress(id, typeID, Request.Form("txtName" & id), Request.Form("txtCompany" & id), Request.Form("txtCountry" & id), Request.Form("txtAddress1" & id), Request.Form("txtAddress2" & id) _
                                    , Request.Form("txtCity" & id), Request.Form("txtState" & id), Request.Form("txtZip" & id), Request.Form("txtPhone" & id), Request.Form("txtVendor" & id), Request.Form("txtCategory" & id))

                            Master.ShowInfo("Save Successful")
                        Else
                            Master.ShowError(Join(errorText.ToArray, "<br/>"))
                        End If
                    Case "remove"
                        Dim id As String = Request.Form("__EVENTARGUMENT")

                        SaveAddress(id, 0, Request.Form("txtName" & id), Request.Form("txtCompany" & id), Request.Form("txtCountry" & id), Request.Form("txtAddress1" & id), Request.Form("txtAddress2" & id) _
                                    , Request.Form("txtCity" & id), Request.Form("txtState" & id), Request.Form("txtZip" & id), Request.Form("txtPhone" & id), Request.Form("txtVendor" & id), Request.Form("txtCategory" & id))

                        Master.ShowInfo("Save Successful")

                End Select
            End If

            hAction.Value = ""
            BuildAddressGrid(type)
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try

    End Sub

    Private Sub ValidateFields(id As String)
        'TODO: address validation
    End Sub

    Private Sub SaveAddress(Id As Integer, TypeID As Integer, Name As String, Company As String, Country As String, Address1 As String, Address2 As String, City As String, State As String, Zip As String, Phone As String, AccountingVendor As String, AccountingCategory As String)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", Id))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
        params.Add(New SqlParameter("@company", Company))
        params.Add(New SqlParameter("@address1", Address1))
        params.Add(New SqlParameter("@address2", Address2))
        params.Add(New SqlParameter("@city", City))
        params.Add(New SqlParameter("@state", State))
        params.Add(New SqlParameter("@zip", Zip))
        params.Add(New SqlParameter("@country", Country))
        params.Add(New SqlParameter("@name", Name))
        params.Add(New SqlParameter("@phone", Phone))
        params.Add(New SqlParameter("@type", TypeID))
        params.Add(New SqlParameter("@accountingVendor", AccountingVendor))
        params.Add(New SqlParameter("@accountingCategory", AccountingCategory))
        params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.Customer.User.ID))


        DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)

        SessionBasket.Addresses = Nothing
    End Sub

    Private Sub BuildAddressGrid(Type As String)
        Dim DT As DataTable = SessionBasket.Addresses

        Dim output As New StringBuilder
        Dim disabled As String = "disabled"
        Dim read As String = "readonly"

        output.AppendLine("<div class='customTable'>")
        output.AppendLine("<div Class='ct_thead'>")
        output.AppendLine("<div Class='ct_col'>Name</div><div Class='ct_col'>Company</div><div Class='ct_col'>Country</div><div Class='ct_col'>Address 1</div><div Class='ct_col'>Address 2</div><div Class='ct_col'>City</div><div Class='ct_col'>State</div><div Class='ct_col'>Zip</div><div Class='ct_col'>Phone</div><div class='ct_col action'></div>")
        If Page.RouteData.Values("type") = "Invoice" Then
            output.Append("<div Class='ct_col'>Vendor</div><div Class='ct_col'>Category</div>")
        End If
        output.AppendLine("</div>")

        For Each R As DataRow In DT.Select("type = " & typeID)
            Dim id As String = R("id")
            output.AppendLine("<div Class='ct_row'>")

            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtName" & id) & "' " & read & " type='text' id='txtName" & id & "' name='txtName" & id & "' value='" & R("name").ToString & "' /></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtCompany" & id) & "' " & read & " type='text' id='txtCompany" & id & "' name='txtCompany" & id & "' value='" & R("Company").ToString & "' /></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtCountry" & id) & "' " & read & " type='text' id='txtCountry" & id & "' name='txtCountry" & id & "' value='" & R("country").ToString & "' /></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtAddress1" & id) & "' " & read & " type='text' id='txtAddress1" & id & "' name='txtAddress1" & id & "' value='" & R("address1").ToString & "' /></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtAddress2" & id) & "' " & read & " type='text' id='txtAddress2" & id & "' name='txtAddress2" & id & "' value='" & R("address2").ToString & "' /></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtCity" & id) & "' " & read & " type='text' id='txtCity" & id & "' name='txtCity" & id & "' value='" & R("city").ToString & "' /></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtState" & id) & "' " & read & " type='text' id='txtState" & id & "' name='txtState" & id & "' value='" & R("state").ToString & "' /></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtZip" & id) & "' " & read & " type='text' id='txtZip" & id & "' name='txtZip" & id & "' value='" & R("zip").ToString & "' /></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtPhone" & id) & "' " & read & " type='text' id='txtPhone" & id & "' name='txtPhone" & id & "' value='" & R("phone").ToString & "' /></div>")

            If Page.RouteData.Values("type") = "Invoice" Then
                output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtVendor" & id) & "' " & read & " type='text' id='txtVendor" & id & "' name='txtVendor" & id & "' value='" & R("accountingVendor").ToString & "' /></div>")
                output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtCategory" & id) & "' " & read & " type='text' id='txtCategory" & id & "' name='txtCategory" & id & "' value='" & R("accountingCategory").ToString & "' /></div>")
            End If

            output.Append("<div class='ct_col tools'><div class='ct_tools_a'><a href='javascript:void(0)' onclick='editRow(this," & id & ")' class='ct_edit' data-tooltip='Edit'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a> <a href='javascript:void(0)' onclick='removeAddress(this," & id & ")' class='ct_del' data-tooltip='Remove'><svg class='icon-trash-o'><use xlink:href='/content/icons/icons.svg#icon-trash-o'></use></svg></a></div> <div class='ct_tools_b'><a href='javascript:void(saveAddress(" & id & "))' data-tooltip='Save' class='ct_save'><svg class='icon-checkmark-round'><use xlink:href='/content/icons/icons.svg#icon-checkmark-round'></use></svg></a><a href='javascript:void(0)' onclick='cancelEdit(this," & id & ")' data-tooltip='Cancel' class='ct_cancel'><svg class='icon-cross-mark'><use xlink:href='/content/icons/icons.svg#icon-cross-mark'></use></svg></a></div> </div>")

            output.AppendLine("</div>")
        Next

        output.AppendLine("<div Class='ct_row new'>")

        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtName0") & "' type='text' id='txtName0' name='txtName0' value='' placeholder='Name...' /></div>")
        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtCompany0") & "' type='text' id='txtCompany0' name='txtCompany0' value='' placeholder='Company...' /></div>")
        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtCountry0") & "' type='text' id='txtCountry0' name='txtCountry0' value='' placeholder='Country...' /></div>")
        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtAddress10") & "' type='text' id='txtAddress10' name='txtAddress10' value='' placeholder='Address 1...' /></div>")
        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtAddress20") & "' type='text' id='txtAddress20' name='txtAddress20' value='' placeholder='Address 2...' /></div>")
        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtCity0") & "' type='text' id='txtCity0' name='txtCity0' value='' placeholder='City...' /></div>")
        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtState0") & "' type='text' id='txtState0' name='txtState0' value='' placeholder='State...' /></div>")
        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtZip0") & "' type='text' id='txtZip0' name='txtZip0' value='' placeholder='Zip...' /></div>")
        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtPhone0") & "' type='text' id='txtPhone0' name='txtPhone0' value='' placeholder='Phone...' /></div>")
        If Page.RouteData.Values("type") = "Invoice" Then
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtVendor0") & "' type='text' id='txtVendor0' name='txtVendor0' value='' placeholder='Accounting Vendor...' /></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtCategory0") & "' type='text' id='txtCategory0' name='txtCategory0' value='' placeholder='Accounting Category...' /></div>")
        End If

        output.Append("<div class='ct_col tools'><div class='ct_tools_b'><a href='javascript:void(saveAddress(" & 0 & "))' data-tooltip='Save' class='ct_save'><svg class='icon-checkmark-round'><use xlink:href='/content/icons/icons.svg#icon-checkmark-round'></use></svg></a><a href='javascript:void(0)' onclick='cancelEdit(this,""" & 0 & """)' data-tooltip='Cancel' class='ct_cancel'><svg class='icon-cross-mark'><use xlink:href='/content/icons/icons.svg#icon-cross-mark'></use></svg></a></div> </div>")

        output.AppendLine("</div>")
        output.AppendLine("</div>")

        output.Append("<div class='ct_addnew'><a href='javascript:addRow(0)' class='btn btn-primary'>Add Address</a></div>")

        divAddresses.Controls.Add(New LiteralControl(output.ToString))
    End Sub
End Class