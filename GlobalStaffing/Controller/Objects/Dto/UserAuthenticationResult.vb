Public Class UserAuthenticationResult
    'OBSOLETE below are instructions to show  if eventID = 0
    'OBSOLETE when eventID > 0 below are response of which part validated or failed
    Public Property twoFA As Boolean
    Public Property pin As Boolean
    Public Property sms As Boolean
    Public Property email As Boolean
    Public Property question As Boolean
    Public Property pass As Boolean
    Public Property questionList As List(Of String)

    Public Property agreementContent As String

    Public Property eventID As Integer
    Public Property success As Boolean
    Public Property errors As List(Of DataItem)

    Public Property twoFAResult As Boolean
    Public Property pinResult As Boolean
    Public Property smsResult As Boolean
    Public Property emailResult As Boolean
    Public Property questionResult As Boolean
    Public Property passResult As Boolean

    Public Property attempts As Integer

End Class
