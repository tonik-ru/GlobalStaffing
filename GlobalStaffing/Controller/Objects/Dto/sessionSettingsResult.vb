Public Class sessionSettingsResult
    Public Property locale As String
    Public Property currency As String
    Public Property cryptoDefault As String
    Public Property decimals As String
    Public Property thousands As String
    Public Property currencyFormat As String
    Public Property theme As Integer
    Public Property dictDt As DateTime
    Public Property isLoggedIn As Boolean
    Public Property isSuperUser As Boolean
    Public Property isMasterUser As Boolean
    Public Property permissions As UserPermission.UserPermissionView
    Public Property testingLevel As User.eTestingLevel
    Public Property tokenDt As DateTime
    Public Property publicTokens As List(Of CryptoCoinView1)

    Public Property headerMenu As Dictionary(Of String, String)
    Public Property customerName As String
    Public Property startDate As DateTime
    Public Property firstName As String
    Public Property emailAddress As String
    Public Property countryCode As String
    'Public Property approvals As List(Of Dictionary(Of String, String))
    'Public Property notifications As List(Of Dictionary(Of String, String))
    Public Property escrow As Decimal
    Public Property availableFunds As Decimal
    Public Property customerList As Dictionary(Of String, Object)
    Public Property pendingInvoices As Integer
    Public Property gasPrices As List(Of LookupItem)
    Public Property announcements As List(Of Announcement)

    Public Property customerState As Customer.eActiveStatus
    Public Property publicInvoice As Boolean
    Public Property reserveID As Integer
    Public Property systemState As Customer.eActiveStatus
    Public Property accountingToken As Boolean
    Public Property kycLevel As Integer
    Public Property uKycId As Integer
    Public Property uid As Integer
    Public Property cid As Integer
    Public Property kycApproved As Boolean
    Public Property kycSubmitted As Boolean
    Public Property kycRejectReasons As List(Of String)
    Public Property loginStatus As eLoginStatus
    Public Property captchaNeeded As Boolean
    Public Property incomingGasWallet As String
    Public Property replenishGasWallet As String
    Public Property replenishGasWalletBalanceCoin As String
    Public Property replenishGasWalletBalanceFiat As String
    Public Property advancedSettings As Boolean 'anonymous, split payments, delays , etc
End Class
