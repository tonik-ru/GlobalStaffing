Public Class saveProfileInput
    Public Property data As ProfileViewFull
    Public Property getQBurl As Boolean
    Public Property spritz As SpritzInput
End Class

Public Class SpritzInput
    Public Property institutionId As String
    Public Property accountNumber As String


    Public Property holder As String
    Public Property subType As Integer
    Public Property routingNumber As String
    Public Property ownedByUser As Boolean
End Class