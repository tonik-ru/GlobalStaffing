<Serializable()>
Public Class User
    Public Property ID As Integer
    Public Property Username As String
    Public Property Fname As String
    Public Property Lname As String
    Public Property TwoFactorKeyID As String
    Public Property ResetPassRequired As Boolean
    Public Property AllowTransfer As Boolean
    Public Property AllowProfiles As Boolean
    Public Property AllowInvoices As Boolean
    Public Property AllowInternalInvoices As Boolean
    Public Property AllowUsers As Boolean

    Public Property SuperUser As Boolean
End Class
