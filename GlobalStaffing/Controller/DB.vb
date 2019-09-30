Imports System.Data.SqlClient
Imports System.Threading.Tasks

Public Class DB
    Public Shared Function ExecuteDT(CN As SqlConnection, text As String, params As SqlParameter()) As DataTable
        Dim CM As New SqlCommand(text, CN)
        CM.CommandType = CommandType.StoredProcedure
        If params IsNot Nothing Then CM.Parameters.AddRange(params)

        Dim DA As New SqlDataAdapter(CM)
        Dim DT As New DataTable
        DA.Fill(DT)
        CN.Close()

        Return DT
    End Function

    Public Shared Async Function ExecuteDTAsync(CN As SqlConnection, text As String, params As SqlParameter()) As Task(Of DataTable)
        Dim CM As New SqlCommand(text, CN)
        CM.CommandType = CommandType.StoredProcedure
        If params IsNot Nothing Then CM.Parameters.AddRange(params)

        Dim DA As New SqlDataAdapter(CM)
        Dim DT As New DataTable
        Await Task.Run(Sub()
                           DA.Fill(DT)
                       End Sub).ConfigureAwait(False)
        CN.Close()

        Return DT
    End Function

    Public Shared Function ExecuteDS(CN As SqlConnection, text As String, params As SqlParameter()) As DataSet
        Dim CM As New SqlCommand(text, CN)
        CM.CommandType = CommandType.StoredProcedure
        If params IsNot Nothing Then CM.Parameters.AddRange(params)

        Dim DA As New SqlDataAdapter(CM)
        Dim DS As New DataSet
        DA.Fill(DS)
        CN.Close()

        Return DS
    End Function

    Public Shared Async Function ExecuteDSAsync(CN As SqlConnection, text As String, params As SqlParameter()) As Task(Of DataSet)
        Dim CM As New SqlCommand(text, CN)
        CM.CommandType = CommandType.StoredProcedure
        If params IsNot Nothing Then CM.Parameters.AddRange(params)

        Dim DA As New SqlDataAdapter(CM)
        Dim DS As New DataSet

        Await Task.Run(Sub()
                           DA.Fill(DS)
                       End Sub).ConfigureAwait(False)

        CN.Close()

        Return DS
    End Function

    Public Shared Async Function ExecuteAsync(CN As SqlConnection, text As String, params As SqlParameter()) As Task(Of Integer)
        If CN.State <> ConnectionState.Open Then
            Await CN.OpenAsync().ConfigureAwait(False)
        End If
        Try
            Dim CM As New SqlCommand(text, CN)
            CM.CommandType = CommandType.StoredProcedure
            If params IsNot Nothing Then CM.Parameters.AddRange(params)
            Return Await CM.ExecuteNonQueryAsync().ConfigureAwait(False)
        Finally
            CN.Close()
        End Try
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
