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
    End Sub


    Public Function SendSMS(MobileNumber As String, Text As String) As String
        Try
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

    Public Function SendEmail(ToAddress As String, Subject As String, Body As String, SecurityCode As String) As Boolean
        Try
            If String.IsNullOrEmpty(SecurityCode) = False Then
                Body &= "<p>Email Verification Code:" & SecurityCode & "</p>"
            End If

            Dim Email As System.Net.Mail.MailMessage
            Email = New System.Net.Mail.MailMessage(Me.emailAddress, ToAddress)
            Email.Subject = Subject
            Email.IsBodyHtml = True
            Email.Body = Body
            Email.From = New Net.Mail.MailAddress(Me.emailAddress)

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
End Class
