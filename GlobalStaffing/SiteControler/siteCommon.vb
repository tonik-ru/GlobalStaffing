Imports System.Drawing
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Web.Hosting
Imports QRCoder
Imports Twilio
Imports Twilio.Rest.Api.V2010.Account

Public Class siteCommon
    Public Shared feeInfo As String = "<span data-tooltip='Estimated fee may fluctuate and is based on current market conditions.'><svg class='icon-help-circled svg-16 muted  p-r mt--1 db'><use xlink:href='/content/icons/icons.svg#icon-help-circled'></use></svg></span>"

    Public Shared Function AvailableBalance(Request As HttpRequestMessage) As HttpResponseMessage
        'Dim total As Decimal = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Sum(Function(W) SessionBasket.AvailableFunds(W.Address, W.CoinCode))
        Dim available As Decimal = SessionBasket.AvailableFunds

        Dim output As String
        'If total <> available Then
        'output = "<a data-amount=""" & available & """ class='hdr_funds' href='/Transactions'>" & FormatCurrency(available) & "</a>&nbsp;&nbsp;<span class='hdr_ttlcsh'>(" & FormatCurrency(total) & ")"
        'Else
        output = "<a data-amount=""" & available & """ class='hdr_funds' href='/Transactions'>" & FormatCurrency(available) & "</a>"
        'End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(output)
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
        Try
            address = GlobalStaffingCrypto.Eth.GetWalletAddress(key)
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


    Public Shared Function IsAuthenticated(Request As HttpRequestMessage) As HttpResponseMessage
        Dim statusResponse As HttpResponseMessage = Nothing
        If siteCommon.CustomerStatusCheck(Request, True, statusResponse) = False Then
            Return statusResponse
        End If

        If SessionBasket.CurrentVisitor.User.SecurityType = "none" Then
            Return Nothing
        End If

        Dim lastHash As DataItem = SessionBasket.LastAuthontication
        Dim errors As New List(Of DataItem)
        If lastHash Is Nothing OrElse lastHash.ID <> Web.HttpContext.Current.Request.Params("token") Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Validation required"})
        ElseIf lastHash IsNot Nothing AndAlso CDate(lastHash.Value).AddSeconds(30) < Now Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Validation expired"})
        End If

        If errors.Count = 0 Then
            Return Nothing
        Else
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            Dim js As New Script.Serialization.JavaScriptSerializer()
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If
    End Function

    Public Shared Function AvailableFees(Request As HttpRequestMessage) As HttpResponseMessage
        Dim Params As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim fees As Decimal = Val(Params("fees"))
        Dim transactionAmount As Decimal = Val(Params("amount"))
        Dim output As Dictionary(Of String, String) = SessionBasket.CheckFeeFunds(SessionBasket.CurrentVisitor.ActiveCustomer, fees, transactionAmount)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Dim js As New Script.Serialization.JavaScriptSerializer()
        res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function TwoFactorAuthonticate(Request As HttpRequestMessage) As HttpResponseMessage
        Dim errors As New List(Of DataItem)
        Dim Params As NameValueCollection = Web.HttpContext.Current.Request.Params

        If Params("type") = "pin" OrElse Params("type") = "2fa-pin" Then
            If SessionBasket.CurrentVisitor.User.Pin <> Params("txtPin") Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Pin Validation failed"})
            End If
        End If

        If Params("type") = "2fa" OrElse Params("type") = "2fa-pin" Then
            errors.AddRange(SessionBasket.TwoFA(SessionBasket.CurrentVisitor.User, Params("txtCode")))
        End If

        If errors.Count > 0 AndAlso Params("type") <> "none" Then
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        Else
            SessionBasket.LastAuthontication = New DataItem() With {.ID = Params("h"), .Value = Now, .Value2 = Params("type")}

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            Return res
        End If
    End Function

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


    Public Shared Function SendSMS(MobileNumber As String, Text As String) As String
        Try
            Dim accountSid = "AC82416426413e621bc89a9e09803767c5"
            Dim authToken = "b4131cb1d6039780a674e7ad01de679f"
            Dim sourcePhone = "+16466920040"
            Dim destinationPhone = MobileNumber

            TwilioClient.Init(accountSid, authToken)

            Dim sms = MessageResource.Create(
                body:=Text,
                from:=New Twilio.Types.PhoneNumber(sourcePhone),
                to:=New Twilio.Types.PhoneNumber(destinationPhone)
            )

            Return sms.Sid
        Catch ex As Exception
            IO.File.AppendAllText("c:\log\notificationError.txt", Now & " Error sending SMS: toPhone: " & MobileNumber & " Text: " & Text & vbCrLf & ex.ToString & vbCrLf)
            Return ""
        End Try
    End Function

    Public Shared Function SendEmail(ToAddress As String, Subject As String, Body As String, SecurityCode As String) As Boolean
        Try
            If String.IsNullOrEmpty(SecurityCode) = False Then
                Body &= "<p>Email Verification Code:" & SecurityCode & "</p>"
            End If

            Dim Email As System.Net.Mail.MailMessage
            Email = New System.Net.Mail.MailMessage("noreply@chimpion.io", ToAddress)
            Email.Subject = Subject
            Email.IsBodyHtml = True
            Email.Body = Body
            Email.From = New Net.Mail.MailAddress("noreply@chimpion.io")

            Dim mailClient As New System.Net.Mail.SmtpClient()
            Dim basicAuthenticationInfo As System.Net.NetworkCredential = New System.Net.NetworkCredential("noreply@chimpion.io", "Sce!123Nks!")
            mailClient.Host = "mail.chimpion.io"
            mailClient.Port = 587
            mailClient.UseDefaultCredentials = False
            mailClient.Credentials = basicAuthenticationInfo
            mailClient.DeliveryMethod = Net.Mail.SmtpDeliveryMethod.Network

            mailClient.Send(Email)

            Return True
        Catch ex As Exception
            IO.File.AppendAllText("c:\log\notificationError.txt", Now & " Error sending email: toAdresss: " & ToAddress & " Subject: " & Subject & " Body: " & Body & vbCrLf & ex.ToString & vbCrLf)
            Return False
        End Try
    End Function

    Public Shared Function SendPaymentNotification(Destination As String, Amount As String) As Boolean
        Dim Theme As Theme = SessionBasket.CurrentTheme("")
        Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(SessionBasket.CurrentVisitor.IPAddress)

        Dim rawEmails As String = SessionBasket.EmailNotifications(SessionBasket.CurrentVisitor.ActiveCustomer.ID, eNotificationType.Payment)
        If rawEmails <> "" Then
            Dim subject As String = "Payment was issued from " & Theme.Name & " account"
            Dim body As String = "<h4>Payment in amount of " & Amount & " was issued</h4>
                            <ul>
                                <li><b>Destination:</b> " & Destination & "</li>
                                <li><b>Location:</b> " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated)</li>
                                <li><b>IP address:</b> " & SessionBasket.CurrentVisitor.IPAddress & "</li>
                            </ul>
                            <p>If you don't recognize this activity, we recommend that you <a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>change your password</a> immediately to secure your account.</p>
                            <br>
                            <p>
                            </p><center>
                                <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                </center>
                            <p></p>"

            For Each email As String In Split(rawEmails, ",")
                HostingEnvironment.QueueBackgroundWorkItem(Function() SendEmail(email, subject, body, ""))
            Next
        End If

        Dim rawPhones As String = SessionBasket.SMSNotifications(SessionBasket.CurrentVisitor.ActiveCustomer.ID, eNotificationType.Payment)
        If rawPhones <> "" Then
            Dim text As String = "Payment was issued from " & Theme.Name & " account to " & Destination & ". Amount: " & Amount & ". Location: " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated). IP: " & SessionBasket.CurrentVisitor.IPAddress
            For Each phone In Split(rawPhones, ",")
                HostingEnvironment.QueueBackgroundWorkItem(Function() SendSMS(phone, text))
            Next
        End If

        Return True
    End Function
End Class
