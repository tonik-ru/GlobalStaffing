Option Strict On
Imports System.IO
Imports System.Security.Cryptography

Namespace Biz.Services
    Public Class HashTools
        Public Shared Function GetHash(bytes As Byte()) As Byte()
            Using ms = New MemoryStream()
                ms.Write(bytes, 0, bytes.Length)
                Dim hasher = SHA256.Create()
                Dim hashBytes = hasher.ComputeHash(ms.ToArray())
                Return hashBytes
            End Using
        End Function
    End Class
End Namespace