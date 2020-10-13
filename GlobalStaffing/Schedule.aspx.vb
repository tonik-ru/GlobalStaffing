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
                For Each R As DataRow In DT.Select("status=1")
                    count += 1
                    html.Append(siteSchedule.BuildGridRow(R, True))
                Next

                html.Append(
                    "        </tbody>" &
                    "    </table>")

                Dim rows As DataRow() = DT.Select("status=2")
                If rows.Count > 0 Then
                    html.Append(
                        "    <Table Class=""cell-valignMiddle removed"">" &
                        "        <thead>" &
                        "            <th>Type</th>" &
                        "            <th>Profile</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">Start Date</th>" &
                        "            <th Class=""d-none d-sm-table-cell"">Stop Date</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">Interval</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">Amount</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">Coin</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">Last Transfer</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">Removed</th>" &
                        "            <th Class=""action""></th>" &
                        "        </thead>" &
                        "        <tbody>")

                    For Each R As DataRow In rows
                        Dim profile As String = "-- missing --"
                        Dim rowsP As DataRow() = SessionBasket.Profiles.Select("id = " & R("destinationProfileID"))
                        If rowsP.Count > 0 Then
                            profile = rowsP(0)("name")
                        End If
                        Dim interval As String
                        If R("interval") = 0 Then
                            interval = "one-time"
                        Else
                            interval = SessionBasket.Intervals.FirstOrDefault(Function(x) x.Key = R("interval")).Value
                        End If
                        Dim endDate As String = "--"
                        If R("endDate").ToString <> "" Then
                            If CDate(R("enddate")) > Today Then
                                endDate = CDate(R("endDate")).ToShortDateString
                            Else
                                endDate = "<strong>" & CDate(R("endDate")).ToShortDateString & "</strong>"
                            End If
                        End If
                        Dim lastTransaction As String
                        If R("lastTransaction").ToString = "" OrElse R("lastTransaction") > Now Then
                            lastTransaction = "--"
                        Else
                            lastTransaction = CDate(R("lastTransaction")).ToShortDateString
                        End If

                        html.Append(
                            "<tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">" &
                            "                <td>" & SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = R("type")).Value & "</td>" &
                            "                <td>" & profile & "</td>" &
                            "                <td>" & CDate(R("startDate")).ToShortDateString & "</td>" &
                            "                <td>" & endDate & "</td>" &
                            "                <td Class=""text-center d-none d-lg-table-cell"">" & interval & "</td>" &
                            "                <td Class=""text-center d-none d-lg-table-cell nowrap"">" & R("amount").ToString & "</td>" &
                            "                <td Class=""text-center d-none d-lg-table-cell"">" & R("coinCode").ToString & "</td>" &
                            "                <td Class=""text-center d-none d-lg-table-cell"">" & lastTransaction & "</td>" &
                            "                <td Class=""text-center d-none d-lg-table-cell"">" & CDate(R("nextTransaction")).ToShortDateString & "</td>" &
                            "                <td Class=""action"">" &
                            "</tr>")
                    Next
                End If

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