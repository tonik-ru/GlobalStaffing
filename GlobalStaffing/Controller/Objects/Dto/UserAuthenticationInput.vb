Imports Fido2NetLib

Public Class UserAuthenticationInput
    Public Property eventID As Integer

    Public Property twoFA As String
    Public Property biometric As AuthenticatorAssertionRawResponse
    Public Property pin As String
    Public Property sms As String
    Public Property email As String
    Public Property q1 As String
    Public Property q2 As String
    Public Property q3 As String
    Public Property pass As String

    Public Property agreement As Boolean
End Class
