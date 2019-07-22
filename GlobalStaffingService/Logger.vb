Public Class Logger
    Public Shared Property LogPath As String

    Shared Sub New()
        LogPath = "c:\Log\GlobalStaffingService.log"
    End Sub

    Public Shared Sub Log(where As String, e As Exception)
        Log(where, e.ToString())
    End Sub

    Public Shared Sub Log(where As String, err As String)
        Try
            WriteLog(Environment.NewLine + "-----" + Environment.NewLine + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + where + " - " + err + Environment.NewLine)
        Catch
        End Try
    End Sub

    Private Shared Sub WriteLog(rec As String)
        IO.File.AppendAllText(LogPath, rec)
    End Sub

End Class
