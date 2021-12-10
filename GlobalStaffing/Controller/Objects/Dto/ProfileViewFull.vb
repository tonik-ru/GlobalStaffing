Public Class ProfileViewFull
    Public Property id As Integer
    Public Property name As String
    Public Property description As String
    Public Property addressID As Integer
    Public Property publicAddressID As Integer
    Public Property type As eDestinationProfileType
    Public Property withdrawApiKey As String
    Public Property withdrawBankName As String
    Public Property withdrawAppID As Integer
    Public Property lastTransaction As DateTime
    Public Property lastAmount As Decimal

    Public Property addressName As String
    Public Property publicAddressName As String

    Public Property withdrawExchangeID As Integer
    Public Property withdrawBankID As String
    Public Property withdrawProxy As String
    Public Property toAddress As String
    Public Property toCoinCode As String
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
    Public Property preferredNetwork As String
    Public Property incomingWallet As String
    Public Property acitve As Boolean
    Public Property status As eStatus
    Public Property segment As eSegment

    Private withdrawSecretKeyID As String

    Public Sub New()
    End Sub

    Public Sub New(FillDefault As Boolean)
        If FillDefault Then
            id = -1
            status = eStatus.NewAdded
            acitve = True
        End If
    End Sub

    Public Sub New(R As DataRow)
        id = GlobalStaffing.Common.ConvertInteger(R("id"))
        name = GlobalStaffing.Common.ConvertString(R("name"))

        description = R("description").ToString
        withdrawBankName = R("withdrawBankName").ToString
        addressID = GlobalStaffing.Common.ConvertInteger(R("addressID"))
        publicAddressID = GlobalStaffing.Common.ConvertInteger(R("publicAddressID"))
        type = GlobalStaffing.Common.ConvertInteger(R("type"))
        withdrawApiKey = GlobalStaffing.Common.ConvertString(R("withdrawApiKey"))
        withdrawSecretKeyID = GlobalStaffing.Common.ConvertString(R("withdrawSecretKeyID"))
        withdrawExchangeID = GlobalStaffing.Common.ConvertInteger(R("withdrawExchangeID"))
        withdrawBankID = GlobalStaffing.Common.ConvertString(R("withdrawBankID"))
        withdrawProxy = GlobalStaffing.Common.ConvertString(R("withdrawProxy"))
        withdrawAppID = Common.ConvertInteger(R("withdrawAppID"))
        toAddress = GlobalStaffing.Common.ConvertString(R("destinationWallet"))
        toCoinCode = GlobalStaffing.Common.ConvertString(R("toCoinCode"))
        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        fiatLimit7Day = GlobalStaffing.Common.ConvertDecimal(R("fiatLimit7day"))
        fiatLimit30Day = GlobalStaffing.Common.ConvertDecimal(R("fiatLimit30day"))
        Anonymous = GlobalStaffing.Common.ConvertInteger(R("anonymousType"))
        locked = GlobalStaffing.Common.ConvertBoolean(R("locked"))
        exchangeDelay = TimeSpan.FromSeconds(GlobalStaffing.Common.ConvertInteger(R("exchangeDelay")))
        exchangeSplit = GlobalStaffing.Common.ConvertInteger(R("exchangeSplit"))
        accountingCompanySale = GlobalStaffing.Common.ConvertString(R("accountingCompanySale"))
        accountingCompanySaleProxyID = GlobalStaffing.Common.ConvertInteger(R("accountingCompanySaleProxyID"))
        preferredNetwork = Common.ConvertString(R("preferredNetwork"))
        lastTransaction = GlobalStaffing.Common.ConvertDate(R("lastTransaction"))
        lastAmount = GlobalStaffing.Common.ConvertDecimal(R("lastAmount"))
        addressName = R("addressName").ToString
        publicAddressName = R("publicAddressName").ToString
        incomingWallet = R("incomingWallet").ToString
        acitve = Common.ConvertBoolean(R("acitve"))

        Dim rows = R.GetChildRows("bankSettings")
        If rows IsNot Nothing AndAlso rows.Count > 0 AndAlso withdrawBankID = "" Then
            bankSettings = New BankSettings(rows(0))
        End If

        If toAddress.StartsWith("card:") Then
            segment = eSegment.GiftCard
        ElseIf toAddress.StartsWith("DebitCard:") Then
            segment = eSegment.DebitCard
        ElseIf Common.ConvertInteger(R("incomingTransfer")) = 0 AndAlso incomingWallet = "" AndAlso withdrawExchangeID = 0 Then
            segment = eSegment.Vendor
        ElseIf (Common.ConvertInteger(R("incomingTransfer")) <> 0 OrElse incomingWallet <> "") AndAlso withdrawExchangeID = 0 Then
            segment = eSegment.Income
        ElseIf withdrawExchangeID = 7 OrElse (withdrawBankID <> "" AndAlso (withdrawExchangeID = 1 OrElse withdrawExchangeID = 2 OrElse withdrawExchangeID = 3 OrElse withdrawExchangeID = 4)) Then
            segment = eSegment.Bank
        ElseIf withdrawBankID = "" AndAlso (withdrawExchangeID = 3 OrElse withdrawExchangeID = 5) Then
            segment = eSegment.Wire
        End If


        status = eStatus.Existing
    End Sub

    Public Enum eSegment
        None = 0
        Vendor = 1
        Income = 2
        Bank = 3
        Wire = 4
        GiftCard = 5
        DebitCard = 6
    End Enum
End Class
