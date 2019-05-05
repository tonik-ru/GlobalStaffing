Imports System.Data.SqlClient

Public Class Users
    Inherits Page

    Dim CN As New SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings("db").ConnectionString)

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Me.IsPostBack Then
            Select Case hAction.Value
                Case "save"
                    Dim id As String = Request.Form("__EVENTARGUMENT")
                    SaveUser(id, Request.Form("txtUsername" & id), Request.Form("txtFname" & id), Request.Form("txtLname" & id), Request.Form("chkAllowTransfer" & id) = "1", Request.Form("chkAllowProfiles" & id) = "1", Request.Form("chkAllowInvoices" & id) = "1")
                Case "password"
                    Dim id As String = Request.Form("__EVENTARGUMENT")
                    SavePassword(id, hActionValue.Value)
            End Select
        End If

        hAction.Value = ""
        BuildUserGrid()

        If SessionBasket.CurrentVisitor.Customer.User.SuperUser Then
            BuildCustomer()
        Else
            divCustomer.Visible = False
        End If

        CN.Close()
    End Sub

    Private Sub BuildCustomer()
        Dim CM As New SqlCommand("select * from customer", CN)
        Dim DA As New SqlDataAdapter(CM)
        Dim DT As New DataTable
        DA.Fill(DT)

        txtWallet.Text = DT.Rows(0).Item("entryWallet").ToString
        txtPrivateKey.Text = ""
        txtServiceWallet.Text = DT.Rows(0).Item("serviceWallet").ToString
        txtServiceFee.Text = DT.Rows(0).Item("serviceFee").ToString
        txtTaxFee.Text = DT.Rows(0).Item("taxFee").ToString
    End Sub
    Private Sub BuildUserGrid()

        Dim CM As New SqlCommand("select * from users", CN)
        Dim DA As New SqlDataAdapter(CM)
        Dim DT As New DataTable
        DA.Fill(DT)

        Dim output As New StringBuilder


        output.AppendLine("<div class='customTable'>")
        output.AppendLine("<div Class='row'>")
        output.AppendLine("<div Class='col'>Username</div><div Class='col'>First</div><div Class='col'>Last</div><div Class='col'>Transfers</div><div Class='col'>Profiles</div><div Class='col'>Invoices</div>")
        output.AppendLine("</div>")

        For Each R As DataRow In DT.Rows
            Dim id As String = R("id")
            output.AppendLine("<div Class='row'>")

            output.Append("<div class='col'><input type='text' id='txtUsername" & id & "' name='txtUsername" & id & "' value='" & R("username").ToString & "' /></div>")
            output.Append("<div class='col'><input type='text' id='txtFname" & id & "' name='txtFname" & id & "' value='" & R("fname").ToString & "' /></div>")
            output.Append("<div class='col'><input type='text' id='txtLname" & id & "' name='txtLname" & id & "' value='" & R("lname").ToString & "' /></div>")
            output.Append("<div class='col'><input type='checkbox' id='chkAllowTransfer" & id & "' name='chkAllowTransfer" & id & "' value='1' " & If(CBool(R("allowTransfer")), "checked='checked'", "") & " /></div>")
            output.Append("<div class='col'><input type='checkbox' id='chkAllowProfiles" & id & "' name='chkAllowProfiles" & id & "' value='1' " & If(CBool(R("allowProfiles")), "checked='checked'", "") & " /></div>")
            output.Append("<div class='col'><input type='checkbox' id='chkAllowInvoices" & id & "' name='chkAllowInvoices" & id & "' value='1' " & If(CBool(R("allowInvoices")), "checked='checked'", "") & " /></div>")
            output.Append("<div class='col'><a href='javascript:editUser(" & id & ")'>Edit</a> <a href='javascript:removeUser(" & id & ")'>Remove</a><a href='javascript:saveUser(" & id & ")'>Save</a><a href='javascript:cancelEdit(" & id & ")'>Cancel</a><a href='javascript:editPassword(" & id & ")'>Change PW</a></div>")

            output.AppendLine("</div>")
        Next


        output.AppendLine("<div Class='row'>")

        output.Append("<div class='col'><input type='text' id='txtUsername0' name='txtUsername0' value='' /></div>")
        output.Append("<div class='col'><input type='text' id='txtFname0' name='txtFname0' value='' /></div>")
        output.Append("<div class='col'><input type='text' id='txtLname0' name='txtLname0' value='' /></div>")
        output.Append("<div class='col'><input type='checkbox' id='chkAllowTransfer0' name='chkAllowTransfer0' value='1' /></div>")
        output.Append("<div class='col'><input type='checkbox' id='chkAllowProfiles0' name='chkAllowProfiles0' value='1' /></div>")
        output.Append("<div class='col'><input type='checkbox' id='chkAllowInvoices0' name='chkAllowInvoices0' value='1' /></div>")
        output.Append("<div class='col'><a href='javascript:saveUser(0)'>Add</a></div>")

        output.AppendLine("</div>")

        output.AppendLine("</div>")
        divUsers.Controls.Add(New LiteralControl(output.ToString))

    End Sub

    Private Sub SaveUser(ID As Integer, Username As String, Fname As String, Lname As String, AllowTransfer As Boolean, AllowProfiles As Boolean, AllowInvoices As Boolean)


    End Sub
    Private Sub SavePassword(ID As Integer, NewPassword As String)
        If NewPassword = "" Then
            ShowError("Password cannot be blank")
        ElseIf ValidatePassword(NewPassword) = False Then
            ShowError("Password must be at least 8 characters long and include at least one Upper Case, Lower Case, Digit")
        End If
    End Sub

    Private Sub ShowError(text As String)
        divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Error!</strong><br>" & text & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
    End Sub
    Private Sub ShowInfo(text As String)
        divError.Controls.Add(New LiteralControl("<div class='alert alert-success alert-dismissible fade show' role='alert'><strong>Error!</strong><br>" & text & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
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
