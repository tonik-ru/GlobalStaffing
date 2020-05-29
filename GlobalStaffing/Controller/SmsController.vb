Imports System.Web.Mvc
Imports Twilio.AspNet.Mvc
Imports Twilio.TwiML
Imports Twilio.TwiML.Mvc

Public Class SmsController
    Inherits Mvc.Controller

    <HttpPost> <HttpGet>
    Public Function SMSMessage() As ActionResult
        Dim res As New Twilio.TwiML.MessagingResponse
        'Dim mes = res.Message(from:=From, body:=Body)
        'var Message = TwiML.Message($"Hello {From}. You said {Body}");
        'Return TwiML(res)
    End Function

End Class
