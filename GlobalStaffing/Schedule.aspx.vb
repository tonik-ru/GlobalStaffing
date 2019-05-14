Imports System.Data.SqlClient

Public Class Schedule
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            Master.ClearErrors()

            If Me.IsPostBack Then
                Select Case hAction.Value
                    Case "save"
                        Dim id As String = Request.Form("__EVENTARGUMENT")

                        ValidateFields(id)

                        If errorFields.Count = 0 Then
                            SaveSchedule(id, Request.Form("cboType" & id), Request.Form("cboProfile" & id), Request.Form("txtStartDate" & id), Request.Form("cboInterval" & id), Request.Form("cboCoin" & id), Request.Form("txtAmount" & id))
                            Master.ShowInfo("Save Successful")
                        Else
                            preserveInputValues = True
                            Master.ShowError(Join(errorText.ToArray, "<br/>"))
                        End If
                    Case "remove"
                        Dim id As String = Request.Form("__EVENTARGUMENT")

                        SaveSchedule(id, -1, Request.Form("cboProfile" & id), Request.Form("txtStartDate" & id), Request.Form("cboInterval" & id), Request.Form("cboCoin" & id), Request.Form("txtAmount" & id))

                        Master.ShowInfo("Save Successful")
                End Select
            End If

            hAction.Value = ""
            BuildScheduleGrid()
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try
    End Sub

    Private Sub ValidateFields(id As String)
        If String.IsNullOrEmpty(Request.Form("cboProfile" & id)) Then
            errorFields.Add("cboProfile" & id)
            errorText.Add("Profile is required")
        End If
        If String.IsNullOrEmpty(Request.Form("txtStartDate" & id)) OrElse DateTime.TryParse(Request.Form("txtStartDate" & id), New DateTime) = False Then
            errorFields.Add("txtStartDate" & id)
            errorText.Add("Start Date is required")
        End If
        If String.IsNullOrEmpty(Request.Form("txtAmount" & id)) OrElse Val(Request.Form("txtAmount" & id)) <= 0 Then
            errorFields.Add("txtAmount" & id)
            errorText.Add("Amount is required")
        End If
    End Sub

    Private Sub SaveSchedule(id As Integer, Type As Integer, Profile As Integer, StartDate As DateTime, Interval As Integer, FromCoinCode As String, Amount As Decimal)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", id))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
        params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.Customer.User.ID))
        params.Add(New SqlParameter("@destinationProfileID", Profile))
        params.Add(New SqlParameter("@startDate", StartDate))
        params.Add(New SqlParameter("@interval", Interval))
        params.Add(New SqlParameter("@coinCode", FromCoinCode))
        params.Add(New SqlParameter("@amount", Amount))
        params.Add(New SqlParameter("@type", Type))

        DB.ExecuteDT(CN, "spSaveSchedule", params.ToArray)
        SessionBasket.Schedules = Nothing
    End Sub

    Private Sub BuildScheduleGrid()
        Dim DT As DataTable = SessionBasket.Schedules

        Dim output As New StringBuilder

        output.AppendLine("<div class='customTable'>")
        output.AppendLine("<div Class='ct_thead'>")
        output.AppendLine("<div Class='ct_col'>Type</div><div Class='ct_col'>Profile</div><div Class='ct_col'>Start Date</div><div Class='ct_col'>Interval</div><div Class='ct_col'>Amount</div><div Class='ct_col'>Coin</div><div class='ct_col action'></div>")
        output.AppendLine("</div>")

        Dim types As List(Of KeyValuePair(Of Integer, String)) = SessionBasket.TransactionTypes.Where(Function(x) x.Key > 3).ToList
        Dim dtProfiles As DataTable = SessionBasket.Profiles
        Dim disabled As String = "disabled"
        Dim read As String = "readonly"

        For Each R As DataRow In DT.Rows
            Dim id As String = R("id")
            output.AppendLine("<div Class='ct_row'>")
            output.Append("<div class='ct_col'><select class='form-control" & ErrorTag("cboType" & id) & "' " & disabled & " id='cboType" & id & "' name='cboType" & id & "'>")
            For Each type As KeyValuePair(Of Integer, String) In types
                output.Append("<option value='" & type.Key & "' " & If(R("type") = type.Key, " selected='selected' ", "") & ">" & type.Value & "</Option>")
            Next
            output.Append("</select></div>")
            output.Append("<div class='ct_col'><select class='form-control" & ErrorTag("cboProfile" & id) & "' " & disabled & " id='cboProfile" & id & "' name='cboProfile" & id & "'>")
            For Each rowA As DataRow In dtProfiles.Rows
                output.Append("<option value='" & rowA("id") & "' " & If(R("destinationProfileID") = rowA("id"), " selected='selected' ", "") & ">" & rowA("Name") & "</Option>")
            Next
            output.Append("</select></div>")

            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtStartDate" & id) & "' " & read & " type='text' id='txtStartDate" & id & "' name='txtStartDate" & id & "' value='" & InputValue("txtStartDate" & id, R("startDate").ToString) & "' /></div>")
            output.Append("<div class='ct_col'><select class='form-control" & ErrorTag("cboType" & id) & "' " & disabled & " id='cboType" & id & "' name='cboType" & id & "'>")
            For Each type As KeyValuePair(Of Integer, String) In SessionBasket.Intervals
                output.Append("<option value='" & type.Key & "' " & If(R("interval") = type.Key, " selected='selected' ", "") & ">" & type.Value & "</Option>")
            Next
            output.Append("</select></div>")
            output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtAmount" & id) & "' " & read & " type='text' id='txtAmount" & id & "' name='txtAmount" & id & "' value='" & InputValue("txtAmount" & id, R("amount").ToString) & "' /></div>")
            output.Append("<div class='ct_col'><select class='form-control" & ErrorTag("cboCoin" & id) & "' " & disabled & " id='cboCoin" & id & "' name='cboCoin" & id & "'>")
            For Each type As KeyValuePair(Of String, String) In SessionBasket.CurrentVisitor.Customer.Coins
                output.Append("<option value='" & type.Key & "' " & If(R("coinCode") = type.Key, " selected='selected' ", "") & ">" & type.Value & "</Option>")
            Next
            output.Append("</select></div>")

            output.Append("<div class='ct_col tools'><div class='ct_tools_a'><a href='javascript:void(0)' onclick='editRow(this," & id & ")' class='ct_edit' data-tooltip='Edit'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a> <a href='javascript:void(0)' onclick='removeSchedule(this," & id & ")' class='ct_del' data-tooltip='Remove'><svg class='icon-trash-o'><use xlink:href='/content/icons/icons.svg#icon-trash-o'></use></svg></a></div> <div class='ct_tools_b'><a href='javascript:void(saveSchedule(" & id & "))' data-tooltip='Save' class='ct_save'><svg class='icon-checkmark-round'><use xlink:href='/content/icons/icons.svg#icon-checkmark-round'></use></svg></a><a href='javascript:void(0)' onclick='cancelEdit(this," & id & ")' data-tooltip='Cancel' class='ct_cancel'><svg class='icon-cross-mark'><use xlink:href='/content/icons/icons.svg#icon-cross-mark'></use></svg></a></div> </div>")

            output.AppendLine("</div>")
        Next


        output.AppendLine("<div Class='ct_row new'>")

        output.Append("<div class='ct_col'><select class='form-control" & ErrorTag("cboType0") & "' id='cboType0' name='cboType0'>")
        For Each type As KeyValuePair(Of Integer, String) In types
            output.Append("<option value='" & type.Key & "'>" & type.Value & "</Option>")
        Next
        output.Append("</select></div>")
        output.Append("<div class='ct_col'><select class='form-control" & ErrorTag("cboProfile0") & "' id='cboProfile0' name='cboProfile0'>")
        For Each rowA As DataRow In dtProfiles.Rows
            output.Append("<option value='" & rowA("id") & "'>" & rowA("Name") & "</Option>")
        Next
        output.Append("</select></div>")
        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtStartDate0") & "' type='text' id='txtStartDate0' name='txtStartDate0' placeholder='Start Date...' value='" & InputValue("txtStartDate0", "") & "' /></div>")
        output.Append("<div class='ct_col'><select class='form-control" & ErrorTag("cboType0") & "' id='cboType0' name='cboType0'>")
        For Each type As KeyValuePair(Of Integer, String) In SessionBasket.Intervals
            output.Append("<option value='" & type.Key & "'>" & type.Value & "</Option>")
        Next
        output.Append("</select></div>")
        output.Append("<div class='ct_col'><input class='form-control" & ErrorTag("txtAmount0") & "' type='text' id='txtAmount0' name='txtAmount0' placeholder='Amount...' value='" & InputValue("txtAmount0", "") & "' /></div>")
        output.Append("<div class='ct_col'><select class='form-control" & ErrorTag("cboCoin0") & "' id='cboCoin0' name='cboCoin0'>")
        For Each type As KeyValuePair(Of String, String) In SessionBasket.CurrentVisitor.Customer.Coins
            output.Append("<option value='" & type.Key & "'>" & type.Value & "</Option>")
        Next
        output.Append("</select></div>")

        output.Append("<div class='ct_col tools'><div class='ct_tools_b'><a href='javascript:void(saveSchedule(" & 0 & "))' data-tooltip='Save' class='ct_save'><svg class='icon-checkmark-round'><use xlink:href='/content/icons/icons.svg#icon-checkmark-round'></use></svg></a><a href='javascript:void(0)' onclick='cancelEdit(this,""" & 0 & """)' data-tooltip='Cancel' class='ct_cancel'><svg class='icon-cross-mark'><use xlink:href='/content/icons/icons.svg#icon-cross-mark'></use></svg></a></div> </div>")

        output.AppendLine("</div>")
        output.AppendLine("</div>") 'ct end
        output.Append("<div class='ct_addnew'><a href='javascript:addRow(0)' class='btn btn-primary'>Add a Schedule</a></div>")

        divSchedule.Controls.Add(New LiteralControl(output.ToString))

    End Sub
End Class