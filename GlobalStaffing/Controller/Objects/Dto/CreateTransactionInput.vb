Public Class CreateTransactionInput
    Public Property authentication As UserAuthenticationInput

    Public Property fromAccountID As Integer

    Public Property toAccountID As Integer
    Public Property toProfileID As Integer
    Public Property toInvestOffer As InvestOfferView
    Public Property toInvestPos As InvestPositionView1
    Public Property fromInvestPos As InvestPositionView1
    Public Property toAddress As String
    Public Property toNetwork As String

    Public Property exchangeProviderType As eExchangeProviderType
    Public Property exchangeProviderAppID As Integer

    Public Property coinCurrency As CryptoCoinView1
    Public Property direction As eTransferDirection
    Public Property gurantee As Boolean
    Public Property fromAmount As Decimal
    Public Property toAmount As Decimal
    Public Property prefill As Integer
    Public Property speed As eTransferSpeed
    Public Property allowedSlippage As Decimal
    Public Property allowedFiatLoss As Decimal
    Public Property allowedRetries As Integer
    Public Property fees As Decimal
    Public Property feeType As eFeeType
    'Public Property newFromAmount As Decimal

    Public Property receipt As List(Of InvoiceV2Item)
    Public Property receiptID As Integer 'used when paying invoice through wizard
    Public Property invoicePublicURL As String
    Public Property wireNote As String
    Public Property frequency As eScheduleFrequency
    Public Property executeDate As DateTime
    'Public Property invoiceNumber As String
    Public Property invoceDate As DateTime
    'Public Property po As String

    Public Property largeAmountDirective As eLargeAmountDirective
    Public Property startRecovery As Boolean
    Public Property estimateID As String

    Public Property defiOptimize As Boolean

    Public Property rule As invoiceRule

    Public Class invoiceRule 'nftInvoiceRule
        Public Property ruleID As Integer
        Public Property fromAmountFiat As Decimal
        Public Property nftInvoiceIDs As List(Of Integer)
    End Class
End Class

Public Enum eScheduleFrequency
    None = 0
    Daily = 1
    Weekly = 2
    Monthly = 3
    Annually = 4
End Enum

Public Enum eLargeAmountDirective
    None = 0
    Split = 1
    Bulk = 2
End Enum