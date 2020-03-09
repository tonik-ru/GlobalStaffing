Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports VaultClient
Imports GlobalStaffingCrypto

Public Class Profiles
    Inherits PageBase

    Dim types As List(Of KeyValuePair(Of Integer, String))
    Dim dtAddresses As DataTable
    Public screenMode As String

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

            If Page.IsPostBack = False Then
                html.Append(
                    "    <Table id='profilesTable' Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th>Name</th>" &
                    "            <th>Recipient</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">Description</th>" &
                    If(screenMode = "vendor", "            <th Class=""text-center d-none d-lg-table-cell"">To Coin</th>", "") &
                    If(screenMode = "vendor", "            <th>Limit</th>", "") &
                    If(screenMode = "bank" OrElse screenMode = "wire", "            <th Class=""text-center d-none d-lg-table-cell"">Bank</th>", "") &
                    "            <th Class=""d-sm-table-cell"">Activity</th>" &
                    "            <th style='display:none'>Wallet</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")
                Dim DT As DataTable = SessionBasket.Profiles
                Dim rows As DataRow() = Nothing
                If String.IsNullOrEmpty(Page.RouteData.Values("type")) = False Then
                    If screenMode = "vendor" Then
                        rows = DT.Select("isnull(incomingTransfer,0)=0 and isnull(incomingWallet,'') = '' and isnull(withdrawExchangeID,0) = 0 and isnull(destinationWallet,'') not like 'card:%'", "active desc,  name")
                    ElseIf screenMode = "income" Then
                        rows = DT.Select("isnull(incomingTransfer,0) <> 0 or isnull(incomingWallet,'') <> '' and isnull(withdrawExchangeID,0) = 0", "active desc,  name")
                    ElseIf screenMode = "bank" Then
                        rows = DT.Select("isnull(withdrawExchangeID,0) in (1,2,3,4)", "active desc, name")
                    ElseIf screenMode = "wire" Then
                        rows = DT.Select("isnull(withdrawExchangeID,0) in (5)", "active desc, name")
                    End If
                End If
                If rows IsNot Nothing Then
                    For Each R As DataRow In rows
                        html.Append(siteProfiles.BuildGridRow(screenMode, R, True))
                    Next
                End If

                html.Append(
                    "        </tbody>" &
                    "    </table>")

                phList.Controls.Add(New LiteralControl(html.ToString))
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try

    End Sub





End Class