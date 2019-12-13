Public Class CustomerAccount
    Public Sub New(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        customerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
        typeID = GlobalStaffing.Common.ConvertInteger(R("typeID"))
        name = GlobalStaffing.Common.ConvertString(R("name"))
        address = GlobalStaffing.Common.ConvertString(R("address"))
        privateKeyID = GlobalStaffing.Common.ConvertString(R("privateKeyID"))
        signerKeyID = GlobalStaffing.Common.ConvertString(R("signerKeyID"))
        lastBlock = GlobalStaffing.Common.ConvertLong(R("lastBlock"))
    End Sub

    Public Property ID As Integer
    Public Property customerID As Integer
    Public Property typeID As Integer
    Public Property name As String
    Public Property address As String
    Private privateKeyID As String
    Private _PrivateKey As String
    Private signerKeyID As String
    Private _SignerKey As String
    Public Property lastBlock As ULong

    Public ReadOnly Property PrivateKey As String
        Get
            If String.IsNullOrEmpty(_PrivateKey) Then
                Try
                    _PrivateKey = Service1.GetVaultString(privateKeyID)
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception($"Wrong data in privateKeyID column of customerAccount table for record with customerID={customerID.ToString()} and ID= {ID.ToString()}")
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _PrivateKey
        End Get
    End Property
    Public ReadOnly Property SignerKey As String
        Get
            If String.IsNullOrEmpty(_SignerKey) Then
                Try
                    _PrivateKey = Service1.GetVaultString(signerKeyID)
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception($"Wrong data in signerKeyID column of customer table for record with customerID={customerID.ToString()} and ID= {ID.ToString()}")
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _SignerKey
        End Get
    End Property

End Class
