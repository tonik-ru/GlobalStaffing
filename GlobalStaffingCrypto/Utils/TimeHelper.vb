Option Strict On

Namespace Utils
    Public Class TimeHelper
        Public Shared Function ConvertToUnixTime(dt As DateTime) As Long
            Return CLng((dt - New DateTime(1970, 1, 1)).TotalMilliseconds)
        End Function

        Public Shared Function ConvertFromUnixTime(val As Long) As DateTime
            Return New DateTime(1970, 1, 1).AddMilliseconds(val)
        End Function
    End Class
End Namespace