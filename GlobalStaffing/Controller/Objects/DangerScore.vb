<Serializable>
Public Class DangerScore
    Public Property ID As eID
    Public Property CreateDate As DateTime

    Public Sub New()
        CreateDate = Now
    End Sub
    Public Sub New(ID As eID)
        CreateDate = Now
        Me.ID = ID
    End Sub

    Public Function Code() As String
        Return ID.ToString
    End Function
    Public Overrides Function ToString() As String
        Return ID & " - " & ID.ToString
    End Function

    Public Function Value() As Integer
        Select Case ID
            Case eID.fraud100 : Return -120
            Case eID.fraud85 : Return -100
            Case eID.fraud75 : Return -75
            Case eID.fraud40 : Return -50
            Case eID.fraud20 : Return -25
            Case eID.fraud1 : Return 0
            Case eID.fraud0 : Return 50
            Case eID.abuse : Return -50
            Case eID.bot : Return -25
            Case eID.vpn : Return -50
            Case eID.tor : Return -75
            Case eID.velocity0 : Return 50
            Case eID.velocity1 : Return -25
            Case eID.velocity2 : Return -50
            Case eID.velocity3 : Return -100
            Case eID.loginDistance : Return -50
            Case eID.loginDistance2 : Return -75
            Case eID.irreglarHours80 : Return -10
            Case eID.irreglarHours90 : Return -50
            Case eID.newDevice : Return -25
            Case eID.newLocation : Return -25
            Case eID.verificationAttempt : Return -100
            Case eID.securityChanges : Return -25
            Case eID.newProfile : Return -25
            Case eID.avgPayment : Return -25
            Case eID.transfer30 : Return -50
            Case eID.transfer50 : Return -75
            Case eID.transfer90 : Return -125
            Case eID.giftCard : Return -50
            Case eID.giftCardCount : Return -50
            Case eID.notificationsChanges : Return -50
            Case Else : Return 0
        End Select
    End Function

    Public Enum eID
        None = 0
        fraud100 = 1
        fraud85 = 2
        fraud75 = 3
        fraud40 = 4
        fraud20 = 5
        fraud1 = 6
        fraud0 = 7
        abuse = 8
        bot = 9
        vpn = 10
        tor = 11
        velocity0 = 12
        velocity1 = 13
        velocity2 = 14
        velocity3 = 15
        loginDistance = 16
        loginDistance2 = 17
        irreglarHours80 = 18
        irreglarHours90 = 19
        newDevice = 20
        newLocation = 21
        verificationAttempt = 22
        securityChanges = 23
        newProfile = 24
        avgPayment = 25
        transfer30 = 26
        transfer50 = 27
        transfer90 = 28
        giftCard = 29
        giftCardCount = 30
        notificationsChanges = 31
    End Enum
End Class
