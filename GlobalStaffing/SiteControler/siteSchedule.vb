Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization

Public Class siteSchedule
    Public Shared Function Edit(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim DT As DataTable = SessionBasket.Schedules
        Dim R As DataRow = Nothing
        If ReqParams("id") <> "-1" AndAlso ReqParams("id") <> "" Then R = DT.Select("id=" & ReqParams("id"))(0)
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

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent("<form name='frmEdit' id='frmEdit'>" & html.ToString & "</form>")
        Return res
    End Function

    Public Shared Function Save(Request As HttpRequestMessage, Delete As Boolean) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim type As String = If(ReqParams("id").StartsWith("s"), "schedule", "transaction")

        Dim id As Integer = ReqParams("id").Replace("s", "").Replace("t", ""),
            Profile As Integer = Val(ReqParams("cboProfile")),
            StartDate As DateTime = Common.ConvertDate(ReqParams("txtStartDate")),
            Interval As Integer = Common.ConvertInteger(ReqParams("cboInterval")),
            FromCoinCode As String = ReqParams("cboCoin"),
            Amount As Decimal = Common.ConvertDecimal(ReqParams("txtAmount"))


        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = id = -1

        If Not Delete AndAlso Profile <> "-1" AndAlso type = "schedule" Then
            If String.IsNullOrEmpty(Profile) Then errors.Add(New DataItem With {.ID = "cboProfile", .Value = "Profile is required"})
            If String.IsNullOrEmpty(Amount) OrElse Val(Amount) <= 0 Then errors.Add(New DataItem With {.ID = "txtAmount", .Value = "Amount is required"})
            If String.IsNullOrEmpty(StartDate) OrElse DateTime.TryParse(StartDate, New DateTime) = False Then errors.Add(New DataItem With {.ID = "txtStartDate", .Value = "Start Date is required"})
            If Interval < 1 Then errors.Add(New DataItem With {.ID = "cboInterval", .Value = "Interval is required"})
            If String.IsNullOrEmpty(FromCoinCode) Then errors.Add(New DataItem With {.ID = "cboCoin", .Value = "From Coin is required"})
        ElseIf type = "transaction" Then
            If StartDate <= Today Then
                errors.Add(New DataItem With {.ID = "txtStartDate", .Value = "Payment Date must be in the future"})
            End If
        End If

        If errors.Count = 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)

            If type = "schedule" Then
                params.Add(New SqlParameter("@id", id))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@destinationProfileID", If(Delete, -1, Profile)))
                If StartDate > DateTime.MinValue Then params.Add(New SqlParameter("@startDate", StartDate))
                params.Add(New SqlParameter("@interval", Interval))
                params.Add(New SqlParameter("@coinCode", FromCoinCode))
                params.Add(New SqlParameter("@amount", Amount))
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

                DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray())

                SessionBasket.Schedules = Nothing
            End If


            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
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
End Class
