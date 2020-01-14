Imports System.Configuration
Imports GlobalStaffingCrypto
Imports VaultClient

Public Class DestinationProfile
    Public Sub New(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        addressID = GlobalStaffing.Common.ConvertInteger(R("addressID"))
        publicAddressID = GlobalStaffing.Common.ConvertInteger(R("publicAddressID"))
        Type = GlobalStaffing.Common.ConvertInteger(R("type"))
        withdrawApiKey = GlobalStaffing.Common.ConvertString(R("withdrawApiKey"))
        withdrawSecretKeyID = GlobalStaffing.Common.ConvertString(R("withdrawSecretKeyID"))
        withdrawExchangeID = GlobalStaffing.Common.ConvertInteger(R("withdrawExchangeID"))
        withdrawBankID = GlobalStaffing.Common.ConvertString(R("withdrawBankID"))
        withdrawProxy = GlobalStaffing.Common.ConvertString(R("withdrawProxy"))
        toAddress = GlobalStaffing.Common.ConvertString(R("destinationWallet"))
        toCoinCode = GlobalStaffing.Common.ConvertString(R("toCoinCode"))
        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        fiatLimit7Day = GlobalStaffing.Common.ConvertDecimal(R("fiatLimit7day"))
        fiatLimit30Day = GlobalStaffing.Common.ConvertDecimal(R("fiatLimit30day"))
        useIntermediate = GlobalStaffing.Common.ConvertBoolean(R("useIntermediate"))
        Locked = GlobalStaffing.Common.ConvertBoolean(R("locked"))
        exchangeDelay = TimeSpan.FromMinutes(GlobalStaffing.Common.ConvertInteger(R("exchangeDelay")))
        exchangeSplit = GlobalStaffing.Common.ConvertInteger(R("exchangeSplit"))
        accountingCompanySale = GlobalStaffing.Common.ConvertString(R("accountingCompanySale"))
        autoReplinish = GlobalStaffing.Common.ConvertBoolean(R("autoReplinish"))
        Dim rows = R.GetChildRows("bankSettings")
        If rows IsNot Nothing AndAlso rows.Count > 0 AndAlso Val(withdrawBankID) > 0 Then
            Dim row = rows.FirstOrDefault(Function(x) GlobalStaffing.Common.ConvertInteger(x("id")) = withdrawBankID)
            If row IsNot Nothing Then BankSettings = New BankSettings(row)
        End If
    End Sub
    Public Property ID As Integer
    Public Property addressID As Integer
    Public Property publicAddressID As Integer
    Public Property Type As Integer
    Public Property withdrawApiKey As String

    Private withdrawSecretKeyID As String
    Private _withdrawSecretKey As String
    Public ReadOnly Property withdrawSecretKey As String
        Get
            If String.IsNullOrEmpty(_withdrawSecretKey) Then
                Try
                    _withdrawSecretKey = Service1.GetVaultString(withdrawSecretKeyID)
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
    Public Property createDate As Date
    Public Property fiatLimit7Day As Decimal
    Public Property fiatLimit30Day As Decimal
    Public Property useIntermediate As Boolean
    Public Property Locked As Boolean
    Public Property BankSettings As BankSettings
    Public Property exchangeDelay As TimeSpan
    Public Property exchangeSplit As Integer
    Public Property accountingCompanySale As String
    Public Property autoReplinish As Boolean
End Class
