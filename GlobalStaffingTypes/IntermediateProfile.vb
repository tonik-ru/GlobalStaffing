Public Class IntermediateProfile
    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        name = GlobalStaffing.Common.ConvertString(R("name"))
        company = GlobalStaffing.Common.ConvertString(R("company"))
        address1 = GlobalStaffing.Common.ConvertString(R("address1"))
        address2 = GlobalStaffing.Common.ConvertString(R("address2"))
        city = GlobalStaffing.Common.ConvertString(R("city"))
        state = GlobalStaffing.Common.ConvertString(R("state"))
        zip = GlobalStaffing.Common.ConvertString(R("zip"))
        country = GlobalStaffing.Common.ConvertString(R("country"))
        phone = GlobalStaffing.Common.ConvertString(R("phone"))
        gender = GlobalStaffing.Common.ConvertString(R("gender"))
        emailAddress = GlobalStaffing.Common.ConvertString(R("emailAddress"))
        entryWallet = GlobalStaffing.Common.ConvertString(R("entryWallet"))
        privateKeyID = GlobalStaffing.Common.ConvertString(R("privateKeyID"))
        entryWalletBTC = GlobalStaffing.Common.ConvertString(R("entryWalletBTC"))
        privateKeyIDBTC = GlobalStaffing.Common.ConvertString(R("privateKeyIDBTC"))
        themeURL = R("themeURL").ToString
    End Sub

    Public Sub SetWallet(Address As String, privateKey As String, EncodedKey As String)
        _privateKey = privateKey
        privateKeyID = EncodedKey
        entryWallet = Address
    End Sub
    Public Sub SetWalletBTC(Address As String, privateKey As String, EncodedKey As String)
        _privateKeyBTC = privateKey
        privateKeyIDBTC = EncodedKey
        entryWalletBTC = Address
    End Sub

    Public Property ID As Integer
    Public Property name As String
    Public Property company As String
    Public Property address1 As String
    Public Property address2 As String
    Public Property city As String
    Public Property state As String
    Public Property zip As String
    Public Property country As String
    Public Property phone As String
    Public Property gender As String
    Public Property emailAddress As String
    Public Property entryWallet As String
    Public Property entryWalletBTC As String
    Public Property privateKeyIDBTC As String
    Public Property lastTransaction As DateTime
    Public Property themeURL As String

    Public privateKeyID As String
    Private _privateKey As String
    Public ReadOnly Property privateKey As String
        Get
            If String.IsNullOrEmpty(_privateKey) Then
                Try
                    _privateKey = Common.GetVaultStringAsync(privateKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception("Wrong data in withdrawSecretKeyID column of destinationProfile table for record with id=" & ID.ToString())
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _privateKey
        End Get
    End Property

    Private _privateKeyBTC As String

    Public ReadOnly Property privateKeyBTC As String
        Get
            If String.IsNullOrEmpty(_privateKeyBTC) Then
                Try
                    _privateKeyBTC = Common.GetVaultStringAsync(privateKeyIDBTC).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception("Wrong data in withdrawSecretKeyID column of destinationProfile table for record with id=" & ID.ToString())
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _privateKeyBTC
        End Get
    End Property

End Class
