Public Class Logger
    Public Shared Property LogPath As String

    Private Shared ReadOnly Rdm As Random = New Random()

    Shared Sub New()
        LogPath = "c:\Log\GlobalStaffingService.log"
    End Sub

    Public Shared Sub Log(where As String, e As Exception)
        Dim id As String = newID()
        Log(where, e.ToString(), id)
        If e.Message.IndexOf("timeout", StringComparison.InvariantCultureIgnoreCase) < 0 Then
            SendEmailNotification(id, e.Message)
        End If
    End Sub

    Private Shared Sub SendEmailNotification(id As String, message As String)
        Try
            Dim smtp As New System.Net.Mail.SmtpClient()
            Dim msg As New System.Net.Mail.MailMessage()
            Dim sendTo As String = System.Configuration.ConfigurationManager.AppSettings("notificationEmail")
            If String.IsNullOrEmpty(sendTo) Then
                sendTo = "nick@shoppingcartelite.com"
            End If
            msg.To.Add(sendTo)
            msg.Subject = "Global Staffing notification " + id
            msg.SubjectEncoding = System.Text.Encoding.UTF8
            msg.Body = id + " " + message
            'msg.BodyEncoding = System.Text.Encoding.UTF8
            smtp.Send(msg)
        Catch ex As Exception
        End Try
    End Sub

    Public Shared Sub Log(where As String, err As String, Optional id As String = Nothing)
        Try
            Dim sendEmail As Boolean = False
            If String.IsNullOrEmpty(id) Then
                id = newID()
                sendEmail = True
            End If
            WriteLog(Environment.NewLine + "-----" + id + Environment.NewLine + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + where + " - " + err + Environment.NewLine)
            If sendEmail AndAlso err.IndexOf("timeout", StringComparison.InvariantCultureIgnoreCase) < 0 Then
                SendEmailNotification(id, err)
            End If
        Catch
        End Try
    End Sub

    Private Shared Sub WriteLog(rec As String)
        IO.File.AppendAllText(LogPath, rec)
    End Sub

    Private Const AllowChars As String = "0123456789abcdefghijklmnopqrstuvwxyz"

    Public Shared Function newID() As String
        Dim result As String = ""
        Dim allowChrs() As Char = AllowChars.ToCharArray()
        SyncLock Rdm
            Dim curLength = 4 'Rdm.Next(MinPassLength, MaxPassLength)
            Dim allLength = allowChrs.Length
            For i As Integer = 0 To curLength - 1
                result += allowChrs(Rdm.Next(0, allLength))
            Next
        End SyncLock
        Return result
    End Function

End Class
