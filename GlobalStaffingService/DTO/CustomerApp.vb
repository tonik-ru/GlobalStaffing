Public Class CustomerApp
    Public Sub New(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        customerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
        name = GlobalStaffing.Common.ConvertString(R("name"))
        exchangeID = GlobalStaffing.Common.ConvertInteger(R("exchangeID"))
        apiKey = GlobalStaffing.Common.ConvertString(R("apiKey"))
        secretKeyID = GlobalStaffing.Common.ConvertString(R("secretKeyID"))
        signerKeyID = GlobalStaffing.Common.ConvertString(R("signerKeyID"))
        bankID = GlobalStaffing.Common.ConvertString(R("bankID"))
        bankName = GlobalStaffing.Common.ConvertString(R("bankName"))
        proxy = GlobalStaffing.Common.ConvertString(R("proxy"))
        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        deleteDate = GlobalStaffing.Common.ConvertDate(R("deleteDate"))
        updateDate = GlobalStaffing.Common.ConvertDate(R("updateDate"))
        updateBy = GlobalStaffing.Common.ConvertInteger(R("updateBy"))
        locked = GlobalStaffing.Common.ConvertBoolean(R("locked"))
        autoReplinish = GlobalStaffing.Common.ConvertBoolean(R("autoReplinish"))
    End Sub

    Public Property ID As Integer
    Public Property customerID As Integer
    Public Property name As String
    Public Property exchangeID As GlobalStaffingCrypto.ExchangeService.Exchange
    Public Property apiKey As String
    Public Property secretKeyID As String
    Public Property signerKeyID As String
    Public Property bankID As String
    Public Property bankName As String
    Public Property proxy As String
    Public Property createDate As DateTime
    Public Property deleteDate As DateTime
    Public Property updateDate As DateTime
    Public Property updateBy As Integer
    Public Property locked As Boolean
    Public Property autoReplinish As Boolean

    Private _SecretKey As String
    Private _SignerKey As String

    Public ReadOnly Property SecretKey As String
        Get
            If String.IsNullOrEmpty(_SecretKey) Then
                Try
                    _SecretKey = Service1.GetVaultString(secretKeyID)
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception($"Wrong data in secretKeyID column of customerApp table for record with customerID={customerID.ToString()} and ID= {ID.ToString()}")
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _SecretKey
        End Get
    End Property
    Public ReadOnly Property SignerKey As String
        Get
            If String.IsNullOrEmpty(_SignerKey) Then
                Try
                    _SignerKey = Service1.GetVaultString(signerKeyID)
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
