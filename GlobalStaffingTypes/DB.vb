Imports System.Data.SqlClient
Imports System.Text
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

    Public Shared Function ExecuteDT(CN As SqlConnection, text As String, params As SqlParameter()) As DataTable
        Dim err As Exception = Nothing
        Try
            Dim CM As New SqlCommand(text, CN)
            CM.CommandType = CommandType.StoredProcedure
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
            If CN.State = ConnectionState.Closed Then CN.Open()
            logCM.ExecuteNonQuery()

            CN.Close()

            Return DT
        Catch ex As Exception
            err = ex
        End Try

        If err.ToString.Contains(" outdated") Then
            Throw New Exception(err.Message)
        Else
            Dim pText As String = ""
            If params IsNot Nothing AndAlso params.Length > 0 Then
                pText = String.Join(",", params.Select(Function(x) ParamText(x)))
            End If
            Throw New Exception("SqlError: " + text + " " & pText, err)
        End If
    End Function

    Public Shared Async Function ExecuteDTAsync(CN As SqlConnection, text As String, params As SqlParameter()) As Task(Of DataTable)
        Dim err As Exception = Nothing
        Try
            Dim CM As New SqlCommand(text, CN)
            CM.CommandType = CommandType.StoredProcedure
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
                               If CN.State = ConnectionState.Closed Then CN.Open()
                               logCM.ExecuteNonQuery()



                           End Sub).ConfigureAwait(False)
            CN.Close()

            Return DT
        Catch ex As Exception
            err = ex
        End Try
        Dim pText As String = ""
        If params IsNot Nothing AndAlso params.Length > 0 Then
            pText = String.Join(",", params.Select(Function(x) ParamText(x)))
        End If
        Throw New Exception("SqlError: " + text + " " + pText, err)
    End Function


    Public Shared Function ExecuteDS(CN As SqlConnection, text As String, params As SqlParameter()) As DataSet
        Dim err As Exception = Nothing
        Try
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
            If CN.State = ConnectionState.Closed Then CN.Open()
            logCM.ExecuteNonQuery()

            CN.Close()

            Return DS
        Catch ex As Exception
            err = ex
        End Try
        Dim pText As String = ""
        If params IsNot Nothing AndAlso params.Length > 0 Then
            pText = String.Join(",", params.Select(Function(x) ParamText(x)))
        End If
        Throw New Exception("SqlError: " + text + " " + pText, err)
    End Function

    Public Shared Async Function ExecuteDSAsync(CN As SqlConnection, text As String, params As SqlParameter()) As Task(Of DataSet)
        Dim err As Exception = Nothing
        Try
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
                               If CN.State = ConnectionState.Closed Then CN.Open()
                               logCM.ExecuteNonQuery()

                           End Sub).ConfigureAwait(False)

            CN.Close()

            Return DS
        Catch ex As Exception
            err = ex
        End Try
        Dim pText As String = ""
        If params IsNot Nothing AndAlso params.Length > 0 Then
            pText = String.Join(",", params.Select(Function(x) ParamText(x)))
        End If
        Throw New Exception("SqlError: " + text + " " + pText, err)
    End Function

    Public Shared Async Function ExecuteTextDTAsync(CN As SqlConnection, text As String, params As SqlParameter(), Optional writeLog As Boolean = True) As Task(Of DataTable)
        Dim err As Exception = Nothing
        Try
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
                                   If CN.State = ConnectionState.Closed Then CN.Open()
                                   logCM.ExecuteNonQuery()
                               End If
                           End Sub).ConfigureAwait(False)
            CN.Close()

            Return DT
        Catch ex As Exception
            err = ex
        End Try
        Dim pText As String = ""
        If params IsNot Nothing AndAlso params.Length > 0 Then
            pText = String.Join(",", params.Select(Function(x) ParamText(x)))
        End If
        Throw New Exception("SqlError: " + text + " " + pText, err)
    End Function

    Public Shared Async Function ExecuteAsync(CN As SqlConnection, text As String, params As SqlParameter()) As Task(Of Integer)
        Dim err As Exception = Nothing
        Try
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
                If CN.State = ConnectionState.Closed Then CN.Open()
                logCM.ExecuteNonQuery()

                Return ret
            Finally
                CN.Close()
            End Try
        Catch ex As Exception
            err = ex
        End Try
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
                output.Append(" " & P.ParameterName & " = '" & P.Value & "'")
            Else
                output.Append(" " & P.ParameterName & " = " & P.Value)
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
                output.Append(" " & P.ParameterName & " = '" & P.Value & "'")
            Else
                output.Append(" " & P.ParameterName & " = " & P.Value)
            End If
            count += 1
        Next
        Return output.ToString
    End Function
End Class
