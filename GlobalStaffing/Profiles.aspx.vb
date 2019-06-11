Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports VaultClient

Public Class Profiles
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

                    SaveProfile(Request.Params("id"), Request.Form("txtName"), Request.Form("cboAddress"), Request.Form("cboType"), Request.Form("txtAPIkey"), Request.Form("txtSecretKey") _
                                , Request.Form("txtWallet"), Request.Form("cboCoin"), Request.Form("txtLimit7"), Request.Form("txtLimit30"))

                    Response.End()
                Case "remove"
                    Response.Clear()

                    SaveProfile(Request.Params("id"), Request.Form("txtName"), Request.Form("cboAddress"), -1, Request.Form("txtAPIkey"), Request.Form("txtSecretKey") _
                                , Request.Form("txtWallet"), Request.Form("cboCoin"), Request.Form("txtLimit7"), Request.Form("txtLimit30"))

                    Response.End()
            End Select



            If Page.IsPostBack = False Then
                html.Append(
                    "    <Table Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th>Name</th>" &
                    "            <th>Recipient</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">Type</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">To Coin</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">7day Limit</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">30day Limit</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")
                Dim DT As DataTable = SessionBasket.Profiles
                For Each R As DataRow In DT.Rows
                    html.Append(BuildGridRow(R, True))
                Next

                html.Append(
                    "        </tbody>" &
                    "    </table>")

                phList.Controls.Add(New LiteralControl(html.ToString))
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try

    End Sub


    Private Function BuildGridRow(R As DataRow, IncludeRow As Boolean) As String
        Dim types As List(Of KeyValuePair(Of Integer, String)) = SessionBasket.ProfileTypes
        Dim dtAddresses As DataTable = SessionBasket.Addresses

        Dim address As String = "n/a"

        Dim rows As DataRow() = dtAddresses.Select("id=" & R("addressID"))
        If rows.Count > 0 Then
            address = rows(0)("name").ToString & If(rows(0)("type").ToString = "1", " (External) ", "") & If(rows(0)("type").ToString = "2", " (Internal) ", "") & If(rows(0)("type").ToString = "3", " (GlobalStaffing) ", "")
        End If


        Return _
            If(IncludeRow, "<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td>" & R("name").ToString & "</td>" &
            "                <td>" & address & "</td>" &
            "                <td>" & types.FirstOrDefault(Function(x) x.Key = R("type")).Value & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & R("toCoinCode").ToString & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & R("fiatLimit7day").ToString & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & R("fiatLimit30day").ToString & "</td>" &
            If(Common.ConvertBoolean(R("locked")) = False,
            "                <td Class=""action"">" &
            "                    <div Class=""grid_tbl_actions"" onclick=""toggleActive(this,'',true)"">" &
            "                        <svg class=""icon-caret-down""><use xlink:href=""/content/icons/icons.svg#icon-caret-down""></use></svg>" &
            "                        <div class=""tbl_actMega borderRadius shadow-popup"">" &
            "                            <a href = ""javascript:void(0)"" onclick=""gridEditRow(this, " & R("id") & ")"">Edit</a>" &
            "                            <a href = ""javascript:void(0)"" onclick=""gridRowRemove(this, " & R("id") & ")"" Class=""remove"">Remove</a>" &
            "                        </div>" &
            "                    </div>" &
            "                </td>", "<td></td>") &
            If(IncludeRow, "</tr>", "")

    End Function


    Private Function BuildEditPopup() As String
        Dim DT As DataTable = SessionBasket.Profiles
        Dim R As DataRow = Nothing
        If Request.Params("id") <> "-1" AndAlso Request.Params("id") <> "" Then R = DT.Select("id=" & Request.Params("id"))(0)
        If R Is Nothing Then
            R = DT.NewRow
        End If
        Dim html As New StringBuilder

        Dim types As List(Of KeyValuePair(Of Integer, String)) = SessionBasket.ProfileTypes
        Dim dtAddresses As DataTable = SessionBasket.Addresses

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Name:</label><div class='col-sm-9'><input type='text' id='txtName' name='txtName' class='form-control' value='" & R("name").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Recipient:</label><div class='col-sm-9'><select id='cboAddress' name='cboAddress' class='form-control'><option value=''>Select One</option>")
        For Each rowA As DataRow In dtAddresses.Rows
            html.Append("<option value='" & rowA("id") & "' " & If(R("addressID").ToString = rowA("id").ToString, " selected='selected' ", "") & ">" & rowA("Name") & If(rowA("type").ToString = "1", " (External) ", "") & If(rowA("type").ToString = "2", " (Internal) ", "") & If(rowA("type").ToString = "3", " (GlobalStaffing) ", "") & "</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Type:</label><div class='col-sm-9'><select id='cboType' name='cboType' class='form-control'><option value=''>Select One</option>")
        For Each type As KeyValuePair(Of Integer, String) In types
            html.Append("<option value='" & type.Key & "' " & If(R("type").ToString = type.Key.ToString, " selected='selected' ", "") & ">" & type.Value & "</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>To Coin:</label><div class='col-sm-9'><select id='cboCoin' name='cboCoin' class='form-control'><option value=''>Select One</option>")
        For Each coin As KeyValuePair(Of String, String) In SessionBasket.CurrentVisitor.Customer.Coins
            html.Append("<option value='" & coin.Key & "' " & If(R("toCoinCode").ToString = coin.Key, " selected='selected' ", "") & ">" & coin.Key & "</Option>")
        Next
        html.Append("</select></div></div>")

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Wallet:</label><div class='col-sm-9'><input type='text' id='txtWallet' name='txtWallet' class='form-control' value='" & R("destinationWallet").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>7-day Limit:</label><div class='col-sm-9'><input type='text' id='txtLimit7' name='txtLimit7' class='form-control' value='" & R("fiatLimit7day").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>30-day Limit:</label><div class='col-sm-9'><input type='text' id='txtLimit30' name='txtLimit30' class='form-control' value='" & R("fiatLimit30day").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>API Key:</label><div class='col-sm-9'><input type='text' id='txtAPIkey' name='txtAPIkey' class='form-control' value=''/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Secrect Key:</label><div class='col-sm-9'><input type='text' id='txtSecretKey' name='txtSecretKey' class='form-control' value=''/></div></div>")

        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "</form>"


    End Function


    Private Function SaveProfile(Id As Integer, Name As String, AddressID As String, TypeID As String, APIKey As String, SecretKey As String, Wallet As String, CoinCode As String, Limit7 As String, Limit30 As String) As Boolean
        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = Id = -1


        If String.IsNullOrEmpty(TypeID) Then errors.Add(New DataItem With {.ID = "cboType", .Value = "Type is required"})
        If String.IsNullOrEmpty(Name) Then errors.Add(New DataItem With {.ID = "txtName", .Value = "Profile Name is required"})
        If String.IsNullOrEmpty(AddressID) Then errors.Add(New DataItem With {.ID = "cboAddress", .Value = "Recipient is required"})
        If String.IsNullOrEmpty(CoinCode) Then errors.Add(New DataItem With {.ID = "cboCoin", .Value = "To Coin is required"})
        If Id < 1 AndAlso String.IsNullOrEmpty(APIKey) Then errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = "API Key is required"})
        If Id < 1 AndAlso String.IsNullOrEmpty(SecretKey) Then errors.Add(New DataItem With {.ID = "txtSecretKey", .Value = "Secret Key is required"})
        If String.IsNullOrEmpty(Wallet) Then errors.Add(New DataItem With {.ID = "txtWallet", .Value = "Destination Wallet is required"})
        'TODO: validate wallet type

        If errors.Count = 0 Then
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
            params.Add(New SqlParameter("@fiatLimit7day", Limit7))
            params.Add(New SqlParameter("@fiatLimit30day", Limit30))

            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)
            Id = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.Profiles = Nothing

            If TypeID > 0 Then 'not delete
                DT = SessionBasket.Addresses
                Dim rows As DataRow() = DT.Select("id=" & Id)
                If rows.Count > 0 Then
                    Response.Write(BuildGridRow(rows(0), newRow))
                End If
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


End Class