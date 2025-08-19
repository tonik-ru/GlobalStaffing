Imports System
Imports System.IO
Imports System.IO.Compression
Imports System.Linq
Imports System.Text.RegularExpressions

<DailyStartTime("1am", 60)>
Public Class LogArchivingHandler
    Inherits CommonHandlerBase
    Private Shared logPath As String = "c:\Log"
    Private Shared arcPath As String

    Private Shared ReadOnly _dateRegex As New Regex("(?<!\d)(\d{4})-(\d{2})-(\d{2})(?!\d)", RegexOptions.Compiled)
    Private Shared ReadOnly _logFileRegex As New Regex("\d{4}-\d{2}-\d{2}.*\.(txt|log)$", RegexOptions.Compiled Or RegexOptions.IgnoreCase)

    Shared Sub New()
        arcPath = Path.Combine(logPath, "archives")
        If Not Directory.Exists(arcPath) Then
            Directory.CreateDirectory(arcPath)
        End If
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        'Dim unused = Task.Run(Sub()
        '                          ProcessFiles()
        '                      End Sub)
    End Function


    Public Sub ProcessFiles()
        Try
            ' Обрабатываем основной архив (по месяцам)
            ProcessMonthlyArchives()

            ' Обрабатываем архив за последнюю неделю
            ProcessLastWeekArchive()

            ' Удаляем старые исходные файлы
            CleanupOldSourceFiles()
        Catch ex As Exception
            Logger.Log("LogArchivingHandler.ProcessFiles", ex)
        End Try
    End Sub

    Private Sub ProcessMonthlyArchives()
        Dim logFiles = Directory.GetFiles(logPath, "*.*", SearchOption.TopDirectoryOnly).
            Where(Function(f) IsLogFile(f)).
            ToList()

        Dim groupedFiles = logFiles.
            Select(Function(f) New With {
                .FilePath = f,
                .Date = ExtractDateFromFileName(f)
            }).
            Where(Function(x) x.Date.HasValue).
            GroupBy(Function(x) New With {
                x.Date.Value.Year,
                x.Date.Value.Month
            })

        For Each group In groupedFiles
            Dim archiveName = $"{group.Key.Year}-{group.Key.Month:D2}.zip"
            Dim archivePath = Path.Combine(arcPath, archiveName)

            Using archive = OpenOrCreateArchive(archivePath)
                For Each file In group
                    UpdateArchiveEntry(archive, file.FilePath)
                Next
            End Using
        Next
    End Sub

    Private Sub ProcessLastWeekArchive()
        Dim lastWeekArchivePath = Path.Combine(arcPath, "lastweek.zip")
        Dim thresholdDate = DateTime.Today.AddDays(-7)

        Dim lastWeekFiles = Directory.GetFiles(logPath, "*.*", SearchOption.TopDirectoryOnly).
            Where(Function(f) IsLogFile(f)).
            Select(Function(f) New With {
                .FilePath = f,
                .Date = ExtractDateFromFileName(f)
            }).
            Where(Function(x) x.Date.HasValue AndAlso x.Date.Value >= thresholdDate).
            ToList()

        Using archive = OpenOrCreateArchive(lastWeekArchivePath)
            ' Удаляем старые записи
            Dim entriesToRemove = archive.Entries.
                Where(Function(e)
                          Dim entryDate = ExtractDateFromFileName(e.FullName)
                          Return entryDate.HasValue AndAlso entryDate.Value < thresholdDate
                      End Function).
                ToList()

            For Each entry In entriesToRemove
                entry.Delete()
            Next

            ' Добавляем или обновляем файлы
            For Each file In lastWeekFiles
                UpdateArchiveEntry(archive, file.FilePath)
            Next
        End Using
    End Sub

    Private Sub CleanupOldSourceFiles()
        Dim thresholdDate = DateTime.Today.AddDays(-1)

        Dim filesToDelete = Directory.GetFiles(logPath, "*.*", SearchOption.TopDirectoryOnly).
            Where(Function(f) IsLogFile(f)).
            Select(Function(f) New With {
                .Path = f,
                .Date = ExtractDateFromFileName(f),
                .FileInfo = New FileInfo(f)
            }).
            Where(Function(x) x.Date.HasValue AndAlso x.FileInfo.LastWriteTime < thresholdDate).
            ToList()

        For Each f In filesToDelete
            Try
                File.Delete(f.Path)
            Catch ex As Exception
                Logger.Log("LogArchivingHandler.CleanupOldSourceFiles", ex)
            End Try
        Next
    End Sub

    Private Function OpenOrCreateArchive(archivePath As String) As ZipArchive
        Return ZipFile.Open(archivePath, ZipArchiveMode.Update)
    End Function

    Private Sub UpdateArchiveEntry(archive As ZipArchive, filePath As String)
        Dim entryName = Path.GetFileName(filePath)
        Dim fileInfo = New FileInfo(filePath)

        Dim existingEntry = archive.GetEntry(entryName)

        If existingEntry IsNot Nothing Then
            ' Проверяем, нужно ли обновлять файл
            If fileInfo.LastWriteTime <= existingEntry.LastWriteTime Then
                Return
            End If

            existingEntry.Delete()
        End If

        archive.CreateEntryFromFile(filePath, entryName)
    End Sub

    Private Function IsLogFile(fileName As String) As Boolean
        Return _logFileRegex.IsMatch(Path.GetFileName(fileName))
    End Function

    Private Function ExtractDateFromFileName(fileName As String) As DateTime?
        Dim match = _dateRegex.Match(Path.GetFileName(fileName))
        If match.Success AndAlso match.Groups.Count >= 4 Then
            Try
                Dim year = Integer.Parse(match.Groups(1).Value)
                Dim month = Integer.Parse(match.Groups(2).Value)
                Dim day = Integer.Parse(match.Groups(3).Value)
                Return New DateTime(year, month, day)
            Catch
                Return Nothing
            End Try
        End If
        Return Nothing
    End Function
End Class
