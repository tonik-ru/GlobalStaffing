Namespace Biz.Services
    Public Class TempFileLogger
        Implements ILogger
        Const LogPath As String = "c:\log"

        Public Property Prefix As String

        Public Sub Info(where As String, err As String, Optional skipTelegram As Boolean = False) Implements ILogger.Info
            Info(where, err, String.Empty, skipTelegram)
        End Sub

        Public Sub Info(where As String, err As String, id As String, Optional skipTelegram As Boolean = False) Implements ILogger.Info
            WriteLog($"{Environment.NewLine}-----{id}{Environment.NewLine}{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {where} - {err}{Environment.NewLine}", False)
        End Sub

        Private Sub WriteLog(rec As String, isError As Boolean)
            Dim filepath As String = IO.Path.Combine(LogPath, Prefix & If(isError, "-err", "-info") & "-" & Now.ToString("yyyy-MM-dd") & ".log")

            SyncLock Me
                IO.File.AppendAllText(filepath, rec)
            End SyncLock
        End Sub
    End Class
End Namespace