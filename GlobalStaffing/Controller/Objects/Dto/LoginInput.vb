Imports Fido2NetLib

Public Class LoginInput
    Public Property userid As String
    Public Property pass As String
    Public Property captcha As String
    Public Property inviteData As String
    Public Property fingerprint As String
    Public Property lad As String
    Public Property lauc As String
    Public Property lld As String

    Public Property customerID As Integer
    Public Property switchC As String

    Public Property passr As String 'pass reset code
    Public Property passn As String 'new pass
    Public Property twoFArr As String '2fa reset code
    Public Property twoFA As String
    Public Property twoFAr As Boolean  'remember 2fa
    Public Property biometric As AuthenticatorAssertionRawResponse
    Public Property emailAddress As String
    Public Property qr As String 'questions reset code
    Public Property q1 As Integer
    Public Property q2 As Integer
    Public Property q3 As Integer
    Public Property a1 As String
    Public Property a2 As String
    Public Property a3 As String


    Public Property authentication As UserAuthenticationInput
    Public Property tempData As String 'temporary link for user to login
    Public Property tempPass As String 'new password to replace
End Class
