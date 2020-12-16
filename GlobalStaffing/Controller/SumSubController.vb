Imports System.Net.Http
Imports System.Web.Http
Imports System.Web.Mvc

Public Class SumSubController
    Inherits ApiController

    'to debug locally 
    '1 - start ngrok http https://localhost:44339 -host-header="localhost:44339"
    '2 - point sumSub messsageing webhook to ngrok URL

    <Http.HttpPost>
    <Http.ActionName("ApplicantReviewed")>
    Public Function ApplicantReviewed() As HttpResponseMessage
        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Dim test = js.Deserialize(Request.Content.ReadAsStringAsync.Result, GetType(SumSub.Models.WebHookResult))
        Return Request.CreateErrorResponse(Net.HttpStatusCode.OK, "hello")
    End Function

    <Http.HttpPost>
    <Http.ActionName("ApplicantPending")>
    Public Function ApplicantPending() As HttpResponseMessage
        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Dim test = js.Deserialize(Request.Content.ReadAsStringAsync.Result, GetType(SumSub.Models.WebHookResult))
        Return Request.CreateErrorResponse(Net.HttpStatusCode.OK, "hello")
    End Function

    <Http.HttpPost>
    <Http.ActionName("ApplicantCreated")>
    Public Function ApplicantCreated() As HttpResponseMessage
        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Dim test = js.Deserialize(Request.Content.ReadAsStringAsync.Result, GetType(SumSub.Models.WebHookResult))
        Return Request.CreateErrorResponse(Net.HttpStatusCode.OK, "hello")
    End Function

    <Http.HttpPost>
    <Http.ActionName("ApplicantPersonalInfoChanged")>
    Public Function ApplicantPersonalInfoChanged() As HttpResponseMessage
        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Dim test = js.Deserialize(Request.Content.ReadAsStringAsync.Result, GetType(SumSub.Models.WebHookResult))
        Return Request.CreateErrorResponse(Net.HttpStatusCode.OK, "hello")
    End Function

    <Http.HttpPost>
    <Http.ActionName("ApplicantDeleted")>
    Public Function ApplicantDeleted() As HttpResponseMessage
        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Dim test = js.Deserialize(Request.Content.ReadAsStringAsync.Result, GetType(SumSub.Models.WebHookResult))
        Return Request.CreateErrorResponse(Net.HttpStatusCode.OK, "hello")
    End Function

    <Http.HttpPost>
    <Http.ActionName("ApplicantPrechecked")>
    Public Function ApplicantPrechecked() As HttpResponseMessage
        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Dim test = js.Deserialize(Request.Content.ReadAsStringAsync.Result, GetType(SumSub.Models.WebHookResult))
        Return Request.CreateErrorResponse(Net.HttpStatusCode.OK, "hello")
    End Function

End Class
