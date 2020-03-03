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

    Public Property feeWallet As Decimal
    Public Property feeWalletType As eFeeType
    Public Property feeWalletMin As Decimal
    Public Property feeWalletMax As Decimal
    Public Property feeExchange As Decimal
    Public Property feeExchangeType As eFeeType
    Public Property feeExchangeMin As Decimal
    Public Property feeExchangeMax As Decimal
    Public Property feeAnonymous As Decimal
    Public Property feeAnonymousType As eFeeType
    Public Property feeAnonymousMin As Decimal
    Public Property feeAnonymousMax As Decimal
    Public Property feeCard As Decimal
    Public Property feeCardType As eFeeType
    Public Property feeReplenishMin As Decimal
    Public Property feeReplenishAmount As Decimal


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

    Public Enum eFeeType As Integer
        None = 0
        Free = 1
        CostBased = 2
        GlossBased = 3
        Flat = 4
    End Enum
    Public Enum eFee As Integer
        None = 0
        Wallet = 1
        Exchange = 2
        Anonymous = 3
        Card = 4
    End Enum

    Public Function TotalFee(Fee As eFee, FeeAmount As Decimal, Gloss As Decimal) As Decimal
        Dim x As Decimal
        Select Case Fee
            Case eFee.Anonymous
                Select Case feeAnonymousType
                    Case Customer.eFeeType.CostBased
                        x = FeeAmount * feeAnonymous
                    Case Customer.eFeeType.Flat
                        x = feeAnonymous
                    Case Customer.eFeeType.GlossBased
                        x = Math.Floor(Gloss * feeAnonymous) / 100
                End Select
                If feeAnonymousType > eFeeType.Free AndAlso feeAnonymousMin > x Then x = feeAnonymousMin
                If feeAnonymousType > eFeeType.Free AndAlso feeAnonymousMax > 0 AndAlso feeAnonymousMax < x Then x = feeAnonymousMax
            Case eFee.Exchange
                Select Case feeExchangeType
                    Case Customer.eFeeType.CostBased
                        x = FeeAmount * feeExchange
                    Case Customer.eFeeType.Flat
                        x = feeExchange
                    Case Customer.eFeeType.GlossBased
                        x = Math.Floor(Gloss * feeExchange) / 100
                End Select
                If feeExchangeType > eFeeType.Free AndAlso feeExchangeMin > x Then x = feeExchangeMin
                If feeExchangeType > eFeeType.Free AndAlso feeExchangeMax > 0 AndAlso feeExchangeMax < x Then x = feeExchangeMax
            Case eFee.Wallet
                Select Case feeWalletType
                    Case Customer.eFeeType.CostBased
                        x = FeeAmount * feeWallet
                    Case Customer.eFeeType.Flat
                        x = feeWallet
                    Case Customer.eFeeType.GlossBased
                        x = Math.Floor(Gloss * feeWallet) / 100
                End Select
                If feeWalletType > eFeeType.Free AndAlso feeWalletMin > x Then x = feeWalletMin
                If feeWalletType > eFeeType.Free AndAlso feeWalletMax > 0 AndAlso feeWalletMax < x Then x = feeWalletMax
            Case eFee.Card
                Select Case feeCardType
                    Case Customer.eFeeType.CostBased
                        x = FeeAmount * feeCard
                    Case Customer.eFeeType.Flat
                        x = feeCard
                    Case Customer.eFeeType.GlossBased
                        x = Math.Floor(Gloss * feeCard) / 100
                End Select
        End Select

        Return Math.Floor(x * 100) / 100
    End Function
End Class
