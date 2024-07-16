Namespace Objects.Dto.Mpc

    Public Class WalletKeyDto
        Public Property Address As String
        Public Property PublicKey As String
        Public Property SecretKey As String
        Public Property BackupKeys As List(Of WalletBackupKey)
    End Class

    Public Class WalletBackupKey
        Public Property PartyNum As Integer
        Public Property SecretKeyEnc As String
        Public Property EncryptionKeys As String()
    End Class
End Namespace