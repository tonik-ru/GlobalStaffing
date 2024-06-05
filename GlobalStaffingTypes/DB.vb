Option Strict On
Imports System.Data.SqlClient
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading.Tasks

Public Class DB
    Private Shared Function ParamText(X As SqlParameter) As String
        If X.Value Is DBNull.Value Then
            Return X.ParameterName & "= null"
        Else
            Select Case X.DbType
                Case DbType.Date, DbType.DateTime, DbType.DateTime2, DbType.Guid, DbType.String, DbType.StringFixedLength
                    Return X.ParameterName & "= '" & Common.ConvertString(X.Value) & "'"
                Case DbType.Binary
                    Return X.ParameterName & "= <binary>"
                Case DbType.Decimal
                    Return X.ParameterName & "= " & CDec(X.Value).ToString
                Case Else
                    Return X.ParameterName & "= " & Val(X.Value).ToString
            End Select
        End If
    End Function

    Public Shared Function ExecuteDTV2(CN As SqlConnection, text As String, Optional params As SqlParameter() = Nothing, Optional placeTag As String = Nothing) As DataTable
        Dim r = ExecuteWithLog(CN, text, params, Function(x)
                                                     Dim DA = New SqlDataAdapter(x)
                                                     Dim DT = New DataTable
                                                     DA.Fill(DT)
                                                     Return DT
                                                 End Function, True, placeTag)
        Return r
    End Function

    Public Shared Function ExecuteDT(CNTemplate As SqlConnection, text As String, params As SqlParameter(), Optional IgnoreHackCheck As Boolean = False, Optional placeTag As String = Nothing, Optional CommandTimeout As Integer = 30) As DataTable
        If IgnoreHackCheck = False Then
            HackSafe(params)
        End If
        Dim retryCount As Integer = 0
        Dim err As Exception = Nothing
        Do
            Try
                Using CN = New SqlConnection(CNTemplate.ConnectionString)
                    Dim CM As New SqlCommand(text, CN)
                    CM.CommandType = CommandType.StoredProcedure
                    CM.CommandTimeout = CommandTimeout
                    If params IsNot Nothing Then CM.Parameters.AddRange(params)

                    Dim DA As New SqlDataAdapter(CM)
                    Dim DT As New DataTable
                    DA.Fill(DT)

                    Dim logCM As New SqlCommand("spSaveAuditSQL", CN)
                    logCM.CommandType = CommandType.StoredProcedure
                    logCM.Parameters.Add(New SqlParameter("@sql", text))
                    If params IsNot Nothing AndAlso params.Length > 0 Then
                        logCM.Parameters.Add(New SqlParameter("@params", String.Join(",", params.Select(Function(x) ParamText(x)))))
                    End If
                    If Not String.IsNullOrEmpty(placeTag) Then logCM.Parameters.Add(New SqlParameter("@placeTag", placeTag))
                    If CN.State = ConnectionState.Closed Then CN.Open()
                    logCM.ExecuteNonQuery()

                    CN.Close()

                    Return DT
                End Using
            Catch ex As SqlException When ex.ErrorCode = 1205 OrElse ex.ErrorCode = -2
                retryCount += 1
                err = ex
            Catch ex As Exception
                err = ex
            End Try
        Loop While retryCount > 0 AndAlso retryCount < 3

        If err.ToString.Contains(" outdated") Then
            Throw New Exception(err.Message)
        ElseIf err.ToString.Contains("UVE:") Then
            Throw New Exception(err.Message)
        Else
            Dim pText As String = ""
            If params IsNot Nothing AndAlso params.Length > 0 Then
                pText = String.Join(",", params.Select(Function(x) ParamText(x)))
            End If
            Throw New Exception("SqlError: " + text + " " & pText, err)
        End If
    End Function

    Public Shared Async Function ExecuteDTAsyncV2(CN As SqlConnection, text As String, Optional params As SqlParameter() = Nothing, Optional placeTag As String = Nothing) As Task(Of DataTable)
        Dim r = Await ExecuteWithLogAsync(CN, text, params, Async Function(x)
                                                                Dim DA = New SqlDataAdapter(x)
                                                                Dim DT = New DataTable
                                                                Await Task.Run(Sub()
                                                                                   DA.Fill(DT)
                                                                               End Sub).ConfigureAwait(False)
                                                                Return DT
                                                            End Function, True, placeTag).ConfigureAwait(False)
        Return r
    End Function

    Public Shared Async Function ExecuteDTAsync(CNTemplate As SqlConnection, text As String, params As SqlParameter(), Optional CommandTimeout As Integer = 30, Optional placeTag As String = Nothing) As Task(Of DataTable)
        Dim err As Exception = Nothing
        Dim retryCount As Integer = 0
        Do
            Try
                Using CN = New SqlConnection(CNTemplate.ConnectionString)
                    Dim CM As New SqlCommand(text, CN)
                    CM.CommandType = CommandType.StoredProcedure
                    CM.CommandTimeout = CommandTimeout
                    If params IsNot Nothing Then CM.Parameters.AddRange(params)

                    Dim DA As New SqlDataAdapter(CM)
                    Dim DT As New DataTable
                    Await Task.Run(Sub()
                                       DA.Fill(DT)

                                       Dim logCM As New SqlCommand("spSaveAuditSQL", CN)
                                       logCM.CommandType = CommandType.StoredProcedure
                                       logCM.Parameters.Add(New SqlParameter("@sql", text))
                                       If params IsNot Nothing AndAlso params.Length > 0 Then
                                           logCM.Parameters.Add(New SqlParameter("@params", String.Join(",", params.Select(Function(x) ParamText(x)))))
                                       End If
                                       If Not String.IsNullOrEmpty(placeTag) Then logCM.Parameters.Add(New SqlParameter("@placeTag", placeTag))
                                       If CN.State = ConnectionState.Closed Then CN.Open()
                                       logCM.ExecuteNonQuery()



                                   End Sub).ConfigureAwait(False)
                    CN.Close()

                    Return DT
                End Using
            Catch ex As SqlException When ex.ErrorCode = 1205 OrElse ex.ErrorCode = -2
                retryCount += 1
                err = ex
            Catch ex As Exception
                err = ex
            End Try
        Loop While retryCount > 0 AndAlso retryCount < 3

        Dim pText As String = ""
        If params IsNot Nothing AndAlso params.Length > 0 Then
            pText = String.Join(",", params.Select(Function(x) ParamText(x)))
        End If
        Throw New Exception("SqlError: " + text + " " + pText, err)
    End Function


    Public Shared Function ExecuteDS(CNTemplate As SqlConnection, text As String, params As SqlParameter(), Optional placeTag As String = Nothing) As DataSet
        HackSafe(params)

        Dim err As Exception = Nothing
        Dim retryCount As Integer = 0
        Do
            Try
                Using CN = New SqlConnection(CNTemplate.ConnectionString)
                    Dim CM As New SqlCommand(text, CN)
                    CM.CommandType = CommandType.StoredProcedure
                    If params IsNot Nothing Then CM.Parameters.AddRange(params)

                    Dim DA As New SqlDataAdapter(CM)
                    Dim DS As New DataSet
                    DA.Fill(DS)

                    Dim logCM As New SqlCommand("spSaveAuditSQL", CN)
                    logCM.CommandType = CommandType.StoredProcedure
                    logCM.Parameters.Add(New SqlParameter("@sql", text))
                    If params IsNot Nothing AndAlso params.Length > 0 Then
                        logCM.Parameters.Add(New SqlParameter("@params", String.Join(",", params.Select(Function(x) ParamText(x)))))
                    End If
                    If Not String.IsNullOrEmpty(placeTag) Then logCM.Parameters.Add(New SqlParameter("@placeTag", placeTag))
                    If CN.State = ConnectionState.Closed Then CN.Open()
                    logCM.ExecuteNonQuery()

                    CN.Close()

                    Return DS
                End Using
            Catch ex As SqlException When ex.ErrorCode = 1205 OrElse ex.ErrorCode = -2
                retryCount += 1
                err = ex
            Catch ex As Exception
                err = ex
        End Try
        Loop While retryCount > 0 AndAlso retryCount < 3
        Dim pText As String = ""
        If params IsNot Nothing AndAlso params.Length > 0 Then
            pText = String.Join(",", params.Select(Function(x) ParamText(x)))
        End If
        Throw New Exception("SqlError: " + text + " " + pText, err)
    End Function

    Public Shared Async Function ExecuteDSAsync(CNTemplate As SqlConnection, text As String, params As SqlParameter(), Optional placeTag As String = Nothing) As Task(Of DataSet)
        Dim err As Exception = Nothing
        Dim retryCount As Integer = 0
        Do
            Try
                Using CN = New SqlConnection(CNTemplate.ConnectionString)
                    Dim CM As New SqlCommand(text, CN)
                    CM.CommandType = CommandType.StoredProcedure
                    If params IsNot Nothing Then CM.Parameters.AddRange(params)

                    Dim DA As New SqlDataAdapter(CM)
                    Dim DS As New DataSet

                    Await Task.Run(Sub()
                                       DA.Fill(DS)

                                       Dim logCM As New SqlCommand("spSaveAuditSQL", CN)
                                       logCM.CommandType = CommandType.StoredProcedure
                                       logCM.Parameters.Add(New SqlParameter("@sql", text))
                                       If params IsNot Nothing AndAlso params.Length > 0 Then
                                           logCM.Parameters.Add(New SqlParameter("@params", String.Join(",", params.Select(Function(x) ParamText(x)))))
                                       End If
                                       If Not String.IsNullOrEmpty(placeTag) Then logCM.Parameters.Add(New SqlParameter("@placeTag", placeTag))
                                       If CN.State = ConnectionState.Closed Then CN.Open()
                                       logCM.ExecuteNonQuery()

                                   End Sub).ConfigureAwait(False)

                    CN.Close()

                    Return DS
                End Using

            Catch ex As SqlException When ex.ErrorCode = 1205 OrElse ex.ErrorCode = -2
                retryCount += 1
                err = ex
            Catch ex As Exception
                err = ex
            End Try
        Loop While retryCount > 0 AndAlso retryCount < 3
        Dim pText As String = ""
        If params IsNot Nothing AndAlso params.Length > 0 Then
            pText = String.Join(",", params.Select(Function(x) ParamText(x)))
        End If
        Throw New Exception("SqlError: " + text + " " + pText, err)
    End Function

    Public Shared Async Function ExecuteDSAsyncV2(CN As SqlConnection, text As String, Optional params As SqlParameter() = Nothing, Optional placeTag As String = Nothing) As Task(Of DataSet)
        Dim r = Await ExecuteWithLogAsync(CN, text, params, Async Function(x)
                                                                Dim DA = New SqlDataAdapter(x)
                                                                Dim DS = New DataSet()
                                                                Await Task.Run(Sub()
                                                                                   DA.Fill(DS)
                                                                               End Sub).ConfigureAwait(False)
                                                                Return DS
                                                            End Function, True, placeTag).ConfigureAwait(False)
        Return r
    End Function

    Public Shared Async Function ExecuteTextDTAsync(CNTemplate As SqlConnection, text As String, params As SqlParameter(), Optional writeLog As Boolean = True, Optional placeTag As String = Nothing) As Task(Of DataTable)
        Dim err As Exception = Nothing
        Dim retryCount As Integer = 0
        Do
            Try
                Using CN = New SqlConnection(CNTemplate.ConnectionString)
                    Dim CM As New SqlCommand(text, CN)
                    CM.CommandType = CommandType.Text
                    If params IsNot Nothing Then CM.Parameters.AddRange(params)

                    Dim DA As New SqlDataAdapter(CM)
                    Dim DT As New DataTable
                    Await Task.Run(Sub()
                                       DA.Fill(DT)
                                       If writeLog Then
                                           Dim logCM As New SqlCommand("spSaveAuditSQL", CN)
                                           logCM.CommandType = CommandType.StoredProcedure
                                           logCM.Parameters.Add(New SqlParameter("@sql", text))
                                           If params IsNot Nothing AndAlso params.Length > 0 Then
                                               logCM.Parameters.Add(New SqlParameter("@params", String.Join(",", params.Select(Function(x) ParamText(x)))))
                                           End If
                                           If Not String.IsNullOrEmpty(placeTag) Then logCM.Parameters.Add(New SqlParameter("@placeTag", placeTag))
                                           If CN.State = ConnectionState.Closed Then CN.Open()
                                           logCM.ExecuteNonQuery()
                                       End If
                                   End Sub).ConfigureAwait(False)
                    CN.Close()

                    Return DT
                End Using
            Catch ex As SqlException When ex.ErrorCode = 1205 OrElse ex.ErrorCode = -2
                retryCount += 1
                err = ex
            Catch ex As Exception
                err = ex
        End Try
        Loop While retryCount > 0 AndAlso retryCount < 3
        Dim pText As String = ""
        If params IsNot Nothing AndAlso params.Length > 0 Then
            pText = String.Join(",", params.Select(Function(x) ParamText(x)))
        End If
        Throw New Exception("SqlError: " + text + " " + pText, err)
    End Function

    Public Shared Async Function ExecuteAsync(CNTemplate As SqlConnection, text As String, params As SqlParameter(), Optional placeTag As String = Nothing) As Task(Of Integer)
        Dim err As Exception = Nothing
        Dim retryCount As Integer = 0
        Do
            Try
                Using CN = New SqlConnection(CNTemplate.ConnectionString)
                    If CN.State <> ConnectionState.Open Then
                        Await CN.OpenAsync().ConfigureAwait(False)
                    End If
                    Try
                        Dim CM As New SqlCommand(text, CN)
                        CM.CommandType = CommandType.StoredProcedure
                        If params IsNot Nothing Then CM.Parameters.AddRange(params)
                        Dim ret = Await CM.ExecuteNonQueryAsync().ConfigureAwait(False)

                        Dim logCM As New SqlCommand("spSaveAuditSQL", CN)
                        logCM.CommandType = CommandType.StoredProcedure
                        logCM.Parameters.Add(New SqlParameter("@sql", text))
                        If params IsNot Nothing AndAlso params.Length > 0 Then
                            logCM.Parameters.Add(New SqlParameter("@params", String.Join(",", params.Select(Function(x) ParamText(x)))))
                        End If
                        If Not String.IsNullOrEmpty(placeTag) Then logCM.Parameters.Add(New SqlParameter("@placeTag", placeTag))
                        If CN.State = ConnectionState.Closed Then CN.Open()
                        logCM.ExecuteNonQuery()

                        Return ret
                    Finally
                        CN.Close()
                    End Try
                End Using

            Catch ex As SqlException When ex.ErrorCode = 1205 OrElse ex.ErrorCode = -2
                retryCount += 1
                err = ex
            Catch ex As Exception
                err = ex
            End Try
        Loop While retryCount > 0 AndAlso retryCount < 3
        Dim pText As String = ""
        If params IsNot Nothing AndAlso params.Length > 0 Then
            pText = String.Join(",", params.Select(Function(x) ParamText(x)))
        End If
        Throw New Exception("SqlError: " + text + " " + pText, err)
    End Function

    Public Shared Function ConvertToString(CM As SqlCommand) As String
        Dim output As New StringBuilder
        output.Append(CM.CommandText)
        Dim count As Integer = 0

        For Each P As SqlParameter In CM.Parameters
            If count > 0 Then output.Append(",")
            If P.DbType = DbType.String OrElse P.DbType = DbType.DateTime Then
                output.Append(" " & P.ParameterName & $" = '{P.Value}'")
            Else
                output.Append(" " & P.ParameterName & $" = {P.Value}")
            End If
            count += 1
        Next
        Return output.ToString
    End Function

    Public Shared Function ConvertToString(text As String, params As SqlParameter()) As String
        Dim output As New StringBuilder
        output.Append(text)
        Dim count As Integer = 0

        For Each P As SqlParameter In params
            If count > 0 Then output.Append(",")
            If P.DbType = DbType.String OrElse P.DbType = DbType.DateTime Then
                output.Append(" " & P.ParameterName & $" = '{P.Value}'")
            Else
                output.Append(" " & P.ParameterName & $" = {P.Value}")
            End If
            count += 1
        Next
        Return output.ToString
    End Function

    Private Shared Async Function EnsureConnectionIsOpenAsync(cn As SqlConnection) As Task
        If cn.State <> ConnectionState.Open Then
            Await cn.OpenAsync().ConfigureAwait(False)
        End If
    End Function

    Private Shared Sub EnsureConnectionIsOpen(cn As SqlConnection)
        If cn.State <> ConnectionState.Open Then
            cn.Open()
        End If
    End Sub


    Shared sqlTextMarkers As String() = New String() {" ", vbTab}

    Private Shared Function BuildCommand1(cn As SqlConnection, sql As String, Optional sqlParams As SqlParameter() = Nothing) As SqlCommand
        Dim cmd = cn.CreateCommand()
        If sqlParams IsNot Nothing Then cmd.Parameters.AddRange(sqlParams)
        cmd.CommandText = sql
        If Not sqlTextMarkers.Any(Function(x) sql.Contains(x)) Then
            cmd.CommandType = CommandType.StoredProcedure
        End If

        Return cmd
    End Function

    Public Shared Function ExecuteNonQueryAsync(cn As SqlConnection, text As String, params As SqlParameter(), Optional writeLog As Boolean = True, Optional placeTag As String = Nothing) As Task(Of Integer)
        Return ExecuteWithLogAsync(cn, text, params, Function(x) x.ExecuteNonQueryAsync(), writeLog, placeTag)
    End Function

    Public Shared Function ExecuteNonQuery(cn As SqlConnection, text As String, params As SqlParameter(), Optional writeLog As Boolean = True, Optional placeTag As String = Nothing) As Integer
        HackSafe(params)

        Dim r = ExecuteWithLog(cn, text, params, Function(x) x.ExecuteNonQuery(), writeLog, placeTag)
        Return r
    End Function

    Public Shared Async Function ExecuteScalarAsync(Of T)(cn As SqlConnection, text As String, params As SqlParameter(), Optional writeLog As Boolean = True, Optional placeTag As String = Nothing) As Task(Of T)
        Dim r = Await ExecuteWithLogAsync(cn, text, params, Function(x) x.ExecuteScalarAsync(), writeLog, placeTag).ConfigureAwait(False)
        Return CType(r, T)
    End Function

    Public Shared Function ExecuteScalar(Of T)(cn As SqlConnection, text As String, params As SqlParameter(), Optional writeLog As Boolean = True, Optional placeTag As String = Nothing) As T
        Dim r = ExecuteWithLog(cn, text, params, Function(x) x.ExecuteScalar(), writeLog, placeTag)
        Return CType(r, T)
    End Function

    'Public Shared Async Function ExecuteReaderAsync(cn As SqlConnection, text As String, params As SqlParameter(), Optional writeLog As Boolean = True) As Task(Of IDataReader)
    '    Return Await ExecuteWithLogAsync(cn, text, params, Function(x) x.ExecuteReaderAsync(CommandBehavior.CloseConnection), writeLog).ConfigureAwait(False)
    'End Function

    'Public Shared Function ExecuteReader(cn As SqlConnection, text As String, params As SqlParameter(), Optional writeLog As Boolean = True) As IDataReader
    '    HackSafe(params)

    '    Dim r = ExecuteWithLog(cn, cmd, Function(x) x.ExecuteReader(CommandBehavior.CloseConnection), False, writeLog)
    '    Return r
    'End Function

    Public Shared Async Function ExecuteListAsync(Of T)(CN As SqlConnection, text As String, Optional params As SqlParameter() = Nothing, Optional placeTag As String = Nothing) As Task(Of List(Of T))
        Dim dt = Await ExecuteDTAsyncV2(CN, text, params, placeTag).ConfigureAwait(False)
        Return dt.Select().Select(Function(x) CType(Activator.CreateInstance(GetType(T), x), T)).ToList()
    End Function

    Public Shared Function ExecuteList(Of T)(CN As SqlConnection, text As String, Optional params As SqlParameter() = Nothing, Optional placeTag As String = Nothing) As List(Of T)
        Dim dt = ExecuteDTV2(CN, text, params, placeTag)
        Return dt.Select().Select(Function(x) CType(Activator.CreateInstance(GetType(T), x), T)).ToList()
    End Function

    Private Shared Sub SaveAuditLog(cn As SqlConnection, cmd As SqlCommand, Optional placeTag As String = Nothing)
        EnsureConnectionIsOpen(cn)

        Using logCM = BuildCommand1(cn, "spSaveAuditSQL", {New SqlParameter("@sql", cmd.CommandText)})
            If cmd.Parameters.Count > 0 Then logCM.Parameters.Add(New SqlParameter("@params", String.Join(",", cmd.Parameters.OfType(Of SqlParameter).Select(Function(x) ParamText(x)))))
            If Not String.IsNullOrEmpty(placeTag) Then logCM.Parameters.Add(New SqlParameter("@placeTag", placeTag))
            logCM.ExecuteNonQuery()
        End Using
    End Sub

    Private Shared Async Function ExecuteWithLogAsync(Of T)(CNTemplate As SqlConnection, text As String, params As SqlParameter(), action As Func(Of SqlCommand, Task(Of T)), writeLog As Boolean, Optional placeTag As String = Nothing) As Task(Of T)
        Dim retryCount As Integer = 0
        Dim err As Exception
        Do
            Try
                Using CN = New SqlConnection(CNTemplate.ConnectionString)
                    Await EnsureConnectionIsOpenAsync(CN).ConfigureAwait(False)

                    Dim cmd = BuildCommand1(CN, text, params)

                    If writeLog Then
                        Using logCM = BuildCommand1(CN, "spSaveAuditSQL", {New SqlParameter("@sql", cmd.CommandText)})
                            If cmd.Parameters.Count > 0 Then logCM.Parameters.Add(New SqlParameter("@params", String.Join(",", cmd.Parameters.OfType(Of SqlParameter).Select(Function(x) ParamText(x)))))
                            If Not String.IsNullOrEmpty(placeTag) Then logCM.Parameters.Add(New SqlParameter("@placeTag", placeTag))
                            Await logCM.ExecuteNonQueryAsync().ConfigureAwait(False)
                        End Using
                    End If

                    Return Await action(cmd).ConfigureAwait(False)
                End Using
            Catch ex As SqlException When ex.ErrorCode = 1205 OrElse ex.ErrorCode = -2
                retryCount += 1
                err = ex
            Catch ex As SqlException
                If ex.Number >= 55000 And ex.Number < 60000 Then
                    Throw New ApplicationException(ex.Message, ex)
                Else
                    Dim pText As String = ""
                    If params IsNot Nothing AndAlso params.Length > 0 Then
                        pText = String.Join(",", params.Select(Function(x) ParamText(x)))
                    End If
                    Throw New Exception("SqlError: " + text + " " + pText, ex)
                End If
            Catch ex As Exception
                Dim pText As String = ""
                If params IsNot Nothing AndAlso params.Length > 0 Then
                    pText = String.Join(",", params.Select(Function(x) ParamText(x)))
                End If
                Throw New Exception("SqlError: " + text + " " + pText, ex)
            End Try
        Loop While retryCount > 0 AndAlso retryCount < 3
        Throw err
    End Function

    Private Shared Function ExecuteWithLog(Of T)(CNTemplate As SqlConnection, text As String, params As SqlParameter(), action As Func(Of SqlCommand, T), writeLog As Boolean, Optional placeTag As String = Nothing) As T
        Dim retryCount As Integer = 0
        Dim err As Exception
        Do
            Try
                Using CN = New SqlConnection(CNTemplate.ConnectionString)
                    EnsureConnectionIsOpen(CN)
                    Dim cmd = BuildCommand1(CN, text, params)
                    If writeLog Then SaveAuditLog(CN, cmd, placeTag)

                    Return action(cmd)
                End Using

            Catch ex As SqlException When ex.ErrorCode = 1205 OrElse ex.ErrorCode = -2
                retryCount += 1
                err = ex
            Catch ex As SqlException
                If ex.Number >= 55000 And ex.Number < 60000 Then
                    Throw New ApplicationException(ex.Message, ex)
                Else
                    Dim pText As String = ""
                    If params IsNot Nothing AndAlso params.Length > 0 Then
                        pText = String.Join(",", params.Select(Function(x) ParamText(x)))
                    End If
                    Throw New Exception("SqlError: " + text + " " + pText, ex)
                End If
            Catch ex As Exception
                Dim pText As String = ""
                If params IsNot Nothing AndAlso params.Length > 0 Then
                    pText = String.Join(",", params.Select(Function(x) ParamText(x)))
                End If
                Throw New Exception("SqlError: " + text + " " + pText, ex)
            End Try
        Loop While retryCount > 0 AndAlso retryCount < 3
        Throw err
    End Function


    Public Shared Sub HackSafe(list As SqlParameter())
        If list Is Nothing Then Exit Sub

        For Each p In list
            Dim temp = Common.ConvertString(p.Value)
            If temp = "" OrElse Len(temp) <= 20 Then
                Continue For
            End If

            Select Case p.DbType
                Case DbType.AnsiString, DbType.AnsiStringFixedLength, DbType.String, DbType.StringFixedLength
                    For Each pattern As String In HackCodes
                        Dim R As Regex = New Regex(pattern, RegexOptions.IgnoreCase)
                        If R.IsMatch(temp) Then
                            Throw New HackException(temp)
                        End If
                    Next
            End Select
        Next
    End Sub

    Private Shared _HackCode As List(Of String)
    Public Shared ReadOnly Property HackCodes() As List(Of String)
        Get
            If _HackCode Is Nothing Then
                _HackCode = New List(Of String)

                '_HackCode.Add("@@")
                '_HackCode.Add("--")
                _HackCode.Add("<[^>]*>") '<tag>
                _HackCode.Add("\/script")
                _HackCode.Add("insert\s+into")
                _HackCode.Add("delete\s+from")
                _HackCode.Add("\bdrop\s+table")
                _HackCode.Add("\bexec\(")
                _HackCode.Add("\bdeclare(\s)*@")
                _HackCode.Add("\bcast\(")
                _HackCode.Add("\bvarchar")
                _HackCode.Add("\bsp_")
                _HackCode.Add("\bxp_")
                '_HackCode.Add("0x\d", "0")
                _HackCode.Add("USER_NAME\(\)")
                _HackCode.Add("AND\s*(?<num>\d)\s*?=\s*?\<num>") 'AND 1=1

                '{"--",";--",";","/*","*/","@@","@",

                '    "char","nchar","varchar","nvarchar",

                '    "alter","begin","cast","create","cursor",

                '    "declare","delete","drop","end","exec","execute",

                '    "fetch","insert","kill","open",

                '    "select", "sys","sysobjects","syscolumns",

                '    "table","update"}
            End If

            Return _HackCode
        End Get
    End Property
End Class
