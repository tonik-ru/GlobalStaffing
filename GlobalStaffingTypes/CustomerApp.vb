Imports GlobalStaffing
Imports GlobalStaffingCrypto

Public Class CustomerApp
    Private Sub New()
    End Sub

    Public Sub New(R As DataRow, Proxy As String)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        customerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
        name = GlobalStaffing.Common.ConvertString(R("name"))
        exchangeID = GlobalStaffing.Common.ConvertInteger(R("exchangeID"))
        apiKey = GlobalStaffing.Common.ConvertString(R("apiKey"))
        secretKeyID = GlobalStaffing.Common.ConvertString(R("secretKeyID"))
        signerKeyID = GlobalStaffing.Common.ConvertString(R("signerKeyID"))
        bankID = GlobalStaffing.Common.ConvertString(R("bankID"))
        bankName = GlobalStaffing.Common.ConvertString(R("bankName"))
        proxyID = GlobalStaffing.Common.ConvertInteger(R("proxyID"))
        Me.proxy = Proxy
        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        deleteDate = GlobalStaffing.Common.ConvertDate(R("deleteDate"))
        updateDate = GlobalStaffing.Common.ConvertDate(R("updateDate"))
        archiveDate = GlobalStaffing.Common.ConvertDate(R("archiveDate"))
        updateBy = GlobalStaffing.Common.ConvertInteger(R("updateBy"))
        locked = GlobalStaffing.Common.ConvertBoolean(R("locked"))
        autoReplinish = GlobalStaffing.Common.ConvertBoolean(R("autoReplinish"))
        autoReplinishMinTrigger = Common.ConvertDecimal(R("autoReplinishMinTrigger"))
        autoReplinishAmount = Common.ConvertDecimal(R("autoReplinishAmount"))
        plaidID = GlobalStaffing.Common.ConvertInteger(R("plaidID"))
        cardExternalID = GlobalStaffing.Common.ConvertString(R("cardExternalID"))
        recreateInterval = GlobalStaffing.Common.ConvertInteger(R("recreateInterval"))
        recreateCheckDate = Common.ConvertDate(R("recreateCheckDate"))
        groupID = GlobalStaffing.Common.ConvertInteger(R("groupID"))

        InvestTypeID = GlobalStaffing.Common.ConvertInteger(R("investTypeID"))
        InvestAccountID = GlobalStaffing.Common.ConvertString(R("investAccountID"))
        InvestAccessKey = GlobalStaffing.Common.ConvertString(R("investAccessKey"))
        InvestSecretKeyID = GlobalStaffing.Common.ConvertString(R("investSecretKeyID"))
        InvestUsername = GlobalStaffing.Common.ConvertString(R("investUsername"))
        InvestPassword = GlobalStaffing.Common.ConvertString(R("investPassword"))

        For Each aR As DataRow In R.Table.DataSet.Tables("Archives").Select("groupID = " & Val(R("groupID").ToString), "archiveDate desc")
            Archives.Add(New CustomerApp() With {.ID = aR("id"),
                .groupID = Val(aR("groupID").ToString),
                .bankID = aR("bankID").ToString,
                .secretKeyID = aR("secretKeyID").ToString,
                .createDate = CDate(aR("createDate")),
                .archiveDate = CDate(aR("archiveDate")),
                .archiveScanDate = Common.ConvertDate(aR("archiveScanDate")),
                .archiveLastTransferDate = Common.ConvertDate(aR("archiveLastTransferDate"))
            })
        Next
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
    Public Property proxyID As Integer
    Public Property proxy As String
    Public Property createDate As DateTime
    Public Property deleteDate As DateTime
    Public Property updateDate As DateTime
    Public Property archiveDate As DateTime
    Public Property archiveScanDate As DateTime
    Public Property archiveLastTransferDate As DateTime
    Public Property updateBy As Integer
    Public Property locked As Boolean
    Public Property autoReplinish As Boolean
    Public Property autoReplinishMinTrigger As Decimal
    Public Property autoReplinishAmount As Decimal
    Public Property plaidID As Integer
    Public Property cardExternalID As String
    Public Property recreateInterval As Integer
    Public Property recreateCheckDate As DateTime
    Public Property groupID As Integer

    Public Property InvestTypeID As eInvestAccountType
    Public Property InvestAccountID As String
    Public Property InvestAccessKey As String
    Public Property InvestSecretKeyID As String
    Public Property InvestUsername As String
    Public Property InvestPassword As String
    Public Property Archives As New List(Of CustomerApp)

    Private _SecretKey As String
    Private _SignerKey As String

    Public Function Clone(newW As WalletBasket) As CustomerApp
        Dim A As CustomerApp = DirectCast(MemberwiseClone(), CustomerApp)
        A.bankID = newW.Address
        A._SecretKey = newW.Wallet.privateKey
        A._SignerKey = newW.Wallet.signerKey
        A.secretKeyID = newW.EncodedKey
        A.ID = -1
        Return A
    End Function

    Private _InvestSecretKey As String
    Public ReadOnly Property InvestSecretKey As String
        Get
            If String.IsNullOrEmpty(_InvestSecretKey) Then
                Try
                    _InvestSecretKey = Common.GetVaultStringAsync(InvestSecretKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception($"Wrong data in secretKeyID column of interestMarket table for record with ID={ID.ToString()}")
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _InvestSecretKey
        End Get
    End Property

    Public ReadOnly Property SecretKey As String
        Get
            If String.IsNullOrEmpty(_SecretKey) Then
                Try
                    _SecretKey = Common.GetVaultStringAsync(secretKeyID).GetAwaiter().GetResult()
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
                    _SignerKey = Common.GetVaultStringAsync(signerKeyID).GetAwaiter().GetResult()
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

    Public Overrides Function ToString() As String
        Return ID & ": " & name
    End Function
End Class
