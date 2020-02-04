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

            Select Case Request.Params("action")
                Case "edit"
                    Response.Clear()
                    Response.Write(BuildEditPopup)
                    Response.End()
                Case "save"
                    Response.Clear()

                    SaveSchedule(Request.Params("id"), Request.Params("cboProfile"), Request.Params("txtStartDate"), Request.Params("cboInterval"), Request.Params("cboCoin"), Request.Params("txtAmount"))

                    Response.End()
                Case "remove"
                    Response.Clear()

                    Dim type As String = Left(Request.Params("id"), 1)
                    Dim id As String = Mid(Request.Params("id"), 2)

                    If type = "s" Then 'schedule
                        SaveSchedule(id, -1, #1/1/2000#, 0, "", 0)
                    ElseIf type = "t" Then 'future transaction
                        DB.ExecuteDT(CN, "spDeleteTransaction", New SqlParameter() {New SqlParameter("id", id)})
                        SessionBasket.Schedules = Nothing
                    End If

                    Response.End()
            End Select
            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If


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


    Private Function SaveSchedule(id As Integer, Profile As Integer, StartDate As DateTime, Interval As Integer, FromCoinCode As String, Amount As Decimal) As Boolean
        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = id = -1

        If Profile <> "-1" Then
            If String.IsNullOrEmpty(Profile) Then errors.Add(New DataItem With {.ID = "cboProfile", .Value = "Profile is required"})
            If String.IsNullOrEmpty(Amount) OrElse Val(Amount) <= 0 Then errors.Add(New DataItem With {.ID = "txtAmount", .Value = "Amount is required"})
            If String.IsNullOrEmpty(StartDate) OrElse DateTime.TryParse(StartDate, New DateTime) = False Then errors.Add(New DataItem With {.ID = "txtStartDate", .Value = "Start Date is required"})
            If Interval < 1 Then errors.Add(New DataItem With {.ID = "cboInterval", .Value = "Interval is required"})
            If String.IsNullOrEmpty(FromCoinCode) Then errors.Add(New DataItem With {.ID = "cboCoin", .Value = "From Coin is required"})
        End If

        If errors.Count = 0 Then
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", id))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@destinationProfileID", Profile))
            params.Add(New SqlParameter("@startDate", StartDate))
            params.Add(New SqlParameter("@interval", Interval))
            params.Add(New SqlParameter("@coinCode", FromCoinCode))
            params.Add(New SqlParameter("@amount", Amount))

            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveSchedule", params.ToArray)
            id = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.Schedules = Nothing

            Return True
        Else

            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 300
            Return False
        End If

    End Function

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

        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td>" & SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = R("type")).Value & "</td>" &
            "                <td>" & profile & "</td>" &
            "                <td>" & CDate(R("startDate")).ToShortDateString & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & interval & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & R("amount").ToString & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & R("coinCode").ToString & "</td>" &
            If(SessionBasket.publicTransactionTypeIDs.Contains(R("type")),
            "                <td Class=""action"">" &
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn animated-fast'>
                                        <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                        <a href=""javascript:void(0)"" class='gs_cm_item text-danger' onclick=""gridRowRemove(this, '" & If(R("interval") = 0, "t" & R("transactionID"), "s" & R("id")) & "')"">Remove</a>
                                    </div>
                                 </div>" &
            "                </td>", "<td></td>") &
            If(IncludeRow, "</tr>", "")
        '            "                   <a href = ""javascript:void(0)"" onclick=""gridEditRow(this, " & R("id") & ")"">Edit</a>" &

    End Function

    Private Function BuildEditPopup() As String
        Dim DT As DataTable = SessionBasket.Schedules
        Dim R As DataRow = Nothing
        If Request.Params("id") <> "-1" AndAlso Request.Params("id") <> "" Then R = DT.Select("id=" & Request.Params("id"))(0)
        If R Is Nothing Then
            R = DT.NewRow
        End If
        Dim html As New StringBuilder


        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Transaction:</label><div class='col-sm-9'><select id='cboType' name='cboType' class='form-control'><option value=''>Select One</option>")
        For Each type As KeyValuePair(Of Integer, String) In SessionBasket.TransactionTypes.Where(Function(x) SessionBasket.publicTransactionTypeIDs.Contains(x.Key)).ToList
            html.Append("<option value='" & type.Key & "' " & If(R("type").ToString = type.Key.ToString, " selected='selected' ", "") & ">" & type.Value & "</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Profile:</label><div class='col-sm-9'><select id='cboProfile' name='cboProfile' class='form-control'><option value=''>Select One</option>")
        For Each rowA As DataRow In SessionBasket.Profiles.Rows
            html.Append("<option value='" & rowA("id") & "' " & If(rowA("id").ToString = R("destinationProfileID").ToString, " selected='selected' ", "") & ">" & rowA("Name") & "</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Start Date:</label><div class='col-sm-9'><input type='text' id='txtStartDate' name='txtStartDate' class='form-control' value='" & R("startDate").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Frequency:</label><div class='col-sm-9'><select id='cboInterval' name='cboInterval' class='form-control'><option value=''>Select One</option>")
        For Each type As KeyValuePair(Of Integer, String) In SessionBasket.Intervals
            html.Append("<option value='" & type.Key & "' " & If(R("interval").ToString = type.Key.ToString, " selected='selected' ", "") & ">" & type.Value & "</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Amount:</label><div class='col-sm-9'><input type='text' id='txtAmount' name='txtAmount' class='form-control' value='" & R("amount").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>From Coin:</label><div class='col-sm-9'><select id='cboCoin' name='cboCoin' class='form-control'><option value=''>Select One</option>")
        For Each type As KeyValuePair(Of String, DataItem) In SessionBasket.CurrentVisitor.ActiveCustomer.Coins
            html.Append("<option value='" & type.Key & "' " & If(R("coinCode").ToString = type.Key.ToString, " selected='selected' ", "") & ">" & type.Key & "</Option>")
        Next
        html.Append("</select></div></div>")

        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "</form>"

    End Function

End Class