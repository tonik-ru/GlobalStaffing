Imports System.Configuration
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffingCrypto.Core

Public Class Logger
    Implements GlobalStaffing.ILogger
    Public Shared Property LogPath As String

    Private Shared ReadOnly Rdm As Random = New Random()
    Public Prefix As String
    Public Shared ServerTag As String
    Private _msgService As MessagesService

    Private Shared errorCache As DataTable
    Private Shared lock As New Object
    Private Shared isDebugMode As Boolean = False
    Public CopyToTelegram As Boolean = True

    Shared Sub New()
        LogPath = "c:\Log\"
        ServerTag = ConfigurationManager.AppSettings.Item("LogServerTag")
        If String.IsNullOrEmpty(ServerTag) Then
            ServerTag = "not set"
        End If

        errorCache = New DataTable With {.TableName = "ErrorCache"}
        errorCache.Columns.AddRange({New DataColumn("loc", GetType(String)), New DataColumn("msg", GetType(String)), New DataColumn("dt", GetType(Date))})

        isDebugMode = Reflection.Assembly.GetEntryAssembly().GetName().Name.ToLower().Contains("tester")
    End Sub

    Public Sub New()
        _msgService = ServiceFactory.GetMessagesService()
        Prefix = "GlobalStaffingService"
        clearLogFiles()
    End Sub

    Public Sub Log(where As String, text As String, Optional skipTelegram As Boolean = False)
        Log(where, New Exception(text), skipTelegram)
    End Sub
    Public Sub Log(where As String, e As Exception, Optional skipTelegram As Boolean = False)
        If TypeOf e Is WalletLockedException OrElse
            TypeOf e Is GlobalStaffingCrypto.ChainAccessorNotFoundException Then Return
        Dim id As String = newID()
        Log(where, e.ToString(), id, True, skipTelegram)
        If skipTelegram Then Return
        If e.Message.IndexOf("timeout", StringComparison.InvariantCultureIgnoreCase) < 0 AndAlso
            e.Message.IndexOf("channel timed out", StringComparison.InvariantCultureIgnoreCase) < 0 AndAlso
            e.Message.IndexOf("VaultWCF.svc is unavailable", StringComparison.InvariantCultureIgnoreCase) < 0 AndAlso
            e.Message.IndexOf("There was no endpoint listening at https:", StringComparison.InvariantCultureIgnoreCase) < 0 AndAlso
            e.Message.IndexOf("HTTP request to https://www.scevault.com/VaultWCF.svc", StringComparison.InvariantCultureIgnoreCase) < 0 AndAlso
            e.Message.IndexOf("ServerTooBusyException: Server 'https://www.scevault.com/VaultWCF.svc", StringComparison.InvariantCultureIgnoreCase) < 0 AndAlso
            e.Message.IndexOf("An unsecured or incorrectly secured fault", StringComparison.InvariantCultureIgnoreCase) < 0 AndAlso
            e.Message.IndexOf("Account already has pending tasks", StringComparison.InvariantCultureIgnoreCase) < 0 Then

            Dim msg As String = e.Message 'e.ToString()
            Dim ex = e
            While ex.InnerException IsNot Nothing
                If ex.InnerException.Message.StartsWith("Need to replenish eth for replenishment source") Then
                    msg = ex.InnerException.Message
                End If
                ex = ex.InnerException
            End While
            msg = Text.RegularExpressions.Regex.Replace(msg, "\[[\d\.,\s]+\]", "[***]")
            If msg.Contains("SqlException: Execution Timeout Expired") Then
                msg = "SqlException: Execution Timeout Expired"
            ElseIf msg.Contains("The timeout period elapsed prior") Then
                msg = "SqlException: The timeout period elapsed"
            ElseIf e.ToString().Contains("The underlying connection was closed") Then
                msg = "The underlying connection was closed"
            ElseIf e.ToString().Contains("No connection could be made because the target machine") Then
                msg = "No connection could be made because the target machine"
            ElseIf e.ToString().Contains("establishing a connection to SQL Server") Then
                msg = "SQL Server not available"
            ElseIf e.ToString().Contains("Unable to connect to the remote server") Then
                msg = "Unable to connect to the remote server"
            ElseIf e.ToString().Contains("(429) Too Many Requests") Then
                msg = "(429) Too Many Requests"
            ElseIf e.ToString().Contains("(503) Server Unavailable") Then
                msg = "(503) Server Unavailable"
            ElseIf e.ToString.Contains(" incoming transaction skipped - ") Then
                msg = "incoming transaction skipped"
            ElseIf e.ToString.Contains("(500) Internal Server Error") Then
                msg = "(500) Internal Server Error"
            ElseIf e.ToString.Contains("Unable to open a handle to the local StateServer service") Then
                msg = "SOSS Connetion error"
            End If
            SyncLock lock
                'Dim rows = errorCache.Select($"loc='{where.Replace("'", "''")}' and msg='{msg.Replace("'", "''")}'")
                Dim rows = errorCache.Select($"msg='{msg.Replace("'", "''")}'")
                If rows.Count = 0 OrElse GlobalStaffing.Common.ConvertDate(rows(0)("dt")).AddHours(12) <= Now Then
                    If rows.Count > 0 Then
                        For Each R In rows
                            errorCache.Rows.Remove(R)
                        Next
                    End If
                    errorCache.Rows.Add(where, msg, Now)

                    'if we didn't have this error in cache, force sending
                    Dim skipDateCheck = rows.Count() = 0

                    If e.InnerException Is Nothing Then
                        SendEmailNotification(id, e.Message, skipDateCheck)
                    Else
                        SendEmailNotification(id, e.Message & " - " & Left(e.InnerException.Message, 150), skipDateCheck)
                    End If
                End If

            End SyncLock
        End If
    End Sub

    Public Shared LastNotification As DateTime = DateTime.MinValue

    Public Sub SendEmailNotification(id As String, message As String, Optional skipDateCheck As Boolean = False)
        Task.Run(Async Sub() Await SendEmailNotificationAsync(id, message, skipDateCheck).ConfigureAwait(False))
    End Sub

    Protected Async Function DispatchToTelegram(message As String) As Task(Of Boolean)
        If Not CopyToTelegram Then Return True
        If isDebugMode Then Return True
        Dim text = $"Server: {ServerTag}
Log: {Prefix}
Tag: {message}"

        Try
            Dim dst = If(message.Contains("SqlError"), eTelegramDestination.BbaAlertsSql, eTelegramDestination.BbaAlerts)
            text = text.Substring(0, Math.Min(text.Length, 1024))
            _msgService.EnqueueMessage(dst, text)
        Catch ex As Exception
            If LastNotification.AddSeconds(60) < Now Then
                Return False
            End If
        Finally
            LastNotification = Now
        End Try

        Return True
    End Function

    Public Async Function SendEmailNotificationAsync(id As String, message As String, Optional skipDateCheck As Boolean = False) As Task
        If LastNotification.AddSeconds(30) > Now AndAlso Not skipDateCheck Then
            Return
        End If

        If String.IsNullOrEmpty(id) = False Then
            message = id & vbCrLf & message
        End If

        Dim sendEmail = Not Await DispatchToTelegram(message)

        If sendEmail Then
            Dim smtp As New System.Net.Mail.SmtpClient()
            Dim msg As New System.Net.Mail.MailMessage()
            Try
                Dim sendTo As String = System.Configuration.ConfigurationManager.AppSettings("notificationEmail")
                If String.IsNullOrEmpty(sendTo) Then
                    sendTo = "nick@shoppingcartelite.com"
                End If
                msg.To.Add(sendTo)
                msg.Subject = "Global Staffing notification " + id
                msg.SubjectEncoding = System.Text.Encoding.UTF8
                msg.Body = id + " " + message
                'msg.BodyEncoding = System.Text.Encoding.UTF8
                Await syncQueue.WaitAsync().ConfigureAwait(False)
                Try
                    msgQueue.Enqueue(msg)
                Finally
                    syncQueue.Release()
                End Try
                Task.Run(Async Sub() Await Sender().ConfigureAwait(False))
            Catch ex As Exception
                ex.ToString()
            End Try
        End If
    End Function

    Private Shared syncQueue As New Threading.SemaphoreSlim(1, 1)
    Private Shared syncSender As New Threading.SemaphoreSlim(1, 1)

    Public Async Function Sender() As Task
        Await syncSender.WaitAsync().ConfigureAwait(False)
        Try
            Dim smtp As New System.Net.Mail.SmtpClient()
            While msgQueue.Count > 0
                Dim msg As System.Net.Mail.MailMessage
                Await syncQueue.WaitAsync().ConfigureAwait(False)
                Try
                    msg = msgQueue.Dequeue()
                Finally
                    syncQueue.Release()
                End Try
                Await smtp.SendMailAsync(msg).ConfigureAwait(False)
            End While

        Catch ex As Exception
        Finally
            syncSender.Release()
        End Try
    End Function

    Private Shared msgQueue As New Queue(Of System.Net.Mail.MailMessage)

    Public Sub Log(where As String, err As String, id As String, isError As Boolean, Optional skipTelegram As Boolean = False)
        Try
            Dim sendEmail As Boolean = False
            If String.IsNullOrEmpty(id) Then
                id = newID()
                sendEmail = True
            End If
            WriteLog(Environment.NewLine + "-----" + id + Environment.NewLine + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + where + " - " + err + Environment.NewLine, isError)
            If Not skipTelegram AndAlso sendEmail AndAlso err.IndexOf("timeout", StringComparison.InvariantCultureIgnoreCase) < 0 Then
                SendEmailNotification(id, err)
            End If
        Catch
        End Try
    End Sub

    Public Sub Info(where As String, err As String, Optional skipTelegram As Boolean = False) Implements ILogger.Info
        Log(where, err, newID(), False, skipTelegram)
    End Sub

    Public Sub Info(where As String, err As String, id As String, Optional skipTelegram As Boolean = False) Implements ILogger.Info
        Log(where, err, id, False, skipTelegram)
    End Sub

    Private Shared fileLock As New Object
    Private Sub WriteLog(rec As String, isError As Boolean)
        Dim filepath As String = LogPath & Prefix & If(isError, "-err", "-info") & "-" & Now.ToString("yyyy-MM-dd") & ".log"

        SyncLock fileLock
            IO.File.AppendAllText(filepath, rec)
        End SyncLock
    End Sub

    Private Const AllowChars As String = "0123456789abcdefghijklmnopqrstuvwxyz"

    Public Function newID() As String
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

    Public Sub clearLogFiles()
        For Each filename In IO.Directory.GetFiles(LogPath, Prefix & "*.log")
            Dim dt = IO.File.GetLastWriteTime(filename)
            If dt.AddDays(30) < Today Then
                IO.File.Delete(filename)
            End If
        Next
    End Sub
End Class
