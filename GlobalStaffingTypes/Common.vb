Imports System.Configuration
Imports System.Drawing
Imports System.Text.RegularExpressions
Imports VaultClient
Imports System.Web
Imports Soss.Client
Imports VaultClient.Vault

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

    Public Shared Function ConvertULong(ByVal DBField As Object) As ULong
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
        If DBField Is Nothing OrElse DBField Is System.DBNull.Value Then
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
            Return DateTime.MinValue
        Else
            Return System.Convert.ToDateTime(DBField)
        End If
    End Function

    Shared Function TransformToMoney(Text As String) As Decimal
        If String.IsNullOrEmpty(Text) OrElse Text.Trim = "" Then
            Return 0
        End If
        Dim value = Regex.Replace(Text, "[^-?0-9]+", "")
        Return Val(value) / 100
    End Function

    Public Shared Function Key() As String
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
    <Obsolete("Use isValidCoinAddress with CryptoCoin parameter instead")>
    Public Shared Function isValidCoinAddress(CoinCode As String, address As String) As Boolean
        If CoinCode.ToLower = "btc" Then
            Return isValidBtcAddress(address)
        Else
            Return isValidEthAddress(address)
        End If
    End Function
    Public Shared Function isValidCoinAddress(Coin As GlobalStaffingCrypto.CryptoCoin, address As String) As Boolean
        If Coin.isBtcBlockchain Then
            Return isValidBtcAddress(address)
        ElseIf Coin.isEthBlockchain OrElse Coin.isbbEthBlockchain Then
            Return isValidEthAddress(address)
        ElseIf Coin.isTronBlockchain Then
            'Return isValidTronAddress(address)
            Return False
        Else Return False
        End If
    End Function

    Public Shared Function isValidBtcAddress(address As String) As Boolean
        Try
            If address.Length < 26 OrElse address.Length > 35 Then Throw New Exception("wrong length")
            Dim decoded = DecodeBase58(address)
            Dim d1 = Hash(SubArray(decoded, 0, 21))
            Dim d2 = Hash(d1)
            If (Not SubArray(decoded, 21, 4).SequenceEqual(SubArray(d2, 0, 4))) Then Throw New Exception("bad digest")
            Return True
        Catch ex As Exception
            ex.ToString()
        End Try
        Return False
    End Function
    Const Alphabet As String = "123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz"
    Const Size As Integer = 25

    Private Shared Function DecodeBase58(input As String) As Byte()
        Dim output = New Byte(Size - 1) {}
        For Each t In input
            Dim p = Alphabet.IndexOf(t)
            If p = -1 Then Throw New Exception("invalid character found")
            For j As Integer = Size - 1 To 0 Step -1
                p += 58 * output(j)
                output(j) = CByte(p Mod 256)
                p \= 256
            Next
            If p <> 0 Then Throw New Exception("address too long")
        Next
        Return output
    End Function
    Private Shared Function Hash(bytes As Byte()) As Byte()
        Dim hasher As New System.Security.Cryptography.SHA256Managed()
        Return hasher.ComputeHash(bytes)
    End Function

    Public Shared Function SubArray(Data As Byte(), index As Integer, length As Integer) As Byte()
        Dim result = New Byte(length - 1) {}
        Array.Copy(Data, index, result, 0, length)
        Return result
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


    Public Shared Function OverlayTextToImage(ByVal img As Image, ByVal OverlayText As String, ByVal OverlayFont As Font,
                ByVal OverlayColor As Color, ByVal AddAlpha As Boolean, ByVal AddShadow As Boolean,
                ByVal Position As Drawing.ContentAlignment, ByVal PercentFill As Single) As Bitmap

        If OverlayText > "" AndAlso PercentFill > 0 Then
            ' create bitmap and graphics used for drawing
            ' "clone" image but use 24RGB format
            Dim bmp As New Bitmap(img.Width, img.Height, Drawing.Imaging.PixelFormat.Format32bppArgb)
            Dim g As Graphics = Graphics.FromImage(bmp)
            g.DrawImage(img, 0, 0)

            Dim alpha As Integer = 255
            If AddAlpha Then
                ' Compute transparency: Longer text should be less transparent or it gets lost.
                alpha = 90 + (OverlayText.Length * 2)
                If alpha >= 255 Then alpha = 255
            End If
            ' Create the brush based on the color and alpha
            Dim b As New SolidBrush(Color.FromArgb(alpha, OverlayColor))

            ' Measure the text to render (unscaled, unwrapped)
            Dim strFormat As StringFormat = StringFormat.GenericTypographic
            Dim s As SizeF = g.MeasureString(OverlayText, OverlayFont, 100000, strFormat)

            ' Enlarge font to specified fill (estimated by AREA)
            Dim zoom As Single = CSng(Math.Sqrt((CDbl(img.Width * img.Height) * PercentFill) / CDbl(s.Width * s.Height)))
            Dim sty As FontStyle = OverlayFont.Style
            Dim f As New Font(OverlayFont.FontFamily, CSng(OverlayFont.Size) * zoom, sty)
            Console.WriteLine("Starting Zoom: " & zoom & ", Font Size: " & f.Size & ", Alpha: " & alpha)

            ' Measure using new font size, allow to wrap as needed.
            ' Could rotate the overlay at a 30-45 deg. angle (trig would give correct angle).
            ' Of course, then the area covered would be less than "straight" text.
            ' I'll leave those calculations for someone else....
            Dim charFit, linesFit As Integer
            Dim SQRTFill As Single = CSng(Math.Sqrt(PercentFill))
            strFormat.FormatFlags = StringFormatFlags.NoClip 'Or StringFormatFlags.LineLimit 'Or StringFormatFlags.MeasureTrailingSpaces
            strFormat.Trimming = StringTrimming.Word
            Dim layout As New SizeF(CSng(img.Width) * SQRTFill, CSng(img.Height) * 1.5!) ' fit to width, allow height to go over
            Console.WriteLine("Target size: " & layout.Width & ", " & layout.Height)
            s = g.MeasureString(OverlayText, f, layout, strFormat, charFit, linesFit)

            ' Reduce size until it actually fits...
            ' Most text only has to be reduced 1 or 2 times.
            Do Until s.Height <= CSng(img.Height) * SQRTFill AndAlso s.Width <= layout.Width
                Console.WriteLine("Reducing font size: area required = " & s.Width & ", " & s.Height)
                zoom = Math.Max(s.Height / (CSng(img.Height) * SQRTFill), s.Width / layout.Width)
                zoom = f.Size / zoom
                If zoom > 16 Then zoom = CSng(Math.Floor(zoom)) ' use a whole number to reduce "jaggies"
                If zoom >= f.Size Then zoom -= 1
                f = New Font(OverlayFont.FontFamily, zoom, sty)
                s = g.MeasureString(OverlayText, f, layout, strFormat, charFit, linesFit)
                If zoom <= 1 Then Exit Do ' bail
            Loop
            Console.WriteLine("Final Font Size: " & f.Size & ", area: " & s.Width & ", " & s.Height)

            ' Determine draw area based on placement
            Dim rect As RectangleF
            Select Case Position
                Case ContentAlignment.TopLeft ' =1
                    rect = New RectangleF(f.Size * 0.15!,
                            (f.Size * 0.1!),
                            layout.Width,
                            CSng(img.Height) * SQRTFill)
                Case ContentAlignment.TopCenter ' =2
                    rect = New RectangleF((bmp.Width - s.Width) / 2,
                            (f.Size * 0.1!),
                            layout.Width,
                            CSng(img.Height) * SQRTFill)
                Case ContentAlignment.TopRight ' =4
                    rect = New RectangleF((bmp.Width - s.Width) - (f.Size * 0.1!),
                            (f.Size * 0.1!),
                            layout.Width,
                            CSng(img.Height) * SQRTFill)
                Case ContentAlignment.MiddleLeft ' =16  huh?  where's 8?
                    rect = New RectangleF(f.Size * 0.15!,
                            (bmp.Height - s.Height) / 2,
                            layout.Width,
                            CSng(img.Height) * SQRTFill)
                Case ContentAlignment.MiddleCenter ' =32
                    rect = New RectangleF((bmp.Width - s.Width) / 2,
                            (bmp.Height - s.Height) / 2,
                            layout.Width,
                            CSng(img.Height) * SQRTFill)
                Case ContentAlignment.MiddleRight '=64
                    rect = New RectangleF((bmp.Width - s.Width) - (f.Size * 0.1!),
                            (bmp.Height - s.Height) / 2,
                            layout.Width,
                            CSng(img.Height) * SQRTFill)
                Case ContentAlignment.BottomLeft ' =256  and 128?
                    rect = New RectangleF(f.Size * 0.15!,
                            (bmp.Height - s.Height) - (f.Size * 0.1!),
                            layout.Width,
                            CSng(img.Height) * SQRTFill)
                Case ContentAlignment.BottomCenter ' =512
                    rect = New RectangleF((bmp.Width - s.Width) / 2,
                            (bmp.Height - s.Height) - (f.Size * 0.1!),
                            layout.Width,
                            CSng(img.Height) * SQRTFill)
                Case ContentAlignment.BottomRight ' =1024
                    rect = New RectangleF((bmp.Width - s.Width) - (f.Size * 0.1!),
                            (bmp.Height - s.Height) - (f.Size * 0.1!),
                            layout.Width,
                            CSng(img.Height) * SQRTFill)
            End Select

            ' Add rendering hint (thx to Thomas)
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias

            If AddShadow Then
                ' Add "drop shadow" at half transparency and offset by 1/10 font size
                Dim shadow As New SolidBrush(Color.FromArgb(CInt(alpha / 2), OverlayColor))
                Dim sRect As New RectangleF(rect.X - (f.Size * 0.1!), rect.Y - (f.Size * 0.1!), rect.Width, rect.Height)
                g.DrawString(OverlayText, f, shadow, sRect, strFormat)
            End If

            ' Finally, draw centered text!
            g.DrawString(OverlayText, f, b, rect, strFormat)

            ' clean-up
            g.Dispose()
            b.Dispose()
            f.Dispose()
            Return bmp
        Else
            ' nothing to overlay!  regurgitate image
            Return New Bitmap(img)
        End If
    End Function

    Public Shared Function DateTextRange(Dt) As String
        Dim fromDt As DateTime
        Dim toDt As DateTime
        If Dt < Now Then
            fromDt = Dt
            toDt = Now
        Else
            fromDt = Now
            toDt = Dt
        End If

        Dim span = toDt.Subtract(fromDt)
        If span.TotalMinutes = 0 Then
            Return ""
        Else
            If span.TotalDays > 1 Then
                Return Math.Floor(span.TotalDays) & "d " & Math.Round(span.TotalHours - (Math.Floor(span.TotalDays) * 24)) & "h"
            Else
                Return Math.Floor(span.TotalHours) & "h " & Math.Round(span.TotalMinutes - (Math.Floor(span.TotalHours) * 60)) & "m"
            End If
        End If
    End Function
    Public Shared Function DateText(Dt As DateTime, Optional ShowTime As Integer = 0) As String
        If Dt > Today AndAlso Dt < Today.AddDays(1) Then
            If ShowTime = 1 Then 'absoulte
                Return "Today at " & Dt.ToShortTimeString
            ElseIf ShowTime = 2 Then 'range
                If Dt > Now Then
                    Dim range As TimeSpan = Dt.Subtract(Today)
                    If range.TotalHours > 2 Then
                        Return "Today in " & CInt(range.TotalHours) & " hrs"
                    ElseIf range.TotalHours > 0 Then
                        Return "Today in " & CInt(range.TotalHours) & " hrs " & range.TotalMinutes - (range.TotalHours * 60) & " min"
                    Else
                        Return "Today in " & CInt(range.TotalMinutes) & " min"
                    End If
                Else
                    Dim range As TimeSpan = Now.Subtract(Dt)
                    If range.TotalHours > 2 Then
                        Return CInt(range.TotalHours) & " hrs ago"
                    ElseIf range.TotalHours > 1 Then
                        Return CInt(range.TotalHours) & " hrs and " & range.TotalMinutes - (range.TotalHours * 60) & " min ago"
                    ElseIf range.TotalMinutes > 1 Then
                        Return CInt(range.TotalMinutes) & " min ago"
                    Else
                        Return " few sec ago"
                    End If
                End If
            Else
                Return "Today"
            End If
        ElseIf Dt < Today AndAlso Dt > Today.AddDays(-1) Then
            If ShowTime Then
                Return "Yesterday at " & Dt.ToShortTimeString
            Else
                Return "Yesterday"
            End If
        ElseIf Dt < Today Then
            Return CInt(Today.Subtract(Dt).TotalDays) & " days ago"
        ElseIf Dt >= Today.AddDays(2) Then
            Return "In " & CInt(Dt.Subtract(Today).TotalDays) & " days"
        ElseIf Dt >= Today.AddDays(1) Then
            If ShowTime = 1 Then 'absoulte
                Return "Tomorrow at " & Dt.ToShortTimeString
            ElseIf ShowTime = 2 Then 'range
                Dim range As TimeSpan = Dt.Subtract(Today)
                If range.TotalHours > 2 Then
                    Return "Tomorrow in " & range.TotalHours & " hrs"
                ElseIf range.TotalHours > 0 Then
                    Return "Tomorrow in " & range.TotalHours & " hrs " & range.TotalMinutes - (range.TotalHours * 60) & " min"
                Else
                    Return "Tomorrow in " & range.TotalMinutes & " min"
                End If
            Else
                Return "Tomorrow"
            End If
        Else
            Return "Unknown"
        End If
    End Function

    Public Const VaultCacheName As String = "GSVault"

    Private Shared sharedLock As New Object

    Private Shared vaultLock As New Threading.SemaphoreSlim(5, 5)

    Public Shared Async Function GetVaultStringAsync(keyID As String) As Task(Of String)
        Dim ret As String = ""
        If String.IsNullOrEmpty(keyID) = False Then
            If Not Await vaultLock.WaitAsync(15000).ConfigureAwait(False) Then
                Throw New Exception("Error getting Vault lock")
            End If
            Try

                Dim key As String = "vault" & keyID
                Dim cache As NamedCache = CacheFactory.GetCache(VaultCacheName)
                ret = TryCast(cache.Retrieve(key, False), String)
                If ret Is Nothing Then
                    Dim doPoll As Boolean = False
                    Try
                        cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                        Try
                            Dim vault As New DataManager(Nothing) With {
                                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}
                            Dim sKey = New StorageKey(keyID)
                            Dim data As String
                            Try
                                data = Await vault.GetStringAsync(sKey).ConfigureAwait(False)
                            Catch ex As Exception
                                data = Nothing
                            End Try
                            If data Is Nothing Then
                                data = Await vault.GetStringAsync(sKey).ConfigureAwait(False)
                            End If
                            ret = Encrypt(data)

                            cache.Insert(key, ret, New CreatePolicy(10, False), True, False)

                        Catch ex As Exception
                            Throw New Exception("Populate Cache Error", ex)
                        Finally
                            cache.Remove("lock-" & key)
                        End Try
                    Catch ex As Soss.Client.ObjectExistsException
                        doPoll = True
                    Catch ex As Exception
                        Throw New Exception("Error getting Vault String", ex)
                    End Try
                    If doPoll Then ret = TryCast(Await PollForCachedObjAsync(key), String)

                End If
            Finally
                vaultLock.Release()
            End Try

        End If
        If String.IsNullOrEmpty(ret) Then
            Return ret
        End If
        Return Decrypt(ret)
    End Function

    Public Shared Async Function SaveVaultStringAsync(data As String) As Task(Of IStorageKey)
        If String.IsNullOrEmpty(data) Then Return Nothing
        Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}
        Return Await vault.AddStringAsync(data, Date.MinValue, eTimeLimitType.NoLimit)
    End Function

    Public Shared Async Function PollForCachedObjAsync(key As String) As Threading.Tasks.Task(Of Object)
        Const POLLING_ATTEMPTS As Integer = 300
        Const SLEEP_INTERVAL_MS As Integer = 100

        Dim obj As Object = Nothing
        Dim cache As NamedCache = CacheFactory.GetCache(VaultCacheName)

        For i As Integer = 0 To POLLING_ATTEMPTS
            Await Task.Delay(SLEEP_INTERVAL_MS).ConfigureAwait(False)
            obj = cache.Retrieve(key, False)
            If obj IsNot Nothing Then
                Return obj
            End If
        Next

        'Log(Store, "Object Poll Failed. Key:  " & key)

        Return Nothing
    End Function

    Public Shared Function FormatAmount(CoinCode As String, Amount As Decimal) As String
        Select Case CoinCode.ToUpper
            Case "USD", "USDC", "USDT"
                Return FormatCurrency(Amount)
            Case "BTC", "ETH"
                Return Amount & " " & CoinCode
            Case Else
                Return "--"
        End Select
    End Function
End Class
