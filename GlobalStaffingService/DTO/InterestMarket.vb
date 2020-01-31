Public Class InterestMarket
    Public Sub New(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        name = GlobalStaffing.Common.ConvertString(R("name"))
        typeID = GlobalStaffing.Common.ConvertInteger(R("typeID"))
        accessKey = GlobalStaffing.Common.ConvertString(R("accessKey"))
        secretKeyID = GlobalStaffing.Common.ConvertString(R("secretKeyID"))
        Username = GlobalStaffing.Common.ConvertString(R("Username"))
        Password = GlobalStaffing.Common.ConvertString(R("Password"))

    End Sub

    Public Property ID As Integer
    Public Property name As String
    Public Property typeID As Integer
    Public Property accessKey As String
    Public Property secretKeyID As String
    Public Property Username As String
    Public Property Password As String

    Private _SecretKey As String
    Public ReadOnly Property SecretKey As String
        Get
            If String.IsNullOrEmpty(_SecretKey) Then
                Try
                    _SecretKey = Service1.GetVaultString(secretKeyID)
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception($"Wrong data in secretKeyID column of interestMarket table for record with ID={ID.ToString()}")
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _SecretKey
        End Get
    End Property
End Class
