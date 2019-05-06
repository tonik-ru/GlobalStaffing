Imports System.Data.SqlClient

Public Class Profiles
    Inherits Page

    Dim CN As New SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings("db").ConnectionString)

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Me.IsPostBack Then
            Select Case hAction.Value
                Case "save"
                    Dim id As String = Request.Form("__EVENTARGUMENT")
                    SaveProfile(id, Request.Form("txtName" & id), Request.Form("cboAddress" & id), Request.Form("cboType" & id), Request.Form("txtAPIkey" & id), Request.Form("txtSecretKey" & id) _
                                , Request.Form("txtWallet" & id), Request.Form("cboCoin" & id), Request.Form("txtLimit" & id))
            End Select
        End If

        hAction.Value = ""
        BuildProfileGrid()
    End Sub

    Private Sub SaveProfile(Id As Integer, Name As String, AddressID As String, TypeID As String, APIKey As String, SecretKey As String, Wallet As String, CoinCode As String, Limit As String)


    End Sub

    Private Sub BuildProfileGrid()
        Dim CM As New SqlCommand("select * from destinationProfile", CN)
        Dim DA As New SqlDataAdapter(CM)
        Dim DT As New DataTable
        DA.Fill(DT)

        Dim output As New StringBuilder

        output.AppendLine("<div class='customTable'>")
        output.AppendLine("<div Class='ct_thead'>")
        output.AppendLine("<div Class='ct_col'>Name8</div><div Class='ct_col'>Address</div><div Class='ct_col'>Type</div><div Class='ct_col'>API key</div><div Class='ct_col'>Secret Key</div><div Class='ct_col'>Destination Wallet</div><div Class='ct_col'>To Coin</div><div Class='ct_col'>Limit</div>")
        output.AppendLine("</div>")

        Dim dtAddresses As DataTable = SessionBasket.Addresses
        Dim types As List(Of KeyValuePair(Of Integer, String)) = SessionBasket.TrasactionTypes.Where(Function(x) x.Key >= 3).ToList
        Dim disabled As String = "disabled"
        Dim read As String = "readonly"

        For Each R As DataRow In DT.Rows
            Dim id As String = R("id")
            output.AppendLine("<div Class='ct_row'>")

            output.Append("<div class='ct_col'><input class='form-control' " & read & " type='text' id='txtName" & id & "' name='txtName" & id & "' value='" & R("name").ToString & "' /></div>")
            output.Append("<div class='ct_col'><select class='form-control' " & disabled & " id='cboAddress" & id & "' name='cboAddress" & id & "'>")
            For Each rowA As DataRow In dtAddresses.Select("type=2")
                output.Append("<option value='" & rowA("id") & "' " & If(R("addressID") = rowA("id"), " selected='selected' ", "") & ">" & rowA("Name") & "</Option>")
            Next
            output.Append("</select></div>")
            output.Append("<div class='ct_col'><select class='form-control' " & disabled & " id='cboType" & id & "' name='cboType" & id & "'>")
            For Each type As KeyValuePair(Of Integer, String) In types
                output.Append("<option value='" & type.Key & "' " & If(R("type") = type.Key, " selected='selected' ", "") & ">" & type.Value & "</Option>")
            Next
            output.Append("</select></div>")
            output.Append("<div class='ct_col'><input class='form-control' " & read & " type='text' id='txtAPIkey" & id & "' name='txtAPIkey" & id & "' value='" & R("apiKey").ToString & "' /></div>")
            output.Append("<div class='ct_col'><input class='form-control profile_secret' " & read & " type='text' id='txtSecretKey" & id & "' name='txtSecretKey" & id & "' value='' placeholder='*******' /></div>")
            output.Append("<div class='ct_col'><input class='form-control' " & read & " type='text' id='txtWallet" & id & "' name='txtWallet" & id & "' value='" & R("destinationWallet").ToString & "' /></div>")
            output.Append("<div class='ct_col'><select class='form-control' " & disabled & " id='cboCoin" & id & "' name='cboCoin" & id & "'>")
            For Each coin As KeyValuePair(Of String, String) In SessionBasket.CurrentVisitor.Customer.Coins
                output.Append("<option value='" & coin.Key & "' " & If(R("toCoinCode") = coin.Key, " selected='selected' ", "") & ">" & coin.Value & "</Option>")
            Next
            output.Append("</select></div>")
            If SessionBasket.CurrentVisitor.Customer.User.SuperUser Then
                output.Append("<div class='ct_col'><input class='form-control' " & read & " type='text' id='txtLimit" & id & "' name='txtLimit" & id & "' value='" & R("fiatLimit30day").ToString & "' /></div>")
            Else
                output.Append("<div class='ct_col'>" & R("fiatLimit30day").ToString & "</div>")
            End If

            If Common.ConvertBoolean(R("locked")) = False Then
                output.Append("<div class='ct_col tools'><div class='ct_tools_a'><a href='javascript:void(0)' onclick='editProfile(this," & id & ")' class='ct_edit' data-tooltip='Edit'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a> <a href='javascript:void(0)' onclick='removeProfile(this," & id & ")' class='ct_del' data-tooltip='Remove'><svg class='icon-trash-o'><use xlink:href='/content/icons/icons.svg#icon-trash-o'></use></svg></a></div> <div class='ct_tools_b'><a href='javascript:void(0)' onclick='saveProfile(this," & id & ")' data-tooltip='Save' class='ct_save'><svg class='icon-checkmark-round'><use xlink:href='/content/icons/icons.svg#icon-checkmark-round'></use></svg></a><a href='javascript:void(0)' onclick='cancelEdit(this," & id & ")' data-tooltip='Cancel' class='ct_cancel'><svg class='icon-cross-mark'><use xlink:href='/content/icons/icons.svg#icon-cross-mark'></use></svg></a></div> </div>")
            End If

            output.AppendLine("</div>")
        Next

        output.AppendLine("<div Class='ct_row new'>")

        output.Append("<div class='ct_col'><input class='form-control' type='text' id='txtName0' name='txtName0' value='' placeholder='Name...' /></div>")
        output.Append("<div class='ct_col'><select class='form-control' id='cboAddress0' name='cboAddress0'>")
        For Each rowA As DataRow In dtAddresses.Select("type=2")
            output.Append("<option value='" & rowA("id") & "'>" & rowA("Name") & "</Option>")
        Next
        output.Append("</select></div>")
        output.Append("<div class='ct_col'><select class='form-control' id='cboType0' name='cboType0'>")
        For Each type As KeyValuePair(Of Integer, String) In types
            output.Append("<option value='" & type.Key & "'>" & type.Value & "</Option>")
        Next
        output.Append("</select></div>")
        output.Append("<div class='ct_col'><input class='form-control' type='text' id='txtAPIkey0' name='txtAPIkey0' placeholder='API Key...' value='' /></div>")
        output.Append("<div class='ct_col'><input class='form-control' type='text' id='txtSecretKey0' name='txtSecretKey0' value='' placeholder='Secret Key...' /></div>")
        output.Append("<div class='ct_col'><input class='form-control' type='text' id='txtWallet0' name='txtWallet0' value='' placeholder='Wallet...' /></div>")
        output.Append("<div class='ct_col'><select class='form-control' id='cboCoin0' name='cboCoin0'>")
        For Each coin As KeyValuePair(Of String, String) In SessionBasket.CurrentVisitor.Customer.Coins
            output.Append("<option value='" & coin.Key & "'>" & coin.Value & "</Option>")
        Next
        output.Append("</select></div>")
        output.Append("<div class='ct_col'><input class='form-control' type='text' id='txtLimit0' name='txtLimit0' placeholder='Limit...' value='' /></div>")
        output.Append("<div class='ct_col tools'><div class='ct_tools_b'><a href='javascript:saveProfile(" & ID & ")' data-tooltip='Save' class='ct_save'><svg class='icon-checkmark-round'><use xlink:href='/content/icons/icons.svg#icon-checkmark-round'></use></svg></a><a href='javascript:void(0)' onclick='cancelEdit(this,""" & ID & """)' data-tooltip='Cancel' class='ct_cancel'><svg class='icon-cross-mark'><use xlink:href='/content/icons/icons.svg#icon-cross-mark'></use></svg></a></div> </div>")

        output.AppendLine("</div>")
        output.AppendLine("</div>") 'ct end
        output.Append("<div class='ct_addnew'><a href='javascript:addProfile(0)' class='btn btn-primary'>Add a Profile</a></div>")

        divProfiles.Controls.Add(New LiteralControl(output.ToString))
    End Sub
End Class