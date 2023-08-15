Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization

Public Class siteSchedule
    Public Shared Function Edit(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim type As String = If(ReqParams("id").StartsWith("s"), "schedule", "transaction")
        Dim id As Integer = ReqParams("id").Replace("s", "").Replace("t", "")

        Dim DT As DataTable = SessionBasket.Schedules
        Dim R As DataRow = Nothing
        If ReqParams("id") <> "-1" AndAlso ReqParams("id") <> "" Then R = DT.Select("id=" & id)(0)
        If R Is Nothing Then
            R = DT.NewRow
        End If
        Dim html As New StringBuilder

        Dim stopDate As String = If(R("endDate").ToString <> "", CDate(R("endDate").ToString).ToShortDateString, "")


        'html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Start Date") & ":</label><div class='col-sm-9'><input type='text' id='txtStartDate' name='txtStartDate' class='dlhistfld form-control' value='" & CDate(R("startDate")).ToShortDateString & "'/></div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Stop Date") & ":</label><div class='col-sm-9'><input type='text' id='txtStopDate' name='txtStopDate' class='dlhistfld form-control' placeholder='none' value='" & stopDate & "'/></div></div>")

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent("<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "</form>")
        Return res
    End Function

    Public Shared Function Save(Request As HttpRequestMessage, Delete As Boolean) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim type As String = If(ReqParams("id").StartsWith("s"), "schedule", "transaction")

        Dim id As Integer = ReqParams("id").Replace("s", "").Replace("t", ""),
            StartDate As DateTime = Common.ConvertDate(ReqParams("txtStartDate")),
            EndDate As DateTime = Common.ConvertDate(ReqParams("txtStopDate"))


        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = id = -1

        If Not Delete AndAlso type = "schedule" Then
            'If String.IsNullOrEmpty(StartDate) OrElse DateTime.TryParse(StartDate, New DateTime) = False Then errors.Add(New DataItem With {.ID = "txtStartDate", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "startRequired")})
            If String.IsNullOrEmpty(EndDate) = False Then
                If DateTime.TryParse(EndDate, New DateTime) = False Then
                    errors.Add(New DataItem With {.ID = "txtStopDate", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "stopRequired")})
                Else
                    If EndDate > DateTime.MinValue AndAlso StartDate > EndDate Then
                        errors.Add(New DataItem With {.ID = "txtStopDate", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "stopGreaterStart")})
                    ElseIf EndDate > DateTime.MinValue AndAlso Today >= EndDate Then
                        errors.Add(New DataItem With {.ID = "txtStopDate", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "stopGreaterToday")})
                    End If
                End If
            End If
        ElseIf type = "transaction" Then
            If StartDate <= Today Then
                errors.Add(New DataItem With {.ID = "txtStartDate", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "paymentDateFuture")})
            End If
        End If

        If errors.Count = 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)

            If type = "schedule" Then
                params.Add(New SqlParameter("@id", id))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                If StartDate > DateTime.MinValue Then params.Add(New SqlParameter("@startDate", StartDate))
                If EndDate > DateTime.MinValue Then params.Add(New SqlParameter("@endDate", EndDate)) Else params.Add(New SqlParameter("@endDate", DBNull.Value))
                If Delete Then params.Add(New SqlParameter("@destinationProfileID", -1))
                params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveSchedule", params.ToArray)
                id = DT.Rows(0).Item("id") 'refresh if new record

                SessionBasket.Schedules = Nothing
            ElseIf type = "transaction" Then
                params.Add(New SqlParameter("@id", id))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@createDate", StartDate))
                params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

                Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(params, False)

                SessionBasket.Schedules = Nothing
            End If


            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            If Not Delete Then
                Dim R As DataRow = SessionBasket.Schedules.Select("id=" & id)(0)
                res.Content = New StringContent(BuildGridRow(R, True))
            End If
            Return res
        Else
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If

    End Function

    Public Shared Function Remove(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params


        Dim type As String = Left(ReqParams("id"), 1)
        Dim id As String = Mid(ReqParams("id"), 2)

        If type = "s" Then 'schedule
            Return Save(Request, True)
        ElseIf type = "t" Then 'future transaction
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            DB.ExecuteDT(CN, "spDeleteTransaction", New SqlParameter() {New SqlParameter("id", id)})
            SessionBasket.Schedules = Nothing

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            Return res
        Else
            Throw New Exception("type is not resolved")
        End If

    End Function

    Public Shared Function BuildGridRow(R As DataRow, IncludeRow As Boolean) As String
        Dim profile As String = "-- " & LabelMgr.GetText(LabelMgr.eType.Label, "missing") & " --"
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

        Dim nextTransaction As String
        If R("nextTransaction").ToString = "" OrElse R("nextTransaction") > Now Then
            nextTransaction = "--"
        Else
            nextTransaction = CDate(R("nextTransaction")).ToShortDateString
        End If

        Dim endDate As String = "--"
        If R("endDate").ToString <> "" Then
            If CDate(R("enddate")) > Today Then
                endDate = CDate(R("endDate")).ToShortDateString
            Else
                endDate = "<strong>" & CDate(R("endDate")).ToShortDateString & "</strong>"
            End If
        End If

        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">", "") &
            "                <td class='d-none d-lg-table-cell'>" & SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = R("type")).Value & "</td>" &
            "                <td>" & profile & "</td>" &
            "                <td>" & CDate(R("startDate")).ToShortDateString & " - " & endDate & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, interval) & "</td>" &
            "                <td Class=""text-center nowrap"">" & R("amount").ToString & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & R("coinCode").ToString & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & lastTransaction & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & nextTransaction & "</td>" &
            "                <td Class=""action"">" &
            "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                    <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                        <span class='gs_cm_title'>ID: " & R("id") & "</span>" &
            If(R("interval") = 0, "     <a href=""javascript:void(0)"" class='gs_cm_item' onclick=""reschedulePayment(this, '" & R("transactionID") & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Reschedule") & "</a>", "") &
            If(R("interval") > 0, "     <a href=""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditRow(this, 's" & R("id") & "', 0, 400)"" data-title='Schedule' data-load='loadCal()'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Edit") & "</a>", "") &
            "                           <a href=""javascript:void(0)"" class='gs_cm_item text-danger' data-name='" & profile & "' onclick=""gridRowRemove(this, '" & If(R("interval") = 0, "t" & R("transactionID"), "s" & R("id")) & "',undefined,undefined,'Schedule Removal')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Remove") & "</a>
                                    </div>
                                 </div>" &
            "                </td>" &
            If(IncludeRow, "</tr>", "")
        '            "                   <a href = ""javascript:void(0)"" onclick=""gridEditRow(this, " & R("id") & ")"">Edit</a>" &

    End Function
End Class
