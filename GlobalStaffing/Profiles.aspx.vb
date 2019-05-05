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
        output.AppendLine("<div Class='row'>")
        output.AppendLine("<div Class='col'>Name</div><div Class='col'>Address</div><div Class='col'>Type</div><div Class='col'>API key</div><div Class='col'>Secret Key</div><div Class='col'>Destination Wallet</div><div Class='col'>To Coin</div><div Class='col'>Limit</div>")
        output.AppendLine("</div>")

        Dim dtAddresses As DataTable = SessionBasket.Addresses
        Dim types As List(Of KeyValuePair(Of Integer, String)) = SessionBasket.TrasactionTypes.Where(Function(x) x.Key >= 3).ToList
        For Each R As DataRow In DT.Rows
            Dim id As String = R("id")
            output.AppendLine("<div Class='row'>")

            output.Append("<div class='col'><input type='text' id='txtName" & id & "' name='txtName" & id & "' value='" & R("name").ToString & "' /></div>")
            output.Append("<div class='col'><select id='cboAddress" & id & "' name='cboAddress" & id & "'>")
            For Each rowA As DataRow In dtAddresses.Select("type=2")
                output.Append("<option value='" & rowA("id") & "' " & If(R("addressID") = rowA("id"), " selected='selected' ", "") & ">" & rowA("Name") & "</Option>")
            Next
            output.Append("</select></div>")
            output.Append("<div class='col'><select id='cboType" & id & "' name='cboType" & id & "'>")
            For Each type As KeyValuePair(Of Integer, String) In types
                output.Append("<option value='" & type.Key & "' " & If(R("type") = type.Key, " selected='selected' ", "") & ">" & type.Value & "</Option>")
            Next
            output.Append("</select></div>")
            output.Append("<div class='col'><input type='text' id='txtAPIkey" & id & "' name='txtAPIkey" & id & "' value='" & R("apiKey").ToString & "' /></div>")
            output.Append("<div class='col'><input type='text' id='txtSecretKey" & id & "' name='txtSecretKey" & id & "' value='' /></div>")
            output.Append("<div class='col'><input type='text' id='txtWallet" & id & "' name='txtWallet" & id & "' value='" & R("destinationWallet").ToString & "' /></div>")
            output.Append("<div class='col'><select id='cboCoin" & id & "' name='cboCoin" & id & "'>")
            For Each coin As KeyValuePair(Of String, String) In SessionBasket.CurrentVisitor.Customer.Coins
                output.Append("<option value='" & coin.Key & "' " & If(R("toCoinCode") = coin.Key, " selected='selected' ", "") & ">" & coin.Value & "</Option>")
            Next
            output.Append("</select></div>")
            If SessionBasket.CurrentVisitor.Customer.User.SuperUser Then
                output.Append("<div class='col'><input type='text' id='txtLimit" & id & "' name='txtLimit" & id & "' value='" & R("fiatLimit30day").ToString & "' /></div>")
            Else
                output.Append("<div class='col'>" & R("fiatLimit30day").ToString & "</div>")
            End If

            If Common.ConvertBoolean(R("locked")) = False Then
                output.Append("<div class='col'><a href='javascript:editProfile(" & id & ")'>Edit</a> <a href='javascript:removeProfile(" & id & ")'>Remove</a><a href='javascript:saveProfile(" & id & ")'>Save</a><a href='javascript:cancelEdit(" & id & ")'>Cancel</a></div>")
            End If

            output.AppendLine("</div>")
        Next

        output.AppendLine("<div Class='row'>")

        output.Append("<div class='col'><input type='text' id='txtName0' name='txtName0' value='' /></div>")
        output.Append("<div class='col'><select id='cboAddress0' name='cboAddress0'>")
        For Each rowA As DataRow In dtAddresses.Select("type=2")
            output.Append("<option value='" & rowA("id") & "'>" & rowA("Name") & "</Option>")
        Next
        output.Append("</select></div>")
        output.Append("<div class='col'><select id='cboType0' name='cboType0'>")
        For Each type As KeyValuePair(Of Integer, String) In types
            output.Append("<option value='" & type.Key & "'>" & type.Value & "</Option>")
        Next
        output.Append("</select></div>")
        output.Append("<div class='col'><input type='text' id='txtAPIkey0' name='txtAPIkey0' value='' /></div>")
        output.Append("<div class='col'><input type='text' id='txtSecretKey0' name='txtSecretKey0' value='' /></div>")
        output.Append("<div class='col'><input type='text' id='txtWallet0' name='txtWallet0' value='' /></div>")
        output.Append("<div class='col'><select id='cboCoin0' name='cboCoin0'>")
        For Each coin As KeyValuePair(Of String, String) In SessionBasket.CurrentVisitor.Customer.Coins
            output.Append("<option value='" & coin.Key & "'>" & coin.Value & "</Option>")
        Next
        output.Append("</select></div>")
        output.Append("<div class='col'><input type='text' id='txtLimit0' name='txtLimit0' value='' /></div>")
        output.Append("<div class='col'><a href='javascript:saveProfile(0)'>Add</a></div>")

        output.AppendLine("</div>")

        output.AppendLine("</div>")
        divProfiles.Controls.Add(New LiteralControl(output.ToString))
    End Sub
End Class