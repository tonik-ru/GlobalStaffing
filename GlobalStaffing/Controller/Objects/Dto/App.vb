Imports GlobalStaffingCrypto.ExchangeService

Public Class App
    Public Property id As Integer
    Public Property groupID As Integer
    Public Property recreateInterval As Integer
    Public Property name As String
    Public Property displayName As String
    Public Property exchangeID As ExchangeService.Exchange
    Public Property apiKey As String
    Public Property isSecretKeyExists As Boolean
    Public Property isSignerKeyExists As Boolean
    Public Property bankID As String
    Public Property bankName As String
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property bbWalletAddress As String 'saveApp
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property bbWalletSecretKey As String 'saveApp
    Public Property network As String
    Public Property plaidID As Integer
    Public Property cardExternalID As String
    Public Property wyreUserID As String
    Public Property autoReplenish As Boolean
    Public Property autoReplinishMinTrigger As Decimal
    Public Property autoReplinishAmount As Decimal
    Public Property proxyID As Integer
    Public Property locked As Boolean
    Public Property lockedType As eAppLockType
    Public Property investTypeID As eInvestAccountType
    Public Property archiveDate As DateTime
    Public Property archiveScanDate As DateTime
    Public Property archiveLastTransferDate As DateTime
    Public Property useIntermediate As eChoice
    Public Property clearGas As eChoice
    Public Property tag As String
    Public Property bbWallet As String
    Public Property secretKeyExposedDate As DateTime
    Public Property coldStorageID As String
    Public Property coldStorageApproveBy As Integer
    Public Property gasReplenishAppGroupID As Integer
    Public Property gasReplenishAppID As Integer

    Public Property type As eAppType
    Public Property withdrawAvailable As Boolean
    Public Property wireAvailable As Boolean
    Public Property status As eStatus

    Public Property secretKey As String 'write only
    Public Property bbSecretKeyID As String 'write only
    Public Property forceOriginalBlockchain As Boolean 'write only
    Public Property reserveWalletNetwork As String
    Public Property provider As eNetworkProvider
    Public Property providerSpritzData As SpritzAccountData
    Public Property approveDate As DateTime
    Public Property approveID As Integer
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property ProviderData As String
    Public Property coins As List(Of CryptoCoinView1) 'write only

    Public Property mpcRecovery As mpcRecoveryInfo
    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        id = Common.ConvertInteger(R("id"))
        name = Common.ConvertString(R("name"))
        exchangeID = Common.ConvertInteger(R("exchangeID"))
        apiKey = Common.ConvertString(R("apiKey"))
        isSecretKeyExists = Not String.IsNullOrEmpty(R("secretKeyID").ToString) OrElse Not String.IsNullOrEmpty(R("bbSecretKeyID").ToString)
        isSignerKeyExists = Not String.IsNullOrEmpty(R("signerKeyID").ToString)
        bankID = Common.ConvertString(R("bankID"))
        bankName = Common.ConvertString(R("bankName"))
        network = Common.ConvertString(R("network"))
        proxyID = Common.ConvertInteger(R("proxyID"))
        archiveDate = Common.ConvertDate(R("archiveDate"))
        locked = Common.ConvertBoolean(R("locked"))
        lockedType = Common.ConvertInteger(R("lockedType"))
        autoReplenish = Common.ConvertBoolean(R("autoReplinish"))
        autoReplinishMinTrigger = Common.ConvertDecimal(R("autoReplinishMinTrigger"))
        autoReplinishAmount = Common.ConvertDecimal(R("autoReplinishAmount"))
        plaidID = Common.ConvertInteger(R("plaidID"))
        cardExternalID = Common.ConvertString(R("cardExternalID"))
        wyreUserID = Common.ConvertString(R("wyreUserID"))
        recreateInterval = Common.ConvertInteger(R("recreateInterval"))
        groupID = Common.ConvertInteger(R("groupID"))
        clearGas = Common.ConvertInteger(R("clearGas"))
        tag = Common.ConvertString(R("tag"))
        useIntermediate = Common.ConvertInteger(R("useIntermediate"))
        coldStorageID = R("coldStorageID").ToString
        coldStorageApproveBy = Common.ConvertInteger(R("coldStorageApproveBy"))
        gasReplenishAppGroupID = Common.ConvertInteger(R("gasReplenishAppGroupID"))
        gasReplenishAppID = Common.ConvertInteger(R("gasReplenishAppID"))
        provider = Common.ConvertInteger(R("providerId"))
        approveDate = Common.ConvertDate(R("approveDate"))

        investTypeID = Common.ConvertInteger(R("investTypeID"))

        bbWallet = Common.ConvertString(R("bbWallet"))

        Dim displayName As String = name

        If provider = eNetworkProvider.Spritz Then
            type = eAppType.Spritz
            providerSpritzData = ObjectMapper.RestoreFromString(Of SpritzAccountData)(R("providerData"))
        ElseIf exchangeID = ExchangeService.Exchange.None AndAlso plaidID <= 0 AndAlso archiveDate = DateTime.MinValue AndAlso cardExternalID = "" Then
            type = eAppType.Wallet
        ElseIf exchangeID > ExchangeService.Exchange.None AndAlso exchangeID <> ExchangeService.Exchange.SendWyreExternal AndAlso locked = False AndAlso archiveDate = DateTime.MinValue Then
            type = eAppType.Exchange
            If bankName <> "" AndAlso bankName.Length > 6 Then
                withdrawAvailable = True
            End If
            wireAvailable = (exchangeID = ExchangeService.Exchange.SendWyre)
        ElseIf cardExternalID <> "" Then
            type = eAppType.DebitCard
        ElseIf plaidID > 0 Then
            type = eAppType.Bank
        End If

        If type = eAppType.Wallet Then
            If Len(name) > 6 AndAlso name.EndsWith(Right(bankID, 5)) Then
                displayName = Left(name, Len(name) - 6) & " " & Right(bankID, 5)
            Else
                displayName = name & " " & Right(bankID, 5)
            End If

            If coldStorageID <> "" AndAlso R("coldStorageData").ToString <> "" Then
                mpcRecovery = ObjectMapper.RestoreFromString(Of mpcRecoveryInfo)(R("coldStorageData"))
            End If
        Else
            displayName = name
        End If

    End Sub

    Public Class mpcRecoveryInfo
        Public Property available As Boolean
        Public Property admin1ID As Integer
        Public Property admin1Name As String
        Public Property admin2ID As Integer
        Public Property admin2Name As String
    End Class
End Class
