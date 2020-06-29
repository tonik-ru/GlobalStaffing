Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports VaultClient
Imports GlobalStaffingCrypto

Public Class Profiles
    Inherits PageBase

    Dim types As List(Of KeyValuePair(Of Integer, String))
    Dim dtAddresses As DataTable
    Public screenMode As String

    Public screenTitle As String
    Public addButton As String
    Public Shared searchPlaceholder As String = "Search..."

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Dim html As New StringBuilder

            types = SessionBasket.ProfileTypes
            dtAddresses = SessionBasket.Addresses
            Try
                screenMode = Page.RouteData.Values("type").ToString.ToLower
            Catch
                screenMode = ""
            End Try

            Select Case screenMode
                Case "vendor"
                    screenTitle = "Payees"
                    addButton = "<a href='javascript:void(0)' id='butAddNew' onclick=""gridEditRow(this, 'vendor-1', 0, 600);"" data-title='Add a Payee' class='btn btn-primary btn-glow round btn-lg AlignCenter gridAddRowBtn'><svg class='icon-add-plus'><use xlink:href='/Content/icons/icons.svg#icon-add-plus'</use></svg><span class='mdn'>Add a Payee</span></a>"
                    searchPlaceholder = "Search Payees..."
                Case "income"
                    screenTitle = "Customers"
                    addButton = "<a href='javascript:void(0)' id='butAddNew' onclick=""gridEditRow(this, 'income-1', 0, 600);"" data-title='Add a Customer' class='btn btn-primary btn-glow round btn-lg AlignCenter gridAddRowBtn'><svg class='icon-add-plus'><use xlink:href='/Content/icons/icons.svg#icon-add-plus'</use></svg><span class='mdn'>Add a Customer</span></a>"
                    searchPlaceholder = "Search Customers..."
                Case "bank"
                    screenTitle = "Bank Withdrawal"
                    addButton = "<a href='javascript:void(0)' id='butAddNew' onclick=""gridEditRow(this, 'bank-1', 0, 900);"" data-title='Add a Withdrawal' class='btn btn-primary btn-glow round btn-lg AlignCenter gridAddRowBtn'><svg class='icon-add-plus'><use xlink:href='/Content/icons/icons.svg#icon-add-plus'</use></svg><span class='mdn'>Add a Withdrawal</span></a>"
                    searchPlaceholder = "Search Addresses..."
                Case "wire"
                    screenTitle = "Wire Transfer"
                    addButton = "<a href='javascript:void(0)' id='butAddNew' onclick=""gridEditRow(this, 'wire-1', 0, 900);"" data-title='Add a Wire' class='btn btn-primary btn-glow round btn-lg AlignCenter gridAddRowBtn'><svg class='icon-add-plus'><use xlink:href='/Content/icons/icons.svg#icon-add-plus'</use></svg><span class='mdn'>Add a Wire</span></a>"
                    searchPlaceholder = "Search Addresses..."
            End Select

            If Page.IsPostBack = False Then

                Dim DT As DataTable = SessionBasket.Profiles
                Dim rows As DataRow() = Nothing
                If String.IsNullOrEmpty(Page.RouteData.Values("type")) = False Then
                    If screenMode = "vendor" Then
                        rows = DT.Select("isnull(incomingTransfer,0)=0 and isnull(incomingWallet,'') = '' and isnull(withdrawExchangeID,0) = 0 and isnull(destinationWallet,'') not like 'card:%'", "active desc,  name")
                    ElseIf screenMode = "income" Then
                        rows = DT.Select("isnull(incomingTransfer,0) <> 0 or isnull(incomingWallet,'') <> '' and isnull(withdrawExchangeID,0) = 0", "active desc,  name")
                    ElseIf screenMode = "bank" Then
                        rows = DT.Select("isnull(withdrawExchangeID,0) in (1,2,3,4) and isnull(withdrawBankID,'') <> ''", "active desc, name")
                    ElseIf screenMode = "wire" Then
                        rows = DT.Select("isnull(withdrawExchangeID,0) in (3,5) and isnull(withdrawBankID,'') = ''", "active desc, name")
                    End If
                End If

                If rows IsNot Nothing AndAlso rows.Count > 0 Then
                    profileSearch.Visible = True
                    html.Append(
                    "    <Table id='profilesTable' Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th>Name</th>" &
                    "            <th Class=""d-none d-lg-table-cell"">Recipient</th>" &
                    "            <th Class=""d-none d-lg-table-cell"">Description</th>" &
                    If(screenMode = "vendor", "            <th class=""text-center d-none d-lg-table-cell"">To Coin</th>", "") &
                    If(screenMode = "vendor", "            <th class=""d-none d-lg-table-cell"">Limit</th>", "") &
                    If(screenMode = "bank" OrElse screenMode = "wire", "            <th Class=""text-center d-none d-lg-table-cell"">Bank</th>", "") &
                    "            <th Class=""d-none d-lg-table-cell"">Activity</th>" &
                    "            <th style='display:none'>Wallet</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")

                    For Each R As DataRow In rows
                        html.Append(siteProfiles.BuildGridRow(screenMode, R, True))
                    Next

                    html.Append(
                    "        </tbody>" &
                    "    </table>")

                Else
                    profileSearch.Visible = False
                    html.Append("<div class='missingDataMessage mis_payee' id='noWalletsMsg' runat='server'>
                                    <img src='/Content/images/modules/missingWallet@2x.png' width='102' alt='Missing " & screenTitle & "s' />
                                    <span class='messageTitle'>Add Your First " & screenTitle & ".</span>
                                    <span class='messageText'>Please add a " & screenTitle & " by clicking on the 'Add " & screenTitle & "' button.</span>
                                    " & addButton & "
                                </div>")
                End If


                phList.Controls.Add(New LiteralControl(html.ToString))
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try

    End Sub





End Class