Public Class LoginResult
    Public Property status As eLoginStatus
    Public Property errors As List(Of DataItem)
    Public Property waitingURL As String
    Public captcha As Boolean
    Public Property captchaKey As String
    Public block As Boolean
    Public Property data As Object
    Public Property lookup As Dictionary(Of String, List(Of LookupItem))
    Public Property lauc As String
    Public Property lld As String
    Public Property lad As String

    Public Property authentication As UserAuthenticationResult
End Class

Public Enum eLoginStatus As Integer
    None = 0
    Success = 200
    needLAD = 1
    need2fa = 20
    passReset = 30
    missingQuestions = 35
    chooseCustomer = 38
    needKYC = 42
End Enum
