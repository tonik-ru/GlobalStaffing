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


    <HttpPost>
    <ActionName("SMSMessage")>
    Public Function SMSMessagePost(from As String, Body As String) As ActionResult
        Dim r = New MessagingResponse()
        r.Message($"Hello {from}. You said {Body}")
        Return TwiML(r)
    End Function
End Class
