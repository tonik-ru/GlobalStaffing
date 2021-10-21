Public Class RegisterInput
    Public Property wizardStep As eRegisterStep
    Public Property registerKey As String
    Public Property tempID As String

    Public Property inviteData As String
    Public Property captcha As String

    Public Property emailAddress As String
    Public Property firstName As String
    Public Property lastName As String
    Public Property phoneCountry As String
    Public Property phone As String
    Public Property username As String
    Public Property password As String
    Public Property phoneDetails As siteKyc.PhoneDetail
    Public Property q1 As Integer
    Public Property q2 As Integer
    Public Property q3 As Integer
    Public Property a1 As String
    Public Property a2 As String
    Public Property a3 As String

    Public Property emailCode As String
    Public Property smsCode As String
End Class


Public Enum eRegisterStep As Integer
    None = 0
    Start = 1
    VerifyCaptcha = 2
    VerifyRegistrationInfo = 3
    Register = 4
End Enum

<Serializable>
Public Class RegisterInputForBasket
    Inherits RegisterInput
End Class
