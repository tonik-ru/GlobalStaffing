Option Strict On
Imports System.Threading.Tasks
Imports System.Net
Imports System.Threading
Imports GlobalStaffingCrypto.Core

Namespace Biz.Services.Rates
    Public Class HttpHelper
        Public Shared Function ParseProxyRawString(rawProxy As String) As WebProxy
            If String.IsNullOrEmpty(rawProxy) Then Return Nothing

            Dim parts = rawProxy.Split(":"c)
            Dim creds = New NetworkCredential(parts(2), parts(3))
            Dim proxy = New WebProxy(parts(0) & ":" & parts(1)) With {.Credentials = creds}
            Return proxy
        End Function
    End Class
End Namespace