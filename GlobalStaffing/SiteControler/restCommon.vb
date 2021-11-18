Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization

Public Class restCommon
    Public Shared Function getToken(Request As HttpRequestMessage) As HttpResponseMessage
        Dim tokenPlain As String = Now.AddMinutes(SessionBasket.tokenCacheMinutes) & "~" & Web.HttpContext.Current.Session.SessionID

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Common.Encrypt(tokenPlain), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function refreshToken(Request As HttpRequestMessage) As HttpResponseMessage
        Dim sessId As String = Web.HttpContext.Current.Request.Headers("sid")
        If String.IsNullOrEmpty(sessId) Then
            Throw New gsException("Bad Header")
        Else
            Try
                Dim parts As String() = Split(Common.Decrypt(sessId), "~")
                sessId = parts(1)
            Catch ex As Exception
                Throw New gsException("Bad Header")
            End Try
        End If

        Dim tokenPlain As String = Now.AddMinutes(SessionBasket.tokenCacheMinutes) & "~" & sessId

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

    Public Shared Function AvailableNetworks(Request As HttpRequestMessage, req As AvailableNetworksInput) As HttpResponseMessage

        Dim output = SessionBasket.AvailableNetworks(req.coinCode).Select(Function(x) New Network With {.network = x.ID,
                                                                                                        .title = x.Value,
                                                                                                        .regex = x.Value2,
                                                                                                        .isDefault = x.Value3}).ToList
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
End Class
