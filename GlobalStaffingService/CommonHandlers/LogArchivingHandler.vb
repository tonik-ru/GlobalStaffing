Imports System
Imports System.IO
Imports System.IO.Compression
Imports System.Linq
Imports System.Text.RegularExpressions
Imports System.Threading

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
        'Dim filesToDelete = {"2025-06.zip", "2025-07.zip", "2025-08.zip", "2025-08-23.zip"}
        'For Each f In filesToDelete
        '    Dim fp = Path.Combine(arcPath, f)
        '    If File.Exists(fp) = False Then Continue For
        '    Try
        '        File.Delete(fp)
        '    Catch ex As Exception
        '        Logger.Log($"LogArchivingHandler.DeleteFile {fp}", ex)
        '    End Try
        'Next
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        Dim unused = Task.Run(Sub()
                                  ProcessFiles()
                              End Sub)
    End Function


    Public Sub ProcessFiles()
        Try
            Logger.Info("LogArchivingHandler.ProcessFiles", "Started", True)
            ProcessDailyArchive()
            Logger.Info("LogArchivingHandler.ProcessFiles", "Finished", True)
        Catch ex As Exception
            Logger.Log("LogArchivingHandler.ProcessFiles", ex)
        End Try
    End Sub

    Private Sub ProcessDailyArchive()
        Dim logFiles = Directory.GetFiles(logPath, "*.*", SearchOption.TopDirectoryOnly).
            Where(Function(f) IsLogFile(f)).
            ToList()

        Dim groupedFiles = logFiles.
            Select(Function(f) New With {
                .FilePath = f,
                .Date = ExtractDateFromFileName(f)
            }).
            Where(Function(x) x.Date.HasValue AndAlso x.Date < Today).
            GroupBy(Function(x) x.Date.Value)
        For Each group In groupedFiles
            Dim archiveName = $"{group.Key.Year}-{group.Key.Month:D2}-{group.Key.Day:D2}.zip"
            Dim archivePath = Path.Combine(arcPath, archiveName)

            If File.Exists(archivePath) Then
                Try
                    Using archive = OpenForReadArchive(archivePath)
                        For Each f In archive.Entries
                            Dim extractPath = Path.Combine(logPath, f.Name)
                            If Not File.Exists(extractPath) OrElse File.GetLastWriteTime(extractPath) < f.LastWriteTime Then
                                If File.Exists(extractPath) Then File.Delete(extractPath)
                                f.ExtractToFile(extractPath)
                            End If
                        Next
                    End Using
                Catch ex As System.IO.InvalidDataException
                    Dim renPath As String = Path.Combine(archivePath, "corrupted-" + archiveName)
                    If File.Exists(renPath) Then File.Delete(renPath)
                    Try
                        File.Move(archivePath, renPath)
                    Catch
                        Thread.Sleep(10000)
                        Try
                            File.Move(archivePath, renPath)
                        Catch
                        End Try
                    End Try
                End Try
                File.Delete(archivePath)
            End If
        Next

        logFiles = Directory.GetFiles(logPath, "*.*", SearchOption.TopDirectoryOnly).
            Where(Function(f) IsLogFile(f)).
            ToList()
        groupedFiles = logFiles.
            Select(Function(f) New With {
                .FilePath = f,
                .Date = ExtractDateFromFileName(f)
            }).
            Where(Function(x) x.Date.HasValue AndAlso x.Date < Today).
            GroupBy(Function(x) x.Date.Value)

        For Each group In groupedFiles
            Dim archiveName = $"{group.Key.Year}-{group.Key.Month:D2}-{group.Key.Day:D2}.zip"
            Dim archivePath = Path.Combine(arcPath, archiveName)

            If File.Exists(archivePath) Then Throw New Exception($"Archive {archivePath} exists already")

            Using archive = CreateArchive(archivePath)
                For Each file In group
                    UpdateArchiveEntry(archive, file.FilePath)
                Next
            End Using
            If Today.AddDays(-1) > group.Key Then
                For Each f In group
                    File.Delete(f.FilePath)
                Next
            End If
        Next
    End Sub

    Private Function OpenForReadArchive(archivePath As String) As ZipArchive
        Return ZipFile.Open(archivePath, ZipArchiveMode.Read)
    End Function

    Private Function CreateArchive(archivePath As String) As ZipArchive
        Return ZipFile.Open(archivePath, ZipArchiveMode.Create)
    End Function

    Private Sub UpdateArchiveEntry(archive As ZipArchive, filePath As String)
        Dim entryName = Path.GetFileName(filePath)
        Dim fileInfo = New FileInfo(filePath)
        If archive.Mode <> ZipArchiveMode.Create Then

            Dim existingEntry = archive.GetEntry(entryName)

            If existingEntry IsNot Nothing Then
                ' Проверяем, нужно ли обновлять файл
                If fileInfo.LastWriteTime <= existingEntry.LastWriteTime Then
                    Return
                End If

                existingEntry.Delete()
            End If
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
