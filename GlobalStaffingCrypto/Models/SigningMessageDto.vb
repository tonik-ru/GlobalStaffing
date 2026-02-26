Public Class SigningMessageDto
    Public Property NeedToSignMessage As Boolean
    Public Property MessageHash As Byte()
    Public Property MessageSign As SignatureResult
End Class