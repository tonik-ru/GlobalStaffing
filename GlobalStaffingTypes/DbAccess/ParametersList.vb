Option Strict On
Imports System.Data.SqlClient

Namespace DbAccess
    Public Class ParametersList
        Public Property ParamsList As List(Of SqlParameter) = New List(Of SqlParameter)()

        Public Sub New()

        End Sub

        Public Function ToArray() As SqlParameter()
            Return ParamsList.ToArray()
        End Function

        Public Function Add(name As String, value As Object) As ParametersList
            ParamsList.Add(New SqlParameter(name, value))
            Return Me
        End Function

        Public Shared Function Create(name As String, value As Object) As ParametersList
            Dim lst = New ParametersList()
            lst.Add(name, value)
            Return lst
        End Function

        Public Shared Widening Operator CType(d As ParametersList) As SqlParameter()
            Return d.ToArray()
        End Operator
    End Class
End Namespace