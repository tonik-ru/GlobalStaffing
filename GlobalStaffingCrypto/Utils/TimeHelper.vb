Option Strict On

Namespace Utils
    Public Class TimeHelper
        Public Shared Function ConvertToUnixTime(dt As DateTime) As Long
            If dt.Year <= 1970 Then Return 0
            Return CLng((dt - New DateTime(1970, 1, 1)).TotalMilliseconds)
        End Function

        Public Shared Function ConvertFromUnixTime(val As Long) As DateTime
            Return New DateTime(1970, 1, 1).AddMilliseconds(val)
        End Function

        Public Shared Function ConvertFromMicroseconds(val As Long) As DateTime
            Return New DateTime(1970, 1, 1).AddMilliseconds(val / 1000)
        End Function

        Public Shared Function ConvertFromUnixSeconds(val As Long) As DateTime
            Return New DateTime(1970, 1, 1).AddSeconds(val)
        End Function
    End Class
End Namespace