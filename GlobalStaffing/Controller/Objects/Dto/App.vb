Public Class App
    Public Property id As Integer
    Public Property groupID As Integer
    Public Property recreateInterval As Integer
    Public Property name As String
    Public Property exchangeID As ExchangeService.Exchange
    Public Property apiKey As String
    Public Property isSecretKeyExists As Boolean
    Public Property isSignerKeyExists As Boolean
    Public Property bankID As String
    Public Property bankName As String
    Public Property network As String
    Public Property plaidID As Integer
    Public Property cardExternalID As String
    Public Property autoReplenish As Boolean
    Public Property autoReplinishMinTrigger As Decimal
    Public Property autoReplinishAmount As Decimal
    Public Property proxyID As Integer
    Public Property locked As Boolean
    Public Property lockedType As Integer
    Public Property investTypeID As eInvestAccountType
    Public Property archiveDate As DateTime
    Public Property archiveScanDate As DateTime
    Public Property archiveLastTransferDate As DateTime
    Public Property useIntermediate As eChoice
    Public Property clearGas As eChoice
    Public Property tag As String
    Public Property bbWallet As String
    Public Property secretKeyExposedDate As DateTime
    Public Property forwardToGroupID As Integer

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        id = Common.ConvertInteger(R("id"))
        name = Common.ConvertString(R("name"))
        exchangeID = Common.ConvertInteger(R("exchangeID"))
        apiKey = Common.ConvertString(R("apiKey"))
        isSecretKeyExists = Not String.IsNullOrEmpty(R("secretKeyID").ToString)
        isSignerKeyExists = Not String.IsNullOrEmpty(R("signerKeyID").ToString)
        bankID = Common.ConvertString(R("bankID"))
        bankName = Common.ConvertString(R("bankName"))
        network = Common.ConvertString(R("network"))
        proxyID = Common.ConvertInteger(R("proxyID"))
        archiveDate = Common.ConvertDate(R("archiveDate"))
        locked = Common.ConvertBoolean(R("locked"))
        autoReplenish = Common.ConvertBoolean(R("autoReplinish"))
        autoReplinishMinTrigger = Common.ConvertDecimal(R("autoReplinishMinTrigger"))
        autoReplinishAmount = Common.ConvertDecimal(R("autoReplinishAmount"))
        plaidID = Common.ConvertInteger(R("plaidID"))
        cardExternalID = Common.ConvertString(R("cardExternalID"))
        recreateInterval = Common.ConvertInteger(R("recreateInterval"))
        groupID = Common.ConvertInteger(R("groupID"))
        clearGas = Common.ConvertInteger(R("clearGas"))
        tag = Common.ConvertString(R("tag"))
        useIntermediate = Common.ConvertInteger(R("useIntermediate"))
        forwardToGroupID = Common.ConvertInteger(R("forwardToGroupID"))

        investTypeID = Common.ConvertInteger(R("investTypeID"))

        bbWallet = Common.ConvertString(R("bbWallet"))
    End Sub
End Class
