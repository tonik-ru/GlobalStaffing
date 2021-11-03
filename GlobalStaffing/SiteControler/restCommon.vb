Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization

Public Class restCommon
    Public Shared Function getToken(Request As HttpRequestMessage) As HttpResponseMessage
        Dim tokenPlain As String = Now.AddMinutes(SessionBasket.visitorCacheMinutes) & "~" & Web.HttpContext.Current.Session.SessionID

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Common.Encrypt(tokenPlain), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function Countries(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output = SessionBasket.Countries.Tables(0).Select("", "countryName").Select(Function(x) New Country() With {
                                                                                                    .code = x("countryCode").ToString,
                                                                                                    .name = x("countryName").ToString,
                                                                                                    .front = x("frontSymbol").ToString,
                                                                                                    .back = x("backSymbol").ToString,
                                                                                                    .mask = x("phoneMask").ToString,
                                                                                                    .phoneCode = x("countryPhoneCode").ToString}).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function StatesByCountry(Request As HttpRequestMessage, req As StatesByCountryInput) As HttpResponseMessage
        'Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim R As DataRow = SessionBasket.Countries.Tables(0).Select("countryCode='" & req.code & "'")(0)

        Dim list As List(Of LookupItem) = R.GetChildRows("States").Select(Function(x)
                                                                              Return New LookupItem() With {.ID = x("abbr").ToString,'.Replace("XX", "") nate doesn't want blanks
                                                                                                            .Value = If(x("state").ToString = "", x("abbr").ToString, x("state").ToString)}
                                                                          End Function).ToList

        Dim output As New StatesByCountryResult
        output.states = list

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
End Class
