Imports System.Web.Mvc
Imports Twilio.AspNet.Mvc
Imports Twilio.TwiML
Imports Twilio.TwiML.Mvc

Public Class SmsController
    Inherits Mvc.Controller

    <HttpGet>
    Public Function SMSMessage() As ActionResult
        Dim res As New Twilio.TwiML.MessagingResponse
        Return Content("")
    End Function

    <HttpPost>
    <ActionName("SMSMessage")>
    Public Function SMSMessagePost(From As String, Body As String) As ActionResult
        Dim res As New Twilio.TwiML.MessagingResponse
        Return Content("")
    End Function
End Class
