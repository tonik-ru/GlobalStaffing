Public Class Common
    Shared Function ConvertBoolean(ByVal DBField As Object) As Boolean
        If DBField Is Nothing OrElse DBField Is System.DBNull.Value OrElse DBField.ToString = "0" OrElse DBField.ToString().ToLower() = "false" OrElse DBField.ToString = "" Then
            Return False
        Else
            Return True
        End If
    End Function
    Public Shared Function ConvertInteger(ByVal DBField As Object, Optional nullValue As Integer = 0) As Integer
        If DBField Is Nothing OrElse DBField Is System.DBNull.Value OrElse DBField.ToString = "" Then
            Return nullValue
        ElseIf DBField.ToString = "0" Then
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

    Shared Function ConvertDecimal(ByVal DBField As Object, Optional nullValue As Decimal = 0) As Decimal
        If DBField Is Nothing OrElse Convert.IsDBNull(DBField) OrElse DBField.ToString = "" Then
            Return nullValue
        ElseIf DBField.ToString = "0" Then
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
        If DBField Is Nothing OrElse DBField Is System.DBNull.Value OrElse String.IsNullOrEmpty(DBField) Then
            Return Nothing
        Else
            Return System.Convert.ToDateTime(DBField)
        End If
    End Function


    Friend Shared Function Key() As String
        Dim i As Integer
        Dim chars As ArrayList = New ArrayList

        Dim str As String() = {"?", "F", "1", "i", "R", "s", "5", "t", "s", "H", "i", "8", "e", "L", "d", "@"}
        For i = 0 To str.Length - 1
            If Val(str(i)) < 10 Then
                chars.Add(str(i))
            End If
        Next
        Return String.Join("", CType(chars.ToArray(GetType(String)), String()))
    End Function

    Public Shared Function Encrypt(ByVal Value As String) As String
        Return Encryptor.EncryptString128Bit(Value, Key)
    End Function

    Public Shared Function Decrypt(ByVal Value As String) As String
        Return Encryptor.DecryptString128Bit(Value, Key)
    End Function



    Public Shared Function ValidatePassword(ByVal pwd As String, Optional ByVal minLength As Integer = 8, Optional ByVal numUpper As Integer = 1, Optional ByVal numLower As Integer = 1, Optional ByVal numNumbers As Integer = 1, Optional ByVal numSpecial As Integer = 0) As Boolean

        ' Replace [A-Z] with \p{Lu}, to allow for Unicode uppercase letters.
        Dim upper As New System.Text.RegularExpressions.Regex("[A-Z]")
        Dim lower As New System.Text.RegularExpressions.Regex("[a-z]")
        Dim number As New System.Text.RegularExpressions.Regex("[0-9]")
        ' Special is "none of the above".
        Dim special As New System.Text.RegularExpressions.Regex("[^a-zA-Z0-9]")

        ' Check the length.
        If Len(pwd) < minLength Then Return False
        ' Check for minimum number of occurrences.
        If upper.Matches(pwd).Count < numUpper Then Return False
        If lower.Matches(pwd).Count < numLower Then Return False
        If number.Matches(pwd).Count < numNumbers Then Return False
        If special.Matches(pwd).Count < numSpecial Then Return False

        ' Passed all checks.
        Return True
    End Function


    Public Shared Function isValidEmailPattern(ByVal Email As String) As Boolean
        Dim regEx As Regex

        regEx = New Regex("^((?>[a-zA-Z\d!#$%&'*+\-/=?^_`{|}~]+\x20*|""((?=[\x01-\x7f])[^""\\]|\\[\x01-\x7f])*""\x20*)*(?<angle><))?((?!\.)(?>\.?[a-zA-Z\d!#$%&'*+\-/=?^_`{|}~]+)+|""((?=[\x01-\x7f])[^""\\]|\\[\x01-\x7f])*"")@(((?!-)[a-zA-Z\d\-]+(?<!-)\.)+[a-zA-Z]{2,}|\[(((?(?<!\[)\.)(25[0-5]|2[0-4]\d|[01]?\d?\d)){4}|[a-zA-Z\d\-]*[a-zA-Z\d]:((?=[\x01-\x7f])[^\\\[\]]|\\[\x01-\x7f])+)\])(?(angle)>)$", RegexOptions.IgnoreCase)

        Return regEx.IsMatch(Email)
    End Function


    Public Shared Function isValidEthAddress(address As String) As Boolean
        If Regex.IsMatch(address, "^(0x)?[0-9a-f]{40}$", RegexOptions.IgnoreCase) Then
            Return True
        Else
            Return False
        End If
        'If Regex.IsMatch(address, "^(0x)?[0-9a-f]{40}$") OrElse Regex.IsMatch(address, "^(0x)?[0-9A-F]{40}$") Then
        '    Return True
        'Else
        ' next code is originated from js
        '    // Check each case
        '    address = address.replace('0x','');
        '    var addressHash = sha3(address.toLowerCase());
        '    for (var i = 0; i < 40; i++ ) {
        '        // the nth letter should be uppercase if the nth digit of casemap is 1
        '        if ((parseInt(addressHash[i], 16) > 7 && address[i].toUpperCase() !== address[i]) || (parseInt(addressHash[i], 16) <= 7 && address[i].toLowerCase() !== address[i])) {
        '            return false;
        '        }
        '    }
        '    return true;

        'End If
    End Function
End Class
