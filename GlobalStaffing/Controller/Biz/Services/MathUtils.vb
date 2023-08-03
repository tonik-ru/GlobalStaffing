Option Strict On

Namespace Biz.Services
    Public Class MathUtils
        Public Shared Function TruncateAmount(amount As Decimal, decimals As Integer) As Decimal
            Return Math.Truncate(amount * CDec(Math.Pow(10, decimals))) / CDec(Math.Pow(10, decimals))
        End Function

    End Class
End Namespace