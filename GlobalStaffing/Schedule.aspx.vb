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
                    "            <th Class=""d-none d-sm-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & "</th>" &
                    "            <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Profile") & "</th>" &
                    "            <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Period") & "</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Interval") & "</th>" &
                    "            <th Class=""text-center"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Amount") & "</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Coin") & "</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Last Transfer") & "</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Next Transfer") & "</th>" &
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
                    Dim html2 As New StringBuilder

                    html2.Append("<h3 class='mb-4'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Expired Payments") & "</h3>")
                    html2.Append(
                        "    <Table Class=""cell-valignMiddle styled tiny removed"">" &
                        "        <thead>" &
                        "            <th Class=""d-none d-sm-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & "</th>" &
                        "            <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Profile") & "</th>" &
                        "            <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Period") & "</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Interval") & "</th>" &
                        "            <th Class=""text-center"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Amount") & "</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Coin") & "</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Last Transfer") & "</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Removed") & "</th>" &
                        "            <th Class=""action""></th>" &
                        "        </thead>" &
                        "        <tbody>")

                    For Each R As DataRow In rows
                        Dim profile As String = "-- " & LabelMgr.GetText(LabelMgr.eType.Label, "missing") & " --"
                        Dim rowsP As DataRow() = SessionBasket.Profiles.Select("id = " & R("destinationProfileID"))
                        If rowsP.Count > 0 Then
                            profile = rowsP(0)("name")
                        End If
                        Dim interval As String
                        If R("interval") = 0 Then
                            interval = LabelMgr.GetText(LabelMgr.eType.Label, "one-time")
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

                        html2.Append(
                            "<tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">" &
                            "                <td Class=""d-none d-lg-table-cell"">" & SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = R("type")).Value & "</td>" &
                            "                <td>" & profile & "</td>" &
                            "                <td>" & CDate(R("startDate")).ToShortDateString & " - " & endDate & "</td>" &
                            "                <td Class=""text-center d-none d-lg-table-cell"">" & interval & "</td>" &
                            "                <td Class=""text-center nowrap"">" & R("amount").ToString & "</td>" &
                            "                <td Class=""text-center d-none d-lg-table-cell"">" & R("coinCode").ToString & "</td>" &
                            "                <td Class=""text-center d-none d-lg-table-cell"">" & lastTransaction & "</td>" &
                            "                <td Class=""text-center d-none d-lg-table-cell"">" & CDate(R("nextTransaction")).ToShortDateString & "</td>" &
                            "                <td Class=""action""></td>" &
                            "</tr>")
                    Next

                    html2.Append(
                    "        </tbody>" &
                    "    </table>")

                    phRemoved.Controls.Add(New LiteralControl(html2.ToString))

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