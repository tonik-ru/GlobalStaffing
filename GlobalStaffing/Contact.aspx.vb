Public Class Contact
    Inherits GlobalStaffing.PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

    End Sub

    Private Sub butMessage_Click(sender As Object, e As EventArgs) Handles butMessage.Click
        If Request.Form("txtEmail") <> "" Then
            Exit Sub
        End If

        Dim txtFrom As String = Request.Form("txtFrom")
        If txtName.Text.Trim = "" OrElse txtFrom.Trim = "" OrElse txtMessage.Text.Trim = "" OrElse Common.isValidEmailPattern(txtFrom) = False Then
            Master.ShowError("Required fields are missing")
            Exit Sub
        End If

        Try
            Dim Email As System.Net.Mail.MailMessage
            Email = New System.Net.Mail.MailMessage("noreply@shoppingcartelite.com", "nick@shoppingcartelite.com")
            Email.CC.Add(New Net.Mail.MailAddress("r0cket.null@gmail.com"))
            Email.Subject = "Global Staffing Message"
            Email.IsBodyHtml = True
            Email.Body = "<p>Message From " & txtName.Text & " " & txtFrom & "</p>" & txtMessage.Text
            Email.From = New Net.Mail.MailAddress("noreply@shoppingcartelite.com")

            Dim mailClient As New System.Net.Mail.SmtpClient()
            Dim basicAuthenticationInfo As System.Net.NetworkCredential = New System.Net.NetworkCredential("noreply@shoppingcartelite.com", "FGer34!")
            mailClient.Host = "mail.shoppingcartelite.com"
            mailClient.Port = 587
            mailClient.UseDefaultCredentials = False
            mailClient.Credentials = basicAuthenticationInfo
            mailClient.DeliveryMethod = Net.Mail.SmtpDeliveryMethod.Network

            mailClient.Send(Email)

            Master.ShowInfo("Message was sent successfully")
        Catch ex2 As Exception
            Master.ShowError("Message Not Sent - " & ex2.Message)
        End Try
    End Sub
End Class