Public Class EstimateTransactionResult
    Public Property errors As List(Of DataItem)

    Public Property fromFeesFiat As Decimal
    Public Property fromFeesCoin As Decimal
    Public Property toFees As Decimal
    Public Property feeType As eFeeType
    Public Property walletFromID As Integer
    Public Property walletToID As Integer
    Public Property CoinFrom As CryptoCoinView1
    Public Property CoinTo As CryptoCoinView1
    Public Property CoinCurrency As CryptoCoinView1

    Public Property maxCoinCurrency As Decimal
    Public Property totalCoinCurrency As Decimal
    Public Property feeDetails As SortedDictionary(Of String, Decimal)

    Public Property etaTicks As Long
    Public Property etaText As String

    Public Property availableNetworks As List(Of DataItem)

    Public Property feeConfirmations As Dictionary(Of String, String)
    Public Property paymentConfirmations As List(Of String)

    Public Property fromAmountFiat As Decimal
    Public Property fromAmount As Decimal
    Public Property fromAmountFiatTotal As Decimal
    Public Property toAmountFiat As Decimal
    Public Property toAmount As Decimal
    Public Property toAmountFiatTotal As Decimal
    Public Property gasThreshold As Decimal
    Public Property newFromAmount As Decimal
    Public Property lossAmountFiat As Decimal

    Public Property exchangeProviderType As eExchangeProviderType
    Public Property exchangeProviderAppID As Integer

    Public Property estimateID As String

    Public Property destinationWalletAddress As String
End Class
