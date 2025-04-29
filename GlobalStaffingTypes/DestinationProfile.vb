Imports System.Configuration
Imports GlobalStaffingCrypto
Imports VaultClient

Public Class DestinationProfile
    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        Name = GlobalStaffing.Common.ConvertString(R("name"))

        Description = R("description").ToString
        withdrawBankName = R("withdrawBankName").ToString
        addressID = GlobalStaffing.Common.ConvertInteger(R("addressID"))
        publicAddressID = GlobalStaffing.Common.ConvertInteger(R("publicAddressID"))
        Type = GlobalStaffing.Common.ConvertInteger(R("type"))
        withdrawApiKey = GlobalStaffing.Common.ConvertString(R("withdrawApiKey"))
        withdrawSecretKeyID = GlobalStaffing.Common.ConvertString(R("withdrawSecretKeyID"))
        withdrawExchangeID = GlobalStaffing.Common.ConvertInteger(R("withdrawExchangeID"))
        withdrawBankID = GlobalStaffing.Common.ConvertString(R("withdrawBankID"))
        withdrawProxy = GlobalStaffing.Common.ConvertString(R("withdrawProxy"))
        withdrawAppID = Common.ConvertInteger(R("withdrawAppID"))
        withdrawUserID = R("withdrawUserID").ToString
        toAddress = GlobalStaffing.Common.ConvertString(R("destinationWallet"))
        toCoinCode = GlobalStaffing.Common.ConvertString(R("toCoinCode"))
        destinationTransactionNote = GlobalStaffing.Common.ConvertString(R("destinationTransactionNote"))
        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        fiatLimit7Day = GlobalStaffing.Common.ConvertDecimal(R("fiatLimit7day"))
        fiatLimit30Day = GlobalStaffing.Common.ConvertDecimal(R("fiatLimit30day"))
        Anonymous = GlobalStaffing.Common.ConvertInteger(R("anonymousType"))
        Locked = GlobalStaffing.Common.ConvertBoolean(R("locked"))
        exchangeDelay = TimeSpan.FromSeconds(GlobalStaffing.Common.ConvertInteger(R("exchangeDelay")))
        exchangeSplit = GlobalStaffing.Common.ConvertInteger(R("exchangeSplit"))
        accountingCompanySale = GlobalStaffing.Common.ConvertString(R("accountingCompanySale"))
        accountingCompanySaleProxyID = GlobalStaffing.Common.ConvertInteger(R("accountingCompanySaleProxyID"))
        PreferredNetwork = Common.ConvertString(R("preferredNetwork"))
        lastTransaction = GlobalStaffing.Common.ConvertDate(R("lastTransaction"))
        lastAmount = GlobalStaffing.Common.ConvertDecimal(R("lastAmount"))
        AddressName = R("addressName").ToString
        PublicAddressName = R("publicAddressName").ToString
        exchangeProviderType = Common.ConvertInteger(R("exchangeProviderType"))
        exchangeProviderAppID = Common.ConvertInteger(R("exchangeProviderAppID"))
        DestinationWalletOriginID = Common.ConvertInteger(R("DestinationWalletOriginID"))

        BankSettings = New BankSettings(R)
        'Dim rows = R.GetChildRows("bankSettings")
        'If rows IsNot Nothing AndAlso rows.Count > 0 AndAlso withdrawBankID = "" Then
        'BankSettings = New BankSettings(rows(0))
        'Dim row = rows.FirstOrDefault(Function(x) GlobalStaffing.Common.ConvertInteger(x("id")) = withdrawBankID)
        'If row IsNot Nothing Then BankSettings = New BankSettings(row)
        'End If
    End Sub
    Public Property ID As Integer
    Public Property Name As String
    Public Property Description As String
    Public Property addressID As Integer
    Public Property publicAddressID As Integer
    Public Property Type As eDestinationProfileType
    Public Property DestinationWalletOriginID As eDestinationWalletOrigin
    Public Property withdrawApiKey As String
    Public Property withdrawBankName As String
    Public Property withdrawAppID As Integer
    Public Property withdrawUserID As String
    Public Property lastTransaction As DateTime
    Public Property lastAmount As Decimal

    Public withdrawSecretKeyID As String
    Private _withdrawSecretKey As String

    Public Property exchangeProviderType As eExchangeProviderType
    Public Property exchangeProviderAppID As Integer

    Public Property AddressName As String
    Public Property PublicAddressName As String

    <Newtonsoft.Json.JsonIgnoreAttribute>
    Public ReadOnly Property withdrawSecretKey As String
        Get
            If String.IsNullOrEmpty(_withdrawSecretKey) Then
                Try
                    _withdrawSecretKey = Common.GetVaultStringAsync(withdrawSecretKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception("Wrong data in withdrawSecretKeyID column of destinationProfile table for record with id=" & ID.ToString())
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _withdrawSecretKey
        End Get
    End Property

    Public Property withdrawExchangeID As Integer
    Public Property withdrawBankID As String
    Public Property withdrawProxy As String
    Public Property toAddress As String
    Public Property toCoinCode As String
    Public Property destinationTransactionNote As String
    Public Property createDate As Date
    Public Property fiatLimit7Day As Decimal
    Public Property fiatLimit30Day As Decimal
    Public Property Anonymous As eAnonymousType
    Public Property Locked As Boolean
    Public Property BankSettings As BankSettings
    Public Property exchangeDelay As TimeSpan
    Public Property exchangeSplit As Integer
    Public Property accountingCompanySale As String
    Public Property accountingCompanySaleProxyID As Integer
    Public Property PreferredNetwork As String

    Public ReadOnly Property isSpritz As Boolean
        Get
            Return Type = eDestinationProfileType.SpritzBank OrElse
                Type = eDestinationProfileType.SpritzBill OrElse
                Type = eDestinationProfileType.SpritzCard
        End Get
    End Property

End Class
