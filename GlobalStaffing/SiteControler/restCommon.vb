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
                Dim dt As DateTime = CDate(parts(0))
                If dt.AddMinutes(SessionBasket.tokenCacheMinutes * 2) < Now Then
                    Throw New gsException("Old Token")
                End If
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


    Public Shared Function getBankAccount(Request As HttpRequestMessage, req As getBankAccountInput) As HttpResponseMessage
        Dim proxy As String = SessionBasket.GetProxy(SessionBasket.CurrentVisitor.ActiveCustomer.ID, req.proxyID, True)

        Dim output = restCommon.GetBankAccountsString(req.exchangeID, req.apiK, req.secretK, proxy, req.appID, req.profileID, "")
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    '--------------------
    Friend Shared Function GetBankAccountsString(ExchangeID As ExchangeService.Exchange, apiK As String, secretK As String, Proxy As String, appID As String, profileID As String, SelectedValue As String) As List(Of LookupItem)
        Dim output As New List(Of LookupItem)
        Dim secretKey As String = ""
        Dim list As List(Of DataItem) = Nothing
        If secretK <> "" Then
            secretKey = secretK
        ElseIf appID <> "" Then
            Dim rows As DataRow() = SessionBasket.Apps.Select("id = " & appID)
            If rows.Count > 0 Then
                secretKey = rows(0)("secretKeyID").ToString
            End If
        ElseIf profileID <> "" Then
            Dim rows As DataRow() = SessionBasket.Profiles.Select("id = " & profileID)
            If rows.Count > 0 Then
                secretKey = rows(0)("withdrawsecretKeyID").ToString
            End If
        End If
        'If ExchangeID = ExchangeService.Exchange.SendWyreExternal Then
        '    apiK = ID
        'End If
        Dim err As Boolean = False
        If secretKey <> "" AndAlso apiK <> "" AndAlso (ExchangeID = ExchangeService.Exchange.Coinbase OrElse ExchangeID = ExchangeService.Exchange.SendWyre) Then
            Try
                list = SessionBasket.ExchangeBankAccounts(ExchangeID, apiK, secretKey, Proxy)
            Catch ex As Exception
                If ex.InnerException IsNot Nothing Then
                    If ex.ToString.Contains("Invalid API key") Then
                        Throw New gsException("Bank can't be retrieved. Please re-enter the API key to your bank account.")
                    Else
                        Throw New Exception("Bank can't be retrieved", ex)
                    End If
                Else
                    Throw New gsException("Bank can't be retrieved")
                End If
            End Try
            If list Is Nothing Then
                output.Add(New LookupItem With {.ID = "", .Value = "couldn't retrieve"})
                err = True
            End If
        Else
            output.Add(New LookupItem With {.ID = "", .Value = "none"})
            err = True
        End If

        If ExchangeID = eExchangeType.SendWyre AndAlso err = False Then
            output.Add(New LookupItem With {.ID = "profile", .Value = "Profile defined", .Selected = If(SelectedValue = "", True, False)})
        End If

        If list IsNot Nothing Then
            Dim found As Boolean = False
            For Each a As DataItem In list
                output.Add(New LookupItem With {.ID = a.ID & "~" & a.Value, .Value = a.Value, .Selected = If(SelectedValue = a.ID, True, False)})
            Next
        End If
        Return output
    End Function

End Class
