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
                    "            <th Class=""text-center d-none d-lg-table-cell"">Interval</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Amount</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Coin</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Last Transfer</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")
                Dim DT As DataTable = SessionBasket.Schedules
                Dim count As Integer = 0
                For Each R As DataRow In DT.Rows
                    count += 1
                    html.Append(BuildGridRow(R, True))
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




    Private Function BuildGridRow(R As DataRow, IncludeRow As Boolean) As String
        Dim profile As String = "-- missing --"
        Dim rows As DataRow() = SessionBasket.Profiles.Select("id = " & R("destinationProfileID"))
        If rows.Count > 0 Then
            profile = rows(0)("name")
        End If

        Dim interval As String
        If R("interval") = 0 Then
            interval = "one-time"
        Else
            interval = SessionBasket.Intervals.FirstOrDefault(Function(x) x.Key = R("interval")).Value
        End If

        Dim lastTransaction As String
        If R("lastTransaction").ToString = "" OrElse R("lastTransaction") > Now Then
            lastTransaction = "--"
        Else
            lastTransaction = CDate(R("lastTransaction")).ToShortDateString
        End If

        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td>" & SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = R("type")).Value & "</td>" &
            "                <td>" & profile & "</td>" &
            "                <td>" & CDate(R("startDate")).ToShortDateString & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & interval & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & R("amount").ToString & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & R("coinCode").ToString & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & lastTransaction & "</td>" &
            "                <td Class=""action"">" &
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                        <span class='gs_cm_title'>ID: " & R("id") & "</span>" &
            If(R("interval") = 0, "     <a href=""javascript:void(0)"" class='gs_cm_item' onclick=""reschedulePayment(this, '" & R("transactionID") & "')"">Reschedule</a>", "") &
            "                           <a href=""javascript:void(0)"" class='gs_cm_item text-danger' onclick=""gridRowRemove(this, '" & If(R("interval") = 0, "t" & R("transactionID"), "s" & R("id")) & "',undefined,undefined,'Schedule Removal')"">Remove</a>
                                    </div>
                                 </div>" &
            "                </td>" &
            If(IncludeRow, "</tr>", "")
        '            "                   <a href = ""javascript:void(0)"" onclick=""gridEditRow(this, " & R("id") & ")"">Edit</a>" &

    End Function

End Class