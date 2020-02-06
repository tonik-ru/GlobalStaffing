<Serializable()>
Public Class Customer
    Public Property ID As Integer
    Public Property Name As String
    Public Property ServiceWallet As String
    Public Property ServiceFee As Decimal
    Public Property TaxFee As Decimal
    Public Property ExchangeFee As Decimal
    Public Property StartDate As DateTime
    Public Property fiatCode As String
    Public Property AccountingCompanyPublic As String
    Public Property AccountingCompanyPrivate As String
    Public Property AccountingTokenPublic As String
    Public Property AccountingTokenPrivate As String
    Public Property AccountingProxyPublic As String
    Public Property AccountingProxyPrivate As String
    Public Property APIKey As String
    Public Property SecretKeyID As String
    Public Property Proxy As String
    Public Property SignerName As String
    Public Property SignerEmail As String
    Public Property BillToHTML As String
    Public Property TempWallet As String
    Public Property TempWalletPrivateKeyID As String
    Public Property RefundWallet As String
    Public Property RefundWalletPrivateKeyID As String
    Public Property ExchangeApiKey As String
    Public Property ExchangeSecretKeyID As String
    Public Property ExchangeProxy As String
    Public Property OutgoingAgreements As Boolean
    Public Property emailSecurityCode As String
    Public Property emailAddress As String
    Public Property phoneMobile As String
    Public Property MasterUserID As Integer
    Public Property TimeStamp As Int64

    Public Property Permission As UserPermission
    Public Property PreferedCustomer As Boolean
    Public Property Coins As List(Of KeyValuePair(Of String, DataItem))
    Public Property Accounts As List(Of Account)
    Public Property HasPublicInvoice As Boolean

    Public ReadOnly Property IsAgreementNeeded As Boolean
        Get
            Return (SignerName <> "" OrElse SignerEmail <> "")
        End Get
    End Property

    Public ReadOnly Property EntryWallet As Account
        Get
            Return Accounts.FirstOrDefault(Function(x) x.Type = 1)
        End Get
    End Property
End Class
