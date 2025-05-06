Imports System.Web.Services.Configuration

Public Class ProfileViewFull
    Inherits ProfileView1

    Public Property publicAddressID As Integer
    Public Property withdrawApiKey As String
    Public Property withdrawBankName As String
    Public Property lastTransaction As DateTime
    Public Property lastAmount As Decimal

    Public Property addressName As String
    Public Property publicAddressName As String

    Public Property withdrawExchangeID As Integer
    Public Property withdrawBankID As String
    Public Property withdrawProxy As String
    Public Property createDate As Date
    Public Property fiatLimit7Day As Decimal
    Public Property fiatLimit30Day As Decimal
    Public Property Anonymous As eAnonymousType
    Public Property locked As Boolean
    Public Property bankSettings As BankSettings
    Public Property exchangeDelay As TimeSpan
    Public Property exchangeSplit As Integer
    Public Property accountingCompanySale As String
    Public Property accountingCompanySaleProxyID As Integer
    Public Property incomingWallet As String
    Public Property status As eStatus

    Private withdrawSecretKeyID As String
    Public Property blockchainURL As String

    Public Sub New()
    End Sub

    Public Sub New(FillDefault As Boolean)
        If FillDefault Then
            id = -1
            status = eStatus.NewAdded
            active = True
        End If
    End Sub

    Public Sub New(R As DataRow)
        MyBase.New(R)

        withdrawBankName = R("withdrawBankName").ToString
        publicAddressID = GlobalStaffing.Common.ConvertInteger(R("publicAddressID"))
        withdrawApiKey = GlobalStaffing.Common.ConvertString(R("withdrawApiKey"))
        withdrawSecretKeyID = GlobalStaffing.Common.ConvertString(R("withdrawSecretKeyID"))
        withdrawExchangeID = GlobalStaffing.Common.ConvertInteger(R("withdrawExchangeID"))
        withdrawBankID = GlobalStaffing.Common.ConvertString(R("withdrawBankID"))
        withdrawProxy = GlobalStaffing.Common.ConvertString(R("withdrawProxy"))
        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        fiatLimit7Day = GlobalStaffing.Common.ConvertDecimal(R("fiatLimit7day"))
        fiatLimit30Day = GlobalStaffing.Common.ConvertDecimal(R("fiatLimit30day"))
        Anonymous = GlobalStaffing.Common.ConvertInteger(R("anonymousType"))
        locked = GlobalStaffing.Common.ConvertBoolean(R("locked"))
        exchangeDelay = TimeSpan.FromSeconds(GlobalStaffing.Common.ConvertInteger(R("exchangeDelay")))
        exchangeSplit = GlobalStaffing.Common.ConvertInteger(R("exchangeSplit"))
        accountingCompanySale = GlobalStaffing.Common.ConvertString(R("accountingCompanySale"))
        accountingCompanySaleProxyID = GlobalStaffing.Common.ConvertInteger(R("accountingCompanySaleProxyID"))
        lastTransaction = GlobalStaffing.Common.ConvertDate(R("lastTransaction"))
        lastAmount = GlobalStaffing.Common.ConvertDecimal(R("lastAmount"))
        addressName = R("addressName").ToString
        publicAddressName = R("publicAddressName").ToString
        incomingWallet = R("incomingWallet").ToString
        bankSettings = New BankSettings(R)

        'Dim rows = R.GetChildRows("bankSettings")
        'If rows IsNot Nothing AndAlso rows.Count > 0 AndAlso withdrawBankID = "" Then
        '    bankSettings = New BankSettings(rows(0))
        'End If

        If segment = eSegment.Vendor Then
            blockchainURL = restCommon.BlockchainURL(Account.eBlockChain.External, 0, preferredNetwork, toCoinCode, "", toAddress, "")
        End If
        status = eStatus.Existing
    End Sub

    Public Function PopulateProfile() As DestinationProfile
        Dim out As New DestinationProfile With {
        .toCoinCode = Me.toCoinCode,
        .PreferredNetwork = Me.preferredNetwork,
        .exchangeSplit = Me.exchangeSplit,
        .Anonymous = Me.Anonymous,
        .toAddress = Me.toAddress,
        .Type = Me.type,
        .withdrawApiKey = Me.withdrawApiKey,
        .withdrawExchangeID = Me.withdrawExchangeID,
        .withdrawBankID = Me.withdrawBankID,
        .withdrawProxy = Me.withdrawProxy,
        .withdrawSecretKeyID = Me.withdrawSecretKeyID
        }

        Return out
    End Function
End Class
