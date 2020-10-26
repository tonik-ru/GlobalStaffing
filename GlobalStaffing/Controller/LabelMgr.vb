Public Class LabelMgr
    Public Enum eLanguage
        None = 0
        English = 1
    End Enum
    Public Enum eType
        None = 0
        Label = 1
        Tooltip = 2
    End Enum

    Private Shared lock As New Object
    Private Shared dictResource As New Dictionary(Of String, Dictionary(Of String, String))

    Public Shared Function GetText(Language As eLanguage, Type As eType, ID As String) As String
        Dim l As String = ""
        Dim t As String = ""
        Select Case Language
            Case eLanguage.English
                l = "en"
        End Select
        Select Case Type
            Case eType.Label
                t = "label"
            Case eType.Tooltip
                t = "tip"
        End Select

        Dim key As String = l & "-" & t

        Dim dictLang As Dictionary(Of String, String) = CType(Web.HttpContext.Current.Items("_dict" & key), Dictionary(Of String, String))

        If dictLang Is Nothing Then
            SyncLock lock
                If dictResource.TryGetValue(key, dictLang) = False Then
                    Dim filename = Web.HttpContext.Current.Server.MapPath("\dict\" & key & ".txt")
                    dictLang = ParseFile(filename)

                    dictResource(key) = dictLang
                End If

                Web.HttpContext.Current.Items("_dict" & key) = dictLang
            End SyncLock
        End If

        Dim out As String = Nothing
        If dictLang.TryGetValue(ID.ToLower, out) = False Then
            Throw New Exception("[" & ID & "] not found in [" & key & ".txt]")
        Else
            Return out
        End If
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
            out.Add(parts(0).ToLower, parts(1).Replace(vbCr, ""))
        Next
        Return out
    End Function
End Class
