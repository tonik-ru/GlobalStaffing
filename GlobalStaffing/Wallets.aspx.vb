Public Class Wallets
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Dim html As New StringBuilder
            If Page.IsPostBack = False Then
                html.Append(
                    "    <Table id='profilesTable' Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th>Type</th>" &
                    "            <th>Account</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")
                For Each W As Wallet In SessionBasket.CurrentVisitor.ActiveCustomer.Wallets
                    html.Append(BuildGridRow(W, True))
                Next

                html.Append(
                    "        </tbody>" &
                    "    </table>")

                phList.Controls.Add(New LiteralControl(html.ToString))
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Function BuildGridRow(W As Wallet, IncludeRow As Boolean) As String
        Return _
            If(IncludeRow, "<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td>" & W.TypeName & "</td>" &
            "                <td>" & W.DisplayName & "</td>" &
            "                <td Class=""action"">" &
            "                    <div Class=""grid_tbl_actions"" onclick=""toggleActive(this,'',true)"">" &
            "                        <svg class=""icon-caret-down""><use xlink:href=""/content/icons/icons.svg#icon-caret-down""></use></svg>" &
            "                        <div class=""tbl_actMega borderRadius shadow-popup"">" &
            "                            <a href = ""javascript:void(0)"" onclick=""gridEditRow(this, " & W.ID & ", 0, 980)"" data-load=""profilesEditXtra()"">Edit</a>" &
            "                            <a href = ""javascript:void(0)"" onclick=""gridRowRemove(this, " & W.ID & ")"" Class=""remove"">Remove</a>" &
            "                            <hr/>" &
            "                            <a>ID: " & W.ID & "</a>" &
            "                        </div>" &
            "                    </div>" &
            "                </td>" &
            If(IncludeRow, "</tr>", "")
    End Function
End Class