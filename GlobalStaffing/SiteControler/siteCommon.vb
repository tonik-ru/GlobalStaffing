Imports System.Data.SqlClient
Imports System.Drawing
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Threading.Tasks
Imports System.Web.Hosting
Imports QRCoder


Public Class siteCommon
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

    Public Shared Function ConvertStringToNumber(Request As HttpRequest, Text As String, Currency As Boolean) As Decimal
        Dim decimalSeparator As String = New Globalization.CultureInfo(Request.UserLanguages.First).NumberFormat.CurrencyDecimalSeparator
        Dim thousandSeparate As String = If(decimalSeparator = ".", ",", ".")

        If Currency = False Then
            Return Text.Replace(thousandSeparate, "")
        Else
            Dim currencySymbol As String = ""
            Select Case SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode
                Case "USD"
                    currencySymbol = "$"
                Case "EUR"
                    currencySymbol = "€"
                Case "GBP"
                    currencySymbol = "£"
            End Select

            Return Text.Replace(thousandSeparate, "").Replace(currencySymbol, "")
        End If
    End Function

    Public Shared Function AvailableBalance(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim output As New Dictionary(Of String, Object)

        Dim available As Decimal = SessionBasket.AvailableFunds

        Dim outputBalance As String
        outputBalance = "<a data-amount=""" & available & """ class='hdr_funds' href='/Transactions'>" & FormatCurrency(available) & "</a>"

        output.Add("availableBalanceHTML", outputBalance)

        Dim gasPrices As Boolean = Web.HttpContext.Current.Request.UrlReferrer.ToString.ToLower.EndsWith("/wallets")

        If gasPrices OrElse ReqParams("escrow") = "1" Then
            Dim bal As DataItem = SessionBasket.AvailableFeeFunds(SessionBasket.CurrentVisitor.ActiveCustomer.ID)
            Dim balance As Decimal = bal.Value
            Dim formattedBalance As String
            If balance >= 0 Then
                formattedBalance = FormatCurrency(balance)
            Else
                formattedBalance = "<span style='color:red'> -" & FormatCurrency(Math.Abs(balance)) & "</span>"
            End If
            output.Add("escrowBalanceHTML", formattedBalance)
        End If
        If gasPrices OrElse ReqParams("gas") = "1" Then
            output.Add("gasPriceERC20usdc", FormatCurrency(GasMgr.NetworkFee("USDC", eTransferSpeed.Fast)))
            output.Add("gasPriceERC20unit", GasMgr.NetworkFeeUnits("USDC", eTransferSpeed.Fast) & " gwei")
            output.Add("gasPriceBTCusdc", FormatCurrency(GasMgr.NetworkFee("BTC", eTransferSpeed.Fast)))
            output.Add("gasPriceBTCunit", GasMgr.NetworkFeeUnits("BTC", eTransferSpeed.Fast) & " sat")
        End If

        output.Add("transactionApprovals", siteUsers.GetTransactionApprovals)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Dim js As New Script.Serialization.JavaScriptSerializer()
        res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
        Return res

    End Function

    Public Shared Function GasHeatmap(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DT As DataTable
        Dim pList = New List(Of SqlParameter)
        pList.Add(New SqlParameter("@coinCode", ReqParams("coinCode")))
        DT = DB.ExecuteDT(CN, "spNetworkGasWeeklyReport", pList.ToArray)

        Dim output As New Dictionary(Of String, Object)
        Select Case ReqParams("coinCode")
            Case "ETH"
                output.Add("title", "ERC20 Network Gas Price in Gwei")
            Case "BTC"
                output.Add("title", "Bitcoin Network Gas Price in Satoshi")
        End Select
        output.Add("x", New String() {"10pm-2am", "2am-6am", "6am-10am", "10am-2pm", "2pm-6pm", "6pm-10pm"})
        output.Add("y", New String() {"Sun", "Mon", "Tue", "Wed", "Thurs", "Fri", "Sat"})

        For col As Integer = 1 To 7
            Dim values As New List(Of String)
            For Each R As DataRow In DT.Rows
                values.Add(R(col).ToString)
            Next
            output.Add("series" & col, values.ToArray)
        Next

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Dim js As New Script.Serialization.JavaScriptSerializer()
        res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function QRImg(Request As HttpRequestMessage) As HttpResponseMessage
        Dim wallet As String
        If Web.HttpContext.Current.Request.Params("wallet") <> "" Then
            wallet = Web.HttpContext.Current.Request.Params("wallet")
        ElseIf SessionBasket.CurrentVisitor?.ActiveCustomer?.IsAgreementNeeded Then
            wallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.TempWallet
        Else
            wallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.EntryWallet.Address
        End If

        Dim OutputStream As New IO.MemoryStream
        If String.IsNullOrEmpty(wallet) Then
            Dim Img As New Bitmap(205, 120, Imaging.PixelFormat.Format24bppRgb)
            Dim g As Graphics = Graphics.FromImage(Img)
            Dim theFont As New Font("Times New Roman", 10, FontStyle.Regular)
            g.FillRectangle(Brushes.White, New Drawing.RectangleF(0, 0, 205, 205))
            Img = Common.OverlayTextToImage(Img, "Not Available", theFont, Color.Black, False, False, ContentAlignment.MiddleCenter, 1)

            Img.Save(OutputStream, System.Drawing.Imaging.ImageFormat.Png)
            Img.Dispose()

        Else

            Dim qrGenerator As New QRCoder.QRCodeGenerator()
            Dim qrCodeData As QRCodeData = qrGenerator.CreateQrCode(wallet, QRCodeGenerator.ECCLevel.Q)
            Dim QRCode As New QRCode(qrCodeData)
            Dim qr As System.Drawing.Image = QRCode.GetGraphic(5)
            qr.Save(OutputStream, System.Drawing.Imaging.ImageFormat.Png)
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New ByteArrayContent(OutputStream.ToArray())
        res.Content.Headers.ContentType = New MediaTypeHeaderValue("image/png")
        Return res
    End Function

    Public Shared Function GetWallet(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim key As String = ReqParams("key")
        Dim address As String = ""
        Dim coin As New CryptoCoin With {.CoinCode = "ETH", .Decimals = 18, .Network = "ETH"}
        Try
            address = GlobalStaffingCrypto.Crypto.GetWalletAddress(key, coin)
        Catch
        End Try

        If address = "" Then
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            Return res
        Else
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            res.Content = New StringContent(address)
            Return res
        End If
    End Function

    Public Shared Function CheckProxy(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim proxy As String
        If ReqParams("proxy") <> "" Then
            proxy = ReqParams("proxy")
        Else
            proxy = SessionBasket.GetProxy(SessionBasket.CurrentVisitor.ActiveCustomer.ID, ReqParams("value"), False)
        End If
        Dim ret As Boolean
        If proxy = "" Then
            ret = True
        Else
            ret = SessionBasket.ProxyCheck(proxy)
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(ret.ToString)
        Return res
    End Function

    Public Shared Function CheckAppAPI(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim ID As Integer = ReqParams("id").Replace("app", "")
        Dim secretkey As String = ReqParams("txtSecretKey")
        Dim proxy As String = SessionBasket.GetProxy(SessionBasket.CurrentVisitor.ActiveCustomer.ID, ReqParams("cboProxy"), False)

        If secretkey = "" AndAlso ID > 0 Then
            Dim R As DataRow = SessionBasket.Apps.Select("id=" & ID)(0)
            secretkey = Common.GetVaultStringAsync(R("secretKeyID").ToString).GetAwaiter().GetResult()
        End If

        Dim res As HttpResponseMessage

        If ReqParams("txtAPIkey") <> "" AndAlso secretkey <> "" Then
            Try
                Dim ec As New GlobalStaffingCrypto.ExchangeService.TokensExchangeServiceClient()
                Dim response As GlobalStaffingCrypto.ExchangeService.GetBalancesResult = ec.GetBalances(New GlobalStaffingCrypto.ExchangeService.GetBalancesRequest _
                                                                                                With {.Exchange = ReqParams("cboExchange"),
                                                                                                      .ExchangeApi = New GlobalStaffingCrypto.ExchangeService.ExchangeApi With {.ApiKey = ReqParams("txtAPIkey"), .ApiSecret = secretkey},
                                                                                                      .Proxy = New GlobalStaffingCrypto.ExchangeService.ProxyAccount With {.RawData = proxy}
                                                                                                })


                res = Request.CreateResponse(Net.HttpStatusCode.OK)
                res.Content = New StringContent("True")
                Return res
            Catch ex As Exception
            End Try
        End If

        res = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
        res.Content = New StringContent("False")
        Return res
    End Function

    Public Enum eAuthenticateRequest
        System = 0
        Force = 1
        Skip = 2
    End Enum
    Public Shared Function IsAuthenticatedV2(Request As HttpRequestMessage, EventName As String, fiatAmount As Decimal, Title As String, Optional Password As eAuthenticateRequest = eAuthenticateRequest.System, Optional twoFA As eAuthenticateRequest = eAuthenticateRequest.System, Optional Pin As eAuthenticateRequest = eAuthenticateRequest.System, Optional SMS As eAuthenticateRequest = eAuthenticateRequest.System, Optional Email As eAuthenticateRequest = eAuthenticateRequest.System, Optional Questions As eAuthenticateRequest = eAuthenticateRequest.System) As HttpResponseMessage
        Dim statusResponse As HttpResponseMessage = Nothing
        If siteCommon.CustomerStatusCheck(Request, True, statusResponse) = False Then
            Return statusResponse
        End If

        Dim dangerScore As Integer = SessionBasket.CurrentVisitor.DangerMgr.DangerScore(True, fiatAmount, EventName)

        Dim U = SessionBasket.CurrentVisitor.User

        If Password = eAuthenticateRequest.System Then Password = eAuthenticateRequest.Skip
        If twoFA = eAuthenticateRequest.System Then twoFA = If(U.SecurityType = "2fa-pin" OrElse U.SecurityType = "2fa", eAuthenticateRequest.Force, eAuthenticateRequest.Skip)
        If Pin = eAuthenticateRequest.System Then Pin = If(U.SecurityType = "2fa-pin" OrElse U.SecurityType = "pin", eAuthenticateRequest.Force, eAuthenticateRequest.Skip)
        If SMS = eAuthenticateRequest.System Then SMS = eAuthenticateRequest.Skip
        If Email = eAuthenticateRequest.System Then Email = eAuthenticateRequest.Skip
        If Questions = eAuthenticateRequest.System Then Questions = eAuthenticateRequest.Skip


        If (Pin = eAuthenticateRequest.Force OrElse twoFA = eAuthenticateRequest.Force) AndAlso
                SMS = eAuthenticateRequest.Skip AndAlso
                Email = eAuthenticateRequest.Skip AndAlso
                Questions = eAuthenticateRequest.Skip AndAlso
                Password = eAuthenticateRequest.Skip Then

            If U.SecurityType = "none" Then
                Return Nothing
            End If
        End If

        Dim Params As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim errors As New List(Of DataItem)
        Dim renderNeeded As Boolean = False
        Dim verificationFlag As String = ""

        Dim eventID As Integer
        If String.IsNullOrEmpty(EventName) = False AndAlso Val(Params("hEventID")) = 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim DT As DataTable
            Dim pList = New List(Of SqlParameter)
            pList.Add(New SqlParameter("@createdBy", SessionBasket.CurrentVisitor.User.ID))
            pList.Add(New SqlParameter("@typeID", 12))
            pList.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            pList.Add(New SqlParameter("@userID", SessionBasket.CurrentVisitor.User.ID))
            pList.Add(New SqlParameter("@details", EventName))
            pList.Add(New SqlParameter("@flag", 1))
            pList.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            pList.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))
            DT = DB.ExecuteDT(CN, "spSaveEventLog", pList.ToArray)
            eventID = DT.Rows(0).Item("id")

            U.VerificationAttempts += 1
            SessionBasket.CurrentVisitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.CurrentVisitor
        ElseIf Val(Params("hEventID")) > 0 Then
            eventID = Val(Params("hEventID"))
        End If

        If Email = eAuthenticateRequest.Force Then
            verificationFlag = "email"
        End If
        If SMS = eAuthenticateRequest.Force Then
            verificationFlag &= "phone"
        End If

        If (twoFA = eAuthenticateRequest.Force AndAlso Params("txtCode") = "") OrElse
            (Pin = eAuthenticateRequest.Force AndAlso Params("txtPin") = "") OrElse
            (SMS = eAuthenticateRequest.Force AndAlso Params("txtSMS") = "") OrElse
            (Email = eAuthenticateRequest.Force AndAlso Params("txtEmail") = "") OrElse
            (Questions = eAuthenticateRequest.Force AndAlso Params("txtQ1") = "") OrElse
            (Password = eAuthenticateRequest.Force AndAlso Params("txtPass") = "") Then


            If verificationFlag <> "" Then
                siteKyc.VerifyStart(U.KYCid, verificationFlag)
            End If

            renderNeeded = True
        Else

            If Pin = eAuthenticateRequest.Force Then '"2fa-pin" 
                If U.Pin <> Params("txtPin") Then
                    errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "pinFailed")})
                End If
            End If

            If errors.Count = 0 AndAlso twoFA = eAuthenticateRequest.Force Then '"2fa-pin"
                errors.AddRange(SessionBasket.TwoFA(Params("txtCode")))
            End If

            If errors.Count = 0 AndAlso Password = eAuthenticateRequest.Force Then
                If U.Password = Params("txtPass") Then
                    errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "passFailed")})
                End If
            End If

            If errors.Count = 0 AndAlso Email = eAuthenticateRequest.Force Then
                Dim kyc = SessionBasket.KYC(U.KYCid)
                If kyc.EmailVerificationCode <> Params("txtEmail") OrElse kyc.VerificationDate.AddMinutes(5) < Now Then
                    errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "eamilFailed")})
                End If
            End If
            If errors.Count = 0 AndAlso SMS = eAuthenticateRequest.Force Then
                Dim kyc = SessionBasket.KYC(U.KYCid)
                If kyc.MobileVerificationCode <> Params("txtSMS") OrElse kyc.VerificationDate.AddMinutes(5) < Now Then
                    errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "mobileFailed")})
                End If
            End If

            If errors.Count = 0 AndAlso Questions = eAuthenticateRequest.Force Then
                If U.SecretQuestions(0).Value.ToLower.Trim <> Params("txtQ1").ToLower.Trim OrElse
                            U.SecretQuestions(1).Value.ToLower.Trim <> Params("txtQ2").ToLower.Trim OrElse
                            U.SecretQuestions(2).Value.ToLower.Trim <> Params("txtQ3").ToLower.Trim Then

                    errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "identityFailed")})
                End If
            End If

            If errors.Count = 0 Then
                If eventID > 0 Then
                    Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                    Dim pList = New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", eventID))
                    pList.Add(New SqlParameter("@flag", 0))
                    DB.ExecuteDT(CN, "spSaveEventLog", pList.ToArray)

                    U.VerificationAttempts -= 1
                    SessionBasket.CurrentVisitor.IsDirty = True
                    SessionBasket.Visitor = SessionBasket.CurrentVisitor
                End If

                Return Nothing
            Else
                If eventID > 0 Then
                    Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                    Dim pList = New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", eventID))
                    pList.Add(New SqlParameter("@flag", 2))
                    DB.ExecuteDT(CN, "spSaveEventLog", pList.ToArray)
                End If
            End If
        End If


        If renderNeeded Then
            Dim form As New StringBuilder

            Dim requested As String = ""
            If Password = eAuthenticateRequest.Force Then
                requested = LabelMgr.GetText(LabelMgr.eType.Label, "password")
            End If
            If Pin = eAuthenticateRequest.Force Then
                requested &= If(requested.Length > 0, ", ", "") & LabelMgr.GetText(LabelMgr.eType.Label, "PIN code")
            End If
            If twoFA = eAuthenticateRequest.Force Then
                requested &= If(requested.Length > 0, ", ", "") & LabelMgr.GetText(LabelMgr.eType.Label, "two-Factor authentication token")
            End If

            If Questions = eAuthenticateRequest.Force Then
                requested &= If(requested.Length > 0, ", ", "") & LabelMgr.GetText(LabelMgr.eType.Label, "security questions")
            End If
            If SMS = eAuthenticateRequest.Force Then
                requested &= If(requested.Length > 0, ", ", "") & LabelMgr.GetText(LabelMgr.eType.Label, "SMS Verification code")
            End If
            If Email = eAuthenticateRequest.Force Then
                requested &= If(requested.Length > 0, ", ", "") & LabelMgr.GetText(LabelMgr.eType.Label, "Email Verification code")
            End If


            If fiatAmount > 0 Then
                Title = "<h2>" & Title & "</h2><span class='s2fa_amcf db text-center mb-3'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Paying amount") & "<b class='db text-center'>" + FormatCurrency(fiatAmount) + "</b></span><p>" & LabelMgr.GetText(LabelMgr.eType.Label, "Please enter") & " " & requested & "</p>"
            Else
                Title = "<h2>" & Title & "</h2><p>" & LabelMgr.GetText(LabelMgr.eType.Label, "Please enter") & " " & requested & "</p>"
            End If

            Dim icon = "<img src='/ui/src/content/icons/app/2fa-icon.svg' class='payBill-confirm-icon' />"

            If Questions = eAuthenticateRequest.Force AndAlso (SMS = eAuthenticateRequest.Force OrElse Email = eAuthenticateRequest.Force) Then
                icon = ""
            ElseIf SMS = eAuthenticateRequest.Force OrElse Email = eAuthenticateRequest.Force Then
                icon = ""
            End If


            If Questions = eAuthenticateRequest.Force Then
                Dim Qs As List(Of DataItem) = U.SecretQuestions
                Dim output As New List(Of String)

                form.Append("<hr><div class='qFields mt-4 dt w100 mb-4'>
                    <label class='fs90 t-6 form-label'>" + SessionBasket.SecretQuestions(1).FirstOrDefault(Function(x) x.Key = Qs(0).ID).Value + "</label>
                    <input type='text' id='txtQ1' name='txtQ1' class='form-control AlignCenter border-round s__2 tiny req mb-3' autocomplete='off' placeholder='Answer 1' value='' style='margin-bottom:10px;' autocomplete='off'/>
                    <label class='fs90 t-6 form-label'>" + SessionBasket.SecretQuestions(2).FirstOrDefault(Function(x) x.Key = Qs(1).ID).Value + "</label>
                    <input type='text' id='txtQ2' name='txtQ2' class='form-control AlignCenter border-round s__2 tiny req mb-3' autocomplete='off' placeholder='Answer 2' value='' style='margin-bottom:10px;' autocomplete='off'/>
                    <label class='fs90 t-6 form-label'>" + SessionBasket.SecretQuestions(3).FirstOrDefault(Function(x) x.Key = Qs(2).ID).Value + "</label>
                    <input type='text' id='txtQ3' name='txtQ3' class='form-control AlignCenter border-round s__2 tiny req mb-3' autocomplete='off' placeholder='Answer 3' value='' style='margin-bottom:10px;' autocomplete='off'/>
                </div><hr class='mb-4 mt--1 p-r'>")
            End If

            If Password = eAuthenticateRequest.Force Then
                form.Append("<input type='password' id='txtPass' name='txtPass' class='form-control AlignCenter border-round s__2 s_fields' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "Password") & "' value='' autocomplete='off'/>")
            End If
            If Pin = eAuthenticateRequest.Force Then
                form.Append("<input type='password' pattern='[0 - 9] *' id='txtPin' name='txtPin' class='form-control AlignCenter border-round s__2 s_fields' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "Pin Code") & "' value='' autocomplete='off'/>")
            End If
            If Email = eAuthenticateRequest.Force Then
                form.Append("<input type='text' id='txtEmail' name='txtEmail' class='form-control AlignCenter border-round s__2 req s_fields' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "Email Code") & "' value='' autocomplete='off'/>")
            End If
            If SMS = eAuthenticateRequest.Force Then
                form.Append("<input type='text' id='txtSMS' name='txtSMS' class='form-control AlignCenter border-round s__2 req s_fields' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "SMS Code") & "' value='' autocomplete='off'/>")
            End If
            If twoFA = eAuthenticateRequest.Force Then
                form.Append("<input type='text' pattern='[0 - 9] *' id='txtCode' name='txtCode' class='form-control AlignCenter border-round s__2 req s_fields' autocomplete='off' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "Token") & "' value='' autocomplete='off'/>")
            End If


            If eventID > 0 Then
                form.Append("<input type='hidden' id='hEventID' name='hEventID' value='" & eventID & "'/>")
            End If

            errors.Add(New DataItem With {.ID = "validation", .Value = form.ToString, .Value2 = icon & Title})

            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            statusResponse = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            statusResponse.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")

            Return statusResponse
        ElseIf errors.Count > 0 Then
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            statusResponse = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            statusResponse.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")

            Return statusResponse
        Else
            Return Nothing
        End If
    End Function

    'Public Shared Function IsAuthenticated(Request As HttpRequestMessage) As HttpResponseMessage
    '    Dim statusResponse As HttpResponseMessage = Nothing
    '    If siteCommon.CustomerStatusCheck(Request, True, statusResponse) = False Then
    '        Return statusResponse
    '    End If

    '    If SessionBasket.CurrentVisitor.User.SecurityType = "none" Then
    '        Return Nothing
    '    End If

    '    Dim lastHash As DataItem = SessionBasket.LastAuthontication
    '    Dim errors As New List(Of DataItem)
    '    If lastHash Is Nothing OrElse lastHash.Value3 <> Web.HttpContext.Current.Request.Params("token") Then
    '        errors.Add(New DataItem With {.ID = "critical", .Value = "Validation required"})
    '    ElseIf lastHash IsNot Nothing AndAlso CDate(lastHash.Value).AddSeconds(30) < Now Then
    '        errors.Add(New DataItem With {.ID = "critical", .Value = "Validation expired"})
    '    End If

    '    If errors.Count = 0 Then
    '        Return Nothing
    '    Else
    '        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
    '        Dim js As New Script.Serialization.JavaScriptSerializer()
    '        res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
    '        Return res
    '    End If
    'End Function

    Public Shared Function AvailableFees(Request As HttpRequestMessage) As HttpResponseMessage
        Dim Params As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim fees As Decimal = Val(Params("fees"))
        Dim transactionAmount As Decimal = Val(Params("amount"))
        Dim fromAccountID As Integer = Val(Params("fromID"))
        Dim toAccountID As Integer = Val(Params("toID"))
        Dim profileID As Integer = Val(Params("hProfileID"))
        Dim output As Dictionary(Of String, String) = SessionBasket.CheckFeeFunds(SessionBasket.CurrentVisitor.ActiveCustomer, fees, transactionAmount, fromAccountID, toAccountID)

        Dim confirmation As String = ""
        If profileID > 0 Then
            Dim CN As SqlConnection = SessionBasket.CN
            Dim DT As DataTable
            Using CN
                DT = DB.ExecuteDT(CN, "spGetProfileSpent", New SqlParameter() {New SqlParameter("@profileID", profileID)})
            End Using

            If DT.Rows(0)("30Day") = 0 Then
                Dim P = SessionBasket.Profiles.Select("id = " & profileID)(0)
                confirmation = LabelMgr.GetText(LabelMgr.eType.Help, "sendConfirmation").Replace("XXX", FormatCurrency(transactionAmount)) & " " & P("name").ToString
            ElseIf DT.Rows(0)("max") * 1.5 < transactionAmount Then
                Dim P = SessionBasket.Profiles.Select("id = " & profileID)(0)
                confirmation = LabelMgr.GetText(LabelMgr.eType.Help, "sendConfirmation").Replace("XXX", FormatCurrency(transactionAmount)) & " " & P("name").ToString
            End If
        ElseIf toAccountID > 0 Then
            Dim W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.Type = eAccountType.StorageWallet AndAlso x.ID = toAccountID)
            If W IsNot Nothing Then
                If W.PrivateKeyID = "" Then
                    confirmation = LabelMgr.GetText(LabelMgr.eType.Help, "sendConfirmationRO").Replace("XXX", FormatCurrency(transactionAmount))
                End If
            End If
        End If
        output.Add("confirmMessage", confirmation)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Dim js As New Script.Serialization.JavaScriptSerializer()
        res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    'Public Shared Function TwoFactorAuthonticate(Request As HttpRequestMessage) As HttpResponseMessage
    '    Dim errors As New List(Of DataItem)
    '    Dim Params As NameValueCollection = Web.HttpContext.Current.Request.Params

    '    Dim last = SessionBasket.LastAuthontication

    '    If last IsNot Nothing AndAlso last.ID = Params("txtCode") Then
    '        errors.Add(New DataItem With {.ID = "critical", .Value = "Same code cannot be used twice"})
    '    End If

    '    If Params("type") = "pin" OrElse Params("type") = "2fa-pin" Then
    '        If SessionBasket.CurrentVisitor.User.Pin <> Params("txtPin") Then
    '            errors.Add(New DataItem With {.ID = "critical", .Value = "Pin Validation failed"})
    '        End If
    '    End If

    '    If errors.Count = 0 AndAlso (Params("type") = "2fa" OrElse Params("type") = "2fa-pin") Then
    '        errors.AddRange(SessionBasket.TwoFA(Params("txtCode")))
    '    End If

    '    If errors.Count > 0 AndAlso Params("type") <> "none" Then
    '        Dim js As New Script.Serialization.JavaScriptSerializer()
    '        js.RecursionLimit = 500

    '        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
    '        res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
    '        Return res
    '    Else
    '        SessionBasket.LastAuthontication = New DataItem() With {.ID = Params("txtCode"), .Value3 = Params("h"), .Value = Now, .Value2 = Params("type")}

    '        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
    '        Return res
    '    End If
    'End Function

    Public Shared Function CustomerStatusCheck(Request As HttpRequestMessage, Sensative As Boolean, ByRef OutputResponse As HttpResponseMessage) As Boolean
        Dim err As String = ""

        Dim Customer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

        If SessionBasket.SystemState <> Customer.eActiveStatus.Active AndAlso SessionBasket.CurrentVisitor.User.SuperUser = False Then
            err = "System is paused"
        ElseIf Customer Is Nothing OrElse Customer.ActiveStatus = Customer.eActiveStatus.Active _
            OrElse (Sensative = False AndAlso SessionBasket.CurrentVisitor.User.SuperUser) Then

            OutputResponse = Request.CreateResponse(Net.HttpStatusCode.OK)
            Return True
        ElseIf Customer IsNot Nothing Then
            err = "Account is in " & Customer.ActiveStatus.ToString & " state"
        End If

        Dim errors As New List(Of DataItem)
        errors.Add(New DataItem With {.ID = "critical", .Value = err})

        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500

        OutputResponse = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
        OutputResponse.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
        Return False
    End Function

    Public Shared Function GetDictionary(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim type As LabelMgr.eType = Val(ReqParams("type"))

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Dim js As New Script.Serialization.JavaScriptSerializer()
        If type = LabelMgr.eType.None Then
            Dim output As New Dictionary(Of String, Dictionary(Of String, String))
            output.Add(LabelMgr.eType.Label, LabelMgr.Dictionary("en", LabelMgr.eType.Label))
            output.Add(LabelMgr.eType.Help, LabelMgr.Dictionary("en", LabelMgr.eType.Help))
            output.Add(LabelMgr.eType.Err, LabelMgr.Dictionary("en", LabelMgr.eType.Err))

            res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
        Else
            res.Content = New StringContent(js.Serialize(LabelMgr.Dictionary("en", type)), Encoding.UTF8, "application/json")
        End If

        Return res
    End Function

End Class
