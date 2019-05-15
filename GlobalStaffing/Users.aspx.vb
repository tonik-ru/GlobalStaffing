Imports System.Data.SqlClient
Imports VaultClient

Public Class Users
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            If Me.IsPostBack Then
                Select Case hAction.Value
                    Case "save"
                        Dim id As String = Request.Form("__EVENTARGUMENT")
                        SaveUser(id, Request.Form("txtUsername" & id), Request.Form("txtFname" & id), Request.Form("txtLname" & id), Request.Form("chkAllowTransfer" & id) = "1", Request.Form("chkAllowProfiles" & id) = "1", Request.Form("chkAllowInvoices" & id) = "1", Request.Form("txtToken"))
                    Case "password"
                        Dim id As String = Request.Form("__EVENTARGUMENT")
                        SavePassword(id, hActionValue.Value)
                    Case "remove"
                        Dim id As String = Request.Form("__EVENTARGUMENT")
                        RemoveUser(id)
                    Case "customer"
                        SaveCustomer()
                End Select
            End If

            hAction.Value = ""

            If SessionBasket.CurrentVisitor.Customer.User.SuperUser Then
                BuildUserGrid()
                BuildCustomer()
            Else
                divUsers.Controls.Add(New LiteralControl("<a href='javascript:void(0)' onclick='editPassword(this,""" & SessionBasket.CurrentVisitor.Customer.User.ID & """)'>Change Password</a>"))

                divCustomer.Visible = False
            End If

        Catch ex As Exception
            CType(Page.Master, SiteMaster).ShowError(ex.ToString)
        End Try

    End Sub

    Private Sub BuildCustomer()
        Dim C As Customer = SessionBasket.CurrentVisitor.Customer
        txtWallet.Text = C.EntryWallet
        txtPrivateKey.Text = ""
        txtServiceWallet.Text = C.ServiceWallet
        txtServiceFee.Text = C.ServiceFee
        txtTaxFee.Text = C.TaxFee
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

    Private Sub RemoveUser(ID As Integer)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.Customer.User.ID))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
        params.Add(New SqlParameter("@id", ID))
        params.Add(New SqlParameter("@username", ""))
        params.Add(New SqlParameter("@fname", DBNull.Value))
        params.Add(New SqlParameter("@lname", DBNull.Value))
        params.Add(New SqlParameter("@allowTransfer", DBNull.Value))
        params.Add(New SqlParameter("@allowProfiles", DBNull.Value))
        params.Add(New SqlParameter("@allowInvoices", DBNull.Value))
        params.Add(New SqlParameter("@password", ""))
        params.Add(New SqlParameter("@twoFactorKeyID", ""))


        DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

        CType(Page.Master, SiteMaster).ShowInfo("Save Successful")
    End Sub

    Private Sub SaveUser(ID As Integer, Username As String, Fname As String, Lname As String, AllowTransfer As Boolean, AllowProfiles As Boolean, AllowInvoices As Boolean, AccountingToken As String)
        If Username = "" Then
            CType(Page.Master, SiteMaster).ShowError("Username cannot be blank")
        Else
            Dim pharse As String = ""
            If ID <= 0 Then
                Dim R As Random = New Random(Now.Millisecond)

                Dim i As Integer

                Dim LetterCode As Integer = 0
                pharse = ""
                For i = 1 To 7
                    If R.Next(1, 3) = 1 Then
                        LetterCode = Math.Min(R.Next(65, 91), 90)
                    Else
                        LetterCode = Math.Min(R.Next(48, 58), 57)
                    End If

                    If pharse <> "" Then
                        If Asc(Right(pharse, 1)) = LetterCode OrElse Chr(LetterCode) = "O" Then
                            i = i - 1
                        Else
                            pharse &= Chr(LetterCode)
                        End If
                    Else
                        pharse = Chr(LetterCode)
                    End If
                Next

                Dim vault As New DataManager(Nothing) With {
                  .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                  .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                  .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                Dim temp As IStorageKey = vault.AddString(pharse)
                pharse = temp.EncodedKey
            End If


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
            params.Add(New SqlParameter("@password", ""))
            If String.IsNullOrEmpty(pharse) = False Then params.Add(New SqlParameter("@twoFactorKeyID", pharse))

            DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

            CType(Page.Master, SiteMaster).ShowInfo("Save Successful")
        End If
    End Sub

    Private Sub SavePassword(ID As Integer, NewPassword As String)
        If NewPassword = "" Then
            CType(Page.Master, SiteMaster).ShowError("Password cannot be blank")
        ElseIf ValidatePassword(NewPassword) = False Then
            CType(Page.Master, SiteMaster).ShowError("Password must be at least 8 characters long and include at least one Upper Case, Lower Case, Digit")
        Else
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.Customer.User.ID))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(NewPassword, Common.Key)))
            params.Add(New SqlParameter("@username", DBNull.Value))
            params.Add(New SqlParameter("@fname", DBNull.Value))
            params.Add(New SqlParameter("@lname", DBNull.Value))
            params.Add(New SqlParameter("@allowTransfer", DBNull.Value))
            params.Add(New SqlParameter("@allowProfiles", DBNull.Value))
            params.Add(New SqlParameter("@allowInvoices", DBNull.Value))
            params.Add(New SqlParameter("@twoFactorKeyID", DBNull.Value))


            DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

            CType(Page.Master, SiteMaster).ShowInfo("Save Successful")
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
        If txtToken.Text <> "" Then
            params.Add(New SqlParameter("accountingToken", txtToken.Text))
        End If

        C.EntryWallet = txtWallet.Text
        C.ServiceWallet = txtServiceWallet.Text
        C.ServiceFee = txtServiceFee.Text
        C.TaxFee = txtTaxFee.Text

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
