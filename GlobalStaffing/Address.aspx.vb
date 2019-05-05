Imports System.Data.SqlClient

Public Class Address
    Inherits Page

    Dim CN As New SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings("db").ConnectionString)

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Dim type As String
        type = Page.RouteData.Values("type")
        If String.IsNullOrEmpty(type) Then
            Response.Redirect("~/", True)
        ElseIf type = "Invoice" Then
            Me.Title = "Invoice Addresses"
        ElseIf type = "Profile" Then
            Me.Title = "Profile Addresses"
        Else
            Response.Redirect("~/", True)
            Exit Sub
        End If

        If Me.IsPostBack Then
            Select Case hAction.Value
                Case "save"
                    Dim id As String = Request.Form("__EVENTARGUMENT")
                    SaveAddress(id, Request.Form("txtName" & id), Request.Form("txtCompany" & id), Request.Form("txtCountry" & id), Request.Form("txtAddress1" & id), Request.Form("txtAddress2" & id) _
                                , Request.Form("txtCity" & id), Request.Form("txtState" & id), Request.Form("txtZip" & id), Request.Form("txtPhone" & id))
            End Select
        End If

        hAction.Value = ""
        BuildAddressGrid(type)
    End Sub

    Private Sub SaveAddress(Id As Integer, Name As String, Company As String, Country As String, Address1 As String, Address2 As String, City As String, State As String, Zip As String, Phone As String)

        SessionBasket.Addresses = Nothing
    End Sub

    Private Sub BuildAddressGrid(Type As String)
        Dim CM As New SqlCommand("select * from customerAddress", CN)
        Dim DA As New SqlDataAdapter(CM)
        Dim DT As New DataTable
        DA.Fill(DT)

        Dim output As New StringBuilder

        output.AppendLine("<div class='customTable'>")
        output.AppendLine("<div Class='row'>")
        output.AppendLine("<div Class='col'>Name</div><div Class='col'>Company</div><div Class='col'>Country</div><div Class='col'>Address 1</div><div Class='col'>Address 2</div><div Class='col'>City</div><div Class='col'>State</div><div Class='col'>Zip</div><div Class='col'>Phone</div>")
        output.AppendLine("</div>")

        For Each R As DataRow In DT.Rows
            Dim id As String = R("id")
            output.AppendLine("<div Class='row'>")

            output.Append("<div class='col'><input type='text' id='txtName" & id & "' name='txtName" & id & "' value='" & R("name").ToString & "' /></div>")
            output.Append("<div class='col'><input type='text' id='txtCompany" & id & "' name='txtCompany" & id & "' value='" & R("Company").ToString & "' /></div>")
            output.Append("<div class='col'><input type='text' id='txtCountry" & id & "' name='txtCountry" & id & "' value='" & R("country").ToString & "' /></div>")
            output.Append("<div class='col'><input type='text' id='txtAddress1" & id & "' name='txtAddress1" & id & "' value='" & R("address1").ToString & "' /></div>")
            output.Append("<div class='col'><input type='text' id='txtAddress2" & id & "' name='txtAddress2" & id & "' value='" & R("address2").ToString & "' /></div>")
            output.Append("<div class='col'><input type='text' id='txtCity" & id & "' name='txtCity" & id & "' value='" & R("city").ToString & "' /></div>")
            output.Append("<div class='col'><input type='text' id='txtState" & id & "' name='txtState" & id & "' value='" & R("state").ToString & "' /></div>")
            output.Append("<div class='col'><input type='text' id='txtZip" & id & "' name='txtZip" & id & "' value='" & R("zip").ToString & "' /></div>")
            output.Append("<div class='col'><input type='text' id='txtPhone" & id & "' name='txtPhone" & id & "' value='" & R("phone").ToString & "' /></div>")

            output.Append("<div class='col'><a href='javascript:editAddress(" & id & ")'>Edit</a> <a href='javascript:removeAddress(" & id & ")'>Remove</a><a href='javascript:saveAddress(" & id & ")'>Save</a><a href='javascript:cancelEdit(" & id & ")'>Cancel</a></div>")

            output.AppendLine("</div>")
        Next

        output.AppendLine("<div Class='row'>")

        output.Append("<div class='col'><input type='text' id='txtName0' name='txtName0' value='' /></div>")
        output.Append("<div class='col'><input type='text' id='txtCompany0' name='txtCompany0' value='' /></div>")
        output.Append("<div class='col'><input type='text' id='txtCountry0' name='txtCountry0' value='' /></div>")
        output.Append("<div class='col'><input type='text' id='txtAddress10' name='txtAddress10' value='' /></div>")
        output.Append("<div class='col'><input type='text' id='txtAddress20' name='txtAddress20' value='' /></div>")
        output.Append("<div class='col'><input type='text' id='txtCity0' name='txtCity0' value='' /></div>")
        output.Append("<div class='col'><input type='text' id='txtState0' name='txtState0' value='' /></div>")
        output.Append("<div class='col'><input type='text' id='txtZip0' name='txtZip0' value='' /></div>")
        output.Append("<div class='col'><input type='text' id='txtPhone0' name='txtPhone0' value='' /></div>")
        output.Append("<div class='col'><a href='javascript:saveAddress(0)'>Add</a></div>")

        output.AppendLine("</div>")

        output.AppendLine("</div>")
        divAddresses.Controls.Add(New LiteralControl(output.ToString))
    End Sub
End Class