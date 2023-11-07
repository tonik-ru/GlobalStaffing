Imports Twilio
Imports Twilio.Rest.Api.V2010.Account

<Serializable>
Public Class Theme
    Public Property ID As Integer
    Public Property Name As String
    Public Property URL As String
    Public Property smsAccount As String
    Public Property smsToken As String
    Public Property smsPhone As String
    Public Property emailServer As String
    Public Property emailAddress As String
    Public Property emailUsername As String
    Public Property emailPassword As String

    Public Property ProfitShareCustomerID As Integer
    Public Property ProfitShareFriendAmount As Decimal

    Public Property masterWyreApiKey As String
    Public Property masterWyreApiSecret As String
    Public Property masterCustomerID As Integer
    Public Property ethReplenishAddress As String
    Public Property ethReplenishKeyID As String
    Public Property ethReplenishKey As String
    Public Property ethReplenishProfileId As Integer
    Public Property ethReplenishAddressReserve As String
    Public Property ethReplenishKeyIDReserve As String
    Public Property ethReplenishKeyReserve As String
    Public Property ethInterReplenishAddress As String
    Public Property ethInterReplenishKeyID As String
    Public Property ethInterReplenishKey As String
    Public Property ethInterReplenishProfileId As Integer
    Public Property trxReplenishAddress As String
    Public Property trxReplenishKeyID As String
    Public Property trxReplenishKey As String
    Public Property trxReplenishProfileId As Integer
    Public Property ethRefundReplenishAddress As String
    Public Property ethRefundReplenishKeyID As String
    Public Property ethRefundReplenishKey As String
    Public Property cloudFlareEmail As String
    Public Property cloudFlareAPI As String
    Public Property cloudFlareAccountID As String
    Public Property recaptchaServer As String
    Public Property recaptchaClient As String
    Public Property spritzIntegrationKey As String
    Public Property spritzApiKey As String

    Public Property masterReserveID As Integer
    Public Property masterDefiReserveID As Integer
    Public Property masterServiceWallet As String
    Public Property masterFeeServiceWallet As String

    Public Property Terms As String
    Public Property Privacy As String

    Public Property Settings As Dictionary(Of String, String)

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        ID = R("id")
        Name = R("name").ToString
        URL = R("url").ToString.ToLower
        smsAccount = R("smsAccount").ToString
        smsToken = R("smsToken").ToString
        smsPhone = R("smsPhone").ToString
        emailServer = R("emailServer").ToString
        emailAddress = R("emailAddress").ToString
        emailUsername = R("emailUsername").ToString
        emailPassword = R("emailPassword").ToString

        ProfitShareCustomerID = Val(R("ProfitShareCustomerID").ToString)
        ProfitShareFriendAmount = Val(R("ProfitShareFriendAmount").ToString)

        cloudFlareEmail = R("cloudFlareEmail").ToString
        cloudFlareAPI = R("cloudFlareAPI").ToString
        cloudFlareAccountID = R("cloudFlareAccountID").ToString
        recaptchaClient = R("recaptchaClient").ToString
        recaptchaServer = R("recaptchaServer").ToString

        masterWyreApiKey = R("masterWyreApiKey").ToString
        masterWyreApiSecret = R("masterWyreApiSecret").ToString
        masterCustomerID = Val(R("masterCustomerID").ToString)

        masterServiceWallet = R("serviceWallet").ToString
        masterFeeServiceWallet = R("feeServiceWallet").ToString
        masterReserveID = Val(R("reserveID").ToString)
        masterDefiReserveID = Val(R("defiReserveID").ToString)

        ethReplenishAddress = R("ethReplenishAddress").ToString
        ethReplenishKeyID = R("ethReplenishKeyId").ToString
        If ethReplenishKeyID <> "" Then ethReplenishKey = Common.GetVaultStringAsync(ethReplenishKeyID).GetAwaiter().GetResult()
        ethReplenishAddressReserve = R("ethReplenishAddressReserve").ToString
        ethReplenishKeyIDReserve = R("ethReplenishKeyIDReserve").ToString
        If ethReplenishKeyIDReserve <> "" Then ethReplenishKeyReserve = Common.GetVaultStringAsync(ethReplenishKeyIDReserve).GetAwaiter().GetResult()
        ethReplenishProfileId = Val(R("ethReplenishProfileId").ToString)

        ethInterReplenishAddress = R("ethInterReplenishAddress").ToString
        ethInterReplenishKeyID = R("ethInterReplenishKeyId").ToString
        If ethInterReplenishKeyID <> "" Then ethInterReplenishKey = Common.GetVaultStringAsync(ethInterReplenishKeyID).GetAwaiter().GetResult()
        ethInterReplenishProfileId = Val(R("ethInterReplenishProfileId").ToString)
        trxReplenishAddress = R("trxReplenishAddress").ToString
        trxReplenishKeyID = R("trxReplenishKeyId").ToString
        If trxReplenishKeyID <> "" Then trxReplenishKey = Common.GetVaultStringAsync(trxReplenishKeyID).GetAwaiter().GetResult()
        trxReplenishProfileId = Val(R("trxReplenishProfileId").ToString)
        ethRefundReplenishAddress = R("ethRefundReplenishAddress").ToString
        ethRefundReplenishKey = R("ethRefundReplenishKeyId").ToString
        If ethRefundReplenishKey <> "" Then ethRefundReplenishKey = Common.GetVaultStringAsync(ethRefundReplenishKey).GetAwaiter().GetResult()

        Dim temp As New StringBuilder
        If WriteCompressedFile("text/css", "terms.htm", temp) Then
            Terms = temp.ToString
        Else
            Terms = "not available"
        End If

        temp = New StringBuilder
        If WriteCompressedFile("text/css", "privacy.htm", temp) Then
            Privacy = temp.ToString
        Else
            Privacy = "not available"
        End If

        Dim themePath = Me.ThemePath


        Dim settingsFile = themePath & "/header.txt"
        If IO.File.Exists(settingsFile) Then
            If Settings Is Nothing Then
                Settings = New Dictionary(Of String, String)
            End If
            Settings.Add("header", IO.File.ReadAllText(settingsFile))
        End If
        settingsFile = themePath & "/footer.txt"
        If IO.File.Exists(settingsFile) Then
            If Settings Is Nothing Then
                Settings = New Dictionary(Of String, String)
            End If
            Settings.Add("footer", IO.File.ReadAllText(settingsFile))
        End If

    End Sub
    Public Function SettingValue(Key As String) As String
        If Settings Is Nothing Then
            Return ""
        Else
            Dim out As String = ""
            Settings.TryGetValue(Key, out)

            Return out
        End If
    End Function

    Public Function ThemePath() As String
        If Web.HttpContext.Current IsNot Nothing Then
            ThemePath = HttpContext.Current.Server.MapPath("ui/assets/contentTheme/" & Me.ID)
        Else
            ThemePath = ConfigurationManager.AppSettings.Item("websitePath") & "ui/assets/contentTheme/" & Me.ID
        End If
    End Function

    Public Function SendSMS(MobileNumber As String, Text As String) As String
        Try
            If MobileNumber.Trim = "" Then
                Return ""
            End If

            If Me.smsPhone = "" Then
                Return ""
            End If

            Dim accountSid = Me.smsAccount ' "AC82416426413e621bc89a9e09803767c5"
            Dim authToken = Me.smsToken ' "b4131cb1d6039780a674e7ad01de679f"
            Dim sourcePhone = Me.smsPhone '"+16466920040"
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

    Public Function SendEmail(ToAddress As String, Subject As String, Body As String, SecurityCode As String, Optional attachments As String() = Nothing) As Boolean
        Try
            If ToAddress.Trim = "" Then
                Return False
            End If

            If emailServer = "" Then
                Return False
            End If

            If String.IsNullOrEmpty(SecurityCode) = False Then
                Body &= "<p>Email Verification Code:" & SecurityCode & "</p>"
            End If

            Dim Email As System.Net.Mail.MailMessage
            Email = New System.Net.Mail.MailMessage(Me.emailAddress, ToAddress)
            Email.Subject = Subject
            Email.IsBodyHtml = True
            Email.Body = Body
            Email.From = New Net.Mail.MailAddress(Me.emailAddress)
            If attachments IsNot Nothing Then
                For Each attachment As String In attachments
                    If String.IsNullOrEmpty(attachment) Then Continue For
                    Dim a = New System.Net.Mail.Attachment(attachment)
                    Email.Attachments.Add(a)
                Next
            End If
            Dim mailClient As New System.Net.Mail.SmtpClient()
            Dim basicAuthenticationInfo As System.Net.NetworkCredential = New System.Net.NetworkCredential(Me.emailUsername, Me.emailPassword)
            mailClient.Host = Me.emailServer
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

    Public Function SendAdminAlert(Subject As String, Body As String) As Boolean
        Dim smtp As New System.Net.Mail.SmtpClient()
        Dim msg As New System.Net.Mail.MailMessage()
        Try
            Dim sendTo As String = System.Configuration.ConfigurationManager.AppSettings("adminAlertEmail")
            If String.IsNullOrEmpty(sendTo) Then
                sendTo = "nick@shoppingcartelite.com"
            End If
            msg.To.Add(sendTo)
            msg.Subject = Subject
            msg.SubjectEncoding = System.Text.Encoding.UTF8
            msg.Body = Body
            'msg.BodyEncoding = System.Text.Encoding.UTF8

            smtp.Send(msg)
            Return True
        Catch ex As Exception
            ex.ToString()
            Return False
        End Try
    End Function

    Public Function WriteCompressedFile(type As String, ByVal fileName As String, output As StringBuilder) As Boolean

        Try
            Dim parts As String() = Split(fileName, "~")
            Dim filePath = Me.ThemePath & "/" & fileName.Replace("~", "/")
            If Not IO.File.Exists(filePath) Then Return False

            Using reader As IO.StreamReader = New IO.StreamReader(filePath)
                If type = ContentTypes.Css Then ' AndAlso fileName.Contains("_min") = False Then
                    output.Append(StripWhitespace(reader.ReadToEnd, parts(0), If(fileName.Contains("~"), parts(1), "")) & vbCrLf)
                ElseIf type = ContentTypes.Js Then
                    Dim minifier = New Microsoft.Ajax.Utilities.Minifier
                    Dim s As New Microsoft.Ajax.Utilities.CodeSettings
                    s.MinifyCode = True
                    s.TermSemicolons = True
                    Dim js As String = reader.ReadToEnd
                    output.Append(minifier.MinifyJavaScript(js, s))
                Else
                    output.Append(reader.ReadToEnd)
                End If
            End Using

            Return True
        Catch ex As Exception
            Return False
        End Try

    End Function


    Private Function StripWhitespace(body As String, folder As String, file As String) As String
        body = Regex.Replace(body, "[a-zA-Z]+#", "#")
        body = Regex.Replace(body, "[\n\r]+\s*", String.Empty)
        body = Regex.Replace(body, "\s+", " ")
        body = Regex.Replace(body, "\s?([:,;{}])\s?", "$1")
        body = body.Replace(";}", "}")
        body = Regex.Replace(body, "([\s:]0)(px|pt|%|em)", "$1")

        ' Remove comments from CSS
        body = Regex.Replace(body, "/\*[\d\D]*?\*/", String.Empty)

        body = body.Replace("  ", String.Empty)
        body = body.Replace(Environment.NewLine, String.Empty)
        body = body.Replace(vbTab, String.Empty)

        If file.EndsWith("user2.css") Then
            'skip url with http, ", '
            body = Regex.Replace(body, "url\(((?!http)(?!\/)(?!\"")(?!\'))", "url(/portals/" & folder & "/$1")
        End If
        body = Regex.Replace(body, "url\(([hbfsg]\-)", "url(/portals/" & folder & "/$1")


        Return body

    End Function

    Public Class ContentTypes
        Public Const Css As String = "text/css"
        Public Const Js As String = "application/x-javascript"
        Public Const Err As String = "text/plain"
    End Class
End Class
