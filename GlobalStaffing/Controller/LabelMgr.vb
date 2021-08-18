Imports System.IO
Imports Soss.Client

Public Class LabelMgr
    Public Enum eType
        None = 0
        Label = 1
        Help = 2
        Err = 3
    End Enum

    Private Const CacheName As String = "globalStaffing"
    Private Shared lock As New Object
    Private Shared WithEvents fileMonitor As FileSystemWatcher

    Public Shared Function GetText(Type As eType, ID As String) As String
        Dim session As String = Web.HttpContext.Current.Items("dictlanguage")
        If String.IsNullOrEmpty(session) Then
            session = "en"
        End If

        Return GetText(session, Type, ID)
    End Function

    Public Shared Function GetText(Type As eType, ID As String, DefaultValue As String) As String
        Try
            Return GetText(Type, ID)
        Catch ex As Exception
            Return DefaultValue
        End Try
    End Function

    Public Shared Function Dictionary(Language As String, Type As eType) As Dictionary(Of String, String)
        Dim t As String = ""

        Select Case Type
            Case eType.Label
                t = "label"
            Case eType.Help
                t = "help"
            Case eType.Err
                t = "error"
        End Select

        Dim file As String = Language & "-" & t
        Dim key As String = "dict-" & file

        Dim dictLang As Dictionary(Of String, String) = CType(Web.HttpContext.Current.Items(key), Dictionary(Of String, String))

        If dictLang Is Nothing Then
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            dictLang = TryCast(cache.Retrieve(key, False), Dictionary(Of String, String))

            If dictLang Is Nothing Then
                Dim doPoll As Boolean = False
                Try
                    cache.Insert("lock-" & key, lock, New CreatePolicy(5), False, False)

                    Try
                        Dim filename = Web.HttpContext.Current.Server.MapPath("\dict\" & file & ".txt")
                        dictLang = ParseFile(filename)

                        cache.Insert(key, dictLang, New CreatePolicy(2880, True), True, False)
                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    doPoll = True
                Catch ex As Exception
                    Throw New Exception("Error getting GetText", ex)
                End Try
                If doPoll Then dictLang = TryCast(SessionBasket.PollForCachedObj(key), Dictionary(Of String, String))
            End If

            Web.HttpContext.Current.Items(key) = dictLang
        End If

        Return dictLang
    End Function

    Public Shared Function GetText(Language As String, Type As eType, ID As String) As String

        Dim dict = Dictionary(Language, Type)

        Dim out As String = Nothing
        If dict.TryGetValue(ID.ToLower, out) = False Then
            Dim t As String = ""

            Select Case Type
                Case eType.Label
                    t = "label"
                Case eType.Help
                    t = "help"
                Case eType.Err
                    t = "error"
            End Select
            Dim key As String = "dict-" & Language & "-" & t

            Throw New Exception("[" & ID & "] not found in [" & key & ".txt]")
        Else
            Return out
        End If
    End Function

    Public Shared Function DictionaryDate() As DateTime
        Dim key As String = "dictDate"
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        Dim t As String = ""

        Dim finalDt As DateTime = cache.Retrieve(key, False)
        If finalDt = DateTime.MinValue Then
            For type = 1 To 3
                Select Case type
                    Case eType.Label
                        t = "label"
                    Case eType.Help
                        t = "help"
                    Case eType.Err
                        t = "error"
                End Select
                Dim file As String = "en" & "-" & t
                Dim filename = Web.HttpContext.Current.Server.MapPath("\dict\" & file & ".txt")

                Dim info As New FileInfo(filename)
                Dim dt = If(info.LastWriteTime > info.CreationTime, info.LastWriteTime, info.CreationTime)

                If dt > finalDt Then
                    finalDt = dt
                End If
            Next
            cache.Insert("dictDate", finalDt, New CreatePolicy(2880, True), True, False)
        End If

        Return finalDt
    End Function

    Private Shared Function ParseFile(path As String) As Dictionary(Of String, String)
        Dim out As New Dictionary(Of String, String)

        Dim text As String = IO.File.ReadAllText(path)
        For Each line As String In Split(text, vbLf)
            If line.Replace(vbCr, "") = "" OrElse line.StartsWith("#") Then
                Continue For
            End If

            Dim parts() = Split(line, vbTab)

            If parts.Count < 2 Then
                Throw New Exception("Invalid entry " & parts(0) & " in " & IO.Path.GetFileName(path))
            End If
            Try
                out.Add(parts(0).ToLower, parts(1).Replace(vbCr, ""))
            Catch ex As Exception
                Throw New Exception("cannot add " & parts(0) & " in " & IO.Path.GetFileName(path) & " - " & ex.Message)
            End Try

        Next
        Return out
    End Function

    Public Shared Sub MonitorFiles()
        fileMonitor = New FileSystemWatcher()
        fileMonitor.Path = Web.HttpContext.Current.Server.MapPath("\dict")
        fileMonitor.IncludeSubdirectories = False

        fileMonitor.NotifyFilter = NotifyFilters.LastWrite
        'fileMonitor.NotifyFilter = NotifyFilters.Attributes Or NotifyFilters.CreationTime Or NotifyFilters.DirectoryName Or NotifyFilters.FileName Or NotifyFilters.LastAccess Or NotifyFilters.Security Or NotifyFilters.Size
        fileMonitor.Filter = "*.txt"

        fileMonitor.EnableRaisingEvents = True
    End Sub

    Private Shared Sub fileMonitor_Changed(sender As Object, e As FileSystemEventArgs) Handles fileMonitor.Changed
        Dim name As String = IO.Path.GetFileNameWithoutExtension(e.FullPath)
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        cache.Remove("dict-" & name)

        cache.Insert("dictDate", Now, New CreatePolicy(2880, True), True, False)
    End Sub
End Class
