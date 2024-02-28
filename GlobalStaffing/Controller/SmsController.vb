Imports System.Web.Mvc
Imports Twilio.AspNet.Mvc
Imports Twilio.TwiML
Imports Twilio.TwiML.Mvc

Public Class SmsController
    Inherits TwilioController

    <HttpGet>
    Public Function SMSMessage() As ActionResult
        Dim res As New Twilio.TwiML.MessagingResponse
        Return Content("")
    End Function


    'to debug locally 
    '1 - start ngrok http https://localhost:44339 -host-header="localhost:44339"
    '2 - point twilio messsageing webhook to ngrok URL

    <HttpPost>
    <ActionName("SMSMessage")>
    Public Function SMSMessagePost(from As String, Body As String) As ActionResult
        Try
            Dim request As String = SessionBasket.SMSRequest(from)
            Dim success As Boolean = False

            Dim reason As String
            Dim url As String

            If Not String.IsNullOrEmpty(request) Then
                reason = Split(request, "~")(0)
                url = Split(request, "~")(1)

                If reason = "transactionHold" Then
                    Dim transactionID As Integer = Split(request, "~")(2)
                    Dim userID As Integer = Split(request, "~")(3)
                    Dim smsText As String = Split(request, "~")(4)

                    Dim params As New List(Of SqlClient.SqlParameter)
                    params.Add(New SqlClient.SqlParameter("@transationID", transactionID))
                    params.Add(New SqlClient.SqlParameter("@userID", userID))
                    If Body.ToLower.Trim = "yes" Or Body.ToLower.Trim = "y" Then
                        success = True
                        params.Add(New SqlClient.SqlParameter("@confirmed", 1))
                    Else
                        params.Add(New SqlClient.SqlParameter("@confirmed", 0))
                    End If

                    Dim CN As New SqlClient.SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                    Dim DS As DataSet = DB.ExecuteDS(CN, "spProcessConfirmingTransaction", params.ToArray)
                    SessionBasket.IsNewTransactionWaiting = True
                    Dim waitingRuleID = Val(DS.Tables(0).Rows(0)("waiting").ToString)
                    If success AndAlso waitingRuleID > 0 Then
                        Dim waitingCustomerID = Val(DS.Tables(0).Rows(0)("customerID").ToString)

                        SessionBasket.CurrentTheme(url).SendSMS(from, "Thank you for confirmation. Waiting for other parties to confirm.")

                        Dim TR = New TransactionsApprovalRule(DS.Tables(1).Rows(0), New ApprovalRule(SessionBasket.GetCustomerApprovalRule(waitingCustomerID).Select("id=" & waitingRuleID)(0)))
                        If TR.NextMobile <> "" Then
                            Dim Theme As Theme = SessionBasket.CurrentTheme(url)
                            SessionBasket.SMSRequest(TR.NextMobile) = "transactionHold~" & url & "~" & transactionID & "~" & TR.NextUserID & "~" & smsText
                            Theme.SendSMS(TR.NextMobile, smsText)
                        End If

                        SessionBasket.GetTransactionApprovals(userID) = Nothing
                        For Each id In TR.NeedApprovalIds
                            SessionBasket.GetTransactionApprovals(id) = Nothing
                        Next
                    ElseIf success AndAlso DS.Tables(0).Rows(0)("affected") > 0 Then
                        SessionBasket.CurrentTheme(url).SendSMS(from, "Thank you for confirmation.")
                    Else
                        SessionBasket.CurrentTheme(url).SendSMS(from, "Response was not understood.")
                    End If
                Else
                    'various soft blocks  
                    If Body.ToLower.Trim = "yes" Or Body.ToLower.Trim = "y" Then
                        Dim params As New List(Of SqlClient.SqlParameter)
                        params.Add(New SqlClient.SqlParameter("@id", 0))
                        params.Add(New SqlClient.SqlParameter("@mobileNumber", from))
                        params.Add(New SqlClient.SqlParameter("@updateBy", DBNull.Value))

                        Dim CN As New SqlClient.SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                        Dim dt As DataTable = DB.ExecuteDT(CN, "spSaveUserUnblock", params.ToArray)

                        If dt.Rows.Count > 0 AndAlso dt.Rows(0).Item(0) > 0 Then
                            success = True
                        End If
                    End If

                    If success Then
                        SessionBasket.CurrentTheme(url).SendSMS(from, "Thank you for confirmation.  Your account is active again")
                    Else
                        SessionBasket.CurrentTheme(url).SendSMS(from, "Please call Customer Service Department for further assistance")
                    End If
                End If
                IO.File.AppendAllText("c:\log\smsProcess.txt", Now & " from: " & from & " body:" & Body & "  request:" & request & vbCrLf)
            Else
                IO.File.AppendAllText("c:\log\smsError.txt", Now & " from: " & from & " body:" & Body & " -> SMSRequest wasn't found" & vbCrLf)
            End If

            SessionBasket.SMSRequest(from) = Nothing

            'Dim r = New MessagingResponse()
            'r.Message($"Hello {from}. You said {Body}")
            'Return TwiML(r)
        Catch ex As Exception
            IO.File.AppendAllText("c:\log\smsError.txt", Now & " from: " & from & " body:" & Body & " -> " & ex.ToString & vbCrLf)
            Debug.Print(ex.ToString)
        End Try

        Return Nothing
    End Function
End Class
