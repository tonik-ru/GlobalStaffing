Imports System.Data.SqlClient
Imports System.Web.Script.Serialization

Public Class Schedule
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Dim html As New StringBuilder

            If Page.IsPostBack = False Then
                html.Append(
                    "    <Table Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th>Type</th>" &
                    "            <th>Profile</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">Start Date</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">Stop Date</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Interval</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Amount</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Coin</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Last Transfer</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Next Transfer</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")
                Dim DT As DataTable = SessionBasket.Schedules
                Dim count As Integer = 0
                For Each R As DataRow In DT.Rows
                    count += 1
                    html.Append(siteSchedule.BuildGridRow(R, True))
                Next

                html.Append(
                    "        </tbody>" &
                    "    </table>")

                If count > 0 Then
                    phList.Controls.Add(New LiteralControl(html.ToString))
                Else
                    noSchPMsg.Visible = True
                End If
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try

    End Sub






End Class