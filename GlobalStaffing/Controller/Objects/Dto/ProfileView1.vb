Public Class ProfileView1
    Public Property active As Boolean

    Public Property id As Integer
    Public Property name As String
    Public Property description As String
    Public Property type As eDestinationProfileType
    Public Property destinationWalletOriginID As eDestinationWalletOrigin
    Public Property segment As eSegment
    Public Property toAddress As String
    Public Property toCoinCode As String
    Public Property destinationTransactionNote As String
    Public Property preferredNetwork As String
    Public Property addressID As Integer
    Public Property withdrawAppID As Integer

    Public Property preferredExchangeProviderType As eExchangeProviderType
    Public Property preferredExchangeProviderAppID As Integer
    Public Property availableExchangeProviderType As List(Of LookupItem2)
    Public Property blockchainURL As String

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        active = GlobalStaffing.Common.ConvertBoolean(R("active"))
        id = GlobalStaffing.Common.ConvertInteger(R("id"))
        name = GlobalStaffing.Common.ConvertString(R("name"))
        description = R("description").ToString
        toAddress = GlobalStaffing.Common.ConvertString(R("destinationWallet"))
        toCoinCode = GlobalStaffing.Common.ConvertString(R("toCoinCode"))
        destinationTransactionNote = GlobalStaffing.Common.ConvertString(R("destinationTransactionNote"))
        preferredNetwork = Common.ConvertString(R("preferredNetwork"))
        addressID = GlobalStaffing.Common.ConvertInteger(R("addressID"))
        type = GlobalStaffing.Common.ConvertInteger(R("type"))
        withdrawAppID = GlobalStaffing.Common.ConvertInteger(R("withdrawAppID"))
        destinationWalletOriginID = Common.ConvertInteger(R("destinationWalletOriginID"))


        preferredExchangeProviderType = Common.ConvertInteger(R("exchangeProviderType"))
        preferredExchangeProviderAppID = Common.ConvertInteger(R("exchangeProviderAppID"))


        Dim incomingWallet = R("incomingWallet").ToString
        Dim withdrawExchangeID = GlobalStaffing.Common.ConvertInteger(R("withdrawExchangeID"))
        Dim withdrawBankID = GlobalStaffing.Common.ConvertString(R("withdrawBankID"))

        If toAddress.StartsWith("card:") Then
            segment = eSegment.GiftCard
        ElseIf toAddress.StartsWith("DebitCard:") Then
            segment = eSegment.DebitCard
        ElseIf Common.ConvertInteger(R("incomingTransfer")) = 0 AndAlso incomingWallet = "" AndAlso withdrawExchangeID = 0 Then
            If type = eDestinationProfileType.Withdraw Then
                segment = eSegment.Wire 'default to wire if app is missing
            Else
                segment = eSegment.Vendor
                blockchainURL = restCommon.BlockchainURL(Account.eBlockChain.External, 0, preferredNetwork, toCoinCode, "", toAddress, "")
            End If
        ElseIf (Common.ConvertInteger(R("incomingTransfer")) <> 0 OrElse incomingWallet <> "") AndAlso withdrawExchangeID = 0 Then
            segment = eSegment.Income
        ElseIf withdrawExchangeID = 7 OrElse (withdrawBankID <> "" AndAlso (withdrawExchangeID = 1 OrElse withdrawExchangeID = 2 OrElse withdrawExchangeID = 3 OrElse withdrawExchangeID = 4)) Then
            segment = eSegment.Bank
        ElseIf withdrawBankID = "" AndAlso (withdrawExchangeID = 3 OrElse withdrawExchangeID = 5) Then
            segment = eSegment.Wire
        End If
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
