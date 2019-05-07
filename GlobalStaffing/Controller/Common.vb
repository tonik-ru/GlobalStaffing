Public Class Common
    Shared Function ConvertBoolean(ByVal DBField As Object) As Boolean
        If DBField Is Nothing OrElse DBField Is System.DBNull.Value OrElse DBField.ToString = "0" OrElse DBField.ToString().ToLower() = "false" OrElse DBField.ToString = "" Then
            Return False
        Else
            Return True
        End If
    End Function
    Public Shared Function ConvertInteger(ByVal DBField As Object) As Integer
        If DBField Is Nothing OrElse DBField Is System.DBNull.Value OrElse DBField.ToString = "0" OrElse DBField.ToString = "" Then
            Return 0
        Else
            Return Val(DBField)
        End If
    End Function
    Public Shared Function ConvertLong(ByVal DBField As Object) As Long
        If DBField Is Nothing OrElse DBField Is System.DBNull.Value OrElse DBField.ToString = "0" OrElse DBField.ToString = "" Then
            Return 0
        Else
            Return DBField
        End If
    End Function

    Public Shared Function ConvertShort(ByVal DBField As Object) As Short
        If DBField Is Nothing OrElse DBField Is System.DBNull.Value OrElse DBField.ToString = "0" OrElse DBField.ToString = "" Then
            Return 0
        Else
            Return DBField
        End If
    End Function
    Shared Function ConvertNumeric(ByVal DBField As Object) As Double
        If DBField Is Nothing OrElse DBField Is System.DBNull.Value OrElse DBField.ToString = "0" OrElse DBField.ToString = "" Then
            Return 0
        Else
            Return System.Convert.ToDouble(DBField)
        End If
    End Function

    Shared Function ConvertDecimal(ByVal DBField As Object) As Decimal
        If DBField Is Nothing OrElse DBField Is System.DBNull.Value OrElse DBField.ToString = "0" OrElse DBField.ToString = "" Then
            Return 0
        Else
            Return System.Convert.ToDecimal(DBField)
        End If
    End Function

    Shared Function ConvertString(ByVal DBField As Object) As String
        If DBField Is Nothing OrElse DBField Is System.DBNull.Value OrElse DBField Is Nothing Then
            Return ""
        Else
            Return System.Convert.ToString(DBField)
        End If
    End Function
    Public Shared Function ConvertByte(ByVal DBField As Object) As Byte
        If DBField Is Nothing OrElse DBField Is System.DBNull.Value OrElse DBField.ToString = "0" OrElse DBField.ToString = "" Then
            Return 0
        Else
            Return DBField
        End If
    End Function

    Shared Function ConvertDate(ByVal DBField As Object) As DateTime
        If DBField Is Nothing OrElse DBField Is System.DBNull.Value Then
            Return Nothing
        Else
            Return System.Convert.ToDateTime(DBField)
        End If
    End Function
End Class
