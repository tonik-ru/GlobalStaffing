Imports VaultClient

<Serializable()>
Public Class User
    Private _TwoFactorKey As String
    Public Property ID As Integer
    Public Property Username As String
    Public Property Password As String
    Public Property Pin As String
    Public Property Fname As String
    Public Property Lname As String
    Public Property TwoFactorKeyID As String
    Public Property ResetPassRequired As Boolean

    Public Property SuperUser As Boolean

    Public Property TwoFactorKey As String
        Get
            If TwoFactorKeyID <> "" AndAlso _TwoFactorKey = "" Then
                Dim vault As New DataManager(Nothing) With {
                  .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                  .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                  .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                _TwoFactorKey = vault.GetString(0, New VaultClient.StorageKey(TwoFactorKeyID))
            End If
            Return _TwoFactorKey
        End Get
        Set(value As String)
            _TwoFactorKey = value
        End Set
    End Property

End Class
