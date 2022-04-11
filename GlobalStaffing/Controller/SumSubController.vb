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
    <Controller.Auth.OpenAuth>
    Public Function ApplicantReviewed() As HttpResponseMessage
        Try
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500
            Dim res As SumSub.Models.WebHookResult = js.Deserialize(Request.Content.ReadAsStringAsync.Result, GetType(SumSub.Models.WebHookResult))
            IO.File.AppendAllText("c:\log\sumSub.txt", Now & " ApplicantReviewed - " & Newtonsoft.Json.JsonConvert.SerializeObject(res, Newtonsoft.Json.Formatting.Indented) & vbCrLf & vbCrLf)

            Dim reviewAnswer As String = ""
            Dim rejectType As String = ""
            Dim rejectLabels As String = ""
            Dim moderationComment As String = ""
            Dim rejectMessage As String = ""

            If res.ReviewResult IsNot Nothing Then
                reviewAnswer = res.ReviewResult.ReviewAnswer
                If res.ReviewResult.ReviewRejectType IsNot Nothing Then
                    rejectType = res.ReviewResult.ReviewRejectType
                End If
                If res.ReviewResult.RejectLabels IsNot Nothing Then
                    rejectLabels = Join(res.ReviewResult.RejectLabels.ToArray, ",")
                End If
                If String.IsNullOrEmpty(res.ReviewResult.moderationComment) = False Then
                    rejectMessage &= " " & res.ReviewResult.moderationComment
                End If

                Select Case reviewAnswer.ToLower
                    Case "green"
                        Notifications.SendUserKYCNotification(res.ExternalUserId.Replace("uid", ""), "approve")
                    Case "red"
                        If rejectLabels <> "" AndAlso SessionBasket.KYCRejectReasons.Select("lockAccount=1").Where(Function(x) ("," & rejectLabels & ",").ToUpper.Contains(("," & x("name").ToString & ",").ToUpper)).Count > 0 Then
                            Notifications.SendUserKYCNotification(res.ExternalUserId.Replace("uid", ""), "block")
                        Else
                            Notifications.SendUserKYCNotification(res.ExternalUserId.Replace("uid", ""), "reject")
                        End If
                End Select
            End If

            Dim CN As New SqlClient.SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlClient.SqlParameter)


            params.Add(New SqlClient.SqlParameter("@userID", res.ExternalUserId.Replace("uid", "")))
            params.Add(New SqlClient.SqlParameter("@applicantID", res.ApplicantId))
            params.Add(New SqlClient.SqlParameter("@status", res.ReviewStatus))
            params.Add(New SqlClient.SqlParameter("@answer", reviewAnswer))
            params.Add(New SqlClient.SqlParameter("@rejectType", rejectType))
            params.Add(New SqlClient.SqlParameter("@rejectLabels", rejectLabels))
            params.Add(New SqlClient.SqlParameter("@rejectMessage", rejectMessage))
            Dim dt As DataTable = DB.ExecuteDT(CN, "spSaveKYCStatus", params.ToArray)

            If dt.Rows.Count > 0 Then
                SessionBasket.KYC(dt.Rows(0).Item(0)) = Nothing
            End If
            Return Request.CreateErrorResponse(Net.HttpStatusCode.OK, "")
        Catch ex As Exception
            IO.File.AppendAllText("c:\log\sumSubError.txt", Now & " - " & ex.ToString & vbCrLf & vbCrLf)
            Throw
        End Try
    End Function

    <Http.HttpPost>
    <Http.ActionName("ApplicantPending")>
    <Controller.Auth.OpenAuth>
    Public Function ApplicantPending() As HttpResponseMessage
        Try
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500
            Dim res As SumSub.Models.WebHookResult = js.Deserialize(Request.Content.ReadAsStringAsync.Result, GetType(SumSub.Models.WebHookResult))
            IO.File.AppendAllText("c:\log\sumSub.txt", Now & " ApplicantPending - " & Newtonsoft.Json.JsonConvert.SerializeObject(res, Newtonsoft.Json.Formatting.Indented) & vbCrLf & vbCrLf)

            Dim CN As New SqlClient.SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlClient.SqlParameter)


            params.Add(New SqlClient.SqlParameter("@userID", res.ExternalUserId.Replace("uid", "")))
            params.Add(New SqlClient.SqlParameter("@applicantID", res.ApplicantId))
            params.Add(New SqlClient.SqlParameter("@status", "pending"))
            Dim dt As DataTable = DB.ExecuteDT(CN, "spSaveKYCStatus", params.ToArray)

            If dt.Rows.Count > 0 Then
                SessionBasket.KYC(dt.Rows(0).Item(0)) = Nothing

                Dim kyc As KYC = SessionBasket.KYC(dt.Rows(0).Item(0))
                If String.IsNullOrEmpty(kyc.MobileCountryCode) Then
                    Throw New Exception("MobileCountryCode is missing. id: " & kyc.ID)
                End If
                If String.IsNullOrEmpty(kyc.CountryCode) Then
                    Throw New Exception("CountryCode is missing. id: " & kyc.ID)
                End If

                Dim countryR = SessionBasket.Countries.Tables(0).Select("countryCode='" & kyc.MobileCountryCode & "'")(0)
                Dim countryPhoneCode = countryR("countryPhoneCode").ToString
                countryR = SessionBasket.Countries.Tables(0).Select("countryCode='" & kyc.CountryCode & "'")(0)
                Dim countryAbbr = countryR("countryCode3")

                Dim appToken = ConfigurationManager.AppSettings.Item("sumSubToken")
                Dim appSecret = ConfigurationManager.AppSettings.Item("subSubSecret")
                Dim sumSubClient As SumSub.SumSubClient = New SumSub.SumSubClient(appToken, appSecret, ("0" = ConfigurationManager.AppSettings.Item("sumSubEnv")))
                Dim info As New SumSub.Models.Info
                info.Dob = kyc.Dob.ToString("yyyy-MM-dd")
                info.Phone = "+" & countryPhoneCode & kyc.Mobile
                info.Country = countryAbbr

                Dim applicant = sumSubClient.ChangingApplicantData(info, res.ApplicantId, "")
            End If

            Return Request.CreateErrorResponse(Net.HttpStatusCode.OK, "")
        Catch ex As Exception
            IO.File.AppendAllText("c:\log\sumSubError.txt", Now & " - " & ex.ToString & vbCrLf & vbCrLf)
            Throw
        End Try
    End Function

    <Http.HttpPost>
    <Http.ActionName("ApplicantCreated")>
    <Controller.Auth.OpenAuth>
    Public Function ApplicantCreated() As HttpResponseMessage
        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Dim test = js.Deserialize(Request.Content.ReadAsStringAsync.Result, GetType(SumSub.Models.WebHookResult))
        Return Request.CreateErrorResponse(Net.HttpStatusCode.OK, "hello")
    End Function

    <Http.HttpPost>
    <Http.ActionName("ApplicantPersonalInfoChanged")>
    <Controller.Auth.OpenAuth>
    Public Function ApplicantPersonalInfoChanged() As HttpResponseMessage
        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Dim test = js.Deserialize(Request.Content.ReadAsStringAsync.Result, GetType(SumSub.Models.WebHookResult))



        Return Request.CreateErrorResponse(Net.HttpStatusCode.OK, "hello")
    End Function

    <Http.HttpPost>
    <Http.ActionName("ApplicantDeleted")>
    <Controller.Auth.OpenAuth>
    Public Function ApplicantDeleted() As HttpResponseMessage
        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Dim test = js.Deserialize(Request.Content.ReadAsStringAsync.Result, GetType(SumSub.Models.WebHookResult))
        Return Request.CreateErrorResponse(Net.HttpStatusCode.OK, "hello")
    End Function

    <Http.HttpPost>
    <Http.ActionName("ApplicantPrechecked")>
    <Controller.Auth.OpenAuth>
    Public Function ApplicantPrechecked() As HttpResponseMessage
        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Dim test = js.Deserialize(Request.Content.ReadAsStringAsync.Result, GetType(SumSub.Models.WebHookResult))
        Return Request.CreateErrorResponse(Net.HttpStatusCode.OK, "hello")
    End Function

End Class
