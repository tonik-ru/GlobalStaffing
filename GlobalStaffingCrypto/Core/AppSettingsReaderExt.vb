Option Strict On

Imports System.Configuration
Imports System.Runtime.CompilerServices
Imports System.Threading

Namespace Core
    Public Module AppSettingsReaderExt
        <Extension()>
        Public Function GetValue(Of T)(reader As AppSettingsReader, key As String, defaultValue As T) As T
            Try
                Dim v = reader.GetValue(key, GetType(T))
                Return DirectCast(v, T)
            Catch ex As Exception
                Return defaultValue
            End Try
            Return Nothing
        End Function
    End Module
End Namespace