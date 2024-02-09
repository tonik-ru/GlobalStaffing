<Serializable>
Public Class RegisterInputForBasket
    Public Property wizardStep As eRegisterStep
    Public Property registerKey As String
    Public Property tempID As String
    Public Property inviteData As String
    Public Property phoneDetails As restCommon.PhoneDetail

    Public Property captcha As String

    Public Property emailAddress As String
    Public Property firstName As String
    Public Property lastName As String
    Public Property phoneCountry As String
    Public Property phone As String
    Public Property username As String
    Public Property password As String
    Public Property q1 As Integer
    Public Property q2 As Integer
    Public Property q3 As Integer
    Public Property a1 As String
    Public Property a2 As String
    Public Property a3 As String

    Public Property emailCode As String
    Public Property smsCode As String
End Class


Public Class RegisterInput
    Public Property wizardStep As eRegisterStep
    Public Property registerKey As String
    Public Property tempID As String
    Public Property inviteData As String
    Public Property phoneDetails As restCommon.PhoneDetail

    Public Property captcha As String

    Public Property emailAddress As String
    Public Property firstName As String
    Public Property lastName As String
    Public Property phoneCountry As String
    Public Property phone As String
    Public Property username As String
    Public Property password As String
    Public Property q1 As Integer
    Public Property q2 As Integer
    Public Property q3 As Integer
    Public Property a1 As String
    Public Property a2 As String
    Public Property a3 As String

    Public Property emailCode As String
    Public Property smsCode As String

    Public Function GetObjectForBasket() As RegisterInputForBasket
        Dim output As New RegisterInputForBasket

        output.wizardStep = Me.wizardStep
        output.registerKey = Me.registerKey
        output.tempID = Me.tempID
        output.inviteData = Me.inviteData
        output.phoneDetails = Me.phoneDetails
        output.captcha = Me.captcha
        output.emailAddress = Me.emailAddress
        output.firstName = Me.firstName
        output.lastName = Me.lastName
        output.phoneCountry = Me.phoneCountry
        output.phone = Me.phone
        output.username = Me.username
        output.password = Me.password
        output.q1 = Me.q1
        output.q2 = Me.q2
        output.q3 = Me.q3
        output.a1 = Me.a1
        output.a2 = Me.a2
        output.a3 = Me.a3
        output.emailCode = Me.emailCode
        output.smsCode = Me.smsCode
        output.wizardStep = Me.wizardStep
        Return output
    End Function
End Class


Public Enum eRegisterStep As Integer
    None = 0
    Start = 1
    VerifyCaptcha = 2
    VerifyRegistrationInfo = 3
    Register = 4
End Enum

