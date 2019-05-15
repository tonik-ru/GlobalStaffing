Imports System.Data.SqlClient
Imports VaultClient

Public Class Profiles
    Inherits PageBase


    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            Master.ClearErrors()

            If Me.IsPostBack Then
                Select Case hAction.Value
                    Case "save"
                        Dim id As String = Request.Form("__EVENTARGUMENT")

                        ValidateFields(id)

                        If errorFields.Count = 0 Then
                            SaveProfile(id, Request.Form("txtName" & id), Request.Form("cboAddress" & id), Request.Form("cboType" & id), Request.Form("txtAPIkey" & id), Request.Form("txtSecretKey" & id) _
                                    , Request.Form("txtWallet" & id), Request.Form("cboCoin" & id), Request.Form("txtLimit" & id), Common.ConvertBoolean(Request.Form("chkPayroll" & id)))

                            Master.ShowInfo("Save Successful")
                        Else
                            preserveInputValues = True
                            Master.ShowError(Join(errorText.ToArray, "<br/>"))
                        End If
                    Case "remove"
                        Dim id As String = Request.Form("__EVENTARGUMENT")

                        SaveProfile(id, Request.Form("txtName" & id), Request.Form("cboAddress" & id), -1, Request.Form("txtAPIkey" & id), Request.Form("txtSecretKey" & id) _
                                , Request.Form("txtWallet" & id), Request.Form("cboCoin" & id), Request.Form("txtLimit" & id), Common.ConvertBoolean(Request.Form("chkPayroll" & id)))

                        Master.ShowInfo("Save Successful")

                End Select
            End If

            hAction.Value = ""
            BuildProfileGrid()
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try
    End Sub

    Private Sub ValidateFields(id As String)
        If String.IsNullOrEmpty(Request.Form("txtName" & id)) Then
            errorFields.Add("txtName" & id)
            errorText.Add("Profile name is missing")
        End If
        If String.IsNullOrEmpty(Request.Form("cboAddress" & id)) Then
            errorFields.Add("cboAddress" & id)
            errorText.Add("Address is required")
        End If
        If Val(Request.Form("cboType" & id)) > 0 Then 'exchange
            If String.IsNullOrEmpty(Request.Form("txtAPIkey" & id)) Then
                errorFields.Add("txtAPIkey" & id)
                errorText.Add("API Key is required")
            End If
            If id = "0" AndAlso String.IsNullOrEmpty(Request.Form("txtSecretKey" & id)) Then
                errorFields.Add("txtSecretKey" & id)
                errorText.Add("Secret Key is required")
            End If
        End If

        If String.IsNullOrEmpty(Request.Form("txtWallet" & id)) Then
            'TODO: validate wallet type
            errorFields.Add("txtWallet" & id)
            errorText.Add("Destination Wallet Address is required")
        End If

    End Sub

    Private Sub SaveProfile(Id As Integer, Name As String, AddressID As String, TypeID As String, APIKey As String, SecretKey As String, Wallet As String, CoinCode As String, Limit As String, Payroll As Boolean)
        If String.IsNullOrEmpty(SecretKey) = False Then
            Dim vault As New DataManager(Nothing) With {
                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

            If Id > 0 Then
                Dim R As DataRow = SessionBasket.Profiles.Select("id = " & Id)(0)
                Dim extKey As String = R("secretKeyID").ToString
                If String.IsNullOrEmpty(extKey) = False Then
                    vault.RemoveData(New StorageKey(extKey))
                End If
            End If

            Dim temp As IStorageKey = vault.AddString(SecretKey)
            SecretKey = temp.EncodedKey
        End If

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", Id))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
        params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.Customer.User.ID))
        params.Add(New SqlParameter("@name", Name))
        params.Add(New SqlParameter("@AddressID", Val(AddressID)))
        params.Add(New SqlParameter("@Type", TypeID))
        params.Add(New SqlParameter("@APIKey", APIKey))
        If String.IsNullOrEmpty(SecretKey) = False Then params.Add(New SqlParameter("@secretKeyID", SecretKey))
        params.Add(New SqlParameter("@destinationWallet", Wallet))
        params.Add(New SqlParameter("@toCoinCode", CoinCode))
        params.Add(New SqlParameter("@fiatLimit30day", Limit))
        params.Add(New SqlParameter("@payrollTransfer", Convert.ToInt16(Payroll)))

        DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)

        SessionBasket.Profiles = Nothing
    End Sub


    Private Sub BuildProfileGrid()
        Dim DT As DataTable = SessionBasket.Profiles

        Dim output As New StringBuilder

        output.AppendLine("<div class='customTable'>")
        output.AppendLine("<div Class='ct_thead'>")
        output.AppendLine("<div Class='ct_col'>Name</div><div Class='ct_col'>Address</div><div Class='ct_col'>Type</div><div Class='ct_col'>API key</div><div Class='ct_col'>Secret Key</div><div Class='ct_col dest_wal'>Destination Wallet</div><div Class='ct_col'>To Coin</div><div Class='ct_col'>Limit</div><div Class='ct_col center ct_small'>Payroll</div><div class='ct_col action'></div>")
        output.AppendLine("</div>")

        Dim dtAddresses As DataTable = SessionBasket.Addresses
        Dim types As List(Of KeyValuePair(Of Integer, String)) = SessionBasket.ProfileTypes
        Dim disabled As String = "disabled"
        Dim read As String = "readonly"

        For Each R As DataRow In DT.Rows
            Dim id As String = R("id")
            output.AppendLine("<div Class='ct_row'>")

            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtName" & id) & "' " & read & " type='text' id='txtName" & id & "' name='txtName" & id & "' value='" & R("name").ToString & "' /></div>")
            output.Append("<div class='ct_col'><select class='form-control" & ErrorTag("cboAddress" & id) & "' " & disabled & " id='cboAddress" & id & "' name='cboAddress" & id & "'>")

            For Each rowA As DataRow In dtAddresses.Select("type=2")
                output.Append("<option value='" & rowA("id") & "' " & If(R("addressID") = rowA("id"), " selected='selected' ", "") & ">" & rowA("Name") & "</Option>")
            Next
            output.Append("</select></div>")
            output.Append("<div class='ct_col'><select class='form-control" & ErrorTag("cboType" & id) & "' " & disabled & " id='cboType" & id & "' name='cboType" & id & "'>")
            For Each type As KeyValuePair(Of Integer, String) In types
                output.Append("<option value='" & type.Key & "' " & If(R("type") = type.Key, " selected='selected' ", "") & ">" & type.Value & "</Option>")
            Next
            output.Append("</select></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtAPIkey" & id) & "' " & read & " type='text' id='txtAPIkey" & id & "' name='txtAPIkey" & id & "' value='" & InputValue("txtAPIkey" & id, R("apiKey").ToString) & "' /></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtSecretKey" & id) & " profile_secret' " & read & " type='text' id='txtSecretKey" & id & "' name='txtSecretKey" & id & "' value='' placeholder='*******' /></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtWallet" & id) & "' " & read & " type='text' id='txtWallet" & id & "' name='txtWallet" & id & "' value='" & InputValue("txtWallet" & id, R("destinationWallet").ToString) & "' /></div>")
            output.Append("<div class='ct_col'><select class='form-control" & ErrorTag("cboCoin" & id) & "' " & disabled & " id='cboCoin" & id & "' name='cboCoin" & id & "'>")
            For Each coin As KeyValuePair(Of String, String) In SessionBasket.CurrentVisitor.Customer.Coins
                output.Append("<option value='" & coin.Key & "' " & If(R("toCoinCode") = coin.Key, " selected='selected' ", "") & ">" & coin.Value & "</Option>")
            Next
            output.Append("</select></div>")
            If SessionBasket.CurrentVisitor.Customer.User.SuperUser Then
                output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtLimit" & id) & "' " & read & " type='text' id='txtLimit" & id & "' name='txtLimit" & id & "' value='" & R("fiatLimit30day").ToString & "' /></div>")
            Else
                output.Append("<div class='ct_col'>" & R("fiatLimit30day").ToString & "</div>")
            End If

            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("chkPayroll" & id) & "' type='checkbox' " & disabled & " id='chkPayroll" & id & "' name='chkPayroll" & id & "' value='1' " & If(Common.ConvertBoolean(R("payrollTransfer")), "checked='checked'", "") & " /></div>")


            If Common.ConvertBoolean(R("locked")) = False Then
                output.Append("<div class='ct_col tools'><div class='ct_tools_a'><a href='javascript:void(0)' onclick='editRow(this," & id & ")' class='ct_edit' data-tooltip='Edit'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a> <a href='javascript:void(0)' onclick='removeProfile(this," & id & ")' class='ct_del' data-tooltip='Remove'><svg class='icon-trash-o'><use xlink:href='/content/icons/icons.svg#icon-trash-o'></use></svg></a></div> <div class='ct_tools_b'><a href='javascript:void(saveProfile(" & id & "))' data-tooltip='Save' class='ct_save'><svg class='icon-checkmark-round'><use xlink:href='/content/icons/icons.svg#icon-checkmark-round'></use></svg></a><a href='javascript:void(0)' onclick='cancelEdit(this," & id & ")' data-tooltip='Cancel' class='ct_cancel'><svg class='icon-cross-mark'><use xlink:href='/content/icons/icons.svg#icon-cross-mark'></use></svg></a></div> </div>")
            End If

            output.AppendLine("</div>")
        Next

        output.AppendLine("<div Class='ct_row new'>")

        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtName0") & "' type='text' id='txtName0' name='txtName0' value='" & InputValue("txtName0", "") & "' placeholder='Name...' /></div>")
        output.Append("<div class='ct_col'><select class='form-control" & ErrorTag("cboAddress0") & "' id='cboAddress0' name='cboAddress0'>")

        For Each rowA As DataRow In dtAddresses.Select("type=2")
            output.Append("<option value='" & rowA("id") & "'>" & rowA("Name") & "</Option>")
        Next
        output.Append("</select></div>")
        output.Append("<div class='ct_col'><select class='form-control" & ErrorTag("cboType0") & "' id='cboType0' name='cboType0'>")
        For Each type As KeyValuePair(Of Integer, String) In types
            output.Append("<option value='" & type.Key & "'>" & type.Value & "</Option>")
        Next
        output.Append("</select></div>")
        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtAPIkey0") & "' type='text' id='txtAPIkey0' name='txtAPIkey0' placeholder='API Key...' value='" & InputValue("txtAPIkey0", "") & "' /></div>")
        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtSecretKey0") & "' type='text' id='txtSecretKey0' name='txtSecretKey0' value='' placeholder='Secret Key...' /></div>")
        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtWallet0") & "' type='text' id='txtWallet0' name='txtWallet0' value='" & InputValue("txtWallet0", "") & "' placeholder='Wallet...' /></div>")
        output.Append("<div class='ct_col'><select class='form-control" & ErrorTag("cboCoin0") & "' id='cboCoin0' name='cboCoin0'>")
        For Each coin As KeyValuePair(Of String, String) In SessionBasket.CurrentVisitor.Customer.Coins
            output.Append("<option value='" & coin.Key & "'>" & coin.Value & "</Option>")
        Next
        output.Append("</select></div>")
        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtLimit0") & "' type='text' id='txtLimit0' name='txtLimit0' placeholder='Limit...' value='' /></div>")
        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("chkPayroll0") & "' type='checkbox' id='chkPayroll0' name='chkPayroll0' value='1' /></div>")

        output.Append("<div class='ct_col tools'><div class='ct_tools_b'><a href='javascript:void(saveProfile(" & 0 & "))' data-tooltip='Save' class='ct_save'><svg class='icon-checkmark-round'><use xlink:href='/content/icons/icons.svg#icon-checkmark-round'></use></svg></a><a href='javascript:void(0)' onclick='cancelEdit(this,""" & 0 & """)' data-tooltip='Cancel' class='ct_cancel'><svg class='icon-cross-mark'><use xlink:href='/content/icons/icons.svg#icon-cross-mark'></use></svg></a></div> </div>")

        output.AppendLine("</div>")
        output.AppendLine("</div>") 'ct end
        output.Append("<div class='ct_addnew'><a href='javascript:addRow(0)' class='btn btn-primary'>Add a Profile</a></div>")

        divProfiles.Controls.Add(New LiteralControl(output.ToString))
    End Sub
End Class